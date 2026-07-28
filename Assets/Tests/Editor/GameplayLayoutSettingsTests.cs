using NUnit.Framework;
using System;
using System.Reflection;
using UnityEngine;

public sealed class GameplayLayoutSettingsTests
{
    private const float Tolerance = 0.0001f;
    private Type settingsType;
    private object settings;

    [SetUp]
    public void SetUp()
    {
        settingsType = Type.GetType("GameplayLayoutSettings, Assembly-CSharp");
        Assert.IsNotNull(settingsType, "Missing runtime type: GameplayLayoutSettings");
        settings = Activator.CreateInstance(settingsType);
    }

    [TestCase(1f, 1.5f)]
    [TestCase(0.8f, 1.2f)]
    [TestCase(1.2f, 1.8f)]
    public void ShooterScaleIsReferenceTimesOnePointFive(float reference, float expected)
    {
        Vector3 result = InvokeVector("GetShooterScale", Vector3.one * reference);
        Assert.That(result.x, Is.EqualTo(expected).Within(Tolerance));
        Assert.That(result.y, Is.EqualTo(expected).Within(Tolerance));
        Assert.That(result.z, Is.EqualTo(expected).Within(Tolerance));
    }

    [TestCase(1f, 1.5f)]
    [TestCase(0.8f, 1.2f)]
    [TestCase(1.2f, 1.8f)]
    public void VictimScaleIsReferenceTimesOnePointFive(float reference, float expected)
    {
        Vector3 result = InvokeVector("GetVictimScale", Vector3.one * reference);
        Assert.That(result.x, Is.EqualTo(expected).Within(Tolerance));
        Assert.That(result.y, Is.EqualTo(expected).Within(Tolerance));
        Assert.That(result.z, Is.EqualTo(expected).Within(Tolerance));
    }

    [Test]
    public void RepeatedCalculationsDoNotAccumulateScaleAndPreserveProportions()
    {
        Vector3 reference = new Vector3(0.8f, 1.2f, 1f);
        Vector3 first = InvokeVector("GetShooterScale", reference);
        Vector3 second = InvokeVector("GetShooterScale", reference);
        Assert.AreEqual(first, second);
        Assert.That(first.x / first.y, Is.EqualTo(reference.x / reference.y).Within(Tolerance));
    }

    [Test]
    public void PlacementUsesVisibleBoundsAndKeepsShooterLeftOfVictim()
    {
        Bounds shooter = new Bounds(Vector3.zero, new Vector3(2f, 3f, 0f));
        Bounds victim = new Bounds(Vector3.zero, new Vector3(1.5f, 3f, 0f));
        float shooterX = InvokeStaticFloat("PlaceLeft", -8f, 0.72f, shooter);
        float victimX = InvokeStaticFloat("PlaceRight", 8f, 0.72f, victim);

        Assert.That(shooterX - shooter.extents.x, Is.EqualTo(-7.28f).Within(Tolerance));
        Assert.That(victimX + victim.extents.x, Is.EqualTo(7.28f).Within(Tolerance));
        Assert.Less(shooterX, victimX);
        Assert.Greater(victimX - shooterX, 6.40f);
    }

    [Test]
    public void EveryCharacterHasADataDrivenWeaponOffset()
    {
        Vector2[] expected =
        {
            new Vector2(1.05f, 1.02f), new Vector2(0.93f, 1.05f),
            new Vector2(0.93f, 1.03f), new Vector2(0.93f, 1.02f),
            new Vector2(0.93f, 1.05f), new Vector2(0.93f, 1.04f)
        };
        MethodInfo method = settingsType.GetMethod("GetWeaponOffset");

        for (int characterId = 0; characterId < expected.Length; characterId++)
        {
            Vector2 actual = (Vector2)method.Invoke(settings, new object[] { characterId });
            Assert.That(actual, Is.EqualTo(expected[characterId]));
        }
    }

    [Test]
    public void FirePointIsAlignedWithBowRail()
    {
        PropertyInfo property = settingsType.GetProperty("FirePointOffset");
        Assert.That((Vector2)property.GetValue(settings), Is.EqualTo(new Vector2(0.62f, 0.08f)));
    }

    [Test]
    public void EvoraArrowMountAndSpawnPointShareTheHorizontalRail()
    {
        object profile = settingsType
            .GetMethod("GetWeaponVisualProfile")
            .Invoke(settings, new object[] { 1 });
        Type profileType = profile.GetType();
        Vector2 mount = (Vector2)profileType
            .GetField("loadedArrowOffset")
            .GetValue(profile);
        Vector2 spawn = (Vector2)profileType
            .GetField("muzzleOffset")
            .GetValue(profile);

        Assert.That(mount, Is.EqualTo(new Vector2(0.0245f, 0.0509f)));
        Assert.That(spawn, Is.EqualTo(new Vector2(0.6755f, -0.0059f)));
        Assert.That(mount + spawn, Is.EqualTo(new Vector2(0.70f, 0.045f)));
        Assert.IsNull(profileType.GetField("loadedArrowRotation"));
    }

