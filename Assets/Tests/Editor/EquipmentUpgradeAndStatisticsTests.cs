using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class EquipmentUpgradeAndStatisticsTests
{
    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        Assert.Fail("Type runtime introuvable : " + name);
        return null;
    }

    private static object New(string name) => Activator.CreateInstance(Require(name));
    private static object EnumValue(string type, string value) => Enum.Parse(Require(type), value);
    private static object Call(string type, string method, params object[] args) =>
        Require(type).GetMethod(method, BindingFlags.Public | BindingFlags.Static).Invoke(null, args);
    private static object Get(object instance, string field) => instance.GetType().GetField(field).GetValue(instance);
    private static void Set(object instance, string field, object value) => instance.GetType().GetField(field).SetValue(instance, value);

    [Test]
    public void UpgradeDefaultsToLevelOneAndIsIndependentPerObject()
    {
        object save = New("SaveData");
        Assert.AreEqual(1, Call(
            "EquipmentUpgradeSystem", "GetLevel", save, "weapon_test_a"));
        Assert.AreEqual(1, Call(
            "EquipmentUpgradeSystem", "GetLevel", save, "weapon_test_b"));
    }

    [TestCase(1, 0f, 0f)]
    [TestCase(2, 0.02f, 0.02f)]
    [TestCase(10, 0.18f, 0.18f)]
    [TestCase(11, 0.19f, 0.19f)]
    [TestCase(20, 0.28f, 0.28f)]
    public void UpgradeBonusesUseLevelOnly(
        int level, float expectedBow, float expectedArrow)
    {
        Assert.AreEqual(expectedBow,
            (float)Call(
                "EquipmentUpgradeSystem", "GetBowScoreBonus", level),
            0.0001f);
        Assert.AreEqual(expectedArrow,
            (float)Call(
                "EquipmentUpgradeSystem", "GetArrowExperienceBonus", level),
            0.0001f);
    }

    [Test]
    public void UpgradeCostsCoverEveryTargetLevelThroughTwenty()
    {
        IList costs = (IList)Require("EquipmentUpgradeSystem")
            .GetProperty("Costs").GetValue(null);
        Assert.AreEqual(19, costs.Count);
        int previousFragments = 0;
        int previousGold = 0;
        for (int i = 0; i < costs.Count; i++)
        {
            object cost = costs[i];
            Assert.AreEqual(i + 2, Get(cost, "targetLevel"));
            int fragments = (int)Get(cost, "fragmentCost");
            int gold = (int)Get(cost, "goldCost");
            Assert.Greater(fragments, previousFragments);
            Assert.Greater(gold, previousGold);
            previousFragments = fragments;
            previousGold = gold;
        }
    }

    [TestCase(1, "Common", "arrow_common")]
    [TestCase(3, "Common", "arrow_common")]
    [TestCase(4, "Rare", "arrow_rare")]
    [TestCase(7, "Rare", "arrow_rare")]
    [TestCase(8, "Epic", "arrow_epic")]
    [TestCase(11, "Epic", "arrow_epic")]
    [TestCase(12, "Legendary", "arrow_legendary")]
    [TestCase(15, "Legendary", "arrow_legendary")]
    [TestCase(16, "Mythic", "arrow_mythic")]
    [TestCase(19, "Mythic", "arrow_mythic")]
    [TestCase(20, "Ancestral", "arrow_ancestral")]
    public void BaseArrowEvolutionUsesCentralLevelTable(
        int level, string rarity, string visualId)
    {
        object tier = Call("ArrowEvolutionSystem", "GetTier", level);
        Assert.AreEqual(rarity, Get(tier, "rarity").ToString());
        Assert.AreEqual(visualId, Get(tier, "visualArrowId"));
    }

    [Test]
    public void OldLevelTenSaveIsPreservedAndInvalidValuesAreClamped()
    {
        object save = New("SaveData");
        IList upgrades = (IList)Get(save, "equipmentUpgrades");
        object oldEntry = New("EquipmentUpgradeEntry");
        Set(oldEntry, "objectId", "arrow_common");
        Set(oldEntry, "upgradeLevel", 10);
        upgrades.Add(oldEntry);
        Call("EquipmentUpgradeSystem", "Sanitize", save);
        Assert.AreEqual(10, Call(
            "EquipmentUpgradeSystem", "GetLevel", save,
            "arrow_common"));
        Set(oldEntry, "upgradeLevel", 99);
        Call("EquipmentUpgradeSystem", "Sanitize", save);
        Assert.AreEqual(20, Call(
            "EquipmentUpgradeSystem", "GetLevel", save,
            "arrow_common"));
    }

    [Test]
    public void OldSaveWithoutUpgradeDataLoadsAtLevelOne()
    {
        object save = JsonUtility.FromJson("{}", Require("SaveData"));
        Assert.AreEqual(1, Call(
            "EquipmentUpgradeSystem", "GetLevel", save,
            "bow_common"));
    }

    [Test]
    public void CanonicalArrowProgressRemainsIndependent()
    {
        object save = New("SaveData");
        IList fragments = (IList)Get(save, "equipmentFragments");
        foreach (object[] value in new[] {
            new object[]{"arrow_common", 3},
            new object[]{"arrow_rare", 4},
            new object[]{"arrow_ancestral", 5}})
        {
            object entry = New("EquipmentFragmentEntry");
            Set(entry, "equipmentId", value[0]);
            Set(entry, "amount", value[1]);
            fragments.Add(entry);
        }
        IList upgrades = (IList)Get(save, "equipmentUpgrades");
        foreach (object[] value in new[] {
            new object[]{"arrow_common", 3},
            new object[]{"arrow_epic", 11}})
        {
            object entry = New("EquipmentUpgradeEntry");
            Set(entry, "objectId", value[0]);
            Set(entry, "upgradeLevel", value[1]);
            upgrades.Add(entry);
        }

        Assert.AreEqual(3, Call("EquipmentFragmentInventory", "GetFragments",
            save, "arrow_common"));
        Assert.AreEqual(4, Call("EquipmentFragmentInventory", "GetFragments",
            save, "arrow_rare"));
        Assert.AreEqual(5, Call("EquipmentFragmentInventory", "GetFragments",
            save, "arrow_ancestral"));
        Assert.AreEqual(3, Call("EquipmentUpgradeSystem", "GetLevel",
            save, "arrow_common"));
        Assert.AreEqual(11, Call("EquipmentUpgradeSystem", "GetLevel",
            save, "arrow_epic"));
    }

    [Test]
    public void ArrowLevelNeverChangesAnotherArrowIdentityOrBonus()
    {
        object save = New("SaveData");
        IList upgrades = (IList)Get(save, "equipmentUpgrades");
        object common = New("EquipmentUpgradeEntry");
        Set(common, "objectId", "arrow_common");
        Set(common, "upgradeLevel", 20);
        upgrades.Add(common);

        MethodInfo visualForSave = Require("ArrowEvolutionSystem").GetMethod(
            "GetVisualSkin",
            new[] { Require("SaveData"), typeof(string) });
        object commonVisual = visualForSave.Invoke(
            null, new[] { save, (object)"arrow_common" });
        object iceVisual = visualForSave.Invoke(
            null, new[] { save, (object)"arrow_ice_rare" });

        Assert.AreEqual("arrow_common", Get(commonVisual, "Id"));
        Assert.AreEqual("arrow_ice_rare", Get(iceVisual, "Id"));
        Assert.AreEqual(20, Call(
            "EquipmentUpgradeSystem", "GetLevel", save, "arrow_common"));
        Assert.AreEqual(1, Call(
            "EquipmentUpgradeSystem", "GetLevel", save, "arrow_ice_rare"));
        Assert.AreEqual(0f, (float)Get(commonVisual, "ExperienceBonus"));
        Assert.AreEqual(0.03f, (float)Get(iceVisual, "ExperienceBonus"));
    }

    [Test]
    public void SaveBuildsOneIndependentProgressionEntryPerArrowId()
    {
        object save = New("SaveData");
        Call("EquipmentFragmentInventory", "AddFragments",
            save, "arrow_rare", 7);
        Call("EquipmentFragmentInventory", "AddFragments",
            save, "arrow_ice_rare", 3);
        save.GetType().GetMethod("SanitizeForV4").Invoke(save, null);

        IList entries = (IList)Get(save, "arrowProgression");
        string[] ids = {
            "arrow_common", "arrow_rare", "arrow_ice_rare", "arrow_epic",
            "arrow_legendary", "arrow_mythic", "arrow_ancestral"
        };
        Assert.AreEqual(ids.Length, entries.Count);
        foreach (string id in ids)
        {
            object entry = null;
            foreach (object candidate in entries)
                if ((string)Get(candidate, "itemId") == id)
                    entry = candidate;
            Assert.NotNull(entry, id);
        }
        Assert.AreEqual(7, Call(
            "EquipmentFragmentInventory", "GetFragments", save, "arrow_rare"));
        Assert.AreEqual(3, Call(
            "EquipmentFragmentInventory", "GetFragments",
            save, "arrow_ice_rare"));
    }

    [TestCase("arrow_common", 4, false, 1, 4)]
    [TestCase("arrow_common", 5, true, 2, 0)]
    [TestCase("arrow_rare", 5, true, 2, 0)]
    [TestCase("arrow_ice_rare", 5, true, 2, 0)]
    [TestCase("arrow_epic", 10, true, 2, 5)]
    public void UnlockedArrowUpgradeUsesItsOwnFragments(
        string arrowId, int fragments, bool expectedUpgrade,
        int expectedLevel, int expectedFragments)
    {
        object save = New("SaveData");
        Set(save, "coins", 100000);
        ((IList)Get(save, "unlockedProjectileSkinIds")).Add(arrowId);
        ((IList)Get(save, "unlockedArrowIds")).Add(arrowId);
        object arrow = Call(
            "EquipmentCustomization", "GetSkin",
            EnumValue("CollectionCategory", "Arrow"), arrowId);
        Call("EquipmentFragmentInventory", "AddFragments",
            save, arrowId, fragments);

        Assert.AreEqual(expectedUpgrade, Call(
            "EquipmentUpgradeSystem", "CanUpgrade", save,
            EnumValue("CollectionCategory", "Arrow"), arrow));
        Assert.AreEqual(expectedUpgrade, Call(
            "EquipmentUpgradeSystem", "TryUpgrade", save,
            EnumValue("CollectionCategory", "Arrow"), arrow));
        Assert.AreEqual(expectedLevel, Call(
            "EquipmentUpgradeSystem", "GetLevel", save, arrowId));
        Assert.AreEqual(expectedFragments, Call(
            "EquipmentFragmentInventory", "GetFragments", save, arrowId));
    }

    [Test]
    public void ArrowUpgradePersistsLevelAndRemainingFragments()
    {
        object save = New("SaveData");
        const string arrowId = "arrow_ice_rare";
        Set(save, "coins", 100000);
        ((IList)Get(save, "unlockedProjectileSkinIds")).Add(arrowId);
        ((IList)Get(save, "unlockedArrowIds")).Add(arrowId);
        object arrow = Call(
            "EquipmentCustomization", "GetSkin",
            EnumValue("CollectionCategory", "Arrow"), arrowId);
        Call("EquipmentFragmentInventory", "AddFragments", save, arrowId, 8);
        Assert.IsTrue((bool)Call(
            "EquipmentUpgradeSystem", "TryUpgrade", save,
            EnumValue("CollectionCategory", "Arrow"), arrow));

        object reloaded = JsonUtility.FromJson(
            JsonUtility.ToJson(save), Require("SaveData"));
        Assert.AreEqual(2, Call(
            "EquipmentUpgradeSystem", "GetLevel", reloaded, arrowId));
        Assert.AreEqual(3, Call(
            "EquipmentFragmentInventory", "GetFragments", reloaded, arrowId));
    }

    [Test]
    public void LegacyArrowFragmentIdsMigrateWithoutLosingBalances()
    {
        object save = New("SaveData");
        IList fragments = (IList)Get(save, "equipmentFragments");
        foreach (object[] legacy in new[] {
            new object[] { "arrow_novice", 2 },
            new object[] { "projectile_common", 3 },
            new object[] { "hunter_arrow", 5 },
            new object[] { "ice_arrow", 8 } })
        {
            object entry = New("EquipmentFragmentEntry");
            Set(entry, "equipmentId", legacy[0]);
            Set(entry, "amount", legacy[1]);
            fragments.Add(entry);
        }

        Call("EquipmentFragmentInventory", "Sanitize", save);
        Assert.AreEqual(5, Call(
            "EquipmentFragmentInventory", "GetFragments",
            save, "arrow_common"));
        Assert.AreEqual(5, Call(
            "EquipmentFragmentInventory", "GetFragments",
            save, "arrow_rare"));
        Assert.AreEqual(8, Call(
            "EquipmentFragmentInventory", "GetFragments",
            save, "arrow_ice_rare"));
    }

    [Test]
    public void ArrowFragmentBalancesRemainBoundToTheirCanonicalIds()
    {
        object save = New("SaveData");
        foreach (object[] balance in new[] {
            new object[] { "arrow_common", 3 },
            new object[] { "arrow_rare", 5 },
            new object[] { "arrow_ice_rare", 8 },
            new object[] { "arrow_epic", 11 } })
            Call("EquipmentFragmentInventory", "AddFragments",
                save, balance[0], balance[1]);

        Assert.AreEqual(3, Call("EquipmentFragmentInventory",
            "GetFragments", save, "arrow_common"));
        Assert.AreEqual(5, Call("EquipmentFragmentInventory",
            "GetFragments", save, "arrow_rare"));
        Assert.AreEqual(8, Call("EquipmentFragmentInventory",
            "GetFragments", save, "arrow_ice_rare"));
        Assert.AreEqual(11, Call("EquipmentFragmentInventory",
            "GetFragments", save, "arrow_epic"));
    }

    [Test]
    public void ArrowUpgradeAtLevelTwoConsumesExistingEightFragmentCost()
    {
        object save = New("SaveData");
        const string arrowId = "arrow_common";
        Set(save, "coins", 100000);
        ((IList)Get(save, "unlockedProjectileSkinIds")).Add(arrowId);
        object level = New("EquipmentUpgradeEntry");
        Set(level, "objectId", arrowId);
        Set(level, "upgradeLevel", 2);
        ((IList)Get(save, "equipmentUpgrades")).Add(level);
        Call("EquipmentFragmentInventory", "AddFragments", save, arrowId, 10);
        object arrow = Call(
            "EquipmentCustomization", "GetSkin",
            EnumValue("CollectionCategory", "Arrow"), arrowId);

        Assert.IsTrue((bool)Call(
            "EquipmentUpgradeSystem", "TryUpgrade", save,
            EnumValue("CollectionCategory", "Arrow"), arrow));
        Assert.AreEqual(3, Call(
            "EquipmentUpgradeSystem", "GetLevel", save, arrowId));
        Assert.AreEqual(2, Call(
            "EquipmentFragmentInventory", "GetFragments", save, arrowId));
    }

    [TestCase("arrow_common")]
    [TestCase("arrow_rare")]
    [TestCase("arrow_ice_rare")]
    [TestCase("arrow_epic")]
    public void ArrowUpgradeRefusesInsufficientCoinsWithoutMutation(string arrowId)
    {
        object save = New("SaveData");
        Set(save, "coins", 99);
        ((IList)Get(save, "unlockedProjectileSkinIds")).Add(arrowId);
        Call("EquipmentFragmentInventory", "AddFragments", save, arrowId, 100);
        object arrow = Call("EquipmentCustomization", "GetSkin",
            EnumValue("CollectionCategory", "Arrow"), arrowId);

        Assert.IsFalse((bool)Call("EquipmentUpgradeSystem", "CanUpgrade",
            save, EnumValue("CollectionCategory", "Arrow"), arrow));
        Assert.IsFalse((bool)Call("EquipmentUpgradeSystem", "TryUpgrade",
            save, EnumValue("CollectionCategory", "Arrow"), arrow));
        Assert.AreEqual(1, Call("EquipmentUpgradeSystem", "GetLevel", save, arrowId));
        Assert.AreEqual(100, Call(
            "EquipmentFragmentInventory", "GetFragments", save, arrowId));
        Assert.AreEqual(99, Get(save, "coins"));
    }

    [TestCase("arrow_common")]
    [TestCase("arrow_rare")]
    [TestCase("arrow_ice_rare")]
    [TestCase("arrow_epic")]
    public void ArrowAtMaximumLevelCannotUpgrade(string arrowId)
    {
        object save = New("SaveData");
        Set(save, "coins", 100000);
        ((IList)Get(save, "unlockedProjectileSkinIds")).Add(arrowId);
        object level = New("EquipmentUpgradeEntry");
        Set(level, "objectId", arrowId);
        Set(level, "upgradeLevel", 20);
        ((IList)Get(save, "equipmentUpgrades")).Add(level);
        Call("EquipmentFragmentInventory", "AddFragments", save, arrowId, 1000);
        object arrow = Call("EquipmentCustomization", "GetSkin",
            EnumValue("CollectionCategory", "Arrow"), arrowId);

        Assert.IsFalse((bool)Call("EquipmentUpgradeSystem", "CanUpgrade",
            save, EnumValue("CollectionCategory", "Arrow"), arrow));
        Assert.IsFalse((bool)Call("EquipmentUpgradeSystem", "TryUpgrade",
            save, EnumValue("CollectionCategory", "Arrow"), arrow));
    }

    [TestCase(3, 5, 1000, 2000,
        "Fragments : 3 / 5\nPièces d'or : 1 000 / 2 000")]
    [TestCase(8, 6, 4500, 3000,
        "Fragments : 8 / 6\nPièces d'or : 4 500 / 3 000")]
    public void ArrowPopupFormatsOwnedAndRequiredResources(
        int fragments, int fragmentCost, int coins, int coinCost, string expected)
    {
        MethodInfo formatter = Require("ItemInformationPopup").GetMethod(
            "FormatResourceSummary",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(formatter);
        Assert.AreEqual(expected, formatter.Invoke(
            null, new object[] { fragments, fragmentCost, coins, coinCost }));
    }

    [TestCase(3, 5, "Fragments : 3 / 5")]
    [TestCase(12345, 420, "Fragments : 12 345 / 420")]
    public void ArrowPopupFormatsDedicatedFragmentLine(
        int owned, int required, string expected)
    {
        MethodInfo formatter = Require("ItemInformationPopup").GetMethod(
            "FormatArrowFragmentCost",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(formatter);
        Assert.AreEqual(expected, formatter.Invoke(
            null, new object[] { owned, required }));
    }

    [TestCase(350, "Pièces d'or : 350")]
    [TestCase(22300, "Pièces d'or : 22 300")]
    public void ArrowPopupFormatsDedicatedGoldCost(int required, string expected)
    {
        MethodInfo formatter = Require("ItemInformationPopup").GetMethod(
            "FormatArrowGoldCost",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(formatter);
        Assert.AreEqual(expected, formatter.Invoke(
            null, new object[] { required }));
    }

    [TestCase(true, true, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    [TestCase(false, false, false)]
    public void ArrowPopupShowsUpgradeCostsOnlyForUnlockedArrows(
        bool isArrow, bool unlocked, bool expected)
    {
        MethodInfo visibility = Require("ItemInformationPopup").GetMethod(
            "ShouldShowArrowUpgradeCosts",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(visibility);
        Assert.AreEqual(expected, visibility.Invoke(
            null, new object[] { isArrow, unlocked }));
    }

    [Test]
    public void AchievementSynchronization_IsRetroactiveAndMonotonic()
    {
        object save = New("SaveData");
        Set(save, "totalHits", 400);
        Call("AchievementSystem", "Synchronize", save);
        IList progress = (IList)Get(save, "achievementProgress");
        object target = null;
        foreach (object entry in progress)
            if ((string)Get(entry, "achievementId") == "targets_hit_250") target = entry;
        Assert.NotNull(target);
        Assert.IsTrue((bool)Get(target, "isCompleted"));
        Set(save, "totalHits", 0);
        Call("AchievementSystem", "Synchronize", save);
        Assert.IsTrue((bool)Get(target, "isCompleted"));
    }

    [Test]
    public void SpecificTargetAndVictimCounters_RemainSeparate()
    {
        object save = New("SaveData");
        Set(save, "totalVictimHits", 10L);
        IList counts = (IList)Get(save, "targetHitCountsById");
        object apple = New("TargetHitCountData");
        Set(apple, "targetId", "apple");
        Set(apple, "count", 25);
        counts.Add(apple);
        Call("AchievementSystem", "Synchronize", save);
        Assert.AreEqual(0, Get(save, "totalHits"));
        Assert.AreEqual(10L, Get(save, "totalVictimHits"));
        Assert.AreEqual(25, Get(apple, "count"));
    }

    [Test]
    public void StatisticsListHasStableOrderWithoutDuplicatesAndFormatsLongValues()
    {
        object save=New("SaveData");
        Set(save,"totalGames",284);
        Set(save,"bestScore",999999999);
        Set(save,"totalHits",4521);
        IList entries=(IList)Require("StatisticsMenuController")
            .GetMethod("BuildDisplayEntries")
            .Invoke(null,new[]{save,(object)1234567L});
        Assert.AreEqual(13,entries.Count);
        var orders=new System.Collections.Generic.HashSet<int>();
        int previous=-1;
        foreach(object entry in entries)
        {
            int order=(int)Get(entry,"DisplayOrder");
            Assert.Greater(order,previous);
            Assert.IsTrue(orders.Add(order));
            previous=order;
        }
        Assert.AreEqual(
            "999 999 999",
            Require("StatisticsMenuController").GetMethod("FormatNumber")
                .Invoke(null,new object[]{999999999L}));
        Assert.AreEqual("TEMPS DE JEU",Get(entries[0],"Label"));
        Assert.AreEqual("FIOLES GOLD TOUCHÉES",Get(entries[12],"Label"));
    }

    [Test]
    public void StatisticsListSupportsMissingSave()
    {
        IList entries=(IList)Require("StatisticsMenuController")
            .GetMethod("BuildDisplayEntries")
            .Invoke(null,new object[]{null,0L});
        Assert.AreEqual(0,entries.Count);
    }
}
