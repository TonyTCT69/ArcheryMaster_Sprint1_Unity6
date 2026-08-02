using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ArrowLaunchVisualScaleTests
{
    [TestCase("arrow_common")]
    [TestCase("arrow_rare")]
    [TestCase("arrow_ice_rare")]
    [TestCase("arrow_electric")]
    [TestCase("arrow_epic")]
    [TestCase("arrow_legendary")]
    [TestCase("arrow_mythic")]
    [TestCase("arrow_ancestral")]
    public void EveryRegisteredArrowUsesTheSameWorldScaleTransfer(string arrowId)
    {
        GameObject bowParent = new GameObject("BowParent_" + arrowId);
        GameObject flightParent = new GameObject("FlightParent_" + arrowId);
        GameObject loadedVisual = new GameObject("LoadedArrowVisual_" + arrowId);
        GameObject projectile = new GameObject("LoadedArrow_" + arrowId);

        try
        {
            bowParent.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
            flightParent.transform.localScale = new Vector3(1.1f, 0.9f, 1f);
            loadedVisual.transform.SetParent(bowParent.transform, false);
            loadedVisual.transform.localScale = new Vector3(0.58f, 0.58f, 1f);

            Vector3 expectedWorldScale = loadedVisual.transform.lossyScale;
            InvokeTransfer(loadedVisual, projectile, flightParent.transform);

            AssertVector(expectedWorldScale, projectile.transform.lossyScale);
            Assert.AreEqual(0, projectile.transform.childCount,
                "The loaded preview must not become a second flight visual.");
        }
        finally
        {
            Object.DestroyImmediate(bowParent);
            Object.DestroyImmediate(flightParent);
        }
    }

    [Test]
    public void LoadedVisualAndProjectileKeepIdenticalWorldScaleAfterReparent()
    {
        GameObject bowParent = new GameObject("BowParent");
        GameObject flightParent = new GameObject("FlightParent");
        GameObject loadedVisual = new GameObject("LoadedArrowVisual");
        GameObject projectile = new GameObject("LoadedArrow");

        try
        {
            bowParent.transform.localScale = new Vector3(0.42f, 0.63f, 1f);
            flightParent.transform.localScale = new Vector3(1.25f, 0.8f, 1f);
            loadedVisual.transform.SetParent(bowParent.transform, false);
            projectile.transform.SetParent(bowParent.transform, false);
            loadedVisual.transform.localScale = new Vector3(0.58f, 0.44f, 1f);
            projectile.transform.localScale = loadedVisual.transform.localScale;

            Vector3 expectedWorldScale = loadedVisual.transform.lossyScale;
            InvokeTransfer(loadedVisual, projectile, flightParent.transform);

            AssertVector(expectedWorldScale, projectile.transform.lossyScale);
        }
        finally
        {
            Object.DestroyImmediate(bowParent);
            Object.DestroyImmediate(flightParent);
        }
    }

    [Test]
    public void LoadedRendererSettingsAreTheProjectileSourceOfTruth()
    {
        GameObject loadedVisual = new GameObject("LoadedArrowVisual");
        GameObject projectile = new GameObject("LoadedArrow");
        Texture2D texture = new Texture2D(32, 8);
        Sprite sprite = Sprite.Create(
            texture, new Rect(0f, 0f, 32f, 8f), new Vector2(0.08f, 0.5f), 100f);

        try
        {
            SpriteRenderer source = loadedVisual.AddComponent<SpriteRenderer>();
            source.sprite = sprite;
            source.drawMode = SpriteDrawMode.Sliced;
            source.size = new Vector2(2.4f, 0.35f);
            source.flipX = true;
            SpriteRenderer target = projectile.AddComponent<SpriteRenderer>();

            InvokeTransfer(loadedVisual, projectile, null);

            Assert.AreSame(source.sprite, target.sprite);
            Assert.AreEqual(source.drawMode, target.drawMode);
            Assert.AreEqual(source.size, target.size);
            Assert.AreEqual(source.flipX, target.flipX);
            Assert.IsFalse(source.enabled,
                "The loaded preview must be hidden on the release frame.");
            Assert.IsTrue(target.enabled,
                "The physical projectile remains the sole visible renderer.");
        }
        finally
        {
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(loadedVisual);
            Object.DestroyImmediate(projectile);
        }
    }

    [Test]
    public void ZeroParentAxisNeverProducesAnInvalidScale()
    {
        GameObject source = new GameObject("LoadedArrowVisual");
        GameObject projectile = new GameObject("LoadedArrow");
        GameObject parent = new GameObject("ZeroScaleParent");

        try
        {
            source.transform.localScale = new Vector3(0.5f, 0.6f, 1f);
            parent.transform.localScale = new Vector3(0f, 2f, 1f);
            InvokeTransfer(source, projectile, parent.transform);

            Vector3 scale = projectile.transform.localScale;
            Assert.IsFalse(float.IsNaN(scale.x) || float.IsInfinity(scale.x));
            Assert.IsFalse(float.IsNaN(scale.y) || float.IsInfinity(scale.y));
            Assert.IsFalse(float.IsNaN(scale.z) || float.IsInfinity(scale.z));
        }
        finally
        {
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(parent);
        }
    }

    private static void InvokeTransfer(
        GameObject source, GameObject projectile, Transform parent)
    {
        MethodInfo method = Require("GameController").GetMethod(
            "ApplyLoadedArrowVisualToProjectile",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);
        method.Invoke(null, new object[] { source, projectile, parent });
    }

    private static System.Type Require(string typeName)
    {
        foreach (Assembly assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            System.Type type = assembly.GetType(typeName);
            if (type != null)
                return type;
        }

        Assert.Fail("Type introuvable : " + typeName);
        return null;
    }

    private static void AssertVector(Vector3 expected, Vector3 actual)
    {
        Assert.AreEqual(expected.x, actual.x, 0.00001f);
        Assert.AreEqual(expected.y, actual.y, 0.00001f);
        Assert.AreEqual(expected.z, actual.z, 0.00001f);
    }
}
