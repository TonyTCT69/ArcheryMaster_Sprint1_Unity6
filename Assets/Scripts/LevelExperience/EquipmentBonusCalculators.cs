using System;

public enum WeaponPowerMode { Fixed = 0, Charged = 1 }
public enum TargetRewardCategory { Standard = 0, Special = 1 }

[Serializable]
public struct ProjectileRarityBonuses
{
    public float experienceBonus;
    public float goldBonus;
    public float shotPowerBonus;

    public ProjectileRarityBonuses(float experience, float gold, float power)
    {
        experienceBonus = experience;
        goldBonus = gold;
        shotPowerBonus = power;
    }
}

public static class EquipmentRarityBonusTable
{
    public static ProjectileRarityBonuses GetProjectileBonuses(int rarity)
    {
        switch (rarity)
        {
            case 1: return new ProjectileRarityBonuses(0.03f, 0.03f, 0.02f);
            case 2: return new ProjectileRarityBonuses(0.06f, 0.06f, 0.04f);
            case 3: return new ProjectileRarityBonuses(0.10f, 0.10f, 0.07f);
            case 4: return new ProjectileRarityBonuses(0.15f, 0.15f, 0.10f);
            case 5: return new ProjectileRarityBonuses(0.22f, 0.22f, 0.15f);
            default: return new ProjectileRarityBonuses(0f, 0f, 0f);
        }
    }

    public static float GetWeaponShotPowerBonus(int rarity)
    {
        switch (rarity)
        {
            case 1: return 0.03f;
            case 2: return 0.06f;
            case 3: return 0.10f;
            case 4: return 0.15f;
            case 5: return 0.22f;
            default: return 0f;
        }
    }
}

public static class ShotPowerCalculator
{
    public static float GetRawShotPower(WeaponPowerMode mode, float baseShotPower, float chargedShotPower)
    {
        return mode == WeaponPowerMode.Charged
            ? Math.Max(0f, chargedShotPower)
            : Math.Max(0f, baseShotPower);
    }

    public static float Calculate(float rawShotPower, float weaponBonus, float projectileBonus)
    {
        return Math.Max(0f, rawShotPower) *
            (1f + Math.Max(0f, weaponBonus) + Math.Max(0f, projectileBonus));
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
