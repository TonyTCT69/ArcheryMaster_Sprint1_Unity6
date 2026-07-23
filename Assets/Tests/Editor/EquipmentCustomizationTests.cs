using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class EquipmentCustomizationTests
{
    private Type service, saveType, categoryType;

    [SetUp]
    public void SetUp()
    {
        service = Require("EquipmentCustomization");
        saveType = Require("SaveData");
        categoryType = Require("CollectionCategory");
    }

    [Test]
    public void BaseSkinsAreAlwaysMigratedAndSelectedForNewSave()
    {
        object save = NewSave();
        Migrate(save);
        CollectionAssert.Contains(List(save, "unlockedWeaponSkinIds"), "weapon_skin_crossbow_base");
        CollectionAssert.Contains(List(save, "unlockedProjectileSkinIds"), "projectile_skin_bolt_base");
        Assert.AreEqual("weapon_skin_crossbow_base", Field(save, "selectedWeaponSkinId"));
        Assert.AreEqual("projectile_skin_bolt_base", Field(save, "selectedProjectileSkinId"));
    }

    [TestCase(0, "weapon_skin_crossbow_base")]
    [TestCase(1, "weapon_skin_crossbow_royal")]
    [TestCase(2, "weapon_skin_crossbow_phoenix")]
    [TestCase(3, "weapon_skin_crossbow_dragon")]
    public void LegacyCrossbowSelectionMigrates(int legacyId, string expected)
    {
        object save = NewSave();
        Set(save, "selectedBow", legacyId); Set(save, "unlockedBowsMask", 1 << legacyId);
        Migrate(save);
        Assert.AreEqual(expected, Field(save, "selectedWeaponSkinId"));
        CollectionAssert.Contains(List(save, "unlockedWeaponSkinIds"), expected);
    }

    [TestCase(0, "projectile_skin_bolt_base")]
    [TestCase(1, "projectile_skin_bolt_phoenix")]
    [TestCase(2, "projectile_skin_bolt_royal")]
    [TestCase(3, "projectile_skin_bolt_hunting")]
    [TestCase(4, "projectile_skin_bolt_dragon_scale")]
    [TestCase(5, "projectile_skin_bolt_divine")]
    public void LegacyBoltSelectionMigrates(int legacyId, string expected)
    {
        object save = NewSave();
        Set(save, "selectedArrow", legacyId); Set(save, "unlockedArrowsMask", 1 << legacyId);
        Migrate(save);
        Assert.AreEqual(expected, Field(save, "selectedProjectileSkinId"));
    }

    [Test]
    public void TargetHitUsesStableIdAndIncrementsOncePerCall()
    {
        object save = NewSave();
        Method("RegisterTargetHit").Invoke(null, new[] { save, (object)23 });
        Method("RegisterTargetHit").Invoke(null, new[] { save, (object)23 });
        IList counts = List(save, "targetHitCountsById");
        Assert.AreEqual(1, counts.Count);
        Assert.AreEqual("dragon_fruit", Field(counts[0], "targetId"));
        Assert.AreEqual(2, Field(counts[0], "count"));
    }

    [Test]
    public void LockedSkinCannotBeSelected()
    {
        object save = NewSave(); Migrate(save);
        object bow = Enum.Parse(categoryType, "Bow");
        Assert.IsFalse((bool)Method("Select").Invoke(null, new[] { save, bow, (object)"weapon_skin_crossbow_dragon" }));
    }

    [Test]
    public void FamiliesAreExplicitlyCompatible()
    {
        object bow = Method("GetFamily").Invoke(null, new[] { Enum.Parse(categoryType, "Bow") });
        object arrow = Method("GetFamily").Invoke(null, new[] { Enum.Parse(categoryType, "Arrow") });
        Assert.AreEqual("projectile_bolt", Field(bow, "CompatibleFamilyId"));
        Assert.AreEqual("weapon_crossbow", Field(arrow, "CompatibleFamilyId"));
    }

    [TestCase("Bow", "Common,Rare,Legendary,Legendary,Mythic")]
    [TestCase("Arrow", "Common,Rare,Epic,Legendary,Legendary,Mythic,Ancestral")]
    public void ArmorySkinCatalogsUseOfficialRarityOrder(
        string category,
        string expected)
    {
        IList sorted=(IList)Method("GetSortedSkins").Invoke(
            null,new[]{Enum.Parse(categoryType,category)});
        var names=new System.Collections.Generic.List<string>();
        foreach(object skin in sorted)names.Add(Field(skin,"Rarity").ToString());
        Assert.AreEqual(expected,string.Join(",",names));
    }

    [Test]
    public void GenericSkinSortIsStableAndPlacesFutureAndInvalidRarities()
    {
        Type skinType=Require("EquipmentSkinDefinition");
        Type rarityType=Require("CollectionRarity");
        Type listType=typeof(System.Collections.Generic.List<>).MakeGenericType(skinType);
        IList skins=(IList)Activator.CreateInstance(listType);
        skins.Add(Skin("mythic","Mythic",0));
        skins.Add(Skin("common","Common",0));
        skins.Add(Skin("ancestral","Ancestral",0));
        skins.Add(Skin("rare_b","Rare",2));
        skins.Add(Skin("legendary","Legendary",0));
        skins.Add(Skin("epic_future","Epic",0));
        skins.Add(Skin("rare_a","Rare",1));
        object invalid=Activator.CreateInstance(skinType);
        Set(invalid,"Id","invalid");Set(invalid,"Rarity",Enum.ToObject(rarityType,999));Set(invalid,"DisplayOrder",0);
        skins.Add(invalid);
        IList sorted=(IList)Method("SortSkinsForDisplay").Invoke(null,new object[]{skins,"test"});
        var ids=new System.Collections.Generic.List<string>();
        foreach(object skin in sorted)ids.Add((string)Field(skin,"Id"));
        CollectionAssert.AreEqual(
            new[]{"common","rare_a","rare_b","epic_future","legendary","mythic","ancestral","invalid"},
            ids);
    }

    [Test]
    public void ProductionSkinCatalogsPassValidation()
    {
        Assert.IsTrue((bool)Method("ValidateCatalogs").Invoke(null,new object[]{false}));
    }

    private object NewSave() { return Activator.CreateInstance(saveType); }
    private void Migrate(object save) { Method("Migrate").Invoke(null, new[] { save }); }
    private MethodInfo Method(string name) { return service.GetMethod(name, BindingFlags.Public | BindingFlags.Static); }
    private static object Field(object target, string name) { return target.GetType().GetField(name).GetValue(target); }
    private static IList List(object target, string name) { return (IList)Field(target, name); }
    private static void Set(object target, string name, object value) { target.GetType().GetField(name).SetValue(target, value); }
    private object Skin(string id,string rarity,int order)
    {
        object skin=Activator.CreateInstance(Require("EquipmentSkinDefinition"));
        Set(skin,"Id",id);Set(skin,"Rarity",Enum.Parse(Require("CollectionRarity"),rarity));Set(skin,"DisplayOrder",order);
        return skin;
    }
    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        throw new InvalidOperationException("Type missing: " + name);
    }
}
