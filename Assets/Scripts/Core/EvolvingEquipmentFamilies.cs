using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class EvolvingEquipmentTier
{
    public string Id;
    public string DisplayName;
    public CollectionRarity Rarity;
    public int MinimumLevel;
    public int MaximumLevel;
    public string GameplayResourcePath;
    public string IconResourcePath;

    public EvolvingEquipmentTier(string id, string name, CollectionRarity rarity,
        int minimumLevel, int maximumLevel, string gameplayPath, string iconPath)
    {
        Id = id;
        DisplayName = name;
        Rarity = rarity;
        MinimumLevel = minimumLevel;
        MaximumLevel = maximumLevel;
        GameplayResourcePath = gameplayPath;
        IconResourcePath = iconPath;
    }
}

[Serializable]
public sealed class EvolvingEquipmentFamily
{
    public string Id;
    public string DisplayName;
    public EquipmentFamilyKind Kind;
    public WeaponType WeaponType;
    public ProjectileType ProjectileType;
    public string CompatibleFamilyId;
    public List<EvolvingEquipmentTier> Tiers;
}

public static class EquipmentRankAccess
{
    public static int GetRequiredRank(CollectionRarity rarity, int explicitRank = 0)
    {
        return CollectionRarityRankRequirement.GetRequiredRank(rarity, explicitRank);
    }

    public static bool CanUseEquipment(
        SaveData save, CollectionRarity rarity, int explicitRank = 0)
    {
        return save != null &&
            Mathf.Max(1, save.playerRank) >= GetRequiredRank(rarity, explicitRank);
    }

    public static bool CanUseEquipment(
        SaveData save, EquipmentSkinDefinition skin)
    {
        return skin != null &&
            CanUseEquipment(save, skin.Rarity, skin.RequiredRank);
    }

    public static bool CanUseEquipment(
        SaveData save, EvolvingEquipmentTier tier)
    {
        return tier != null && CanUseEquipment(save, tier.Rarity);
    }
}

/// <summary>
/// Source de vérité des nouvelles familles. Les niveaux, fragments et coûts
/// restent ceux d'EquipmentUpgradeSystem, comme pour le flèche.
/// </summary>
public static class EvolvingEquipmentFamilies
{
    public const string BowFamilyId = "weapon_bow";
    public const string ArrowFamilyId = "projectile_arrow";
    public const string BowCommonId = "bow_common";
    public const string ArrowCommonId = "arrow_common";

    private static readonly int[] TierMinimums = { 1, 4, 8, 12, 16, 20 };
    private static readonly int[] TierMaximums = { 3, 7, 11, 15, 19, 20 };
    private static readonly CollectionRarity[] Rarities =
    {
        CollectionRarity.Common, CollectionRarity.Rare, CollectionRarity.Epic,
        CollectionRarity.Legendary, CollectionRarity.Mythic,
        CollectionRarity.Ancestral
    };

    private static readonly EvolvingEquipmentFamily bow = Create(
        BowFamilyId, "ARCS", EquipmentFamilyKind.Weapon,
        ArrowFamilyId, WeaponType.Bow, ProjectileType.Arrow,
        new[] { "bow_common", "bow_rare", "bow_epic", "bow_legendary", "bow_mythic", "bow_ancestral" },
        new[] { "Arc de novice", "Arc du chasseur", "Arc royal", "Arc du dragon", "Arc du phénix", "Arc ancestral" },
        "Textures/Equipment/Bows/", "Textures/Equipment/Icons/icon_");

    private static readonly EvolvingEquipmentFamily arrow = Create(
        ArrowFamilyId, "FLÈCHES", EquipmentFamilyKind.Projectile,
        BowFamilyId, WeaponType.Bow, ProjectileType.Arrow,
        new[] { "arrow_common", "arrow_rare", "arrow_epic", "arrow_legendary", "arrow_mythic", "arrow_ancestral" },
        new[] { "Flèche de novice", "Flèche du chasseur", "Flèche royale", "Flèche du dragon", "Flèche du phénix", "Flèche ancestrale" },
        "Textures/Equipment/Arrows/", "Textures/Equipment/Icons/icon_");

