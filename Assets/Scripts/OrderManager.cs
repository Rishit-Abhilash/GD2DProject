using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BuildingOrder
{
    public string title;
    public bool exactSequence; // false = any order counts, true = bottom-to-top exact match
    public List<BlockColorType> requiredBlocks = new List<BlockColorType>();
    public int baseReward = 300;
}

public class OrderManager : MonoBehaviour
{
    [Header("Order Progression")]
    [SerializeField] private int startingOrderSize = 6;
    [SerializeField] private int maxOrderSize = 12;

    public BuildingOrder CurrentOrder { get; private set; }
    public int CompletedOrders { get; private set; }
    public int Score { get; private set; }
    public int ComboStreak { get; private set; }

    public event Action<BuildingOrder> OnOrderGenerated;
    public event Action<BuildingOrder, int> OnOrderCompleted;
    public event Action<int, int> OnScoreChanged; // score, combo

    void Start()
    {
        GenerateNextOrder();
    }

    public void ResetOrders()
    {
        CompletedOrders = 0;
        Score = 0;
        ComboStreak = 0;
        OnScoreChanged?.Invoke(Score, ComboStreak);
        GenerateNextOrder();
    }

    public void GenerateNextOrder()
    {
        int size = Mathf.Clamp(startingOrderSize + CompletedOrders / 2, startingOrderSize, maxOrderSize);
        // Mix of both: alternate / introduce exact sequence orders after the first order
        bool exact = CompletedOrders > 0 && (CompletedOrders % 2 == 1);

        BuildingOrder order = new BuildingOrder
        {
            exactSequence = exact,
            title = exact ? $"Order #{CompletedOrders + 1} (EXACT STACK)" : $"Order #{CompletedOrders + 1} (ANY ORDER)",
            baseReward = 250 + size * 100 + (exact ? 150 : 0)
        };

        for (int i = 0; i < size; i++)
        {
            // Slightly bias toward green/red on bottom, yellow anywhere
            int roll = UnityEngine.Random.Range(0, 10);
            BlockColorType type = roll < 4 ? BlockColorType.Green : (roll < 7 ? BlockColorType.Red : BlockColorType.Yellow);
            order.requiredBlocks.Add(type);
        }

        CurrentOrder = order;
        OnOrderGenerated?.Invoke(CurrentOrder);
    }

    public bool EvaluateStack(List<FloorBlock> stackedBottomToTop)
    {
        if (CurrentOrder == null || stackedBottomToTop == null) return false;
        if (stackedBottomToTop.Count < CurrentOrder.requiredBlocks.Count) return false;

        if (CurrentOrder.exactSequence)
        {
            for (int i = 0; i < CurrentOrder.requiredBlocks.Count; i++)
            {
                if (stackedBottomToTop[i].BlockType != CurrentOrder.requiredBlocks[i])
                    return false;
            }
            return true;
        }
        else
        {
            Dictionary<BlockColorType, int> needed = new Dictionary<BlockColorType, int>();
            foreach (BlockColorType req in CurrentOrder.requiredBlocks)
            {
                needed[req] = needed.ContainsKey(req) ? needed[req] + 1 : 1;
            }

            Dictionary<BlockColorType, int> have = new Dictionary<BlockColorType, int>();
            foreach (FloorBlock block in stackedBottomToTop)
            {
                have[block.BlockType] = have.ContainsKey(block.BlockType) ? have[block.BlockType] + 1 : 1;
            }

            foreach (var kv in needed)
            {
                if (!have.TryGetValue(kv.Key, out int count) || count < kv.Value)
                    return false;
            }
            return true;
        }
    }

    public void AwardPlacementScore(bool isPerfectAlignment)
    {
        if (isPerfectAlignment)
        {
            ComboStreak++;
            Score += 50 + ComboStreak * 25;
        }
        else
        {
            ComboStreak = 0;
            Score += 25;
        }

        OnScoreChanged?.Invoke(Score, ComboStreak);
    }

    public void CompleteCurrentOrder(int perfectPairsCount)
    {
        if (CurrentOrder == null) return;

        int bonus = perfectPairsCount * 50 + ComboStreak * 30;
        int totalEarned = CurrentOrder.baseReward + bonus;
        Score += totalEarned;
        CompletedOrders++;

        BuildingOrder finished = CurrentOrder;
        OnScoreChanged?.Invoke(Score, ComboStreak);
        OnOrderCompleted?.Invoke(finished, totalEarned);
    }

    public Dictionary<BlockColorType, int> GetMissingCounts(List<FloorBlock> stackedBlocks)
    {
        Dictionary<BlockColorType, int> missing = new Dictionary<BlockColorType, int>();
        if (CurrentOrder == null) return missing;

        foreach (BlockColorType req in CurrentOrder.requiredBlocks)
        {
            missing[req] = missing.ContainsKey(req) ? missing[req] + 1 : 1;
        }

        if (stackedBlocks != null)
        {
            foreach (FloorBlock b in stackedBlocks)
            {
                if (missing.ContainsKey(b.BlockType) && missing[b.BlockType] > 0)
                {
                    missing[b.BlockType]--;
                }
            }
        }

        return missing;
    }
}
