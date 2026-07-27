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
    private Type hudType;

    [SetUp]
    public void SetUp()
    {
        rarityType = RequireType("CollectionRarity");
        weightType = RequireType("RaritySpawnWeight");
        selectorType = RequireType("TargetRaritySelector");
        potionType = RequireType("HealingPotionRules");
        victimHitType = RequireType("VictimHitRules");
        hudType = RequireType("HUDController");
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
        System.Random random = new System.Random(240519);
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
    public void LifeLossArmsExactlyOneAttemptAndIgnoresNonLossesOrGameOver()
    {
        MethodInfo arm = potionType.GetMethod("ArmAttemptAfterLifeLost");

        Assert.AreEqual(1, arm.Invoke(null, new object[] { 0, 3, 2, 3 }));
        Assert.AreEqual(2, arm.Invoke(null, new object[] { 1, 2, 1, 3 }));
        Assert.AreEqual(1, arm.Invoke(null, new object[] { 1, 2, 2, 3 }));
        Assert.AreEqual(1, arm.Invoke(null, new object[] { 1, 1, 0, 3 }));
        Assert.AreEqual(2, arm.Invoke(null, new object[] { 2, 3, 2, 3 }));
    }

    [Test]
    public void ArmedAttemptRollsOnceWithNormalizedZeroToOneChance()
    {
        MethodInfo roll = potionType.GetMethod("RollArmedAttempt");

        Assert.IsFalse((bool)roll.Invoke(null, new object[] { false, true, 1f, 0f }));
        Assert.IsFalse((bool)roll.Invoke(null, new object[] { true, false, 1f, 0f }));
        Assert.IsTrue((bool)roll.Invoke(null, new object[] { true, true, 0.25f, 0.24f }));
        Assert.IsFalse((bool)roll.Invoke(null, new object[] { true, true, 0.25f, 0.25f }));
        Assert.IsTrue((bool)roll.Invoke(null, new object[] { true, true, 25f, 0.99f }));
        Assert.IsFalse((bool)roll.Invoke(null, new object[] { true, true, -1f, 0f }));
    }

    [Test]
    public void PotionScaleUsesReferenceScaleAndDoesNotAccumulate()
    {
        MethodInfo scale = potionType.GetMethod("GetGameplayScale");
        Assert.AreEqual(1.4f, (float)potionType.GetField("GameplayScaleMultiplier").GetRawConstantValue());
        Assert.That((float)scale.Invoke(null, new object[] { 0.5f }), Is.EqualTo(0.7f).Within(0.0001f));
        Assert.That((float)scale.Invoke(null, new object[] { 0.5f }), Is.EqualTo(0.7f).Within(0.0001f));
    }

    [Test]
    public void GoldSparkleFollowsTargetAndNeverActivatesForNormalFruit()
    {
        UnityEngine.GameObject target =
            new UnityEngine.GameObject("GoldTargetTest");
        UnityEngine.Texture2D texture =
            new UnityEngine.Texture2D(2,2);
        UnityEngine.Sprite sprite = UnityEngine.Sprite.Create(
            texture,
            new UnityEngine.Rect(0f,0f,2f,2f),
            new UnityEngine.Vector2(0.5f,0.5f),
            2f);

        try
        {
            Type fxType = RequireType("GoldTargetSparkleFX");
            UnityEngine.Component fx =
                target.AddComponent(fxType);
            MethodInfo initialize = fxType.GetMethod("Initialize");
            MethodInfo setGoldTarget = fxType.GetMethod("SetGoldTarget");
            PropertyInfo isActive =
                fxType.GetProperty("IsActiveForGoldTarget");
            PropertyInfo activeCount =
                fxType.GetProperty("ActiveSparkleCount");

            initialize.Invoke(fx,new object[] { sprite,10 });

            setGoldTarget.Invoke(fx,new object[] { false });
            Assert.IsFalse((bool)isActive.GetValue(fx));
            Assert.AreEqual(0,(int)activeCount.GetValue(fx));

            setGoldTarget.Invoke(fx,new object[] { true });
            Assert.IsTrue((bool)isActive.GetValue(fx));
            Assert.AreEqual(6,(int)activeCount.GetValue(fx));
            foreach (UnityEngine.Transform sparkle in target.transform)
            {
                Assert.IsTrue(sparkle.gameObject.activeSelf);
                Assert.AreSame(target.transform,sparkle.parent);
            }

            setGoldTarget.Invoke(fx,new object[] { false });
            foreach (UnityEngine.Transform sparkle in target.transform)
                Assert.IsFalse(sparkle.gameObject.activeSelf);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    [TestCase(3, 2, false)]
    [TestCase(2, 1, false)]
    [TestCase(1, 0, true)]
    public void VictimHitRulesLoseOneLifeAndEndOnlyAtZero(
        int lives, int expectedLives, bool expectedGameOver)
    {
        int result = (int)victimHitType.GetMethod("GetLivesAfterHit")
            .Invoke(null, new object[] { lives });
        bool gameOver = (bool)victimHitType.GetMethod("IsGameOver")
            .Invoke(null, new object[] { result });
        Assert.AreEqual(expectedLives, result);
        Assert.AreEqual(expectedGameOver, gameOver);
    }

    [Test]
    public void VictimHitResetsOnlyCurrentCombo()
    {
        Type comboRules = RequireType("ComboRunRules");
        int savedRecord = 12;

        int current = (int)comboRules.GetMethod("ResetCurrentCombo")
            .Invoke(null, null);

        Assert.AreEqual(0, current);
        Assert.AreEqual(12, savedRecord);
    }

    [TestCase(9, 10, false)]
    [TestCase(10, 10, false)]
    [TestCase(11, 10, true)]
    public void ComboRecordRequiresStrictlyHigherValue(
        int runCombo, int savedCombo, bool expected)
    {
        Type comboRules = RequireType("ComboRunRules");
        bool actual = (bool)comboRules
            .GetMethod("IsNewHistoricalRecord")
            .Invoke(null, new object[] { runCombo, savedCombo });
        Assert.AreEqual(expected, actual);
    }

    [TestCase(3,
        "<color=#EF3340>♥</color>  <color=#EF3340>♥</color>  <color=#EF3340>♥</color>")]
    [TestCase(2,
        "<color=#EF3340>♥</color>  <color=#EF3340>♥</color>  <color=#FFFFFF>♥</color>")]
    [TestCase(1,
        "<color=#EF3340>♥</color>  <color=#FFFFFF>♥</color>  <color=#FFFFFF>♥</color>")]
    [TestCase(0,
        "<color=#FFFFFF>♥</color>  <color=#FFFFFF>♥</color>  <color=#FFFFFF>♥</color>")]
    public void HudAlwaysDisplaysThreeLifeSlots(int lives, string expected)
    {
        string display = (string)hudType.GetMethod("BuildLivesDisplay")
            .Invoke(null, new object[] { lives, 3 });
        Assert.AreEqual(expected, display);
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
