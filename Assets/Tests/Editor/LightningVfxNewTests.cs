using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class LightningVfxNewTests
{
    private const string TrailPath = "VFX/Effects/Lightning/New/LightningTrail_New";
    private const string ImpactPath = "VFX/Effects/Lightning/New/LightningImpact_New";

    [Test]
    public void ExistingLightningDefinitionUsesOnlyNewIndependentAssets()
    {
        Type catalog = Require("ProjectileEffectCatalog");
        object definition = catalog.GetMethod("Get").Invoke(null,
            new object[] { "effect_lightning" });

        Assert.NotNull(definition);
        Assert.AreEqual("effect_lightning", Field(definition, "EffectId"));
        Assert.AreEqual("Foudre", Field(definition, "DisplayName"));
        Assert.AreEqual(TrailPath, Field(definition, "TrailPrefabId"));
        Assert.AreEqual(ImpactPath, Field(definition, "ImpactPrefabId"));
        Assert.AreEqual("Audio/sfx_lightning_launch", Field(definition, "LaunchSoundId"));
        Assert.AreEqual("Audio/sfx_lightning_impact", Field(definition, "ImpactSoundId"));
        Assert.NotNull(Resources.Load<GameObject>(TrailPath));
        Assert.NotNull(Resources.Load<GameObject>(ImpactPath));
        Assert.NotNull(Resources.Load<AudioClip>("Audio/sfx_lightning_launch"));
        Assert.NotNull(Resources.Load<AudioClip>("Audio/sfx_lightning_impact"));
    }

    [Test]
    public void TrailIsShortThinBoundedAndContainsNoDynamicLight()
    {
        GameObject prefab = Resources.Load<GameObject>(TrailPath);
        Assert.NotNull(prefab);
        Assert.NotNull(prefab.GetComponent(Require("LightningTrailNew")));

        TrailRenderer[] trails = prefab.GetComponentsInChildren<TrailRenderer>(true);
        Assert.AreEqual(2, trails.Length);
        TrailRenderer core = Array.Find(trails, item => item.gameObject == prefab);
        Assert.NotNull(core);
        Assert.That(core.time, Is.InRange(0.12f, 0.25f));
        Assert.LessOrEqual(core.widthMultiplier, 0.10f);
        Assert.AreEqual(LineTextureMode.Tile, core.textureMode);

        ParticleSystem branches = FindSystem(prefab, "BranchParticleSystem");
        ParticleSystem sparks = FindSystem(prefab, "SparkParticleSystem");
        Assert.AreEqual(4, branches.main.maxParticles);
        Assert.AreEqual(7, sparks.main.maxParticles);
        Assert.LessOrEqual(branches.main.startLifetime.constantMax, 0.13f);
        Assert.LessOrEqual(sparks.main.startLifetime.constantMax, 0.17f);
        Assert.AreEqual(0, prefab.GetComponentsInChildren<Light>(true).Length);
    }

    [Test]
    public void ImpactHasFlashRingFiveBranchesSevenSparksAndBriefLifetime()
    {
        GameObject prefab = Resources.Load<GameObject>(ImpactPath);
        Assert.NotNull(prefab);
        Component controller = prefab.GetComponent(Require("LightningImpactNew"));
        Assert.NotNull(controller);

        Assert.NotNull(FindSystem(prefab, "CoreFlash"));
        Assert.NotNull(FindSystem(prefab, "ElectricRing"));
        ParticleSystem branches = FindSystem(prefab, "ImpactBranches");
        ParticleSystem sparks = FindSystem(prefab, "ImpactSparks");
        Assert.AreEqual(5, branches.main.maxParticles);
        Assert.AreEqual(7, sparks.main.maxParticles);
        Assert.That((float)PrivateField(controller, "duration"), Is.InRange(0.25f, 0.50f));
        Assert.AreEqual(0, prefab.GetComponentsInChildren<Light>(true).Length);
    }

    [Test]
    public void ElectricSpriteMatchesIceCanvasImportAndIsSubstantiallyReadable()
    {
        Sprite electric = Resources.Load<Sprite>("Textures/Gameplay/Arrows/arrow_electric");
        Sprite ice = Resources.Load<Sprite>("Textures/Gameplay/Arrows/arrow_ice_rare");
        Assert.NotNull(electric);
        Assert.NotNull(ice);
        Assert.AreEqual(ice.texture.width, electric.texture.width);
        Assert.AreEqual(ice.texture.height, electric.texture.height);
        Assert.AreEqual(ice.pixelsPerUnit, electric.pixelsPerUnit);
        Assert.AreEqual(ice.pivot, electric.pivot);

        object settings = Resources.Load("Configuration/ArrowVisualSettings");
        object calibration = settings.GetType().GetMethod("Find").Invoke(settings,
            new object[] { "arrow_electric" });
        Assert.AreEqual(230, (int)Field(calibration, "lastVisibleX") -
            (int)Field(calibration, "firstVisibleX") + 1);
        Assert.GreaterOrEqual((int)Field(calibration, "lastVisibleY") -
            (int)Field(calibration, "firstVisibleY") + 1, 39);
    }

    private static ParticleSystem FindSystem(GameObject root, string name)
    {
        Transform child = Array.Find(root.GetComponentsInChildren<Transform>(true),
            item => item.name == name);
        Assert.NotNull(child, name);
        return child.GetComponent<ParticleSystem>();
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

    private static object PrivateField(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field, name);
        return field.GetValue(target);
    }
}
