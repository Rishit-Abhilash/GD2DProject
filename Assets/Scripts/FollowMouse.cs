using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class FollowMouse : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private bool instantFollow = false;

    private Camera mainCam;
    private Rigidbody2D rb;
    private Vector2 targetPos;

    void Start()
    {
        mainCam = Camera.main;
        rb = GetComponent<Rigidbody2D>();
        targetPos = rb.position; // Prevent jumping to (0,0) on frame 1
    }

    void Update()
    {
        if (Mouse.current == null) return;

        Vector3 mouseScreenPos = Mouse.current.position.ReadValue();
        mouseScreenPos.z = Mathf.Abs(mainCam.transform.position.z - transform.position.z);

        targetPos = mainCam.ScreenToWorldPoint(mouseScreenPos);
    }

    void FixedUpdate()
    {
        if (instantFollow)
        {
            rb.MovePosition(targetPos);
        }
        else
        {
            //Vector2 nextPos = Vector2.Lerp(rb.position, targetPos, moveSpeed * Time.fixedDeltaTime);
            //rb.MovePosition(nextPos);
            rb.AddForce(new Vector3( targetPos.x-transform.position.x, targetPos.y - transform.position.y)*moveSpeed);
        }
    }
}