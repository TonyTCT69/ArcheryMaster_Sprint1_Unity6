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
public sealed class EquipmentUpgradeEntry
{
    public string objectId;
    public int upgradeLevel = 1;
}

[Serializable]
public struct UpgradeCost
{
    public int targetLevel;
    public int fragmentCost;
    public int goldCost;

    public UpgradeCost(int level, int fragments, int gold)
    {
        targetLevel = level;
        fragmentCost = fragments;
        goldCost = gold;
    }
}

[Serializable]
public sealed class BoltEvolutionTier
{
    public int minimumLevel;
    public int maximumLevel;
    public CollectionRarity rarity;
    public string visualBoltId;

    public BoltEvolutionTier(
        int minimum, int maximum, CollectionRarity tierRarity, string skinId)
    {
        minimumLevel = minimum;
        maximumLevel = maximum;
        rarity = tierRarity;
        visualBoltId = skinId;
    }
}

public static class BoltEvolutionSystem
{
    public const string ProgressionId = EquipmentCustomization.BoltBaseSkinId;
    private const int MigrationVersion = 1;
    private static readonly string[] legacyBoltIds =
    {
        "projectile_skin_bolt_hunting",
        "projectile_skin_bolt_royal",
        "projectile_skin_bolt_dragon_scale",
        "projectile_skin_bolt_phoenix",
        "projectile_skin_bolt_divine"
    };
    private static readonly BoltEvolutionTier[] tiers =
    {
        new BoltEvolutionTier(1, 3, CollectionRarity.Common,
            EquipmentCustomization.BoltBaseSkinId),
        new BoltEvolutionTier(4, 7, CollectionRarity.Rare,
            "projectile_skin_bolt_hunting"),
        new BoltEvolutionTier(8, 11, CollectionRarity.Epic,
            "projectile_skin_bolt_royal"),
        new BoltEvolutionTier(12, 15, CollectionRarity.Legendary,
            "projectile_skin_bolt_dragon_scale"),
        new BoltEvolutionTier(16, 19, CollectionRarity.Mythic,
            "projectile_skin_bolt_phoenix"),
        new BoltEvolutionTier(20, 20, CollectionRarity.Ancestral,
            "projectile_skin_bolt_divine")
    };

    public static IReadOnlyList<BoltEvolutionTier> Tiers { get { return tiers; } }

    public static bool IsEvolutionProgression(string progressionBoltId)
    {
        return progressionBoltId == EquipmentCustomization.BoltBaseSkinId;
    }

    public static bool IsLegacyBoltId(string id)
    {
        for (int i = 0; i < legacyBoltIds.Length; i++)
            if (legacyBoltIds[i] == id) return true;
        return false;
    }

