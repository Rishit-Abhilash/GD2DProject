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

    public BlockColorType BlockType => blockType;
    public bool IsHeld { get; private set; }
    public bool IsCracked { get; private set; }
    public bool WasStacked { get; set; }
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

    private static Sprite neutralBlockSprite;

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
        OnBlockSpawned?.Invoke(this);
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
