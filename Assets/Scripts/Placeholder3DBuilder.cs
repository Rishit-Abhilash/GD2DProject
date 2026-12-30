using System.Collections.Generic;
using UnityEngine;

public static class Placeholder3DBuilder
{
    private const string VisualRootName = "Visual3D";
    private static Shader cachedShader;
    private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

    public static Material GetMaterial(Color baseColor, Color? emission = null)
    {
        Color em = emission ?? Color.black;
        string key = $"{baseColor.r:F2}_{baseColor.g:F2}_{baseColor.b:F2}_{em.r:F2}_{em.g:F2}_{em.b:F2}";
        if (materialCache.TryGetValue(key, out Material cached) && cached != null)
        {
            return cached;
        }

        if (cachedShader == null)
        {
            cachedShader = Shader.Find("Custom/LowPoly3D");
            if (cachedShader == null)
                cachedShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (cachedShader == null)
                cachedShader = Shader.Find("Sprites/Default");
        }

        Material mat = new Material(cachedShader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", em);

        materialCache[key] = mat;
        return mat;
    }

    public static Material CreateUniqueMaterial(Color baseColor, Color? emission = null)
    {
        Material shared = GetMaterial(baseColor, emission);
        return new Material(shared);
    }

    public static void SetMaterialColor(Renderer renderer, Color baseColor, Color? emission = null)
    {
        if (renderer == null) return;
        Material mat = Application.isPlaying ? renderer.material : renderer.sharedMaterial;
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (emission.HasValue && mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", emission.Value);
        }
    }

    public static GameObject CreatePart(
        Transform parent,
        string name,
        PrimitiveType primitive,
        Vector3 localPos,
        Vector3 localScale,
        Color color,
        Vector3? localEuler = null,
        Color? emission = null)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        if (localEuler.HasValue)
        {
            part.transform.localEulerAngles = localEuler.Value;
        }

        // Remove 3D collider so it never interferes with 2D physics
        Collider col3D = part.GetComponent<Collider>();
        if (col3D != null)
        {
            if (Application.isPlaying) Object.Destroy(col3D);
            else Object.DestroyImmediate(col3D);
        }

        MeshRenderer mr = part.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = GetMaterial(color, emission);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        return part;
    }

    private static Transform PrepareVisualRoot(Transform owner, bool disableSpriteRenderer = true)
    {
        if (disableSpriteRenderer)
        {
            SpriteRenderer sr = owner.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
        }

        Transform existing = owner.Find(VisualRootName);
        if (existing != null)
        {
            if (Application.isPlaying) Object.Destroy(existing.gameObject);
            else Object.DestroyImmediate(existing.gameObject);
        }

        GameObject root = new GameObject(VisualRootName);
        root.transform.SetParent(owner, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;
        return root.transform;
    }

    public static void ConvertEntireScene()
    {
        // Camera to 3D Perspective
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            Vector3 p = cam.transform.position;
            p.z = -14.5f;
            cam.transform.position = p;
        }

        // Helicopter
        GameObject heli = GameObject.Find("Helicopter");
        if (heli != null) BuildHelicopter3D(heli.transform);

        // Chain & Magnet
        GameObject chain = GameObject.Find("Chain");
        if (chain != null) BuildChain3D(chain.transform);

        // Ground Floor
        GameObject floor = GameObject.Find("Floor");
        if (floor != null) BuildGround3D(floor.transform);

        // Pads
        GameObject buildPad = GameObject.Find("BuildPad");
        if (buildPad != null) BuildPad3D(buildPad.transform, new Color(0.95f, 0.78f, 0.18f, 1f), new Color(0.95f, 0.45f, 0.12f, 1f));

        GameObject dropPad = GameObject.Find("DropZonePad");
        if (dropPad != null) BuildPad3D(dropPad.transform, new Color(0.22f, 0.72f, 0.95f, 1f), new Color(0.95f, 0.95f, 0.98f, 1f));

        // Obstacle Buildings
        GameObject obsL = GameObject.Find("ObstacleBuilding_Left");
        if (obsL != null) BuildObstacleBuilding3D(obsL.transform);

        GameObject obsR = GameObject.Find("ObstacleBuilding_Right");
        if (obsR != null) BuildObstacleBuilding3D(obsR.transform);

        // Optional unused conveyor platform off-left
        GameObject sq = GameObject.Find("Square");
        if (sq != null && sq.transform.parent == null)
        {
            SpriteRenderer sr = sq.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
        }

        // Background 3D low-poly city skyline for depth
        BuildBackgroundSkyline3D();
    }

