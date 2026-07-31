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
public sealed class ArrowProgressionEntry
{
    public string itemId;
    public bool unlocked;
    public bool equipped;
}

public static class ArrowProgressionSnapshot
{
    public static void Rebuild(SaveData save)
    {
        if (save == null) return;
        var entries = new List<ArrowProgressionEntry>();
        List<EquipmentSkinDefinition> arrows =
            EquipmentCustomization.GetSortedSkins(CollectionCategory.Arrow);
        for (int i = 0; i < arrows.Count; i++)
        {
            EquipmentSkinDefinition arrow = arrows[i];
            entries.Add(new ArrowProgressionEntry {
                itemId = arrow.Id,
                unlocked = save.unlockedProjectileSkinIds != null &&
                    save.unlockedProjectileSkinIds.Contains(arrow.Id),
                equipped = save.selectedProjectileSkinId == arrow.Id
            });
        }
        save.arrowProgression = entries;
    }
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
        return false;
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
        return EquipmentCustomization.GetSkin(
                CollectionCategory.Arrow, progressionArrowId) ??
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
        objectId = EquipmentFragmentInventory.NormalizeEquipmentId(objectId);
        if (!string.IsNullOrEmpty(objectId) &&
            objectId.StartsWith("arrow_", StringComparison.Ordinal))
            return MinimumLevel;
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
        if (save == null || skin == null || category == CollectionCategory.Arrow ||
            (category != CollectionCategory.Bow && category != CollectionCategory.Arrow) ||
            (category == CollectionCategory.Arrow &&
             skin.Id != ArrowEvolutionSystem.ProgressionId &&
             EquipmentCustomization.GetSkin(category, skin.Id) == null &&
             EvolvingEquipmentFamilies.FindFamilyForTier(skin.Id) == null))
            return false;
        bool unlocked =
            EquipmentCustomization.GetUnlockedSkinIds(save, category).Contains(skin.Id) ||
            (save.unlockedBowIds != null && save.unlockedBowIds.Contains(skin.Id)) ||
            (save.unlockedArrowIds != null && save.unlockedArrowIds.Contains(skin.Id));
        if (!unlocked)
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
        return 0f;
    }

    public static float GetArrowGoldBonus(int upgradeLevel)
    {
        return 0f;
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
            entry.objectId =
                EquipmentFragmentInventory.NormalizeEquipmentId(entry.objectId);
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
        if (objectId == BowFragmentResource.Id ||
            EquipmentFragmentInventory.IsBowFragmentId(objectId))
        {
            save.bowFragments = Mathf.Max(0, amount);
            return;
        }
        if (objectId == ArrowFragmentResource.Id ||
            EquipmentFragmentInventory.IsArrowFragmentId(objectId))
        {
            save.arrowFragments = Mathf.Max(0, amount);
            return;
        }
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

public static class EffectFragmentResource
{
    public const string Id = "effect_fragment";
    public const string DisplayName = "Fragment d'effet";
    public const string Description =
        "Fragment universel utilisé pour débloquer et améliorer les effets visuels.";
    public const string IconResourcePath = "Textures/Gameplay/fx_fragment";
    public const int DropChancePercent = 90;
    public const int RewardQuantity = 1;
}

public static class BowFragmentResource
{
    public const string Id = "bow_fragment";
    public const string DisplayName = "Fragment d'arc";
    public const string Description =
        "Fragment universel utilisé pour débloquer ou améliorer les arcs.";
    public const int DropChancePercent = 70;
    public const int RewardQuantity = 1;
}

public static class ArrowFragmentResource
{
    public const string Id = "arrow_fragment";
    public const string DisplayName = "Fragment de flèche";
    public const string Description =
        "Fragment universel utilisé pour débloquer les skins de flèches.";
    public const int DropChancePercent = 90;
    public const int RewardQuantity = 1;
}

public static class UniversalFragmentMigration
{
    public static void Migrate(SaveData save)
    {
        if (save == null) return;
        if (save.equipmentFragments == null)
            save.equipmentFragments = new List<EquipmentFragmentEntry>();

        if (save.migration_universal_bow_fragments_v1 == 0)
        {
            save.bowFragments = Mathf.Max(0, save.bowFragments) +
                SumLegacy(save.equipmentFragments, true);
            save.migration_universal_bow_fragments_v1 = 1;
        }
        if (save.migration_universal_arrow_fragments_v1 == 0)
        {
            save.arrowFragments = Mathf.Max(0, save.arrowFragments) +
                SumLegacy(save.equipmentFragments, false);
            save.migration_universal_arrow_fragments_v1 = 1;
        }
    }

    private static int SumLegacy(
        List<EquipmentFragmentEntry> entries, bool bows)
    {
        int total = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            EquipmentFragmentEntry entry = entries[i];
            string id = entry == null ? null :
                EquipmentFragmentInventory.NormalizeEquipmentId(entry.equipmentId);
            bool matches = bows
                ? EquipmentFragmentInventory.IsBowFragmentId(id)
                : EquipmentFragmentInventory.IsArrowFragmentId(id);
            if (matches)
                total += Mathf.Max(0, entry.amount);
        }
        return total;
    }
}