    public static EvolvingEquipmentFamily Bow { get { return bow; } }
    public static EvolvingEquipmentFamily Arrow { get { return arrow; } }

    public static EvolvingEquipmentFamily Get(string familyId)
    {
        if (familyId == BowFamilyId) return bow;
        if (familyId == ArrowFamilyId) return arrow;
        return null;
    }

    public static EvolvingEquipmentTier GetTier(string familyId, int level)
    {
        EvolvingEquipmentFamily family = Get(familyId);
        if (family == null) return null;
        int clamped = Mathf.Clamp(level, 1, EquipmentUpgradeSystem.MaximumLevel);
        for (int i = 0; i < family.Tiers.Count; i++)
            if (clamped >= family.Tiers[i].MinimumLevel &&
                clamped <= family.Tiers[i].MaximumLevel)
                return family.Tiers[i];
        return family.Tiers[0];
    }

    public static bool IsCompatible(string weaponFamilyId, string projectileFamilyId)
    {
        return (weaponFamilyId == EquipmentCustomization.BowId &&
                projectileFamilyId == EquipmentCustomization.ArrowId) ||
               (weaponFamilyId == BowFamilyId &&
                projectileFamilyId == ArrowFamilyId);
    }

    public static void Sanitize(SaveData save)
    {
        if (save == null) return;
        if (string.IsNullOrEmpty(save.selectedWeaponId))
            save.selectedWeaponId = EquipmentCustomization.BowId;
        if (string.IsNullOrEmpty(save.selectedProjectileId))
            save.selectedProjectileId = EquipmentCustomization.ArrowId;
        if (string.IsNullOrEmpty(save.selectedBowId)) save.selectedBowId = BowCommonId;
        if (string.IsNullOrEmpty(save.selectedArrowId)) save.selectedArrowId = ArrowCommonId;
        if (string.IsNullOrEmpty(save.lastSelectedBowId))
            save.lastSelectedBowId = EquipmentCustomization.BowBaseSkinId;
        if (string.IsNullOrEmpty(save.lastSelectedArrowId))
            save.lastSelectedArrowId = EquipmentCustomization.ArrowBaseSkinId;
        if (string.IsNullOrEmpty(save.lastSelectedBowId)) save.lastSelectedBowId = save.selectedBowId;
        if (string.IsNullOrEmpty(save.lastSelectedArrowId)) save.lastSelectedArrowId = save.selectedArrowId;
        if (save.unlockedBowIds == null) save.unlockedBowIds = new List<string>();
        if (save.unlockedArrowIds == null) save.unlockedArrowIds = new List<string>();
        Add(save.unlockedBowIds, BowCommonId);
        Add(save.unlockedArrowIds, ArrowCommonId);
        EnsureProgress(save, bow);
        EnsureProgress(save, arrow);
        if (!CanUseTier(save, bow, save.selectedBowId))
            save.selectedBowId = BowCommonId;
        if (!CanUseTier(save, arrow, save.selectedArrowId))
            save.selectedArrowId = ArrowCommonId;
        EnsureCompatibleSelection(save);
    }

    public static bool EquipWeaponFamily(SaveData save, string familyId)
    {
        Sanitize(save);
        if (familyId == BowFamilyId)
        {
            save.selectedWeaponId = BowFamilyId;
            save.selectedBowId = ValidOwned(save.unlockedBowIds, save.lastSelectedBowId, BowCommonId);
            save.selectedProjectileId = ArrowFamilyId;
            save.selectedArrowId = ValidOwned(save.unlockedArrowIds, save.lastSelectedArrowId, ArrowCommonId);
        }
        else if (familyId == EquipmentCustomization.BowId)
        {
            save.selectedWeaponId = EquipmentCustomization.BowId;
            save.selectedWeaponSkinId = save.lastSelectedBowId;
            save.selectedProjectileId = EquipmentCustomization.ArrowId;
            save.selectedProjectileSkinId = save.lastSelectedArrowId;
        }
        else return false;
        return true;
    }

