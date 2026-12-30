using UnityEngine;

public class SpinRotor3D : MonoBehaviour
{
    public Vector3 axis = Vector3.up;
    public float degreesPerSecond = 1080f;

    void Update()
    {
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
