using System.Collections.Generic;
using UnityEngine;

public class CartoonVFXManager : MonoBehaviour
{
    public static CartoonVFXManager Instance { get; private set; }

    private struct AnimatedPiece
    {
        public Transform tr;
        public Vector3 velocity;
        public Vector3 angularVelocity;
        public Vector3 startScale;
        public Vector3 endScale;
        public float gravity;
        public float drag;
        public float age;
        public float lifetime;
    }

    private struct FloatingPopup
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float age;
        public float lifetime;
        public int fontSize;
    }

    private readonly List<AnimatedPiece> activePieces = new List<AnimatedPiece>();
    private readonly List<FloatingPopup> popups = new List<FloatingPopup>();

    private Transform vfxRoot;

    private GUIStyle popupStyle;
    private GUIStyle popupShadowStyle;

    void Awake()
    {
        Instance = this;
        vfxRoot = new GameObject("CartoonVFX_Runtime").transform;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (vfxRoot != null) Destroy(vfxRoot.gameObject);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        UpdateAnimatedPieces(dt);
        UpdatePopups(dt);
    }

    private void UpdateAnimatedPieces(float dt)
    {
        for (int i = activePieces.Count - 1; i >= 0; i--)
        {
            AnimatedPiece p = activePieces[i];
            if (p.tr == null)
            {
                activePieces.RemoveAt(i);
                continue;
            }

            p.age += dt;
            if (p.age >= p.lifetime)
            {
                Destroy(p.tr.gameObject);
                activePieces.RemoveAt(i);
                continue;
            }

            float t = p.age / p.lifetime;
            p.velocity.y -= p.gravity * dt;
            if (p.drag > 0f)
            {
                p.velocity *= Mathf.Clamp01(1f - p.drag * dt);
            }

            p.tr.position += p.velocity * dt;
            if (p.angularVelocity.sqrMagnitude > 0.001f)
            {
                p.tr.Rotate(p.angularVelocity * dt, Space.Self);
            }

            // Smooth pop-in then shrink-out
            float scaleT = t < 0.18f
                ? Mathf.SmoothStep(0f, 1f, t / 0.18f)
                : 1f;
            Vector3 targetScale = Vector3.Lerp(p.startScale, p.endScale, t);
            p.tr.localScale = targetScale * Mathf.Max(0.01f, scaleT);

            activePieces[i] = p;
        }
    }

    private void UpdatePopups(float dt)
    {
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            FloatingPopup pop = popups[i];
            pop.age += dt;
            if (pop.age >= pop.lifetime)
            {
                popups.RemoveAt(i);
                continue;
            }
            pop.worldPos += Vector3.up * (1.25f * dt);
            popups[i] = pop;
        }
    }

    // 1. Landing Dust Puffs (low-poly white spheres popping from bottom corners; bigger for Red heavy blocks)
    public void SpawnLandingDust(Vector3 bottomCenter, float blockHalfWidth, bool isHeavy)
    {
        int puffsPerSide = isHeavy ? 5 : 3;
        float sizeScale = isHeavy ? 1.55f : 1.0f;
        Color puffLight = new Color(0.96f, 0.96f, 0.98f, 1f);
        Color puffWarm = new Color(0.92f, 0.88f, 0.80f, 1f);

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < puffsPerSide; i++)
            {
                Vector3 spawnPos = bottomCenter + new Vector3(
                    side * (blockHalfWidth * Random.Range(0.55f, 1.02f)),
                    Random.Range(0.02f, 0.12f),
                    Random.Range(-0.28f, 0.28f));

                float r = Random.Range(0.16f, 0.28f) * sizeScale;
                Color col = (i % 2 == 0) ? puffLight : puffWarm;
                GameObject puff = SpawnVfxPrimitive("DustPuff", PrimitiveType.Sphere, spawnPos, Vector3.one * r, col, Color.black, 0.6f);

                activePieces.Add(new AnimatedPiece
                {
                    tr = puff.transform,
                    velocity = new Vector3(
                        side * Random.Range(0.8f, 2.2f) * (isHeavy ? 1.35f : 1f),
                        Random.Range(0.45f, 1.4f) * (isHeavy ? 1.25f : 1f),
                        Random.Range(-0.4f, 0.4f)),
                    angularVelocity = Random.insideUnitSphere * 120f,
                    startScale = Vector3.one * (r * 1.15f),
                    endScale = Vector3.one * 0.01f,
                    gravity = 0.6f,
                    drag = 2.8f,
                    age = 0f,
                    lifetime = Random.Range(0.35f, 0.58f)
                });
            }
        }
    }

    // 2. Magnet Grab Ring & Cartoon Sparks
    public void SpawnMagnetGrabEffect(Vector3 grabPoint)
    {
        Color ringCol = new Color(0.30f, 0.94f, 0.82f, 1f);
        GameObject ring = SpawnVfxPrimitive(
            "GrabRing",
            PrimitiveType.Cylinder,
            grabPoint + new Vector3(0f, 0f, -0.05f),
            new Vector3(0.35f, 0.03f, 0.35f),
            ringCol,
            ringCol * 0.55f,
            0.0f);

        activePieces.Add(new AnimatedPiece
        {
            tr = ring.transform,
            velocity = Vector3.zero,
            angularVelocity = new Vector3(0f, 240f, 0f),
            startScale = new Vector3(0.45f, 0.045f, 0.45f),
            endScale = new Vector3(1.55f, 0.004f, 1.55f),
            gravity = 0f,
            drag = 0f,
            age = 0f,
            lifetime = 0.28f
        });

        Color sparkYellow = new Color(1.0f, 0.88f, 0.26f, 1f);
        Color sparkCyan = new Color(0.38f, 0.96f, 1.0f, 1f);
        for (int i = 0; i < 8; i++)
        {
            float angle = (i / 8f) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
            Vector3 dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.65f + 0.25f, Random.Range(-0.35f, 0.35f));
            Color c = (i % 2 == 0) ? sparkYellow : sparkCyan;
            GameObject spark = SpawnVfxPrimitive("MagnetSpark", PrimitiveType.Cube, grabPoint, Vector3.one * 0.11f, c, c * 0.6f, 0.0f);

            activePieces.Add(new AnimatedPiece
            {
                tr = spark.transform,
                velocity = dir * Random.Range(2.2f, 4.2f),
                angularVelocity = Random.insideUnitSphere * 420f,
                startScale = new Vector3(0.14f, 0.07f, 0.07f),
                endScale = Vector3.one * 0.005f,
                gravity = 5.5f,
                drag = 2.0f,
                age = 0f,
                lifetime = Random.Range(0.24f, 0.40f)
            });
        }
    }

    // 3. Perfect Placement Golden Seam Flash & Floating Text
    public void SpawnPerfectPlacementPop(Vector3 seamCenter, int pointsEarned, int tipMultiplier)
    {
        Color gold = new Color(1.0f, 0.84f, 0.18f, 1f);
        GameObject seamFlash = SpawnVfxPrimitive(
            "PerfectSeamRing",
            PrimitiveType.Cube,
            seamCenter + new Vector3(0f, 0f, -0.08f),
            new Vector3(1.35f, 0.09f, 1.22f),
            gold,
            gold * 0.65f,
            0.0f);

        activePieces.Add(new AnimatedPiece
        {
            tr = seamFlash.transform,
            velocity = Vector3.zero,
            angularVelocity = Vector3.zero,
            startScale = new Vector3(1.35f, 0.10f, 1.22f),
            endScale = new Vector3(1.95f, 0.008f, 1.55f),
            gravity = 0f,
            drag = 0f,
            age = 0f,
            lifetime = 0.34f
        });

        for (int i = 0; i < 8; i++)
        {
            float side = (i < 4) ? -1f : 1f;
            Vector3 p = seamCenter + new Vector3(side * Random.Range(0.35f, 0.72f), 0.04f, Random.Range(-0.4f, 0.4f));
            GameObject starSpark = SpawnVfxPrimitive("GoldSpark", PrimitiveType.Cube, p, Vector3.one * 0.11f, gold, gold * 0.6f, 0.4f);

            activePieces.Add(new AnimatedPiece
            {
                tr = starSpark.transform,
                velocity = new Vector3(side * Random.Range(0.9f, 2.5f), Random.Range(1.4f, 3.0f), Random.Range(-0.5f, 0.5f)),
                angularVelocity = Random.insideUnitSphere * 360f,
                startScale = Vector3.one * 0.12f,
                endScale = Vector3.one * 0.01f,
                gravity = 4.2f,
                drag = 1.2f,
                age = 0f,
                lifetime = Random.Range(0.45f, 0.70f)
            });
        }

        string label = tipMultiplier > 1
            ? $"+{pointsEarned} PERFECT!  (x{tipMultiplier} TIP!)"
            : $"+{pointsEarned} PERFECT!";
        SpawnFloatingText(seamCenter + Vector3.up * 0.55f, label, gold, 18, 1.25f);
    }

    // 4. Fragile Yellow Floor Shatter Burst (tumbling yellow & aqua cartoon shards)
    public void SpawnFragileShatter(Vector3 center)
    {
        Color yellowFrame = new Color(0.98f, 0.88f, 0.42f, 1f);
        Color aquaGlass = new Color(0.52f, 0.94f, 0.98f, 1f);
        Color coralTrim = new Color(0.94f, 0.42f, 0.36f, 1f);

        for (int i = 0; i < 10; i++)
        {
            Color col = (i % 3 == 0) ? yellowFrame : ((i % 3 == 1) ? aquaGlass : coralTrim);
            Vector3 offset = new Vector3(Random.Range(-0.48f, 0.48f), Random.Range(-0.22f, 0.22f), Random.Range(-0.35f, 0.35f));
            Vector3 shardScale = new Vector3(Random.Range(0.16f, 0.30f), Random.Range(0.12f, 0.24f), Random.Range(0.14f, 0.28f));

            GameObject shard = SpawnVfxPrimitive("FragileShard", PrimitiveType.Cube, center + offset, shardScale, col, col * 0.12f, 0.9f);
            activePieces.Add(new AnimatedPiece
            {
                tr = shard.transform,
                velocity = new Vector3(
                    offset.x * 5.2f + Random.Range(-1.4f, 1.4f),
                    Random.Range(2.2f, 5.2f),
                    Random.Range(-1.8f, 1.8f)),
                angularVelocity = new Vector3(Random.Range(-420f, 420f), Random.Range(-420f, 420f), Random.Range(-420f, 420f)),
                startScale = shardScale,
                endScale = Vector3.one * 0.01f,
                gravity = 11.5f,
                drag = 0.5f,
                age = 0f,
                lifetime = Random.Range(0.65f, 1.05f)
            });
        }

        SpawnFloatingText(center + Vector3.up * 0.45f, "SHATTERED!", new Color(1.0f, 0.44f, 0.38f, 1f), 17, 1.15f);
    }

    // 5. Order Complete Celebration (cartoon confetti burst + green flare + floating banner)
    public void SpawnOrderCompleteCelebration(Vector3 towerTopPos, int reward)
    {
        Color[] confettiColors =
        {
            new Color(0.36f, 0.92f, 0.56f, 1f),
            new Color(1.0f, 0.85f, 0.22f, 1f),
            new Color(0.38f, 0.88f, 0.98f, 1f),
            new Color(0.96f, 0.42f, 0.38f, 1f),
            new Color(0.98f, 0.98f, 1.0f, 1f)
        };

        // Green celebration flare ring
        Color greenFlare = new Color(0.32f, 0.94f, 0.56f, 1f);
        GameObject flare = SpawnVfxPrimitive("OrderFlare", PrimitiveType.Cylinder, towerTopPos, new Vector3(0.8f, 0.05f, 0.8f), greenFlare, greenFlare * 0.6f, 0f);
        activePieces.Add(new AnimatedPiece
        {
            tr = flare.transform,
            velocity = Vector3.up * 0.4f,
            angularVelocity = Vector3.zero,
            startScale = new Vector3(1.1f, 0.06f, 1.1f),
            endScale = new Vector3(3.2f, 0.01f, 3.2f),
            gravity = 0f,
            drag = 0f,
            age = 0f,
            lifetime = 0.48f
        });

        // 26 fluttering cartoon confetti pieces
        for (int i = 0; i < 26; i++)
        {
            Color c = confettiColors[i % confettiColors.Length];
            Vector3 start = towerTopPos + new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0f, 0.5f), Random.Range(-0.4f, 0.4f));
            Vector3 sz = new Vector3(Random.Range(0.14f, 0.24f), Random.Range(0.06f, 0.12f), Random.Range(0.14f, 0.22f));
            GameObject conf = SpawnVfxPrimitive("Confetti", PrimitiveType.Cube, start, sz, c, c * 0.22f, 0.5f);

            activePieces.Add(new AnimatedPiece
            {
                tr = conf.transform,
                velocity = new Vector3(Random.Range(-3.4f, 3.4f), Random.Range(3.2f, 6.8f), Random.Range(-1.8f, 1.8f)),
                angularVelocity = new Vector3(Random.Range(-480f, 480f), Random.Range(-480f, 480f), Random.Range(-480f, 480f)),
                startScale = sz,
                endScale = Vector3.one * 0.01f,
                gravity = 5.2f,
                drag = 1.6f,
                age = 0f,
                lifetime = Random.Range(1.0f, 1.65f)
            });
        }

        SpawnFloatingText(towerTopPos + Vector3.up * 0.9f, $"ORDER COMPLETE!  +{reward}", greenFlare, 21, 1.8f);
    }

    public void SpawnFloatingText(Vector3 worldPos, string text, Color color, int fontSize = 17, float lifetime = 1.2f)
    {
        popups.Add(new FloatingPopup
        {
            worldPos = worldPos,
            text = text,
            color = color,
            age = 0f,
            lifetime = lifetime,
            fontSize = fontSize
        });
    }

    private GameObject SpawnVfxPrimitive(string name, PrimitiveType type, Vector3 worldPos, Vector3 scale, Color color, Color emission, float outlinePx)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(vfxRoot, false);
        obj.transform.position = worldPos;
        obj.transform.localScale = scale;

        Collider c = obj.GetComponent<Collider>();
        if (c != null) Destroy(c);

        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = Placeholder3DBuilder.GetMaterial(color, emission, 0.10f, outlinePx);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        return obj;
    }

    void OnGUI()
    {
        if (popups.Count == 0) return;
        Camera cam = Camera.main;
        if (cam == null) return;

        if (popupStyle == null)
        {
            popupStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            popupShadowStyle = new GUIStyle(popupStyle);
        }

        for (int i = 0; i < popups.Count; i++)
        {
            FloatingPopup pop = popups[i];
            Vector3 screen = cam.WorldToScreenPoint(pop.worldPos);
            if (screen.z < 0f) continue;

            float alpha = 1f - Mathf.SmoothStep(0.55f, 1f, pop.age / pop.lifetime);
            float sx = screen.x;
            float sy = Screen.height - screen.y;

            popupStyle.fontSize = pop.fontSize;
            popupShadowStyle.fontSize = pop.fontSize;

            Rect r = new Rect(sx - 180f, sy - 20f, 360f, 40f);
            Rect rShadow = new Rect(r.x + 2f, r.y + 2f, r.width, r.height);

            popupShadowStyle.normal.textColor = new Color(0.05f, 0.06f, 0.09f, alpha * 0.9f);
            GUI.Label(rShadow, pop.text, popupShadowStyle);

            popupStyle.normal.textColor = new Color(pop.color.r, pop.color.g, pop.color.b, alpha);
            GUI.Label(r, pop.text, popupStyle);
        }
    }
}