    public static void BuildHelicopter3D(Transform heli)
    {
        Transform root = PrepareVisualRoot(heli);

        Color yellow = new Color(0.96f, 0.78f, 0.16f, 1f);
        Color darkTrim = new Color(0.18f, 0.21f, 0.26f, 1f);
        Color glass = new Color(0.28f, 0.65f, 0.88f, 1f);
        Color stripe = new Color(0.86f, 0.28f, 0.22f, 1f);

        // Note: Helicopter root has localScale (2, 2, 1), so local units are half world units.
        // Main fuselage
        CreatePart(root, "Fuselage", PrimitiveType.Cube, new Vector3(0.02f, 0.02f, 0f), new Vector3(0.52f, 0.28f, 0.56f), yellow);
        // Rounded nose / cockpit glass
        CreatePart(root, "CockpitGlass", PrimitiveType.Cube, new Vector3(0.18f, 0.05f, 0f), new Vector3(0.26f, 0.18f, 0.50f), glass);
        // Accent stripe
        CreatePart(root, "Stripe", PrimitiveType.Cube, new Vector3(-0.02f, -0.05f, 0f), new Vector3(0.54f, 0.05f, 0.58f), stripe);

        // Tail boom + fin
        CreatePart(root, "TailBoom", PrimitiveType.Cube, new Vector3(-0.42f, 0.04f, 0f), new Vector3(0.46f, 0.09f, 0.16f), yellow);
        CreatePart(root, "TailFin", PrimitiveType.Cube, new Vector3(-0.63f, 0.12f, 0f), new Vector3(0.11f, 0.22f, 0.08f), stripe);

        // Tail rotor
        GameObject tailRotor = new GameObject("TailRotorHub");
        tailRotor.transform.SetParent(root, false);
        tailRotor.transform.localPosition = new Vector3(-0.64f, 0.16f, -0.08f);
        SpinRotor3D tailSpin = tailRotor.AddComponent<SpinRotor3D>();
        tailSpin.axis = Vector3.forward;
        tailSpin.degreesPerSecond = 1440f;
        CreatePart(tailRotor.transform, "TailBlade", PrimitiveType.Cube, Vector3.zero, new Vector3(0.03f, 0.20f, 0.02f), darkTrim);

        // Main rotor mast & spinning blades
        CreatePart(root, "RotorMast", PrimitiveType.Cylinder, new Vector3(0.02f, 0.20f, 0f), new Vector3(0.07f, 0.07f, 0.14f), darkTrim);
        GameObject mainRotor = new GameObject("MainRotorHub");
        mainRotor.transform.SetParent(root, false);
        mainRotor.transform.localPosition = new Vector3(0.02f, 0.26f, 0f);
        SpinRotor3D mainSpin = mainRotor.AddComponent<SpinRotor3D>();
        mainSpin.axis = Vector3.up;
        mainSpin.degreesPerSecond = 1080f;
        CreatePart(mainRotor.transform, "BladeA", PrimitiveType.Cube, Vector3.zero, new Vector3(1.15f, 0.025f, 0.10f), darkTrim);
        CreatePart(mainRotor.transform, "BladeB", PrimitiveType.Cube, Vector3.zero, new Vector3(0.10f, 0.025f, 1.15f), darkTrim);

        // Landing skids
        CreatePart(root, "SkidFront", PrimitiveType.Cube, new Vector3(0.03f, -0.20f, -0.24f), new Vector3(0.58f, 0.04f, 0.06f), darkTrim);
        CreatePart(root, "SkidBack", PrimitiveType.Cube, new Vector3(0.03f, -0.20f, 0.24f), new Vector3(0.58f, 0.04f, 0.06f), darkTrim);
        CreatePart(root, "StrutFL", PrimitiveType.Cube, new Vector3(0.16f, -0.15f, -0.20f), new Vector3(0.04f, 0.12f, 0.05f), darkTrim);
        CreatePart(root, "StrutRL", PrimitiveType.Cube, new Vector3(-0.10f, -0.15f, -0.20f), new Vector3(0.04f, 0.12f, 0.05f), darkTrim);
        CreatePart(root, "StrutFR", PrimitiveType.Cube, new Vector3(0.16f, -0.15f, 0.20f), new Vector3(0.04f, 0.12f, 0.05f), darkTrim);
        CreatePart(root, "StrutRR", PrimitiveType.Cube, new Vector3(-0.10f, -0.15f, 0.20f), new Vector3(0.04f, 0.12f, 0.05f), darkTrim);
    }