    public static void MigrateLegacyProgression(SaveData save)
    {
        if (save == null || save.singleBoltMigrationVersion >= MigrationVersion)
            return;
        if (save.equipmentFragments == null)
            save.equipmentFragments = new List<EquipmentFragmentEntry>();
        if (save.equipmentUpgrades == null)
            save.equipmentUpgrades = new List<EquipmentUpgradeEntry>();

        int fragments = 0;
        int migratedLevel = EquipmentUpgradeSystem.MinimumLevel;
        bool baseLevelFound = false;
        int highestLegacyLevel = EquipmentUpgradeSystem.MinimumLevel;
        for (int i = save.equipmentFragments.Count - 1; i >= 0; i--)
        {
            EquipmentFragmentEntry entry = save.equipmentFragments[i];
            if (entry == null) { save.equipmentFragments.RemoveAt(i); continue; }
            if (entry.equipmentId == ProgressionId || IsLegacyBoltId(entry.equipmentId))
            {
                fragments += Mathf.Max(0, entry.amount);
                save.equipmentFragments.RemoveAt(i);
            }
        }
        save.equipmentFragments.Add(new EquipmentFragmentEntry
            { equipmentId = ProgressionId, amount = fragments });

        for (int i = save.equipmentUpgrades.Count - 1; i >= 0; i--)
        {
            EquipmentUpgradeEntry entry = save.equipmentUpgrades[i];
            if (entry == null) { save.equipmentUpgrades.RemoveAt(i); continue; }
            if (entry.objectId == ProgressionId || IsLegacyBoltId(entry.objectId))
            {
                if (entry.objectId == ProgressionId)
                {
                    migratedLevel = entry.upgradeLevel;
                    baseLevelFound = true;
                }
                else
                    highestLegacyLevel = Mathf.Max(
                        highestLegacyLevel, entry.upgradeLevel);
                save.equipmentUpgrades.RemoveAt(i);
            }
        }
        if (!baseLevelFound) migratedLevel = highestLegacyLevel;
        save.equipmentUpgrades.Add(new EquipmentUpgradeEntry {
            objectId = ProgressionId,
            upgradeLevel = Mathf.Clamp(migratedLevel,
                EquipmentUpgradeSystem.MinimumLevel,
                EquipmentUpgradeSystem.MaximumLevel)
        });
        save.selectedProjectileSkinId = ProgressionId;
        save.selectedBoltSkinId = ProgressionId;
        if (save.unlockedProjectileSkinIds == null)
            save.unlockedProjectileSkinIds = new List<string>();
        save.unlockedProjectileSkinIds.RemoveAll(id => IsLegacyBoltId(id));
        if (!save.unlockedProjectileSkinIds.Contains(ProgressionId))
            save.unlockedProjectileSkinIds.Add(ProgressionId);
        save.singleBoltMigrationVersion = MigrationVersion;
    }

    public static BoltEvolutionTier GetTier(int level)
    {
        int sanitized = Mathf.Clamp(
            level, EquipmentUpgradeSystem.MinimumLevel,
            EquipmentUpgradeSystem.MaxUpgradeLevel);
        for (int i = 0; i < tiers.Length; i++)
            if (sanitized >= tiers[i].minimumLevel &&
                sanitized <= tiers[i].maximumLevel)
                return tiers[i];
        return tiers[0];
    }

    public static EquipmentSkinDefinition GetVisualSkin(
        string progressionBoltId, int level)
    {
        string visualId = IsEvolutionProgression(progressionBoltId)
            ? GetTier(level).visualBoltId : progressionBoltId;
        return EquipmentCustomization.GetSkin(CollectionCategory.Arrow, visualId) ??
            EquipmentCustomization.GetSkin(
                CollectionCategory.Arrow, EquipmentCustomization.BoltBaseSkinId);
    }

    public static EquipmentSkinDefinition GetVisualSkin(
        SaveData save, string progressionBoltId)
    {
        return GetVisualSkin(
            progressionBoltId,
            EquipmentUpgradeSystem.GetLevel(save, progressionBoltId));
    }
}

public static class EquipmentUpgradeSystem
{
    public const int MinimumLevel = 1;
    public const int MaxUpgradeLevel = 20;
    public const int MaximumLevel = MaxUpgradeLevel;

    private static readonly UpgradeCost[] costs =
    {
        new UpgradeCost(2, 5, 100),
        new UpgradeCost(3, 8, 200),
        new UpgradeCost(4, 12, 350),
        new UpgradeCost(5, 18, 550),
        new UpgradeCost(6, 25, 800),
        new UpgradeCost(7, 35, 1200),
        new UpgradeCost(8, 48, 1700),
        new UpgradeCost(9, 65, 2400),
        new UpgradeCost(10, 85, 3300),
        new UpgradeCost(11, 105, 4300),
        new UpgradeCost(12, 128, 5500),
        new UpgradeCost(13, 154, 6900),
        new UpgradeCost(14, 183, 8500),
        new UpgradeCost(15, 215, 10300),
        new UpgradeCost(16, 250, 12300),
        new UpgradeCost(17, 288, 14500),
        new UpgradeCost(18, 329, 16900),
        new UpgradeCost(19, 373, 19500),
        new UpgradeCost(20, 420, 22300)
    };

