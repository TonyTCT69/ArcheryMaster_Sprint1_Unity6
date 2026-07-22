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

    [TestCase(0, 24)]
    [TestCase(1, 28)]
    [TestCase(2, 32)]
    [TestCase(3, 36)]
    [TestCase(4, 40)]
    public void MinimalCompleteRewardIncludesFruitBonus(int rarityValue, int expected)
    {
        int fruitBonus = RarityExperienceBonusResolver.GetFruitBonus(rarityValue);
        Assert.AreEqual(expected,
            LevelExperienceRewardCalculator.Calculate(0, 0, 0, fruitBonus));
    }

    [Test]
    public void CompleteRewardIncludesEveryBonusWithoutScoreDependency()
    {
        Assert.AreEqual(31,
            LevelExperienceRewardCalculator.Calculate(2, 3, 1, 5));
    }

    [Test]
    public void NullContextKeepsBaseExperience()
    {
        Assert.AreEqual(20, LevelExperienceRewardCalculator.Calculate(null));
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
