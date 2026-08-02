using System;
using System.Reflection;
using NUnit.Framework;

public sealed class FruitImpactSelectionTests
{
    private static bool ShouldSpawnSpecificImpact(string effectId)
    {
        Type gameControllerType = Type.GetType(
            "GameController, Assembly-CSharp");
        Assert.IsNotNull(gameControllerType);

        MethodInfo method = gameControllerType.GetMethod(
            "ShouldSpawnSpecificFruitImpact",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method);
        return (bool)method.Invoke(null, new object[] { effectId });
    }

    [TestCase("effect_ice")]
    [TestCase("effect_fire")]
    [TestCase("effect_lightning")]
    public void RetravaillesConserventLeurImpactSpecifique(string effectId)
    {
        Assert.IsTrue(ShouldSpawnSpecificImpact(effectId));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("effect_none")]
    [TestCase("effect_hunt")]
    [TestCase("effect_royal")]
    [TestCase("effect_dragon")]
    [TestCase("effect_phoenix")]
    [TestCase("effect_divine")]
    [TestCase("effect_1")]
    [TestCase("effect_2")]
    [TestCase("effect_3")]
    [TestCase("effect_4")]
    [TestCase("effect_5")]
    [TestCase("effect_unknown")]
    public void NonRetravaillesNeDeclenchentPasImpactGenerique(string effectId)
    {
        Assert.IsFalse(ShouldSpawnSpecificImpact(effectId));
    }
}
