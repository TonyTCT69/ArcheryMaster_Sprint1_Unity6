using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class EquipmentFragmentEntry
{
    public string equipmentId;
    public int amount;
}

[Serializable]
public sealed class EquipmentFragmentReward
{
    public string equipmentId = "";
    public EquipmentFamilyKind equipmentType;
    public int amount;
    public int resultingAmount;
    public int requiredAmount;

    public bool IsValid
    {
        get { return !string.IsNullOrEmpty(equipmentId) && amount > 0; }
    }
}

public static class EquipmentFragmentInventory
{
    public static int GetFragments(SaveData save, string equipmentId)
    {
        EquipmentFragmentEntry entry = Find(save, equipmentId);
        return entry == null ? 0 : Mathf.Max(0, entry.amount);
    }

    public static void AddFragments(SaveData save, string equipmentId, int amount)
    {
        if (save == null || string.IsNullOrWhiteSpace(equipmentId) || amount <= 0)
            return;
        Sanitize(save);
        EquipmentFragmentEntry entry = Find(save, equipmentId);
        if (entry == null)
        {
            entry = new EquipmentFragmentEntry { equipmentId = equipmentId, amount = 0 };
            save.equipmentFragments.Add(entry);
        }
        entry.amount = Mathf.Max(0, entry.amount + amount);
    }

    public static bool HasEnoughFragments(SaveData save, string equipmentId, int requiredAmount)
    {
        return requiredAmount >= 0 && GetFragments(save, equipmentId) >= requiredAmount;
    }

    public static bool SpendFragments(SaveData save, string equipmentId, int amount)
    {
        if (amount < 0 || !HasEnoughFragments(save, equipmentId, amount))
            return false;
        EquipmentFragmentEntry entry = Find(save, equipmentId);
        if (entry != null)
            entry.amount = Mathf.Max(0, entry.amount - amount);
        return true;
    }

    public static void Sanitize(SaveData save)
    {
        if (save == null)
            return;
        if (save.equipmentFragments == null)
            save.equipmentFragments = new List<EquipmentFragmentEntry>();
        Dictionary<string, EquipmentFragmentEntry> unique =
            new Dictionary<string, EquipmentFragmentEntry>(StringComparer.Ordinal);
        for (int i = 0; i < save.equipmentFragments.Count; i++)
        {
            EquipmentFragmentEntry entry = save.equipmentFragments[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.equipmentId))
                continue;
            EquipmentFragmentEntry existing;
            if (unique.TryGetValue(entry.equipmentId, out existing))
                existing.amount = Mathf.Max(0, existing.amount + Mathf.Max(0, entry.amount));
            else
            {
                entry.amount = Mathf.Max(0, entry.amount);
                unique.Add(entry.equipmentId, entry);
            }
        }
        save.equipmentFragments = new List<EquipmentFragmentEntry>(unique.Values);
        save.fragmentGamesWithoutReward = Mathf.Max(0, save.fragmentGamesWithoutReward);
    }

    private static EquipmentFragmentEntry Find(SaveData save, string equipmentId)
    {
        if (save == null || string.IsNullOrWhiteSpace(equipmentId))
            return null;
        SanitizeIfNeeded(save);
        for (int i = 0; i < save.equipmentFragments.Count; i++)
            if (save.equipmentFragments[i].equipmentId == equipmentId)
                return save.equipmentFragments[i];
        return null;
    }

    private static void SanitizeIfNeeded(SaveData save)
    {
        if (save.equipmentFragments == null)
            save.equipmentFragments = new List<EquipmentFragmentEntry>();
    }
}

public static class EquipmentFragmentRewardService
{
    public static float GetBaseDropChance(int levelReached)
    {
        if (levelReached >= 40) return 0.45f;
        if (levelReached >= 30) return 0.38f;
        if (levelReached >= 20) return 0.32f;
        if (levelReached >= 10) return 0.25f;
        if (levelReached >= 5) return 0.18f;
        return 0.10f;
    }

