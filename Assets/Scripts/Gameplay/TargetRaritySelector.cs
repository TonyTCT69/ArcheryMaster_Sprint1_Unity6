using System;
using System.Collections.Generic;

public readonly struct RaritySpawnWeight
{
    public CollectionRarity Rarity { get; }
    public int Weight { get; }

    public RaritySpawnWeight(CollectionRarity rarity, int weight)
    {
        Rarity = rarity;
        Weight = weight;
    }
}

/// <summary>
/// Source unique des probabilites de cibles ordinaires. Ancestral et les
/// cibles speciales sont volontairement absents de cette table.
/// </summary>
public static class TargetRaritySelector
{
    public static readonly RaritySpawnWeight[] OfficialWeights =
    {
        new RaritySpawnWeight(CollectionRarity.Common, 60),
        new RaritySpawnWeight(CollectionRarity.Rare, 25),
        new RaritySpawnWeight(CollectionRarity.Epic, 10),
        new RaritySpawnWeight(CollectionRarity.Legendary, 4),
        new RaritySpawnWeight(CollectionRarity.Mythic, 1)
    };

    public const int OfficialTotalWeight = 100;

    public static CollectionRarity RollTargetRarity(int roll)
    {
        if (roll < 0 || roll >= OfficialTotalWeight)
            throw new ArgumentOutOfRangeException(nameof(roll));

        return RollAvailable(OfficialWeights, roll);
    }

    public static CollectionRarity RollAvailable(
        IReadOnlyList<RaritySpawnWeight> weights,
        int roll)
    {
        Validate(weights, false);

        int total = GetTotalWeight(weights);
        if (roll < 0 || roll >= total)
            throw new ArgumentOutOfRangeException(nameof(roll));

        int cumulative = 0;
        for (int index = 0; index < weights.Count; index++)
        {
            cumulative += weights[index].Weight;
            if (roll < cumulative)
                return weights[index].Rarity;
        }

        throw new InvalidOperationException("Le tirage de rarete est invalide.");
    }

    public static List<RaritySpawnWeight> GetAvailableWeights(
        ICollection<CollectionRarity> availableRarities)
    {
        if (availableRarities == null)
            throw new ArgumentNullException(nameof(availableRarities));

        List<RaritySpawnWeight> result = new List<RaritySpawnWeight>(5);
        for (int index = 0; index < OfficialWeights.Length; index++)
        {
            RaritySpawnWeight entry = OfficialWeights[index];
            if (availableRarities.Contains(entry.Rarity))
                result.Add(entry);
        }

        return result;
    }

    public static int GetTotalWeight(IReadOnlyList<RaritySpawnWeight> weights)
    {
        if (weights == null)
            throw new ArgumentNullException(nameof(weights));

        int total = 0;
        for (int index = 0; index < weights.Count; index++)
            total += weights[index].Weight;
        return total;
    }

    public static void Validate(
        IReadOnlyList<RaritySpawnWeight> weights,
        bool requireOfficialTotal)
    {
        if (weights == null)
            throw new ArgumentNullException(nameof(weights));
        if (weights.Count == 0)
            throw new ArgumentException("La table de rarete est vide.", nameof(weights));

        HashSet<CollectionRarity> seen = new HashSet<CollectionRarity>();
        for (int index = 0; index < weights.Count; index++)
        {
            RaritySpawnWeight entry = weights[index];
            if (entry.Weight <= 0)
                throw new ArgumentException("Chaque poids doit etre strictement positif.", nameof(weights));
            if (entry.Rarity == CollectionRarity.Ancestral)
                throw new ArgumentException("Ancestral ne fait pas partie du tirage ordinaire.", nameof(weights));
            if (!seen.Add(entry.Rarity))
                throw new ArgumentException("Une rarete ne peut apparaitre qu'une fois.", nameof(weights));
        }

        if (requireOfficialTotal && GetTotalWeight(weights) != OfficialTotalWeight)
            throw new ArgumentException("La somme officielle doit etre egale a 100.", nameof(weights));
    }
}

public static class HealingPotionRules
{
    public const string StableId = "healing_potion";
    public const float DefaultSpawnChance = 0.05f;
    public const float GameplayScaleMultiplier = 1.4f;

    public static int ArmAttemptAfterLifeLost(
        int pendingAttempts,
        int livesBefore,
        int livesAfter,
        int maximumLives)
    {
        int maximumPending = Math.Max(0, maximumLives - 1);
        int clampedPending = Math.Min(
            maximumPending,
            Math.Max(0, pendingAttempts));

        if (livesAfter >= livesBefore || livesAfter <= 0)
            return clampedPending;

        return Math.Min(maximumPending, clampedPending + 1);
    }

    public static bool RollArmedAttempt(
        bool attemptArmed,
        bool canSpawn,
        float spawnChance,
        float roll)
    {
        if (!attemptArmed || !canSpawn)
            return false;

        float chance = Math.Min(1f, Math.Max(0f, spawnChance));
        return roll < chance;
    }

    public static bool CanSpawn(
        int currentLives,
        int maximumLives,
        bool previousSpawnWasPotion,
        bool potionAlreadyActive)
    {
        return currentLives > 0 &&
               currentLives < maximumLives &&
               !previousSpawnWasPotion &&
               !potionAlreadyActive;
    }

    public static int RestoreOneLife(int currentLives, int maximumLives)
    {
        return Math.Min(Math.Max(0, maximumLives), Math.Max(0, currentLives) + 1);
    }

    public static float GetGameplayScale(float referenceScale)
    {
        return Math.Max(0f, referenceScale) * GameplayScaleMultiplier;
    }
}

public static class VictimHitRules
{
    public static int GetLivesAfterHit(int currentLives)
    {
        return Math.Max(0, currentLives - 1);
    }

    public static bool IsGameOver(int currentLives)
    {
        return currentLives <= 0;
    }
}

public static class ComboRunRules
{
    public static int ResetCurrentCombo()
    {
        return 0;
    }

    public static bool IsNewHistoricalRecord(int runCombo, int savedCombo)
    {
        return runCombo > savedCombo;
    }
}

public static class SpecialTargetLocalization
{
    public const string HealingPotionNameKey = "target_healing_potion_name";
    public const string HealingPotionTypeKey = "target_healing_potion_type";
    public const string HealingPotionEffectKey = "target_healing_potion_effect";
    public const string SpecialKey = "target_special";
    public const string LifeRestoredKey = "life_restored";

    public const string HealingPotionNameFr = "Fiole de soins";
    public const string HealingPotionTypeFr = "Cible spéciale";
    public const string HealingPotionEffectFr = "Restaure 1 vie";
    public const string SpecialFr = "Spécial";
    public const string LifeRestoredFr = "Vie restaurée";
}
