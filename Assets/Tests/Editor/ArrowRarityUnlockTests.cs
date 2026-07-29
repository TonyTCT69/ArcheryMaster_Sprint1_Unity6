using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class ArrowRarityUnlockTests
{
    private Type saveType, categoryType, rarityType, customizationType;
    private object arrowCategory;

    [SetUp]
    public void SetUp()
    {
        saveType = Require("SaveData");
        categoryType = Require("CollectionCategory");
        rarityType = Require("CollectionRarity");
        customizationType = Require("EquipmentCustomization");
        arrowCategory = Enum.Parse(categoryType, "Arrow");
    }

    private object Arrow(string id)
    {
        return Call(customizationType, "GetSkin", arrowCategory, id);
    }

    private object LockedSave(int rank, int fragments)
    {
        object save = Activator.CreateInstance(saveType);
        Set(save, "playerRank", rank);
        Set(save, "arrowFragments", fragments);
        Set(save, "bowFragments", 91);
        Set(save, "effectFragments", 73);
        Set(save, "selectedArrowId", "arrow_common");
        Set(save, "equippedArrowId", "arrow_common");
        Set(save, "unlockedArrowsMask", 1);
        ((IList)Get(save, "unlockedArrowSkinIds")).Clear();
        ((IList)Get(save, "unlockedProjectileSkinIds")).Clear();
        ((IList)Get(save, "unlockedArrowIds")).Clear();
        Call(customizationType, "Migrate", save);
        return save;
    }

    private void AssertRequirements(
        string id, string rarity, int rank, int cost)
    {
        object arrow = Arrow(id);
        Assert.NotNull(arrow);
        Assert.AreEqual(rarity, Get(arrow, "Rarity").ToString());
        Assert.AreEqual(rank, Get(arrow, "RequiredRank"));
        Assert.AreEqual(cost, Call(
            Require("EquipmentUnlockService"), "GetFragmentCost", arrow));
        Assert.AreEqual("arrow_fragment", Get(arrow, "FragmentEquipmentId"));
    }

    [Test]
    public void Test1_BaseArrowIsFreeUnlockedAndSelectable()
    {
        object save = LockedSave(1, 0);
        object arrow = Arrow("arrow_common");
        Assert.AreEqual(true, Get(arrow, "UnlockedByDefault"));
        Assert.AreEqual(1, Get(arrow, "RequiredRank"));
        Assert.AreEqual(0, Call(
            Require("EquipmentUnlockService"), "GetFragmentCost", arrow));
        Assert.IsTrue((bool)Call(
            customizationType, "Select", save, arrowCategory, "arrow_common"));
    }

    [Test]
    public void Test2_LockedCommonArrowUsesRankOneAndTenFragments()
    {
        object common = Enum.Parse(rarityType, "Common");
        Assert.AreEqual(1, Call(
            Require("CollectionRarityRankRequirement"),
            "GetRequiredRank", common, 0));
        Assert.AreEqual(10, Call(
            Require("CollectionRarityUnlockCost"),
            "GetArrowUnlockCostForRarity", common));
    }

    [Test] public void Test3_RareArrowRequirements()
    {
        AssertRequirements("arrow_rare", "Rare", 20, 20);
    }

    [Test] public void Test4_EpicArrowRequirements()
    {
        AssertRequirements("arrow_epic", "Epic", 40, 30);
    }

    [Test] public void Test5_LegendaryArrowRequirements()
    {
        AssertRequirements("arrow_legendary", "Legendary", 60, 35);
    }

    [Test] public void Test6_MythicArrowRequirements()
    {
        AssertRequirements("arrow_mythic", "Mythic", 80, 40);
    }

    [Test] public void Test7_AncestralArrowRequirements()
    {
        AssertRequirements("arrow_ancestral", "Ancestral", 100, 50);
    }

    [Test]
    public void Test8_UnlockIsAtomicPersistentEquippableAndCosmetic()
    {
        object save = LockedSave(40, 30);
        object service = Require("EquipmentUnlockService");
        object arrow = Arrow("arrow_epic");
        int bowBefore = (int)Get(save, "bowFragments");
        int effectBefore = (int)Get(save, "effectFragments");

        Assert.AreEqual("Success", Call(
            (Type)service, "TryUnlockEquipment",
            save, arrowCategory, arrow).ToString());
        Assert.AreEqual(0, Get(save, "arrowFragments"));
        Assert.AreEqual(bowBefore, Get(save, "bowFragments"));
        Assert.AreEqual(effectBefore, Get(save, "effectFragments"));
        Assert.AreEqual("AlreadyUnlocked", Call(
            (Type)service, "TryUnlockEquipment",
            save, arrowCategory, arrow).ToString());
        Assert.AreEqual(0, Get(save, "arrowFragments"));
        Assert.IsTrue(((IList)Get(
            save, "unlockedProjectileSkinIds")).Contains("arrow_epic"));
        Assert.IsTrue((bool)Call(
            customizationType, "Select", save, arrowCategory, "arrow_epic"));
        Assert.AreEqual("arrow_epic", Get(save, "equippedArrowId"));
        Assert.AreEqual(1, Call(
            Require("EquipmentUpgradeSystem"), "GetLevel", save, "arrow_epic"));
        Assert.AreEqual(0f, Call(
            Require("EquipmentUpgradeSystem"), "GetArrowExperienceBonus", 1));
        Assert.AreEqual(0f, Call(
            Require("EquipmentUpgradeSystem"), "GetArrowGoldBonus", 1));
        Assert.IsFalse((bool)Call(
            Require("EquipmentUpgradeSystem"), "CanUpgrade",
            save, arrowCategory, arrow));

        object legacyReload = LockedSave(1, 0);
        Set(legacyReload, "equippedArrowId", "arrow_epic");
        ((IList)Get(legacyReload, "unlockedProjectileSkinIds")).Clear();
        Call(customizationType, "Migrate", legacyReload);
        Assert.IsTrue(((IList)Get(
            legacyReload, "unlockedProjectileSkinIds")).Contains("arrow_epic"));
    }

    [Test]
    public void Test9_InsufficientRankDoesNotSpendFragments()
    {
        object save = LockedSave(39, 30);
        object arrow = Arrow("arrow_epic");
        Assert.AreEqual("RankTooLow", Call(
            Require("EquipmentUnlockService"), "TryUnlockEquipment",
            save, arrowCategory, arrow).ToString());
        Assert.AreEqual(30, Get(save, "arrowFragments"));
        Assert.IsFalse(((IList)Get(
            save, "unlockedProjectileSkinIds")).Contains("arrow_epic"));
        Assert.AreEqual("RankInsufficient", Call(
            customizationType, "GetState",
            save, arrowCategory, arrow).ToString());
    }

    [Test]
    public void Test10_InsufficientFragmentsDoesNotSpendResources()
    {
        object save = LockedSave(40, 29);
        object arrow = Arrow("arrow_epic");
        Assert.AreEqual("NotEnoughFragments", Call(
            Require("EquipmentUnlockService"), "TryUnlockEquipment",
            save, arrowCategory, arrow).ToString());
        Assert.AreEqual(29, Get(save, "arrowFragments"));
        Assert.IsFalse(((IList)Get(
            save, "unlockedProjectileSkinIds")).Contains("arrow_epic"));
        Assert.AreEqual("FragmentsInsufficient", Call(
            customizationType, "GetState",
            save, arrowCategory, arrow).ToString());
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