    public static bool EquipTier(SaveData save, string tierId)
    {
        Sanitize(save);
        EvolvingEquipmentFamily family = FindFamilyForTier(tierId);
        if (family == null) return false;
        EvolvingEquipmentTier tier = FindTier(family, tierId);
        if (!EquipmentRankAccess.CanUseEquipment(save, tier)) return false;
        List<string> owned = family.Kind == EquipmentFamilyKind.Weapon
            ? save.unlockedBowIds : save.unlockedArrowIds;
        if (!owned.Contains(tierId)) return false;
        if (family.Kind == EquipmentFamilyKind.Weapon)
        {
            save.selectedBowId = save.lastSelectedBowId = tierId;
            return EquipWeaponFamily(save, BowFamilyId);
        }
        save.selectedArrowId = save.lastSelectedArrowId = tierId;
        save.selectedProjectileId = ArrowFamilyId;
        if (save.selectedWeaponId != BowFamilyId) EquipWeaponFamily(save, BowFamilyId);
        return true;
    }

    public static void EnsureCompatibleSelection(SaveData save)
    {
        if (IsCompatible(save.selectedWeaponId, save.selectedProjectileId)) return;
        if (save.selectedWeaponId == BowFamilyId)
        {
            save.selectedProjectileId = ArrowFamilyId;
            save.selectedArrowId = ValidOwned(save.unlockedArrowIds, save.lastSelectedArrowId, ArrowCommonId);
        }
        else
        {
            save.selectedWeaponId = EquipmentCustomization.BowId;
            save.selectedProjectileId = EquipmentCustomization.ArrowId;
        }
    }

    public static EvolvingEquipmentFamily FindFamilyForTier(string tierId)
    {
        if (!string.IsNullOrEmpty(tierId) && tierId.StartsWith("bow_", StringComparison.Ordinal)) return bow;
        if (!string.IsNullOrEmpty(tierId) && tierId.StartsWith("arrow_", StringComparison.Ordinal)) return arrow;
        return null;
    }

    private static void EnsureProgress(SaveData save, EvolvingEquipmentFamily family)
    {
        for (int i = 0; i < family.Tiers.Count; i++)
        {
            string id = family.Tiers[i].Id;
            EquipmentFragmentInventory.GetFragments(save, id);
            EquipmentUpgradeSystem.GetLevel(save, id);
        }
    }

    private static string ValidOwned(List<string> owned, string candidate, string fallback)
    {
        return owned != null && owned.Contains(candidate) ? candidate : fallback;
    }

    private static bool CanUseTier(
        SaveData save, EvolvingEquipmentFamily family, string tierId)
    {
        EvolvingEquipmentTier tier = FindTier(family, tierId);
        if (tier != null)
            return EquipmentRankAccess.CanUseEquipment(save, tier);

        CollectionCategory category =
            family != null && family.Kind == EquipmentFamilyKind.Weapon
                ? CollectionCategory.Bow
                : CollectionCategory.Arrow;
        return EquipmentRankAccess.CanUseEquipment(
            save, EquipmentCustomization.GetSkin(category, tierId));
    }

    private static EvolvingEquipmentTier FindTier(
        EvolvingEquipmentFamily family, string tierId)
    {
        if (family != null)
            for (int i = 0; i < family.Tiers.Count; i++)
                if (family.Tiers[i].Id == tierId)
                    return family.Tiers[i];
        return null;
    }

    private static void Add(List<string> list, string value)
    {
        if (!list.Contains(value)) list.Add(value);
    }

    private static EvolvingEquipmentFamily Create(string id, string display,
        EquipmentFamilyKind kind, string compatible, WeaponType weaponType,
        ProjectileType projectileType, string[] ids, string[] names,
        string gameplayRoot, string iconRoot)
    {
        var tiers = new List<EvolvingEquipmentTier>();
        for (int i = 0; i < ids.Length; i++)
            tiers.Add(new EvolvingEquipmentTier(ids[i], names[i], Rarities[i],
                TierMinimums[i], TierMaximums[i], gameplayRoot + ids[i],
                iconRoot + ids[i]));
        return new EvolvingEquipmentFamily
        {
            Id = id, DisplayName = display, Kind = kind,
            CompatibleFamilyId = compatible, WeaponType = weaponType,
            ProjectileType = projectileType, Tiers = tiers
        };
    }
}
