using UnityEngine;

// Attaches a realtime point light to this object so it glows and lights its surroundings as it moves
// (e.g. a key the player can pick up). The light is created at runtime as a child, so it follows
// the object and is removed along with it when the object is destroyed.
// Realtime lights aren't part of the baked lighting, so no rebake is needed.
public class GlowLight : MonoBehaviour
{
    [Header("Light")]
    public Color color = new Color(1f, 0.85f, 0.55f); // warm gold
    public float intensity = 1.5f;
    public float range = 3f;
    public Vector3 offset = Vector3.zero;              // local offset from the object's pivot
    public bool castShadows = false;                    // shadows from point lights are costly, especially on WebGL

    [Header("Pulse")]
    public bool pulse = true;
    [Range(0f, 1f)] public float pulseAmount = 0.3f;   // fraction of intensity to swing by
    public float pulseSpeed = 2f;                       // cycles per second

    private Light _light;
    private float _phase;

    private void Awake()
    {
        GameObject obj = new GameObject("GlowLight");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = offset;

        _light = obj.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.lightmapBakeType = LightmapBakeType.Realtime;
        _light.color = color;
        _light.intensity = intensity;
        _light.range = range;
        _light.shadows = castShadows ? LightShadows.Soft : LightShadows.None;

        // Random start so multiple glowing objects don't pulse in sync
        _phase = Random.value * Mathf.PI * 2f;
    }

    private void Update()
    {
        // Keep inspector tweaks live during play mode
        _light.color = color;
        _light.range = range;
        _light.transform.localPosition = offset;

        float scale = pulse ? 1f + Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f + _phase) * pulseAmount : 1f;
        _light.intensity = intensity * scale;
    }

    private void OnEnable()
    {
        if (_light != null) _light.enabled = true;
    }

    private void OnDisable()
    {
        if (_light != null) _light.enabled = false;
    }
}
