using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class HelicopterCrashDetector : MonoBehaviour
{
    [Header("Crash Settings")]
    [SerializeField] private float hardImpactSpeed = 5.5f;
    [SerializeField] private float obstacleImpactSpeed = 1.2f;

    public bool DetectionEnabled { get; set; } = false;
    public event Action<string> OnCrashed;

    private bool hasCrashed;

    public void ResetCrashState()
    {
        hasCrashed = false;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!DetectionEnabled || hasCrashed) return;

        // Ignore chain/magnet parts
        if (collision.transform.parent != null && collision.transform.parent.name == "Chain")
            return;

        float impactSpeed = collision.relativeVelocity.magnitude;
        bool isObstacle = collision.gameObject.name.Contains("Obstacle") || collision.gameObject.name.Contains("Building");

        if (isObstacle && impactSpeed >= obstacleImpactSpeed)
        {
            TriggerCrash("Crashed into a nearby building!");
        }
        else if (collision.gameObject.name == "Floor" && impactSpeed >= 2.0f)
        {
            TriggerCrash("Helicopter slammed into the ground!");
        }
        else if (impactSpeed >= hardImpactSpeed)
        {
            TriggerCrash($"Helicopter crashed into {collision.gameObject.name}!");
        }
    }

    private void TriggerCrash(string reason)
    {
        hasCrashed = true;
        OnCrashed?.Invoke(reason);
    }
}
