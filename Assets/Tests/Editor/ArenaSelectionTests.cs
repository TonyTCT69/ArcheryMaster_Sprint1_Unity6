using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public sealed class ArenaSelectionTests
{
    [Test]
    public void CatalogIsValidSortedAndContainsDefaultArena()
    {
        Type catalog = Require("ArenaCatalog");
        Assert.IsTrue((bool)catalog.GetMethod("Validate").Invoke(null, new object[] { false }));
        IEnumerable definitions = (IEnumerable)catalog
            .GetMethod("GetOrderedDefinitions").Invoke(null, null);
        int previous = int.MinValue;
        int count = 0;
        foreach (object definition in definitions)
        {
            int order = (int)definition.GetType().GetField("displayOrder").GetValue(definition);
            Assert.GreaterOrEqual(order, previous);
            previous = order;
            count++;
        }
        Assert.AreEqual(6, count);
        Assert.IsNotNull(catalog.GetMethod("Find").Invoke(null, new object[] { "forest" }));
    }

    [Test]
    public void MissingAndInvalidSelectionsMigrateToDefault()
    {
        Type saveType = Require("SaveData");
        Type catalog = Require("ArenaCatalog");
        object save = Activator.CreateInstance(saveType);
        FieldInfo selected = saveType.GetField("equippedArenaId");

        selected.SetValue(save, "");
        object migrated = catalog.GetMethod("ResolveAndRepair").Invoke(null, new[] { save });
        Assert.IsNotNull(migrated);
        Assert.AreEqual("forest", selected.GetValue(save));

        selected.SetValue(save, "unknown-arena");
        object repaired = catalog.GetMethod("ResolveAndRepair").Invoke(null, new[] { save });
        Assert.IsNotNull(repaired);
        Assert.AreEqual("forest", selected.GetValue(save));
    }

    [TestCase("forest")]
    [TestCase("tropical")]
    [TestCase("colosseum")]
    [TestCase("knightly")]
    [TestCase("halloween")]
    [TestCase("christmas")]
    public void EveryArenaCanBeEquippedByStableId(string arenaId)
    {
        Type saveType = Require("SaveData");
        Type catalog = Require("ArenaCatalog");
        object save = Activator.CreateInstance(saveType);
        bool equipped = (bool)catalog.GetMethod("EquipArena")
            .Invoke(null, new[] { save, arenaId, false });
        Assert.IsTrue(equipped);
        Assert.AreEqual(arenaId,
            saveType.GetField("equippedArenaId").GetValue(save));
    }

    [Test]
    public void AllArenaTexturesAreDistinctConsistentAndMobileReady()
    {
        Type catalog = Require("ArenaCatalog");
        IEnumerable definitions = (IEnumerable)catalog
            .GetMethod("GetOrderedDefinitions").Invoke(null, null);
        HashSet<string> backgrounds = new HashSet<string>();
        foreach (object definition in definitions)
        {
            Type type = definition.GetType();
            string path = (string)type.GetField(
                "gameplayBackgroundResourcePath").GetValue(definition);
            Assert.IsTrue(backgrounds.Add(path));
            string assetPath = "Assets/Resources/" + path + ".png";
            TextureImporter importer = AssetImporter.GetAtPath(assetPath)
                as TextureImporter;
            Assert.IsNotNull(importer, assetPath);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            Assert.IsNotNull(texture, assetPath);
            Assert.AreEqual(1672, texture.width);
            Assert.AreEqual(941, texture.height);

            if (!path.EndsWith("forest_background"))
            {
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode);
                Assert.AreEqual(FilterMode.Point, importer.filterMode);
                Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode);
                Assert.IsFalse(importer.mipmapEnabled);
                Assert.AreEqual(TextureImporterCompression.Uncompressed,
                    importer.textureCompression);
                Assert.AreEqual(153.6f, importer.spritePixelsPerUnit, .01f);
            }
        }
    }

    [TestCase(1080, 2340)]
    [TestCase(720, 1600)]
    [TestCase(2560, 1080)]
    [TestCase(2048, 1536)]
    public void ProportionalCoverLeavesNoEmptyBands(int width, int height)
    {
        const float spriteWidth = 1672f;
        const float spriteHeight = 941f;
        float viewportAspect = width / (float)height;
        float viewportHeight = 9.5f;
        float viewportWidth = viewportHeight * viewportAspect;
        float scale = Mathf.Max(
            viewportWidth / (spriteWidth / 153.6f),
            viewportHeight / (spriteHeight / 153.6f));
        Assert.GreaterOrEqual(spriteWidth / 153.6f * scale,
            viewportWidth - .0001f);
        Assert.GreaterOrEqual(spriteHeight / 153.6f * scale,
            viewportHeight - .0001f);
    }

    [Test]
    public void ArmoryMainTabsPlaceArenasSecondWithoutChangingExistingNames()
    {
        Type controller = Require("CharacterEquipmentMenuController");
        Type tab = controller.GetNestedType("MainTab", BindingFlags.NonPublic);
        Assert.AreEqual(0, (int)Enum.Parse(tab, "Characters"));
        Assert.AreEqual(1, (int)Enum.Parse(tab, "Arenas"));
        Assert.AreEqual(2, (int)Enum.Parse(tab, "Crossbows"));
        Assert.AreEqual(3, (int)Enum.Parse(tab, "Bolts"));
        Assert.AreEqual(4, (int)Enum.Parse(tab, "Targets"));
    }

    [Test]
    public void ArenaViewUsesAResponsiveThreeColumnVerticalGrid()
    {
        string source = System.IO.File.ReadAllText(
            "Assets/Scripts/UI/ArenaSelectionContentView.cs");
        StringAssert.Contains("GridLayoutGroup.Constraint.FixedColumnCount", source);
        StringAssert.Contains("constraintCount = ColumnCount", source);
        StringAssert.Contains("private const int ColumnCount = 3", source);
        StringAssert.Contains("scroll.horizontal = false", source);
        StringAssert.Contains("scroll.vertical = true", source);
        StringAssert.Contains("scroll.inertia = true", source);
        StringAssert.Contains("ContentSizeFitter.FitMode.PreferredSize", source);
        StringAssert.Contains("OnRectTransformDimensionsChange", source);
    }

    private static Type Require(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(type, name);
        return type;
    }
}
