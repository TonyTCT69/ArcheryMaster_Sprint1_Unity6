using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class FireVfxNewTests
{
    [Test]
    public void FireKeepsProgressionIdentityAndUsesNewPrefabs()
    {
        Type selectionType = Type.GetType(
            "ProjectileEffectSelection, Assembly-CSharp");
        Type catalogType = Type.GetType(
            "ProjectileEffectCatalog, Assembly-CSharp");
        object selection = selectionType.GetMethod("Get").Invoke(
            null, new object[] { "effect_fire" });
        object definition = catalogType.GetMethod("Get").Invoke(
            null, new object[] { "effect_fire" });

        Assert.AreEqual("Feu", Field(selection, "displayName"));
        Assert.AreEqual("Rare", Field(selection, "rarity").ToString());
        Assert.AreEqual(20, Property(selection, "requiredRank"));
        Assert.AreEqual(20, Field(selection, "unlockFragmentCost"));
        Assert.AreEqual("VFX/Effects/Fire/New/FireTrail_New",
            Field(definition, "TrailPrefabId"));
        Assert.AreEqual("VFX/Effects/Fire/New/FireImpact_New",
            Field(definition, "ImpactPrefabId"));
    }

    [Test]
    public void FireAssetsAreIndependentAndLoadable()
    {
        GameObject trail = Resources.Load<GameObject>(
            "VFX/Effects/Fire/New/FireTrail_New");
        GameObject impact = Resources.Load<GameObject>(
            "VFX/Effects/Fire/New/FireImpact_New");

        Assert.NotNull(trail);
        Assert.NotNull(impact);
        Assert.NotNull(trail.GetComponent("FireTrailNew"));
        Assert.NotNull(trail.GetComponent<TrailRenderer>());
        Assert.AreEqual(2, trail.GetComponentsInChildren<ParticleSystem>().Length);
        Assert.NotNull(impact.GetComponent("FireImpactNew"));
        Assert.AreEqual(3, impact.GetComponentsInChildren<ParticleSystem>().Length);
        Assert.AreNotEqual(AssetDatabase.GetAssetPath(trail),
            "FX_Arrow_Fire_Trail");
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
