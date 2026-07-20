using NUnit.Framework;

public sealed class LevelExperienceRewardCalculatorTests
{
    [TestCase(0, 1)]
    [TestCase(1, 2)]
    [TestCase(2, 3)]
    [TestCase(3, 4)]
    [TestCase(4, 5)]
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

    [TestCase(0, 6)]
    [TestCase(1, 7)]
    [TestCase(2, 8)]
    [TestCase(3, 9)]
    [TestCase(4, 10)]
    public void MinimalCompleteRewardIncludesFruitBonus(int rarityValue, int expected)
    {
        int fruitBonus = RarityExperienceBonusResolver.GetFruitBonus(rarityValue);
        Assert.AreEqual(expected,
            LevelExperienceRewardCalculator.Calculate(0, 0, 0, fruitBonus));
    }

    [Test]
    public void CompleteRewardIncludesEveryBonusWithoutScoreDependency()
    {
        Assert.AreEqual(16,
            LevelExperienceRewardCalculator.Calculate(2, 3, 1, 5));
    }

    [Test]
    public void NullContextKeepsBaseExperience()
    {
        Assert.AreEqual(5, LevelExperienceRewardCalculator.Calculate(null));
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