    [Test]
    public void RowanProfileKeepsBodyStableAndAlignsArrowWithMuzzle()
    {
        object profile = settingsType
            .GetMethod("GetWeaponVisualProfile")
            .Invoke(settings, new object[] { 0 });
        Assert.IsNotNull(profile);
        Type profileType = profile.GetType();
        Vector2 bodyOffset = (Vector2)profileType
            .GetField("aimBodyOffset").GetValue(profile);
        Vector2 mount = (Vector2)profileType
            .GetField("loadedArrowOffset").GetValue(profile);
        Vector2 muzzle = (Vector2)profileType
            .GetField("muzzleOffset").GetValue(profile);

        Assert.That(bodyOffset, Is.EqualTo(Vector2.zero));
        Assert.That(mount, Is.EqualTo(new Vector2(0f, 0.0615f)));
        Assert.That(mount + muzzle,
            Is.EqualTo(new Vector2(0.62f, 0.0615f)));
        Assert.That((float)profileType.GetField("aimDuration").GetValue(profile),
            Is.InRange(0.10f, 0.20f));
        Assert.That((float)profileType.GetField("recoilDuration").GetValue(profile),
            Is.InRange(0.08f, 0.12f));
        Assert.That((float)profileType.GetField("returnToIdleDuration").GetValue(profile),
            Is.InRange(0.10f, 0.20f));
    }

    [Test]
    public void OneCentimeterUsesStandardUnityWorldScale()
    {
        FieldInfo field = settingsType.GetField("CentimeterInWorldUnits");
        Assert.That((float)field.GetRawConstantValue(), Is.EqualTo(0.01f));
    }

    [Test]
    public void VictimHitboxValuesScaleAroundTheFixedFootBaseline()
    {
        MethodInfo method = settingsType.GetMethod(
            "ScaleFromFixedBaseline",
            BindingFlags.Public | BindingFlags.Static);
        const float baseline = -248f / 360f;

        Assert.That(
            (float)method.Invoke(null, new object[] { -0.16f, baseline, 0.8f }),
            Is.EqualTo(-0.2657778f).Within(Tolerance));
        Assert.That(
            (float)method.Invoke(null, new object[] { 0.55f, baseline, 0.8f }),
            Is.EqualTo(0.3022222f).Within(Tolerance));
        Assert.That(
            (float)method.Invoke(null, new object[] { 0.78f, baseline, 0.8f }),
            Is.EqualTo(0.4862222f).Within(Tolerance));
    }

    [Test]
    public void AllPlayableCharacterReferenceScalesReceiveSameGlobalMultiplier()
    {
        float[] characterReferenceScales = { 1.62f, 1.62f, 1.62f, 1.62f, 1.62f, 1.62f };
        foreach (float reference in characterReferenceScales)
        {
            Assert.That(
                InvokeVector("GetShooterScale", Vector3.one * reference).x,
                Is.EqualTo(reference * 1.5f).Within(Tolerance));
        }
    }

    [TestCase(16f / 9f)]
    [TestCase(18f / 9f)]
    [TestCase(19.5f / 9f)]
    [TestCase(20f / 9f)]
    public void SupportedLandscapeRatiosKeepBoundsVisibleAndIncreaseDistance(float aspect)
    {
        GameObject cameraObject = new GameObject("LayoutTestCamera");
        try
        {
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4.75f;
            camera.aspect = aspect;

            MethodInfo rangeMethod = settingsType.GetMethod(
                "GetSafeWorldHorizontalRange",
                BindingFlags.Public | BindingFlags.Static);
            Vector2 range = (Vector2)rangeMethod.Invoke(
                null,
                new object[] { camera, new Rect(0f, 0f, Screen.width, Screen.height) });

            Bounds shooter = new Bounds(Vector3.zero, new Vector3(2f, 3f, 0f));
            Bounds victim = new Bounds(Vector3.zero, new Vector3(1.5f, 3f, 0f));
            float shooterX = InvokeStaticFloat("PlaceLeft", range.x, 0.72f, shooter);
            float victimX = InvokeStaticFloat("PlaceRight", range.y, 0.72f, victim);

            Assert.That(shooterX - shooter.extents.x, Is.GreaterThanOrEqualTo(range.x + 0.72f - Tolerance));
            Assert.That(victimX + victim.extents.x, Is.LessThanOrEqualTo(range.y - 0.72f + Tolerance));
            Assert.Greater(victimX - shooterX, 6.40f);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }

    private Vector3 InvokeVector(string methodName, Vector3 value)
    {
        MethodInfo method = settingsType.GetMethod(methodName);
        Assert.IsNotNull(method);
        return (Vector3)method.Invoke(settings, new object[] { value });
    }

    private float InvokeStaticFloat(string methodName, float edge, float margin, Bounds bounds)
    {
        MethodInfo method = settingsType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(method);
        return (float)method.Invoke(null, new object[] { edge, margin, bounds });
    }
}
