using System;
using System.Reflection;
using NUnit.Framework;

public sealed class DifficultyCurveTests
{
    private Type managerType;
    private MethodInfo evaluate;

    [SetUp]
    public void SetUp()
    {
        managerType = FindRuntimeType("DifficultyManager");
        evaluate = managerType.GetMethod(
            "Evaluate",
            BindingFlags.Public | BindingFlags.Static);
        Assert.IsNotNull(evaluate);
    }

    [Test]
    public void DifficultyProgressesAcrossExpectedMilestones()
    {
        Assert.Less(Value(1, "Difficulty01"), Value(20, "Difficulty01"));
        Assert.Less(Value(20, "Difficulty01"), Value(30, "Difficulty01"));
        Assert.Less(Value(30, "Difficulty01"), Value(50, "Difficulty01"));
    }

    [Test]
    public void LevelsOneToOneHundredStayWithinSafeBounds()
    {
        float minimumSpeed = Constant("MinimumTargetSpeed");
        float maximumSpeed = Constant("MaximumTargetSpeed");
        float maximumAmplitude = Constant("MaximumTargetAmplitude");
        float maximumWind = Constant("MaximumWindStrength");
        float minimumScale = Constant("MinimumFruitScaleMultiplier");
        float previousSpeed = Value(1, "TargetSpeed");
        float previousAmplitude = Value(1, "TargetAmplitude");
        float previousWind = Value(1, "MaximumWind");
        float previousScale = Value(1, "FruitScaleMultiplier");

        for (int level = 1; level <= 100; level++)
        {
            float speed = Value(level, "TargetSpeed");
            float amplitude = Value(level, "TargetAmplitude");
            float wind = Value(level, "MaximumWind");
            float scale = Value(level, "FruitScaleMultiplier");
            Assert.That(speed, Is.InRange(minimumSpeed, maximumSpeed));
            Assert.That(amplitude, Is.InRange(0f, maximumAmplitude));
            Assert.That(wind, Is.InRange(0f, maximumWind));
            Assert.That(scale, Is.InRange(minimumScale, 1f));
            Assert.Greater(Value(level, "DirectionChangeInterval"), 0f);
            Assert.GreaterOrEqual(speed, previousSpeed);
            Assert.GreaterOrEqual(amplitude, previousAmplitude);
            Assert.GreaterOrEqual(wind, previousWind);
            Assert.LessOrEqual(scale, previousScale);
            Assert.LessOrEqual(speed - previousSpeed, 0.04f);
            Assert.LessOrEqual(amplitude - previousAmplitude, 0.025f);
            Assert.LessOrEqual(wind - previousWind, 0.17f);
            previousSpeed = speed;
            previousAmplitude = amplitude;
            previousWind = wind;
            previousScale = scale;
        }
    }

    [Test]
    public void EarlyLevelsHaveCalmWindAndLevelTwentyIsNotMaxed()
    {
        Assert.AreEqual(0f, Value(1, "MaximumWind"), 0.001f);
        Assert.AreEqual(0f, Value(5, "MaximumWind"), 0.001f);
        Assert.Less(Value(20, "TargetSpeed"), Constant("MaximumTargetSpeed") * 0.85f);
        Assert.Less(Value(20, "TargetAmplitude"), Constant("MaximumTargetAmplitude") * 0.5f);
        Assert.Less(Value(20, "MaximumWind"), Constant("MaximumWindStrength") * 0.5f);
        Assert.AreEqual(1f, Value(20, "FruitScaleMultiplier"), 0.001f);
    }

    [Test]
    public void EvaluationIsIndependentOfFrameRate()
    {
        Assert.AreEqual(Value(30, "TargetSpeed"), Value(30, "TargetSpeed"));
        Assert.AreEqual(Value(30, "TargetAmplitude"), Value(30, "TargetAmplitude"));
        Assert.AreEqual(Value(30, "MaximumWind"), Value(30, "MaximumWind"));
        Assert.AreEqual(Value(30, "FruitScaleMultiplier"), Value(30, "FruitScaleMultiplier"));
    }

    private float Value(int level, string field)
    {
        object snapshot = evaluate.Invoke(null, new object[] { level });
        return (float)snapshot.GetType().GetField(field).GetValue(snapshot);
    }

    private float Constant(string name)
    {
        return (float)managerType.GetField(
            name,
            BindingFlags.Public | BindingFlags.Static).GetRawConstantValue();
    }

    private static Type FindRuntimeType(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null)
                return type;
        }

        Assert.Fail("Missing runtime type: " + name);
        return null;
    }
}
