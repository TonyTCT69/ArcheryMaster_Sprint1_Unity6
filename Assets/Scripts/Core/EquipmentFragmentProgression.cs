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
public sealed class ArrowEvolutionTier
{
    public int minimumLevel;
    public int maximumLevel;
    public CollectionRarity rarity;
    public string visualArrowId;

    public ArrowEvolutionTier(
        int minimum, int maximum, CollectionRarity tierRarity, string skinId)
    {
        minimumLevel = minimum;
        maximumLevel = maximum;
        rarity = tierRarity;
        visualArrowId = skinId;
    }
}

public static class ArrowEvolutionSystem
{
    public const string ProgressionId = EquipmentCustomization.ArrowBaseSkinId;
    private const int MigrationVersion = 1;
    private static readonly string[] legacyArrowIds = new string[0];
    private static readonly ArrowEvolutionTier[] tiers =
    {
        new ArrowEvolutionTier(1, 3, CollectionRarity.Common,
            EquipmentCustomization.ArrowBaseSkinId),
        new ArrowEvolutionTier(4, 7, CollectionRarity.Rare,
            "arrow_rare"),
        new ArrowEvolutionTier(8, 11, CollectionRarity.Epic,
            "arrow_epic"),
        new ArrowEvolutionTier(12, 15, CollectionRarity.Legendary,
            "arrow_legendary"),
        new ArrowEvolutionTier(16, 19, CollectionRarity.Mythic,
            "arrow_mythic"),
        new ArrowEvolutionTier(20, 20, CollectionRarity.Ancestral,
            "arrow_ancestral")
    };

    public static IReadOnlyList<ArrowEvolutionTier> Tiers { get { return tiers; } }

    public static bool IsEvolutionProgression(string progressionArrowId)
    {
        return progressionArrowId == EquipmentCustomization.ArrowBaseSkinId;
    }

    public static bool IsLegacyArrowId(string id)
    {
        for (int i = 0; i < legacyArrowIds.Length; i++)
            if (legacyArrowIds[i] == id) return true;
        return false;
    }

    public static void MigrateLegacyProgression(SaveData save)
    {
        if (save == null || save.singleArrowMigrationVersion >= MigrationVersion)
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
            if (entry.equipmentId == ProgressionId || IsLegacyArrowId(entry.equipmentId))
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
            if (entry.objectId == ProgressionId || IsLegacyArrowId(entry.objectId))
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
        save.selectedArrowSkinId = ProgressionId;
        if (save.unlockedProjectileSkinIds == null)
            save.unlockedProjectileSkinIds = new List<string>();
        save.unlockedProjectileSkinIds.RemoveAll(id => IsLegacyArrowId(id));
        if (!save.unlockedProjectileSkinIds.Contains(ProgressionId))
            save.unlockedProjectileSkinIds.Add(ProgressionId);
        save.singleArrowMigrationVersion = MigrationVersion;
    }