    public static IReadOnlyList<UpgradeCost> Costs { get { return costs; } }

    public static int GetLevel(SaveData save, string objectId)
    {
        if (BoltEvolutionSystem.IsLegacyBoltId(objectId))
            objectId = BoltEvolutionSystem.ProgressionId;
        EquipmentUpgradeEntry entry = Find(save, objectId, false);
        return entry == null ? MinimumLevel :
            Mathf.Clamp(entry.upgradeLevel, MinimumLevel, MaximumLevel);
    }

    public static UpgradeCost GetCostForTargetLevel(int targetLevel)
    {
        int index = Mathf.Clamp(targetLevel, 2, MaximumLevel) - 2;
        return costs[index];
    }

    public static bool CanUpgrade(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        if (save == null || skin == null ||
            (category != CollectionCategory.Bow && category != CollectionCategory.Arrow) ||
            (category == CollectionCategory.Arrow &&
             skin.Id != BoltEvolutionSystem.ProgressionId &&
             EvolvingEquipmentFamilies.FindFamilyForTier(skin.Id) == null) ||
            (!EquipmentCustomization.GetUnlockedSkinIds(save, category).Contains(skin.Id) &&
             !(save.unlockedBowIds != null && save.unlockedBowIds.Contains(skin.Id)) &&
             !(save.unlockedArrowIds != null && save.unlockedArrowIds.Contains(skin.Id))))
            return false;
        int level = GetLevel(save, skin.Id);
        if (level >= MaximumLevel)
            return false;
        UpgradeCost cost = GetCostForTargetLevel(level + 1);
        return save.coins >= cost.goldCost &&
            EquipmentFragmentInventory.HasEnoughFragments(
                save, skin.FragmentEquipmentId, cost.fragmentCost);
    }

    public static bool TryUpgrade(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        if (!CanUpgrade(save, category, skin))
            return false;

        EquipmentUpgradeEntry entry = Find(save, skin.Id, true);
        int oldLevel = entry.upgradeLevel;
        int oldCoins = save.coins;
        int oldFragments =
            EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId);
        UpgradeCost cost = GetCostForTargetLevel(oldLevel + 1);

        if (!EquipmentFragmentInventory.SpendFragments(
                save, skin.FragmentEquipmentId, cost.fragmentCost))
            return false;

        save.coins -= cost.goldCost;
        entry.upgradeLevel = oldLevel + 1;
        if (entry.upgradeLevel < MinimumLevel || entry.upgradeLevel > MaximumLevel)
        {
            entry.upgradeLevel = oldLevel;
            save.coins = oldCoins;
            RestoreFragments(save, skin.FragmentEquipmentId, oldFragments);
            return false;
        }

