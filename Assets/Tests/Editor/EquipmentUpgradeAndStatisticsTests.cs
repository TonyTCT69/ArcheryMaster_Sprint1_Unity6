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
        int level, float expectedCrossbow, float expectedBolt)
    {
        Assert.AreEqual(expectedCrossbow,
            (float)Call(
                "EquipmentUpgradeSystem", "GetCrossbowScoreBonus", level),
            0.0001f);
        Assert.AreEqual(expectedBolt,
            (float)Call(
                "EquipmentUpgradeSystem", "GetBoltExperienceBonus", level),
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

    [TestCase(1, "Common", "projectile_skin_bolt_base")]
    [TestCase(3, "Common", "projectile_skin_bolt_base")]
    [TestCase(4, "Rare", "projectile_skin_bolt_hunting")]
    [TestCase(7, "Rare", "projectile_skin_bolt_hunting")]
    [TestCase(8, "Epic", "projectile_skin_bolt_royal")]
    [TestCase(11, "Epic", "projectile_skin_bolt_royal")]
    [TestCase(12, "Legendary", "projectile_skin_bolt_dragon_scale")]
    [TestCase(15, "Legendary", "projectile_skin_bolt_dragon_scale")]
    [TestCase(16, "Mythic", "projectile_skin_bolt_phoenix")]
    [TestCase(19, "Mythic", "projectile_skin_bolt_phoenix")]
    [TestCase(20, "Ancestral", "projectile_skin_bolt_divine")]
    public void BaseBoltEvolutionUsesCentralLevelTable(
        int level, string rarity, string visualId)
    {
        object tier = Call("BoltEvolutionSystem", "GetTier", level);
        Assert.AreEqual(rarity, Get(tier, "rarity").ToString());
        Assert.AreEqual(visualId, Get(tier, "visualBoltId"));
    }

    [Test]
    public void OldLevelTenSaveIsPreservedAndInvalidValuesAreClamped()
    {
        object save = New("SaveData");
        IList upgrades = (IList)Get(save, "equipmentUpgrades");
        object oldEntry = New("EquipmentUpgradeEntry");
        Set(oldEntry, "objectId", "projectile_skin_bolt_base");
        Set(oldEntry, "upgradeLevel", 10);
        upgrades.Add(oldEntry);
        Call("EquipmentUpgradeSystem", "Sanitize", save);
        Assert.AreEqual(10, Call(
            "EquipmentUpgradeSystem", "GetLevel", save,
            "projectile_skin_bolt_base"));
        Set(oldEntry, "upgradeLevel", 99);
        Call("EquipmentUpgradeSystem", "Sanitize", save);
        Assert.AreEqual(20, Call(
            "EquipmentUpgradeSystem", "GetLevel", save,
            "projectile_skin_bolt_base"));
    }

    [Test]
    public void OldSaveWithoutUpgradeDataLoadsAtLevelOne()
    {
        object save = JsonUtility.FromJson("{}", Require("SaveData"));
        Assert.AreEqual(1, Call(
            "EquipmentUpgradeSystem", "GetLevel", save,
            "weapon_skin_crossbow_base"));
    }

    [Test]
    public void LegacyBoltProgressIsMergedExactlyOnce()
    {
        object save = New("SaveData");
        IList fragments = (IList)Get(save, "equipmentFragments");
        foreach (object[] value in new[] {
            new object[]{"projectile_skin_bolt_base", 3},
            new object[]{"projectile_skin_bolt_hunting", 4},
            new object[]{"projectile_skin_bolt_divine", 5}})
        {
            object entry = New("EquipmentFragmentEntry");
            Set(entry, "equipmentId", value[0]);
            Set(entry, "amount", value[1]);
            fragments.Add(entry);
        }
        IList upgrades = (IList)Get(save, "equipmentUpgrades");
        foreach (object[] value in new[] {
            new object[]{"projectile_skin_bolt_base", 3},
            new object[]{"projectile_skin_bolt_royal", 11}})
        {
            object entry = New("EquipmentUpgradeEntry");
            Set(entry, "objectId", value[0]);
            Set(entry, "upgradeLevel", value[1]);
            upgrades.Add(entry);
        }

        Call("BoltEvolutionSystem", "MigrateLegacyProgression", save);
        Assert.AreEqual(12, Call("EquipmentFragmentInventory", "GetFragments",
            save, "projectile_skin_bolt_base"));
        Assert.AreEqual(3, Call("EquipmentUpgradeSystem", "GetLevel",
            save, "projectile_skin_bolt_base"));
        Call("BoltEvolutionSystem", "MigrateLegacyProgression", save);
        Assert.AreEqual(12, Call("EquipmentFragmentInventory", "GetFragments",
            save, "projectile_skin_bolt_base"));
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
