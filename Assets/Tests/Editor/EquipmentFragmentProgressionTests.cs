using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public sealed class EquipmentFragmentProgressionTests
{
    private Type saveType;
    private Type inventoryType;
    private Type rewardServiceType;
    private Type unlockServiceType;
    private Type upgradeSystemType;
    private Type customizationType;
    private Type categoryType;

    [SetUp]
    public void SetUp()
    {
        saveType = Require("SaveData");
        inventoryType = Require("EquipmentFragmentInventory");
        rewardServiceType = Require("EquipmentFragmentRewardService");
        unlockServiceType = Require("EquipmentUnlockService");
        upgradeSystemType = Require("EquipmentUpgradeSystem");
        customizationType = Require("EquipmentCustomization");
        categoryType = Require("CollectionCategory");
    }

    [TestCase(1, 0.10f)]
    [TestCase(5, 0.18f)]
    [TestCase(10, 0.25f)]
    [TestCase(20, 0.32f)]
    [TestCase(30, 0.38f)]
    [TestCase(40, 0.45f)]
    public void DropChanceUsesReachedLevel(int level, float expected)
    {
        float actual = (float)Static(
            rewardServiceType, "GetBaseDropChance", level);
        Assert.AreEqual(expected, actual, 0.0001f);
    }

    [Test]
    public void InventoryMergesDuplicatesAndNeverBecomesNegative()
    {
        object save = NewSave();
        Type entryType = Require("EquipmentFragmentEntry");
        Type listType = typeof(List<>).MakeGenericType(entryType);
        IList entries = (IList)Activator.CreateInstance(listType);
        entries.Add(Entry(entryType, "skin", 2));
        entries.Add(Entry(entryType, "skin", 3));
        entries.Add(Entry(entryType, "bad", -9));
        Set(save, "equipmentFragments", entries);

        Static(inventoryType, "Sanitize", save);

        Assert.AreEqual(2, ((IList)Field(save, "equipmentFragments")).Count);
        Assert.AreEqual(5, Fragments(save, "skin"));
        Assert.IsFalse((bool)Static(
            inventoryType, "SpendFragments", save, "skin", 6));
        Assert.AreEqual(5, Fragments(save, "skin"));
    }

    [Test]
    public void SixthGameAfterFiveMissesGuaranteesReward()
    {
        object save = EligibleSave();
        Set(save, "fragmentGamesWithoutReward", 5);
        object reward = Grant(save, 1, 99, Sequence(0.999f, 0f, 0f, 0f));
        Assert.IsTrue(RewardValid(reward));
        Assert.AreEqual(0, Field(save, "fragmentGamesWithoutReward"));
    }

    [Test]
    public void RewardIsCalculatedOnlyOnceForRun()
    {
        object save = EligibleSave();
        object first = Grant(save, 40, 7, Sequence(0f, 0f, 0f, 0f));
        string equipmentId = (string)Field(first, "equipmentId");
        int fragments = Fragments(save, equipmentId);
        object second = Grant(save, 40, 7, Sequence(1f));
        Assert.AreEqual(equipmentId, Field(second, "equipmentId"));
        Assert.AreEqual(fragments, Fragments(save, equipmentId));
    }

    [Test]
    public void FullyUpgradedUnlockedSkinsReturnNoReward()
    {
        object save = EligibleSave();
        UnlockEveryCatalogSkin(save, "Bow", "unlockedWeaponSkinIds");
        UnlockEveryCatalogSkin(save, "Arrow", "unlockedProjectileSkinIds");
        IList upgrades = (IList)Field(save, "equipmentUpgrades");
        Type upgradeType = Require("EquipmentUpgradeEntry");
        AddMaximumUpgrades(upgrades, upgradeType, "Bow");
        AddMaximumUpgrades(upgrades, upgradeType, "Arrow");
        object reward = Grant(save, 40, 8, Sequence(0f, 0f));
        Assert.IsFalse(RewardValid(reward));
    }

    [Test]
    public void DistributionReachesEveryRewardableCrossbowAndBolt()
    {
        object save = NewSave();
        Set(save, "playerRank", 1);
        Static(customizationType, "Migrate", save);

        var expected = new HashSet<string>();
        AddRewardableIds(expected, "Bow");
        AddRewardableIds(expected, "Arrow");
        var received = new HashSet<string>();
        var random = new System.Random(1729);

        for (int run = 1; run <= 2000; run++)
        {
            Set(save, "fragmentGamesWithoutReward", 5);
            object reward = Grant(
                save, 40, run, () => (float)random.NextDouble());
            Assert.IsTrue(RewardValid(reward), "Run " + run);
            received.Add((string)Field(reward, "equipmentId"));
        }

        CollectionAssert.AreEquivalent(expected, received);
        Assert.IsTrue(received.Contains(LastRewardableId("Bow")));
        Assert.IsTrue(received.Contains(LastRewardableId("Arrow")));
    }

    [Test]
    public void UnlockRequiresRankFragmentsAndGoldAndConsumesExactlyOnce()
    {
        object save = EligibleSave();
        object category = Enum.Parse(categoryType, "Bow");
        object skin = Static(
            customizationType, "GetSkin", category,
            "weapon_skin_crossbow_royal");
        int requiredRank = (int)Field(skin, "RequiredRank");
        int requiredFragments = (int)Field(skin, "RequiredFragments");
        int coinCost = (int)Field(skin, "CoinCost");
        string fragmentId = (string)Field(skin, "FragmentEquipmentId");
        Set(save, "playerRank", requiredRank);
        Set(save, "coins", coinCost);
        Static(inventoryType, "AddFragments",
            save, fragmentId, requiredFragments);

        Assert.IsTrue((bool)Static(
            unlockServiceType, "CanUnlock", save, category, skin));
        Assert.IsTrue((bool)Static(
            unlockServiceType, "TryUnlock", save, category, skin));
        Assert.AreEqual(0, Field(save, "coins"));
        Assert.AreEqual(0, Fragments(save, fragmentId));
        Assert.IsFalse((bool)Static(
            unlockServiceType, "TryUnlock", save, category, skin));
    }

    [Test]
    public void FailedUnlockConsumesNothing()
    {
        object save = EligibleSave();
        object category = Enum.Parse(categoryType, "Arrow");
        object skin = Static(
            customizationType, "GetSkin", category,
            "projectile_skin_bolt_royal");
        int requiredRank = (int)Field(skin, "RequiredRank");
        int requiredFragments = (int)Field(skin, "RequiredFragments");
        int coinCost = (int)Field(skin, "CoinCost");
        string fragmentId = (string)Field(skin, "FragmentEquipmentId");
        Set(save, "playerRank", requiredRank - 1);
        Set(save, "coins", coinCost);
        Static(inventoryType, "AddFragments",
            save, fragmentId, requiredFragments);

        Assert.IsFalse((bool)Static(
            unlockServiceType, "TryUnlock", save, category, skin));
        Assert.AreEqual(coinCost, Field(save, "coins"));
        Assert.AreEqual(requiredFragments, Fragments(save, fragmentId));
    }

    [TestCase("Bow", "weapon_skin_crossbow_base")]
    [TestCase("Arrow", "projectile_skin_bolt_base")]
    public void UpgradeToLevelTenConsumesEachCostExactlyOnce(
        string categoryName, string objectId)
    {
        object save = EligibleSave();
        object category = Enum.Parse(categoryType, categoryName);
        object skin = Static(
            customizationType, "GetSkin", category, objectId);
        Set(save, "coins", 20000);
        Static(inventoryType, "AddFragments",
            save, objectId, 500);

        for (int expected = 2; expected <= 10; expected++)
        {
            Assert.IsTrue((bool)Static(
                upgradeSystemType, "TryUpgrade", save, category, skin));
            Assert.AreEqual(expected, Static(
                upgradeSystemType, "GetLevel", save, objectId));
        }
        int coins = (int)Field(save, "coins");
        int fragments = Fragments(save, objectId);
        Assert.IsFalse((bool)Static(
            upgradeSystemType, "TryUpgrade", save, category, skin));
        Assert.AreEqual(coins, Field(save, "coins"));
        Assert.AreEqual(fragments, Fragments(save, objectId));
    }

    [TestCase(99, 5)]
    [TestCase(100, 4)]
    public void FailedUpgradeIsAtomicForMissingFragmentsOrGold(
        int availableGold, int availableFragments)
    {
        object save = EligibleSave();
        object category = Enum.Parse(categoryType, "Arrow");
        object skin = Static(
            customizationType, "GetSkin", category,
            "projectile_skin_bolt_base");
        Set(save, "coins", availableGold);
        Static(inventoryType, "AddFragments",
            save, "projectile_skin_bolt_base", availableFragments);

        Assert.IsFalse((bool)Static(
            upgradeSystemType, "TryUpgrade", save, category, skin));
        Assert.AreEqual(availableGold, Field(save, "coins"));
        Assert.AreEqual(availableFragments,
            Fragments(save, "projectile_skin_bolt_base"));
        Assert.AreEqual(1, Static(
            upgradeSystemType, "GetLevel", save,
            "projectile_skin_bolt_base"));
    }

    private object NewSave()
    {
        return Activator.CreateInstance(saveType);
    }

    private object EligibleSave()
    {
        object save = NewSave();
        Set(save, "playerRank", 100);
        Static(customizationType, "Migrate", save);
        return save;
    }

    private int Fragments(object save, string equipmentId)
    {
        return (int)Static(
            inventoryType, "GetFragments", save, equipmentId);
    }

    private object Grant(
        object save, int level, int runNumber, Func<float> random)
    {
        return Static(
            rewardServiceType, "TryGrantForRun",
            save, level, runNumber, random);
    }

    private void UnlockEveryCatalogSkin(
        object save, string categoryName, string listField)
    {
        object category = Enum.Parse(categoryType, categoryName);
        IList skins = (IList)Static(
            customizationType, "GetSortedSkins", category);
        IList unlocked = (IList)Field(save, listField);
        foreach (object skin in skins)
        {
            string id = (string)Field(skin, "Id");
            if (!unlocked.Contains(id))
                unlocked.Add(id);
        }
    }

    private void AddRewardableIds(HashSet<string> ids, string categoryName)
    {
        object category = Enum.Parse(categoryType, categoryName);
        IList skins = (IList)Static(
            customizationType, "GetSortedSkins", category);
        foreach (object skin in skins)
            if ((bool)Field(skin, "UnlockedByDefault") ||
                (int)Field(skin, "RequiredFragments") > 0)
                Assert.IsTrue(ids.Add((string)Field(skin, "FragmentEquipmentId")),
                    "Duplicate fragment identifier");
    }

    private string LastRewardableId(string categoryName)
    {
        object category = Enum.Parse(categoryType, categoryName);
        IList skins = (IList)Static(
            customizationType, "GetSortedSkins", category);
        string result = "";
        foreach (object skin in skins)
            if ((bool)Field(skin, "UnlockedByDefault") ||
                (int)Field(skin, "RequiredFragments") > 0)
                result = (string)Field(skin, "FragmentEquipmentId");
        Assert.IsNotEmpty(result);
        return result;
    }

    private void AddMaximumUpgrades(
        IList upgrades, Type upgradeType, string categoryName)
    {
        object category = Enum.Parse(categoryType, categoryName);
        IList skins = (IList)Static(
            customizationType, "GetSortedSkins", category);
        foreach (object skin in skins)
        {
            object entry = Activator.CreateInstance(upgradeType);
            Set(entry, "objectId", Field(skin, "Id"));
            Set(entry, "upgradeLevel", 10);
            upgrades.Add(entry);
        }
    }

    private static object Entry(Type entryType, string id, int amount)
    {
        object entry = Activator.CreateInstance(entryType);
        Set(entry, "equipmentId", id);
        Set(entry, "amount", amount);
        return entry;
    }

    private static bool RewardValid(object reward)
    {
        return (bool)reward.GetType()
            .GetProperty("IsValid").GetValue(reward, null);
    }

    private static Func<float> Sequence(params float[] values)
    {
        int index = 0;
        return () => values[Math.Min(index++, values.Length - 1)];
    }

    private static object Static(Type type, string name, params object[] args)
    {
        MethodInfo method = type.GetMethod(
            name, BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(method, "Missing method: " + type.Name + "." + name);
        return method.Invoke(null, args);
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private static void Set(object target, string name, object value)
    {
        target.GetType().GetField(name).SetValue(target, value);
    }

    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null)
                return type;
        }
        throw new InvalidOperationException("Type missing: " + name);
    }
}