        Persist(save);
        return true;
    }

    public static float GetCrossbowScoreBonus(int upgradeLevel)
    {
        return GetUpgradeBonus(upgradeLevel);
    }

    public static float GetCrossbowGoldBonus(int upgradeLevel)
    {
        return GetUpgradeBonus(upgradeLevel);
    }

    public static float GetBoltExperienceBonus(int upgradeLevel)
    {
        return GetUpgradeBonus(upgradeLevel);
    }

    public static float GetBoltGoldBonus(int upgradeLevel)
    {
        return GetUpgradeBonus(upgradeLevel);
    }

    private static float GetUpgradeBonus(int upgradeLevel)
    {
        int level = Mathf.Clamp(upgradeLevel, MinimumLevel, MaximumLevel);
        int earlySteps = Mathf.Min(level, 10) - 1;
        int advancedSteps = Mathf.Max(0, level - 10);
        return earlySteps * 0.02f + advancedSteps * 0.01f;
    }

    public static void Sanitize(SaveData save)
    {
        if (save == null)
            return;
        if (save.equipmentUpgrades == null)
            save.equipmentUpgrades = new List<EquipmentUpgradeEntry>();
        Dictionary<string, EquipmentUpgradeEntry> unique =
            new Dictionary<string, EquipmentUpgradeEntry>(StringComparer.Ordinal);
        for (int i = 0; i < save.equipmentUpgrades.Count; i++)
        {
            EquipmentUpgradeEntry entry = save.equipmentUpgrades[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.objectId))
                continue;
            entry.upgradeLevel = Mathf.Clamp(
                entry.upgradeLevel, MinimumLevel, MaximumLevel);
            EquipmentUpgradeEntry existing;
            if (!unique.TryGetValue(entry.objectId, out existing) ||
                entry.upgradeLevel > existing.upgradeLevel)
                unique[entry.objectId] = entry;
        }
        save.equipmentUpgrades = new List<EquipmentUpgradeEntry>(unique.Values);
    }

    public static void ResetUpgrades(SaveData save)
    {
        if (save != null)
            save.equipmentUpgrades = new List<EquipmentUpgradeEntry>();
    }

    private static EquipmentUpgradeEntry Find(
        SaveData save, string objectId, bool create)
    {
        if (save == null || string.IsNullOrWhiteSpace(objectId))
            return null;
        if (save.equipmentUpgrades == null)
            save.equipmentUpgrades = new List<EquipmentUpgradeEntry>();
        for (int i = 0; i < save.equipmentUpgrades.Count; i++)
        {
            EquipmentUpgradeEntry entry = save.equipmentUpgrades[i];
            if (entry != null && entry.objectId == objectId)
                return entry;
        }
        if (!create)
            return null;
        EquipmentUpgradeEntry added =
            new EquipmentUpgradeEntry { objectId = objectId, upgradeLevel = MinimumLevel };
        save.equipmentUpgrades.Add(added);
        return added;
    }

    private static void RestoreFragments(SaveData save, string objectId, int amount)
    {
        for (int i = 0; i < save.equipmentFragments.Count; i++)
        {
            if (save.equipmentFragments[i].equipmentId == objectId)
            {
                save.equipmentFragments[i].amount = amount;
                return;
            }
        }
        save.equipmentFragments.Add(
            new EquipmentFragmentEntry { equipmentId = objectId, amount = amount });
    }

    private static void Persist(SaveData save)
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.GetSharedSave() == save)
            GameManager.Instance.SaveGame();
        else
            SaveSystem.Save(save);
    }
}

[Serializable]
public sealed class EquipmentFragmentReward
{
    public string equipmentId = "";
    public EquipmentFamilyKind equipmentType;
    public int amount;
    public int resultingAmount;
    public int requiredAmount;
    public CollectionRarity rarity;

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
        if (BoltEvolutionSystem.IsLegacyBoltId(equipmentId))
            equipmentId = BoltEvolutionSystem.ProgressionId;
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
    private struct RewardTier
    {
        public int extraRolls;
        public float extraChance;
        public RewardTier(int rolls, float chance)
        {
            extraRolls = rolls;
            extraChance = chance;
        }
    }

    public static float GetBaseDropChance(int levelReached)
    {
        return GetTier(levelReached).extraChance;
    }

    public static IReadOnlyList<EquipmentFragmentReward> TryGrantForRun(
        SaveData save, int levelReached, int runNumber,
        Func<float> random01 = null)
    {
        if (save == null)
            return new List<EquipmentFragmentReward>();
        EquipmentFragmentInventory.Sanitize(save);
        if (save.lastFragmentRewardRunNumber == runNumber)
            return GetSavedRewards(save);

        save.lastFragmentRewardRunNumber = runNumber;
        ClearSavedReward(save);
        Func<float> rng = random01 ?? (() => UnityEngine.Random.value);
        RewardTier tier = GetTier(levelReached);
        List<EquipmentFragmentReward> rolled = new List<EquipmentFragmentReward>();

        if (levelReached >= 10)
            AddRoll(save, levelReached, CollectionRarity.Common, rng, rolled);

        for (int i = 0; i < tier.extraRolls; i++)
        {
            if (rng() <= tier.extraChance)
                AddRoll(save, levelReached, null, rng, rolled);
        }

        if (rolled.Count == 0)
        {
            save.fragmentGamesWithoutReward++;
            return GetSavedRewards(save);
        }

        save.fragmentGamesWithoutReward = 0;
        for (int i = 0; i < rolled.Count; i++)
            EquipmentFragmentInventory.AddFragments(
                save, rolled[i].equipmentId, rolled[i].amount);
        for (int i = 0; i < rolled.Count; i++)
        {
            rolled[i].resultingAmount =
                EquipmentFragmentInventory.GetFragments(save, rolled[i].equipmentId);
            save.lastFragmentRewards.Add(rolled[i]);
        }
        SyncLegacyReward(save);
        return GetSavedRewards(save);
    }

