using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public sealed class TargetRarityAndHealingPotionTests
{
    private Type rarityType;
    private Type weightType;
    private Type selectorType;
    private Type potionType;
    private Type victimHitType;

    [SetUp]
    public void SetUp()
    {
        rarityType = RequireType("CollectionRarity");
        weightType = RequireType("RaritySpawnWeight");
        selectorType = RequireType("TargetRaritySelector");
        potionType = RequireType("HealingPotionRules");
        victimHitType = RequireType("VictimHitRules");
    }

    [TestCase(0, "Common")]
    [TestCase(59, "Common")]
    [TestCase(60, "Rare")]
    [TestCase(84, "Rare")]
    [TestCase(85, "Epic")]
    [TestCase(94, "Epic")]
    [TestCase(95, "Legendary")]
    [TestCase(98, "Legendary")]
    [TestCase(99, "Mythic")]
    public void OfficialBoundsAreExact(int roll, string expected)
    {
        object actual = selectorType.GetMethod("RollTargetRarity")
            .Invoke(null, new object[] { roll });
        Assert.AreEqual(expected, actual.ToString());
    }

    [Test]
    public void OfficialWeightsTotalOneHundredAndExcludeAncestral()
    {
        Array weights = (Array)selectorType.GetField("OfficialWeights").GetValue(null);
        int total = 0;
        foreach (object weight in weights)
        {
            total += (int)weightType.GetProperty("Weight").GetValue(weight);
            Assert.AreNotEqual("Ancestral", weightType.GetProperty("Rarity").GetValue(weight).ToString());
        }
        Assert.AreEqual(100, total);
        Assert.AreEqual(5, weights.Length);
    }

    [Test]
    public void InvalidRollsAreRejected()
    {
        AssertInvocationThrows<ArgumentOutOfRangeException>("RollTargetRarity", -1);
        AssertInvocationThrows<ArgumentOutOfRangeException>("RollTargetRarity", 100);
    }

    [Test]
    public void EmptyZeroNegativeAndAncestralWeightsAreRejected()
    {
        object empty = CreateWeightList();
        AssertValidateThrows<ArgumentException>(empty);
        AssertValidateThrows<ArgumentException>(CreateWeightList(Weight("Common", 0)));
        AssertValidateThrows<ArgumentException>(CreateWeightList(Weight("Rare", -1)));
        AssertValidateThrows<ArgumentException>(CreateWeightList(Weight("Ancestral", 1)));
    }

    [Test]
    public void MissingRarityRenormalizesOverRemainingTotal()
    {
        Type setType = typeof(HashSet<>).MakeGenericType(rarityType);
        object available = Activator.CreateInstance(setType);
        MethodInfo add = setType.GetMethod("Add");
        foreach (string name in new[] { "Common", "Rare", "Epic", "Legendary" })
            add.Invoke(available, new[] { Enum.Parse(rarityType, name) });

        object weights = selectorType.GetMethod("GetAvailableWeights")
            .Invoke(null, new[] { available });
        int total = (int)selectorType.GetMethod("GetTotalWeight").Invoke(null, new[] { weights });
        Assert.AreEqual(99, total);
        Assert.AreEqual("Legendary", selectorType.GetMethod("RollAvailable")
            .Invoke(null, new object[] { weights, 98 }).ToString());
    }

    [Test]
    public void FixedSeedStatisticalValidationMatchesOfficialDistribution()
    {
        int[] counts = new int[5];
        Random random = new Random(240519);
        MethodInfo roll = selectorType.GetMethod("RollTargetRarity");
        for (int index = 0; index < 100000; index++)
        {
            object rarity = roll.Invoke(null, new object[] { random.Next(0, 100) });
            counts[Convert.ToInt32(rarity)]++;
        }

        double[] expected = { 0.60, 0.25, 0.10, 0.04, 0.01 };
        for (int index = 0; index < expected.Length; index++)
            Assert.That(counts[index] / 100000d, Is.EqualTo(expected[index]).Within(0.006));
    }

    [Test]
    public void PotionEligibilityUsesLivesAndSpawnGuards()
    {
        Assert.IsFalse(CanSpawn(3, 3, false, false));
        Assert.IsTrue(CanSpawn(2, 3, false, false));
        Assert.IsTrue(CanSpawn(1, 3, false, false));
        Assert.IsFalse(CanSpawn(2, 3, true, false));
        Assert.IsFalse(CanSpawn(2, 3, false, true));
        Assert.IsFalse(CanSpawn(0, 3, false, false));
    }

    [TestCase(3, 3, 3)]
    [TestCase(2, 3, 3)]
    [TestCase(1, 3, 2)]
    [TestCase(0, 3, 1)]
    public void PotionRestoresExactlyOneWithoutExceedingMaximum(
        int current, int maximum, int expected)
    {
        int result = (int)potionType.GetMethod("RestoreOneLife")
            .Invoke(null, new object[] { current, maximum });
        Assert.AreEqual(expected, result);
    }

    [Test]
    public void PotionHasStableSpecialIdentityAndConservativeChance()
    {
        Assert.AreEqual("healing_potion", potionType.GetField("StableId").GetRawConstantValue());
        Assert.AreEqual(0.05f, (float)potionType.GetField("DefaultSpawnChance").GetRawConstantValue());
    }

    [Test]
    public void PotionScaleUsesReferenceScaleAndDoesNotAccumulate()
    {
        MethodInfo scale = potionType.GetMethod("GetGameplayScale");
        Assert.AreEqual(1.4f, (float)potionType.GetField("GameplayScaleMultiplier").GetRawConstantValue());
        Assert.That((float)scale.Invoke(null, new object[] { 0.5f }), Is.EqualTo(0.7f).Within(0.0001f));
        Assert.That((float)scale.Invoke(null, new object[] { 0.5f }), Is.EqualTo(0.7f).Within(0.0001f));
    }

    [TestCase(3, 1, 2, false)]
    [TestCase(1, 1, 0, false)]
    [TestCase(2, 2, 2, true)]
    public void VictimHitRulesLoseOneLifeThenEndImmediately(
        int lives, int hitCount, int expectedLives, bool expectedImmediateGameOver)
    {
        int result = (int)victimHitType.GetMethod("GetLivesAfterHit")
            .Invoke(null, new object[] { lives, hitCount });
        bool gameOver = (bool)victimHitType.GetMethod("IsImmediateGameOver")
            .Invoke(null, new object[] { hitCount });
        Assert.AreEqual(expectedLives, result);
        Assert.AreEqual(expectedImmediateGameOver, gameOver);
    }

    private bool CanSpawn(int lives, int maximum, bool previous, bool active)
    {
        return (bool)potionType.GetMethod("CanSpawn")
            .Invoke(null, new object[] { lives, maximum, previous, active });
    }

    private object Weight(string rarity, int weight)
    {
        return Activator.CreateInstance(weightType, Enum.Parse(rarityType, rarity), weight);
    }

    private object CreateWeightList(params object[] entries)
    {
        Type listType = typeof(List<>).MakeGenericType(weightType);
        IList list = (IList)Activator.CreateInstance(listType);
        foreach (object entry in entries) list.Add(entry);
        return list;
    }

    private void AssertValidateThrows<T>(object weights) where T : Exception
    {
        TargetInvocationException error = Assert.Throws<TargetInvocationException>(() =>
            selectorType.GetMethod("Validate").Invoke(null, new[] { weights, false }));
        Assert.IsInstanceOf<T>(error.InnerException);
    }

    private void AssertInvocationThrows<T>(string method, int roll) where T : Exception
    {
        TargetInvocationException error = Assert.Throws<TargetInvocationException>(() =>
            selectorType.GetMethod(method).Invoke(null, new object[] { roll }));
        Assert.IsInstanceOf<T>(error.InnerException);
    }

    private static Type RequireType(string name)
    {
        Type result = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(result, "Missing runtime type: " + name);
        return result;
    }
}
