using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class RainbowBowTests
{
    private Type customization;
    private Type category;
    private object bowCategory;
    private object rainbow;

    [SetUp]
    public void SetUp()
    {
        customization = Require("EquipmentCustomization");
        category = Require("CollectionCategory");
        bowCategory = Enum.Parse(category, "Bow");
        rainbow = customization.GetMethod("GetSkin").Invoke(
            null, new[] { bowCategory, (object)"bow_rainbow" });
    }

    [Test] public void Test1_DefinitionIsIndependentAndEpic()
    {
        Assert.NotNull(rainbow);
        Assert.AreEqual("bow_rainbow", Field(rainbow, "Id"));
        Assert.AreEqual("Epic", Field(rainbow, "Rarity").ToString());
        Assert.AreEqual(40, Field(rainbow, "RequiredRank"));
    }

    [Test] public void Test2_ArmoryNameAndOrderAreCorrect()
    {
        Assert.AreEqual("Arc-en-ciel", Field(rainbow, "DisplayName"));
        IList sorted = (IList)customization.GetMethod("GetSortedSkins")
            .Invoke(null, new[] { bowCategory });
        int royal = IndexOf(sorted, "bow_epic");
        int rainbowIndex = IndexOf(sorted, "bow_rainbow");
        int legendary = IndexOf(sorted, "bow_legendary");
        Assert.That(rainbowIndex, Is.GreaterThan(royal).And.LessThan(legendary));
    }

    [TestCase(1, 1f)]
    [TestCase(5, 1.8421053f)]
    [TestCase(10, 2.8947368f)]
    [TestCase(15, 3.9473684f)]
    [TestCase(20, 5f)]
    public void Tests6To8_LinearBonusIsExact(int level, float expected)
    {
        float actual = (float)Require("EquipmentBonusProvider")
            .GetMethod("GetBonusValue").Invoke(null, new[] { rainbow, (object)level });
        Assert.AreEqual(expected, actual, 0.0001f);
    }

    [Test] public void Tests9And10_BonusIsAdditiveAndEquippedOnly()
    {
        object save = Activator.CreateInstance(Require("SaveData"));
        Field(save, "playerRank", 40);
        ((IList)Field(save, "unlockedWeaponSkinIds")).Add("bow_rainbow");
        Field(save, "equippedBowId", "bow_rainbow");
        Field(save, "singleEquippedBowMigrationVersion", 1);
        float final = (float)Require("EquipmentBonusProvider")
            .GetMethod("GetFinalBonusRewardChancePercent")
            .Invoke(null, new[] { (object)10f, save });
        Assert.AreEqual(11f, final, 0.0001f);
        Field(save, "equippedBowId", "bow_common");
        final = (float)Require("EquipmentBonusProvider")
            .GetMethod("GetFinalBonusRewardChancePercent")
            .Invoke(null, new[] { (object)10f, save });
        Assert.AreEqual(10f, final, 0.0001f);
    }

    [Test] public void Tests11And15_ExistingSingleRunGuardRemainsTheAuthority()
    {
        string source = System.IO.File.ReadAllText(
            "Assets/Scripts/Core/EquipmentFragmentProgression.cs");
        StringAssert.Contains("lastFragmentRewardRunNumber == runNumber", source);
        StringAssert.DoesNotContain("bow_rainbow\")", source);
    }

    [Test] public void Test12_PopupDataAndDescriptionAreComplete()
    {
        StringAssert.Contains("spécial", (string)Field(rainbow, "Description"));
        Assert.AreEqual("BonusRewardChance", Field(rainbow, "BonusType").ToString());
        Assert.AreEqual("bow_fragment", Field(rainbow, "FragmentEquipmentId"));
        Assert.Greater((int)Field(rainbow, "RequiredFragments"), 0);
        Assert.Greater((int)Field(rainbow, "CoinCost"), 0);
    }

    [Test] public void Tests13And14_UsesGenericLevelAndStableSaveKey()
    {
        Assert.AreEqual(20, (int)Require("EquipmentUpgradeSystem")
            .GetField("MaximumLevel").GetRawConstantValue());
        StringAssert.Contains("bow_rainbow", (string)Field(rainbow, "Id"));
    }

    [Test] public void Tests3To5And16_VisualUsesCommonBowNormalization()
    {
        Assert.AreEqual("Textures/Equipment/Bows/bow_rainbow",
            Field(rainbow, "GameplayResourcePath"));
        string meta = System.IO.File.ReadAllText(
            "Assets/Resources/Textures/Equipment/Bows/bow_rainbow.png.meta");
        StringAssert.Contains("spritePixelsToUnits: 100", meta);
        StringAssert.Contains("spritePivot: {x: 0.5, y: 0.5}", meta);
        StringAssert.Contains("filterMode: 0", meta);
    }

    private static int IndexOf(IList list, string id)
    {
        for (int i = 0; i < list.Count; i++)
            if ((string)Field(list[i], "Id") == id) return i;
        return -1;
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