    public static IReadOnlyList<EquipmentFragmentReward> GetSavedRewards(SaveData save)
    {
        if (save == null || save.lastFragmentRewards == null)
            return new List<EquipmentFragmentReward>();
        return save.lastFragmentRewards.AsReadOnly();
    }

    public static EquipmentFragmentReward GetSavedReward(SaveData save)
    {
        IReadOnlyList<EquipmentFragmentReward> rewards = GetSavedRewards(save);
        return rewards.Count > 0 ? rewards[0] : new EquipmentFragmentReward();
    }

    private static RewardTier GetTier(int level)
    {
        if (level >= 80) return new RewardTier(5, 0.75f);
        if (level >= 60) return new RewardTier(4, 0.65f);
        if (level >= 40) return new RewardTier(3, 0.55f);
        if (level >= 20) return new RewardTier(2, 0.45f);
        if (level >= 10) return new RewardTier(1, 0.35f);
        return new RewardTier(1, Mathf.Lerp(0.20f, 0.30f, Mathf.Clamp01((level - 1) / 8f)));
    }

    private static void AddRoll(
        SaveData save, int level, CollectionRarity? forcedRarity,
        Func<float> rng, List<EquipmentFragmentReward> rewards)
    {
        CollectionRarity rarity = forcedRarity ?? RollRarity(level, rng);
        List<EquipmentSkinDefinition> pool = Eligible(rarity, level);
        if (pool.Count == 0)
            return;
        int index = Mathf.Min(pool.Count - 1, Mathf.FloorToInt(rng() * pool.Count));
        EquipmentSkinDefinition selected = pool[index];
        string rewardId = selected.FamilyKind == EquipmentFamilyKind.Projectile &&
            selected.Id == EquipmentCustomization.BoltBaseSkinId
            ? BoltEvolutionSystem.ProgressionId : selected.FragmentEquipmentId;
        int amount = RollAmount(rarity, rng);
        for (int i = 0; i < rewards.Count; i++)
        {
            if (rewards[i].equipmentId != rewardId)
                continue;
            rewards[i].amount += amount;
            return;
        }
        rewards.Add(new EquipmentFragmentReward
        {
            equipmentId = rewardId,
            equipmentType = selected.FamilyKind,
            rarity = selected.Rarity,
            amount = amount,
            requiredAmount = selected.RequiredFragments
        });
    }

    private static List<EquipmentSkinDefinition> Eligible(
        CollectionRarity rarity, int level)
    {
        List<EquipmentSkinDefinition> result = new List<EquipmentSkinDefinition>();
        CollectionCategory[] categories = { CollectionCategory.Bow, CollectionCategory.Arrow };
        for (int c = 0; c < categories.Length; c++)
        {
            List<EquipmentSkinDefinition> skins =
                EquipmentCustomization.GetSortedSkins(categories[c]);
            for (int i = 0; i < skins.Count; i++)
                if (skins[i].Rarity == rarity &&
                    skins[i].RequiredRank <= Mathf.Max(1, level) &&
                    (skins[i].UnlockedByDefault || skins[i].RequiredFragments > 0) &&
                    !string.IsNullOrWhiteSpace(skins[i].FragmentEquipmentId))
                    result.Add(skins[i]);
        }
        AddEvolvingEligible(result, EvolvingEquipmentFamilies.Bow, rarity, level);
        AddEvolvingEligible(result, EvolvingEquipmentFamilies.Arrow, rarity, level);
        return result;
    }