    public static EquipmentFragmentReward TryGrantForRun(
        SaveData save, int levelReached, int runNumber,
        Func<float> random01 = null)
    {
        if (save == null)
            return new EquipmentFragmentReward();
        EquipmentFragmentInventory.Sanitize(save);
        if (save.lastFragmentRewardRunNumber == runNumber)
            return GetSavedReward(save);

        save.lastFragmentRewardRunNumber = runNumber;
        ClearSavedReward(save);
        float chance = GetBaseDropChance(levelReached);
        if (save.fragmentGamesWithoutReward >= 5)
            chance = 1f;
        else if (save.fragmentGamesWithoutReward >= 4)
            chance = Mathf.Max(chance, 0.60f);

        Func<float> rng = random01 ?? (() => UnityEngine.Random.value);
        if (rng() > chance)
        {
            save.fragmentGamesWithoutReward++;
            return new EquipmentFragmentReward();
        }

        List<EquipmentSkinDefinition> weapons = Eligible(save, CollectionCategory.Bow);
        List<EquipmentSkinDefinition> projectiles = Eligible(save, CollectionCategory.Arrow);
        List<EquipmentSkinDefinition> pool =
            rng() < 0.5f ? weapons : projectiles;
        if (pool.Count == 0)
            pool = ReferenceEquals(pool, weapons) ? projectiles : weapons;
        if (pool.Count == 0)
        {
            save.fragmentGamesWithoutReward++;
            return new EquipmentFragmentReward();
        }

        EquipmentSkinDefinition selected = WeightedPick(save, pool, rng);
        int amount = RollAmount(selected.Rarity, rng);
        EquipmentFragmentInventory.AddFragments(save, selected.FragmentEquipmentId, amount);
        save.fragmentGamesWithoutReward = 0;
        save.lastFragmentEquipmentId = selected.FragmentEquipmentId;
        save.lastFragmentEquipmentType = (int)selected.FamilyKind;
        save.lastFragmentAmount = amount;
        save.lastFragmentResultingAmount =
            EquipmentFragmentInventory.GetFragments(save, selected.FragmentEquipmentId);
        save.lastFragmentRequiredAmount = selected.RequiredFragments;
        return GetSavedReward(save);
    }

    public static EquipmentFragmentReward GetSavedReward(SaveData save)
    {
        if (save == null)
            return new EquipmentFragmentReward();
        return new EquipmentFragmentReward
        {
            equipmentId = save.lastFragmentEquipmentId ?? "",
            equipmentType = (EquipmentFamilyKind)save.lastFragmentEquipmentType,
            amount = Mathf.Max(0, save.lastFragmentAmount),
            resultingAmount = Mathf.Max(0, save.lastFragmentResultingAmount),
            requiredAmount = Mathf.Max(0, save.lastFragmentRequiredAmount)
        };
    }

    private static List<EquipmentSkinDefinition> Eligible(
        SaveData save, CollectionCategory category)
    {
        List<EquipmentSkinDefinition> result = new List<EquipmentSkinDefinition>();
        List<string> unlocked = EquipmentCustomization.GetUnlockedSkinIds(save, category);
        List<EquipmentSkinDefinition> skins = EquipmentCustomization.GetSortedSkins(category);
        for (int i = 0; i < skins.Count; i++)
        {
            EquipmentSkinDefinition skin = skins[i];
            if (!skin.UnlockedByDefault && skin.RequiredFragments > 0 &&
                !unlocked.Contains(skin.Id) &&
                skin.RequiredRank <= save.playerRank + 20)
                result.Add(skin);
        }
        return result;
    }

