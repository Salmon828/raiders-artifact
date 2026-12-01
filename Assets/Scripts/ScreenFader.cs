using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Full-screen fade overlay. No scene setup needed: the first time ScreenFader.Instance is
// used it builds its own overlay canvas, which lives until the scene is unloaded.
//
// Usage from a coroutine:
//     yield return ScreenFader.Instance.FadeOut(1f);   // to black
//     yield return ScreenFader.Instance.FadeIn(1f);    // back to the game
//
// Fire-and-forget, with an action to run while the screen is fully covered:
//     ScreenFader.Instance.FadeOutAndIn(0.3f, 0.1f, 0.5f, () => TeleportPlayer());
//
// Fades use unscaled time, so they still run while the game is paused (Time.timeScale = 0).
public class ScreenFader : MonoBehaviour
{
    private const int SortingOrder = 1000; // draw on top of all other UI

    private static ScreenFader _instance;

    public static ScreenFader Instance
    {
        get
        {
            if (_instance == null) _instance = Create();
            return _instance;
        }
    }

    // Parent for anything that should sit on top of the fade (e.g. the ending image).
    // Children added here draw above the fade overlay.
    public Transform OverlayRoot => transform;

    public float Alpha => _overlay.color.a;
    public bool IsFading { get; private set; }

    private Image _overlay;
    private int _fadeVersion; // bumped by every new fade so older ones stop updating

    private static ScreenFader Create()
    {
        GameObject obj = new GameObject("ScreenFader");
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        obj.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        obj.AddComponent<GraphicRaycaster>();

        ScreenFader fader = obj.AddComponent<ScreenFader>();
        fader._overlay = CreateFullscreenImage(obj.transform, "FadeOverlay");
        fader.SetAlpha(0f);
        fader.SetColor(Color.black);
        return fader;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    // Fades the overlay to fully opaque.
    public Coroutine FadeOut(float duration) => FadeTo(1f, duration);

    // Fades the overlay to fully opaque using the given color (e.g. white for a flash).
    public Coroutine FadeOut(float duration, Color color)
    {
        SetColor(color);
        return FadeTo(1f, duration);
    }

    public Coroutine FadeIn(float duration) => FadeTo(0f, duration);

    // Fades from the current alpha to the target alpha. Starting a new fade cancels any running one.
    public Coroutine FadeTo(float targetAlpha, float duration)
    {
        return StartCoroutine(FadeRoutine(targetAlpha, duration, ++_fadeVersion));
    }

    // Fades out, holds, runs onCovered while the screen is fully covered, then fades back in.
    // Runs on the fader, so it finishes even if the caller is disabled or destroyed mid-fade.
    public Coroutine FadeOutAndIn(float outDuration, float holdDuration, float inDuration, Action onCovered = null)
    {
        return StartCoroutine(FadeOutAndInRoutine(outDuration, holdDuration, inDuration, onCovered));
    }

    // Instantly sets the overlay alpha, cancelling any running fade.
    public void SetAlpha(float alpha)
    {
        _fadeVersion++;
        IsFading = false;
        ApplyAlpha(alpha);
    }

    public void SetColor(Color color)
    {
        color.a = _overlay.color.a;
        _overlay.color = color;
    }

    private IEnumerator FadeOutAndInRoutine(float outDuration, float holdDuration, float inDuration, Action onCovered)
    {
        int version = ++_fadeVersion;
        yield return FadeRoutine(1f, outDuration, version);
        if (version != _fadeVersion) yield break; // another fade took over

        IsFading = true; // still mid-sequence while holding on black
        onCovered?.Invoke();

        if (holdDuration > 0f) yield return new WaitForSecondsRealtime(holdDuration);
        if (version != _fadeVersion) yield break;

        yield return FadeRoutine(0f, inDuration, version);
    }

    private IEnumerator FadeRoutine(float targetAlpha, float duration, int version)
    {
        IsFading = true;
        float startAlpha = Alpha;
        float t = 0f;
        while (t < duration)
        {
            if (version != _fadeVersion) yield break; // superseded by a newer fade
            t += Time.unscaledDeltaTime;
            ApplyAlpha(Mathf.Lerp(startAlpha, targetAlpha, t / duration));
            yield return null;
        }
        if (version != _fadeVersion) yield break;
        ApplyAlpha(targetAlpha);
        IsFading = false;
    }

    private void ApplyAlpha(float alpha)
    {
        Color c = _overlay.color;
        c.a = alpha;
        _overlay.color = c;
        // Only block clicks on the UI underneath while the overlay is visible
        _overlay.raycastTarget = alpha > 0f;
        _overlay.enabled = alpha > 0f;
    }

    // ---- Helpers shared with other scripts ----

    // Fades the alpha of any UI Graphic (Image, TextMeshProUGUI, ...) using unscaled time.
    public static IEnumerator FadeGraphic(Graphic graphic, float from, float to, float duration)
    {
        Color c = graphic.color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(from, to, t / duration);
            graphic.color = c;
            yield return null;
        }
        c.a = to;
        graphic.color = c;
    }

    // Creates an Image stretched to fill its parent.
    public static Image CreateFullscreenImage(Transform parent, string name)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = obj.AddComponent<Image>();
        img.raycastTarget = true; // blocks clicks on UI underneath
        return img;
    }
}
