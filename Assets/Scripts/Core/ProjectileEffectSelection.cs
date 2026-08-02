using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ProjectileEffectSelectionData
{
    public string effectId;
    public string displayName;
    public string icon;
    public CollectionRarity rarity;
    public int unlockFragmentCost;
    public string description;
    public bool unlockedByDefault;
    public int requiredRank =>
        CollectionRarityRankRequirement.GetRequiredRank(rarity);

    public ProjectileEffectSelectionData(
        string id, string name, string iconPath, CollectionRarity effectRarity,
        int fragmentCost, bool defaultUnlocked = false, string effectDescription = "")
    {
        effectId = id;
        displayName = name;
        icon = iconPath;
        rarity = effectRarity;
        unlockFragmentCost = fragmentCost;
        unlockedByDefault = defaultUnlocked;
        description = effectDescription;
    }
}

/// <summary>
/// Selection of the cosmetic effect used by gameplay projectiles.
/// </summary>
public static class ProjectileEffectSelection
{
    public const string NoneId = "effect_none";

    private static readonly List<ProjectileEffectSelectionData> effects =
        new List<ProjectileEffectSelectionData>
        {
            new ProjectileEffectSelectionData(NoneId, "Aucun",
                "Textures/Armory/Effects/Icons/effect_none_icon",
                CollectionRarity.Common, 0, true),
            new ProjectileEffectSelectionData("effect_hunt", "Chasse",
                "Textures/Armory/Effects/Icons/effect_hunt_icon",
                CollectionRarity.Common, 10),
            new ProjectileEffectSelectionData("effect_ice", "Glace",
                "Textures/Armory/Effects/Icons/effect_ice_icon",
                CollectionRarity.Rare, 20),
            new ProjectileEffectSelectionData("effect_fire", "Feu",
                "Textures/Armory/Effects/Icons/effect_fire_icon",
                CollectionRarity.Rare, 20),
            new ProjectileEffectSelectionData("effect_lightning", "Foudre",
                "Textures/Armory/Effects/Icons/effect_lightning_icon",
                CollectionRarity.Rare, 20),
            new ProjectileEffectSelectionData("effect_royal", "Royal",
                "Textures/Armory/Effects/Icons/effect_royal_icon",
                CollectionRarity.Epic, 30),
            new ProjectileEffectSelectionData("effect_rainbow", "Effet arc-en-ciel",
                "Textures/Armory/Effects/Icons/effect_rainbow_icon",
                CollectionRarity.Epic, 30, false,
                "Une traînée spéciale qui colore le ciel et illumine chaque impact."),
            new ProjectileEffectSelectionData("effect_dragon", "Dragon",
                "Textures/Armory/Effects/Icons/effect_dragon_icon",
                CollectionRarity.Legendary, 35),
            new ProjectileEffectSelectionData("effect_phoenix", "Phénix",
                "Textures/Armory/Effects/Icons/effect_phoenix_icon",
                CollectionRarity.Mythic, 40),
            new ProjectileEffectSelectionData("effect_divine", "Divin",
                "Textures/Armory/Effects/Icons/effect_divine_icon",
                CollectionRarity.Ancestral, 50)
        };

    public static IReadOnlyList<ProjectileEffectSelectionData> Effects => effects;

    public static ProjectileEffectSelectionData Get(string effectId)
    {
        for (int i = 0; i < effects.Count; i++)
            if (effects[i].effectId == effectId)
                return effects[i];
        return null;
    }

    public static void Sanitize(SaveData save)
    {
        if (save == null)
            return;
        if (save.unlockedEffectIds == null)
            save.unlockedEffectIds = new List<string>();
        AddUnlocked(save, NoneId);
        if (!string.IsNullOrEmpty(save.equippedEffectId) &&
            Get(save.equippedEffectId) != null)
            AddUnlocked(save, save.equippedEffectId);
        if (string.IsNullOrEmpty(save.equippedEffectId) ||
            Get(save.equippedEffectId) == null)
            save.equippedEffectId = NoneId;
    }

