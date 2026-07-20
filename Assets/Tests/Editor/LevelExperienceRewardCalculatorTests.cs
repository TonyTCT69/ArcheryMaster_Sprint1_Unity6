using NUnit.Framework;

public sealed class LevelExperienceRewardCalculatorTests
{
    [Test]
    public void Calculate_WithNoBonuses_ReturnsExactBaseFive()
    {
        Assert.That(
            LevelExperienceRewardCalculator.Calculate(0, 0, 0, 0),
            Is.EqualTo(5)
        );
    }

    [Test]
    public void Calculate_WithAllBonuses_ReturnsAdditiveTotal()
    {
        Assert.That(
            LevelExperienceRewardCalculator.Calculate(2, 3, 1, 4),
            Is.EqualTo(15)
        );
    }

    [Test]
    public void Calculate_WithMissingReferences_ReturnsExactBaseFive()
    {
        Assert.That(
            LevelExperienceRewardCalculator.Calculate(null),
            Is.EqualTo(5)
        );
    }

    [TestCase(2, 0, 0, 0, 7)]
    [TestCase(0, 3, 0, 0, 8)]
    [TestCase(0, 0, 1, 0, 6)]
    [TestCase(0, 0, 0, 4, 9)]
    public void Calculate_WithSingleBonus_AddsOnlyThatBonus(
        int character,
        int crossbow,
        int bolt,
        int target,
        int expected)
    {
        Assert.That(
            LevelExperienceRewardCalculator.Calculate(
                character,
                crossbow,
                bolt,
                target
            ),
            Is.EqualTo(expected)
        );
    }

    [Test]
    public void Calculate_WithNegativeBonuses_NeverReducesBase()
    {
        Assert.That(
            LevelExperienceRewardCalculator.Calculate(-2, -3, -1, -4),
            Is.EqualTo(5)
        );
    }

    [Test]
    public void Calculate_WithLargeBonuses_ClampsWithoutOverflow()
    {
        Assert.That(
            LevelExperienceRewardCalculator.Calculate(
                int.MaxValue,
                int.MaxValue,
                int.MaxValue,
                int.MaxValue
            ),
            Is.EqualTo(int.MaxValue)
        );
    }

    [Test]
    public void Calculate_DoesNotApplyLegacyDivisionByFour()
    {
        Assert.That(
            LevelExperienceRewardCalculator.Calculate(2, 3, 1, 4),
            Is.EqualTo(15)
        );
    }

    [Test]
    public void RewardTracker_ClaimsEachLevelOnlyOnce()
    {
        CompletedLevelExperienceRewardTracker tracker =
            new CompletedLevelExperienceRewardTracker();

        Assert.That(tracker.TryClaim(1), Is.True);
        Assert.That(tracker.TryClaim(1), Is.False);
    }

    [Test]
    public void RewardTracker_ClaimsSuccessiveLevels()
    {
        CompletedLevelExperienceRewardTracker tracker =
            new CompletedLevelExperienceRewardTracker();

        Assert.That(tracker.TryClaim(1), Is.True);
        Assert.That(tracker.TryClaim(2), Is.True);
        Assert.That(tracker.TryClaim(3), Is.True);
    }
}
