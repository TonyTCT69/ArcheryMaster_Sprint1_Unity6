using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PhoenixCrossbowTests
{
    private GameObject gameManagerObject;
    private GameObject collectionManagerObject;
    private Component gameManager;
    private Component collectionManager;
    private Type categoryType;
    private object bowCategory;

    [SetUp]
    public void SetUp()
    {
        Type gameManagerType = RequireType("GameManager");
        Type collectionManagerType = RequireType("CollectionManager");
        ResetSingleton(gameManagerType);
        ResetSingleton(collectionManagerType);

        categoryType = RequireType("CollectionCategory");
        bowCategory = Enum.Parse(categoryType, "Bow");
        gameManagerObject = new GameObject("GameManager_Test");
        gameManager = gameManagerObject.AddComponent(gameManagerType);
        collectionManagerObject = new GameObject("CollectionManager_Test");
        collectionManager = collectionManagerObject.AddComponent(collectionManagerType);
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(collectionManagerObject);
        UnityEngine.Object.DestroyImmediate(gameManagerObject);
        ResetSingleton(RequireType("CollectionManager"));
        ResetSingleton(RequireType("GameManager"));
    }

    [Test]
    public void ExistingCrossbowId_HasPhoenixMythicDataAndSeventyPixelOffset()
    {
        object item = GetItem(2);

        Assert.AreEqual(2, Field(item, "Id"));
        Assert.AreEqual("ARBALÈTE DU PHÉNIX", Field(item, "Name"));
        Assert.AreEqual("Mythic", Field(item, "Rarity").ToString());
        Assert.AreEqual(80, Property(item, "RequiredRank"));
        Assert.AreEqual(70f, Field(item, "GameplayHorizontalOffsetPixels"));
        Assert.AreEqual(true, Field(item, "RequiresCurrentRank"));
    }

    [TestCase(79, false)]
    [TestCase(80, true)]
    [TestCase(100, true)]
    public void PhoenixAvailability_FollowsMythicRank(int rank, bool expected)
    {
        SetSave(rank, 0, 1);

        Assert.AreEqual(expected, InvokeCollection("IsUnlocked", bowCategory, 2));
    }

    [Test]
    public void DirectEquip_IsRejectedBelowRankEighty()
    {
        object save = SetSave(79, 0, 1 | (1 << 2));

        Assert.AreEqual(false, InvokeCollection("Equip", bowCategory, 2));
        Assert.AreEqual(0, Field(save, "selectedBow"));
    }

    [Test]
    public void LegacyEquippedPhoenix_BelowRankFallsBackWithoutRemovingOwnership()
    {
        object save = SetSave(79, 2, 1 | (1 << 2));
        InvokePrivate(collectionManager, "EnsureDefaultItems");

        Assert.AreEqual(0, Field(save, "selectedBow"));
        Assert.AreNotEqual(0, (int)Field(save, "unlockedBowsMask") & (1 << 2));
    }

    [Test]
    public void SeventyPixels_UsesOrthographicCameraConversion()
    {
        GameObject cameraObject = new GameObject("Camera_Test");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.targetTexture = new RenderTexture(1000, 500, 0);

        MethodInfo conversion = RequireType("GameController").GetMethod(
            "GetHorizontalWorldOffset", BindingFlags.Public | BindingFlags.Static);
        float result = (float)conversion.Invoke(null, new object[] { camera, 70f });
        Assert.AreEqual(1.4f, result, 0.0001f);

        UnityEngine.Object.DestroyImmediate(camera.targetTexture);
        UnityEngine.Object.DestroyImmediate(cameraObject);
    }

    private object GetItem(int id)
    {
        return InvokeCollection("GetItem", bowCategory, id);
    }

    private object SetSave(int rank, int selectedBow, int unlockedBowsMask)
    {
        object save = Activator.CreateInstance(RequireType("SaveData"));
        SetField(save, "playerRank", rank);
        SetField(save, "selectedBow", selectedBow);
        SetField(save, "unlockedBowsMask", unlockedBowsMask);
        gameManager.GetType().GetMethod("ReplaceSharedSave").Invoke(
            gameManager, new[] { save, (object)false });
        collectionManager.GetType().GetMethod("ReloadSave").Invoke(collectionManager, null);
        return save;
    }

    private object InvokeCollection(string method, params object[] arguments)
    {
        return collectionManager.GetType().GetMethod(method).Invoke(collectionManager, arguments);
    }

    private static void InvokePrivate(object target, string methodName)
    {
        target.GetType().GetMethod(
            methodName, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private static object Property(object target, string name)
    {
        return target.GetType().GetProperty(name).GetValue(target, null);
    }

    private static void SetField(object target, string name, object value)
    {
        target.GetType().GetField(name).SetValue(target, value);
    }

    private static void ResetSingleton(Type type)
    {
        PropertyInfo property = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
        property.GetSetMethod(true).Invoke(null, new object[] { null });
    }

    private static Type RequireType(string name)
    {
        Type result = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(result, "Missing runtime type: " + name);
        return result;
    }
}
