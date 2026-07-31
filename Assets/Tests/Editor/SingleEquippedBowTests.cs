using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class SingleEquippedBowTests
{
    private Type customization;
    private Type saveType;

    [SetUp]
    public void SetUp()
    {
        customization = Require("EquipmentCustomization");
        saveType = Require("SaveData");
    }

    private object SaveWithRainbowUnlocked()
    {
        object save = Activator.CreateInstance(saveType);
        Field(save, "playerRank", 65);
        customization.GetMethod("Migrate").Invoke(null, new[] { save });
        Add((IList)Field(save, "unlockedWeaponSkinIds"), "bow_rainbow");
        Add((IList)Field(save, "unlockedBowIds"), "bow_common");
        return save;
    }

    [Test]
    public void LegacyConflictingBowFieldsMigrateToRainbowOnly()
    {
        object save = SaveWithRainbowUnlocked();
        Field(save, "singleEquippedBowMigrationVersion", 0);
        Field(save, "equippedBowId", "");
        Field(save, "selectedWeaponId", "weapon_bow");
        Field(save, "selectedBowId", "bow_common");
        Field(save, "selectedWeaponSkinId", "bow_rainbow");

        customization.GetMethod("RepairEquippedBow").Invoke(null, new[] { save });

        Assert.AreEqual("bow_rainbow", Field(save, "equippedBowId"));
        Assert.AreEqual("bow_rainbow", Field(save, "selectedBowId"));
        Assert.AreEqual("bow_rainbow", Field(save, "selectedWeaponSkinId"));
        Assert.AreEqual(1, Field(save, "singleEquippedBowMigrationVersion"));
    }

    [Test]
    public void InvalidEquippedBowFallsBackWithoutChangingProgression()
    {
        object save = SaveWithRainbowUnlocked();
        Field(save, "coins", 1234);
        Field(save, "bowFragments", 77);
        Field(save, "equippedBowId", "missing_bow");

        customization.GetMethod("RepairEquippedBow").Invoke(null, new[] { save });

        Assert.AreEqual("bow_common", Field(save, "equippedBowId"));
        Assert.AreEqual(1234, Field(save, "coins"));
        Assert.AreEqual(77, Field(save, "bowFragments"));
        CollectionAssert.Contains(
            (ICollection)Field(save, "unlockedWeaponSkinIds"), "bow_rainbow");
    }

    [Test]
    public void TenSuccessiveChangesNeverLeaveTwoSelectedIds()
    {
        object save = SaveWithRainbowUnlocked();
        MethodInfo equip = customization.GetMethod("EquipBow");
        for (int i = 0; i < 10; i++)
        {
            string expected = i % 2 == 0 ? "bow_rainbow" : "bow_common";
            Assert.IsTrue((bool)equip.Invoke(null, new[] { save, (object)expected }));
            Assert.AreEqual(expected, Field(save, "equippedBowId"));
            Assert.AreEqual(expected, Field(save, "selectedBowId"));
            Assert.AreEqual(expected, Field(save, "selectedWeaponSkinId"));
        }
    }

    private static void Add(IList list, string value)
    {
        if (!list.Contains(value)) list.Add(value);
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private static void Field(object target, string name, object value)
    {
        target.GetType().GetField(name).SetValue(target, value);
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
