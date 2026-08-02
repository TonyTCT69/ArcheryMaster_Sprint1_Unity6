using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ArrowVisualUniformityTests
{
    private static readonly string[] ArrowIds =
    {
        "arrow_common", "arrow_rare", "arrow_ice_rare", "arrow_electric", "arrow_epic",
        "arrow_rainbow", "arrow_legendary", "arrow_mythic",
        "arrow_ancestral"
    };

    [TestCaseSource(nameof(ArrowIds))]
    public void EveryArrowHasExactlyTheReferenceVisibleFootprint(string arrowId)
    {
        Type settingsType = Require("ArrowVisualSettings");
        object settings = settingsType.GetProperty("Instance",
            BindingFlags.Public | BindingFlags.Static).GetValue(null);
        object entry = settingsType.GetMethod("Find").Invoke(
            settings, new object[] { arrowId });
        Assert.NotNull(entry, arrowId);

        GameObject visual = new GameObject("Visual_" + arrowId);
        try
        {
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0f, 0f, 1f, 1f), Vector2.one * .5f, 1f);
            settingsType.GetMethod("ApplyArrowVisualSize",
                BindingFlags.Public | BindingFlags.Static).Invoke(
                    null, new object[] { renderer, visual.transform, arrowId });
            float target = (float)Field(settings, "targetWorldLength");
            Assert.AreEqual(target,
                renderer.sprite.bounds.size.x * visual.transform.lossyScale.x,
                .00001f, arrowId);
            Assert.AreEqual(visual.transform.localScale.x,
                visual.transform.localScale.y, .00001f, arrowId);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(visual);
        }
    }

    [Test]
    public void IceIsTheConfiguredVisualReference()
    {
        Type settingsType = Require("ArrowVisualSettings");
        object settings = settingsType.GetProperty("Instance",
            BindingFlags.Public | BindingFlags.Static).GetValue(null);
        Assert.AreEqual("arrow_ice_rare", Field(settings, "referenceArrowId"));
    }

    private static Type Require(string typeName)
    {
        Type type = Type.GetType(typeName + ", Assembly-CSharp");
        Assert.NotNull(type, typeName);
        return type;
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name,
            BindingFlags.Instance | BindingFlags.Public).GetValue(target);
    }
}
