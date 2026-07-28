using System.Reflection;
using NUnit.Framework;

public sealed class EquipmentShotPowerModifierTests
{
    [TestCase(0, 0f)]
    [TestCase(1, 3f)]
    [TestCase(2, 6f)]
    [TestCase(3, 9f)]
    [TestCase(4, 12f)]
    [TestCase(5, 15f)]
    public void BowModifierIsFixedByRarity(int rarity, float expected)
    {
        Assert.AreEqual(
            expected,
            EquipmentShotPowerModifiers.GetBowPowerModifierPercent(rarity));
    }

    [TestCase(0, 10f)]
    [TestCase(1, 6f)]
    [TestCase(2, 2f)]
    [TestCase(3, -2f)]
    [TestCase(4, -6f)]
    [TestCase(5, -10f)]
    public void ArrowModifierIsFixedByRarity(int rarity, float expected)
    {
        Assert.AreEqual(
            expected,
            EquipmentShotPowerModifiers.GetArrowPowerModifierPercent(rarity));
    }

    [TestCase(0, 0, 110f)]
    [TestCase(1, 1, 109f)]
    [TestCase(2, 2, 108f)]
    [TestCase(3, 3, 107f)]
    [TestCase(4, 4, 106f)]
    [TestCase(5, 5, 105f)]
    [TestCase(5, 0, 125f)]
    [TestCase(0, 5, 90f)]
    public void EffectivePowerAddsModifiersBeforeApplyingThem(
        int bowRarity,
        int arrowRarity,
        float expected)
    {
        float actual = EquipmentShotPowerModifiers.CalculateEffectiveShotPower(
            100f,
            EquipmentShotPowerModifiers.GetBowPowerModifierPercent(bowRarity),
            EquipmentShotPowerModifiers.GetArrowPowerModifierPercent(
                arrowRarity));
        Assert.AreEqual(expected, actual, 0.0001f);
    }

    [TestCase(1)]
    [TestCase(50)]
    [TestCase(100)]
    public void AncestralPowerIsIndependentOfEquipmentLevel(int ignoredLevel)
    {
        float actual = EquipmentShotPowerModifiers.CalculateEffectiveShotPower(
            100f,
            EquipmentShotPowerModifiers.GetBowPowerModifierPercent(
                5),
            EquipmentShotPowerModifiers.GetArrowPowerModifierPercent(
                5));
        Assert.AreEqual(105f, actual, 0.0001f);
    }

    [Test]
    public void EffectivePowerCalculatorHasNoLevelParameter()
    {
        MethodInfo method = typeof(EquipmentShotPowerModifiers).GetMethod(
            "CalculateEffectiveShotPower");
        Assert.NotNull(method);
        ParameterInfo[] parameters = method.GetParameters();
        Assert.AreEqual(3, parameters.Length);
        Assert.AreEqual("chargedPower", parameters[0].Name);
        foreach (ParameterInfo parameter in parameters)
            StringAssert.DoesNotContain(
                "level", parameter.Name.ToLowerInvariant());
    }

    [TestCase(0, 0)]
    [TestCase(0, 50)]
    [TestCase(0, 100)]
    [TestCase(1, 0)]
    [TestCase(1, 50)]
    [TestCase(1, 100)]
    [TestCase(2, 0)]
    [TestCase(2, 50)]
    [TestCase(2, 100)]
    [TestCase(3, 0)]
    [TestCase(3, 50)]
    [TestCase(3, 100)]
    [TestCase(4, 0)]
    [TestCase(4, 50)]
    [TestCase(4, 100)]
    [TestCase(5, 0)]
    [TestCase(5, 50)]
    [TestCase(5, 100)]
    public void EveryRarityModifierIsIndependentOfLevel(
        int rarity, int ignoredLevel)
    {
        float bow = EquipmentShotPowerModifiers.GetBowPowerModifierPercent(
            rarity);
        float arrow = EquipmentShotPowerModifiers.GetArrowPowerModifierPercent(
            rarity);
        float actual =
            EquipmentShotPowerModifiers.CalculateEffectiveShotPower(
                100f, bow, arrow);
        float expected =
            100f * (1f + (bow + arrow) / 100f);
        Assert.AreEqual(expected, actual, 0.0001f);
    }

    [TestCase(2, 3, 104f)]
    [TestCase(4, 2, 114f)]
    public void RequestedMixedCombinationsProduceExpectedPower(
        int bowRarity, int arrowRarity, float expected)
    {
        float actual =
            EquipmentShotPowerModifiers.CalculateEffectiveShotPower(
                100f,
                EquipmentShotPowerModifiers.GetBowPowerModifierPercent(
                    bowRarity),
                EquipmentShotPowerModifiers.GetArrowPowerModifierPercent(
                    arrowRarity));
        Assert.AreEqual(expected, actual, 0.0001f);
    }
}
