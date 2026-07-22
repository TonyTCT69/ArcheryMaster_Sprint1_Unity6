using System;
using System.Collections.Generic;
using UnityEngine;

public enum AchievementCategory
{
    Combat,
    Precision,
    Boss,
    Progression,
    Collection
}

public sealed class AchievementDefinition
{
    public readonly string Name;
    public readonly string Description;
    public readonly AchievementCategory Category;
    public readonly int Target;
    public readonly int CoinReward;
    public readonly int XpReward;
    public readonly Func<SaveData,int> Progress;

    public AchievementDefinition(
        string name,
        string description,
        AchievementCategory category,
        int target,
        int coinReward,
        int xpReward,
        Func<SaveData,int> progress)
    {
        Name = name;
        Description = description;
        Category = category;
        Target = target;
        CoinReward = coinReward;
        XpReward = xpReward;
        Progress = progress;
    }
}

public static class AchievementSystem
{
    public static readonly AchievementDefinition[] All =
    {
        new("PREMIER CARREAU","Tirer un carreau.",AchievementCategory.Combat,1,20,20,s=>s.totalShots),
        new("ARCHER ACTIF","Tirer 100 carreaux.",AchievementCategory.Combat,100,35,50,s=>s.totalShots),
        new("PLUIE DE CARREAUX","Tirer 500 carreaux.",AchievementCategory.Combat,500,60,120,s=>s.totalShots),
        new("ARSENAL INÉPUISABLE","Tirer 2000 carreaux.",AchievementCategory.Combat,2000,100,350,s=>s.totalShots),

        new("PREMIÈRE TOUCHE","Toucher une cible.",AchievementCategory.Precision,1,20,30,s=>s.totalHits),
        new("ŒIL DE LYNX","Toucher 25 cibles.",AchievementCategory.Precision,25,40,70,s=>s.totalHits),
        new("SANS TREMBLER","Toucher 300 cibles.",AchievementCategory.Precision,300,70,220,s=>s.totalHits),
        new("MAÎTRE ARCHER","Toucher 1500 cibles.",AchievementCategory.Precision,1500,120,700,s=>s.totalHits),

        new("CUEILLETTE","Toucher 10 fruits.",AchievementCategory.Combat,10,25,30,s=>s.totalHits),
        new("PANIER PLEIN","Toucher 50 fruits.",AchievementCategory.Combat,50,45,80,s=>s.totalHits),
        new("MARCHÉ ENTIER","Toucher 250 fruits.",AchievementCategory.Combat,250,75,240,s=>s.totalHits),
        new("ROI DES FRUITS","Toucher 1000 fruits.",AchievementCategory.Combat,1000,140,850,s=>s.totalHits),

        new("PREMIER PALIER","Terminer 10 niveaux.",AchievementCategory.Progression,10,25,40,s=>s.levelsCompletedV4),
        new("ROUTE FORESTIÈRE","Terminer 50 niveaux.",AchievementCategory.Progression,50,60,100,s=>s.levelsCompletedV4),
        new("LONGUE AVENTURE","Terminer 200 niveaux.",AchievementCategory.Progression,200,25,240,s=>s.levelsCompletedV4),
        new("ÉPOPÉE SANS FIN","Terminer 1000 niveaux.",AchievementCategory.Progression,1000,45,600,s=>s.levelsCompletedV4),

        new("APPRENTI","Atteindre le niveau 5.",AchievementCategory.Progression,5,25,50,s=>s.highestLevel),
        new("AVENTURIER","Atteindre le niveau 10.",AchievementCategory.Progression,10,30,100,s=>s.highestLevel),
        new("VÉTÉRAN","Atteindre le niveau 25.",AchievementCategory.Progression,25,90,300,s=>s.highestLevel),
        new("ARCHER LÉGENDAIRE","Atteindre le niveau 50.",AchievementCategory.Progression,50,160,900,s=>s.highestLevel),

        new("BOURSE PLEINE","Posséder 1000 pièces.",AchievementCategory.Progression,1000,35,50,s=>s.coins),
        new("TRÉSORIER","Posséder 5000 pièces.",AchievementCategory.Progression,5000,60,140,s=>s.coins),
        new("FORTUNE","Posséder 20000 pièces.",AchievementCategory.Progression,20000,110,400,s=>s.coins),
        new("ROI DE L'OR","Posséder 50000 pièces.",AchievementCategory.Progression,50000,180,1000,s=>s.coins),

        new("ENCHAÎNEMENT","Atteindre un combo de 3.",AchievementCategory.Precision,3,25,30,s=>s.bestCombo),
        new("RYTHME PARFAIT","Atteindre un combo de 5.",AchievementCategory.Precision,5,45,70,s=>s.bestCombo),
        new("INARRÊTABLE","Atteindre un combo de 10.",AchievementCategory.Precision,10,75,220,s=>s.bestCombo),
        new("COMBO MYTHIQUE","Atteindre un combo de 20.",AchievementCategory.Precision,20,120,650,s=>s.bestCombo),

        new("HABITUÉ","Jouer 10 parties.",AchievementCategory.Progression,10,25,30,s=>s.totalGames),
        new("PASSIONNÉ","Jouer 50 parties.",AchievementCategory.Progression,50,35,100,s=>s.totalGames),
        new("CENTURION","Jouer 100 parties.",AchievementCategory.Progression,100,80,250,s=>s.totalGames),
        new("INFATIGABLE","Jouer 500 parties.",AchievementCategory.Progression,500,160,900,s=>s.totalGames),

        new("RANG 5","Atteindre le rang joueur 5.",AchievementCategory.Progression,5,45,80,s=>s.playerRank),
        new("RANG 10","Atteindre le rang joueur 10.",AchievementCategory.Progression,10,70,200,s=>s.playerRank),
        new("RANG 20","Atteindre le rang joueur 20.",AchievementCategory.Progression,20,120,300,s=>s.playerRank),
        new("RANG 30","Atteindre le rang joueur 30.",AchievementCategory.Progression,30,175,1000,s=>s.playerRank),

        new("COLLECTION D'ARBALÈTES","Débloquer les 4 arbalètes.",AchievementCategory.Collection,4,90,250,s=>CountBits(s.unlockedBowsMask)),
        new("CARQUOIS COMPLET","Débloquer les 6 carreaux.",AchievementCategory.Collection,6,90,250,s=>CountBits(s.unlockedArrowsMask)),
        new("GARDE-ROBE","Débloquer les 4 archers.",AchievementCategory.Collection,4,100,300,s=>CountBits(s.unlockedArcherSkinsMask)),
        new("ARSENAL MAGIQUE","Débloquer les 6 effets.",AchievementCategory.Collection,6,35,300,s=>CountBits(s.unlockedEffectsMask))
    };

