using System;
using System.Collections.Generic;
using UnityEngine;

public class BuildZone : MonoBehaviour
{
    [Header("Zone Dimensions")]
    [SerializeField] private float zoneWidth = 2.35f;
    [SerializeField] private float maxTowerHeight = 28f;
    [SerializeField] private float groundY = -4.45f;
    [SerializeField] private float towerSpacingX = 3.0f;

    void Start()
    {
        // Keep BuildZone width tightly synced with the smaller yellow BuildPad width
        if (transform.localScale.x > 0.5f)
        {
            zoneWidth = Mathf.Clamp(transform.localScale.x, 1.8f, 2.5f);
        }
    }

    [Header("Stability & Scoring")]
    [SerializeField] private float settledSpeedThreshold = 0.35f;
    [SerializeField] private float perfectAlignmentTolerance = 0.25f;
    [SerializeField] private float orderHoldTime = 1.0f; // Must stay stable for 1s to complete

    [Header("Collapse Detection")]
    [SerializeField] private int collapseBlockCountThreshold = 3;
    [SerializeField] private float collapseFallSpeedThreshold = 3.2f;

    [Header("References")]
    [SerializeField] private OrderManager orderManager;

    public List<FloorBlock> CurrentStackedBlocks { get; } = new List<FloorBlock>();
    public float OrderStabilityProgress { get; private set; }
    public float PerfectAlignmentTolerance => perfectAlignmentTolerance;

    public event Action OnTowerCollapsed;

    private readonly HashSet<FloorBlock> allBlocks = new HashSet<FloorBlock>();
    private readonly HashSet<FloorBlock> scoredBlocks = new HashSet<FloorBlock>();
    private float stabilityTimer;
    private bool collapseTriggered;

    // Smooth BuildPad slide animation after completing a tower
    private bool isSlidingPad;
    private float slideStartX;
    private float slideTargetX;
    private float slideElapsed;
    private const float SlideDuration = 0.65f;

    public float GetAlignmentTargetX()
    {
        if (CurrentStackedBlocks.Count > 0)
        {
            FloorBlock top = CurrentStackedBlocks[CurrentStackedBlocks.Count - 1];
            if (top != null) return top.transform.position.x;
        }
        return transform.position.x;
    }

    void OnEnable()
    {
        FloorBlock.OnBlockSpawned += RegisterBlock;
        FloorBlock.OnBlockDestroyed += UnregisterBlock;
    }

    void OnDisable()
    {
        FloorBlock.OnBlockSpawned -= RegisterBlock;
        FloorBlock.OnBlockDestroyed -= UnregisterBlock;
    }

    private void RegisterBlock(FloorBlock b) => allBlocks.Add(b);
    private void UnregisterBlock(FloorBlock b)
    {
        allBlocks.Remove(b);
        scoredBlocks.Remove(b);
    }

    void Update()
    {
        if (isSlidingPad)
        {
            slideElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(slideElapsed / SlideDuration);
            float ease = t * t * (3f - 2f * t);
            Vector3 p = transform.position;
            p.x = Mathf.Lerp(slideStartX, slideTargetX, ease);
            transform.position = p;
            if (t >= 1f) isSlidingPad = false;
        }

        if (orderManager == null || collapseTriggered) return;

        EvaluateBlocks();
    }

