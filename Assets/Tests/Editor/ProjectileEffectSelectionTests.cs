using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ProjectileEffectSelectionTests
{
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

    [Test]
    public void ArrowAndEffectSelectionsRemainIndependent()
    {
        Type saveType = GameType("SaveData");
        Type categoryType = GameType("CollectionCategory");
        Type customizationType = GameType("EquipmentCustomization");
        Type effectSelectionType = GameType("ProjectileEffectSelection");
        object save = Activator.CreateInstance(saveType);

        ((IList)Field(save, "unlockedProjectileSkinIds")).Add("arrow_common");
        ((IList)Field(save, "unlockedProjectileSkinIds")).Add("arrow_epic");
        ((IList)Field(save, "unlockedEffectIds")).Add("effect_ice");
        ((IList)Field(save, "unlockedEffectIds")).Add("effect_fire");
        saveType.GetField("playerRank").SetValue(save, 100);
        saveType.GetMethod("SanitizeForV4").Invoke(save, null);

        object arrowCategory = Enum.Parse(categoryType, "Arrow");
        MethodInfo selectArrow = customizationType.GetMethod(
            "Select", BindingFlags.Public | BindingFlags.Static);
        MethodInfo equipEffect = effectSelectionType.GetMethod(
            "Equip", BindingFlags.Public | BindingFlags.Static);

        Assert.IsTrue((bool)selectArrow.Invoke(
            null, new[] { save, arrowCategory, "arrow_common" }));
        Assert.IsTrue((bool)equipEffect.Invoke(
            null, new[] { save, "effect_ice" }));
        Assert.AreEqual("arrow_common", Field(save, "equippedArrowId"));
        Assert.AreEqual("effect_ice", Field(save, "equippedEffectId"));

        Assert.IsTrue((bool)selectArrow.Invoke(
            null, new[] { save, arrowCategory, "arrow_epic" }));
        Assert.AreEqual("arrow_epic", Field(save, "equippedArrowId"));
        Assert.AreEqual("effect_ice", Field(save, "equippedEffectId"));

        Assert.IsTrue((bool)equipEffect.Invoke(
            null, new[] { save, "effect_fire" }));
        Assert.AreEqual("arrow_epic", Field(save, "equippedArrowId"));
        Assert.AreEqual("effect_fire", Field(save, "equippedEffectId"));

        object reloaded = GameType("SaveSystem").GetMethod(
            "Load", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, null);
        Assert.AreEqual("arrow_epic", Field(reloaded, "equippedArrowId"));
        Assert.AreEqual("effect_fire", Field(reloaded, "equippedEffectId"));
    }

    [Test]
    public void NoneEffectIsAlwaysAvailableAndDefault()
    {
        Type saveType = GameType("SaveData");
        Type effectSelectionType = GameType("ProjectileEffectSelection");
        object save = Activator.CreateInstance(saveType);

        effectSelectionType.GetMethod(
            "Sanitize", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new[] { save });
        object none = effectSelectionType.GetMethod(
            "Get", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { "effect_none" });

        Assert.AreEqual("effect_none", Field(save, "equippedEffectId"));
        Assert.IsTrue((bool)Field(none, "unlockedByDefault"));
        Assert.AreEqual(0, Field(none, "unlockFragmentCost"));
        Assert.AreEqual("Common", Field(none, "rarity").ToString());
    }

    [TestCase("effect_none", "Common", 0, 0, true)]
    [TestCase("effect_hunt", "Common", 0, 10, false)]
    [TestCase("effect_ice", "Rare", 20, 20, false)]
    [TestCase("effect_fire", "Rare", 20, 20, false)]
    [TestCase("effect_lightning", "Rare", 20, 20, false)]
    [TestCase("effect_royal", "Epic", 40, 30, false)]
    [TestCase("effect_dragon", "Legendary", 60, 35, false)]
    [TestCase("effect_phoenix", "Mythic", 80, 40, false)]
    [TestCase("effect_divine", "Ancestral", 100, 50, false)]
    public void EffectUnlockDefinitionMatchesRequiredTable(
        string id, string rarity, int rank, int cost, bool defaultUnlocked)
    {
        object effect = GameType("ProjectileEffectSelection").GetMethod(
            "Get", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { id });

        Assert.IsNotNull(effect);
        Assert.AreEqual(rarity, Field(effect, "rarity").ToString());
        Assert.AreEqual(rank, effect.GetType().GetProperty(
            "requiredRank").GetValue(effect));
        Assert.AreEqual(cost, Field(effect, "unlockFragmentCost"));
        Assert.AreEqual(defaultUnlocked, Field(effect, "unlockedByDefault"));
    }

    [Test]
    public void UnlockIsAtomicPersistentAndDoesNotTouchArrowState()
    {
        Type saveType = GameType("SaveData");
        Type selectionType = GameType("ProjectileEffectSelection");
        object save = Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save, 100);
        saveType.GetField("effectFragments").SetValue(save, 100);
        saveType.GetField("equippedArrowId").SetValue(save, "arrow_common");

        MethodInfo unlock = selectionType.GetMethod(
            "Unlock", BindingFlags.Public | BindingFlags.Static);
        Assert.AreEqual("Success",
            unlock.Invoke(null, new[] { save, "effect_dragon" }).ToString());
        Assert.AreEqual(65, Field(save, "effectFragments"));
        Assert.AreEqual("arrow_common", Field(save, "equippedArrowId"));

        Assert.AreEqual("AlreadyUnlocked",
            unlock.Invoke(null, new[] { save, "effect_dragon" }).ToString());
        Assert.AreEqual(65, Field(save, "effectFragments"));

        object reloaded = GameType("SaveSystem").GetMethod(
            "Load", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, null);
        Assert.IsTrue((bool)selectionType.GetMethod(
            "IsUnlocked", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new[] { reloaded, "effect_dragon" }));
        Assert.AreEqual("arrow_common", Field(reloaded, "equippedArrowId"));
    }

    [TestCase("arrow_common", "effect_ice", true, true)]
    [TestCase("arrow_common", "effect_lightning", true, true)]
    [TestCase("arrow_ice_rare", "effect_none", false, false)]
    [TestCase("arrow_ice_rare", "effect_fire", true, true)]
    [TestCase("arrow_electric", "effect_none", false, false)]
    [TestCase("arrow_electric", "effect_hunt", true, true)]
    [TestCase("arrow_electric", "effect_ice", true, true)]
    [TestCase("arrow_electric", "effect_fire", true, true)]
    [TestCase("arrow_electric", "effect_rainbow", true, true)]
    [TestCase("arrow_electric", "effect_lightning", true, true)]
    [TestCase("arrow_rainbow", "effect_lightning", true, true)]
    public void EquippedEffectAloneDefinesTrailAndImpact(
        string arrowId,
        string effectId,
        bool expectsTrail,
        bool expectsImpact)
    {
        Type catalogType = GameType("ProjectileEffectCatalog");
        object effect = catalogType.GetMethod(
            "Get", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new object[] { effectId });

        Assert.IsNotNull(effect);
        Assert.AreEqual(
            expectsTrail,
            !string.IsNullOrEmpty((string)Field(effect, "TrailPrefabId")));
        Assert.AreEqual(
            expectsImpact,
            !string.IsNullOrEmpty((string)Field(effect, "ImpactPrefabId")));

        object arrow = GameType("EquipmentCustomization").GetMethod(
            "GetSkin", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new[] {
                Enum.Parse(GameType("CollectionCategory"), "Arrow"),
                arrowId
            });
        Assert.AreEqual(arrowId, Field(arrow, "Id"));
    }

    [TestCase("arrow_common")]
    [TestCase("arrow_ice_rare")]
    [TestCase("arrow_electric")]
    [TestCase("arrow_royal")]
    public void ArrowSkinsHaveNoLevelBonusOrUpgrade(string arrowId)
    {
        Type categoryType = GameType("CollectionCategory");
        object arrowCategory = Enum.Parse(categoryType, "Arrow");
        object save = Activator.CreateInstance(GameType("SaveData"));
        object arrow = GameType("EquipmentCustomization").GetMethod(
            "GetSkin", BindingFlags.Public | BindingFlags.Static)
            .Invoke(null, new[] { arrowCategory, arrowId });

        if (arrow == null && arrowId == "arrow_royal")
            arrow = GameType("EquipmentCustomization").GetMethod(
                "GetSkin", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, new[] { arrowCategory, "arrow_epic" });

        Assert.IsNotNull(arrow);
        Type upgrades = GameType("EquipmentUpgradeSystem");
        Assert.AreEqual(1, upgrades.GetMethod("GetLevel").Invoke(
            null, new[] { save, Field(arrow, "Id") }));
        Assert.IsFalse((bool)upgrades.GetMethod("CanUpgrade").Invoke(
            null, new[] { save, arrowCategory, arrow }));
        Assert.AreEqual(0f, upgrades.GetMethod(
            "GetArrowExperienceBonus").Invoke(null, new object[] { 20 }));
        Assert.AreEqual(0f, upgrades.GetMethod(
            "GetArrowGoldBonus").Invoke(null, new object[] { 20 }));
    }

    [Test]
    public void ReconfiguredProjectileClearsPreviousTrail()
    {
        GameObject projectile = new GameObject("PooledProjectileTest");
        try
        {
            projectile.AddComponent<Rigidbody2D>();
            projectile.AddComponent<CircleCollider2D>();
            TrailRenderer trail = projectile.AddComponent<TrailRenderer>();
            Component controller = projectile.AddComponent(
                GameType("ArrowController"));
            MethodInfo configure = controller.GetType().GetMethod(
                "Configure",
                new[] {
                    GameType("GameController"),
                    typeof(string),
                    GameType("ProjectileEffectDefinition")
                });
            MethodInfo getEffect = GameType("ProjectileEffectCatalog").GetMethod(
                "Get", BindingFlags.Public | BindingFlags.Static);

            string[] ids = {
                "effect_ice", "effect_none", "effect_fire", "effect_ice"
            };
            foreach (string id in ids)
            {
                object effect = getEffect.Invoke(null, new object[] { id });
                configure.Invoke(
                    controller,
                    new[] { null, "arrow_ice_rare", effect });
                Assert.IsTrue(trail.enabled, id);
                Assert.IsFalse(trail.emitting, id);
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(projectile);
        }
    }
}
