using System;
using UnityEngine;

public enum BlockColorType
{
    Green,  // Standard
    Red,    // Heavy
    Yellow  // Fragile
}

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
public class FloorBlock : MonoBehaviour
{
    [Header("Block Type")]
    [SerializeField] private BlockColorType blockType = BlockColorType.Green;

    [Header("Physics Profiles")]
    [SerializeField] private float greenMass = 10f;
    [SerializeField] private float redHeavyMass = 26f;
    [SerializeField] private float yellowFragileMass = 7f;

    [Header("Fragile Settings (Yellow)")]
    [SerializeField] private float crackImpactSpeed = 4.5f;
    [SerializeField] private float breakImpactSpeed = 7.5f;

    [Header("Initial Air-Drop (Parachute)")]
    [SerializeField] private float initialDropGravityScale = 0.2f;
    [SerializeField] private float initialDropLinearDamping = 2.8f;

    public BlockColorType BlockType => blockType;
    public bool IsHeld { get; private set; }
    public bool IsCracked { get; private set; }
    public bool WasStacked { get; set; }
    public bool IsCompletedTowerBlock { get; set; }
    public bool IsInitialDropping { get; private set; }
    public Rigidbody2D Rb { get; private set; }

    public static event Action<FloorBlock> OnFragileBlockBroken;
    public static event Action<FloorBlock> OnBlockSpawned;
    public static event Action<FloorBlock> OnBlockDestroyed;

    private SpriteRenderer spriteRenderer;
    private Collider2D col;
    private PhysicsMaterial2D runtimeMat;
    private float spawnGraceTime = 1.2f;
    private float spawnTimer;
    private Color baseColor;
    private GameObject parachuteVisual;

    private static Sprite neutralBlockSprite;
    private static Sprite parachuteSprite;