public sealed class FragmentRarityDropRule
{
    public readonly int BaseChancePercent;
    public readonly int BonusChancePerStep;
    public readonly int MinimumQuantity;
    public readonly int MaximumQuantity;

    public FragmentRarityDropRule(
        int baseChancePercent, int bonusChancePerStep,
        int minimumQuantity, int maximumQuantity)
    {
        BaseChancePercent = baseChancePercent;
        BonusChancePerStep = bonusChancePerStep;
        MinimumQuantity = minimumQuantity;
        MaximumQuantity = maximumQuantity;
    }
}

public static class FragmentDropSettings
{
    public const int MinimumReachedLevel = 10;
    public const int LevelsPerBonusStep = 10;

    public static readonly FragmentRarityDropRule Common =
        new FragmentRarityDropRule(100, 0, 1, 3);
    public static readonly FragmentRarityDropRule Rare =
        new FragmentRarityDropRule(90, 1, 1, 2);
    public static readonly FragmentRarityDropRule Epic =
        new FragmentRarityDropRule(80, 2, 1, 2);
    public static readonly FragmentRarityDropRule Legendary =
        new FragmentRarityDropRule(60, 3, 1, 1);
    public static readonly FragmentRarityDropRule Mythic =
        new FragmentRarityDropRule(40, 4, 1, 1);
    public static readonly FragmentRarityDropRule Ancestral =
        new FragmentRarityDropRule(20, 5, 1, 1);

    public static readonly CollectionRarity[] OrderedRarities =
    {
        CollectionRarity.Common,
        CollectionRarity.Rare,
        CollectionRarity.Epic,
        CollectionRarity.Legendary,
        CollectionRarity.Mythic,
        CollectionRarity.Ancestral
    };

    public static FragmentRarityDropRule GetRule(CollectionRarity rarity)
    {
        switch (rarity)
        {
            case CollectionRarity.Common: return Common;
            case CollectionRarity.Rare: return Rare;
            case CollectionRarity.Epic: return Epic;
            case CollectionRarity.Legendary: return Legendary;
            case CollectionRarity.Mythic: return Mythic;
            case CollectionRarity.Ancestral: return Ancestral;
            default: throw new ArgumentOutOfRangeException("rarity");
        }
    }
}

public static class EquipmentFragmentInventory
{
    public static string NormalizeEquipmentId(string equipmentId)
    {
        switch (equipmentId)
        {
            case "bolt":
            case "crossbow_bolt":
            case "projectile_common":
            case "arrow_novice":
                return "arrow_common";
            case "hunter_arrow":
                return "arrow_rare";
            case "ice_arrow":
                return "arrow_ice_rare";
            default:
                return equipmentId;
        }
    }

    public static int GetFragments(SaveData save, string equipmentId)
    {
        equipmentId = NormalizeEquipmentId(equipmentId);
        if (save == null) return 0;
        if (IsBowFragmentId(equipmentId) || equipmentId == BowFragmentResource.Id)
            return Mathf.Max(0, save.bowFragments);
        if (IsArrowFragmentId(equipmentId) || equipmentId == ArrowFragmentResource.Id)
            return Mathf.Max(0, save.arrowFragments);
        if (equipmentId == EffectFragmentResource.Id)
            return Mathf.Max(0, save.effectFragments);
        EquipmentFragmentEntry entry = Find(save, equipmentId);
        return entry == null ? 0 : Mathf.Max(0, entry.amount);
    }

