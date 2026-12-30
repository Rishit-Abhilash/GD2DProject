using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DayNightCycle : MonoBehaviour
{
    [Header("Timing")]
    [SerializeField] private float dayDurationSeconds = 180f;

    [Header("References")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private Light2D globalLight;

    [Header("Sky Colors")]
    [SerializeField] private Color morningSky = new Color(0.53f, 0.78f, 0.92f, 1f);
    [SerializeField] private Color afternoonSky = new Color(0.95f, 0.77f, 0.48f, 1f);
    [SerializeField] private Color sunsetSky = new Color(0.84f, 0.39f, 0.27f, 1f);
    [SerializeField] private Color duskSky = new Color(0.22f, 0.19f, 0.36f, 1f);
    [SerializeField] private Color nightSky = new Color(0.06f, 0.08f, 0.16f, 1f);

    public bool IsRunning { get; set; } = false;
    public float NormalizedTime => Mathf.Clamp01(elapsed / Mathf.Max(1f, dayDurationSeconds));

    public event Action OnDayEnded;

    private float elapsed;
    private bool ended;

    void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (globalLight == null) globalLight = FindFirstObjectByType<Light2D>();
        ApplyVisuals(0f);
    }

    void Update()
    {
        if (!IsRunning || ended) return;

        elapsed += Time.deltaTime;
        float t = NormalizedTime;
        ApplyVisuals(t);

        if (t >= 1f)
        {
            ended = true;
            OnDayEnded?.Invoke();
        }
    }

    public void ResetDay()
    {
        elapsed = 0f;
        ended = false;
        ApplyVisuals(0f);
    }

    private void ApplyVisuals(float t)
    {
        Color sky;
        if (t < 0.35f)
        {
            sky = Color.Lerp(morningSky, afternoonSky, t / 0.35f);
        }
        else if (t < 0.65f)
        {
            sky = Color.Lerp(afternoonSky, sunsetSky, (t - 0.35f) / 0.30f);
        }
        else if (t < 0.85f)
        {
            sky = Color.Lerp(sunsetSky, duskSky, (t - 0.65f) / 0.20f);
        }
        else
        {
            sky = Color.Lerp(duskSky, nightSky, (t - 0.85f) / 0.15f);
        }

        if (targetCamera != null)
        {
            targetCamera.backgroundColor = sky;
        }

        if (globalLight != null)
        {
            globalLight.intensity = Mathf.Lerp(1.05f, 0.32f, t);
            globalLight.color = Color.Lerp(Color.white, new Color(0.55f, 0.65f, 0.95f, 1f), Mathf.SmoothStep(0.4f, 1f, t));
        }

        // Drive 3D LowPoly3D shader sun direction, key color, and ambient color
        float sunAngle = Mathf.Lerp(0.35f, 2.75f, t); // Arcs from morning right to sunset left
        Vector3 sunDir = new Vector3(Mathf.Cos(sunAngle), Mathf.Max(0.18f, Mathf.Sin(sunAngle)), -0.55f).normalized;
        Color sunCol = t < 0.65f
            ? Color.Lerp(new Color(1.0f, 0.97f, 0.90f, 1f), new Color(1.0f, 0.56f, 0.30f, 1f), t / 0.65f)
            : Color.Lerp(new Color(1.0f, 0.56f, 0.30f, 1f), new Color(0.28f, 0.34f, 0.58f, 1f), (t - 0.65f) / 0.35f);
        Color ambCol = Color.Lerp(new Color(0.40f, 0.48f, 0.58f, 1f), new Color(0.10f, 0.12f, 0.22f, 1f), t);

        Shader.SetGlobalVector("_GlobalSunDir", sunDir);
        Shader.SetGlobalColor("_GlobalSunColor", sunCol);
        Shader.SetGlobalColor("_GlobalAmbientColor", ambCol);
    }
}