    private static EquipmentSkinDefinition WeightedPick(
        SaveData save, List<EquipmentSkinDefinition> pool, Func<float> rng)
    {
        float total = 0f;
        float[] weights = new float[pool.Count];
        for (int i = 0; i < pool.Count; i++)
        {
            EquipmentSkinDefinition skin = pool[i];
            float weight = RarityWeight(skin.Rarity);
            if (EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId) > 0)
                weight *= 1.5f;
            if (skin.RequiredRank > save.playerRank &&
                skin.RequiredRank <= save.playerRank + 10)
                weight *= 1.25f;
            if (skin.RequiredRank <= save.playerRank)
                weight *= 1.4f;
            weights[i] = weight;
            total += weight;
        }
        float roll = rng() * total;
        for (int i = 0; i < pool.Count; i++)
        {
            roll -= weights[i];
            if (roll <= 0f)
                return pool[i];
        }
        return pool[pool.Count - 1];
    }

    private static int RollAmount(CollectionRarity rarity, Func<float> rng)
    {
        switch (rarity)
        {
            case CollectionRarity.Common: return 1 + Mathf.FloorToInt(rng() * 3f);
            case CollectionRarity.Rare:
            case CollectionRarity.Epic: return 1 + Mathf.FloorToInt(rng() * 2f);
            default: return 1;
        }
    }

    private static float RarityWeight(CollectionRarity rarity)
    {
        switch (rarity)
        {
            case CollectionRarity.Common: return 45f;
            case CollectionRarity.Rare: return 28f;
            case CollectionRarity.Epic: return 15f;
            case CollectionRarity.Legendary: return 8f;
            case CollectionRarity.Mythic: return 3f;
            case CollectionRarity.Ancestral: return 1f;
            default: return 0f;
        }
    }

    private static void ClearSavedReward(SaveData save)
    {
        save.lastFragmentEquipmentId = "";
        save.lastFragmentAmount = 0;
        save.lastFragmentResultingAmount = 0;
        save.lastFragmentRequiredAmount = 0;
    }
}

public static class EquipmentUnlockService
{
    public static bool CanUnlock(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        if (save == null || skin == null ||
            EquipmentCustomization.GetUnlockedSkinIds(save, category).Contains(skin.Id))
            return false;
        return save.playerRank >= skin.RequiredRank &&
            EquipmentFragmentInventory.HasEnoughFragments(
                save, skin.FragmentEquipmentId, skin.RequiredFragments) &&
            save.coins >= skin.CoinCost;
    }

    public static bool TryUnlock(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        if (!CanUnlock(save, category, skin))
            return false;
        // Conditions rechecked before either balance is mutated.
        int oldCoins = save.coins;
        int oldFragments =
            EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId);
        if (!EquipmentFragmentInventory.SpendFragments(
                save, skin.FragmentEquipmentId, skin.RequiredFragments))
            return false;
        save.coins -= skin.CoinCost;
        List<string> unlocked = EquipmentCustomization.GetUnlockedSkinIds(save, category);
        if (!unlocked.Contains(skin.Id))
            unlocked.Add(skin.Id);
        else
        {
            save.coins = oldCoins;
            EquipmentFragmentEntry entry = null;
            for (int i = 0; i < save.equipmentFragments.Count; i++)
                if (save.equipmentFragments[i].equipmentId == skin.FragmentEquipmentId)
                    entry = save.equipmentFragments[i];
            if (entry != null) entry.amount = oldFragments;
            return false;
        }
        if (GameManager.Instance != null &&
            GameManager.Instance.GetSharedSave() == save)
            GameManager.Instance.SaveGame();
        else
            SaveSystem.Save(save);
        return true;
    }
}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
public static class EquipmentFragmentDebugTools
{
    public static void AddFragments(SaveData save, string equipmentId, int amount)
    {
        EquipmentFragmentInventory.AddFragments(save, equipmentId, amount);
    }

    public static void ResetFragments(SaveData save)
    {
        if (save != null)
            save.equipmentFragments = new List<EquipmentFragmentEntry>();
    }

    public static EquipmentFragmentReward SimulateEndGame(
        SaveData save, int levelReached, bool forceReward)
    {
        if (save == null)
            return new EquipmentFragmentReward();
        if (forceReward)
            save.fragmentGamesWithoutReward = 5;
        int simulatedRun = Math.Max(save.totalGames, save.lastFragmentRewardRunNumber) + 1;
        return EquipmentFragmentRewardService.TryGrantForRun(
            save, levelReached, simulatedRun);
    }

    public static string DescribeLastReward(SaveData save)
    {
        EquipmentFragmentReward reward =
            EquipmentFragmentRewardService.GetSavedReward(save);
        return reward.IsValid
            ? reward.equipmentId + " +" + reward.amount + " (" +
                reward.resultingAmount + "/" + reward.requiredAmount + ")"
            : "Aucun fragment obtenu";
    }
}
#endif
