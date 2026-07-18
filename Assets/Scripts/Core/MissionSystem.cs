using System;
using System.Globalization;
using UnityEngine;

public enum MissionProgressType { Fruits, Perfects, Levels, Games }

public static class MissionSystem
{
    public const int MissionCount = 4;
    private static readonly string[] DailyNames =
    {
        "TOUCHER 15 FRUITS",
        "RÉUSSIR 8 TIRS PARFAITS",
        "TERMINER 10 NIVEAUX",
        "JOUER 5 PARTIES"
    };

    private static readonly int[] DailyTargets =
    {
        15,
        8,
        10,
        5
    };

    private static readonly int[] DailyCoins =
        EconomyConfig.DailyMissionCoins;

    private static readonly int[] DailyXp =
    {
        15,
        25,
        35,
        30
    };

    private static readonly string[] WeeklyNames =
    {
        "TOUCHER 100 FRUITS",
        "RÉUSSIR 40 TIRS PARFAITS",
        "TERMINER 75 NIVEAUX",
        "JOUER 25 PARTIES"
    };

    private static readonly int[] WeeklyTargets =
    {
        100,
        40,
        75,
        25
    };

    private static readonly int[] WeeklyCoins =
        EconomyConfig.WeeklyMissionCoins;

    public static void EnsureCurrentPeriods(SaveData d)
    {
        if (d == null) return;
        string day = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (d.missionsDailyDate != day)
        {
            d.missionsDailyDate = day; d.missionsDailyFruits = 0; d.missionsDailyPerfects = 0;
            d.missionsDailyBosses = 0; d.missionsDailyGames = 0; d.missionsDailyClaimedMask = 0;
        }
        DateTime now = DateTime.UtcNow;
        int week = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        string key = now.Year + "-W" + week.ToString("00");
        if (d.missionsWeeklyKey != key)
        {
            d.missionsWeeklyKey = key; d.missionsWeeklyFruits = 0; d.missionsWeeklyPerfects = 0;
            d.missionsWeeklyBosses = 0; d.missionsWeeklyGames = 0; d.missionsWeeklyClaimedMask = 0;
        }
        SaveSystem.Save(d);
    }

    public static void AddProgress(SaveData d, MissionProgressType type, int amount = 1)
    {
        if (d == null || amount <= 0) return; EnsureCurrentPeriods(d);
        switch (type)
        {
            case MissionProgressType.Fruits: d.missionsDailyFruits += amount; d.missionsWeeklyFruits += amount; break;
            case MissionProgressType.Perfects: d.missionsDailyPerfects += amount; d.missionsWeeklyPerfects += amount; break;
            case MissionProgressType.Levels: d.missionsDailyBosses += amount; d.missionsWeeklyBosses += amount; break;
            case MissionProgressType.Games: d.missionsDailyGames += amount; d.missionsWeeklyGames += amount; break;
        }
        SaveSystem.Save(d);
    }

    public static string GetName(int i, bool weekly) => weekly ? WeeklyNames[i] : DailyNames[i];
    public static int GetTarget(int i, bool weekly) => weekly ? WeeklyTargets[i] : DailyTargets[i];
    public static int GetCoinReward(int i, bool weekly) => weekly ? WeeklyCoins[i] : DailyCoins[i];
    public static int GetXpReward(int i, bool weekly) => weekly ? 0 : DailyXp[i];
    public static int GetProgress(SaveData d, int i, bool weekly)
    {
        if (d == null) return 0;
        if (i == 0) return weekly ? d.missionsWeeklyFruits : d.missionsDailyFruits;
        if (i == 1) return weekly ? d.missionsWeeklyPerfects : d.missionsDailyPerfects;
        if (i == 2) return weekly ? d.missionsWeeklyBosses : d.missionsDailyBosses;
        return weekly ? d.missionsWeeklyGames : d.missionsDailyGames;
    }
    public static bool IsComplete(SaveData d, int i, bool weekly) => GetProgress(d,i,weekly) >= GetTarget(i,weekly);
    public static bool IsClaimed(SaveData d, int i, bool weekly) => d != null && (((weekly ? d.missionsWeeklyClaimedMask : d.missionsDailyClaimedMask) & (1 << i)) != 0);
    public static string GetResetLabel(
        bool weekly)
    {
        DateTime now =
            DateTime.UtcNow;

        TimeSpan remaining;

        if (weekly)
        {
            int daysUntilMonday =
                (
                    7 -
                    (
                        (
                            (int)now.DayOfWeek +
                            6
                        ) %
                        7
                    )
                ) %
                7;

            if (daysUntilMonday == 0)
                daysUntilMonday = 7;

            DateTime nextMonday =
                now.Date.AddDays(
                    daysUntilMonday
                );

            remaining =
                nextMonday -
                now;
        }
        else
        {
            DateTime nextDay =
                now.Date.AddDays(1);

            remaining =
                nextDay -
                now;
        }

        int hours =
            Mathf.Max(
                0,
                (int)remaining.TotalHours
            );

        int minutes =
            Mathf.Max(
                0,
                remaining.Minutes
            );

        return weekly
            ? "RENOUVELLEMENT  " +
              remaining.Days +
              "J " +
              hours % 24 +
              "H"
            : "RENOUVELLEMENT  " +
              hours +
              "H " +
              minutes +
              "MIN";
    }

    public static string GetRewardSummary(
        int index,
        bool weekly)
    {
        string baseReward =
            GetCoinReward(index,weekly) +
            " PIÈCES";

        int xp =
            GetXpReward(index,weekly);

        if (xp > 0)
        {
            baseReward +=
                "  + " +
                xp +
                " XP";
        }

        if (CosmeticRewardSystem.TryGetMissionReward(
                index,
                weekly,
                out PendingCosmeticReward cosmetic))
        {
            baseReward +=
                "\n" +
                CosmeticRewardSystem.GetName(
                    cosmetic
                );
        }

        return baseReward;
    }

    public static bool Claim(
        SaveData d,
        int i,
        bool weekly)
    {
        EnsureCurrentPeriods(d);

        if (d == null ||
            i < 0 ||
            i >= MissionCount ||
            !IsComplete(d,i,weekly) ||
            IsClaimed(d,i,weekly))
        {
            return false;
        }

        if (weekly)
            d.missionsWeeklyClaimedMask |=
                1 << i;
        else
            d.missionsDailyClaimedMask |=
                1 << i;

        d.coins +=
            GetCoinReward(i,weekly);

        d.playerXp +=
            GetXpReward(i,weekly);

        d.missionsCompletedTotal++;

        CosmeticRewardSystem.ApplyMissionReward(
            d,
            i,
            weekly
        );

        SaveSystem.Save(d);
        return true;
    }
}
