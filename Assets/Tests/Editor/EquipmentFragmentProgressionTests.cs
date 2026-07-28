using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public sealed class EquipmentFragmentProgressionTests
{
    private Type saveType;
    private Type serviceType;
    private Type inventoryType;
    private Type customizationType;
    private Type familyType;
    private Type rarityType;

    [SetUp]
    public void SetUp()
    {
        saveType = Require("SaveData");
        serviceType = Require("EquipmentFragmentRewardService");
        inventoryType = Require("EquipmentFragmentInventory");
        customizationType = Require("EquipmentCustomization");
        familyType = Require("EquipmentFamilyKind");
        rarityType = Require("CollectionRarity");
    }

    [TestCase(1)]
    [TestCase(9)]
    public void NoFragmentsBeforeLevelTen(int level)
    {
        object save = EligibleSave();
        IList rewards = Grant(save, level, 1, Sequence(0f));
        Assert.AreEqual(0, rewards.Count);
        Assert.AreEqual(0, ((ICollection)Field(
            save, "equipmentFragments")).Count);
    }

    [TestCase(10)]
    [TestCase(11)]
    [TestCase(20)]
    [TestCase(50)]
    [TestCase(100)]
    public void EligibleRunAlwaysHasBowAndArrow(int level)
    {
        object save = EligibleSave();
        IList rewards = Grant(save, level, 1, Sequence(.99f, .99f, .5f));
        AssertCategoryCount(rewards, "Weapon", 1);
        AssertCategoryCount(rewards, "Projectile", 1);
    }

    [Test]
    public void SameSeedProducesSameRewardsAtEveryEligibleLevel()
    {
        string expected = RewardSignature(10, 80217);
        Assert.AreEqual(expected, RewardSignature(20, 80217));
        Assert.AreEqual(expected, RewardSignature(50, 80217));
        Assert.AreEqual(expected, RewardSignature(100, 80217));
    }

    [TestCase(10)]
    [TestCase(100)]
    public void HundredThousandRunsNeverMissEitherCategory(int level)
    {
        var random = new Random(20260728);
        object save = EligibleSave();
        for (int run = 1; run <= 100000; run++)
        {
            IList rewards = Grant(save, level, run,
                () => (float)random.NextDouble());
            AssertCategoryCount(rewards, "Weapon", 1);
            AssertCategoryCount(rewards, "Projectile", 1);
        }
    }

    [Test]
    public void LowGroupIsEquiprobable()
    {
        Dictionary<string, int> counts = RollCounts(
            "RollLowGroupRarity", 120000, 71);
        AssertShare(counts, "Common", 1f / 3f, .01f);
        AssertShare(counts, "Rare", 1f / 3f, .01f);
        AssertShare(counts, "Epic", 1f / 3f, .01f);
    }

    [Test]
    public void HighGroupUsesSixtyThirtyTenWeights()
    {
        Dictionary<string, int> counts = RollCounts(
            "RollHighGroupRarity", 120000, 91);
        AssertShare(counts, "Legendary", .60f, .01f);
        AssertShare(counts, "Mythic", .30f, .01f);
        AssertShare(counts, "Ancestral", .10f, .01f);
    }

    [Test]
    public void HighGroupIsSelectedSixtyPercentOverall()
    {
        Dictionary<string, int> counts = RollCounts(
            "RollFragmentRarity", 120000, 111);
        int high = counts["Legendary"] + counts["Mythic"] +
            counts["Ancestral"];
        Assert.AreEqual(.60f, high / 120000f, .01f);
    }

    [Test]
    public void RareArrowSelectionIncludesIceArrowEqually()
    {
        object arrow = Enum.Parse(familyType, "Projectile");
        object rare = Enum.Parse(rarityType, "Rare");
        var random = new Random(381);
        var counts = new Dictionary<string, int>
            { { "arrow_rare", 0 }, { "arrow_ice_rare", 0 } };
        const int rolls = 100000;
        for (int i = 0; i < rolls; i++)
        {
            object skin = Static(serviceType, "SelectFragmentEquipment",
                arrow, rare,
                new Func<float>(() => (float)random.NextDouble()));
            counts[(string)Field(skin, "FragmentEquipmentId")]++;
        }
        Assert.AreEqual(.50f, counts["arrow_rare"] / (float)rolls, .01f);
        Assert.AreEqual(.50f, counts["arrow_ice_rare"] / (float)rolls, .01f);
    }

    [Test]
    public void CategoryPoolsAreStrictlySeparated()
    {
        foreach (string rarityName in new[]
            { "Common", "Rare", "Epic", "Legendary", "Mythic", "Ancestral" })
        {
            object rarity = Enum.Parse(rarityType, rarityName);
            foreach (string familyName in new[] { "Weapon", "Projectile" })
            {
                object family = Enum.Parse(familyType, familyName);
                object skin = Static(serviceType, "SelectFragmentEquipment",
                    family, rarity, new Func<float>(() => .5f));
                Assert.AreEqual(family, Field(skin, "FamilyKind"));
            }
        }
    }

    [Test]
    public void CatalogContainsExpectedBowAndArrowIds()
    {
        var actual = new List<string>();
        foreach (string id in (IEnumerable)Static(
            serviceType, "GetRewardableEquipmentIds"))
            actual.Add(id);
        CollectionAssert.AreEquivalent(new[]
        {
            "bow_common", "bow_rare", "bow_epic", "bow_legendary",
            "bow_mythic", "bow_ancestral", "arrow_common", "arrow_rare",
            "arrow_ice_rare", "arrow_epic", "arrow_legendary",
            "arrow_mythic", "arrow_ancestral"
        }, actual);
    }

    [Test]
    public void ReopeningSameRunDoesNotCreditRewardsTwice()
    {
        object save = EligibleSave();
        IList first = Grant(save, 10, 17, Sequence(.1f, .2f, .3f));
        var balances = new Dictionary<string, int>();
        foreach (object reward in first)
            balances[(string)Field(reward, "equipmentId")] =
                Fragments(save, (string)Field(reward, "equipmentId"));
        IList reopened = Grant(save, 10, 17, Sequence(.9f));
        Assert.AreEqual(first.Count, reopened.Count);
        foreach (KeyValuePair<string, int> entry in balances)
            Assert.AreEqual(entry.Value, Fragments(save, entry.Key));
    }

    private Dictionary<string, int> RollCounts(
        string method, int rolls, int seed)
    {
        var random = new Random(seed);
        var counts = new Dictionary<string, int>();
        for (int i = 0; i < rolls; i++)
        {
            string rarity = Static(serviceType, method,
                new Func<float>(() => (float)random.NextDouble())).ToString();
            counts[rarity] = counts.ContainsKey(rarity) ?
                counts[rarity] + 1 : 1;
        }
        return counts;
    }

    private static void AssertShare(
        Dictionary<string, int> counts, string key, float expected,
        float tolerance)
    {
        int total = 0;
        foreach (int value in counts.Values) total += value;
        Assert.AreEqual(expected, counts[key] / (float)total, tolerance, key);
    }

    private string RewardSignature(int level, int seed)
    {
        object save = EligibleSave();
        var random = new Random(seed);
        IList rewards = Grant(save, level, 1,
            () => (float)random.NextDouble());
        var parts = new List<string>();
        foreach (object reward in rewards)
            parts.Add(Field(reward, "equipmentId") + ":" +
                Field(reward, "amount"));
        return string.Join("|", parts.ToArray());
    }

    private void AssertCategoryCount(
        IList rewards, string categoryName, int minimum)
    {
        object expected = Enum.Parse(familyType, categoryName);
        int count = 0;
        foreach (object reward in rewards)
            if (Equals(Field(reward, "equipmentType"), expected))
                count++;
        Assert.GreaterOrEqual(count, minimum);
    }

    private object EligibleSave()
    {
        object save = Activator.CreateInstance(saveType);
        Set(save, "playerRank", 1);
        Static(customizationType, "Migrate", save);
        return save;
    }

    private IList Grant(
        object save, int level, int run, Func<float> random)
    {
        object readOnly = Static(
            serviceType, "TryGrantForRun", save, level, run, random);
        var result = new ArrayList();
        foreach (object reward in (IEnumerable)readOnly)
            result.Add(reward);
        return result;
    }

    private int Fragments(object save, string id)
    {
        return (int)Static(inventoryType, "GetFragments", save, id);
    }

    private static Func<float> Sequence(params float[] values)
    {
        int index = 0;
        return () => values[Math.Min(index++, values.Length - 1)];
    }

    private static object Static(Type type, string name, params object[] args)
    {
        foreach (MethodInfo candidate in type.GetMethods(
            BindingFlags.Public | BindingFlags.Static))
            if (candidate.Name == name &&
                candidate.GetParameters().Length == args.Length)
                return candidate.Invoke(null, args);
        Assert.Fail("Missing method: " + type.Name + "." + name);
        return null;
    }

    private static object Field(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name);
        Assert.NotNull(field, "Missing field: " + name);
        return field.GetValue(target);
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
            if (type != null) return type;
        }
        throw new InvalidOperationException("Type missing: " + name);
    }
}
