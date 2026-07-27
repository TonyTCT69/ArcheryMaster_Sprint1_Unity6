using NUnit.Framework;

public sealed class EquipmentRarityBonusTests
{
    [TestCase(0, 0f, 0f)]
    [TestCase(1, 0.03f, 0.03f)]
    [TestCase(2, 0.06f, 0.06f)]
    [TestCase(3, 0.10f, 0.10f)]
    [TestCase(4, 0.15f, 0.15f)]
    [TestCase(5, 0.22f, 0.22f)]
    public void ProjectileBonusesMatchRarity(int rarity, float xp, float gold)
    {
        ProjectileRarityBonuses bonuses =
            EquipmentRarityBonusTable.GetProjectileBonuses(rarity);
        Assert.AreEqual(xp, bonuses.experienceBonus, 0.0001f);
        Assert.AreEqual(gold, bonuses.goldBonus, 0.0001f);
    }

    [Test]
    public void EquipmentUsesOneFixedShotPower()
    {
        Assert.AreEqual(24f, GameplayTuning.DefaultShotPower, 0.0001f);
    }

    [TestCase(20, 0f, 20)]
    [TestCase(20, 0.03f, 21)]
    [TestCase(20, 0.22f, 24)]
    public void ExperienceBonusRoundsOnce(int value, float bonus, int expected)
    {
        Assert.AreEqual(expected,
            RunRewardCalculator.CalculateExperience(value, 0, bonus));
    }

    [TestCase(100, 0f, 100)]
    [TestCase(100, 0.10f, 110)]
    [TestCase(100, 0.22f, 122)]
    public void GoldBonusRoundsOnce(int value, float bonus, int expected)
    {
        Assert.AreEqual(expected,
            RunRewardCalculator.CalculateGold(value, 0, bonus));
    }
}
