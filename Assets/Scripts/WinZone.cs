using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WinZone : MonoBehaviour
{
    // True once the ending has started; PauseManager checks this to ignore Esc
    public static bool IsEnding { get; private set; }

    [Header("Return To Menu")]
    public string mainMenuSceneName = "MainMenu";
    public string returnPromptText = "Press any key to return to the menu";

    public GameObject winText; // optional, shown the moment the zone is triggered

    [Header("Ending Sequence")]
    public Sprite endImage;               // image shown after the fade to black
    public Sprite endImageWithVase;       // shown instead if the player brings the vase in
    public float fadeToBlackDuration = 2f;
    public float holdBlackDuration = 1f;
    public float fadeInImageDuration = 2f;
    public bool unlockCursor = true;      // free the mouse once the end image is up

    private bool _triggered = false;

    private void Awake()
    {
        // Static state survives scene loads, so reset it when the level starts again
        IsEnding = false;
    }

    private void OnTriggerEnter(Collider other) {
        if (_triggered) return;
        _triggered = true;
        IsEnding = true;

        bool withVase = IsVase(other.gameObject) || PlayerHoldingVase();
        Debug.Log(withVase ? "You win! With vase" : "You win!");

        Sprite image = endImage;
        if (withVase)
        {
            if (endImageWithVase != null) image = endImageWithVase;
            else Debug.LogWarning("WinZone: no endImageWithVase assigned, using endImage.");
        }

        if (winText != null) winText.SetActive(true);
        StartCoroutine(EndSequence(image));
    }

    private static bool IsVase(GameObject obj)
    {
        return obj != null && obj.CompareTag("canPickUp") && obj.GetComponent<BreakableVase>() != null;
    }

    // The player's collider usually enters before the held vase does, so check what they're carrying
    private static bool PlayerHoldingVase()
    {
        PickUpScript pickUp = FindAnyObjectByType<PickUpScript>();
        return pickUp != null && IsVase(pickUp.GetHeldObject());
    }

    private IEnumerator EndSequence(Sprite image)
    {
        ScreenFader fader = ScreenFader.Instance;

        // The end image and prompt sit on the fader's canvas, above the black overlay
        Image end = ScreenFader.CreateFullscreenImage(fader.OverlayRoot, "EndImage");
        end.sprite = image;
        end.preserveAspect = true;
        end.color = new Color(1f, 1f, 1f, 0f);

        // Fade to black
        yield return fader.FadeOut(fadeToBlackDuration, Color.black);

        yield return new WaitForSecondsRealtime(holdBlackDuration);

        // Fade in the end image
        if (image != null)
            yield return ScreenFader.FadeGraphic(end, 0f, 1f, fadeInImageDuration);
        else
            Debug.LogWarning("WinZone: no endImage assigned.");

        if (unlockCursor)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Prompt the player, then wait for any key or click to go back to the main menu
        TextMeshProUGUI prompt = CreatePrompt(fader.OverlayRoot);
        yield return ScreenFader.FadeGraphic(prompt, 0f, 1f, 1f);

        while (!AnyInputPressed())
        {
            yield return null;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private bool AnyInputPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        return key || click;
    }

    private TextMeshProUGUI CreatePrompt(Transform parent)
    {
        GameObject obj = new GameObject("ReturnPrompt");
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0.15f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.text = returnPromptText;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 20;
        text.color = new Color(1f, 1f, 1f, 0f);
        text.raycastTarget = false;
        return text;
    }

}
