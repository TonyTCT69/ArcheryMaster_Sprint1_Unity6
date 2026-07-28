using System;

public enum TargetRewardCategory { Standard = 0, Special = 1 }

[Serializable]
public struct ProjectileRarityBonuses
{
    public float experienceBonus;
    public float goldBonus;
    public ProjectileRarityBonuses(float experience, float gold)
    {
        experienceBonus = experience;
        goldBonus = gold;
    }
}

public static class EquipmentRarityBonusTable
{
    public static ProjectileRarityBonuses GetProjectileBonuses(int rarity)
    {
        switch (rarity)
        {
            case 1: return new ProjectileRarityBonuses(0.03f, 0.03f);
            case 2: return new ProjectileRarityBonuses(0.06f, 0.06f);
            case 3: return new ProjectileRarityBonuses(0.10f, 0.10f);
            case 4: return new ProjectileRarityBonuses(0.15f, 0.15f);
            case 5: return new ProjectileRarityBonuses(0.22f, 0.22f);
            default: return new ProjectileRarityBonuses(0f, 0f);
        }
    }
}

public static class GameplayTuning
{
    public const float DefaultShotPower = 24f;
}

public static class EquipmentShotPowerModifiers
{
    public static float GetBowPowerModifierPercent(int rarity)
    {
        switch (rarity)
        {
            case 1: return 3f;
            case 2: return 6f;
            case 3: return 9f;
            case 4: return 12f;
            case 5: return 15f;
            default: return 0f;
        }
    }

    public static float GetArrowPowerModifierPercent(int rarity)
    {
        switch (rarity)
        {
            case 0: return 10f;
            case 1: return 6f;
            case 2: return 2f;
            case 3: return -2f;
            case 4: return -6f;
            case 5: return -10f;
            default: return 0f;
        }
    }

    public static float CalculateEffectiveShotPower(
        float chargedPower,
        float bowModifierPercent,
        float arrowModifierPercent)
    {
        float equipmentPowerModifier =
            bowModifierPercent + arrowModifierPercent;
        return chargedPower * (1f + equipmentPowerModifier / 100f);
    }
}

public static class RunRewardCalculator
{
    public static int CalculateExperience(int baseExperience, int allowedFlatBonuses, float projectileBonus)
    {
        return RoundNonNegative(
            (Math.Max(0, baseExperience) + Math.Max(0, allowedFlatBonuses)) *
            (1f + Math.Max(0f, projectileBonus)));
    }

    public static int CalculateGold(int baseGold, int fixedAndSpecialGold, float projectileBonus)
    {
        return RoundNonNegative(
            (Math.Max(0, baseGold) + Math.Max(0, fixedAndSpecialGold)) *
            (1f + Math.Max(0f, projectileBonus)));
    }

    private static int RoundNonNegative(float value)
    {
        return value >= int.MaxValue
            ? int.MaxValue
            : (int)Math.Round(value, MidpointRounding.AwayFromZero);
    }
}
