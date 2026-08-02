using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class IceArrowTests
{
    private const string Id = "arrow_ice_rare";
    private Type customizationType;
    private Type effectCatalogType;
    private Type categoryType;
    private Type inventoryType;
    private Type rewardType;
    private Type powerType;
    private Type achievementType;
    private Type saveType;

    [SetUp]
    public void SetUp()
    {
        customizationType = Require("EquipmentCustomization");
        effectCatalogType = Require("ProjectileEffectCatalog");
        categoryType = Require("CollectionCategory");
        inventoryType = Require("EquipmentFragmentInventory");
        rewardType = Require("EquipmentFragmentRewardService");
        powerType = Require("EquipmentShotPowerModifiers");
        achievementType = Require("AchievementSystem");
        saveType = Require("SaveData");
    }

    [Test]
    public void CatalogDefinitionIsComplete()
    {
        object arrow = Enum.Parse(categoryType, "Arrow");
        IList sorted = (IList)Static(customizationType, "GetSortedSkins", arrow);
        object ice = Static(customizationType, "GetSkin", arrow, Id);
        Assert.NotNull(ice);
        Assert.AreEqual(8, sorted.Count);
        Assert.AreEqual(Id, Field(sorted[2], "Id"));
        Assert.AreEqual("arrow_rare", Field(sorted[1], "Id"));
        Assert.AreEqual("arrow_electric", Field(sorted[3], "Id"));
        Assert.AreEqual("arrow_epic", Field(sorted[4], "Id"));
        Assert.AreEqual("Projectile", Field(ice, "FamilyKind").ToString());
        Assert.AreEqual("Rare", Field(ice, "Rarity").ToString());
        Assert.AreEqual(20, Field(ice, "RequiredRank"));
        Assert.AreEqual(10, Field(ice, "RequiredFragments"));
        Assert.AreEqual(2, Field(ice, "DisplayOrder"));
        Assert.AreEqual(Id, Field(ice, "FragmentEquipmentId"));
        Assert.AreEqual("Flèche de glace", Field(ice, "DisplayName"));
        Assert.AreEqual(6f, Static(powerType,
            "GetArrowPowerModifierPercent", 1));
        Assert.NotNull(Resources.Load<Texture2D>((string)Field(ice, "ResourcePath")));
        Assert.NotNull(Resources.Load<Texture2D>(
            (string)Field(ice, "GameplayResourcePath")));
        Assert.IsNull(ice.GetType().GetField("Effect"));
        object effect = Static(effectCatalogType, "Get", "effect_ice");
        Assert.NotNull(effect);
        Assert.IsNotEmpty((string)Field(effect, "Icon"));
        Assert.IsNotEmpty((string)Field(effect, "TrailPrefabId"));
        Assert.IsNotEmpty((string)Field(effect, "ImpactPrefabId"));
        Assert.IsNotEmpty((string)Field(effect, "Description"));
    }

    [TestCase(1,0,"RankInsufficient")]
    [TestCase(19,10,"RankInsufficient")]
    [TestCase(20,0,"FragmentsInsufficient")]
    [TestCase(20,10,"Unlockable")]
    public void LockedIceArrowAlwaysRemainsInProjectileCatalog(
        int rank, int fragments, string expectedState)
    {
        object save = Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save, rank);
        Static(customizationType, "Migrate", save);
        Static(inventoryType, "AddFragments", save, Id, fragments);
        object arrow = Enum.Parse(categoryType, "Arrow");
        IList sorted = (IList)Static(customizationType, "GetSortedSkins", arrow);
        object ice = Static(customizationType, "GetSkin", arrow, Id);

        Assert.AreEqual(8, sorted.Count);
        Assert.AreEqual(Id, Field(sorted[2], "Id"));
        Assert.AreEqual(expectedState,
            Static(customizationType, "GetState", save, arrow, ice).ToString());
    }

    [TestCase(19,10,false,10)]
    [TestCase(20,9,false,9)]
    [TestCase(20,10,true,0)]
    public void UnlockRequiresRankAndFragments(
        int rank, int fragments, bool expected, int remaining)
    {
        object save = Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save, rank);
        Static(customizationType, "Migrate", save);
        Static(inventoryType, "AddFragments", save, Id, fragments);
        object arrow = Enum.Parse(categoryType, "Arrow");
        Assert.AreEqual(expected,
            Static(customizationType, "TryUnlock", save, arrow, Id));
        Assert.AreEqual(remaining,
            Static(inventoryType, "GetFragments", save, Id));
    }

    [Test]
    public void IceAndHunterFragmentsRemainIndependent()
    {
        object save = Activator.CreateInstance(saveType);
        Static(inventoryType, "AddFragments", save, "arrow_rare", 3);
        Static(inventoryType, "AddFragments", save, Id, 12);
        Static(inventoryType, "AddFragments", save, Id, 5);

        Assert.AreEqual(3,
            Static(inventoryType, "GetFragments", save, "arrow_rare"));
        Assert.AreEqual(17,
            Static(inventoryType, "GetFragments", save, Id));
    }

    [Test]
    public void FailedIceUnlockDoesNotConsumeAnyResource()
    {
        object save = Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save, 19);
        saveType.GetField("coins").SetValue(save, 1234);
        Static(inventoryType, "AddFragments", save, Id, 10);
        object arrow = Enum.Parse(categoryType, "Arrow");

        Assert.IsFalse((bool)Static(
            customizationType, "TryUnlock", save, arrow, Id));
        Assert.AreEqual(10,
            Static(inventoryType, "GetFragments", save, Id));
        Assert.AreEqual(1234, saveType.GetField("coins").GetValue(save));
        CollectionAssert.DoesNotContain(
            (IEnumerable)saveType.GetField("unlockedProjectileSkinIds")
                .GetValue(save), Id);
    }

    [Test]
    public void IceUnlockUpgradeAndReloadUseOnlyCanonicalKeys()
    {
        object save = Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save, 20);
        saveType.GetField("coins").SetValue(save, 1000);
        Static(customizationType, "Migrate", save);
        Static(inventoryType, "AddFragments", save, "arrow_rare", 3);
        Static(inventoryType, "AddFragments", save, Id, 15);
        object arrowCategory = Enum.Parse(categoryType, "Arrow");
        object ice = Static(customizationType, "GetSkin", arrowCategory, Id);

        Assert.IsTrue((bool)Static(
            customizationType, "TryUnlock", save, arrowCategory, Id));
        Assert.AreEqual(5,
            Static(inventoryType, "GetFragments", save, Id));
        Assert.AreEqual(3,
            Static(inventoryType, "GetFragments", save, "arrow_rare"));

        Type upgradeType = Require("EquipmentUpgradeSystem");
        Assert.IsTrue((bool)Static(
            upgradeType, "CanUpgrade", save, arrowCategory, ice));
        Assert.IsTrue((bool)Static(
            upgradeType, "TryUpgrade", save, arrowCategory, ice));
        Assert.AreEqual(2, Static(upgradeType, "GetLevel", save, Id));
        Assert.AreEqual(0,
            Static(inventoryType, "GetFragments", save, Id));
        Assert.AreEqual(900, saveType.GetField("coins").GetValue(save));

        object reloaded = JsonUtility.FromJson(
            JsonUtility.ToJson(save), saveType);
        CollectionAssert.Contains(
            (IEnumerable)saveType.GetField("unlockedProjectileSkinIds")
                .GetValue(reloaded), Id);
        Assert.AreEqual(2,
            Static(upgradeType, "GetLevel", reloaded, Id));
        Assert.AreEqual(0,
            Static(inventoryType, "GetFragments", reloaded, Id));
        Assert.AreEqual(3,
            Static(inventoryType, "GetFragments", reloaded, "arrow_rare"));
        Assert.AreEqual(1,
            Static(upgradeType, "GetLevel", reloaded, "arrow_rare"));
    }

    [Test]
    public void RewardCatalogIncludesIceAndRareChanceIsPositive()
    {
        CollectionAssert.Contains((IEnumerable)Static(
            rewardType, "GetRewardableEquipmentIds"), Id);
        Type rarityType = Require("CollectionRarity");
        object rare = Enum.Parse(rarityType, "Rare");
        Assert.Greater((int)Static(
            rewardType, "GetEffectiveDropChance", rare, 10), 0);
    }

    [Test]
    public void AchievementsHaveRequiredThresholds()
    {
        IEnumerable definitions = (IEnumerable)achievementType
            .GetField("All", BindingFlags.Public | BindingFlags.Static)
            .GetValue(null);
        AssertThreshold(definitions, "ice_arrow_unlock", 1);
        AssertThreshold(definitions, "ice_arrow_hits_10", 10);
        AssertThreshold(definitions, "ice_arrow_hits_100", 100);
    }

    private static void AssertThreshold(IEnumerable definitions,string id,int target)
    {
        foreach(object definition in definitions)
            if((string)Property(definition,"Id")==id)
            {
                Assert.AreEqual(target,Property(definition,"Target"));
                return;
            }
        Assert.Fail("Succès absent : "+id);
    }

    private static object Static(Type type,string name,params object[] args)
    {
        MethodInfo method=null;
        foreach(MethodInfo candidate in type.GetMethods(
            BindingFlags.Public|BindingFlags.Static))
            if(candidate.Name==name &&
                candidate.GetParameters().Length==args.Length)
            {
                method=candidate;
                break;
            }
        Assert.NotNull(method,type.Name+"."+name);
        return method.Invoke(null,args);
    }

    private static object Field(object target,string name)
    {
        FieldInfo field=target.GetType().GetField(name);
        Assert.NotNull(field,target.GetType().Name+"."+name);
        return field.GetValue(target);
    }

    private static object Property(object target,string name)
    {
        PropertyInfo property=target.GetType().GetProperty(name);
        if(property!=null)return property.GetValue(target,null);
        FieldInfo field=target.GetType().GetField(name);
        Assert.NotNull(field,target.GetType().Name+"."+name);
        return field.GetValue(target);
    }

    private static Type Require(string name)
    {
        foreach(Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type=assembly.GetType(name);
            if(type!=null)return type;
        }
        throw new InvalidOperationException("Type missing: "+name);
    }
}
