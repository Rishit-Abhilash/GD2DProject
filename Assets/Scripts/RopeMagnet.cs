using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class RopeMagnet : MonoBehaviour
{
    [SerializeField] private LayerMask floorLayer;   // Set to your Floor layer
    [SerializeField] private float attachRange = 1f; // How close to the top of the floor to grab

    private FixedJoint2D attachJoint;
    private Collider2D magnetCol;

    void Start()
    {
        magnetCol = GetComponent<Collider2D>();
    }

    void Update()
    {
        if (Mouse.current == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (attachJoint != null)
            {
                Detach();
            }
            else
            {
                TryAttach();
            }
        }
    }

    private void TryAttach()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, attachRange, floorLayer);

        Collider2D closestFloor = null;
        float closestDist = float.MaxValue;
        Vector2 closestTopPoint = Vector2.zero;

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

        if (closestFloor == null) return;

        Rigidbody2D floorRb = closestFloor.attachedRigidbody;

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
    }

    private void Detach()
    {
        Destroy(attachJoint);
        attachJoint = null;
    }

    // Draws the grab range circle in the Scene view when the magnet is selected
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attachRange);
    }
}