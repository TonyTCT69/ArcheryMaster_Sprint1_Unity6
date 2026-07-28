using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class EquipmentRankAccessTests
{
    private Type accessType;
    private Type rarityType;
    private Type saveType;
    private Type familiesType;

    [SetUp]
    public void SetUp()
    {
        accessType = RuntimeType("EquipmentRankAccess");
        rarityType = RuntimeType("CollectionRarity");
        saveType = RuntimeType("SaveData");
        familiesType = RuntimeType("EvolvingEquipmentFamilies");
    }

    [TestCase(1, 0, true)]
    [TestCase(19, 1, false)]
    [TestCase(20, 1, true)]
    [TestCase(39, 2, false)]
    [TestCase(40, 2, true)]
    [TestCase(59, 3, false)]
    [TestCase(60, 3, true)]
    [TestCase(79, 4, false)]
    [TestCase(80, 4, true)]
    [TestCase(99, 5, false)]
    [TestCase(100, 5, true)]
    public void CanUseEquipment_EnforcesRarityRank(
        int playerRank, int rarity, bool expected)
    {
        object save = NewSave(playerRank);
        object rarityValue = Enum.ToObject(rarityType, rarity);
        MethodInfo method = accessType.GetMethod(
            "CanUseEquipment",
            new[] { saveType, rarityType, typeof(int) });

        Assert.AreEqual(expected, method.Invoke(
            null, new[] { save, rarityValue, (object)0 }));
    }

    [Test]
    public void Sanitize_LockedLegacySelectionsFallBackWithoutDeletingOwnership()
    {
        object save = NewSave(59);
        AddToList(save, "unlockedBowIds", "bow_legendary");
        AddToList(save, "unlockedArrowIds", "arrow_legendary");
        Set(save, "selectedWeaponId", "weapon_bow");
        Set(save, "selectedProjectileId", "projectile_arrow");
        Set(save, "selectedBowId", "bow_legendary");
        Set(save, "selectedArrowId", "arrow_legendary");

        familiesType.GetMethod("Sanitize").Invoke(null, new[] { save });

        Assert.AreEqual("bow_common", Get(save, "selectedBowId"));
        Assert.AreEqual("arrow_common", Get(save, "selectedArrowId"));
        CollectionAssert.Contains((IList)Get(save, "unlockedBowIds"), "bow_legendary");
        CollectionAssert.Contains((IList)Get(save, "unlockedArrowIds"), "arrow_legendary");
    }

    [Test]
    public void EquipTier_CannotUseOwnedTierBeforeRequiredRank()
    {
        object save = NewSave(79);
        AddToList(save, "unlockedBowIds", "bow_mythic");
        MethodInfo equip = familiesType.GetMethod("EquipTier");

        Assert.IsFalse((bool)equip.Invoke(null, new[] { save, "bow_mythic" }));

        Set(save, "playerRank", 80);

        Assert.IsTrue((bool)equip.Invoke(null, new[] { save, "bow_mythic" }));
        Assert.AreEqual("bow_mythic", Get(save, "selectedBowId"));
    }

    private object NewSave(int rank)
    {
        object save = Activator.CreateInstance(saveType);
        Set(save, "playerRank", rank);
        return save;
    }

    private static Type RuntimeType(string name)
    {
        return Type.GetType(name + ", Assembly-CSharp", true);
    }

    private static void AddToList(object target, string field, string value)
    {
        IList list = (IList)Get(target, field);
        if (!list.Contains(value))
            list.Add(value);
    }

    private static object Get(object target, string field)
    {
        return target.GetType().GetField(field).GetValue(target);
    }

    private static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field).SetValue(target, value);
    }
}
