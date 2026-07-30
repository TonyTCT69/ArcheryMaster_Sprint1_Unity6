using System.Collections.Generic;
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ArrowFlightTrailVisualTests
{
    private readonly List<GameObject> created = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        for (int i = created.Count - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(created[i]);
        created.Clear();
    }

    [TestCase("effect_none", 0.18f, 0.035f, 0)]
    [TestCase("effect_hunt", 0.40f, 0.080f, 28)]
    [TestCase("effect_ice", 0.49f, 0.082f, 42)]
    [TestCase("effect_fire", 0.43f, 0.090f, 44)]
    [TestCase("effect_lightning", 0.36f, 0.075f, 40)]
    [TestCase("effect_royal", 0.42f, 0.086f, 42)]
    [TestCase("effect_dragon", 0.47f, 0.112f, 48)]
    [TestCase("effect_phoenix", 0.56f, 0.102f, 52)]
    [TestCase("effect_divine", 0.58f, 0.100f, 52)]
    public void EveryEffectHasItsExpectedReadableFlightProfile(
        string effectId, float duration, float width, int maxParticles)
    {
        GameObject arrow = CreateArrow(effectId);
        TrailRenderer trail = arrow.GetComponent<TrailRenderer>();

        Assert.AreEqual(duration, trail.time, 0.0001f, effectId);
        Assert.AreEqual(width, trail.widthMultiplier, 0.0001f, effectId);
        Assert.AreEqual(7, trail.sortingOrder, effectId);
        Assert.Less(trail.widthCurve.Evaluate(1f),
            trail.widthCurve.Evaluate(0.58f), effectId);

        ParticleSystem particles =
            arrow.GetComponentInChildren<ParticleSystem>();
        if (maxParticles == 0)
        {
            Assert.IsNull(particles, effectId);
            return;
        }

        Assert.NotNull(particles, effectId);
        Assert.AreEqual(maxParticles, particles.main.maxParticles, effectId);
        Assert.LessOrEqual(maxParticles, 52, effectId);
        Assert.AreEqual(6,
            particles.GetComponent<ParticleSystemRenderer>().sortingOrder,
            effectId);
    }

    [Test]
    public void NineEffectsRemainVisuallyDistinct()
    {
        string[] ids =
        {
            "effect_none", "effect_hunt", "effect_ice", "effect_fire",
            "effect_lightning", "effect_royal", "effect_dragon",
            "effect_phoenix", "effect_divine"
        };
        HashSet<string> signatures = new HashSet<string>();

        foreach (string id in ids)
        {
            TrailRenderer trail = CreateArrow(id).GetComponent<TrailRenderer>();
            Color color = trail.colorGradient.colorKeys[2].color;
            signatures.Add(string.Format("{0:F3}:{1:F3}:{2:F3}:{3:F3}:{4:F3}",
                trail.time, trail.widthMultiplier, color.r, color.g, color.b));
        }

        Assert.AreEqual(ids.Length, signatures.Count);
    }

    [Test]
    public void RenderersStayBehindArrowAndShareMaterials()
    {
        GameObject first = CreateArrow("effect_phoenix");
        GameObject second = CreateArrow("effect_divine");
        SpriteRenderer arrowRenderer = first.AddComponent<SpriteRenderer>();
        arrowRenderer.sortingOrder = 10;

        TrailRenderer firstTrail = first.GetComponent<TrailRenderer>();
        TrailRenderer secondTrail = second.GetComponent<TrailRenderer>();
        Assert.Less(firstTrail.sortingOrder, arrowRenderer.sortingOrder);
        Assert.AreSame(firstTrail.sharedMaterial, secondTrail.sharedMaterial);

        ParticleSystemRenderer firstParticles =
            first.GetComponentInChildren<ParticleSystemRenderer>();
        ParticleSystemRenderer secondParticles =
            second.GetComponentInChildren<ParticleSystemRenderer>();
        Assert.Less(firstParticles.sortingOrder, arrowRenderer.sortingOrder);
        Assert.AreSame(firstParticles.sharedMaterial,
            secondParticles.sharedMaterial);
    }

    private GameObject CreateArrow(string effectId)
    {
        GameObject arrow = new GameObject("TestArrow_" + effectId);
        created.Add(arrow);
        TrailRenderer trail = arrow.AddComponent<TrailRenderer>();
        Type visualType = GameType("ArrowFlightTrailVisual");
        Component visual = arrow.AddComponent(visualType);
        visualType.GetMethod("Configure", BindingFlags.Public |
            BindingFlags.Instance).Invoke(visual, new object[] { trail, effectId });
        return arrow;
    }

    private static Type GameType(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.NotNull(type, name);
        return type;
    }
}
