using NUnit.Framework;
using System;
using System.Reflection;
using UnityEngine;

public sealed class EvoraSegmentedRigTests
{
    private GameObject root;

    [TearDown]
    public void TearDown()
    {
        if (root != null)
            UnityEngine.Object.DestroyImmediate(root);
    }

    [Test]
    public void InitializeBuildsIndependentAnatomicalPivots()
    {
        root = new GameObject("EvoraGameplayRoot");
        SpriteRenderer source = root.AddComponent<SpriteRenderer>();
        Transform aim = NewChild(root.transform, "AimPivot");
        Transform weapon = NewChild(aim, "WeaponRig");
        NewChild(weapon, "RearGripPoint");
        NewChild(weapon, "FrontGripPoint");

        Component rig = CreateRig();
        Invoke(rig, "Initialize", source, aim, weapon);

        Transform visual = root.transform.Find("VisualRoot");
        Assert.That(visual, Is.Not.Null);
        Assert.That(visual.Find("LowerBodyRoot/BackLeg"), Is.Not.Null);
        Assert.That(visual.Find("LowerBodyRoot/FrontLeg"), Is.Not.Null);
        Assert.That(visual.Find("TorsoPivot/HeadPivot/Head"), Is.Not.Null);
        Assert.That(
            visual.Find("TorsoPivot/BackShoulderPivot/BackForearmPivot/BackHand"),
            Is.Not.Null);
        Assert.That(
            visual.Find("TorsoPivot/FrontShoulderPivot/FrontForearmPivot/FrontHand"),
            Is.Not.Null);
        Assert.That(source.enabled, Is.False);
        SpriteRenderer[] parts =
            visual.GetComponentsInChildren<SpriteRenderer>(true);
        Assert.That(parts.Length, Is.EqualTo(12));
        foreach (SpriteRenderer part in parts)
            Assert.That(part.sprite, Is.Not.Null, part.name);
    }

    [Test]
    public void AimValueIsClampedAndEveryPartKeepsUniformScale()
    {
        root = new GameObject("EvoraGameplayRoot");
        SpriteRenderer source = root.AddComponent<SpriteRenderer>();
        Transform aim = NewChild(root.transform, "AimPivot");
        Transform weapon = NewChild(aim, "WeaponRig");
        Component rig = CreateRig();
        Invoke(rig, "Initialize", source, aim, weapon);

        Invoke(rig, "SetAim", 4f);

        Assert.That(
            (float)rig.GetType().GetProperty("AimNormalized").GetValue(rig),
            Is.EqualTo(1f));
        foreach (Transform child in root.GetComponentsInChildren<Transform>())
            Assert.That(child.localScale, Is.EqualTo(Vector3.one));
    }

    private static Transform NewChild(Transform parent, string name)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private Component CreateRig()
    {
        Type rigType = null;
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            rigType = assembly.GetType("EvoraSegmentedRig");
            if (rigType != null)
                break;
        }
        Assert.That(rigType, Is.Not.Null);
        return root.AddComponent(rigType);
    }

    private static void Invoke(Component target, string method, params object[] args)
    {
        target.GetType().GetMethod(
            method, BindingFlags.Instance | BindingFlags.Public)
            .Invoke(target, args);
    }
}
