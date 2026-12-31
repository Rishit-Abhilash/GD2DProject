using System;
using UnityEngine;

public enum BlockColorType
{
    Green,  // Standard
    Red,    // Heavy
    Yellow  // Fragile
}

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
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

    private Collider2D col;
    private PhysicsMaterial2D runtimeMat;
    private MeshRenderer bodyMeshRenderer;
    private int wallMaterialIndex;
    private GameObject crackOverlay;
    private GameObject parachuteVisual;
    private float spawnGraceTime = 1.2f;
    private float spawnTimer;
    private float lastDustTime = -1f;
    private Color baseColor;
    private bool initialized;

    void Awake()
    {
        Rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;

        runtimeMat = new PhysicsMaterial2D("BlockMat_Runtime")
        {
            friction = 0.65f,
            bounciness = 0.02f
        };
        col.sharedMaterial = runtimeMat;
    }

    void Start()
    {
        spawnTimer = spawnGraceTime;
        if (!initialized)
        {
            ApplyTypeProfile();
        }
        BeginInitialDrop();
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
        initialized = true;

        switch (blockType)
        {
            case BlockColorType.Green:
                Rb.mass = greenMass;
                break;
            case BlockColorType.Red:
                Rb.mass = redHeavyMass;
                break;
            case BlockColorType.Yellow:
                Rb.mass = yellowFragileMass;
                break;
        }

        baseColor = GetDisplayColor(blockType);
        bodyMeshRenderer = Placeholder3DBuilder.BuildFloorBlock3D(transform, blockType, out wallMaterialIndex, out crackOverlay);
        if (IsCracked)
        {
            ApplyCrackedVisual();
        }
    }

    private void BeginInitialDrop()
    {
        IsInitialDropping = true;
        if (Rb != null)
        {
            Rb.gravityScale = initialDropGravityScale;
            Rb.linearDamping = initialDropLinearDamping;
        }
        if (parachuteVisual == null)
        {
            parachuteVisual = Placeholder3DBuilder.BuildParachute3D(transform);
        }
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
            TrySpawnLandingDust(1.5f);
            return; // Soft parachute landing shouldn't shatter yellow blocks
        }

        float impact = collision.relativeVelocity.magnitude;
        if (impact >= 0.9f && !IsHeld)
        {
            TrySpawnLandingDust(impact);
        }

        if (blockType != BlockColorType.Yellow) return;
        if (spawnTimer > 0f) return;

        if (impact >= breakImpactSpeed || (IsCracked && impact >= crackImpactSpeed))
        {
            Shatter();
        }
        else if (impact >= crackImpactSpeed)
        {
            IsCracked = true;
            ApplyCrackedVisual();
        }
    }

    private void TrySpawnLandingDust(float impactSpeed)
    {
        if (Time.time - lastDustTime < 0.28f) return;
        lastDustTime = Time.time;

        Vector3 bottomCenter = col != null
            ? new Vector3(col.bounds.center.x, col.bounds.min.y, 0f)
            : transform.position + Vector3.down * 0.34f;
        float halfW = col != null ? col.bounds.extents.x : 0.64f;

        CartoonVFXManager.Instance?.SpawnLandingDust(bottomCenter, halfW, blockType == BlockColorType.Red);
    }

    private void ApplyCrackedVisual()
    {
        Color damaged = baseColor * 0.65f;
        damaged.a = 1f;
        Placeholder3DBuilder.SetMaterialColor(bodyMeshRenderer, damaged, null, wallMaterialIndex);
        if (crackOverlay != null) crackOverlay.SetActive(true);
    }

    private void Shatter()
    {
        CartoonVFXManager.Instance?.SpawnFragileShatter(transform.position);
        OnFragileBlockBroken?.Invoke(this);
        Destroy(gameObject);
    }

    public static Color GetDisplayColor(BlockColorType type)
    {
        return type switch
        {
            BlockColorType.Green => new Color(0.37f, 0.84f, 0.56f, 1f),
            BlockColorType.Red => new Color(0.91f, 0.36f, 0.35f, 1f),
            BlockColorType.Yellow => new Color(0.98f, 0.88f, 0.42f, 1f),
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
