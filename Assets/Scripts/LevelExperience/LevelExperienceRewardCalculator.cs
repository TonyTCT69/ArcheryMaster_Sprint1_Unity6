using System;

public static class RarityExperienceBonusResolver
{
    public static int GetFruitBonus(int rarityValue)
    {
        switch (rarityValue)
        {
            case 0: return 4;
            case 1: return 8;
            case 2: return 12;
            case 3: return 16;
            case 4: return 20;
            default: return 0;
        }
    }
}

public sealed class LevelExperienceRewardContext
{
    public int CharacterExperienceBonus;
    public int SpecialTargetExperienceBonus;
    public float BoltExperiencePercentBonus;
}

public sealed class CompletedLevelExperienceRewardTracker
{
    private int lastRewardedLevel;

    public bool TryClaim(int completedLevel)
    {
        if (completedLevel <= 0 || completedLevel <= lastRewardedLevel)
            return false;

        lastRewardedLevel = completedLevel;
        return true;
    }

    public void Reset()
    {
        lastRewardedLevel = 0;
    }
}

public static class LevelExperienceRewardCalculator
{
    public const int BaseExperiencePerCompletedLevel = 20;

    public static int Calculate(
        LevelExperienceRewardContext context)
    {
        if (context == null)
            return BaseExperiencePerCompletedLevel;

        return RunRewardCalculator.CalculateExperience(
            BaseExperiencePerCompletedLevel,
            SanitizeBonus(context.CharacterExperienceBonus) +
            SanitizeBonus(context.SpecialTargetExperienceBonus),
            context.BoltExperiencePercentBonus);
    }

    public static int Calculate(
        int characterExperienceBonus,
        int crossbowExperienceBonus,
        int boltExperienceBonus,
        int targetExperienceBonus)
    {
        long total = BaseExperiencePerCompletedLevel;
        total += SanitizeBonus(characterExperienceBonus);
        total += SanitizeBonus(targetExperienceBonus);

        return total >= int.MaxValue
            ? int.MaxValue
            : (int)total;
    }

    private static int SanitizeBonus(int bonus)
    {
        return Math.Max(0, bonus);
    }
}
