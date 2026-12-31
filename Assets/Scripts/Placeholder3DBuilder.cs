using System.Collections.Generic;
using UnityEngine;

public static class Placeholder3DBuilder
{
    private const string VisualRootName = "Visual3D";
    private static Shader cachedToonShader;
    private static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

    public static Shader GetToonShader()
    {
        if (cachedToonShader == null)
        {
            cachedToonShader = Shader.Find("Custom/CartoonToon3D");
            if (cachedToonShader == null)
                cachedToonShader = Shader.Find("Custom/LowPoly3D");
            if (cachedToonShader == null)
                cachedToonShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (cachedToonShader == null)
                cachedToonShader = Shader.Find("Sprites/Default");
        }
        return cachedToonShader;
    }

    public static Material GetMaterial(
        Color baseColor,
        Color? emission = null,
        float specularStrength = 0.12f,
        float outlinePixels = 1.25f,
        Texture2D baseMap = null,
        Color? outlineColor = null)
    {
        Color em = emission ?? Color.black;
        Color ol = outlineColor ?? new Color(0.12f, 0.13f, 0.18f, 1f);
        string texKey = baseMap != null ? baseMap.name : "notex";
        string key = $"{baseColor.r:F2}_{baseColor.g:F2}_{baseColor.b:F2}_{em.r:F2}_{em.g:F2}_{em.b:F2}_{specularStrength:F2}_{outlinePixels:F2}_{ol.r:F2}_{ol.g:F2}_{ol.b:F2}_{texKey}";
        if (materialCache.TryGetValue(key, out Material cached) && cached != null)
        {
            return cached;
        }

        Material mat = CreateUniqueMaterial(baseColor, emission, specularStrength, outlinePixels, baseMap, ol);
        materialCache[key] = mat;
        return mat;
    }

