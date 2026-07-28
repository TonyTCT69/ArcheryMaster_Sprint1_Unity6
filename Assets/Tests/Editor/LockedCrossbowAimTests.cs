using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class LockedCrossbowAimTests
{
    [TestCase(-35f)]
    [TestCase(-20f)]
    [TestCase(-10f)]
    [TestCase(-5f)]
    [TestCase(0f)]
    [TestCase(5f)]
    [TestCase(10f)]
    [TestCase(20f)]
    [TestCase(35f)]
    [Repeat(10)]
    public void LockedDirectionExactlyMatchesSelectedAngle(float angle)
    {
        Type controllerType = null;
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            controllerType = assembly.GetType("GameController");
            if (controllerType != null)
                break;
        }

        Assert.That(controllerType, Is.Not.Null);
        MethodInfo directionFromAngle = controllerType.GetMethod(
            "DirectionFromAngle",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.That(directionFromAngle, Is.Not.Null);
        Vector2 actual = (Vector2)directionFromAngle.Invoke(null, new object[] { angle });
        Vector2 expected = new(
            Mathf.Cos(angle * Mathf.Deg2Rad),
            Mathf.Sin(angle * Mathf.Deg2Rad));

        Assert.That(Vector2.Angle(actual, expected), Is.LessThan(0.0001f));
    }
}
