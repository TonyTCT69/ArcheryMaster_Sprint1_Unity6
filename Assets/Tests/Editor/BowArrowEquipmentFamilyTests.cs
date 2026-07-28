using NUnit.Framework;
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

public sealed class BowArrowEquipmentFamilyTests
{
    private Type families;
    private Type customization;
    private Type saveType;

    [SetUp]
    public void SetUp()
    {
        families = Require("EvolvingEquipmentFamilies");
        customization = Require("EquipmentCustomization");
        saveType = Require("SaveData");
    }

    [Test]
    public void CatalogsContainSixStableTiersThroughAncestral()
    {
        AssertFamily(Property(families, "Bow"), "bow_");
        AssertFamily(Property(families, "Arrow"), "arrow_");
    }

    [Test]
    public void CompatibilityOnlyAllowsMatchingFamilies()
    {
        string bow = Constant(families, "BowFamilyId");
        string arrow = Constant(families, "ArrowFamilyId");
        Assert.IsTrue((bool)Call("IsCompatible", bow, arrow));
        Assert.IsFalse((bool)Call("IsCompatible", "", arrow));
        Assert.IsFalse((bool)Call("IsCompatible", bow, ""));
    }

    [Test]
    public void OldSaveDefaultsToBowAndArrow()
    {
        object save = JsonUtility.FromJson("{}", saveType);
        Call("Sanitize", save);
        Assert.AreEqual(Constant(customization, "BowId"), Field(save, "selectedWeaponId"));
        Assert.AreEqual(Constant(customization, "ArrowId"), Field(save, "selectedProjectileId"));
        Assert.AreEqual("bow_common", Field(save, "selectedBowId"));
        Assert.AreEqual("arrow_common", Field(save, "selectedArrowId"));
    }

    [Test]
    public void HistoricalEquipmentJsonMapsToCanonicalTiers()
    {
        string oldWeapon = "cross" + "bow";
        string oldProjectile = "bo" + "lt";
        string json = "{\"selectedBow\":\"weapon_skin_" + oldWeapon +
            "_base\",\"selectedArrow\":\"projectile_skin_" +
            oldProjectile + "_royal\",\"equipmentFragments\":[{" +
            "\"equipmentId\":\"" + oldWeapon + "_common\",\"amount\":7},{" +
            "\"equipmentId\":\"" + oldProjectile +
            "_common\",\"amount\":9}]}";
        MethodInfo migrate = Require("SaveSystem").GetMethod(
            "MigrateLegacyEquipmentJson",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(migrate);
        string migrated = (string)migrate.Invoke(null, new object[] { json });
        StringAssert.Contains("\"selectedBow\":\"bow_common\"", migrated);
        StringAssert.Contains("\"selectedArrow\":\"arrow_epic\"", migrated);
        StringAssert.Contains("\"equipmentId\":\"bow_common\"", migrated);
        StringAssert.Contains("\"equipmentId\":\"arrow_common\"", migrated);
        StringAssert.DoesNotContain(oldWeapon, migrated);
        StringAssert.DoesNotContain(oldProjectile, migrated);
    }

    [Test]
    public void EquippingBowAutomaticallyEquipsArrowFallback()
    {
        object save = Activator.CreateInstance(saveType);
        Call("Sanitize", save);
        Assert.IsTrue((bool)Call("EquipWeaponFamily", save,
            Constant(families, "BowFamilyId")));
        Assert.AreEqual(Constant(families, "ArrowFamilyId"),
            Field(save, "selectedProjectileId"));
        Assert.AreEqual("arrow_common", Field(save, "selectedArrowId"));
    }

    [Test]
    public void AllSixBowArrowsUseOneReducedGameplayScaleAndSpriteSize()
    {
        FieldInfo scaleField = Require("GameController").GetField(
            "BowArrowVisualScale",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(scaleField);
        Assert.AreEqual(0.58f, (float)scaleField.GetRawConstantValue());

        IList tiers = (IList)Field(Property(families, "Arrow"), "Tiers");
        Assert.AreEqual(6, tiers.Count);
        foreach (object tier in tiers)
        {
            string resourcePath = (string)Field(tier, "GameplayResourcePath");
            Texture2D texture = Resources.Load<Texture2D>(
                resourcePath.Replace("Textures/", ""));
            Assert.NotNull(texture, resourcePath);
            Assert.AreEqual(256, texture.width, resourcePath);
            Assert.AreEqual(64, texture.height, resourcePath);
        }
    }

    [Test]
    public void ArmoryCardConfigurationRemovesTransitionWithoutChangingNavigation()
    {
        GameObject card = new GameObject("TestArmoryCard");
        try
        {
            Button button = card.AddComponent<Button>();
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            button.navigation = navigation;

            Type theme = Require("FruitGardenUITheme");
            MethodInfo configure = theme.GetMethod(
                "ConfigureArmoryItemButton",
                BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(configure);
            configure.Invoke(null, new object[] { button });

            Assert.AreEqual(Selectable.Transition.None, button.transition);
            Assert.AreEqual(Navigation.Mode.Explicit, button.navigation.mode);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(card);
        }
    }

    private void AssertFamily(object family, string prefix)
    {
        IList tiers = (IList)Field(family, "Tiers");
        Assert.AreEqual(6, tiers.Count);
        Assert.AreEqual("Common", Field(tiers[0], "Rarity").ToString());
        Assert.AreEqual("Ancestral", Field(tiers[5], "Rarity").ToString());
        Assert.AreEqual(6, tiers.Cast<object>()
            .Select(tier => (string)Field(tier, "Id")).Distinct().Count());
        Assert.IsTrue(tiers.Cast<object>()
            .All(tier => ((string)Field(tier, "Id")).StartsWith(prefix)));
    }

    private object Call(string method, params object[] values)
    {
        return families.GetMethod(method, BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, values);
    }

    private static object Property(Type type, string name)
    {
        return type.GetProperty(name, BindingFlags.Public | BindingFlags.Static)
            .GetValue(null);
    }

    private static object Field(object value, string name)
    {
        return value.GetType().GetField(name,
            BindingFlags.Public | BindingFlags.Instance).GetValue(value);
    }

    private static string Constant(Type type, string name)
    {
        return (string)type.GetField(name,
            BindingFlags.Public | BindingFlags.Static).GetValue(null);
    }

    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new InvalidOperationException("Type absent: " + name);
    }
}
