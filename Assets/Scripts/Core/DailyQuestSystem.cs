using System;
using UnityEngine;

public static class DailyQuestSystem
{
    public const int QuestCount = 4;

    private static readonly string[] QuestNames =
    {
        "JOUER 1 PARTIE",
        "TOUCHER 5 FRUITS",
        "RÉUSSIR 1 TIR PARFAIT",
        "ATTEINDRE UN COMBO DE 3"
    };

    private static readonly int[] Rewards =
        EconomyConfig.DailyQuestCoins;

    public static void EnsureToday(SaveData data)
    {
        if (data == null)
            return;

        string today = DateTime.UtcNow.ToString("yyyy-MM-dd");

        if (data.dailyQuestDate == today)
            return;

        data.dailyQuestDate = today;
        data.dailyGames = 0;
        data.dailyHits = 0;
        data.dailyPerfectHits = 0;
        data.dailyBestCombo = 0;
        data.dailyClaimedMask = 0;

        SaveSystem.Save(data);
    }

    public static string GetQuestName(int index)
    {
        return index >= 0 && index < QuestNames.Length
            ? QuestNames[index]
            : "QUÊTE";
    }

    public static int GetReward(int index)
    {
        return index >= 0 && index < Rewards.Length
            ? Rewards[index]
            : 0;
    }

    public static int GetProgress(SaveData data, int index)
    {
        if (data == null)
            return 0;

        switch (index)
        {
            case 0:
                return data.dailyGames;
            case 1:
                return data.dailyHits;
            case 2:
                return data.dailyPerfectHits;
            case 3:
                return data.dailyBestCombo;
            default:
                return 0;
        }
    }

    public static int GetTarget(int index)
    {
        switch (index)
        {
            case 0:
                return 1;
            case 1:
                return 5;
            case 2:
                return 1;
            case 3:
                return 3;
            default:
                return 1;
        }
    }

    public static bool IsComplete(SaveData data, int index)
    {
        return GetProgress(data, index) >= GetTarget(index);
    }

    public static bool IsClaimed(SaveData data, int index)
    {
        if (data == null)
            return false;

        return (data.dailyClaimedMask & (1 << index)) != 0;
    }

    public static bool Claim(SaveData data, int index)
    {
        EnsureToday(data);

        if (data == null ||
            index < 0 ||
            index >= QuestCount ||
            !IsComplete(data, index) ||
            IsClaimed(data, index))
        {
            return false;
        }

        data.dailyClaimedMask |= 1 << index;
        data.coins += GetReward(index);
        SaveSystem.Save(data);
        return true;
    }
}