    public static bool IsUnlocked(SaveData save, string effectId)
    {
        ProjectileEffectSelectionData effect = Get(effectId);
        if (save == null || effect == null)
            return false;
        Sanitize(save);
        return effect.unlockedByDefault ||
            save.unlockedEffectIds.Contains(effect.effectId);
    }

    public static EffectUnlockResult Unlock(SaveData save, string effectId)
    {
        ProjectileEffectSelectionData effect = Get(effectId);
        if (save == null || effect == null)
            return EffectUnlockResult.InvalidEffect;
        Sanitize(save);
        if (IsUnlocked(save, effectId))
            return EffectUnlockResult.AlreadyUnlocked;
        if (Mathf.Max(1, save.playerRank) < effect.requiredRank)
            return EffectUnlockResult.RankInsufficient;
        if (save.effectFragments < effect.unlockFragmentCost)
            return EffectUnlockResult.FragmentsInsufficient;

        AddUnlocked(save, effect.effectId);
        save.effectFragments -= effect.unlockFragmentCost;
        SaveSystem.Save(save);
        return EffectUnlockResult.Success;
    }

    public static bool Equip(SaveData save, string effectId)
    {
        ProjectileEffectSelectionData effect = Get(effectId);
        if (save == null || effect == null || !IsUnlocked(save, effectId))
            return false;

        save.equippedEffectId = effect.effectId;
        SaveSystem.SaveEquippedEffectId(effect.effectId);
        return true;
    }

    private static void AddUnlocked(SaveData save, string effectId)
    {
        if (!save.unlockedEffectIds.Contains(effectId))
            save.unlockedEffectIds.Add(effectId);
    }
}

public enum EffectUnlockResult
{
    Success,
    InvalidEffect,
    AlreadyUnlocked,
    RankInsufficient,
    FragmentsInsufficient
}