    void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = GetOrCreateNeutralSprite();
        }

        runtimeMat = new PhysicsMaterial2D("BlockMat_Runtime")
        {
            friction = 0.65f,
            bounciness = 0.02f
        };
        col.sharedMaterial = runtimeMat;
    }

    private static Sprite GetOrCreateNeutralSprite()
    {
        if (neutralBlockSprite != null) return neutralBlockSprite;

        const int w = 64;
        const int h = 34;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point
        };

        Color fill = Color.white;
        Color border = new Color(0.18f, 0.18f, 0.22f, 1f);
        Color window = new Color(0.82f, 0.90f, 0.96f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool isBorder = x < 2 || x >= w - 2 || y < 2 || y >= h - 2;
                bool isWindow = (y >= 9 && y <= 24) && ((x >= 10 && x <= 24) || (x >= 39 && x <= 53));
                tex.SetPixel(x, y, isBorder ? border : (isWindow ? window : fill));
            }
        }
        tex.Apply();

        neutralBlockSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        return neutralBlockSprite;
    }

    void Start()
    {
        spawnTimer = spawnGraceTime;
        ApplyTypeProfile();
        BeginInitialDrop();
        OnBlockSpawned?.Invoke(this);
    }

    private void BeginInitialDrop()
    {
        IsInitialDropping = true;
        if (Rb != null)
        {
            Rb.gravityScale = initialDropGravityScale;
            Rb.linearDamping = initialDropLinearDamping;
        }
        CreateParachuteVisual();
    }

    private void EndInitialDrop()
    {
        if (!IsInitialDropping) return;
        IsInitialDropping = false;

        if (Rb != null)
        {
            Rb.gravityScale = 1f;
            Rb.linearDamping = 0f;
        }

        if (parachuteVisual != null)
        {
            Destroy(parachuteVisual);
            parachuteVisual = null;
        }
    }

    private void CreateParachuteVisual()
    {
        if (parachuteVisual != null) return;

        parachuteVisual = new GameObject("Parachute");
        parachuteVisual.transform.SetParent(transform, false);
        parachuteVisual.transform.localPosition = new Vector3(0f, 0.36f, 0f);

        SpriteRenderer sr = parachuteVisual.AddComponent<SpriteRenderer>();
        sr.sprite = GetOrCreateParachuteSprite();
        sr.sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder - 1 : 0;
    }

    private static Sprite GetOrCreateParachuteSprite()
    {
        if (parachuteSprite != null) return parachuteSprite;

        const int w = 48;
        const int h = 36;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point
        };

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color canopy = new Color(0.95f, 0.96f, 0.98f, 0.95f);
        Color stripe = new Color(0.88f, 0.35f, 0.25f, 0.95f);
        Color cord = new Color(0.22f, 0.24f, 0.28f, 0.9f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color px = clear;
                // Semi-circle canopy in top half (y >= 16)
                if (y >= 16)
                {
                    float dx = (x - w * 0.5f) / (w * 0.46f);
                    float dy = (y - 16f) / (h - 17f);
                    if (dx * dx + dy * dy <= 1f)
                    {
                        px = (Mathf.Abs(x - w / 2) < 6) ? stripe : canopy;
                    }
                }
                else
                {
                    // Two angled cords from canopy edges to block top
                    float t = y / 16f;
                    int leftX = Mathf.RoundToInt(Mathf.Lerp(16f, 5f, t));
                    int rightX = Mathf.RoundToInt(Mathf.Lerp(32f, 43f, t));
                    if (Mathf.Abs(x - leftX) <= 1 || Mathf.Abs(x - rightX) <= 1)
                    {
                        px = cord;
                    }
                }
                tex.SetPixel(x, y, px);
            }
        }
        tex.Apply();

        parachuteSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.1f), 100f);
        return parachuteSprite;
    }

    void Update()
    {
        if (spawnTimer > 0f)
        {
            spawnTimer -= Time.deltaTime;
        }
    }

    void OnDestroy()
    {
        OnBlockDestroyed?.Invoke(this);
    }

    public void Initialize(BlockColorType type)
    {
        blockType = type;
        ApplyTypeProfile();
    }

    private void ApplyTypeProfile()
    {
        switch (blockType)
        {
            case BlockColorType.Green:
                Rb.mass = greenMass;
                baseColor = new Color(0.24f, 0.72f, 0.45f, 1f);
                break;
            case BlockColorType.Red:
                Rb.mass = redHeavyMass;
                baseColor = new Color(0.84f, 0.28f, 0.28f, 1f);
                break;
            case BlockColorType.Yellow:
                Rb.mass = yellowFragileMass;
                baseColor = new Color(0.95f, 0.80f, 0.24f, 1f);
                break;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = IsCracked ? baseColor * 0.65f : baseColor;
        }
    }

    public void SetHeld(bool held)
    {
        IsHeld = held;
        if (held)
        {
            EndInitialDrop();
        }
    }

    public void SetFriction(float friction)
    {
        if (runtimeMat == null) return;
        runtimeMat.friction = friction;
        // Re-assign so Box2D picks up the updated friction immediately
        col.sharedMaterial = runtimeMat;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (IsInitialDropping)
        {
            // Ignore mid-air brushes with other parachuting blocks so they keep floating down
            FloorBlock otherBlock = collision.gameObject.GetComponent<FloorBlock>();
            if (otherBlock != null && otherBlock.IsInitialDropping)
                return;

            EndInitialDrop();
            return; // Soft parachute landing shouldn't shatter yellow blocks
        }

        if (blockType != BlockColorType.Yellow) return;
        if (spawnTimer > 0f) return;

        float impact = collision.relativeVelocity.magnitude;
        if (impact >= breakImpactSpeed || (IsCracked && impact >= crackImpactSpeed))
        {
            Shatter();
        }
        else if (impact >= crackImpactSpeed)
        {
            IsCracked = true;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor * 0.65f;
            }
        }
    }

    private void Shatter()
    {
        OnFragileBlockBroken?.Invoke(this);
        Destroy(gameObject);
    }

    public static Color GetDisplayColor(BlockColorType type)
    {
        return type switch
        {
            BlockColorType.Green => new Color(0.24f, 0.72f, 0.45f, 1f),
            BlockColorType.Red => new Color(0.84f, 0.28f, 0.28f, 1f),
            BlockColorType.Yellow => new Color(0.95f, 0.80f, 0.24f, 1f),
            _ => Color.white
        };
    }

    public static string GetTypeLabel(BlockColorType type)
    {
        return type switch
        {
            BlockColorType.Green => "Green (Std)",
            BlockColorType.Red => "Red (Heavy)",
            BlockColorType.Yellow => "Yellow (Fragile)",
            _ => type.ToString()
        };
    }
}