    public static void BuildChain3D(Transform chainRoot)
    {
        Color linkMetal = new Color(0.28f, 0.31f, 0.37f, 1f);
        Color pinMetal = new Color(0.52f, 0.56f, 0.62f, 1f);
        Color magnetHousing = new Color(0.20f, 0.23f, 0.28f, 1f);

        for (int i = 0; i < chainRoot.childCount; i++)
        {
            Transform child = chainRoot.GetChild(i);
            RopeMagnet magnet = child.GetComponent<RopeMagnet>();

            if (magnet != null)
            {
                Transform root = PrepareVisualRoot(child);
                // Magnet bar has localScale (0.8, 0.2, 1.0)
                CreatePart(root, "Housing", PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(1.05f, 0.85f, 0.75f), magnetHousing);
                GameObject core = CreatePart(root, "MagnetCore", PrimitiveType.Cube, new Vector3(0f, -0.35f, 0f), new Vector3(0.95f, 0.45f, 0.68f), new Color(0.18f, 0.21f, 0.26f, 1f));
                MeshRenderer coreRenderer = core.GetComponent<MeshRenderer>();
                if (coreRenderer != null)
                {
                    if (Application.isPlaying)
                        coreRenderer.material = CreateUniqueMaterial(new Color(0.18f, 0.21f, 0.26f, 1f));
                    else
                        coreRenderer.sharedMaterial = CreateUniqueMaterial(new Color(0.18f, 0.21f, 0.26f, 1f));
                    magnet.SetVisual3DRenderer(coreRenderer);
                }
            }
            else
            {
                Transform root = PrepareVisualRoot(child);
                // Chain links scale Y dynamically via RopeLengthController; Cylinder (height 2) scaled Y=0.5 matches unit height 1!
                CreatePart(root, "LinkRod", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.95f, 0.52f, 0.10f), linkMetal);
                CreatePart(root, "TopPin", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0f), new Vector3(1.3f, 0.14f, 0.14f), pinMetal);
            }
        }
    }

    public static void BuildGround3D(Transform floor)
    {
        Transform root = PrepareVisualRoot(floor);
        // Floor root has scale (64, 1, 1); local cube (1, 1, 8) spans the full width with rich 3D depth
        CreatePart(root, "AsphaltSlab", PrimitiveType.Cube, new Vector3(0f, 0f, 0.5f), new Vector3(1f, 1f, 9f), new Color(0.22f, 0.24f, 0.28f, 1f));
        CreatePart(root, "FrontCurb", PrimitiveType.Cube, new Vector3(0f, 0.46f, -1.6f), new Vector3(1f, 0.12f, 0.4f), new Color(0.36f, 0.38f, 0.42f, 1f));
    }

    public static void BuildPad3D(Transform pad, Color mainColor, Color accentColor)
    {
        Transform root = PrepareVisualRoot(pad);
        // Pad root has scale (~4.5..5.4, 0.14, 1)
        CreatePart(root, "PadBase", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(1f, 1.2f, 2.2f), mainColor);
        CreatePart(root, "PadTrim", PrimitiveType.Cube, new Vector3(0f, -0.35f, 0f), new Vector3(1.04f, 0.6f, 2.4f), new Color(0.18f, 0.20f, 0.24f, 1f));

        // 4 corner beacons (keep x thin since parent X scale is ~4.5)
        CreatePart(root, "BeaconFL", PrimitiveType.Cube, new Vector3(-0.47f, 1.1f, -0.95f), new Vector3(0.03f, 2.0f, 0.16f), accentColor);
        CreatePart(root, "BeaconFR", PrimitiveType.Cube, new Vector3(0.47f, 1.1f, -0.95f), new Vector3(0.03f, 2.0f, 0.16f), accentColor);
        CreatePart(root, "BeaconBL", PrimitiveType.Cube, new Vector3(-0.47f, 1.1f, 0.95f), new Vector3(0.03f, 2.0f, 0.16f), accentColor);
        CreatePart(root, "BeaconBR", PrimitiveType.Cube, new Vector3(0.47f, 1.1f, 0.95f), new Vector3(0.03f, 2.0f, 0.16f), accentColor);
    }

    public static void BuildObstacleBuilding3D(Transform building)
    {
        Transform root = PrepareVisualRoot(building);
        Color bodyColor = new Color(0.24f, 0.27f, 0.34f, 1f);
        Color roofTrim = new Color(0.16f, 0.18f, 0.23f, 1f);
        Color winLit = new Color(0.95f, 0.84f, 0.48f, 1f);
        Color winEmission = new Color(0.25f, 0.20f, 0.08f, 1f);

        CreatePart(root, "TowerBody", PrimitiveType.Cube, Vector3.zero, new Vector3(1f, 1f, 3.2f), bodyColor);
        CreatePart(root, "RoofCap", PrimitiveType.Cube, new Vector3(0f, 0.51f, 0f), new Vector3(1.06f, 0.04f, 3.4f), roofTrim);
        CreatePart(root, "RooftopUnit", PrimitiveType.Cube, new Vector3(0.12f, 0.55f, 0.2f), new Vector3(0.45f, 0.08f, 1.1f), roofTrim);

        // Simple front window grid
        for (int row = 0; row < 5; row++)
        {
            float y = -0.34f + row * 0.17f;
            CreatePart(root, $"WinL_{row}", PrimitiveType.Cube, new Vector3(-0.22f, y, -1.61f), new Vector3(0.26f, 0.08f, 0.04f), winLit, null, winEmission);
            CreatePart(root, $"WinR_{row}", PrimitiveType.Cube, new Vector3(0.22f, y, -1.61f), new Vector3(0.26f, 0.08f, 0.04f), winLit, null, winEmission);
        }
    }

    public static void BuildBackgroundSkyline3D()
    {
        const string skylineName = "BackgroundSkyline3D";
        GameObject existing = GameObject.Find(skylineName);
        if (existing != null)
        {
            if (Application.isPlaying) Object.Destroy(existing);
            else Object.DestroyImmediate(existing);
        }

        GameObject skyline = new GameObject(skylineName);
        Color farColor1 = new Color(0.36f, 0.44f, 0.54f, 1f);
        Color farColor2 = new Color(0.30f, 0.37f, 0.47f, 1f);

        float[] heights = { 7f, 11f, 5.5f, 14f, 8.5f, 12f, 6.5f, 15f, 9f, 10.5f, 7.5f, 13f, 8f, 11.5f };
        for (int i = 0; i < heights.Length; i++)
        {
            float x = -14f + i * 4.8f;
            float h = heights[i];
            float z = (i % 2 == 0) ? 7.5f : 11.5f;
            float w = (i % 3 == 0) ? 3.8f : 2.9f;
            Color c = (i % 2 == 0) ? farColor1 : farColor2;

            CreatePart(skyline.transform, $"BgBuilding_{i}", PrimitiveType.Cube, new Vector3(x, -4.5f + h * 0.5f, z), new Vector3(w, h, 3.0f), c);
        }
    }

    public static MeshRenderer BuildFloorBlock3D(Transform blockTransform, BlockColorType type, out GameObject crackOverlay)
    {
        Transform root = PrepareVisualRoot(blockTransform);

        Color bodyColor = FloorBlock.GetDisplayColor(type);
        Color trimColor = bodyColor * 0.65f;
        trimColor.a = 1f;
        Color windowColor = type == BlockColorType.Yellow
            ? new Color(0.76f, 0.92f, 0.99f, 1f)
            : new Color(0.62f, 0.80f, 0.92f, 1f);

        // Floor.prefab has localScale (2, 2, 1) and BoxCollider2D size (0.64, 0.34).
        // So local mesh size (0.64, 0.34, 1.1) matches the 2D collider EXACTLY with nice 3D depth!
        GameObject body = CreatePart(root, "BlockBody", PrimitiveType.Cube, Vector3.zero, new Vector3(0.64f, 0.31f, 1.1f), bodyColor);
        MeshRenderer bodyRenderer = body.GetComponent<MeshRenderer>();
        if (bodyRenderer != null)
        {
            bodyRenderer.material = CreateUniqueMaterial(bodyColor);
        }

        // Top & bottom architectural slabs
        CreatePart(root, "TopSlab", PrimitiveType.Cube, new Vector3(0f, 0.155f, 0f), new Vector3(0.65f, 0.03f, 1.14f), trimColor);
        CreatePart(root, "BottomSlab", PrimitiveType.Cube, new Vector3(0f, -0.155f, 0f), new Vector3(0.65f, 0.03f, 1.14f), trimColor);

        // Front & back windows
        float winWidth = type == BlockColorType.Yellow ? 0.22f : 0.15f;
        float winHeight = type == BlockColorType.Yellow ? 0.20f : 0.15f;
        CreatePart(root, "WinFL", PrimitiveType.Cube, new Vector3(-0.15f, 0f, -0.555f), new Vector3(winWidth, winHeight, 0.02f), windowColor);
        CreatePart(root, "WinFR", PrimitiveType.Cube, new Vector3(0.15f, 0f, -0.555f), new Vector3(winWidth, winHeight, 0.02f), windowColor);
        CreatePart(root, "WinSideL", PrimitiveType.Cube, new Vector3(-0.325f, 0f, 0f), new Vector3(0.02f, winHeight, 0.45f), windowColor);
        CreatePart(root, "WinSideR", PrimitiveType.Cube, new Vector3(0.325f, 0f, 0f), new Vector3(0.02f, winHeight, 0.45f), windowColor);

        // Red (Heavy): Steel corner reinforcement girders
        if (type == BlockColorType.Red)
        {
            Color steel = new Color(0.20f, 0.22f, 0.26f, 1f);
            CreatePart(root, "GirderL", PrimitiveType.Cube, new Vector3(-0.31f, 0f, -0.54f), new Vector3(0.045f, 0.34f, 0.06f), steel);
            CreatePart(root, "GirderR", PrimitiveType.Cube, new Vector3(0.31f, 0f, -0.54f), new Vector3(0.045f, 0.34f, 0.06f), steel);
        }

        // Crack overlay (enabled when fragile Yellow block cracks)
        crackOverlay = new GameObject("CrackOverlay");
        crackOverlay.transform.SetParent(root, false);
        Color crackColor = new Color(0.12f, 0.10f, 0.10f, 1f);
        CreatePart(crackOverlay.transform, "CrackA", PrimitiveType.Cube, new Vector3(-0.04f, 0.02f, -0.565f), new Vector3(0.24f, 0.025f, 0.02f), crackColor, new Vector3(0f, 0f, 32f));
        CreatePart(crackOverlay.transform, "CrackB", PrimitiveType.Cube, new Vector3(0.06f, -0.03f, -0.565f), new Vector3(0.20f, 0.025f, 0.02f), crackColor, new Vector3(0f, 0f, -28f));
        crackOverlay.SetActive(false);

        return bodyRenderer;
    }

    public static GameObject BuildParachute3D(Transform blockTransform)
    {
        GameObject parachute = new GameObject("Parachute3D");
        parachute.transform.SetParent(blockTransform, false);
        parachute.transform.localPosition = new Vector3(0f, 0.42f, 0f);

        Color canopyWhite = new Color(0.95f, 0.96f, 0.98f, 1f);
        Color canopyStripe = new Color(0.90f, 0.34f, 0.24f, 1f);
        Color cordColor = new Color(0.22f, 0.24f, 0.28f, 1f);

        // Squashed dome canopy
        CreatePart(parachute.transform, "Canopy", PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), new Vector3(0.70f, 0.32f, 0.70f), canopyWhite);
        CreatePart(parachute.transform, "CanopyBand", PrimitiveType.Cube, new Vector3(0f, 0.21f, 0f), new Vector3(0.16f, 0.28f, 0.72f), canopyStripe);

        // 4 suspension cords
        CreatePart(parachute.transform, "CordFL", PrimitiveType.Cylinder, new Vector3(-0.18f, -0.04f, -0.14f), new Vector3(0.015f, 0.22f, 0.015f), cordColor, new Vector3(12f, 0f, -22f));
        CreatePart(parachute.transform, "CordFR", PrimitiveType.Cylinder, new Vector3(0.18f, -0.04f, -0.14f), new Vector3(0.015f, 0.22f, 0.015f), cordColor, new Vector3(12f, 0f, 22f));
        CreatePart(parachute.transform, "CordBL", PrimitiveType.Cylinder, new Vector3(-0.18f, -0.04f, 0.14f), new Vector3(0.015f, 0.22f, 0.015f), cordColor, new Vector3(-12f, 0f, -22f));
        CreatePart(parachute.transform, "CordBR", PrimitiveType.Cylinder, new Vector3(0.18f, -0.04f, 0.14f), new Vector3(0.015f, 0.22f, 0.015f), cordColor, new Vector3(-12f, 0f, 22f));

        return parachute;
    }
}
