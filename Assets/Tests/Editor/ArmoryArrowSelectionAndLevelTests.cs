using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public sealed class ArmoryArrowSelectionAndLevelTests
{
    private Type customization;
    private Type category;
    private Type families;
    private Type upgrades;
    private Type saveType;

    [SetUp]
    public void SetUp()
    {
        customization = Require("EquipmentCustomization");
        category = Require("CollectionCategory");
        families = Require("EvolvingEquipmentFamilies");
        upgrades = Require("EquipmentUpgradeSystem");
        saveType = Require("SaveData");
    }

    [Test]
    public void WeaponAndProjectileTabsKeepCallbacksWithoutTransientFeedback()
    {
        GameObject tab = new GameObject("BowsTab");
        try
        {
            Button button = tab.AddComponent<Button>();
            Type feedbackType = Require("MainMenuPressFeedback");
            Behaviour feedback = (Behaviour)tab.AddComponent(feedbackType);
            bool callbackInvoked = false;
            button.onClick.AddListener(() => callbackInvoked = true);

            Static(Require("CharacterEquipmentMenuController"),
                "ConfigureEquipmentTabButton", button);

            Assert.AreEqual(Selectable.Transition.None, button.transition);
            Assert.IsFalse(feedback.enabled);
            Assert.IsTrue(button.interactable);
            button.onClick.Invoke();
            Assert.IsTrue(callbackInvoked);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tab);
        }
    }

    [Test]
    public void SelectingUnlockedArrowUpdatesStableGameplayAndSaveIds()
    {
        object save = CreateSave(100);
        Unlock(save, "arrow_rare");

        Assert.IsTrue(Select(save, "arrow_rare"));
        Assert.AreEqual("arrow_rare", Field(save, "selectedArrowId"));
        Assert.AreEqual("arrow_rare", Field(save, "lastSelectedArrowId"));
        Assert.AreEqual("arrow_rare", Field(save, "selectedProjectileSkinId"));
        Assert.AreEqual(Constant(families, "ArrowFamilyId"),
            Field(save, "selectedProjectileId"));
        Assert.AreNotEqual("arrow_common", Field(save, "selectedArrowId"));
    }

    [Test]
    public void SelectingIceArrowPersistsItsStableId()
    {
        object save = CreateSave(100);
        Unlock(save, "arrow_ice_rare");

        Assert.IsTrue(Select(save, "arrow_ice_rare"));
        Assert.AreEqual("arrow_ice_rare", Field(save, "selectedArrowId"));
        Assert.AreEqual("arrow_ice_rare",
            Field(save, "selectedProjectileSkinId"));
    }

    [Test]
    public void LockedArrowCannotBeSelected()
    {
        object save = CreateSave(100);

        Assert.IsFalse(Select(save, "arrow_epic"));
        Assert.AreEqual("arrow_common", Field(save, "selectedArrowId"));
    }

    [Test]
    public void EveryArrowReadsItsOwnSavedUpgradeLevel()
    {
        object save = CreateSave(100);
        SetLevel(save, "arrow_common", 5);
        SetLevel(save, "arrow_ice_rare", 2);

        Assert.AreEqual(5, Level(save, "arrow_common"));
        Assert.AreEqual(2, Level(save, "arrow_ice_rare"));
        Assert.AreEqual(5, Level(save, "arrow_common"));
    }

    [Test]
    public void OldSaveWithoutIceLevelUsesStandardInitialLevel()
    {
        object save = CreateSave(100);
        Assert.AreEqual(1, Level(save, "arrow_ice_rare"));
    }

    private object CreateSave(int rank)
    {
        object save = Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save, rank);
        saveType.GetMethod("SanitizeForV4").Invoke(save, null);
        Static(customization, "Migrate", save);
        return save;
    }

    private void Unlock(object save, string id)
    {
        IList unlocked = (IList)Field(save, "unlockedProjectileSkinIds");
        unlocked.Add(id);
    }

    private bool Select(object save, string id)
    {
        object arrow = Enum.Parse(category, "Arrow");
        return (bool)Static(customization, "Select", save, arrow, id);
    }

    private int Level(object save, string id)
    {
        return (int)Static(upgrades, "GetLevel", save, id);
    }

    private void SetLevel(object save, string id, int level)
    {
        IList entries = (IList)Field(save, "equipmentUpgrades");
        foreach (object entry in entries)
        {
            if ((string)Field(entry, "objectId") != id)
                continue;
            entry.GetType().GetField("upgradeLevel").SetValue(entry, level);
            return;
        }
        Type entryType = Require("EquipmentUpgradeEntry");
        object addedEntry = Activator.CreateInstance(entryType);
        entryType.GetField("objectId").SetValue(addedEntry, id);
        entryType.GetField("upgradeLevel").SetValue(addedEntry, level);
        entries.Add(addedEntry);
    }

    private static object Static(Type type, string name, params object[] args)
    {
        foreach (MethodInfo method in type.GetMethods(
            BindingFlags.Public | BindingFlags.Static))
            if (method.Name == name &&
                method.GetParameters().Length == args.Length)
                return method.Invoke(null, args);
        Assert.Fail("Méthode absente : " + type.Name + "." + name);
        return null;
    }

    private static object Field(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name);
        Assert.NotNull(field, target.GetType().Name + "." + name);
        return field.GetValue(target);
    }

    private static string Constant(Type type, string name)
    {
        return (string)type.GetField(
            name, BindingFlags.Public | BindingFlags.Static).GetValue(null);
    }

    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new InvalidOperationException("Type absent : " + name);
    }
}
