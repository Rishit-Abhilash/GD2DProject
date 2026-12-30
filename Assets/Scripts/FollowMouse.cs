using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class FollowMouse : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5000f;
    [SerializeField] private float maxForce = 14000f;
    [SerializeField] private bool instantFollow = false;

    [Header("Visual Tilt & Turn")]
    [SerializeField] private float maxTiltAngle = 14f;
    [SerializeField] private float tiltSensitivity = 2.5f;
    [SerializeField] private float tiltSmoothSpeed = 8f;
    [SerializeField] private float turnSmoothTime = 0.55f;
    [SerializeField] private float maxTurnDegreesPerSec = 170f;
    [SerializeField] private float turnDeadzone = 0.6f;

    public bool ControlsEnabled { get; set; } = true;

    private Camera mainCam;
    private Rigidbody2D rb;
    private Transform turnVisual;
    private Vector2 targetPos;
    private float currentTilt;
    private float targetYaw = -180f; // Start facing right toward the build pads
    private float currentYaw = -180f;
    private float yawVelocity;

    void Start()
    {
        mainCam = Camera.main;
        rb = GetComponent<Rigidbody2D>();
        targetPos = rb.position; // Prevent jumping to (0,0) on frame 1
        FindTurnVisual();
        if (turnVisual != null)
        {
            turnVisual.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
        }
    }

    private void FindTurnVisual()
    {
        turnVisual = transform.Find("Visual3D/HelicopterModel");
        if (turnVisual == null) turnVisual = transform.Find("Visual3D");
    }

    void Update()
    {
        if (!ControlsEnabled || Mouse.current == null || mainCam == null) return;

        Vector3 mouseScreenPos = Mouse.current.position.ReadValue();
        mouseScreenPos.z = Mathf.Abs(mainCam.transform.position.z - transform.position.z);

        targetPos = mainCam.ScreenToWorldPoint(mouseScreenPos);

        // Subtle visual tilt based on horizontal velocity
        float desiredTilt = Mathf.Clamp(-rb.linearVelocity.x * tiltSensitivity, -maxTiltAngle, maxTiltAngle);
        currentTilt = Mathf.LerpAngle(currentTilt, desiredTilt, tiltSmoothSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, currentTilt);

        // Smoothly turn the 3D helicopter nose toward the mouse (0 deg = left, -180 deg = right, swinging nose toward camera)
        if (turnVisual == null) FindTurnVisual();
        if (turnVisual != null)
        {
            float dx = targetPos.x - transform.position.x;
            if (dx > turnDeadzone) targetYaw = -180f;
            else if (dx < -turnDeadzone) targetYaw = 0f;

            currentYaw = Mathf.SmoothDamp(currentYaw, targetYaw, ref yawVelocity, turnSmoothTime, maxTurnDegreesPerSec);
            turnVisual.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
        }
    }

    void FixedUpdate()
    {
        if (!ControlsEnabled) return;

        if (instantFollow)
        {
            rb.MovePosition(targetPos);
        }
        else
        {
            Vector2 delta = targetPos - rb.position;
            Vector2 force = delta * moveSpeed;
            if (maxForce > 0f && force.magnitude > maxForce)
            {
                force = force.normalized * maxForce;
            }
            rb.AddForce(force);
        }
    }
}