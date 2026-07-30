using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class EffectIconGeneratorTests
{
    private const string AssetFolder =
        "Assets/Resources/Textures/Armory/Effects/Icons";

    private static Type GameType(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(type, name + " doit exister dans Assembly-CSharp.");
        return type;
    }

    private static object Field(object instance, string name)
    {
        return instance.GetType()
            .GetField(name, BindingFlags.Instance | BindingFlags.Public)
            .GetValue(instance);
    }

    private static IEnumerable Effects()
    {
        return (IEnumerable)GameType("ProjectileEffectSelection")
            .GetProperty("Effects", BindingFlags.Public | BindingFlags.Static)
            .GetValue(null);
    }

    [Test]
    public void EveryRegisteredEffectHasDistinctValidPixelArtIcon()
    {
        var ids = new HashSet<string>();
        var paths = new HashSet<string>();
        int count = 0;
        foreach (object effect in Effects())
        {
            count++;
            string id = (string)Field(effect, "effectId");
            string icon = (string)Field(effect, "icon");
            Assert.IsTrue(ids.Add(id), "Duplicate id: " + id);
            Assert.IsTrue(paths.Add(icon), "Shared icon: " + icon);
            Texture2D texture = Resources.Load<Texture2D>(icon);
            Assert.IsNotNull(texture, id);
            Assert.AreEqual(96, texture.width);
            Assert.AreEqual(96, texture.height);
            TextureImporter importer = AssetImporter.GetAtPath(
                AssetDatabase.GetAssetPath(texture)) as TextureImporter;
            Assert.IsNotNull(importer);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
            Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(
                TextureImporterCompression.Uncompressed,
                importer.textureCompression);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.IsTrue(importer.alphaIsTransparency);
        }
        Assert.AreEqual(9, count);
    }

    [Test]
    public void EveryIconPngContainsTransparentAndVisiblePixels()
    {
        foreach (object effect in Effects())
        {
            string id = (string)Field(effect, "effectId");
            string path = AssetFolder + "/" + id.ToLowerInvariant() +
                "_icon.png";
            Assert.IsTrue(File.Exists(path), path);
            var texture = new Texture2D(
                2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)));
            bool transparent = false;
            bool visible = false;
            foreach (Color32 pixel in texture.GetPixels32())
            {
                transparent |= pixel.a == 0;
                visible |= pixel.a > 0;
            }
            UnityEngine.Object.DestroyImmediate(texture);
            Assert.IsTrue(
                transparent, id + " has no transparent background");
            Assert.IsTrue(visible, id + " is empty");
        }
    }

    [Test]
    public void PopupAndArmoryUseTheSameStableResourcePath()
    {
        MethodInfo getDefinition = GameType("ProjectileEffectCatalog")
            .GetMethod("Get", BindingFlags.Public | BindingFlags.Static);
        foreach (object effect in Effects())
        {
            string id = (string)Field(effect, "effectId");
            object definition = getDefinition.Invoke(
                null, new object[] { id });
            Assert.IsNotNull(definition, id);
            Assert.AreEqual(
                Field(effect, "icon"),
                Field(definition, "Icon"),
                id);
        }
    }
}
