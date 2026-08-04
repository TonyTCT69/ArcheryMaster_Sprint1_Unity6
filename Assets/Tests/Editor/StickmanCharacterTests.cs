using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class StickmanCharacterTests
{
    private const int StickmanPoseCount = 12;
    private GameObject host;
    private Component manager;
    private object characterCategory;

    [SetUp]
    public void SetUp()
    {
        Type managerType = RequireType("CollectionManager");
        characterCategory = Enum.Parse(RequireType("CollectionCategory"), "Character");
        host = new GameObject("StickmanCharacterTests");
        manager = host.AddComponent(managerType);
        managerType.GetMethod("Initialize").Invoke(manager, null);
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(host);
    }

    [Test]
    public void DefinitionExistsExactlyOnceAndIsCosmeticCommon()
    {
        IList items = (IList)manager.GetType().GetMethod("GetItems").Invoke(
            manager, new[] { characterCategory });
        int count = 0;
        object stickman = null;
        foreach (object item in items)
        {
            if ((string)Field(item, "StableId") != "character_stickman") continue;
            count++;
            stickman = item;
        }
        Assert.AreEqual(1, count);
        Assert.AreEqual("STICKMAN", Field(stickman, "Name"));
        Assert.AreEqual("Common", Field(stickman, "Rarity").ToString());
        Assert.AreEqual(1, Property(stickman, "RequiredRank"));
        Assert.AreEqual(0, Field(stickman, "CoinCost"));
        Assert.AreEqual(0, Field(stickman, "FutureCharacterBonus"));
        Assert.AreEqual(0, Field(stickman, "ExperienceBonusPerCompletedLevel"));
        Assert.AreEqual(0f, Property(stickman, "ExperiencePercentBonus"));
        Assert.AreEqual(0f, Property(stickman, "GoldPercentBonus"));
    }

    [Test]
    public void ArmoryAvatarAndAllTwelveAnimationPosesExist()
    {
        Assert.IsNotNull(Resources.Load<Texture2D>(
            "Textures/Characters/Roster/Portraits/character_stickman_icon_v2"));
        Assert.IsNotNull(Resources.Load<Texture2D>(
            "Textures/Characters/Roster/Portraits/avatar_stickman_v2"));
        // Keep the Editor test assembly independent from the runtime rig type.
        // The runtime sequence count is validated through its authored assets.
        for (int i = 0; i < StickmanPoseCount; i++)
        {
            Texture2D pose = Resources.Load<Texture2D>(
                "Textures/Characters/Roster/Gameplay/Stickman/stickman_pose_" + i);
            Assert.IsNotNull(pose, "Missing Stickman pose " + i);
            Assert.AreEqual(512, pose.width);
            Assert.AreEqual(512, pose.height);
        }
    }

    [Test]
    public void ArmoryIconAndProfileAvatarUseDistinctReferences()
    {
        object stickman = manager.GetType().GetMethod("GetCharacter")
            .Invoke(manager, new object[] { "character_stickman" });
        Assert.AreEqual(
            "Textures/Characters/Roster/Portraits/character_stickman_icon_v2",
            Field(stickman, "PortraitResourcePath"));
        Assert.AreEqual(
            "Textures/Characters/Roster/Portraits/avatar_stickman_v2",
            Field(stickman, "ProfileAvatarResourcePath"));
    }

    [Test]
    public void UsesGenericPopupAndCentralEquipmentPath()
    {
        Type popup = RequireType("ItemInformationPopup");
        Assert.IsNotNull(popup.GetMethod("Show", new[] {
            RequireType("CollectionCategory"), typeof(int), typeof(UnityEngine.UI.Button) }));
        Assert.IsNotNull(manager.GetType().GetMethod("Equip"));
        Assert.IsNotNull(manager.GetType().GetMethod("GetCharacter"));
    }

    [Test]
    public void RowanWeaponAndFeetAnchorsAreReused()
    {
        object layout = Activator.CreateInstance(RequireType("GameplayLayoutSettings"));
        MethodInfo weapon = layout.GetType().GetMethod("GetWeaponOffset");
        MethodInfo feet = layout.GetType().GetMethod("GetFrontFootLocalAnchor");
        Assert.AreEqual(weapon.Invoke(layout, new object[] { 0 }),
            weapon.Invoke(layout, new object[] { 6 }));
        Assert.AreEqual(feet.Invoke(layout, new object[] { 0 }),
            feet.Invoke(layout, new object[] { 6 }));
        Assert.IsNotNull(layout.GetType().GetMethod("GetWeaponVisualProfile")
            .Invoke(layout, new object[] { 6 }));
    }

    private static object Field(object target, string name) =>
        target.GetType().GetField(name).GetValue(target);
    private static object Property(object target, string name) =>
        target.GetType().GetProperty(name).GetValue(target, null);
    private static Type RequireType(string name)
    {
        Type result = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(result, "Missing runtime type: " + name);
        return result;
    }
}
