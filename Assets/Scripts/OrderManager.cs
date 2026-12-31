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
    private const string BestScoreKey = "DeadlineCrane_BestScore";
    private const string BestStarsKey = "DeadlineCrane_BestStars";

    [Header("Order Progression (6-8, then -2, +3, -2, +3...)")]
    [SerializeField] private int firstTowerMin = 6;
    [SerializeField] private int firstTowerMax = 8;
    [SerializeField] private int dipStep = 2;
    [SerializeField] private int riseStep = 3;
    [SerializeField] private int maxTowerBlocks = 16;

    [Header("Overcooked-Style 3-Star Thresholds")]
    [SerializeField] private int oneStarScore = 1000;
    [SerializeField] private int twoStarScore = 2400;
    [SerializeField] private int threeStarScore = 4200;
    [SerializeField] private int fragileBreakPenalty = 100;

    public BuildingOrder CurrentOrder { get; private set; }
    public int CompletedOrders { get; private set; }
    public int Score { get; private set; }
    public int ComboStreak { get; private set; }
    public int TipMultiplier => Mathf.Clamp(1 + ComboStreak / 2, 1, 4);

    // Overcooked-style itemized score receipt fields
    public int OrdersDeliveredScore { get; private set; }
    public int TipsAndStackingScore { get; private set; }
    public int PenaltiesScore { get; private set; }
    public int BrokenFragileCount { get; private set; }

    public int OneStarScore => oneStarScore;
    public int TwoStarScore => twoStarScore;
    public int ThreeStarScore => threeStarScore;
    public int FragileBreakPenalty => fragileBreakPenalty;

    public int EarnedStars => CalculateStars(Score);
    public int BestScore { get; private set; }
    public int BestStars { get; private set; }
    public bool IsNewBestScore { get; private set; }

    public event Action<BuildingOrder> OnOrderGenerated;
    public event Action<BuildingOrder, int> OnOrderCompleted;
    public event Action<int, int> OnScoreChanged; // score, combo
    public event Action<int> OnStarEarned;        // 1, 2, or 3

    private int highestStarsNotified;
    private int lastOrderSize;

    void Awake()
    {
        BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        BestStars = PlayerPrefs.GetInt(BestStarsKey, 0);
    }

    void Start()
    {
        GenerateNextOrder();
    }

    public int CalculateStars(int scoreValue)
    {
        if (scoreValue >= threeStarScore) return 3;
        if (scoreValue >= twoStarScore) return 2;
        if (scoreValue >= oneStarScore) return 1;
        return 0;
    }

    public int GetNextStarTarget()
    {
        if (Score < oneStarScore) return oneStarScore;
        if (Score < twoStarScore) return twoStarScore;
        return threeStarScore;
    }

    public float GetProgressToNextStar()
    {
        if (Score >= threeStarScore) return 1f;
        if (Score >= twoStarScore)
            return Mathf.InverseLerp(twoStarScore, threeStarScore, Score);
        if (Score >= oneStarScore)
            return Mathf.InverseLerp(oneStarScore, twoStarScore, Score);
        return Mathf.InverseLerp(0f, Mathf.Max(1, oneStarScore), Score);
    }

    public void ResetOrders()
    {
        CompletedOrders = 0;
        Score = 0;
        ComboStreak = 0;
        OrdersDeliveredScore = 0;
        TipsAndStackingScore = 0;
        PenaltiesScore = 0;
        BrokenFragileCount = 0;
        highestStarsNotified = 0;
        lastOrderSize = 0;
        IsNewBestScore = false;
        OnScoreChanged?.Invoke(Score, ComboStreak);
        GenerateNextOrder();
    }

    public void GenerateNextOrder()
    {
        int size;
        if (CompletedOrders == 0 || lastOrderSize <= 0)
        {
            // 1st tower: 6 to 8 blocks inclusive
            size = UnityEngine.Random.Range(firstTowerMin, firstTowerMax + 1);
        }
        else if (CompletedOrders % 2 == 1)
        {
            // 2nd, 4th, 6th... tower: 2 blocks lower than previous
            size = lastOrderSize - dipStep;
        }
        else
        {
            // 3rd, 5th, 7th... tower: 3 blocks higher than previous
            size = lastOrderSize + riseStep;
        }

        size = Mathf.Clamp(size, 3, maxTowerBlocks);
        lastOrderSize = size;

        bool exact = CompletedOrders > 0 && (CompletedOrders % 2 == 1);

        BuildingOrder order = new BuildingOrder
        {
            exactSequence = exact,
            title = exact ? $"Order #{CompletedOrders + 1} (EXACT STACK)" : $"Order #{CompletedOrders + 1} (ANY ORDER)",
            baseReward = 250 + size * 100 + (exact ? 150 : 0)
        };

        for (int i = 0; i < size; i++)
        {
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

    public int AwardPlacementScore(bool isPerfectAlignment)
    {
        int earned;
        if (isPerfectAlignment)
        {
            ComboStreak++;
            earned = (40 + ComboStreak * 20) * TipMultiplier;
        }
        else
        {
            ComboStreak = 0;
            earned = 25;
        }

        TipsAndStackingScore += earned;
        RecalculateScore();
        return earned;
    }

    public int CompleteCurrentOrder(int perfectPairsCount)
    {
        if (CurrentOrder == null) return 0;

        int basePay = CurrentOrder.baseReward;
        int tipBonus = (perfectPairsCount * 50 + ComboStreak * 25) * TipMultiplier;
        int totalEarned = basePay + tipBonus;

        OrdersDeliveredScore += basePay;
        TipsAndStackingScore += tipBonus;
        CompletedOrders++;

        RecalculateScore();

        BuildingOrder finished = CurrentOrder;
        OnOrderCompleted?.Invoke(finished, totalEarned);
        return totalEarned;
    }

    public void RecordFragilePenalty()
    {
        BrokenFragileCount++;
        PenaltiesScore += fragileBreakPenalty;
        ComboStreak = 0; // Breaking a fragile block resets your Overcooked tip streak!
        RecalculateScore();
    }

    private void RecalculateScore()
    {
        Score = Mathf.Max(0, OrdersDeliveredScore + TipsAndStackingScore - PenaltiesScore);
        OnScoreChanged?.Invoke(Score, ComboStreak);

        int currentStars = EarnedStars;
        if (currentStars > highestStarsNotified)
        {
            highestStarsNotified = currentStars;
            OnStarEarned?.Invoke(currentStars);
        }
    }

    public void SaveBestRecord()
    {
        int stars = EarnedStars;
        if (Score > BestScore)
        {
            BestScore = Score;
            IsNewBestScore = true;
            PlayerPrefs.SetInt(BestScoreKey, BestScore);
        }
        if (stars > BestStars)
        {
            BestStars = stars;
            PlayerPrefs.SetInt(BestStarsKey, BestStars);
        }
        PlayerPrefs.Save();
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
