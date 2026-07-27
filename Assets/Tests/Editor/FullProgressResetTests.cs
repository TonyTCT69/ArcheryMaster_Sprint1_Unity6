using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class FullProgressResetTests
{
    [Test]
    public void ResetClearsProgressAndPreservesTechnicalSettings()
    {
        Type saveType = Require("SaveData");
        Type saveSystemType = Require("SaveSystem");
        object populated = Activator.CreateInstance(saveType);
        Set(populated, "playerRank", 80);
        Set(populated, "playerXp", 4567);
        Set(populated, "coins", 9999);
        Set(populated, "bestScore", 12345);
        Set(populated, "musicEnabled", false);
        Set(populated, "soundEnabled", false);
        Set(populated, "vibrationEnabled", false);
        Set(populated, "screenShakeEnabled", false);
        Set(populated, "weatherEffectsEnabled", false);
        Set(populated, "qualityLevel", 1);

        object fresh = saveSystemType.GetMethod(
            "CreateFreshProgressSavePreservingSettings",
            BindingFlags.Public | BindingFlags.Static).Invoke(
                null, new[] { populated });

        Assert.AreEqual(1, Field(fresh, "playerRank"));
        Assert.AreEqual(0, Field(fresh, "playerXp"));
        Assert.AreEqual(0, Field(fresh, "coins"));
        Assert.AreEqual(0, Field(fresh, "bestScore"));
        Assert.AreEqual(0, ((IList)Field(fresh, "equipmentFragments")).Count);
        Assert.AreEqual(0, ((IList)Field(fresh, "equipmentUpgrades")).Count);
        Assert.IsFalse((bool)Field(fresh, "musicEnabled"));
        Assert.IsFalse((bool)Field(fresh, "soundEnabled"));
        Assert.IsFalse((bool)Field(fresh, "vibrationEnabled"));
        Assert.IsFalse((bool)Field(fresh, "screenShakeEnabled"));
        Assert.IsFalse((bool)Field(fresh, "weatherEffectsEnabled"));
        Assert.AreEqual(1, Field(fresh, "qualityLevel"));
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private static void Set(object target, string name, object value)
    {
        target.GetType().GetField(name).SetValue(target, value);
    }

    private static Type Require(string name)
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null)
                return type;
        }
        throw new InvalidOperationException("Type missing: " + name);
    }
}
