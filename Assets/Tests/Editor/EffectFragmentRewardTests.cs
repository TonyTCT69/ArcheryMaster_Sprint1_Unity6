using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public sealed class EffectFragmentRewardTests
{
    private Type resourceType;
    private Type rewardType;
    private Type serviceType;
    private Type inventoryType;
    private Type saveType;
    private Type entryType;
    private Type familyType;

    [SetUp]
    public void SetUp()
    {
        resourceType = Require("EffectFragmentResource");
        rewardType = Require("EquipmentFragmentReward");
        serviceType = Require("EquipmentFragmentRewardService");
        inventoryType = Require("EquipmentFragmentInventory");
        saveType = Require("SaveData");
        entryType = Require("EquipmentFragmentEntry");
        familyType = Require("EquipmentFamilyKind");
    }

    [Test]
    public void EffectFragmentResourceHasRequiredIdentity()
    {
        Assert.AreEqual("effect_fragment", Constant(resourceType, "Id"));
        Assert.AreEqual("Fragment d'effet",
            Constant(resourceType, "DisplayName"));
        Assert.AreEqual(70, Constant(resourceType, "DropChancePercent"));
        Assert.AreEqual(1, Constant(resourceType, "RewardQuantity"));
    }

    [TestCase(0.00f, true)]
    [TestCase(0.6999f, true)]
    [TestCase(0.70f, false)]
    [TestCase(0.99f, false)]
    public void ArrowRewardPhaseUsesOneSeventyPercentRoll(
        float roll, bool expectedReward)
    {
        int calls = 0;
        IList rewards = RewardList();
        Static(serviceType, "GenerateArrowFragmentRewards", 10,
            new Func<float>(() => { calls++; return roll; }), rewards);

        Assert.AreEqual(1, calls);
        Assert.AreEqual(expectedReward ? 1 : 0, rewards.Count);
        if (!expectedReward) return;
        Assert.AreEqual("effect_fragment",
            Field(rewards[0], "equipmentId"));
        Assert.AreEqual(1, Field(rewards[0], "amount"));
    }

    [Test]
    public void TenThousandDeterministicFinishesYieldExactlySeventyPercent()
    {
        int successes = 0;
        for (int i = 0; i < 10000; i++)
        {
            float roll = (i % 100) / 100f;
            IList rewards = RewardList();
            Static(serviceType, "GenerateArrowFragmentRewards", 10,
                new Func<float>(() => roll), rewards);
            if (rewards.Count == 1) successes++;
        }
        Assert.AreEqual(7000, successes);
    }

    [Test]
    public void RewardIncrementsOnlyDedicatedCounter()
    {
        object save = Activator.CreateInstance(saveType);
        object reward = Activator.CreateInstance(rewardType);
        Set(reward, "equipmentId", "effect_fragment");
        Set(reward, "equipmentType",
            Enum.Parse(familyType, "Projectile"));
        Set(reward, "amount", 1);
        IList rewards = RewardList();
        rewards.Add(reward);

        Static(serviceType, "ApplyRewards", save, rewards);

        Assert.AreEqual(1, Field(save, "effectFragments"));
        Assert.AreEqual(0,
            ((ICollection)Field(save, "equipmentFragments")).Count);
        Assert.AreEqual(1, Field(reward, "resultingAmount"));
    }

    [Test]
    public void LegacyArrowBalancesAreIgnoredAndNeverIncremented()
    {
        object save = Activator.CreateInstance(saveType);
        object entry = Activator.CreateInstance(entryType);
        Set(entry, "equipmentId", "arrow_epic");
        Set(entry, "amount", 12);
        ((IList)Field(save, "equipmentFragments")).Add(entry);

        Assert.AreEqual(0,
            Static(inventoryType, "GetFragments", save, "arrow_epic"));
        Assert.AreEqual(0, Field(save, "effectFragments"));

        Static(inventoryType, "AddFragments", save, "arrow_epic", 1);

        Assert.AreEqual(1, Field(save, "effectFragments"));
        Assert.AreEqual(12, Field(entry, "amount"));
    }

    private IList RewardList()
    {
        return (IList)Activator.CreateInstance(
            typeof(List<>).MakeGenericType(rewardType));
    }

    private static object Static(
        Type type, string name, params object[] args)
    {
        foreach (MethodInfo candidate in type.GetMethods(
            BindingFlags.Public | BindingFlags.Static))
            if (candidate.Name == name &&
                candidate.GetParameters().Length == args.Length)
                return candidate.Invoke(null, args);
        Assert.Fail("Missing method: " + type.Name + "." + name);
        return null;
    }

    private static object Constant(Type type, string name)
    {
        FieldInfo field = type.GetField(
            name, BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(field, "Missing constant: " + name);
        return field.GetValue(null);
    }

    private static object Field(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name);
        Assert.NotNull(field, "Missing field: " + name);
        return field.GetValue(target);
    }

    private static void Set(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name);
        Assert.NotNull(field, "Missing field: " + name);
        field.SetValue(target, value);
    }

    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new InvalidOperationException("Type missing: " + name);
    }
}
