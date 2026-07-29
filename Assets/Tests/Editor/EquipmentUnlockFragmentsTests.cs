using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class EquipmentUnlockFragmentsTests
{
    private Type saveType;
    private Type customizationType;
    private Type inventoryType;
    private Type categoryType;

    [SetUp]
    public void SetUp()
    {
        saveType = Require("SaveData");
        customizationType = Require("EquipmentCustomization");
        inventoryType = Require("EquipmentFragmentInventory");
        categoryType = Require("CollectionCategory");
    }

    [TestCase(59, 10, false, 10)]
    [TestCase(60, 9, false, 9)]
    [TestCase(60, 10, true, 0)]
    [TestCase(60, 14, true, 4)]
    public void DragonBowRequiresRankAndExactlyTenConsumedFragments(
        int rank, int fragments, bool expected, int remaining)
    {
        object save = NewSave(rank);
        AddFragments(save, "bow_legendary", fragments);
        bool result = Unlock(save, "Bow", "bow_legendary");
        Assert.AreEqual(expected, result);
        Assert.AreEqual(remaining, Fragments(save, "bow_legendary"));
    }

    [Test]
    public void AlreadyUnlockedItemRefusesSecondUnlockWithoutConsumption()
    {
        object save = NewSave(60);
        AddFragments(save, "bow_legendary", 14);
        Assert.IsTrue(Unlock(save, "Bow", "bow_legendary"));
        Assert.IsFalse(Unlock(save, "Bow", "bow_legendary"));
        Assert.AreEqual(4, Fragments(save, "bow_legendary"));
    }

    [Test]
    public void FreshSaveKeepsBothCommonStartingItemsUnlocked()
    {
        object save = NewSave(1);
        Static(customizationType, "Migrate", save);
        CollectionAssert.Contains(
            (IList)Field(save, "unlockedWeaponSkinIds"), "bow_common");
        CollectionAssert.Contains(
            (IList)Field(save, "unlockedProjectileSkinIds"), "arrow_common");
    }

    [Test]
    public void FragmentsRemainStrictlyOwnedByStableEquipmentId()
    {
        object save = NewSave(100);
        AddFragments(save, "bow_epic", 10);
        Assert.IsFalse(Unlock(save, "Arrow", "arrow_epic"));
        Assert.IsFalse(Unlock(save, "Bow", "bow_legendary"));
        Assert.AreEqual(10, Fragments(save, "bow_epic"));
    }

    [TestCase("arrow_rare", 19, 10, 750, false)]
    [TestCase("arrow_rare", 20, 9, 750, false)]
    [TestCase("arrow_rare", 20, 10, 749, false)]
    [TestCase("arrow_rare", 20, 10, 750, true)]
    [TestCase("arrow_ice_rare", 20, 10, 0, true)]
    [TestCase("arrow_epic", 40, 10, 2000, true)]
    public void ArrowUnlockRequiresExistingRankFragmentsAndCoins(
        string arrowId, int rank, int fragments, int coins, bool expected)
    {
        object save = NewSave(rank);
        Set(save, "coins", coins);
        AddFragments(save, arrowId, fragments);
        object arrow = Static(customizationType, "GetSkin",
            Enum.Parse(categoryType, "Arrow"), arrowId);
        Type unlockType = Require("EquipmentUnlockService");

        Assert.AreEqual(expected, Static(unlockType, "CanUnlock",
            save, Enum.Parse(categoryType, "Arrow"), arrow));
        int oldFragments = Fragments(save, arrowId);
        int oldCoins = (int)Field(save, "coins");
        Assert.AreEqual(expected, Unlock(save, "Arrow", arrowId));
        Assert.AreEqual(expected ? oldFragments - 10 : oldFragments,
            Fragments(save, arrowId));
        Assert.AreEqual(expected ? oldCoins - (int)Field(arrow, "CoinCost") : oldCoins,
            Field(save, "coins"));
        CollectionAssert.Contains(
            (IList)Field(save, "unlockedProjectileSkinIds"),
            expected ? arrowId : "arrow_common");
    }

    [Test]
    public void IceArrowUnlockNeverConsumesHunterArrowFragments()
    {
        object save = NewSave(20);
        Set(save, "coins", 10000);
        AddFragments(save, "arrow_rare", 10);
        AddFragments(save, "arrow_ice_rare", 10);

        Assert.IsTrue(Unlock(save, "Arrow", "arrow_ice_rare"));
        Assert.AreEqual(10, Fragments(save, "arrow_rare"));
        Assert.AreEqual(0, Fragments(save, "arrow_ice_rare"));
    }

    [TestCase("arrow_common", 0)]
    [TestCase("arrow_rare", 750)]
    [TestCase("arrow_ice_rare", 0)]
    [TestCase("arrow_epic", 2000)]
    [TestCase("arrow_legendary", 5000)]
    [TestCase("arrow_mythic", 10000)]
    [TestCase("arrow_ancestral", 20000)]
    public void ArrowUnlockUsesCatalogCoinCost(string arrowId, int expectedCost)
    {
        object arrow = Static(customizationType, "GetSkin",
            Enum.Parse(categoryType, "Arrow"), arrowId);
        Assert.AreEqual(expectedCost, Field(arrow, "CoinCost"));
        Assert.AreEqual(expectedCost, Static(
            Require("EquipmentUnlockService"), "GetCoinCost",
            Enum.Parse(categoryType, "Arrow"), arrow));
    }

    private object NewSave(int rank)
    {
        object save = Activator.CreateInstance(saveType);
        FieldInfo field = saveType.GetField("playerRank");
        field.SetValue(save, rank);
        return save;
    }

    private void AddFragments(object save, string id, int amount)
    {
        Static(inventoryType, "AddFragments", save, id, amount);
    }

    private int Fragments(object save, string id)
    {
        return (int)Static(inventoryType, "GetFragments", save, id);
    }

    private bool Unlock(object save, string category, string id)
    {
        object categoryValue = Enum.Parse(categoryType, category);
        return (bool)Static(customizationType, "TryUnlock",
            save, categoryValue, id);
    }

    private static object Static(Type type, string name, params object[] args)
    {
        MethodInfo method = type.GetMethod(
            name, BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(method, type.Name + "." + name);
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