/// <summary>
/// Visual effect definitions are independent from projectile definitions.
/// </summary>
public static class ProjectileEffectCatalog
{
    private static readonly Dictionary<string, ProjectileEffectDefinition> definitions =
        new Dictionary<string, ProjectileEffectDefinition>
        {
            { "effect_0", Effect("effect_0", "Aucun effet spécial",
                "Textures/Gameplay/Effects/effect_spark",
                "Aucun effet spécial.", EquippedArrowEffect.Standard) },
            { "effect_1", Effect("effect_1", "Chasse",
                "Textures/Equipment/Icons/icon_arrow_rare",
                "Traînée discrète adaptée à la chasse.",
                (EquippedArrowEffect)1) },
            { "effect_2", Effect("effect_2", "Royal",
                "Textures/Equipment/Icons/icon_arrow_epic",
                "Produit un éclat royal à l’impact.",
                (EquippedArrowEffect)2) },
            { "effect_3", Effect("effect_3", "Dragon",
                "Textures/Equipment/Icons/icon_arrow_legendary",
                "Produit un impact draconique.",
                (EquippedArrowEffect)3) },
            { "effect_4", Effect("effect_4", "Phénix",
                "Textures/Equipment/Icons/icon_arrow_mythic",
                "Produit une traînée ardente.",
                (EquippedArrowEffect)4) },
            { "effect_5", Effect("effect_5", "Ancestral",
                "Textures/Equipment/Icons/icon_arrow_ancestral",
                "Produit une bénédiction lumineuse.",
                (EquippedArrowEffect)5) },
            { "effect_ice", Effect("effect_ice", "Glace",
                "Textures/Armory/Effects/Icons/effect_ice_icon",
                "À l’impact, le fruit se gèle puis explose en morceaux glacés.",
                EquippedArrowEffect.Ice, "FX_Arrow_Ice_Trail",
                "FX_Arrow_Ice_Impact",
                new Color(0.42f, 0.88f, 1f, 1f)) },
            { "effect_fire", Effect("effect_fire", "Feu",
                "Textures/Armory/Effects/Icons/effect_fire_icon",
                "Produit une traînée et un impact de feu.",
                EquippedArrowEffect.Phoenix,
                "VFX/Effects/Fire/New/FireTrail_New",
                "VFX/Effects/Fire/New/FireImpact_New",
                new Color(1f, 0.30f, 0.06f, 1f)) },
            { "effect_lightning", Effect("effect_lightning", "Foudre",
                "Textures/Armory/Effects/Icons/effect_lightning_icon",
                "Produit une traînée et un impact électrique.",
                EquippedArrowEffect.Royal,
                "VFX/Effects/Lightning/New/LightningTrail_New",
                "VFX/Effects/Lightning/New/LightningImpact_New",
                new Color(0.48f, 0.88f, 1f, 1f), "",
                "Audio/sfx_lightning_launch", "Audio/sfx_lightning_impact") },
            { "effect_none", Effect("effect_none", "Aucun",
                "Textures/Armory/Effects/Icons/effect_none_icon",
                "Aucune traînée et aucun impact.",
                EquippedArrowEffect.Standard) },
            { "effect_hunt", Effect("effect_hunt", "Chasse",
                "Textures/Armory/Effects/Icons/effect_hunt_icon",
                "Traînée discrète adaptée à la chasse.",
                (EquippedArrowEffect)1,
                "VFX/Effects/Hunt/New/HuntTrail_New",
                "VFX/Effects/Hunt/New/HuntImpact_New",
                new Color(0.28f, 0.58f, 0.18f, 1f)) },
            { "effect_royal", Effect("effect_royal", "Royal",
                "Textures/Armory/Effects/Icons/effect_royal_icon",
                "Produit un éclat royal à l’impact.",
                (EquippedArrowEffect)2) },
            { "effect_rainbow", Effect("effect_rainbow", "Effet arc-en-ciel",
                "Textures/Armory/Effects/Icons/effect_rainbow_icon",
                "Une traînée spéciale qui colore le ciel et illumine chaque impact.",
                EquippedArrowEffect.Standard,
                "VFX/Effects/Rainbow/RainbowTrail",
                "VFX/Effects/Rainbow/RainbowImpact",
                new Color(0.72f, 0.46f, 1f, 1f),
                "VFX/Effects/Rainbow/RainbowLaunch",
                "Audio/sfx_rainbow_launch", "Audio/sfx_rainbow_impact") },
            { "effect_dragon", Effect("effect_dragon", "Dragon",
                "Textures/Armory/Effects/Icons/effect_dragon_icon",
                "Produit un impact draconique.",
                (EquippedArrowEffect)3) },
            { "effect_phoenix", Effect("effect_phoenix", "Phénix",
                "Textures/Armory/Effects/Icons/effect_phoenix_icon",
                "Produit une traînée ardente.",
                (EquippedArrowEffect)4) },
            { "effect_divine", Effect("effect_divine", "Divin",
                "Textures/Armory/Effects/Icons/effect_divine_icon",
                "Produit une bénédiction lumineuse.",
                (EquippedArrowEffect)5) }
        };

    public static ProjectileEffectDefinition Get(string effectId)
    {
        ProjectileEffectDefinition definition;
        return !string.IsNullOrEmpty(effectId) &&
            definitions.TryGetValue(effectId, out definition)
                ? definition
                : null;
    }

    private static ProjectileEffectDefinition Effect(
        string id, string name, string icon, string description,
        EquippedArrowEffect type, string trailPrefabId = "",
        string impactPrefabId = "", Color? trailColor = null,
        string launchPrefabId = "", string launchSoundId = "",
        string impactSoundId = "")
    {
        return new ProjectileEffectDefinition
        {
            EffectId = id,
            DisplayName = name,
            Icon = icon,
            Description = description,
            TrailPrefabId = trailPrefabId,
            LaunchPrefabId = launchPrefabId,
            ImpactPrefabId = impactPrefabId,
            LaunchSoundId = launchSoundId,
            ImpactSoundId = impactSoundId,
            FutureParticlePrefabIds = new List<string>(),
            EffectType = type,
            TrailColor = trailColor ?? Color.white
        };
    }
}