    public static void AddFragments(SaveData save, string equipmentId, int amount)
    {
        if (save == null || string.IsNullOrWhiteSpace(equipmentId) || amount <= 0)
            return;
        equipmentId = NormalizeEquipmentId(equipmentId);
        if (equipmentId == EffectFragmentResource.Id)
        {
            save.effectFragments = Mathf.Max(0, save.effectFragments + amount);
            return;
        }
        if (IsBowFragmentId(equipmentId) || equipmentId == BowFragmentResource.Id)
        {
            save.bowFragments = Mathf.Max(0, save.bowFragments + amount);
            return;
        }
        if (IsArrowFragmentId(equipmentId) || equipmentId == ArrowFragmentResource.Id)
        {
            save.arrowFragments = Mathf.Max(0, save.arrowFragments + amount);
            return;
        }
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

    public static bool IsArrowFragmentId(string equipmentId)
    {
        string normalized = NormalizeEquipmentId(equipmentId);
        return !string.IsNullOrEmpty(normalized) &&
            normalized.StartsWith("arrow_", StringComparison.Ordinal);
    }

    public static bool IsBowFragmentId(string equipmentId)
    {
        return !string.IsNullOrEmpty(equipmentId) &&
            equipmentId.StartsWith("bow_", StringComparison.Ordinal) &&
            equipmentId != BowFragmentResource.Id;
    }

    public static bool HasEnoughFragments(SaveData save, string equipmentId, int requiredAmount)
    {
        return requiredAmount >= 0 && GetFragments(save, equipmentId) >= requiredAmount;
    }

    public static bool SpendFragments(SaveData save, string equipmentId, int amount)
    {
        equipmentId = NormalizeEquipmentId(equipmentId);
        if (amount < 0 || !HasEnoughFragments(save, equipmentId, amount))
            return false;
        if (IsBowFragmentId(equipmentId) || equipmentId == BowFragmentResource.Id)
        {
            save.bowFragments -= amount;
            return true;
        }
        if (IsArrowFragmentId(equipmentId) || equipmentId == ArrowFragmentResource.Id)
        {
            save.arrowFragments -= amount;
            return true;
        }
        if (equipmentId == EffectFragmentResource.Id)
        {
            save.effectFragments -= amount;
            return true;
        }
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
            entry.equipmentId = NormalizeEquipmentId(entry.equipmentId);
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
    public static void BeginRun(SaveData save)
    {
        if (save == null)
            return;
        ClearSavedReward(save);
    }

    public static IReadOnlyList<EquipmentFragmentReward> TryGrantForRunAndSave(
        SaveData save, int levelReached, int runNumber,
        Action saveImmediately, Func<float> random01 = null)
    {
        IReadOnlyList<EquipmentFragmentReward> rewards =
            TryGrantForRun(save, levelReached, runNumber, random01);
        if (saveImmediately != null)
            saveImmediately();
        return rewards;
    }

    public static float GetBaseDropChance(int levelReached)
    {
        return levelReached >= FragmentDropSettings.MinimumReachedLevel ? 1f : 0f;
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

        ClearSavedReward(save);
        if (levelReached < FragmentDropSettings.MinimumReachedLevel)
        {
            save.fragmentGamesWithoutReward++;
            save.lastFragmentRewardRunNumber = runNumber;
            return GetSavedRewards(save);
        }

        Func<float> rng = random01 ?? (() => UnityEngine.Random.value);
        List<EquipmentFragmentReward> rewards =
            GenerateFragmentRewards(levelReached, rng,
                EquipmentBonusProvider.GetEquippedBowRewardBonusChance(save));

        save.fragmentGamesWithoutReward = 0;
        ApplyRewards(save, rewards);
        save.lastFragmentRewardRunNumber = runNumber;
        return GetSavedRewards(save);
    }

    public static void ApplyRewards(
        SaveData save, IReadOnlyList<EquipmentFragmentReward> rewards)
    {
        if (save == null || rewards == null)
            return;
        ClearSavedReward(save);
        for (int i = 0; i < rewards.Count; i++)
            if (rewards[i] != null && rewards[i].IsValid)
            {
                EquipmentFragmentInventory.AddFragments(
                    save, rewards[i].equipmentId, rewards[i].amount);
            }
        for (int i = 0; i < rewards.Count; i++)
        {
            if (rewards[i] == null || !rewards[i].IsValid)
                continue;
            rewards[i].resultingAmount =
                EquipmentFragmentInventory.GetFragments(
                    save, rewards[i].equipmentId);
            save.lastFragmentRewards.Add(rewards[i]);
        }
        SyncLegacyReward(save);
    }

    public static IReadOnlyList<EquipmentFragmentReward> GetSavedRewards(
        SaveData save)
    {
        if (save == null || save.lastFragmentRewards == null)
            return new List<EquipmentFragmentReward>();
        return save.lastFragmentRewards.AsReadOnly();
    }

    public static EquipmentFragmentReward GetSavedReward(SaveData save)
    {
        IReadOnlyList<EquipmentFragmentReward> rewards = GetSavedRewards(save);
        return rewards.Count > 0 ? rewards[0] :
            new EquipmentFragmentReward();
    }

    public static List<EquipmentFragmentReward> GenerateFragmentRewards(
        int reachedLevel, Func<float> rng)
    {
        return GenerateFragmentRewards(reachedLevel, rng, 0f);
    }

    public static List<EquipmentFragmentReward> GenerateFragmentRewards(
        int reachedLevel, Func<float> rng, float bonusRewardChancePercent)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        var rewards = new List<EquipmentFragmentReward>(3);
        if (reachedLevel < FragmentDropSettings.MinimumReachedLevel)
            return rewards;

        int maxFragmentsPerCategory = reachedLevel >= 50 ? 5 : 3;
        int bowFragmentsEarned = 0;
        int arrowFragmentsEarned = 0;
        int effectFragmentsEarned = 0;

        for (int opportunity = 0;
             opportunity < FragmentDropSettings.OrderedRarities.Length;
             opportunity++)
        {
            if (bowFragmentsEarned < maxFragmentsPerCategory &&
                RollPercent(BowFragmentResource.DropChancePercent + bonusRewardChancePercent, rng))
                bowFragmentsEarned++;
            if (arrowFragmentsEarned < maxFragmentsPerCategory &&
                RollPercent(ArrowFragmentResource.DropChancePercent + bonusRewardChancePercent, rng))
                arrowFragmentsEarned++;
            if (effectFragmentsEarned < maxFragmentsPerCategory &&
                RollPercent(EffectFragmentResource.DropChancePercent + bonusRewardChancePercent, rng))
                effectFragmentsEarned++;
        }

        AddUniversalReward(rewards, BowFragmentResource.Id,
            EquipmentFamilyKind.Weapon, bowFragmentsEarned);
        AddUniversalReward(rewards, ArrowFragmentResource.Id,
            EquipmentFamilyKind.Projectile, arrowFragmentsEarned);
        AddUniversalReward(rewards, EffectFragmentResource.Id,
            EquipmentFamilyKind.Projectile, effectFragmentsEarned);
        return rewards;
    }

    public static void GenerateBowFragmentRewards(
        int reachedLevel, Func<float> rng,
        List<EquipmentFragmentReward> rewards)
    {
        GenerateUniversalCategoryRewards(
            BowFragmentResource.Id, EquipmentFamilyKind.Weapon,
            BowFragmentResource.DropChancePercent, reachedLevel, rng, rewards);
    }

    public static void GenerateArrowFragmentRewards(
        int reachedLevel, Func<float> rng,
        List<EquipmentFragmentReward> rewards)
    {
        GenerateUniversalCategoryRewards(
            ArrowFragmentResource.Id, EquipmentFamilyKind.Projectile,
            ArrowFragmentResource.DropChancePercent, reachedLevel, rng, rewards);
    }

    public static void GenerateEffectFragmentRewards(
        int reachedLevel, Func<float> rng,
        List<EquipmentFragmentReward> rewards)
    {
        GenerateUniversalCategoryRewards(
            EffectFragmentResource.Id, EquipmentFamilyKind.Projectile,
            EffectFragmentResource.DropChancePercent, reachedLevel, rng, rewards);
    }

    private static void GenerateUniversalCategoryRewards(
        string equipmentId, EquipmentFamilyKind equipmentType,
        int dropChancePercent, int reachedLevel, Func<float> rng,
        List<EquipmentFragmentReward> rewards)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        if (rewards == null)
            throw new ArgumentNullException("rewards");
        if (reachedLevel < FragmentDropSettings.MinimumReachedLevel)
            return;

        int maxFragmentsPerCategory = reachedLevel >= 50 ? 5 : 3;
        int fragmentsEarned = 0;
        for (int opportunity = 0;
             opportunity < FragmentDropSettings.OrderedRarities.Length &&
             fragmentsEarned < maxFragmentsPerCategory;
             opportunity++)
            if (RollPercent(dropChancePercent, rng))
                fragmentsEarned++;

        AddUniversalReward(
            rewards, equipmentId, equipmentType, fragmentsEarned);
    }

