using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class RainbowEffectTests
{
    private const string Id = "effect_rainbow";
    private static Type GameType(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(type, name + " doit exister.");
        return type;
    }
    private static object Field(object value, string name) => value.GetType()
        .GetField(name, BindingFlags.Public | BindingFlags.Instance).GetValue(value);
    private static object GetEffect(string id) => GameType("ProjectileEffectSelection")
        .GetMethod("Get", BindingFlags.Public | BindingFlags.Static)
        .Invoke(null, new object[] { id });

    [Test]
    public void ArmoryPopupAndUnlockProfileAreExact()
    {
        object effect = GetEffect(Id);
        Assert.AreEqual("Effet arc-en-ciel", Field(effect,"displayName"));
        Assert.AreEqual("Epic", Field(effect,"rarity").ToString());
        Assert.AreEqual(40, effect.GetType().GetProperty("requiredRank").GetValue(effect));
        Assert.AreEqual(30, Field(effect,"unlockFragmentCost"));
        Assert.AreEqual("Une traînée spéciale qui colore le ciel et illumine chaque impact.",
            Field(effect,"description"));
    }

    [Test]
    public void UnlockIsAtomicAndIndependent()
    {
        Type saveType=GameType("SaveData"); object save=Activator.CreateInstance(saveType);
        saveType.GetField("playerRank").SetValue(save,40);
        saveType.GetField("effectFragments").SetValue(save,60);
        saveType.GetField("equippedArrowId").SetValue(save,"arrow_common");
        saveType.GetField("equippedEffectId").SetValue(save,"effect_none");
        MethodInfo unlock=GameType("ProjectileEffectSelection").GetMethod("Unlock");
        Assert.AreEqual("Success",unlock.Invoke(null,new[]{save,(object)Id}).ToString());
        Assert.AreEqual(30,Field(save,"effectFragments"));
        Assert.AreEqual("arrow_common",Field(save,"equippedArrowId"));
        Assert.AreEqual("effect_none",Field(save,"equippedEffectId"));
        Assert.AreEqual("AlreadyUnlocked",unlock.Invoke(null,new[]{save,(object)Id}).ToString());
        Assert.AreEqual(30,Field(save,"effectFragments"));
    }

    [TestCase(39,30,"RankInsufficient")]
    [TestCase(40,29,"FragmentsInsufficient")]
    public void RankAndFragmentsAreRequired(int rank,int fragments,string expected)
    {
        Type type=GameType("SaveData");object save=Activator.CreateInstance(type);
        type.GetField("playerRank").SetValue(save,rank);
        type.GetField("effectFragments").SetValue(save,fragments);
        object result=GameType("ProjectileEffectSelection").GetMethod("Unlock")
            .Invoke(null,new[]{save,(object)Id});
        Assert.AreEqual(expected,result.ToString());
    }

    [Test]
    public void DefinitionOwnsAllDedicatedReferences()
    {
        object effect=GameType("ProjectileEffectCatalog").GetMethod("Get")
            .Invoke(null,new object[]{Id});
        Assert.AreEqual("VFX/Effects/Rainbow/RainbowTrail",Field(effect,"TrailPrefabId"));
        Assert.AreEqual("VFX/Effects/Rainbow/RainbowLaunch",Field(effect,"LaunchPrefabId"));
        Assert.AreEqual("VFX/Effects/Rainbow/RainbowImpact",Field(effect,"ImpactPrefabId"));
        Assert.AreEqual("Audio/sfx_rainbow_launch",Field(effect,"LaunchSoundId"));
        Assert.AreEqual("Audio/sfx_rainbow_impact",Field(effect,"ImpactSoundId"));
    }

    [Test]
    public void PrefabsMeetBudgetsAndContainNoProjectile()
    {
        GameObject trail=Resources.Load<GameObject>("VFX/Effects/Rainbow/RainbowTrail");
        GameObject launch=Resources.Load<GameObject>("VFX/Effects/Rainbow/RainbowLaunch");
        GameObject impact=Resources.Load<GameObject>("VFX/Effects/Rainbow/RainbowImpact");
        Assert.IsNotNull(trail);Assert.IsNotNull(launch);Assert.IsNotNull(impact);
        TrailRenderer ribbon=trail.GetComponent<TrailRenderer>();
        Assert.That(ribbon.time,Is.InRange(.20f,.35f));
        Assert.LessOrEqual(ribbon.widthMultiplier,.11f);
        Assert.AreEqual(3,trail.GetComponentInChildren<ParticleSystem>().main.maxParticles);
        foreach(GameObject prefab in new[]{trail,launch,impact})
        {
            Assert.IsNull(prefab.GetComponentInChildren<Rigidbody2D>());
            Assert.IsNull(prefab.GetComponentInChildren<Collider2D>());
            foreach(Component component in prefab.GetComponentsInChildren<Component>())
                Assert.AreNotEqual("ArrowController",component.GetType().Name);
        }
    }
}
