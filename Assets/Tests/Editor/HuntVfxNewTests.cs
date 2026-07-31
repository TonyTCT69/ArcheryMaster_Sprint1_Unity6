using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class HuntVfxNewTests
{
    [Test]
    public void HuntKeepsIdentityAndUsesOnlyNewPrefabs()
    {
        object selection = GetEffect("ProjectileEffectSelection", "effect_hunt");
        object definition = GetEffect("ProjectileEffectCatalog", "effect_hunt");
        Assert.AreEqual("Chasse", Field(selection, "displayName"));
        Assert.AreEqual("Common", Field(selection, "rarity").ToString());
        Assert.AreEqual(0, Property(selection, "requiredRank"));
        Assert.AreEqual(10, Field(selection, "unlockFragmentCost"));
        Assert.IsFalse((bool)Field(selection, "unlockedByDefault"));
        Assert.AreEqual("VFX/Effects/Hunt/New/HuntTrail_New",
            Field(definition, "TrailPrefabId"));
        Assert.AreEqual("VFX/Effects/Hunt/New/HuntImpact_New",
            Field(definition, "ImpactPrefabId"));
    }

    [Test]
    public void HuntTrailHasCappedLeavesPollenAndThirtyPercentWiderRibbon()
    {
        GameObject prefab = Resources.Load<GameObject>("VFX/Effects/Hunt/New/HuntTrail_New");
        Assert.NotNull(prefab);
        Assert.NotNull(prefab.GetComponent("HuntTrailNew"));
        Assert.AreEqual(.104f, prefab.GetComponent<TrailRenderer>().widthMultiplier, .0001f);
        ParticleSystem[] systems = prefab.GetComponentsInChildren<ParticleSystem>();
        Assert.AreEqual(2, systems.Length);
        Assert.AreEqual(7, systems[0].main.maxParticles);
        Assert.AreEqual(5, systems[1].main.maxParticles);
        Assert.AreEqual("LeafParticleSystem", systems[0].name);
        Assert.AreEqual("PollenParticleSystem", systems[1].name);
    }

    [Test]
    public void HuntImpactIsSmallFourVineOneShot()
    {
        GameObject prefab = Resources.Load<GameObject>("VFX/Effects/Hunt/New/HuntImpact_New");
        Assert.NotNull(prefab);
        Assert.NotNull(prefab.GetComponent("HuntImpactNew"));
        Assert.AreEqual(4, prefab.GetComponentsInChildren<SpriteRenderer>().Length);
        Assert.AreEqual(0, prefab.GetComponentsInChildren<ParticleSystem>().Length);
        Type impactType = Type.GetType("HuntImpactNew, Assembly-CSharp");
        float duration = (float)impactType.GetField("TotalDuration").GetRawConstantValue();
        Assert.LessOrEqual(duration, .70f);
        Assert.GreaterOrEqual(duration, .35f);
        Assert.AreEqual("Assets/Resources/VFX/Effects/Hunt/New/HuntImpact_New.prefab",
            AssetDatabase.GetAssetPath(prefab));
    }

    [Test]
    public void OtherEffectPrefabBindingsRemainUnchanged()
    {
        Assert.AreEqual("FX_Arrow_Ice_Trail",
            Field(GetEffect("ProjectileEffectCatalog", "effect_ice"), "TrailPrefabId"));
        Assert.AreEqual("VFX/Effects/Fire/New/FireTrail_New",
            Field(GetEffect("ProjectileEffectCatalog", "effect_fire"), "TrailPrefabId"));
        Assert.AreEqual("VFX/Effects/Rainbow/RainbowTrail",
            Field(GetEffect("ProjectileEffectCatalog", "effect_rainbow"), "TrailPrefabId"));
    }

    private static object GetEffect(string typeName, string effectId)
    {
        Type type = Type.GetType(typeName + ", Assembly-CSharp");
        Assert.NotNull(type);
        return type.GetMethod("Get").Invoke(null, new object[] { effectId });
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.Public).GetValue(target);
    }

    private static object Property(object target, string name)
    {
        return target.GetType().GetProperty(name,
            BindingFlags.Instance | BindingFlags.Public).GetValue(target);
    }
}
