using UnityEngine;

public enum ChestRarity
{
    Bronze,
    Silver,
    Gold,
    Legendary
}

public sealed class ChestReward
{
    public int Coins;
    public int Xp;
    public string BonusText;
}

public static class ChestSystem
{
    public static readonly string[] Names =
    {
        "BRONZE", "ARGENT", "OR", "LÉGENDAIRE"
    };

    public static void EnsureStarterChestAccess(SaveData data)
    {
        if (data == null)
            return;

        if (data.totalChestsOpenedV2 == 0 &&
            data.bronzeChests > 0 &&
            data.bronzeKeys <= 0)
        {
            data.bronzeKeys = 1;
            SaveSystem.Save(data);
        }
    }

    public static int GetChestCount(SaveData data, ChestRarity rarity)
    {
        switch (rarity)
        {
            case ChestRarity.Bronze: return data.bronzeChests;
            case ChestRarity.Silver: return data.silverChests;
            case ChestRarity.Gold: return data.goldChests;
            default: return data.legendaryChests;
        }
    }

    public static int GetKeyCount(SaveData data, ChestRarity rarity)
    {
        switch (rarity)
        {
            case ChestRarity.Bronze: return data.bronzeKeys;
            case ChestRarity.Silver: return data.silverKeys;
            case ChestRarity.Gold: return data.goldKeys;
            default: return data.legendaryKeys;
        }
    }

    public static void AddChest(SaveData data, ChestRarity rarity, int amount = 1)
    {
        if (data == null || amount <= 0) return;
        switch (rarity)
        {
            case ChestRarity.Bronze: data.bronzeChests += amount; break;
            case ChestRarity.Silver: data.silverChests += amount; break;
            case ChestRarity.Gold: data.goldChests += amount; break;
            case ChestRarity.Legendary: data.legendaryChests += amount; break;
        }
        SaveSystem.Save(data);
    }

    public static void AddKey(SaveData data, ChestRarity rarity, int amount = 1)
    {
        if (data == null || amount <= 0) return;
        switch (rarity)
        {
            case ChestRarity.Bronze: data.bronzeKeys += amount; break;
            case ChestRarity.Silver: data.silverKeys += amount; break;
            case ChestRarity.Gold: data.goldKeys += amount; break;
            case ChestRarity.Legendary: data.legendaryKeys += amount; break;
        }
        SaveSystem.Save(data);
    }

    public static bool CanOpen(SaveData data, ChestRarity rarity)
    {
        if (data == null || GetChestCount(data,rarity) <= 0)
            return false;

        bool starterBronzeChest =
            rarity == ChestRarity.Bronze &&
            data.totalChestsOpenedV2 == 0;

        return starterBronzeChest ||
               GetKeyCount(data,rarity) > 0;
    }

    public static ChestReward Open(SaveData data, ChestRarity rarity)
    {
        if (!CanOpen(data,rarity)) return null;

        bool starterBronzeChest =
            rarity == ChestRarity.Bronze &&
            data.totalChestsOpenedV2 == 0;

        ChangeChest(data,rarity,-1);

        if (!starterBronzeChest)
            ChangeKey(data,rarity,-1);

        int r = (int)rarity;
        int[] minXp = { 20, 45, 90, 180 };
        int[] maxXp = { 55, 100, 180, 350 };

        ChestReward reward = new ChestReward
        {
            Coins = Random.Range(
                EconomyConfig.GetChestMinCoins(rarity),
                EconomyConfig.GetChestMaxCoins(rarity) + 1
            ),
            Xp = ExperienceGainPolicy.Adjust(
                Random.Range(minXp[r],maxXp[r] + 1)
            ),
            BonusText = ""
        };

        data.coins += reward.Coins;
        data.playerXp += reward.Xp;
        data.totalChestsOpenedV2++;
        data.bestChestRarity = Mathf.Max(data.bestChestRarity,r);

        TryUnlock(data,rarity,reward);
        NormalizeRank(data);
        SaveSystem.Save(data);
        return reward;
    }