    private static void AddUniversalReward(
        List<EquipmentFragmentReward> rewards, string equipmentId,
        EquipmentFamilyKind equipmentType, int amount)
    {
        if (amount <= 0)
            return;
        rewards.Add(new EquipmentFragmentReward
        {
            equipmentId = equipmentId,
            equipmentType = equipmentType,
            amount = amount
        });
    }

    private static void GenerateRewardsForEquipmentType(
        EquipmentFamilyKind equipmentType, int reachedLevel,
        Func<float> rng, List<EquipmentFragmentReward> rewards)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        for (int i = 0; i < FragmentDropSettings.OrderedRarities.Length; i++)
        {
            CollectionRarity rarity =
                FragmentDropSettings.OrderedRarities[i];
            if (!RollPercent(GetEffectiveDropChance(rarity, reachedLevel), rng))
                continue;
            EquipmentSkinDefinition selected =
                SelectFragmentEquipment(equipmentType, rarity, rng);
            if (selected == null)
                throw new InvalidOperationException(
                    "Missing fragment reward for " + equipmentType + "/" + rarity);
            AddOrMergeReward(rewards, selected, RollQuantity(rarity, rng));
        }
    }

    public static int GetEffectiveDropChance(
        CollectionRarity rarity, int reachedLevel)
    {
        if (reachedLevel < FragmentDropSettings.MinimumReachedLevel)
            return 0;
        FragmentRarityDropRule rule = FragmentDropSettings.GetRule(rarity);
        int bonusSteps = Mathf.Max(0,
            (reachedLevel - FragmentDropSettings.MinimumReachedLevel) /
            FragmentDropSettings.LevelsPerBonusStep);
        return Mathf.Clamp(
            rule.BaseChancePercent +
            bonusSteps * rule.BonusChancePerStep, 0, 100);
    }

    public static bool RollPercent(int chancePercent, Func<float> rng)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        if (chancePercent <= 0)
            return false;
        if (chancePercent >= 100)
            return true;
        return Mathf.Clamp01(rng()) * 100f < chancePercent;
    }

    public static bool RollPercent(float chancePercent, Func<float> rng)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        float chance = Mathf.Clamp(chancePercent, 0f, 100f);
        return chance >= 100f || (chance > 0f && Mathf.Clamp01(rng()) * 100f < chance);
    }

    public static EquipmentSkinDefinition SelectFragmentEquipment(
        CollectionRarity rarity, Func<float> rng)
    {
        List<EquipmentSkinDefinition> pool = Eligible(null, rarity);
        return SelectFromPool(pool, rng);
    }

    public static EquipmentSkinDefinition SelectFragmentEquipment(
        EquipmentFamilyKind equipmentType, CollectionRarity rarity,
        Func<float> rng)
    {
        List<EquipmentSkinDefinition> pool = Eligible(equipmentType, rarity);
        return SelectFromPool(pool, rng);
    }

    public static IReadOnlyList<string> GetRewardableEquipmentIds()
    {
        var ids = new List<string>();
        foreach (CollectionRarity rarity in
            Enum.GetValues(typeof(CollectionRarity)))
            AddIds(ids, Eligible(null, rarity));
        return ids.AsReadOnly();
    }

    public static IReadOnlyList<string> GetRewardableEquipmentIds(
        CollectionRarity rarity)
    {
        var ids = new List<string>();
        AddIds(ids, Eligible(null, rarity));
        return ids.AsReadOnly();
    }

    public static bool ValidateFragmentRewardTable(bool logErrors = true)
    {
        bool valid = true;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (CollectionRarity rarity in
            Enum.GetValues(typeof(CollectionRarity)))
        {
            foreach (EquipmentFamilyKind type in
                Enum.GetValues(typeof(EquipmentFamilyKind)))
            {
                List<EquipmentSkinDefinition> pool = Eligible(type, rarity);
                if (pool.Count == 0)
                {
                    valid = false;
                    if (logErrors)
                        Debug.LogError("Missing fragment reward: " +
                            type + "/" + rarity);
                }
                for (int i = 0; i < pool.Count; i++)
                    ids.Add(pool[i].FragmentEquipmentId);
            }
        }
        return valid;
    }

    private static List<EquipmentSkinDefinition> Eligible(
        EquipmentFamilyKind? equipmentType, CollectionRarity rarity)
    {
        var result = new List<EquipmentSkinDefinition>();
        CollectionCategory[] categories =
            { CollectionCategory.Bow, CollectionCategory.Arrow };
        for (int c = 0; c < categories.Length; c++)
        {
            List<EquipmentSkinDefinition> skins =
                EquipmentCustomization.GetSortedSkins(categories[c]);
            for (int i = 0; i < skins.Count; i++)
                if ((!equipmentType.HasValue ||
                     skins[i].FamilyKind == equipmentType.Value) &&
                    skins[i].Rarity == rarity &&
                    !string.IsNullOrWhiteSpace(
                        skins[i].FragmentEquipmentId))
                    result.Add(skins[i]);
        }
        return result;
    }

    private static EquipmentSkinDefinition SelectFromPool(
        List<EquipmentSkinDefinition> pool, Func<float> rng)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        if (pool.Count == 0)
            return null;
        int index = Mathf.Min(pool.Count - 1,
            Mathf.FloorToInt(Mathf.Clamp01(rng()) * pool.Count));
        return pool[index];
    }

    private static void AddIds(
        List<string> ids, List<EquipmentSkinDefinition> pool)
    {
        for (int i = 0; i < pool.Count; i++)
            if (!ids.Contains(pool[i].FragmentEquipmentId))
                ids.Add(pool[i].FragmentEquipmentId);
    }

    public static int RollQuantity(
        CollectionRarity rarity, Func<float> rng)
    {
        if (rng == null)
            throw new ArgumentNullException("rng");
        FragmentRarityDropRule rule = FragmentDropSettings.GetRule(rarity);
        int range = rule.MaximumQuantity - rule.MinimumQuantity + 1;
        int offset = Mathf.Min(range - 1,
            Mathf.FloorToInt(Mathf.Clamp01(rng()) * range));
        return rule.MinimumQuantity + offset;
    }

    private static void AddOrMergeReward(
        List<EquipmentFragmentReward> rewards,
        EquipmentSkinDefinition selected, int amount)
    {
        string rewardId = selected.FamilyKind == EquipmentFamilyKind.Weapon
            ? BowFragmentResource.Id : ArrowFragmentResource.Id;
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
    NotEnoughCoins,
    AlreadyUnlocked,
    InvalidEquipment
}

