using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class StatisticsPersistenceTests
{
    private const string FruitsKey = "ARCHERY_MASTER_TOTAL_FRUITS_HIT";
    private const string VegetablesKey = "ARCHERY_MASTER_TOTAL_VEGETABLES_HIT";
    private const string VictimsKey = "ARCHERY_MASTER_TOTAL_VICTIM_HITS";

    private string fruitsBackup;
    private string vegetablesBackup;
    private string victimsBackup;
    private bool hadFruits;
    private bool hadVegetables;
    private bool hadVictims;

    [SetUp]
    public void SetUp()
    {
        Backup(FruitsKey, out hadFruits, out fruitsBackup);
        Backup(VegetablesKey, out hadVegetables, out vegetablesBackup);
        Backup(VictimsKey, out hadVictims, out victimsBackup);
    }

    [TearDown]
    public void TearDown()
    {
        Restore(FruitsKey, hadFruits, fruitsBackup);
        Restore(VegetablesKey, hadVegetables, vegetablesBackup);
        Restore(VictimsKey, hadVictims, victimsBackup);
        PlayerPrefs.Save();
    }

    [Test]
    public void DetailedHitStatisticsSurviveSaveAndReload()
    {
        Type saveType = Require("SaveData");
        Type saveSystemType = Require("SaveSystem");
        MethodInfo load = saveSystemType.GetMethod("Load");
        MethodInfo save = saveSystemType.GetMethod("Save");
        object data = load.Invoke(null, null);

        saveType.GetField("totalFruitsHit").SetValue(data, 12345678901L);
        saveType.GetField("totalVegetablesHit").SetValue(data, 23456789012L);
        saveType.GetField("totalVictimHits").SetValue(data, 34567890123L);

        save.Invoke(null, new[] { data });
        object reloaded = load.Invoke(null, null);

        Assert.AreEqual(
            12345678901L,
            saveType.GetField("totalFruitsHit").GetValue(reloaded));
        Assert.AreEqual(
            23456789012L,
            saveType.GetField("totalVegetablesHit").GetValue(reloaded));
        Assert.AreEqual(
            34567890123L,
            saveType.GetField("totalVictimHits").GetValue(reloaded));
    }

    private static void Backup(string key, out bool existed, out string value)
    {
        existed = PlayerPrefs.HasKey(key);
        value = PlayerPrefs.GetString(key, "");
    }

    private static void Restore(string key, bool existed, string value)
    {
        if (existed)
            PlayerPrefs.SetString(key, value);
        else
            PlayerPrefs.DeleteKey(key);
    }

    private static Type Require(string name)
    {
        Type type = Type.GetType(name + ", Assembly-CSharp");
        Assert.NotNull(type, "Type absent: " + name);
        return type;
    }
}
