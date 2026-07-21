using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PhoenixCrossbowTests
{
    private GameObject gameManagerObject;
    private GameObject collectionManagerObject;
    private GameManager gameManager;
    private CollectionManager collectionManager;

    [SetUp]
    public void SetUp()
    {
        ResetSingleton(typeof(GameManager));
        ResetSingleton(typeof(CollectionManager));

        gameManagerObject = new GameObject("GameManager_Test");
        gameManager = gameManagerObject.AddComponent<GameManager>();
        collectionManagerObject = new GameObject("CollectionManager_Test");
        collectionManager = collectionManagerObject.AddComponent<CollectionManager>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(collectionManagerObject);
        Object.DestroyImmediate(gameManagerObject);
        ResetSingleton(typeof(CollectionManager));
        ResetSingleton(typeof(GameManager));
    }

    [Test]
    public void ExistingCrossbowId_HasPhoenixMythicDataAndTwentyPixelOffset()
    {
        CollectionItemData item = collectionManager.GetItem(CollectionCategory.Bow, 2);

        Assert.That(item.Id, Is.EqualTo(2));
        Assert.That(item.Name, Is.EqualTo("ARBALÈTE DU PHÉNIX"));
        Assert.That(item.Rarity, Is.EqualTo(CollectionRarity.Mythic));
        Assert.That(item.RequiredRank, Is.EqualTo(80));
        Assert.That(item.GameplayHorizontalOffsetPixels, Is.EqualTo(20f));
        Assert.That(item.RequiresCurrentRank, Is.True);
    }

    [TestCase(79, false)]
    [TestCase(80, true)]
    [TestCase(100, true)]
    public void PhoenixAvailability_FollowsMythicRank(int rank, bool expected)
    {
        SetSave(rank, selectedBow: 0, unlockedBowsMask: 1);

        Assert.That(collectionManager.IsUnlocked(CollectionCategory.Bow, 2), Is.EqualTo(expected));
    }

    [Test]
    public void DirectEquip_IsRejectedBelowRankEighty()
    {
        SetSave(79, selectedBow: 0, unlockedBowsMask: 1 | (1 << 2));

        Assert.That(collectionManager.Equip(CollectionCategory.Bow, 2), Is.False);
        Assert.That(gameManager.Save.selectedBow, Is.EqualTo(0));
    }

    [Test]
    public void LegacyEquippedPhoenix_BelowRankFallsBackWithoutRemovingOwnership()
    {
        SetSave(79, selectedBow: 2, unlockedBowsMask: 1 | (1 << 2));
        InvokePrivate(collectionManager, "EnsureDefaultItems");

        Assert.That(gameManager.Save.selectedBow, Is.EqualTo(0));
        Assert.That(gameManager.Save.unlockedBowsMask & (1 << 2), Is.Not.Zero);
    }

    [Test]
    public void TwentyPixels_UsesOrthographicCameraConversion()
    {
        GameObject cameraObject = new GameObject("Camera_Test");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.targetTexture = new RenderTexture(1000, 500, 0);

        Assert.That(GameController.GetHorizontalWorldOffset(camera, 20f), Is.EqualTo(0.4f).Within(0.0001f));

        Object.DestroyImmediate(camera.targetTexture);
        Object.DestroyImmediate(cameraObject);
    }

    private void SetSave(int rank, int selectedBow, int unlockedBowsMask)
    {
        SaveData save = new SaveData
        {
            playerRank = rank,
            selectedBow = selectedBow,
            unlockedBowsMask = unlockedBowsMask
        };
        gameManager.ReplaceSharedSave(save, false);
        collectionManager.ReloadSave();
    }

    private static void InvokePrivate(object target, string methodName)
    {
        target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }

    private static void ResetSingleton(System.Type type)
    {
        PropertyInfo property = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
        property.GetSetMethod(true).Invoke(null, new object[] { null });
    }
}
