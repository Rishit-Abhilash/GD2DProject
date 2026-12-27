using UnityEngine;
using UnityEngine.InputSystem;

public class FollowMouse : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] public bool instantFollow = false;

    private Camera mainCam;

    void Start()
    {
        mainCam = Camera.main;
    }

    void Update()
    {
        Vector3 mouseScreenPos = Mouse.current.position.ReadValue();
        // Distance from camera to the object's Z plane
        mouseScreenPos.z = Mathf.Abs(mainCam.transform.position.z - transform.position.z);

        Vector3 targetPos = mainCam.ScreenToWorldPoint(mouseScreenPos);
        targetPos.z = transform.position.z;

        if (instantFollow)
        {
            transform.position = targetPos;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, targetPos, moveSpeed * Time.deltaTime);
        }
    }
}
