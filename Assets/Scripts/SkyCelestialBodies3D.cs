using UnityEngine;

public class SkyCelestialBodies3D : MonoBehaviour
{
    [Header("Arc Layout")]
    [SerializeField] private float skyDepthZ = 22f;
    [SerializeField] private float arcRadiusX = 11.5f;
    [SerializeField] private float arcHeightY = 9.2f;
    [SerializeField] private float horizonY = -1.2f;
    [SerializeField] private float cameraFollowX = 0.92f;

    [SerializeField] private DayNightCycle dayNightCycle;

    private Transform skyRoot;
    private Transform sunRoot;
    private Transform moonRoot;
    private MeshRenderer sunCoreMr;
    private MeshRenderer sunHaloMr;
    private MeshRenderer moonMainMr;

    void Start()
    {
        if (dayNightCycle == null) dayNightCycle = FindFirstObjectByType<DayNightCycle>();
        BuildSunAndMoon();
        UpdateCelestialPositions();
    }

    void OnDestroy()
    {
        if (skyRoot != null) Destroy(skyRoot.gameObject);
    }

    private void BuildSunAndMoon()
    {
        skyRoot = new GameObject("SkyCelestials3D").transform;

        // Stylized Cartoon Sun (bright glowing faceted orb + flat halo ring)
        sunRoot = new GameObject("CartoonSun").transform;
        sunRoot.SetParent(skyRoot, false);

        Color sunCol = new Color(1.0f, 0.92f, 0.42f, 1f);
        GameObject sunCore = Placeholder3DBuilder.CreatePart(
            sunRoot, "SunCore", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 2.5f, sunCol, null, sunCol * 0.65f, 1.0f);
        sunCoreMr = sunCore.GetComponent<MeshRenderer>();
        if (sunCoreMr != null)
            sunCoreMr.material = Placeholder3DBuilder.CreateUniqueMaterial(sunCol, sunCol * 0.65f, 0f, 1.0f);

        Color haloCol = new Color(1.0f, 0.96f, 0.66f, 1f);
        GameObject sunHalo = Placeholder3DBuilder.CreatePart(
            sunRoot, "SunHalo", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.35f), new Vector3(3.35f, 0.06f, 3.35f), haloCol, new Vector3(90f, 0f, 0f), haloCol * 0.35f, 0f);
        sunHaloMr = sunHalo.GetComponent<MeshRenderer>();
        if (sunHaloMr != null)
            sunHaloMr.material = Placeholder3DBuilder.CreateUniqueMaterial(haloCol, haloCol * 0.35f, 0f, 0f);

        // Stylized Cartoon Crescent Moon (layered curved crescent segments + soft glow)
        moonRoot = new GameObject("CartoonMoon").transform;
        moonRoot.SetParent(skyRoot, false);

        Color moonCol = new Color(0.94f, 0.96f, 1.0f, 1f);
        Color moonGlow = new Color(0.42f, 0.50f, 0.72f, 1f);
        // Sculpt a clean stylized crescent using 5 arched faceted lobes so it reads unmistakably as a crescent!
        Vector3[] crescentPts =
        {
            new Vector3( 0.42f,  0.92f, 0f),
            new Vector3(-0.22f,  0.60f, 0f),
            new Vector3(-0.46f,  0.00f, 0f),
            new Vector3(-0.22f, -0.60f, 0f),
            new Vector3( 0.42f, -0.92f, 0f)
        };
        float[] crescentSizes = { 0.62f, 0.92f, 1.08f, 0.92f, 0.62f };
        for (int i = 0; i < crescentPts.Length; i++)
        {
            GameObject lobe = Placeholder3DBuilder.CreatePart(
                moonRoot, $"MoonLobe_{i}", PrimitiveType.Sphere, crescentPts[i], Vector3.one * crescentSizes[i], moonCol, null, moonGlow, 0.85f);
            if (i == 2) moonMainMr = lobe.GetComponent<MeshRenderer>();
        }
    }

    void LateUpdate()
    {
        UpdateCelestialPositions();
    }

    private void UpdateCelestialPositions()
    {
        if (sunRoot == null || moonRoot == null) return;

        float t = dayNightCycle != null ? dayNightCycle.NormalizedTime : 0f;
        Camera cam = Camera.main;
        float baseX = cam != null ? cam.transform.position.x * cameraFollowX : 0f;
        float baseY = cam != null ? cam.transform.position.y * 0.45f : 0f;

        // Sun rises on left-high morning (t=0) and sinks behind skyline on right by dusk (t=0.78)
        float sunProgress = Mathf.Clamp01(t / 0.78f);
        float sunAngle = Mathf.Lerp(Mathf.PI * 0.78f, -0.18f, sunProgress);
        float sunX = baseX - Mathf.Cos(sunAngle) * arcRadiusX;
        float sunY = baseY + horizonY + Mathf.Sin(sunAngle) * arcHeightY;
        sunRoot.position = new Vector3(sunX, sunY, skyDepthZ);
        sunRoot.gameObject.SetActive(sunProgress < 0.99f);

        // Shift sun from sunny lemon-gold to glowing sunset coral-orange as it sinks
        Color sunCol = Color.Lerp(new Color(1.0f, 0.94f, 0.46f, 1f), new Color(1.0f, 0.46f, 0.24f, 1f), Mathf.SmoothStep(0.35f, 1f, sunProgress));
        Color haloCol = Color.Lerp(new Color(1.0f, 0.96f, 0.70f, 1f), new Color(1.0f, 0.62f, 0.34f, 1f), Mathf.SmoothStep(0.35f, 1f, sunProgress));
        Placeholder3DBuilder.SetMaterialColor(sunCoreMr, sunCol, sunCol * 0.72f);
        Placeholder3DBuilder.SetMaterialColor(sunHaloMr, haloCol, haloCol * 0.42f);

        // Crescent Moon rises from behind the skyline as sunset transitions into dusk/night (t = 0.58 -> 1.0)
        float moonProgress = Mathf.Clamp01((t - 0.58f) / 0.42f);
        bool showMoon = moonProgress > 0.01f;
        moonRoot.gameObject.SetActive(showMoon);
        if (showMoon)
        {
            float moonAngle = Mathf.Lerp(-0.15f, Mathf.PI * 0.42f, moonProgress);
            float moonX = baseX + Mathf.Cos(moonAngle) * (arcRadiusX * 0.75f);
            float moonY = baseY + horizonY + Mathf.Sin(moonAngle) * (arcHeightY * 0.92f);
            moonRoot.position = new Vector3(moonX, moonY, skyDepthZ);
            moonRoot.localRotation = Quaternion.Euler(0f, 0f, -18f + moonProgress * 10f);
        }
    }
}
