using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class CharacterRosterTests
{
    private GameObject host;
    private Component manager;
    private Type categoryType;
    private object characterCategory;

    [SetUp]
    public void SetUp()
    {
        Type managerType = RequireType("CollectionManager");
        categoryType = RequireType("CollectionCategory");
        characterCategory = Enum.Parse(categoryType, "Character");
        host = new GameObject("CharacterRosterTests");
        manager = host.AddComponent(managerType);
        managerType.GetMethod("Initialize").Invoke(manager, null);
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(host);
    }

    [Test]
    public void ActiveCatalogHasExpectedIdentitiesAndNoLyra()
    {
        string[] expected = { "ROWAN", "EVORA", "HÉLINE", "KAËLYS", "GAVRON", "ANTHOR", "STICKMAN" };
        IList items = GetItems();
        Assert.AreEqual(expected.Length, items.Count);
        for (int i = 0; i < expected.Length; i++)
            Assert.AreEqual(expected[i], Field(items[i], "Name"));
        foreach (object item in items)
            Assert.AreNotEqual("LYRA", Field(item, "Name"));
    }

    [TestCase(1, "EVORA", "Common", 1)]
    [TestCase(2, "HÉLINE", "Epic", 40)]
    [TestCase(3, "KAËLYS", "Legendary", 60)]
    [TestCase(4, "GAVRON", "Mythic", 80)]
    [TestCase(5, "ANTHOR", "Ancestral", 100)]
    public void CharacterIdentityRarityRankAssetsAndBonusAreValid(
        int id, string name, string rarity, int rank)
    {
        object item = GetItem(id);
        Assert.AreEqual(name, Field(item, "Name"));
        Assert.AreEqual(rarity, Field(item, "Rarity").ToString());
        Assert.AreEqual(rank, Property(item, "RequiredRank"));
        Assert.AreEqual(0, Field(item, "FutureCharacterBonus"));

        string gameplayPath = (string)Field(item, "ResourcePath");
        string portraitPath = (string)Field(item, "PortraitResourcePath");
        Texture2D gameplay = Resources.Load<Texture2D>(gameplayPath);
        Texture2D portrait = Resources.Load<Texture2D>(portraitPath);
        Assert.IsNotNull(gameplay);
        Assert.IsNotNull(portrait);
        Assert.AreNotSame(gameplay, portrait);
        Assert.AreNotEqual(gameplayPath, portraitPath);
    }

    [Test]
    public void HistoricalIdOneResolvesToEvora()
    {
        Type evolution = RequireType("CharacterEvolutionSystem");
        Assert.AreEqual("EVORA", evolution.GetMethod("GetCharacterName").Invoke(null, new object[] { 1 }));
    }

    private IList GetItems()
    {
        return (IList)manager.GetType().GetMethod("GetItems").Invoke(
            manager, new[] { characterCategory });
    }

    private object GetItem(int id)
    {
        return manager.GetType().GetMethod("GetItem").Invoke(
            manager, new[] { characterCategory, (object)id });
    }

    private static object Field(object target, string name)
    {
        return target.GetType().GetField(name).GetValue(target);
    }

    private static object Property(object target, string name)
    {
        return target.GetType().GetProperty(name).GetValue(target, null);
    }

    private static Type RequireType(string name)
    {
        Type result = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(result, "Missing runtime type: " + name);
        return result;
    }
}
