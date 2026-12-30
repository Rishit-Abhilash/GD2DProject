using UnityEngine;
using UnityEngine.Rendering.Universal;

public enum CartoonLightingPreset
{
    CrispSunny,
    WarmGoldenHour,
    CoolOvercast,
    DramaticSunset,
    Custom
}

[ExecuteAlways]
public class ToonLightingController : MonoBehaviour
{
    [Header("Quick Preset (Change to apply immediately)")]
    [SerializeField] private CartoonLightingPreset preset = CartoonLightingPreset.CrispSunny;
    [SerializeField] private bool overrideDayNightLighting = false;

    [Header("Cartoon Ink Outlines")]
    [Range(0f, 4f)]
    [SerializeField] private float outlineThickness = 1.6f;
    [SerializeField] private Color outlineColor = new Color(0.08f, 0.09f, 0.13f, 1f);

    [Header("Cel-Shading Contrast")]
    [Range(0f, 1f)]
    [SerializeField] private float shadowContrast = 0.58f;
    [Range(0f, 0.45f)]
    [SerializeField] private float highlightBoost = 0.16f;

    [Header("Custom / Preset Lighting")]
    [Range(10f, 85f)]
    [SerializeField] private float sunElevation = 48f;
    [Range(-180f, 180f)]
    [SerializeField] private float sunAzimuth = 35f;
    [SerializeField] private Color sunColor = new Color(1.0f, 0.96f, 0.86f, 1f);
    [SerializeField] private Color ambientColor = new Color(0.56f, 0.64f, 0.78f, 1f);
    [SerializeField] private Color shadowTint = new Color(0.52f, 0.58f, 0.82f, 1f);
    [SerializeField] private Color skyColor = new Color(0.56f, 0.82f, 0.95f, 1f);

    private CartoonLightingPreset lastAppliedPreset = (CartoonLightingPreset)(-1);

    public bool OverrideDayNightLighting => overrideDayNightLighting;

    void OnEnable()
    {
        ApplyGlobals();
    }

    void OnValidate()
    {
        if (preset != lastAppliedPreset && preset != CartoonLightingPreset.Custom)
        {
            ApplyPresetValues(preset);
            lastAppliedPreset = preset;
        }
        ApplyGlobals();
    }

    void Update()
    {
        ApplyGlobals();
    }

    private void ApplyPresetValues(CartoonLightingPreset p)
    {
        switch (p)
        {
            case CartoonLightingPreset.CrispSunny:
                sunElevation = 48f;
                sunAzimuth = 35f;
                shadowContrast = 0.58f;
                highlightBoost = 0.16f;
                sunColor = new Color(1.0f, 0.96f, 0.86f, 1f);
                ambientColor = new Color(0.56f, 0.64f, 0.78f, 1f);
                shadowTint = new Color(0.50f, 0.58f, 0.82f, 1f);
                skyColor = new Color(0.56f, 0.82f, 0.95f, 1f);
                break;

            case CartoonLightingPreset.WarmGoldenHour:
                sunElevation = 24f;
                sunAzimuth = 62f;
                shadowContrast = 0.68f;
                highlightBoost = 0.22f;
                sunColor = new Color(1.0f, 0.76f, 0.44f, 1f);
                ambientColor = new Color(0.62f, 0.52f, 0.66f, 1f);
                shadowTint = new Color(0.58f, 0.40f, 0.66f, 1f);
                skyColor = new Color(0.96f, 0.72f, 0.46f, 1f);
                break;

            case CartoonLightingPreset.CoolOvercast:
                sunElevation = 68f;
                sunAzimuth = -20f;
                shadowContrast = 0.42f;
                highlightBoost = 0.08f;
                sunColor = new Color(0.88f, 0.93f, 1.0f, 1f);
                ambientColor = new Color(0.64f, 0.70f, 0.80f, 1f);
                shadowTint = new Color(0.56f, 0.64f, 0.76f, 1f);
                skyColor = new Color(0.66f, 0.76f, 0.85f, 1f);
                break;

            case CartoonLightingPreset.DramaticSunset:
                sunElevation = 18f;
                sunAzimuth = -58f;
                shadowContrast = 0.78f;
                highlightBoost = 0.24f;
                sunColor = new Color(1.0f, 0.52f, 0.32f, 1f);
                ambientColor = new Color(0.42f, 0.34f, 0.54f, 1f);
                shadowTint = new Color(0.40f, 0.28f, 0.58f, 1f);
                skyColor = new Color(0.85f, 0.42f, 0.34f, 1f);
                break;
        }
    }

    public void ApplyGlobals()
    {
        // Always apply outline & cel contrast controls
        Shader.SetGlobalFloat("_GlobalOutlineScale", Mathf.Max(0.001f, outlineThickness));
        Shader.SetGlobalColor("_GlobalOutlineColor", new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.6f));
        Shader.SetGlobalFloat("_GlobalShadowStrength", Mathf.Max(0.001f, shadowContrast));
        Shader.SetGlobalFloat("_GlobalHighlightBoost", Mathf.Max(0.001f, highlightBoost));

        // Ensure Main Camera renders Post Processing (so Global Volume / Light 2D Profile effects appear in Game View!)
        Camera cam = Camera.main;
        if (cam != null)
        {
            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null && !camData.renderPostProcessing)
            {
                camData.renderPostProcessing = true;
            }
        }

        // Apply sun direction & colors in Edit Mode or when overriding DayNightCycle
        if (!Application.isPlaying || overrideDayNightLighting)
        {
            float elRad = sunElevation * Mathf.Deg2Rad;
            float azRad = sunAzimuth * Mathf.Deg2Rad;
            Vector3 sunDir = new Vector3(
                Mathf.Cos(elRad) * Mathf.Sin(azRad),
                Mathf.Sin(elRad),
                -Mathf.Cos(elRad) * Mathf.Cos(azRad)).normalized;

            Shader.SetGlobalVector("_GlobalSunDir", sunDir);
            Shader.SetGlobalColor("_GlobalSunColor", sunColor);
            Shader.SetGlobalColor("_GlobalAmbientColor", ambientColor);
            Shader.SetGlobalColor("_GlobalShadowTint", shadowTint);

            if (cam != null && overrideDayNightLighting)
            {
                cam.backgroundColor = skyColor;
            }
        }
    }
}
