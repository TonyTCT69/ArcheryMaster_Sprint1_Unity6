using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class UniversalFragmentResourcesTests
{
    private Type saveType, entryType, migrationType, inventoryType;

    [SetUp]
    public void SetUp()
    {
        saveType = Require("SaveData");
        entryType = Require("EquipmentFragmentEntry");
        migrationType = Require("UniversalFragmentMigration");
        inventoryType = Require("EquipmentFragmentInventory");
    }

    [Test]
    public void Test1_BowMigrationIsIdempotent()
    {
        object save = SaveWith(("bow_common", 5), ("bow_epic", 8),
            ("bow_legendary", 12));
        Set(save, "bowFragments", 3);
        Migrate(save);
        Assert.AreEqual(28, Get(save, "bowFragments"));
        Migrate(save);
        Assert.AreEqual(28, Get(save, "bowFragments"));
    }

    [Test]
    public void Test2_ArrowMigrationIsIdempotent()
    {
        object save = SaveWith(("arrow_common", 4), ("arrow_ice_rare", 7),
            ("arrow_epic", 9));
        Set(save, "arrowFragments", 2);
        Migrate(save);
        Assert.AreEqual(22, Get(save, "arrowFragments"));
        Migrate(save);
        Assert.AreEqual(22, Get(save, "arrowFragments"));
    }

    [Test]
    public void Test3_AllBowsSpendTheSharedCounter()
    {
        object save = MigratedSave();
        Set(save, "bowFragments", 30);
        Set(save, "arrowFragments", 20);
        Set(save, "effectFragments", 15);
        Assert.IsTrue((bool)Call(inventoryType, "SpendFragments",
            save, "bow_rare", 10));
        Assert.AreEqual(20, Get(save, "bowFragments"));
        Assert.AreEqual(20, Get(save, "arrowFragments"));
        Assert.AreEqual(15, Get(save, "effectFragments"));
        Assert.AreEqual(20, Call(inventoryType, "GetFragments",
            save, "bow_epic"));
        Assert.AreEqual(20, Call(inventoryType, "GetFragments",
            save, "bow_fragment"));
    }

    [Test]
    public void Test4_ArrowUnlockOnlySpendsArrowFragments()
    {
        object save = MigratedSave();
        Set(save, "playerRank", 100);
        Set(save, "coins", 0);
        Set(save, "bowFragments", 30);
        Set(save, "arrowFragments", 20);
        Set(save, "effectFragments", 15);
        Type category = Require("CollectionCategory");
        object arrowCategory = Enum.Parse(category, "Arrow");
        object arrow = Call(Require("EquipmentCustomization"), "GetSkin",
            arrowCategory, "arrow_rare");

        Assert.IsTrue((bool)Call(Require("EquipmentUnlockService"), "TryUnlock",
            save, arrowCategory, arrow));
        Assert.AreEqual(30, Get(save, "bowFragments"));
        Assert.AreEqual(10, Get(save, "arrowFragments"));
        Assert.AreEqual(15, Get(save, "effectFragments"));
        Assert.AreEqual(1, Call(Require("EquipmentUpgradeSystem"), "GetLevel",
            save, "arrow_rare"));
        Assert.IsFalse(HasUpgradeEntry(save, "arrow_rare"));
        Assert.AreEqual(0f, Call(Require("EquipmentUpgradeSystem"),
            "GetArrowExperienceBonus", 1));
        Assert.AreEqual(0f, Call(Require("EquipmentUpgradeSystem"),
            "GetArrowGoldBonus", 1));
    }

    [Test]
    public void Test5_EffectUnlockOnlySpendsEffectFragments()
    {
        object save = MigratedSave();
        Set(save, "bowFragments", 30);
        Set(save, "arrowFragments", 20);
        Set(save, "effectFragments", 15);
        Assert.IsTrue((bool)Call(inventoryType, "SpendFragments",
            save, "effect_fragment", 10));
        Assert.AreEqual(30, Get(save, "bowFragments"));
        Assert.AreEqual(20, Get(save, "arrowFragments"));
        Assert.AreEqual(5, Get(save, "effectFragments"));
    }

    [Test]
    public void Test6_RewardsUseOnlyUniversalResourceIds()
    {
        object save = MigratedSave();
        Type rewardType = Require("EquipmentFragmentReward");
        IList rewards = (IList)Activator.CreateInstance(
            typeof(System.Collections.Generic.List<>).MakeGenericType(rewardType));
        AddReward(rewards, rewardType, "bow_fragment", 2);
        AddReward(rewards, rewardType, "arrow_fragment", 3);
        AddReward(rewards, rewardType, "effect_fragment", 1);

        Call(Require("EquipmentFragmentRewardService"), "ApplyRewards",
            save, rewards);
        Assert.AreEqual(2, Get(save, "bowFragments"));
        Assert.AreEqual(3, Get(save, "arrowFragments"));
        Assert.AreEqual(1, Get(save, "effectFragments"));
        CollectionAssert.AreEquivalent(
            new[] { "bow_fragment", "arrow_fragment", "effect_fragment" },
            new[] { Get(rewards[0], "equipmentId"),
                Get(rewards[1], "equipmentId"),
                Get(rewards[2], "equipmentId") });
    }

    private object MigratedSave()
    {
        object save = Activator.CreateInstance(saveType);
        Migrate(save);
        return save;
    }

    private object SaveWith(params (string id, int amount)[] values)
    {
        object save = Activator.CreateInstance(saveType);
        IList entries = (IList)Get(save, "equipmentFragments");
        foreach (var value in values)
        {
            object entry = Activator.CreateInstance(entryType);
            Set(entry, "equipmentId", value.id);
            Set(entry, "amount", value.amount);
            entries.Add(entry);
        }
        return save;
    }

    private void Migrate(object save)
    {
        Call(migrationType, "Migrate", save);
    }

    private static bool HasUpgradeEntry(object save, string itemId)
    {
        IList entries = (IList)Get(save, "equipmentUpgrades");
        foreach (object entry in entries)
            if ((string)Get(entry, "objectId") == itemId)
                return true;
        return false;
    }

    private static void AddReward(
        IList list, Type type, string id, int amount)
    {
        object reward = Activator.CreateInstance(type);
        Set(reward, "equipmentId", id);
        Set(reward, "amount", amount);
        list.Add(reward);
    }

    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        Assert.Fail("Type absent: " + name);
        return null;
    }

    private static object Call(Type type, string name, params object[] args)
    {
        foreach (MethodInfo method in type.GetMethods(
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            if (method.Name == name &&
                method.GetParameters().Length == args.Length)
                return method.Invoke(null, args);
        Assert.Fail("Méthode absente: " + type.Name + "." + name);
        return null;
    }

    private static object Get(object target, string name)
    {
        return target.GetType().GetField(name,
            BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance).GetValue(target);
    }

    private static void Set(object target, string name, object value)
    {
        target.GetType().GetField(name,
            BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance).SetValue(target, value);
    }
}
