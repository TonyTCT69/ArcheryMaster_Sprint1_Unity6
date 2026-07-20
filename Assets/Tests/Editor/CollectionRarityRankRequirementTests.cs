using System;
using System.Reflection;
using NUnit.Framework;

public sealed class CollectionRarityRankRequirementTests
{
    private Type rarityType;
    private MethodInfo getMinimumRank;
    private MethodInfo getRequiredRank;

    [SetUp]
    public void SetUp()
    {
        rarityType = RequireType("CollectionRarity");
        Type requirementType = RequireType("CollectionRarityRankRequirement");
        getMinimumRank = requirementType.GetMethod("GetMinimumRank");
        getRequiredRank = requirementType.GetMethod("GetRequiredRank");
    }

    [TestCase("Common", 0)]
    [TestCase("Rare", 20)]
    [TestCase("Epic", 40)]
    [TestCase("Legendary", 60)]
    [TestCase("Mythic", 80)]
    [TestCase("Ancestral", 100)]
    public void MinimumRankMatchesOfficialRarityTable(string rarity, int expected)
    {
        Assert.AreEqual(expected, MinimumRank(rarity));
    }

    [TestCase("Rare", 15, 20)]
    [TestCase("Rare", 35, 35)]
    [TestCase("Mythic", 70, 80)]
    [TestCase("Mythic", 90, 90)]
    [TestCase("Ancestral", 100, 100)]
    [TestCase("Ancestral", 101, 100)]
    public void RequiredRankUsesHigherRequirementAndNeverExceedsMaximum(
        string rarity, int itemRank, int expected)
    {
        Assert.AreEqual(expected, RequiredRank(rarity, itemRank));
    }

    [TestCase("Rare", 19, false)]
    [TestCase("Rare", 20, true)]
    [TestCase("Epic", 39, false)]
    [TestCase("Epic", 40, true)]
    [TestCase("Legendary", 59, false)]
    [TestCase("Legendary", 60, true)]
    [TestCase("Mythic", 79, false)]
    [TestCase("Mythic", 80, true)]
    [TestCase("Ancestral", 99, false)]
    [TestCase("Ancestral", 100, true)]
    public void BoundaryRankUnlocksExactlyAtRequirement(
        string rarity, int playerRank, bool expected)
    {
        Assert.AreEqual(expected, playerRank >= RequiredRank(rarity, 0));
    }

    private int MinimumRank(string rarity)
    {
        return (int)getMinimumRank.Invoke(null, new[] { Enum.Parse(rarityType, rarity) });
    }

    private int RequiredRank(string rarity, int itemRank)
    {
        return (int)getRequiredRank.Invoke(
            null,
            new[] { Enum.Parse(rarityType, rarity), (object)itemRank });
    }

    private static Type RequireType(string name)
    {
        Type result = Type.GetType(name + ", Assembly-CSharp");
        Assert.IsNotNull(result, "Missing runtime type: " + name);
        return result;
    }
}
