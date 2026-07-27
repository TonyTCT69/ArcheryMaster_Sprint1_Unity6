using System;
using System.Collections.Generic;
using UnityEngine;

public enum SpecialGoldTargetType
{
    None,
    GoldFruit,
    GoldHealingPotion
}

[Serializable]
public sealed class SpecialGoldTargetDefinition
{
    public string id;
    public string baseTargetId;
    public SpecialGoldTargetType type;
    public string spriteResourcePath;
    public string requiredAchievementId;
    public float spawnWeight;
    public bool grantsHealing;
}

public static class SpecialGoldTargetSystem
{
    public const float GlobalSpawnChance = 0.04f;
    public const string GoldFruitId = "special_gold_fruit";
    public const string GoldHealingPotionId = "special_gold_healing_potion";

    public static readonly SpecialGoldTargetDefinition GoldFruit =
        new SpecialGoldTargetDefinition
        {
            id = GoldFruitId,
            baseTargetId = "*",
            type = SpecialGoldTargetType.GoldFruit,
            spriteResourcePath = "",
            requiredAchievementId = "level_50",
            spawnWeight = 1f,
            grantsHealing = false
        };

    public static readonly SpecialGoldTargetDefinition GoldHealingPotion =
        new SpecialGoldTargetDefinition
        {
            id = GoldHealingPotionId,
            baseTargetId = HealingPotionRules.StableId,
            type = SpecialGoldTargetType.GoldHealingPotion,
            spriteResourcePath =
                "Textures/AchievementRewards/TargetSpecial_GoldHealingVial",
            requiredAchievementId = "gold_targets_25",
            spawnWeight = 1f,
            grantsHealing = true
        };

    public static bool RepairPermanentUnlocks(SaveData save)
    {
        if (save == null)
            return false;
        if (save.unlockedSpecialGoldTargetIds == null)
            save.unlockedSpecialGoldTargetIds = new List<string>();

        bool changed = false;
        if (save.goldTargetFeatureUnlocked)
            changed |= AddUnique(save.unlockedSpecialGoldTargetIds, GoldFruitId);
        if (save.goldHealingVialFeatureUnlocked)
            changed |= AddUnique(
                save.unlockedSpecialGoldTargetIds,
                GoldHealingPotionId);
        return changed;
    }

    public static bool IsUnlocked(SaveData save, string id)
    {
        RepairPermanentUnlocks(save);
        return save != null &&
               save.unlockedSpecialGoldTargetIds.Contains(id);
    }

    public static SpecialGoldTargetType Roll(
        bool goldFruitUnlocked,
        bool goldPotionUnlocked,
        bool goldPotionEligible,
        float globalRoll,
        float weightedRoll)
    {
        return Roll(
            goldFruitUnlocked,
            goldPotionUnlocked,
            goldPotionEligible,
            GlobalSpawnChance,
            globalRoll,
            weightedRoll);
    }

    public static SpecialGoldTargetType Roll(
        bool goldFruitUnlocked,
        bool goldPotionUnlocked,
        bool goldPotionEligible,
        float globalChance,
        float globalRoll,
        float weightedRoll)
    {
        if (globalRoll >= Mathf.Clamp01(globalChance))
            return SpecialGoldTargetType.None;

        float fruitWeight = goldFruitUnlocked ? GoldFruit.spawnWeight : 0f;
        float potionWeight =
            goldPotionUnlocked && goldPotionEligible
                ? GoldHealingPotion.spawnWeight
                : 0f;
        float total = fruitWeight + potionWeight;
        if (total <= 0f)
            return SpecialGoldTargetType.None;

        float selection = Mathf.Clamp01(weightedRoll) * total;
        return selection < fruitWeight
            ? SpecialGoldTargetType.GoldFruit
            : SpecialGoldTargetType.GoldHealingPotion;
    }

    public static void RegisterGoldFruitHit(SaveData save, string fruitId)
    {
        if (save == null)
            return;
        save.goldTargetsHit++;
        if (save.goldFruitHitCountsById == null)
            save.goldFruitHitCountsById = new List<TargetHitCountData>();
        AddHit(save.goldFruitHitCountsById, fruitId);
    }

    public static void RegisterGoldHealingPotionHit(SaveData save)
    {
        if (save == null)
            return;
        save.totalHits++;
        save.goldTargetsHit++;
        save.goldHealingVialsCollected++;
    }

    public static int RestoreGoldLives(int lives, int maximum)
    {
        return Math.Min(Math.Max(0, maximum), Math.Max(0, lives) + 2);
    }

    private static bool AddUnique(List<string> values, string value)
    {
        if (values.Contains(value))
            return false;
        values.Add(value);
        return true;
    }

    private static void AddHit(
        List<TargetHitCountData> values,
        string targetId)
    {
        string stableId = targetId ?? "";
        for (int index = 0; index < values.Count; index++)
        {
            TargetHitCountData entry = values[index];
            if (entry != null && entry.targetId == stableId)
            {
                entry.count++;
                return;
            }
        }
        values.Add(new TargetHitCountData
        {
            targetId = stableId,
            count = 1
        });
    }
}