    public static ArrowEvolutionTier GetTier(int level)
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
        string progressionArrowId, int level)
    {
        string visualId = IsEvolutionProgression(progressionArrowId)
            ? GetTier(level).visualArrowId : progressionArrowId;
        return EquipmentCustomization.GetSkin(CollectionCategory.Arrow, visualId) ??
            EquipmentCustomization.GetSkin(
                CollectionCategory.Arrow, EquipmentCustomization.ArrowBaseSkinId);
    }

    public static EquipmentSkinDefinition GetVisualSkin(
        SaveData save, string progressionArrowId)
    {
        return GetVisualSkin(
            progressionArrowId,
            EquipmentUpgradeSystem.GetLevel(save, progressionArrowId));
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
        if (ArrowEvolutionSystem.IsLegacyArrowId(objectId))
            objectId = ArrowEvolutionSystem.ProgressionId;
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
            !EquipmentRankAccess.CanUseEquipment(save, skin) ||
            (category == CollectionCategory.Arrow &&
             skin.Id != ArrowEvolutionSystem.ProgressionId &&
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

    public static float GetBowScoreBonus(int upgradeLevel)
    {
        return GetUpgradeBonus(upgradeLevel);
    }

    public static float GetBowGoldBonus(int upgradeLevel)
    {
        return GetUpgradeBonus(upgradeLevel);
    }

    public static float GetArrowExperienceBonus(int upgradeLevel)
    {
        return GetUpgradeBonus(upgradeLevel);
    }

    public static float GetArrowGoldBonus(int upgradeLevel)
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
        if (ArrowEvolutionSystem.IsLegacyArrowId(equipmentId))
            equipmentId = ArrowEvolutionSystem.ProgressionId;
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
    public static readonly IReadOnlyDictionary<CollectionRarity, int>
        FragmentRarityWeights =
            new Dictionary<CollectionRarity, int>
            {
                { CollectionRarity.Common, 25 },
                { CollectionRarity.Rare, 25 },
                { CollectionRarity.Epic, 25 },
                { CollectionRarity.Legendary, 15 },
                { CollectionRarity.Mythic, 7 },
                { CollectionRarity.Ancestral, 3 }
            };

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
        CollectionRarity rarity = forcedRarity ?? RollFragmentRarity(rng);
        List<EquipmentSkinDefinition> pool = Eligible(rarity);
        if (pool.Count == 0)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogError("Aucun fragment d'arc ou de flèche valide pour la rareté " +
                rarity + ". Le tirage est ignoré.");
#endif
            return;
        }
        EquipmentSkinDefinition selected = SelectFragmentEquipment(rarity, rng);
        if (selected == null)
            return;
        string rewardId = selected.FamilyKind == EquipmentFamilyKind.Projectile &&
            selected.Id == EquipmentCustomization.ArrowBaseSkinId
            ? ArrowEvolutionSystem.ProgressionId : selected.FragmentEquipmentId;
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

    private static List<EquipmentSkinDefinition> Eligible(CollectionRarity rarity)
    {
        List<EquipmentSkinDefinition> result = new List<EquipmentSkinDefinition>();
        CollectionCategory[] categories = { CollectionCategory.Bow, CollectionCategory.Arrow };
        for (int c = 0; c < categories.Length; c++)
        {
            List<EquipmentSkinDefinition> skins =
                EquipmentCustomization.GetSortedSkins(categories[c]);
            for (int i = 0; i < skins.Count; i++)
                if (skins[i].Rarity == rarity &&
                    (skins[i].UnlockedByDefault || skins[i].RequiredFragments > 0) &&
                    !string.IsNullOrWhiteSpace(skins[i].FragmentEquipmentId))
                    result.Add(skins[i]);
        }
        return result;
    }

    public static IReadOnlyList<string> GetRewardableEquipmentIds()
    {
        List<string> ids = new List<string>();
        CollectionCategory[] categories = { CollectionCategory.Bow, CollectionCategory.Arrow };
        for (int c = 0; c < categories.Length; c++)
        {
            List<EquipmentSkinDefinition> skins =
                EquipmentCustomization.GetSortedSkins(categories[c]);
            for (int i = 0; i < skins.Count; i++)
                if (!string.IsNullOrWhiteSpace(skins[i].FragmentEquipmentId))
                    ids.Add(skins[i].FragmentEquipmentId);
        }
        return ids.AsReadOnly();
    }

    public static IReadOnlyList<string> GetRewardableEquipmentIds(CollectionRarity rarity)
    {
        List<EquipmentSkinDefinition> pool = Eligible(rarity);
        List<string> ids = new List<string>(pool.Count);
        for (int i = 0; i < pool.Count; i++)
            ids.Add(pool[i].FragmentEquipmentId);
        return ids.AsReadOnly();
    }

    public static CollectionRarity RollFragmentRarity(Func<float> rng)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        int totalWeight = 0;
        foreach (KeyValuePair<CollectionRarity, int> entry in FragmentRarityWeights)
            if (entry.Value > 0)
                totalWeight += entry.Value;
        if (totalWeight <= 0)
            throw new InvalidOperationException("La somme des poids de fragments doit être positive.");

        float randomValue = Mathf.Clamp01(rng());
        int roll = Mathf.Min(totalWeight - 1, Mathf.FloorToInt(randomValue * totalWeight));
        int cumulative = 0;
        foreach (KeyValuePair<CollectionRarity, int> entry in FragmentRarityWeights)
        {
            if (entry.Value <= 0)
                continue;
            cumulative += entry.Value;
            if (roll < cumulative)
                return entry.Key;
        }
        throw new InvalidOperationException("Le tirage pondéré de rareté a échoué.");
    }

    public static EquipmentSkinDefinition SelectFragmentEquipment(
        CollectionRarity rarity, Func<float> rng)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        List<EquipmentSkinDefinition> pool = Eligible(rarity);
        if (pool.Count == 0)
            return null;
        int index = Mathf.Min(
            pool.Count - 1, Mathf.FloorToInt(Mathf.Clamp01(rng()) * pool.Count));
        return pool[index];
    }

    public static bool ValidateFragmentRewardTable(bool logErrors = true)
    {
        bool valid = true;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (CollectionRarity rarity in Enum.GetValues(typeof(CollectionRarity)))
        {
            int weight;
            if (!FragmentRarityWeights.TryGetValue(rarity, out weight) || weight <= 0)
            {
                valid = false;
                if (logErrors)
                    Debug.LogError("Poids de fragment absent, nul ou négatif : " + rarity + ".");
            }
            List<EquipmentSkinDefinition> pool = Eligible(rarity);
            if (pool.Count == 0)
            {
                valid = false;
                if (logErrors)
                    Debug.LogError("Aucun fragment valide pour la rareté " + rarity + ".");
            }
            for (int i = 0; i < pool.Count; i++)
            {
                string id = pool[i].FragmentEquipmentId;
                if (!ids.Add(id) || id.IndexOf("crossbow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    id.IndexOf("bolt", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    valid = false;
                    if (logErrors)
                        Debug.LogError("Identifiant de fragment interdit ou dupliqué : " + id + ".");
                }
            }
        }
        return valid;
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
        int weight;
        return FragmentRarityWeights.TryGetValue(rarity, out weight) ? weight : 0f;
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

public enum UnlockResult
{
    Success,
    RankTooLow,
    NotEnoughFragments,
    AlreadyUnlocked,
    InvalidEquipment
}

public static class EquipmentUnlockService
{
    public const int RequiredFragmentsToUnlock = 10;

    public static bool CanUnlock(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        if (save == null || skin == null ||
            EquipmentCustomization.GetUnlockedSkinIds(save, category).Contains(skin.Id))
            return false;
        return save.playerRank >= skin.RequiredRank &&
            (skin.UnlockedByDefault ||
             EquipmentFragmentInventory.HasEnoughFragments(
                save, skin.FragmentEquipmentId, RequiredFragmentsToUnlock));
    }

    public static bool TryUnlock(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        return TryUnlockEquipment(save, category, skin) == UnlockResult.Success;
    }

    public static UnlockResult TryUnlockEquipment(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        if (save == null || skin == null)
            return UnlockResult.InvalidEquipment;
        List<string> unlocked =
            EquipmentCustomization.GetUnlockedSkinIds(save, category);
        if (unlocked.Contains(skin.Id))
            return UnlockResult.AlreadyUnlocked;
        if (save.playerRank < skin.RequiredRank)
            return UnlockResult.RankTooLow;
        int fragmentCost =
            skin.UnlockedByDefault ? 0 : RequiredFragmentsToUnlock;
        if (!EquipmentFragmentInventory.HasEnoughFragments(
                save, skin.FragmentEquipmentId, fragmentCost))
            return UnlockResult.NotEnoughFragments;

        // Conditions rechecked before either balance is mutated.
        int oldFragments =
            EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId);
        if (!EquipmentFragmentInventory.SpendFragments(
                save, skin.FragmentEquipmentId, fragmentCost))
            return UnlockResult.NotEnoughFragments;
        if (!unlocked.Contains(skin.Id))
            unlocked.Add(skin.Id);
        else
        {
            EquipmentFragmentEntry entry = null;
            for (int i = 0; i < save.equipmentFragments.Count; i++)
                if (save.equipmentFragments[i].equipmentId == skin.FragmentEquipmentId)
                    entry = save.equipmentFragments[i];
            if (entry != null) entry.amount = oldFragments;
            return UnlockResult.AlreadyUnlocked;
        }
        if (GameManager.Instance != null &&
            GameManager.Instance.GetSharedSave() == save)
            GameManager.Instance.SaveGame();
        else
            SaveSystem.Save(save);
        return UnlockResult.Success;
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
