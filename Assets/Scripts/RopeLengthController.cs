using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class RopeLengthController : MonoBehaviour
{
    [Header("Rope Length Settings")]
    [SerializeField] private float minLinkLength = 0.22f;
    [SerializeField] private float maxLinkLength = 1.05f;
    [SerializeField] private float scrollStep = 0.08f;
    [SerializeField] private float adjustSpeed = 8f;

    public bool ControlsEnabled { get; set; } = true;

    private readonly List<Transform> ropeLinks = new List<Transform>();
    private float currentLinkLength = 0.5f;
    private float targetLinkLength = 0.5f;

    void Start()
    {
        ropeLinks.Clear();

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            HingeJoint2D joint = child.GetComponent<HingeJoint2D>();
            bool isMagnet = child.GetComponent<RopeMagnet>() != null;

            if (joint != null)
            {
                joint.autoConfigureConnectedAnchor = false;

                // Keep top link's helicopter anchor as configured in scene,
                // normalize link-to-link anchors so scaling localScale.y works seamlessly.
                if (i > 0)
                {
                    joint.anchor = new Vector2(0f, 0.5f);
                    joint.connectedAnchor = new Vector2(0f, -0.5f);
                }
                else
                {
                    joint.anchor = new Vector2(0f, 0.5f);
                }
            }

            if (!isMagnet)
            {
                ropeLinks.Add(child);
            }
        }

        if (ropeLinks.Count > 0)
        {
            currentLinkLength = ropeLinks[0].localScale.y;
            targetLinkLength = Mathf.Clamp(currentLinkLength, minLinkLength, maxLinkLength);
        }
    }

    void Update()
    {
        if (ControlsEnabled && Mouse.current != null)
        {
            float scrollY = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                // Scroll down extends rope, scroll up retracts rope
                float direction = scrollY > 0f ? -1f : 1f;
                targetLinkLength = Mathf.Clamp(targetLinkLength + direction * scrollStep, minLinkLength, maxLinkLength);
            }
        }

        if (Mathf.Abs(currentLinkLength - targetLinkLength) > 0.0005f)
        {
            currentLinkLength = Mathf.Lerp(currentLinkLength, targetLinkLength, adjustSpeed * Time.deltaTime);
            ApplyLinkLength(currentLinkLength);
        }
    }

    private void ApplyLinkLength(float length)
    {
        for (int i = 0; i < ropeLinks.Count; i++)
        {
            Vector3 s = ropeLinks[i].localScale;
            s.y = length;
            ropeLinks[i].localScale = s;
        }
    }
}
