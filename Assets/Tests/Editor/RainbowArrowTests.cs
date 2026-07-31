using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class RainbowArrowTests
{
    private const string Id = "arrow_rainbow";
    private const string Description =
        "Une flèche spéciale aux couleurs de l’arc-en-ciel, créée pour celles et ceux qui aiment se faire remarquer à chaque tir.";

    private Type customizationType;
    private Type categoryType;
    private Type saveType;

    [SetUp]
    public void SetUp()
    {
        customizationType = Require("EquipmentCustomization");
        categoryType = Require("CollectionCategory");
        saveType = Require("SaveData");
    }

    [Test]
    public void DefinitionAndArmoryOrderAreStable()
    {
        object arrow = Enum.Parse(categoryType, "Arrow");
        object rainbow = Rainbow(arrow);
        IList arrows = (IList)Static(
            customizationType, "GetSortedSkins", arrow);
        int rainbowIndex = FindSkinIndex(arrows, Id);

        Assert.AreEqual("Flèche arc-en-ciel", Field(rainbow, "DisplayName"));
        Assert.AreEqual("Epic", Field(rainbow, "Rarity").ToString());
        Assert.AreEqual(40, Field(rainbow, "RequiredRank"));
        Assert.AreEqual(30, Field(rainbow, "RequiredFragments"));
        Assert.AreEqual("arrow_fragment", Field(rainbow, "FragmentEquipmentId"));
        Assert.AreEqual("arrow_epic", Field(arrows[rainbowIndex - 1], "Id"));
        Assert.AreEqual("arrow_legendary", Field(arrows[rainbowIndex + 1], "Id"));
    }

    [Test]
    public void PopupDescriptionAndDedicatedSpritesAreConfigured()
    {
        object rainbow = Rainbow(Enum.Parse(categoryType, "Arrow"));
        string description = (string)Field(rainbow, "Description");

        Assert.AreEqual(Description, description);
        StringAssert.Contains("spéciale", description);
        Assert.AreEqual("Textures/Equipment/Icons/icon_arrow_rainbow",
            Field(rainbow, "ResourcePath"));
        Assert.AreEqual("Textures/Gameplay/Arrows/arrow_rainbow",
            Field(rainbow, "GameplayResourcePath"));
        Assert.NotNull(Resources.Load<Texture2D>(
            (string)Field(rainbow, "ResourcePath")));
        Assert.NotNull(Resources.Load<Sprite>(
            (string)Field(rainbow, "GameplayResourcePath")));
    }

    [TestCase(39, 30, false)]
    [TestCase(40, 29, false)]
    [TestCase(40, 30, true)]
    public void UnlockRequiresEpicRankAndThirtyArrowFragments(
        int rank, int fragments, bool succeeds)
    {
        object save = NewSave(rank, fragments);
        int coinsBefore = (int)Field(save, "coins");
        object arrow = Enum.Parse(categoryType, "Arrow");

        Assert.AreEqual(succeeds,
            Static(customizationType, "TryUnlock", save, arrow, Id));
        Assert.AreEqual(succeeds ? fragments - 30 : fragments,
            Field(save, "arrowFragments"));
        Assert.AreEqual(coinsBefore, Field(save, "coins"));
    }

    [Test]
    public void UnlockIsAtomicAndDoesNotAutoEquip()
    {
        object save = NewSave(40, 60);
        object arrow = Enum.Parse(categoryType, "Arrow");
        string equippedBefore = (string)Field(save, "equippedArrowId");

        Assert.IsTrue((bool)Static(
            customizationType, "TryUnlock", save, arrow, Id));
        Assert.IsFalse((bool)Static(
            customizationType, "TryUnlock", save, arrow, Id));
        Assert.AreEqual(30, Field(save, "arrowFragments"));
        Assert.AreEqual(equippedBefore, Field(save, "equippedArrowId"));
        CollectionAssert.Contains(
            (IEnumerable)Field(save, "unlockedProjectileSkinIds"), Id);
    }

    [Test]
    public void EquipmentAndUnlockSurviveSerializationByStableId()
    {
        object save = NewSave(40, 30);
        object arrow = Enum.Parse(categoryType, "Arrow");
        Assert.IsTrue((bool)Static(
            customizationType, "TryUnlock", save, arrow, Id));
        Assert.IsTrue((bool)Static(
            customizationType, "Select", save, arrow, Id));
        Assert.AreEqual(Id, Field(save, "equippedArrowId"));

        object reloaded = JsonUtility.FromJson(
            JsonUtility.ToJson(save), saveType);
        Assert.AreEqual(Id, Field(reloaded, "equippedArrowId"));
        CollectionAssert.Contains(
            (IEnumerable)Field(reloaded, "unlockedProjectileSkinIds"), Id);
    }

    [Test]
    public void SpriteImportAndCosmeticOnlyContractArePreserved()
    {
        object rainbow = Rainbow(Enum.Parse(categoryType, "Arrow"));
        TextureImporter importer = AssetImporter.GetAtPath(
            "Assets/Resources/Textures/Gameplay/Arrows/arrow_rainbow.png")
            as TextureImporter;

        Assert.NotNull(importer);
        Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
        Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode);
        Assert.AreEqual(FilterMode.Point, importer.filterMode);
        Assert.IsFalse(importer.mipmapEnabled);
        Assert.AreEqual(TextureImporterCompression.Uncompressed,
            importer.textureCompression);
        Assert.AreEqual(720f, importer.spritePixelsPerUnit);
        Assert.AreEqual(Vector2.one * 0.5f, importer.spritePivot);
        Assert.AreEqual(0f, Field(rainbow, "ExperienceBonus"));
        Assert.AreEqual(0f, Field(rainbow, "GoldBonus"));
        Assert.AreEqual(0f, Field(rainbow, "ShotPowerModifierPercent"));
        Assert.IsNull(Static(customizationType, "GetProjectileEffect", Id));
    }

    [Test]
    public void LoadedAndFlyingRainbowArrowUseTheSameWorldScale()
    {
        GameObject bow = new GameObject("RainbowBowParent");
        GameObject flight = new GameObject("RainbowFlightParent");
        GameObject loaded = new GameObject("RainbowLoadedVisual");
        GameObject projectile = new GameObject("RainbowProjectile");
        try
        {
            bow.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
            flight.transform.localScale = new Vector3(1.1f, 0.9f, 1f);
            loaded.transform.SetParent(bow.transform, false);
            loaded.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
            Vector3 expected = loaded.transform.lossyScale;

            MethodInfo transfer = Require("GameController").GetMethod(
                "ApplyLoadedArrowVisualToProjectile",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(transfer);
            transfer.Invoke(null, new object[] {
                loaded, projectile, flight.transform });

            Assert.AreEqual(expected.x, projectile.transform.lossyScale.x, 0.00001f);
            Assert.AreEqual(expected.y, projectile.transform.lossyScale.y, 0.00001f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(bow);
            UnityEngine.Object.DestroyImmediate(flight);
            UnityEngine.Object.DestroyImmediate(loaded);
            UnityEngine.Object.DestroyImmediate(projectile);
        }
    }

    private object Rainbow(object arrow)
    {
        object definition = Static(
            customizationType, "GetSkin", arrow, Id);
        Assert.NotNull(definition);
        return definition;
    }

    private object NewSave(int rank, int fragments)
    {
        object save = Activator.CreateInstance(saveType);
        SetField(save, "playerRank", rank);
        SetField(save, "arrowFragments", fragments);
        SetField(save, "coins", 1234);
        Static(customizationType, "Migrate", save);
        return save;
    }

    private static int FindSkinIndex(IList skins, string id)
    {
        for (int i = 0; i < skins.Count; i++)
            if ((string)Field(skins[i], "Id") == id)
                return i;
        Assert.Fail("Skin absent : " + id);
        return -1;
    }

    private static object Static(Type type, string name, params object[] args)
    {
        MethodInfo method = null;
        foreach (MethodInfo candidate in type.GetMethods(
            BindingFlags.Public | BindingFlags.Static))
            if (candidate.Name == name &&
                candidate.GetParameters().Length == args.Length)
            {
                method = candidate;
                break;
            }
        Assert.NotNull(method, type.Name + "." + name);
        return method.Invoke(null, args);
    }

    private static object Field(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name);
        Assert.NotNull(field, target.GetType().Name + "." + name);
        return field.GetValue(target);
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name);
        Assert.NotNull(field, target.GetType().Name + "." + name);
        field.SetValue(target, value);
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