    private static void AddEvolvingEligible(List<EquipmentSkinDefinition> result,
        EvolvingEquipmentFamily family, CollectionRarity rarity, int level)
    {
        if (family == null || family.Tiers == null) return;
        for (int i = 0; i < family.Tiers.Count; i++)
        {
            EvolvingEquipmentTier tier = family.Tiers[i];
            int requiredRank = CollectionRarityRankRequirement.GetMinimumRank(tier.Rarity);
            if (tier.Rarity != rarity || requiredRank > Mathf.Max(1, level)) continue;
            UpgradeCost nextCost = EquipmentUpgradeSystem.GetCostForTargetLevel(
                Mathf.Min(EquipmentUpgradeSystem.MaximumLevel, tier.MinimumLevel + 1));
            result.Add(new EquipmentSkinDefinition
            {
                Id = tier.Id,
                DisplayName = tier.DisplayName,
                ResourcePath = tier.GameplayResourcePath,
                FragmentEquipmentId = tier.Id,
                Rarity = tier.Rarity,
                FamilyKind = family.Kind,
                RequiredRank = requiredRank,
                RequiredFragments = nextCost.fragmentCost
            });
        }
    }

    private static CollectionRarity RollRarity(int level, Func<float> rng)
    {
        float total = 0f;
        float[] weights = new float[6];
        for (int i = 0; i < weights.Length; i++)
        {
            CollectionRarity rarity = (CollectionRarity)i;
            if (Eligible(rarity, level).Count > 0)
                weights[i] = GetRarityWeight(rarity, level);
            total += weights[i];
        }
        float roll = rng() * total;
        for (int i = 0; i < weights.Length; i++)
        {
            roll -= weights[i];
            if (roll <= 0f && weights[i] > 0f)
                return (CollectionRarity)i;
        }
        return CollectionRarity.Common;
    }

    private static int RollAmount(CollectionRarity rarity, Func<float> rng)
    {
        switch (rarity)
        {
            case CollectionRarity.Common: return 1 + Mathf.FloorToInt(rng() * 3f);
            case CollectionRarity.Rare: return 1 + Mathf.FloorToInt(rng() * 2f);
            default: return 1;
        }
    }

    public static float GetRarityWeight(CollectionRarity rarity, int level)
    {
        float progress = Mathf.Clamp01((level - 1) / 99f);
        float[] low = { 65f, 23f, 8f, 3f, 0.9f, 0.1f };
        float[] high = { 42f, 28f, 16f, 9f, 4f, 1f };
        int index = Mathf.Clamp((int)rarity, 0, 5);
        return Mathf.Lerp(low[index], high[index], progress);
    }

    private static void ClearSavedReward(SaveData save)
    {
        save.lastFragmentRewards = new List<EquipmentFragmentReward>();
        save.lastFragmentEquipmentId = "";
        save.lastFragmentAmount = 0;
        save.lastFragmentResultingAmount = 0;
        save.lastFragmentRequiredAmount = 0;
    }

    private static void SyncLegacyReward(SaveData save)
    {
        if (save.lastFragmentRewards.Count == 0)
            return;
        EquipmentFragmentReward first = save.lastFragmentRewards[0];
        save.lastFragmentEquipmentId = first.equipmentId;
        save.lastFragmentEquipmentType = (int)first.equipmentType;
        save.lastFragmentAmount = first.amount;
        save.lastFragmentResultingAmount = first.resultingAmount;
        save.lastFragmentRequiredAmount = first.requiredAmount;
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

    public static IReadOnlyList<EquipmentFragmentReward> SimulateEndGame(
        SaveData save, int levelReached, bool forceReward)
    {
        if (save == null)
            return new List<EquipmentFragmentReward>();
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
