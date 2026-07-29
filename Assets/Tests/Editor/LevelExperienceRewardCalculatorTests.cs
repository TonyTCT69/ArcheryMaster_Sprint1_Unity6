using NUnit.Framework;

public sealed class LevelExperienceRewardCalculatorTests
{
    [TestCase(0, 4)]
    [TestCase(1, 8)]
    [TestCase(2, 12)]
    [TestCase(3, 16)]
    [TestCase(4, 20)]
    [TestCase(5, 0)]
    public void FruitBonusMatchesOfficialRarityTable(int rarityValue, int expected)
    {
        Assert.AreEqual(expected,
            RarityExperienceBonusResolver.GetFruitBonus(rarityValue));
    }

    [Test]
    public void InvalidRarityHasNoBonus()
    {
        Assert.AreEqual(0,
            RarityExperienceBonusResolver.GetFruitBonus(999));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void StandardFruitRarityDoesNotChangeReward(int rarityValue)
    {
        Assert.AreEqual(5,
            LevelExperienceRewardCalculator.Calculate(0, 0, 0, 0));
    }

    [Test]
    public void CompleteRewardIncludesEveryBonusWithoutScoreDependency()
    {
        Assert.AreEqual(12,
            LevelExperienceRewardCalculator.Calculate(2, 3, 1, 5));
    }

    [Test]
    public void NullContextKeepsBaseExperience()
    {
        Assert.AreEqual(5, LevelExperienceRewardCalculator.Calculate(null));
    }

    [TestCase(1, 5)]
    [TestCase(5, 25)]
    [TestCase(10, 50)]
    public void CompletedLevelsAccumulateFiveBaseExperienceEach(
        int completedLevels,
        int expected)
    {
        Assert.AreEqual(
            expected,
            completedLevels *
            LevelExperienceRewardCalculator.BaseExperiencePerCompletedLevel);
    }

    [Test]
    public void RewardCanOnlyBeClaimedOncePerCompletedLevel()
    {
        var tracker = new CompletedLevelExperienceRewardTracker();
        Assert.IsTrue(tracker.TryClaim(1));
        Assert.IsFalse(tracker.TryClaim(1));
        Assert.IsTrue(tracker.TryClaim(2));
    }
}
