using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public sealed class EndRunFragmentRewardTests
{
    private Type saveType;
    private Type serviceType;

    [SetUp]
    public void SetUp()
    {
        saveType = Require("SaveData");
        serviceType = Require("EquipmentFragmentRewardService");
    }

    [Test] public void Test1_Level49CapsEveryCategoryAtThree()
    {
        AssertAmounts(Generate(49, 0f), 3, 3, 3);
    }

    [Test] public void Test2_Level50CapsEveryCategoryAtFive()
    {
        AssertAmounts(Generate(50, 0f), 5, 5, 5);
    }

    [Test] public void Test3_Level80StillCapsEveryCategoryAtFive()
    {
        AssertAmounts(Generate(80, 0f), 5, 5, 5);
    }

    [Test] public void Test4_CategoryCapsAreIndependent()
    {
        AssertAmounts(Generate(30, 0f), 3, 3, 3);
    }

    [TestCase("BowFragmentResource", 70)]
    [TestCase("ArrowFragmentResource", 90)]
    [TestCase("EffectFragmentResource", 90)]
    public void Tests5To7_DropRatesAreExact(string resourceName, int expected)
    {
        Assert.AreEqual(expected, Constant(Require(resourceName),
            "DropChancePercent"));
    }

    [Test] public void Test8_RewardsCreditTheCorrectPermanentResources()
    {
        object save = Activator.CreateInstance(saveType);
        IList rewards = RewardList();
        rewards.Add(Reward("bow_fragment", "Weapon", 2));
        rewards.Add(Reward("arrow_fragment", "Projectile", 3));
        rewards.Add(Reward("effect_fragment", "Projectile", 1));
        Static(serviceType, "ApplyRewards", save, rewards);
        Assert.AreEqual(2, Field(save, "bowFragments"));
        Assert.AreEqual(3, Field(save, "arrowFragments"));
        Assert.AreEqual(1, Field(save, "effectFragments"));
    }

    [Test] public void Test9_NewRunStartsWithFreshTemporaryCounters()
    {
        AssertAmounts(Generate(49, 0f), 3, 3, 3);
        AssertAmounts(Generate(49, .999f), 0, 0, 0);
    }

    [Test] public void Test10_SameRunCannotBeClaimedTwice()
    {
        object save = Activator.CreateInstance(saveType);
        Static(serviceType, "TryGrantForRun", save, 50, 42,
            new Func<float>(() => 0f));
        Assert.AreEqual(5, Field(save, "bowFragments"));
        Assert.AreEqual(5, Field(save, "arrowFragments"));
        Assert.AreEqual(5, Field(save, "effectFragments"));
        Static(serviceType, "TryGrantForRun", save, 50, 42,
            new Func<float>(() => 0f));
        Assert.AreEqual(5, Field(save, "bowFragments"));
        Assert.AreEqual(5, Field(save, "arrowFragments"));
        Assert.AreEqual(5, Field(save, "effectFragments"));
    }

    [TestCase("GenerateBowFragmentRewards", 0.6999f, 3)]
    [TestCase("GenerateBowFragmentRewards", 0.70f, 0)]
    [TestCase("GenerateArrowFragmentRewards", 0.8999f, 3)]
    [TestCase("GenerateArrowFragmentRewards", 0.90f, 0)]
    [TestCase("GenerateEffectFragmentRewards", 0.8999f, 3)]
    [TestCase("GenerateEffectFragmentRewards", 0.90f, 0)]
    public void DropRateBoundariesAreDeterministic(
        string method, float roll, int expected)
    {
        IList rewards = RewardList();
        Static(serviceType, method, 49, new Func<float>(() => roll), rewards);
        Assert.AreEqual(expected, Amount(rewards));
    }

    private IList Generate(int level, float roll)
    {
        return (IList)Static(serviceType, "GenerateFragmentRewards",
            level, new Func<float>(() => roll));
    }

    private void AssertAmounts(IList rewards, int bow, int arrow, int effect)
    {
        Assert.AreEqual(bow, Amount(rewards, "bow_fragment"));
        Assert.AreEqual(arrow, Amount(rewards, "arrow_fragment"));
        Assert.AreEqual(effect, Amount(rewards, "effect_fragment"));
    }

    private int Amount(IList rewards, string id = null)
    {
        int total = 0;
        foreach (object reward in rewards)
            if (id == null || (string)Field(reward, "equipmentId") == id)
                total += (int)Field(reward, "amount");
        return total;
    }

    private IList RewardList()
    {
        return (IList)Activator.CreateInstance(typeof(List<>)
            .MakeGenericType(Require("EquipmentFragmentReward")));
    }

    private object Reward(string id, string family, int amount)
    {
        object reward = Activator.CreateInstance(
            Require("EquipmentFragmentReward"));
        Set(reward, "equipmentId", id);
        Set(reward, "equipmentType",
            Enum.Parse(Require("EquipmentFamilyKind"), family));
        Set(reward, "amount", amount);
        return reward;
    }

    private static object Static(Type type, string name, params object[] args)
    {
        foreach (MethodInfo method in type.GetMethods(
            BindingFlags.Public | BindingFlags.Static))
            if (method.Name == name &&
                method.GetParameters().Length == args.Length)
                return method.Invoke(null, args);
        Assert.Fail("Missing method: " + type.Name + "." + name);
        return null;
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private static void Set(object target, string name, object value)
    {
        target.GetType().GetField(name).SetValue(target, value);
    }

    private static object Constant(Type type, string name)
    {
        return type.GetField(name, BindingFlags.Public | BindingFlags.Static)
            .GetRawConstantValue();
    }

    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        Assert.Fail("Missing type: " + name);
        return null;
    }
}