    public static int Count => All.Length;

    public static int GetProgress(SaveData data, int index)
    {
        if (!IsValid(index) || data == null)
            return 0;

        return Mathf.Max(0,All[index].Progress(data));
    }

    public static bool IsComplete(SaveData data, int index)
    {
        return GetProgress(data,index) >= All[index].Target;
    }

    public static bool IsClaimed(SaveData data, int index)
    {
        if (!IsValid(index) || data == null)
            return false;

        ulong mask = ParseMask(data.achievementsClaimedV2);
        return (mask & (1UL << index)) != 0UL;
    }

    public static bool HasClaimable(SaveData data)
    {
        for (int i = 0; i < Count; i++)
        {
            if (IsComplete(data,i) && !IsClaimed(data,i))
                return true;
        }

        return false;
    }

    public static int CountClaimed(SaveData data)
    {
        int count = 0;

        for (int i = 0; i < Count; i++)
        {
            if (IsClaimed(data,i))
                count++;
        }

        return count;
    }

    public static bool Claim(SaveData data, int index)
    {
        if (!IsValid(index) ||
            data == null ||
            !IsComplete(data,index) ||
            IsClaimed(data,index))
        {
            return false;
        }

        AchievementDefinition achievement = All[index];

        ulong mask = ParseMask(data.achievementsClaimedV2);
        mask |= 1UL << index;
        data.achievementsClaimedV2 = mask.ToString();

        data.coins += achievement.CoinReward;
        data.playerXp += ExperienceGainPolicy.Adjust(
            achievement.XpReward
        );
        data.achievementsRewardsClaimed++;

        CosmeticRewardSystem.ApplyAchievementReward(
            data,
            index
        );

        ChestRarity achievementRarity =
            achievement.Target >= 500
            ? ChestRarity.Silver
            : ChestRarity.Bronze;

        ChestSystem.AddKey(data,achievementRarity,1);

        if (achievement.Target >= 500)
            ChestSystem.AddChest(
                data,
                achievementRarity,
                1
            );

        NormalizeRank(data);
        SaveSystem.Save(data);
        return true;
    }

    public static List<int> GetFiltered(
        bool allCategories,
        AchievementCategory category)
    {
        List<int> result = new();

        for (int i = 0; i < Count; i++)
        {
            if (allCategories || All[i].Category == category)
                result.Add(i);
        }

        return result;
    }

    private static void NormalizeRank(SaveData data)
    {
        int required = GetXpRequired(data.playerRank);

        while (data.playerXp >= required)
        {
            data.playerXp -= required;
            data.playerRank++;
            required = GetXpRequired(data.playerRank);
        }
    }

    private static int GetXpRequired(int rank)
    {
        return 250 + Mathf.Max(0,rank - 1) * 90;
    }

    private static ulong ParseMask(string value)
    {
        return ulong.TryParse(value,out ulong parsed)
            ? parsed
            : 0UL;
    }

    private static bool IsValid(int index)
    {
        return index >= 0 && index < Count;
    }

    private static int CountBits(int value)
    {
        int count = 0;
        uint bits = unchecked((uint)value);

        while (bits != 0)
        {
            count += (int)(bits & 1U);
            bits >>= 1;
        }

        return count;
    }
}
