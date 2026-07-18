using UnityEngine;

public static class EconomyConfig
{
    // Gameplay income.
    public const int NormalHitCoins = 1;
    public const int PerfectHitCoins = 2;
    public const int CheckpointCoins = 35;
    public const int CheckpointBonusMin = 15;
    public const int CheckpointBonusMax = 31;

    // Daily quests.
    public static readonly int[] DailyQuestCoins =
    {
        10,
        15,
        25,
        40
    };

    // Daily / weekly missions.
    public static readonly int[] DailyMissionCoins =
    {
        10,
        20,
        30,
        40
    };

    public static readonly int[] WeeklyMissionCoins =
    {
        60,
        90,
        120,
        150
    };

    // Login rewards.
    public static readonly int[] LoginCoins =
    {
        10,
        15,
        20,
        25,
        35,
        50,
        75
    };

    // Collection prices.
    public static readonly int[] BowPrices =
    {
        0,
        350,
        750,
        1500
    };

    public static readonly int[] ArrowPrices =
    {
        0,
        250,
        500,
        900
    };

    public static readonly int[] CharacterPrices =
    {
        0,
        1200
    };

    public static readonly int[] FruitPrices =
    {
        0,
        80,
        120,
        180,
        260,
        450
    };

    public static int GetChestMinCoins(ChestRarity rarity)
    {
        switch (rarity)
        {
            case ChestRarity.Bronze:
                return 20;
            case ChestRarity.Silver:
                return 45;
            case ChestRarity.Gold:
                return 80;
            default:
                return 130;
        }
    }

    public static int GetChestMaxCoins(ChestRarity rarity)
    {
        switch (rarity)
        {
            case ChestRarity.Bronze:
                return 45;
            case ChestRarity.Silver:
                return 80;
            case ChestRarity.Gold:
                return 130;
            default:
                return 220;
        }
    }

    public static int GetDuplicateCompensation(
        ChestRarity rarity)
    {
        switch (rarity)
        {
            case ChestRarity.Bronze:
                return 15;
            case ChestRarity.Silver:
                return 30;
            case ChestRarity.Gold:
                return 55;
            default:
                return 90;
        }
    }
}