    private void EvaluateBlocks()
    {
        CurrentStackedBlocks.Clear();
        int tumblingStackedCount = 0;

        float minX = transform.position.x - zoneWidth * 0.5f;
        float maxX = transform.position.x + zoneWidth * 0.5f;

        foreach (FloorBlock block in allBlocks)
        {
            if (block == null) continue;

            Vector2 pos = block.transform.position;
            bool inX = pos.x >= minX && pos.x <= maxX;
            bool inY = pos.y >= groundY - 0.5f && pos.y <= groundY + maxTowerHeight;
            float speed = block.Rb != null ? block.Rb.linearVelocity.magnitude : 0f;
            float vy = block.Rb != null ? block.Rb.linearVelocity.y : 0f;

            // Detect previously stacked blocks suddenly tumbling / falling together
            if (block.WasStacked && !block.IsHeld)
            {
                bool tiltedHard = Mathf.Abs(Mathf.DeltaAngle(0f, block.transform.eulerAngles.z)) > 48f;
                if (vy < -collapseFallSpeedThreshold || (tiltedHard && speed > 1.8f))
                {
                    tumblingStackedCount++;
                }
            }

            if (!block.IsHeld && !block.IsCompletedTowerBlock && inX && inY && speed <= settledSpeedThreshold)
            {
                CurrentStackedBlocks.Add(block);
                block.WasStacked = true;
            }
        }

        if (tumblingStackedCount >= collapseBlockCountThreshold)
        {
            collapseTriggered = true;
            OnTowerCollapsed?.Invoke();
            return;
        }

        // Sort bottom-to-top
        CurrentStackedBlocks.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));

        // Award placement score once when a newly settled block joins the stack
        for (int i = 0; i < CurrentStackedBlocks.Count; i++)
        {
            FloorBlock b = CurrentStackedBlocks[i];
            if (!scoredBlocks.Contains(b))
            {
                scoredBlocks.Add(b);
                bool isPerfect = i == 0
                    ? Mathf.Abs(b.transform.position.x - transform.position.x) <= perfectAlignmentTolerance
                    : Mathf.Abs(b.transform.position.x - CurrentStackedBlocks[i - 1].transform.position.x) <= perfectAlignmentTolerance;

                int earned = orderManager.AwardPlacementScore(isPerfect);
                if (isPerfect)
                {
                    Collider2D bCol = b.GetComponent<Collider2D>();
                    Vector3 seamPos = bCol != null
                        ? new Vector3(bCol.bounds.center.x, bCol.bounds.min.y, 0f)
                        : b.transform.position + Vector3.down * 0.34f;
                    CartoonVFXManager.Instance?.SpawnPerfectPlacementPop(seamPos, earned, orderManager.TipMultiplier);
                }
            }
        }

        // Check order completion (require brief stability so flying blocks don't count)
        if (orderManager.EvaluateStack(CurrentStackedBlocks))
        {
            stabilityTimer += Time.deltaTime;
            OrderStabilityProgress = Mathf.Clamp01(stabilityTimer / orderHoldTime);

            if (stabilityTimer >= orderHoldTime)
            {
                int perfectPairs = CountPerfectPairs(CurrentStackedBlocks);
                Vector3 topPos = CurrentStackedBlocks.Count > 0 && CurrentStackedBlocks[CurrentStackedBlocks.Count - 1] != null
                    ? CurrentStackedBlocks[CurrentStackedBlocks.Count - 1].transform.position + Vector3.up * 0.45f
                    : transform.position + Vector3.up * 2f;

                int totalReward = orderManager.CompleteCurrentOrder(perfectPairs);
                CartoonVFXManager.Instance?.SpawnOrderCompleteCelebration(topPos, totalReward);
                LockCompletedTowerAndAdvancePad();
                stabilityTimer = 0f;
                OrderStabilityProgress = 0f;
                orderManager.GenerateNextOrder();
            }
        }
        else
        {
            stabilityTimer = 0f;
            OrderStabilityProgress = 0f;
        }
    }

    private int CountPerfectPairs(List<FloorBlock> stack)
    {
        int count = 0;
        for (int i = 1; i < stack.Count; i++)
        {
            if (Mathf.Abs(stack[i].transform.position.x - stack[i - 1].transform.position.x) <= perfectAlignmentTolerance)
            {
                count++;
            }
        }
        return count;
    }

    private void LockCompletedTowerAndAdvancePad()
    {
        // Keep the completed building physically standing as an obstacle to fly over!
        foreach (FloorBlock b in CurrentStackedBlocks)
        {
            if (b != null)
            {
                b.IsCompletedTowerBlock = true;
                b.WasStacked = true;
            }
        }
        CurrentStackedBlocks.Clear();

        // Leave a completed concrete foundation pad under the finished tower, then slide the yellow BuildPad closely to the right
        GameObject donePad = new GameObject("CompletedFoundationPad");
        donePad.transform.position = transform.position;
        donePad.transform.localScale = transform.localScale;
        Placeholder3DBuilder.BuildPad3D(donePad.transform, new Color(0.76f, 0.78f, 0.82f, 1f), new Color(0.36f, 0.86f, 0.54f, 1f));

        // Smoothly slide the active yellow build pad right next to the finished tower!
        slideStartX = transform.position.x;
        slideTargetX = (isSlidingPad ? slideTargetX : transform.position.x) + towerSpacingX;
        slideElapsed = 0f;
        isSlidingPad = true;
    }

    public void ResetZone()
    {
        collapseTriggered = false;
        stabilityTimer = 0f;
        OrderStabilityProgress = 0f;
        scoredBlocks.Clear();

        List<FloorBlock> existing = new List<FloorBlock>(allBlocks);
        foreach (FloorBlock b in existing)
        {
            if (b != null) Destroy(b.gameObject);
        }
        allBlocks.Clear();
        CurrentStackedBlocks.Clear();
    }

    public void SetOrderManager(OrderManager manager)
    {
        orderManager = manager;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.6f);
        Vector3 center = new Vector3(transform.position.x, groundY + maxTowerHeight * 0.5f, 0f);
        Gizmos.DrawWireCube(center, new Vector3(zoneWidth, maxTowerHeight, 0.1f));
    }
}
