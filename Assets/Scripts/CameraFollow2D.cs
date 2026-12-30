using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Follow Feel")]
    [SerializeField] private Vector2 baseOffset = new Vector2(0f, -0.5f);
    [SerializeField] private Vector2 followFactor = new Vector2(0.35f, 0.65f);
    [SerializeField] private float smoothTime = 0.25f;

    [Header("Bounds")]
    [SerializeField] private float minX = -3.5f;
    [SerializeField] private float maxX = 3.5f;
    [SerializeField] private float minY = 0f;
    [SerializeField] private float maxY = 18f;

    private Vector3 velocity;
    private Vector3 anchorOrigin;

    void Start()
    {
        anchorOrigin = new Vector3(0f, 0f, transform.position.z);
    }

    void LateUpdate()
    {
        if (target == null) return;

        float desiredX = anchorOrigin.x + (target.position.x + baseOffset.x) * followFactor.x;
        float desiredY = anchorOrigin.y + (target.position.y + baseOffset.y) * followFactor.y;

        desiredX = Mathf.Clamp(desiredX, minX, maxX);
        desiredY = Mathf.Clamp(desiredY, minY, maxY);

        Vector3 desiredPos = new Vector3(desiredX, desiredY, transform.position.z);
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }
}