public static class EquipmentUnlockService
{
    public const int RequiredFragmentsToUnlock = 10;

    public static int GetCoinCost(
        CollectionCategory category, EquipmentSkinDefinition skin)
    {
        return 0;
    }

    public static int GetFragmentCost(EquipmentSkinDefinition skin)
    {
        return skin == null || skin.UnlockedByDefault
            ? 0 : Mathf.Max(0, skin.RequiredFragments);
    }

    public static bool CanUnlock(
        SaveData save, CollectionCategory category, EquipmentSkinDefinition skin)
    {
        if (save == null || skin == null ||
            EquipmentCustomization.GetUnlockedSkinIds(save, category).Contains(skin.Id))
            return false;
        return save.playerRank >= skin.RequiredRank &&
            EquipmentFragmentInventory.HasEnoughFragments(
                save, skin.FragmentEquipmentId, GetFragmentCost(skin)) &&
            save.coins >= GetCoinCost(category, skin);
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
        int fragmentCost = GetFragmentCost(skin);
        if (!EquipmentFragmentInventory.HasEnoughFragments(
                save, skin.FragmentEquipmentId, fragmentCost))
            return UnlockResult.NotEnoughFragments;
        int coinCost = GetCoinCost(category, skin);
        if (save.coins < coinCost)
            return UnlockResult.NotEnoughCoins;

        // Conditions rechecked before either balance is mutated.
        int oldFragments =
            EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId);
        int oldCoins = save.coins;
        if (!EquipmentFragmentInventory.SpendFragments(
                save, skin.FragmentEquipmentId, fragmentCost))
            return UnlockResult.NotEnoughFragments;
        save.coins -= coinCost;
        if (!unlocked.Contains(skin.Id))
            unlocked.Add(skin.Id);
        else
        {
            if (skin.FragmentEquipmentId == BowFragmentResource.Id)
                save.bowFragments = oldFragments;
            else if (skin.FragmentEquipmentId == ArrowFragmentResource.Id)
                save.arrowFragments = oldFragments;
            save.coins = oldCoins;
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