    public static Material CreateUniqueMaterial(
        Color baseColor,
        Color? emission = null,
        float specularStrength = 0.12f,
        float outlinePixels = 1.25f,
        Texture2D baseMap = null,
        Color? outlineColor = null)
    {
        Color em = emission ?? Color.black;
        Color ol = outlineColor ?? new Color(0.12f, 0.13f, 0.18f, 1f);
        Material mat = new Material(GetToonShader());
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", em);
        if (mat.HasProperty("_SpecularStrength")) mat.SetFloat("_SpecularStrength", specularStrength);
        if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlinePixels);
        if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", ol);
        if (baseMap != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseMap);
        return mat;
    }

    public static void SetMaterialColor(Renderer renderer, Color baseColor, Color? emission = null, int materialIndex = 0)
    {
        if (renderer == null) return;
        Material[] mats = Application.isPlaying ? renderer.materials : renderer.sharedMaterials;
        if (mats == null || materialIndex < 0 || materialIndex >= mats.Length) return;
        Material mat = mats[materialIndex];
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
        Color? emission = null,
        float outlinePixels = 1.0f)
    {
        GameObject part = GameObject.CreatePrimitive(primitive);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        if (localEuler.HasValue) part.transform.localEulerAngles = localEuler.Value;

        Strip3DColliders(part);

        MeshRenderer mr = part.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = GetMaterial(color, emission, 0.08f, outlinePixels);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        return part;
    }

    private static GameObject InstantiateModel(
        string resourcePath,
        Transform parent,
        string name,
        Vector3 localPos,
        Vector3 localScale,
        Vector3? localEuler = null)
    {
        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null) return null;

        GameObject inst = Object.Instantiate(prefab, parent);
        inst.name = name;
        inst.transform.localPosition = localPos;
        inst.transform.localScale = localScale;
        inst.transform.localEulerAngles = localEuler ?? Vector3.zero;
        Strip3DColliders(inst);
        return inst;
    }

    private static void Strip3DColliders(GameObject go)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
        {
            if (Application.isPlaying) Object.Destroy(c);
            else Object.DestroyImmediate(c);
        }
    }

    private static void ApplySlotMaterials(GameObject modelRoot, Dictionary<string, Material> slotPalette, Material fallbackMat)
    {
        if (modelRoot == null) return;
        foreach (MeshRenderer mr in modelRoot.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material[] current = mr.sharedMaterials;
            Material[] mapped = new Material[current.Length];
            for (int i = 0; i < current.Length; i++)
            {
                string matName = current[i] != null ? current[i].name : "";
                Material chosen = fallbackMat;
                string matchedKey = null;
                foreach (var kv in slotPalette)
                {
                    if (matName.IndexOf(kv.Key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        chosen = kv.Value;
                        matchedKey = kv.Key;
                        break;
                    }
                }
                if (chosen != null && matchedKey != null && string.IsNullOrEmpty(chosen.name))
                {
                    chosen.name = matchedKey;
                }
                else if (chosen != null && matchedKey != null && !chosen.name.Contains(matchedKey))
                {
                    chosen.name = matchedKey;
                }
                mapped[i] = chosen;
            }
            mr.sharedMaterials = mapped;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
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

    public static void ConvertEntireScene(bool forceRebuild = false)
    {
        // Camera to 3D Perspective + enable Post Processing so Volume Profiles appear in Game View
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = false;
            cam.fieldOfView = 40f;
            Vector3 p = cam.transform.position;
            p.z = -14.5f;
            cam.transform.position = p;

            var camData = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            if (camData != null) camData.renderPostProcessing = true;
        }

        // Helicopter (uses the user's Blender HelicopterGame.obj!)
        GameObject heli = GameObject.Find("Helicopter");
        if (heli != null && (forceRebuild || heli.transform.Find(VisualRootName) == null))
            BuildHelicopter3D(heli.transform);

        // Chain & Magnet
        GameObject chain = GameObject.Find("Chain");
        if (chain != null)
        {
            if (forceRebuild || !HasExistingChainVisuals(chain.transform))
                BuildChain3D(chain.transform);
            else
                RebindExistingMagnetVisual(chain.transform);
        }

        // Ground Floor
        GameObject floor = GameObject.Find("Floor");
        if (floor != null && (forceRebuild || floor.transform.Find(VisualRootName) == null))
        {
            floor.transform.position = new Vector3(16.5f, -4.96f, 0f);
            floor.transform.localScale = new Vector3(68f, 1f, 1f);
            BuildGround3D(floor.transform);
        }

        // Smaller, tighter Yellow Build Pad
        GameObject buildPad = GameObject.Find("BuildPad");
        if (buildPad != null && (forceRebuild || buildPad.transform.Find(VisualRootName) == null))
        {
            if (Mathf.Abs(buildPad.transform.position.x) < 1.5f)
            {
                buildPad.transform.position = new Vector3(1.0f, -4.42f, 0f);
            }
            buildPad.transform.localScale = new Vector3(2.35f, 0.14f, 1f);
            BuildPad3D(buildPad.transform, new Color(0.98f, 0.86f, 0.28f, 1f), new Color(0.94f, 0.42f, 0.30f, 1f));
        }

        // Bigger Blue Supply / Construction Staging Site
        GameObject dropPad = GameObject.Find("DropZonePad");
        if (dropPad != null && (forceRebuild || dropPad.transform.Find(VisualRootName) == null))
        {
            dropPad.transform.position = new Vector3(-7.8f, -4.42f, 0f);
            dropPad.transform.localScale = new Vector3(8.8f, 0.14f, 1f);
            BuildConstructionSite3D(dropPad.transform);
        }

        // Obstacle Buildings
        GameObject obsL = GameObject.Find("ObstacleBuilding_Left");
        if (obsL != null && (forceRebuild || obsL.transform.Find(VisualRootName) == null))
        {
            obsL.transform.position = new Vector3(-13.8f, -1.46f, 0f);
            BuildObstacleBuilding3D(obsL.transform);
        }

        GameObject obsR = GameObject.Find("ObstacleBuilding_Right");
        if (obsR != null && (forceRebuild || obsR.transform.Find(VisualRootName) == null))
            BuildObstacleBuilding3D(obsR.transform);

        // Hide unused conveyor platform off-left
        GameObject sq = GameObject.Find("Square");
        if (sq != null && sq.transform.parent == null)
        {
            SpriteRenderer sr = sq.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
        }

        // Preserve user's BackgroundSkyline3D edits & newly added buildings unless forceRebuild is requested!
        if (forceRebuild || GameObject.Find("BackgroundSkyline3D") == null)
        {
            BuildBackgroundSkyline3D();
        }

        // Convert any newly added 3D models/primitives using incompatible 3D shaders (like URP/Lit) to CartoonToon3D so they render in URP 2D!
        FixIncompatible3DMaterialsInScene();

        // Ensure WeatherVisuals3D, ToonLightingController, CartoonVFXManager, and SkyCelestialBodies3D exist on GameSystems
        GameObject sys = GameObject.Find("GameSystems");
        if (sys != null)
        {
            if (sys.GetComponent<WeatherVisuals3D>() == null)
                sys.AddComponent<WeatherVisuals3D>();
            if (sys.GetComponent<ToonLightingController>() == null)
                sys.AddComponent<ToonLightingController>();
            if (sys.GetComponent<CartoonVFXManager>() == null)
                sys.AddComponent<CartoonVFXManager>();
            if (sys.GetComponent<SkyCelestialBodies3D>() == null)
                sys.AddComponent<SkyCelestialBodies3D>();
        }
    }

    private static bool HasExistingChainVisuals(Transform chainRoot)
    {
        for (int i = 0; i < chainRoot.childCount; i++)
        {
            if (chainRoot.GetChild(i).Find(VisualRootName) == null)
                return false;
        }
        return chainRoot.childCount > 0;
    }

    private static void RebindExistingMagnetVisual(Transform chainRoot)
    {
        for (int i = 0; i < chainRoot.childCount; i++)
        {
            Transform child = chainRoot.GetChild(i);
            RopeMagnet magnet = child.GetComponent<RopeMagnet>();
            if (magnet == null) continue;

            Transform vis = child.Find(VisualRootName);
            if (vis == null) continue;

            MeshRenderer mr = vis.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                int coreSlot = FindMaterialSlot(mr, "Core", 2);
                magnet.SetVisual3DRenderer(mr, coreSlot);
            }
        }
    }

    /// <summary>
    /// URP 2D Renderer does not draw standard 3D URP/Lit materials (they appear invisible).
    /// This swaps any incompatible 3D MeshRenderer materials in the active scene to Custom/CartoonToon3D
    /// while preserving their base color and main texture.
    /// </summary>
    public static int FixIncompatible3DMaterialsInScene()
    {
        int fixedCount = 0;
        Shader toonShader = GetToonShader();
        if (toonShader == null) return 0;

        MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        foreach (MeshRenderer mr in renderers)
        {
            if (mr == null) continue;
            Material[] mats = mr.sharedMaterials;
            bool changed = false;

            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null || m.shader == null) continue;

                string sName = m.shader.name;
                // Keep shaders that already support URP 2D rendering
                if (sName == "Custom/CartoonToon3D" ||
                    sName == "Custom/LowPoly3D" ||
                    sName.StartsWith("Universal Render Pipeline/2D/") ||
                    sName == "Universal Render Pipeline/Unlit" ||
                    sName.StartsWith("Sprites/"))
                {
                    continue;
                }

                // Preserve existing color & texture when upgrading to CartoonToon3D
                Color col = Color.white;
                if (m.HasProperty("_BaseColor")) col = m.GetColor("_BaseColor");
                else if (m.HasProperty("_Color")) col = m.GetColor("_Color");

                Texture2D tex = null;
                if (m.HasProperty("_BaseMap")) tex = m.GetTexture("_BaseMap") as Texture2D;
                else if (m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex") as Texture2D;

                mats[i] = CreateUniqueMaterial(col, null, 0.08f, 1.0f, tex);
                changed = true;
                fixedCount++;
            }

            if (changed)
            {
                mr.sharedMaterials = mats;
            }
        }

        return fixedCount;
    }

    public static void BuildHelicopter3D(Transform heli)
    {
        Transform root = PrepareVisualRoot(heli);

        // Helicopter root has scale (2, 2, 1) — compensate on Visual3D so child HelicopterModel rotates in uniform 3D space!
        root.localScale = new Vector3(0.56f, 0.56f, 1.12f);

        GameObject model = InstantiateModel(
            "Models/HelicopterGame",
            root,
            "HelicopterModel",
            new Vector3(0.03f, -0.03f, 0f),
            Vector3.one);

        Color yellow = new Color(0.97f, 0.78f, 0.15f, 1f);
        Color red = new Color(0.89f, 0.26f, 0.20f, 1f);
        Color darkSteel = new Color(0.20f, 0.23f, 0.29f, 1f);

        if (model != null)
        {
            Texture2D heliTex = Resources.Load<Texture2D>("Models/HelicopterTexture");
            Material heliMat = GetMaterial(
                heliTex != null ? Color.white : yellow,
                null,
                0.08f,
                1.25f,
                heliTex);

            foreach (MeshRenderer mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] mats = new Material[mr.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = heliMat;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // Mount cartoon spinning Main Rotor cleanly on top of the Blender engine cowling
            // (Unity flips OBJ X on import, so cowling sits at +X and tail sits at +X!)
            GameObject mainRotor = InstantiateModel(
                "Models/RotorBlades",
                model.transform,
                "MainRotor",
                new Vector3(0.12f, 0.48f, 0f),
                new Vector3(1.45f, 1.45f, 1.45f));

            if (mainRotor != null)
            {
                ApplySlotMaterials(mainRotor, new Dictionary<string, Material>
                {
                    { "Hub", GetMaterial(darkSteel, null, 0.14f, 1.0f) },
                    { "Blade", GetMaterial(new Color(0.24f, 0.27f, 0.34f, 1f), null, 0.12f, 0.9f) },
                    { "Accent", GetMaterial(red, null, 0.14f, 0.9f) }
                }, GetMaterial(darkSteel, null, 0.12f, 0.9f));

                SpinRotor3D spin = mainRotor.AddComponent<SpinRotor3D>();
                spin.axis = Vector3.up;
                spin.degreesPerSecond = 1140f;
            }

            // Mount cartoon spinning Tail Rotor right on the Blender tail fin hub
            GameObject tailRotor = InstantiateModel(
                "Models/TailRotor",
                model.transform,
                "TailRotor",
                new Vector3(1.33f, 0.32f, -0.05f),
                new Vector3(1.15f, 1.15f, 1.15f));

            if (tailRotor != null)
            {
                ApplySlotMaterials(tailRotor, new Dictionary<string, Material>
                {
                    { "Hub", GetMaterial(darkSteel, null, 0.14f, 0.85f) },
                    { "Blade", GetMaterial(darkSteel, null, 0.12f, 0.85f) },
                    { "Accent", GetMaterial(red, null, 0.14f, 0.85f) }
                }, GetMaterial(darkSteel, null, 0.12f, 0.85f));

                SpinRotor3D spin = tailRotor.AddComponent<SpinRotor3D>();
                spin.axis = Vector3.forward;
                spin.degreesPerSecond = 1520f;
            }
        }
        else
        {
            // Fallback primitive silhouette if OBJ hasn't imported yet
            CreatePart(root, "Fuselage", PrimitiveType.Cube, new Vector3(0.02f, 0.02f, 0f), new Vector3(0.52f, 0.28f, 0.56f), yellow);
        }
    }

    public static void BuildChain3D(Transform chainRoot)
    {
        Color linkMetal = new Color(0.32f, 0.36f, 0.44f, 1f);
        Color hazardYellow = new Color(0.98f, 0.88f, 0.36f, 1f);
        Color magnetSteel = new Color(0.26f, 0.30f, 0.38f, 1f);

        for (int i = 0; i < chainRoot.childCount; i++)
        {
            Transform child = chainRoot.GetChild(i);
            RopeMagnet magnet = child.GetComponent<RopeMagnet>();

            if (magnet != null)
            {
                Transform root = PrepareVisualRoot(child);
                // Magnet bar has localScale (0.8, 0.2, 1.0)
                GameObject magModel = InstantiateModel(
                    "Models/Electromagnet",
                    root,
                    "ElectromagnetModel",
                    new Vector3(0f, 0.25f, 0f),
                    new Vector3(0.95f, 2.35f, 0.76f));

                if (magModel != null)
                {
                    Material coreUnique = CreateUniqueMaterial(new Color(0.22f, 0.26f, 0.33f, 1f), Color.black, 0.22f, 1.0f);
                    ApplySlotMaterials(magModel, new Dictionary<string, Material>
                    {
                        { "Steel", GetMaterial(magnetSteel, null, 0.16f, 1.15f) },
                        { "Accent", GetMaterial(hazardYellow, null, 0.12f, 1.10f) },
                        { "Core", coreUnique }
                    }, GetMaterial(magnetSteel, null, 0.16f, 1.15f));

                    MeshRenderer mr = magModel.GetComponentInChildren<MeshRenderer>();
                    if (mr != null)
                    {
                        int coreSlot = FindMaterialSlot(mr, "Core", 2);
                        magnet.SetVisual3DRenderer(mr, coreSlot);
                    }
                }
                else
                {
                    GameObject core = CreatePart(root, "MagnetCore", PrimitiveType.Cube, Vector3.zero, Vector3.one, magnetSteel);
                    magnet.SetVisual3DRenderer(core.GetComponent<MeshRenderer>(), 0);
                }
            }
            else
            {
                Transform root = PrepareVisualRoot(child);
                // Chain links have parent localScale (0.1, 0.5..1.0, 1.0).
                // Compensate non-uniform X scale on Visual3D root first so 90-degree rotated links stay uniform!
                root.localScale = new Vector3(10f, 1f, 1f);
                float yRot = (i % 2 == 0) ? 0f : 90f;
                GameObject linkModel = InstantiateModel(
                    "Models/ChainLink",
                    root,
                    "ChainLinkModel",
                    Vector3.zero,
                    new Vector3(0.24f, 1.08f, 0.24f),
                    new Vector3(0f, yRot, 0f));

                if (linkModel != null)
                {
                    ApplySlotMaterials(linkModel, new Dictionary<string, Material>
                    {
                        { "Steel", GetMaterial(linkMetal, null, 0.18f, 0.95f) }
                    }, GetMaterial(linkMetal, null, 0.18f, 0.95f));
                }
                else
                {
                    CreatePart(root, "LinkRod", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.95f, 0.52f, 0.10f), linkMetal);
                }
            }
        }
    }

    public static void BuildGround3D(Transform floor)
    {
        Transform root = PrepareVisualRoot(floor);
        // Clean pastel asphalt street + soft curb + fresh pastel grassy park strip (zero harsh outlines)
        CreatePart(root, "AsphaltSlab", PrimitiveType.Cube, new Vector3(0f, 0f, 0.5f), new Vector3(1f, 1f, 6.2f), new Color(0.28f, 0.31f, 0.38f, 1f), null, null, 0f);
        CreatePart(root, "FrontCurb", PrimitiveType.Cube, new Vector3(0f, 0.48f, -2.4f), new Vector3(1f, 0.18f, 0.65f), new Color(0.64f, 0.68f, 0.74f, 1f), null, null, 0f);
        CreatePart(root, "BackParkStrip", PrimitiveType.Cube, new Vector3(0f, 0.05f, 5.4f), new Vector3(1f, 1.02f, 4.2f), new Color(0.42f, 0.76f, 0.48f, 1f), null, null, 0f);
    }

    public static void BuildPad3D(Transform pad, Color mainColor, Color accentColor)
    {
        Transform root = PrepareVisualRoot(pad);
        GameObject padModel = InstantiateModel("Models/ConstructionPad", root, "PadModel", Vector3.zero, Vector3.one);
        if (padModel != null)
        {
            ApplySlotMaterials(padModel, new Dictionary<string, Material>
            {
                { "Deck", GetMaterial(mainColor, null, 0.06f, 1.0f) },
                { "Trim", GetMaterial(new Color(0.28f, 0.32f, 0.40f, 1f), null, 0.06f, 1.0f) },
                { "Accent", GetMaterial(accentColor, accentColor * 0.10f, 0.12f, 0.9f) }
            }, GetMaterial(mainColor, null, 0.06f, 1.0f));
        }
        else
        {
            CreatePart(root, "PadBase", PrimitiveType.Cube, Vector3.zero, new Vector3(1f, 1.2f, 2.2f), mainColor);
        }
    }

    public static void BuildConstructionSite3D(Transform dropPad)
    {
        Transform root = PrepareVisualRoot(dropPad);

        // Compensate pad's non-uniform scale (8.8, 0.14, 1) so every construction prop uses clean 1:1 world units!
        Vector3 ps = dropPad.localScale;
        GameObject siteProps = new GameObject("SiteProps");
        siteProps.transform.SetParent(root, false);
        siteProps.transform.localPosition = Vector3.zero;
        siteProps.transform.localScale = new Vector3(
            ps.x > 0.01f ? 1f / ps.x : 1f,
            ps.y > 0.01f ? 1f / ps.y : 1f,
            ps.z > 0.01f ? 1f / ps.z : 1f);

        // 1. Wide earthy construction dirt/gravel staging yard + blue supply landing lane at z=0
        Color dirtColor = new Color(0.76f, 0.61f, 0.43f, 1f);
        Color dirtEdge = new Color(0.58f, 0.46f, 0.33f, 1f);
        Color blueLane = new Color(0.32f, 0.80f, 0.96f, 1f);
        Color curbWood = new Color(0.84f, 0.66f, 0.42f, 1f);

        CreatePart(siteProps.transform, "DirtYard", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.65f), new Vector3(9.2f, 0.14f, 4.4f), dirtColor, null, null, 0.85f);
        CreatePart(siteProps.transform, "DirtBorder", PrimitiveType.Cube, new Vector3(0f, -0.05f, 0.65f), new Vector3(9.5f, 0.10f, 4.65f), dirtEdge, null, null, 0.8f);
        // Blue supply drop landing strip along the z=0 play lane so drop target stays unmistakable
        CreatePart(siteProps.transform, "BlueLandingLane", PrimitiveType.Cube, new Vector3(0f, 0.03f, 0.0f), new Vector3(8.1f, 0.09f, 1.55f), blueLane, null, null, 0.9f);
        // Low wooden formwork timber rails framing the landing lane
        CreatePart(siteProps.transform, "FrontTimberCurb", PrimitiveType.Cube, new Vector3(0f, 0.06f, -0.84f), new Vector3(8.3f, 0.10f, 0.12f), curbWood, null, null, 0.7f);
        CreatePart(siteProps.transform, "BackTimberCurb", PrimitiveType.Cube, new Vector3(0f, 0.06f, 0.84f), new Vector3(8.3f, 0.10f, 0.12f), curbWood, null, null, 0.7f);

        // 2. Back timber retaining / shoring wall (3 sections spanning the yard at z = +2.6)
        Color woodPlank = new Color(0.82f, 0.63f, 0.42f, 1f);
        Color postSteel = new Color(0.34f, 0.38f, 0.46f, 1f);
        Color railYellow = new Color(0.98f, 0.86f, 0.34f, 1f);
        var fencePalette = new Dictionary<string, Material>
        {
            { "Wood", GetMaterial(woodPlank, null, 0.04f, 0.9f) },
            { "Post", GetMaterial(postSteel, null, 0.10f, 0.9f) },
            { "Rail", GetMaterial(railYellow, null, 0.08f, 0.9f) }
        };
        for (int i = 0; i < 3; i++)
        {
            float fx = -2.85f + i * 2.85f;
            GameObject fence = InstantiateModel("Models/TimberFence", siteProps.transform, $"TimberFence_{i}", new Vector3(fx, 0.02f, 2.55f), new Vector3(1.12f, 1.05f, 1.0f));
            ApplySlotMaterials(fence, fencePalette, GetMaterial(woodPlank, null, 0.04f, 0.9f));
        }

        // 3. Aesthetic Corrugated Shipping Containers (in background z > 1.3 so z=0 gameplay stays 100% clear)
        SpawnShippingContainer(siteProps.transform, "Container_Blue", new Vector3(-3.05f, 0.04f, 1.55f), new Vector3(0f, 10f, 0f), new Vector3(0.95f, 0.95f, 0.95f),
            new Color(0.30f, 0.66f, 0.94f, 1f));
        SpawnShippingContainer(siteProps.transform, "Container_RedTop", new Vector3(-2.75f, 1.02f, 1.70f), new Vector3(0f, -6f, 0f), new Vector3(0.88f, 0.88f, 0.88f),
            new Color(0.92f, 0.40f, 0.36f, 1f));
        SpawnShippingContainer(siteProps.transform, "Container_Green", new Vector3(3.15f, 0.04f, 1.60f), new Vector3(0f, -14f, 0f), new Vector3(0.92f, 0.92f, 0.92f),
            new Color(0.38f, 0.80f, 0.56f, 1f));

        // 4. Parked Cartoon Mini Excavator (matching helicopter's lemon-yellow & aqua glass!)
        GameObject exc = InstantiateModel("Models/MiniExcavator", siteProps.transform, "MiniExcavator", new Vector3(0.75f, 0.04f, 1.52f), new Vector3(0.95f, 0.95f, 0.95f), new Vector3(0f, 162f, 0f));
        if (exc != null)
        {
            ApplySlotMaterials(exc, new Dictionary<string, Material>
            {
                { "Body", GetMaterial(new Color(0.98f, 0.86f, 0.32f, 1f), null, 0.10f, 1.05f) },
                { "Track", GetMaterial(new Color(0.22f, 0.25f, 0.31f, 1f), null, 0.08f, 0.95f) },
                { "Steel", GetMaterial(new Color(0.36f, 0.41f, 0.50f, 1f), null, 0.15f, 0.95f) },
                { "Accent", GetMaterial(new Color(0.28f, 0.31f, 0.38f, 1f), null, 0.08f, 0.95f) },
                { "Glass", GetMaterial(new Color(0.46f, 0.92f, 0.95f, 1f), new Color(0.04f, 0.08f, 0.08f, 1f), 0.30f, 0f) },
                { "Beacon", GetMaterial(new Color(0.98f, 0.52f, 0.18f, 1f), new Color(0.28f, 0.12f, 0.02f, 1f), 0.20f, 0.7f) }
            }, GetMaterial(new Color(0.98f, 0.86f, 0.32f, 1f), null, 0.10f, 1.05f));
        }

        // 5. Timber & Steel Pipe Supply Stack
        GameObject stack = InstantiateModel("Models/SupplyStack", siteProps.transform, "SupplyStack", new Vector3(-0.95f, 0.04f, 1.48f), new Vector3(0.92f, 0.92f, 0.92f), new Vector3(0f, 12f, 0f));
        if (stack != null)
        {
            ApplySlotMaterials(stack, new Dictionary<string, Material>
            {
                { "Pallet", GetMaterial(new Color(0.68f, 0.50f, 0.32f, 1f), null, 0.04f, 0.85f) },
                { "Wood", GetMaterial(new Color(0.88f, 0.70f, 0.45f, 1f), null, 0.04f, 0.85f) },
                { "Crate", GetMaterial(new Color(0.78f, 0.58f, 0.36f, 1f), null, 0.04f, 0.9f) },
                { "Steel", GetMaterial(new Color(0.44f, 0.50f, 0.60f, 1f), null, 0.18f, 0.85f) }
            }, GetMaterial(woodPlank, null, 0.04f, 0.85f));
        }

        // 6. Foreground Safety Cones & Striped Hazard Barriers (at z = -1.25..-1.45, cleanly in front of drop lane)
        var conePalette = new Dictionary<string, Material>
        {
            { "Base", GetMaterial(new Color(0.24f, 0.27f, 0.33f, 1f), null, 0.06f, 0.85f) },
            { "Orange", GetMaterial(new Color(0.98f, 0.52f, 0.22f, 1f), null, 0.10f, 0.9f) },
            { "White", GetMaterial(new Color(0.97f, 0.98f, 1.0f, 1f), null, 0.08f, 0.85f) }
        };
        float[] coneXs = { -4.15f, -3.55f, 3.60f, 4.18f };
        for (int i = 0; i < coneXs.Length; i++)
        {
            GameObject cone = InstantiateModel("Models/SafetyCone", siteProps.transform, $"SafetyCone_{i}", new Vector3(coneXs[i], 0.04f, -1.22f), new Vector3(0.75f, 0.75f, 0.75f));
            ApplySlotMaterials(cone, conePalette, GetMaterial(new Color(0.98f, 0.52f, 0.22f, 1f), null, 0.10f, 0.9f));
        }

        var barrierPalette = new Dictionary<string, Material>
        {
            { "Steel", GetMaterial(new Color(0.30f, 0.34f, 0.42f, 1f), null, 0.10f, 0.9f) },
            { "White", GetMaterial(new Color(0.97f, 0.98f, 1.0f, 1f), null, 0.06f, 0.9f) },
            { "Orange", GetMaterial(new Color(0.98f, 0.48f, 0.20f, 1f), null, 0.08f, 0.9f) },
            { "Beacon", GetMaterial(new Color(0.99f, 0.82f, 0.24f, 1f), new Color(0.28f, 0.20f, 0.02f, 1f), 0.20f, 0.7f) }
        };
        GameObject bL = InstantiateModel("Models/HazardBarrier", siteProps.transform, "HazardBarrier_Left", new Vector3(-2.15f, 0.04f, -1.32f), new Vector3(0.85f, 0.85f, 0.85f), new Vector3(0f, 6f, 0f));
        ApplySlotMaterials(bL, barrierPalette, GetMaterial(Color.white, null, 0.06f, 0.9f));

        GameObject bR = InstantiateModel("Models/HazardBarrier", siteProps.transform, "HazardBarrier_Right", new Vector3(2.25f, 0.04f, -1.32f), new Vector3(0.85f, 0.85f, 0.85f), new Vector3(0f, -8f, 0f));
        ApplySlotMaterials(bR, barrierPalette, GetMaterial(Color.white, null, 0.06f, 0.9f));
    }

    private static void SpawnShippingContainer(Transform parent, string name, Vector3 pos, Vector3 euler, Vector3 scale, Color mainColor)
    {
        GameObject container = InstantiateModel("Models/ShippingContainer", parent, name, pos, scale, euler);
        if (container == null) return;

        Color frameCol = Color.Lerp(mainColor, new Color(0.14f, 0.16f, 0.22f, 1f), 0.28f);
        Color ribCol = Color.Lerp(mainColor, Color.white, 0.14f);
        Color steelCol = new Color(0.26f, 0.30f, 0.38f, 1f);

        ApplySlotMaterials(container, new Dictionary<string, Material>
        {
            { "Body", GetMaterial(mainColor, null, 0.08f, 1.05f) },
            { "Frame", GetMaterial(frameCol, null, 0.10f, 1.05f) },
            { "Rib", GetMaterial(ribCol, null, 0.08f, 0.65f) },
            { "Steel", GetMaterial(steelCol, null, 0.14f, 0.85f) }
        }, GetMaterial(mainColor, null, 0.08f, 1.05f));
    }

    public static void BuildObstacleBuilding3D(Transform building)
    {
        Transform root = PrepareVisualRoot(building);
        GameObject towerModel = InstantiateModel("Models/ObstacleTower", root, "ObstacleTowerModel", Vector3.zero, Vector3.one);
        if (towerModel != null)
        {
            Color wall = new Color(0.44f, 0.50f, 0.64f, 1f);
            Color trim = new Color(0.32f, 0.38f, 0.50f, 1f);
            Color accent = new Color(0.92f, 0.48f, 0.40f, 1f);
            Color winLit = new Color(0.54f, 0.90f, 0.94f, 1f);
            Color softInk = new Color(0.18f, 0.21f, 0.28f, 1f);

            ApplySlotMaterials(towerModel, new Dictionary<string, Material>
            {
                { "Wall", GetMaterial(wall, null, 0.04f, 1.1f, null, softInk) },
                { "Trim", GetMaterial(trim, null, 0.04f, 1.0f, null, softInk) },
                { "Accent", GetMaterial(accent, null, 0.06f, 1.0f, null, softInk) },
                { "WindowLit", GetMaterial(winLit, winLit * 0.12f, 0.25f, 0f) }
            }, GetMaterial(wall, null, 0.04f, 1.1f, null, softInk));
        }
        else
        {
            CreatePart(root, "TowerBody", PrimitiveType.Cube, Vector3.zero, new Vector3(1f, 1f, 3.2f), new Color(0.44f, 0.50f, 0.64f, 1f));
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
        // Soft pastel atmospheric skyline so foreground helicopter & towers pop!
        Color[] palette =
        {
            new Color(0.56f, 0.67f, 0.80f, 1f),
            new Color(0.50f, 0.61f, 0.75f, 1f),
            new Color(0.60f, 0.68f, 0.80f, 1f)
        };
        Color trimCol = new Color(0.44f, 0.54f, 0.68f, 1f);
        Color winCol = new Color(0.76f, 0.90f, 0.96f, 1f);
        Color bgInk = new Color(0.32f, 0.40f, 0.52f, 1f);

        float[] heights = { 7.5f, 12f, 6f, 14.5f, 9f, 12.5f, 7f, 15.5f, 9.5f, 11f, 8f, 13.5f, 8.5f, 12f, 10f };
        for (int i = 0; i < heights.Length; i++)
        {
            float x = -15f + i * 4.7f;
            float h = heights[i];
            float z = (i % 2 == 0) ? 8.0f : 12.0f;
            float w = (i % 3 == 0) ? 3.5f : 2.7f;
            Color wall = palette[i % palette.Length];

            GameObject bg = InstantiateModel(
                "Models/ObstacleTower",
                skyline.transform,
                $"BgTower_{i}",
                new Vector3(x, -4.5f + h * 0.5f, z),
                new Vector3(w, h, 1.1f));

            if (bg != null)
            {
                ApplySlotMaterials(bg, new Dictionary<string, Material>
                {
                    { "Wall", GetMaterial(wall, null, 0f, 0.75f, null, bgInk) },
                    { "Trim", GetMaterial(trimCol, null, 0f, 0.75f, null, bgInk) },
                    { "Accent", GetMaterial(trimCol, null, 0f, 0.75f, null, bgInk) },
                    { "WindowLit", GetMaterial(winCol, winCol * 0.06f, 0f, 0f) }
                }, GetMaterial(wall, null, 0f, 0.75f, null, bgInk));
            }
            else
            {
                CreatePart(skyline.transform, $"BgBuilding_{i}", PrimitiveType.Cube, new Vector3(x, -4.5f + h * 0.5f, z), new Vector3(w, h, 3.0f), wall, null, null, 0.7f);
            }
        }
    }

    public static MeshRenderer BuildFloorBlock3D(
        Transform blockTransform,
        BlockColorType type,
        out int wallMaterialIndex,
        out GameObject crackOverlay)
    {
        Transform root = PrepareVisualRoot(blockTransform);
        wallMaterialIndex = 0;

        string modelPath = type switch
        {
            BlockColorType.Green => "Models/FloorBlock_Standard",
            BlockColorType.Red => "Models/FloorBlock_Heavy",
            BlockColorType.Yellow => "Models/FloorBlock_Fragile",
            _ => "Models/FloorBlock_Standard"
        };

        Color wallColor = FloorBlock.GetDisplayColor(type);
        Color trimColor = Color.Lerp(wallColor, Color.white, 0.28f);
        // Mint/aqua cartoon glass matching the helicopter's windshield!
        Color glassColor = type == BlockColorType.Yellow
            ? new Color(0.52f, 0.94f, 0.96f, 1f)
            : new Color(0.42f, 0.88f, 0.92f, 1f);
        Color steelColor = new Color(0.30f, 0.35f, 0.44f, 1f);
        Color accentColor = type == BlockColorType.Yellow
            ? new Color(0.94f, 0.42f, 0.36f, 1f)
            : new Color(0.94f, 0.96f, 0.98f, 1f);

        GameObject model = InstantiateModel(modelPath, root, "FloorBlockModel", Vector3.zero, Vector3.one);
        MeshRenderer mr = null;

        if (model != null)
        {
            Material wallUnique = CreateUniqueMaterial(wallColor, null, 0.05f, 1.2f);
            ApplySlotMaterials(model, new Dictionary<string, Material>
            {
                { "Wall", wallUnique },
                { "Trim", GetMaterial(trimColor, null, 0.05f, 1.0f) },
                { "Glass", GetMaterial(glassColor, glassColor * 0.08f, 0.30f, 0f) },
                { "Steel", GetMaterial(steelColor, null, 0.14f, 1.1f) },
                { "Accent", GetMaterial(accentColor, null, 0.08f, 0.95f) }
            }, wallUnique);

            mr = model.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                wallMaterialIndex = FindMaterialSlot(mr, "Wall", 0);
            }
        }
        else
        {
            GameObject fallback = CreatePart(root, "BlockBody", PrimitiveType.Cube, Vector3.zero, new Vector3(0.64f, 0.34f, 1.1f), wallColor);
            mr = fallback.GetComponent<MeshRenderer>();
        }

        // 3D Crack overlay (enabled when fragile Yellow block cracks)
        crackOverlay = new GameObject("CrackOverlay");
        crackOverlay.transform.SetParent(root, false);
        Color crackColor = new Color(0.12f, 0.13f, 0.18f, 1f);
        CreatePart(crackOverlay.transform, "CrackA", PrimitiveType.Cube, new Vector3(-0.05f, 0.02f, -0.57f), new Vector3(0.26f, 0.024f, 0.02f), crackColor, new Vector3(0f, 0f, 34f), null, 0f);
        CreatePart(crackOverlay.transform, "CrackB", PrimitiveType.Cube, new Vector3(0.06f, -0.03f, -0.57f), new Vector3(0.22f, 0.024f, 0.02f), crackColor, new Vector3(0f, 0f, -28f), null, 0f);
        crackOverlay.SetActive(false);

        return mr;
    }

    public static GameObject BuildParachute3D(Transform blockTransform)
    {
        // Block has scale (2, 2, 1), so scale Z=2x X/Y for a uniform round cartoon canopy!
        GameObject parachute = InstantiateModel(
            "Models/ParachuteCanopy",
            blockTransform,
            "Parachute3D",
            new Vector3(0f, 0.38f, 0f),
            new Vector3(0.95f, 0.95f, 1.90f));

        if (parachute != null)
        {
            ApplySlotMaterials(parachute, new Dictionary<string, Material>
            {
                { "CanopyA", GetMaterial(new Color(0.98f, 0.98f, 1.0f, 1f), null, 0.05f, 1.0f) },
                { "CanopyB", GetMaterial(new Color(0.94f, 0.42f, 0.36f, 1f), null, 0.05f, 1.0f) },
                { "Under", GetMaterial(new Color(0.78f, 0.82f, 0.88f, 1f), null, 0f, 0f) },
                { "Cord", GetMaterial(new Color(0.24f, 0.27f, 0.34f, 1f), null, 0f, 0.6f) }
            }, GetMaterial(Color.white, null, 0.05f, 1.0f));
            return parachute;
        }

        // Fallback
        GameObject fb = new GameObject("Parachute3D");
        fb.transform.SetParent(blockTransform, false);
        fb.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        CreatePart(fb.transform, "Canopy", PrimitiveType.Sphere, new Vector3(0f, 0.18f, 0f), new Vector3(0.70f, 0.32f, 1.40f), Color.white);
        return fb;
    }

    public static GameObject SpawnCargoPlane3D(Vector3 startPos, bool flyRight)
    {
        GameObject root = new GameObject("CargoPlaneFlyby");
        root.transform.position = startPos;
        Vector3 scale = new Vector3(flyRight ? 1.55f : -1.55f, 1.55f, 1.55f);

        GameObject model = InstantiateModel("Models/CargoPlane", root.transform, "CargoPlaneModel", Vector3.zero, scale);
        if (model != null)
        {
            ApplySlotMaterials(model, new Dictionary<string, Material>
            {
                { "Body", GetMaterial(new Color(0.97f, 0.97f, 0.99f, 1f), null, 0.08f, 1.15f) },
                { "Accent", GetMaterial(new Color(0.94f, 0.42f, 0.36f, 1f), null, 0.08f, 1.15f) },
                { "Glass", GetMaterial(new Color(0.46f, 0.92f, 0.96f, 1f), null, 0.32f, 0.7f) },
                { "Steel", GetMaterial(new Color(0.30f, 0.34f, 0.42f, 1f), null, 0.12f, 1.0f) }
            }, GetMaterial(Color.white, null, 0.08f, 1.15f));
        }

        CargoPlaneFlyby flyby = root.AddComponent<CargoPlaneFlyby>();
        flyby.speed = flyRight ? 10.5f : -10.5f;
        flyby.lifetime = 6.5f;
        return root;
    }

    public static GameObject SpawnCloud3D(Transform parent, Vector3 pos, float scale)
    {
        GameObject model = InstantiateModel("Models/CartoonCloud", parent, "CartoonCloud", pos, Vector3.one * scale);
        if (model != null)
        {
            Color cloudInk = new Color(0.48f, 0.58f, 0.70f, 1f);
            Material mat = CreateUniqueMaterial(new Color(0.98f, 0.99f, 1.0f, 1f), null, 0f, 0.7f, null, cloudInk);
            ApplySlotMaterials(model, new Dictionary<string, Material> { { "Cloud", mat } }, mat);
        }
        return model;
    }

    private static int FindMaterialSlot(MeshRenderer mr, string keyword, int fallbackIndex)
    {
        Material[] mats = mr.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] != null && mats[i].name.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return i;
        }
        return Mathf.Clamp(fallbackIndex, 0, Mathf.Max(0, mats.Length - 1));
    }
}
