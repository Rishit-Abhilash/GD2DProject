using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class RopeMagnet : MonoBehaviour
{
    [Header("Grab Settings")]
    [SerializeField] private LayerMask floorLayer;   // Set to your Floor layer
    [SerializeField] private float attachRange = 1.15f; // How close to the top of the floor to grab

    [Header("Visual Feedback")]
    [SerializeField] private Color idleColor = new Color(0.18f, 0.21f, 0.26f, 1f);
    [SerializeField] private Color readyColor = new Color(0.2f, 0.85f, 0.65f, 1f);
    [SerializeField] private Color holdingColor = new Color(1f, 0.55f, 0.15f, 1f);

    public bool ControlsEnabled { get; set; } = true;
    public bool IsHolding => attachJoint != null && attachedBody != null;
    public Rigidbody2D AttachedBody => attachedBody;

    public event Action<Rigidbody2D> OnBlockAttached;
    public event Action<Rigidbody2D> OnBlockDetached;

    private FixedJoint2D attachJoint;
    private Rigidbody2D attachedBody;
    private Collider2D magnetCol;
    private SpriteRenderer spriteRenderer;
    private MeshRenderer visual3DRenderer;
    private int visual3DCoreSlot;

    public void SetVisual3DRenderer(MeshRenderer renderer, int coreMaterialSlot = 0)
    {
        visual3DRenderer = renderer;
        visual3DCoreSlot = coreMaterialSlot;
        UpdateVisual(false);
    }

    void Start()
    {
        magnetCol = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        UpdateVisual(false);
    }

    void Update()
    {
        if (attachJoint != null && attachedBody == null)
        {
            // Held block was destroyed (e.g., fragile block shattered)
            Destroy(attachJoint);
            attachJoint = null;
        }

        bool hasCandidate = !IsHolding && FindClosestFloor(out _, out _);
        UpdateVisual(hasCandidate);

        if (!ControlsEnabled || Mouse.current == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (IsHolding)
            {
                Detach();
            }
            else
            {
                TryAttach();
            }
        }
    }

    private bool FindClosestFloor(out Collider2D closestFloor, out Vector2 closestTopPoint)
    {
        closestFloor = null;
        closestTopPoint = Vector2.zero;

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, attachRange, floorLayer);
        float closestDist = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            if (hit.attachedRigidbody == null) continue;

            // Top-center of the floor in world space
            Vector2 floorTop = new Vector2(hit.bounds.center.x, hit.bounds.max.y);
            float dist = Vector2.Distance(transform.position, floorTop);

            if (dist <= attachRange && dist < closestDist)
            {
                closestDist = dist;
                closestFloor = hit;
                closestTopPoint = floorTop;
            }
        }

        return closestFloor != null;
    }

    private void TryAttach()
    {
        if (!FindClosestFloor(out Collider2D closestFloor, out Vector2 closestTopPoint)) return;

        Rigidbody2D floorRb = closestFloor.attachedRigidbody;
        attachedBody = floorRb;

        // Add a FixedJoint2D to snap the top of the floor to the bottom of the magnet
        attachJoint = gameObject.AddComponent<FixedJoint2D>();
        attachJoint.autoConfigureConnectedAnchor = false;

        // Bottom-center of the magnet bar (in local space)
        Vector2 magnetBottomWorld = magnetCol != null
            ? new Vector2(magnetCol.bounds.center.x, magnetCol.bounds.min.y)
            : (Vector2)transform.position;

        attachJoint.anchor = transform.InverseTransformPoint(magnetBottomWorld);
        attachJoint.connectedAnchor = floorRb.transform.InverseTransformPoint(closestTopPoint);
        attachJoint.connectedBody = floorRb;

        FloorBlock block = floorRb.GetComponent<FloorBlock>();
        if (block != null) block.SetHeld(true);

        CartoonVFXManager.Instance?.SpawnMagnetGrabEffect(new Vector3(magnetBottomWorld.x, magnetBottomWorld.y, 0f));
        OnBlockAttached?.Invoke(floorRb);
    }

    public void Detach()
    {
        Rigidbody2D released = attachedBody;
        if (attachJoint != null)
        {
            Destroy(attachJoint);
            attachJoint = null;
        }
        attachedBody = null;

        if (released != null)
        {
            FloorBlock block = released.GetComponent<FloorBlock>();
            if (block != null) block.SetHeld(false);
            OnBlockDetached?.Invoke(released);
        }
    }

    private void UpdateVisual(bool hasCandidate)
    {
        Color targetColor = idleColor;
        Color emission = Color.black;

        if (IsHolding)
        {
            targetColor = holdingColor;
            emission = holdingColor * 0.35f;
        }
        else if (hasCandidate)
        {
            targetColor = readyColor;
            emission = readyColor * 0.35f;
        }

        if (spriteRenderer != null && spriteRenderer.enabled)
        {
            spriteRenderer.color = targetColor;
        }

        if (visual3DRenderer != null)
        {
            Placeholder3DBuilder.SetMaterialColor(visual3DRenderer, targetColor, emission, visual3DCoreSlot);
        }
    }

    // Draws the grab range circle in the Scene view when the magnet is selected
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attachRange);
    }
}