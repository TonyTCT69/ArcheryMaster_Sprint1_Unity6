using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ElectricArrowTests
{
    private const string Id = "arrow_electric";

    [Test]
    public void DefinitionIsUniqueRareCosmeticAndUsesUniversalFragments()
    {
        Type customization = Require("EquipmentCustomization");
        object category = Enum.Parse(Require("CollectionCategory"), "Arrow");
        IList skins = (IList)customization.GetMethod("GetSortedSkins").Invoke(
            null, new[] { category });
        int matches = 0;
        foreach (object skin in skins)
            if ((string)Field(skin, "Id") == Id) matches++;
        object electric = customization.GetMethod("GetSkin").Invoke(
            null, new[] { category, Id });

        Assert.AreEqual(1, matches);
        Assert.AreEqual("Flèche électrique", Field(electric, "DisplayName"));
        Assert.AreEqual("Rare", Field(electric, "Rarity").ToString());
        Assert.AreEqual(20, Field(electric, "RequiredRank"));
        Assert.AreEqual(20, Field(electric, "RequiredFragments"));
        Assert.AreEqual("arrow_fragment", Field(electric, "FragmentEquipmentId"));
        Assert.AreEqual(0f, Field(electric, "BonusValueAtLevel1"));
        Assert.AreEqual(0f, Field(electric, "BonusValueAtLevel20"));
        Assert.AreEqual("None", Field(electric, "BonusType").ToString());
        Assert.AreEqual("Une flèche spéciale à la conception conductrice, pensée pour un style précis, moderne et électrisant.", Field(electric, "Description"));
        Assert.NotNull(Resources.Load<Texture2D>((string)Field(electric, "ResourcePath")));
        Assert.NotNull(Resources.Load<Texture2D>((string)Field(electric, "GameplayResourcePath")));
    }

    [Test]
    public void UnlockEquipAndJsonReloadAreAtomicAndKeepEffect()
    {
        Type saveType = Require("SaveData");
        Type customization = Require("EquipmentCustomization");
        Type inventory = Require("EquipmentFragmentInventory");
        object category = Enum.Parse(Require("CollectionCategory"), "Arrow");
        object save = Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save, 20);
        saveType.GetField("equippedEffectId").SetValue(save, "effect_fire");
        customization.GetMethod("Migrate").Invoke(null, new[] { save });
        inventory.GetMethod("AddFragments").Invoke(null, new[] { save, "arrow_fragment", (object)20 });

        Assert.IsTrue((bool)customization.GetMethod("TryUnlock").Invoke(
            null, new[] { save, category, Id }));
        Assert.AreEqual(0, inventory.GetMethod("GetFragments").Invoke(
            null, new[] { save, "arrow_fragment" }));
        Assert.AreNotEqual(Id, Field(save, "equippedArrowId"));
        Assert.IsTrue((bool)customization.GetMethod("Select").Invoke(
            null, new[] { save, category, Id }));
        Assert.AreEqual(Id, Field(save, "equippedArrowId"));
        Assert.AreEqual("effect_fire", Field(save, "equippedEffectId"));

        object reload = JsonUtility.FromJson(JsonUtility.ToJson(save), saveType);
        Assert.AreEqual(Id, Field(reload, "equippedArrowId"));
        Assert.AreEqual("effect_fire", Field(reload, "equippedEffectId"));
        CollectionAssert.Contains((IEnumerable)Field(reload,
            "unlockedProjectileSkinIds"), Id);
    }

    private static Type Require(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.NotNull(type, name);
        return type;
    }

    private static object Field(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.Public);
        Assert.NotNull(field, name);
        return field.GetValue(target);
    }
}