    private static void ChangeChest(SaveData d, ChestRarity r, int a)
    {
        switch (r)
        {
            case ChestRarity.Bronze: d.bronzeChests += a; break;
            case ChestRarity.Silver: d.silverChests += a; break;
            case ChestRarity.Gold: d.goldChests += a; break;
            case ChestRarity.Legendary: d.legendaryChests += a; break;
        }
    }

    private static void ChangeKey(SaveData d, ChestRarity r, int a)
    {
        switch (r)
        {
            case ChestRarity.Bronze: d.bronzeKeys += a; break;
            case ChestRarity.Silver: d.silverKeys += a; break;
            case ChestRarity.Gold: d.goldKeys += a; break;
            case ChestRarity.Legendary: d.legendaryKeys += a; break;
        }
    }

    private static void TryUnlock(
        SaveData data,
        ChestRarity rarity,
        ChestReward reward)
    {
        // Chests become a meaningful source of cosmetics.
        float[] cosmeticChances =
        {
            0.10f,
            0.22f,
            0.38f,
            0.65f
        };

        if (Random.value >
            cosmeticChances[(int)rarity])
        {
            return;
        }

        int startCategory =
            Random.Range(0,4);

        for (int attempt = 0;
             attempt < 4;
             attempt++)
        {
            int category =
                (startCategory + attempt) % 4;

            if (TryUnlockCategory(
                    data,
                    category,
                    reward))
            {
                return;
            }
        }

        int compensation =
            EconomyConfig.GetDuplicateCompensation(
                rarity
            );

        reward.Coins += compensation;
        data.coins += compensation;
        reward.BonusText =
            "BONUS ANTI-DOUBLON +" +
            compensation +
            " PIÈCES";
    }

    private static bool TryUnlockCategory(
        SaveData data,
        int category,
        ChestReward reward)
    {
        int index;

        switch (category)
        {
            case 0:
                index = FindLocked(
                    data,
                    CollectionCategory.Bow,
                    data.unlockedBowsMask,
                    4
                );

                if (index < 0)
                    return false;

                data.unlockedBowsMask |=
                    1 << index;

                reward.BonusText =
                    "NOUVELLE ARBALÈTE DÉBLOQUÉE";

                return true;

            case 1:
                index = FindLocked(
                    data,
                    CollectionCategory.Arrow,
                    data.unlockedArrowsMask,
                    6
                );

                if (index < 0)
                    return false;

                data.unlockedArrowsMask |=
                    1 << index;

                reward.BonusText =
                    "NOUVEAU CARREAU DÉBLOQUÉ";

                return true;

            case 2:
                index = FindLocked(
                    data,
                    CollectionCategory.Character,
                    data.unlockedArcherSkinsMask,
                    4
                );

                if (index < 0)
                    return false;

                data.unlockedArcherSkinsMask |=
                    1 << index;

                reward.BonusText =
                    "NOUVEAU PERSONNAGE DÉBLOQUÉ";

                return true;

            default:
                index = FindLocked(
                    data,
                    CollectionCategory.Effect,
                    data.unlockedEffectsMask,
                    6
                );

                if (index < 0)
                    return false;

                data.unlockedEffectsMask |=
                    1 << index;

                reward.BonusText =
                    "NOUVEL EFFET DÉBLOQUÉ";

                return true;
        }
    }

    private static int FindLocked(
        SaveData data,
        CollectionCategory category,
        int mask,
        int itemCount)
    {
        for (int i = 1;
             i < itemCount;
             i++)
        {
            if ((mask & (1 << i)) == 0 &&
                MeetsRankRequirement(data, category, i))
                return i;
        }

        return -1;
    }

    private static bool MeetsRankRequirement(
        SaveData data,
        CollectionCategory category,
        int itemId)
    {
        return data != null &&
            CollectionManager.Instance != null &&
            Mathf.Clamp(data.playerRank, 1, CollectionRarityRankRequirement.MaximumRank) >=
            CollectionManager.Instance.GetRequiredRank(category, itemId);
    }

    private static void NormalizeRank(SaveData d)
    {
        int required = 250 + Mathf.Max(0,d.playerRank - 1) * 90;
        while (d.playerXp >= required)
        {
            d.playerXp -= required;
            d.playerRank++;
            required = 250 + Mathf.Max(0,d.playerRank - 1) * 90;
        }
    }
}
