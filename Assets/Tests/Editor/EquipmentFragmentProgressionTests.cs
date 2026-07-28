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
    private Type categoryType;
    private Type rarityType;

    [SetUp]
    public void SetUp()
    {
        saveType = Require("SaveData");
        serviceType = Require("EquipmentFragmentRewardService");
        inventoryType = Require("EquipmentFragmentInventory");
        customizationType = Require("EquipmentCustomization");
        categoryType = Require("CollectionCategory");
        rarityType = Require("CollectionRarity");
    }

    [TestCase(1, 0.20f)]
    [TestCase(9, 0.30f)]
    [TestCase(10, 0.35f)]
    [TestCase(20, 0.45f)]
    [TestCase(40, 0.55f)]
    [TestCase(60, 0.65f)]
    [TestCase(80, 0.75f)]
    public void ExtraOpportunityChanceUsesConfiguredTier(int level, float expected)
    {
        Assert.AreEqual(expected,
            (float)Static(serviceType, "GetBaseDropChance", level), 0.0001f);
    }

    [TestCase(5)]
    [TestCase(9)]
    public void NoGuaranteeBeforeLevelTen(int level)
    {
        object save = EligibleSave();
        IList rewards = Grant(save, level, 1, Sequence(0.999f));
        Assert.AreEqual(0, rewards.Count);
    }

    [TestCase(10)]
    [TestCase(15)]
    [TestCase(25)]
    [TestCase(45)]
    [TestCase(65)]
    [TestCase(85)]
    [TestCase(100)]
    public void CommonFragmentIsGuaranteedFromLevelTen(int level)
    {
        object save = EligibleSave();
        IList rewards = Grant(save, level, 1, Sequence(0f));
        object common = Enum.Parse(rarityType, "Common");
        Assert.IsTrue(ContainsFieldValue(rewards, "rarity", common));
    }

    [Test]
    public void DuplicateRewardsAreMergedAndCreditedOnlyOnce()
    {
        object save = EligibleSave();
        IList first = Grant(save, 100, 17, Sequence(0f));
        Assert.Greater(first.Count, 0);
        var balances = new Dictionary<string, int>();
        foreach (object reward in first)
        {
            string id = (string)Field(reward, "equipmentId");
            Assert.IsFalse(balances.ContainsKey(id), "Duplicate reward was not merged.");
            balances[id] = Fragments(save, id);
        }

        IList reopened = Grant(save, 100, 17, Sequence(0.5f));
        Assert.AreEqual(first.Count, reopened.Count);
        foreach (KeyValuePair<string, int> balance in balances)
            Assert.AreEqual(balance.Value, Fragments(save, balance.Key));
    }

    [Test]
    public void RewardCatalogContainsExactlyThirteenStableBowAndArrowIds()
    {
        var actual = new List<string>();
        foreach (object id in (IEnumerable)Static(
            serviceType, "GetRewardableEquipmentIds"))
            actual.Add((string)id);
        CollectionAssert.AreEquivalent(new[]
        {
            "bow_common", "bow_rare", "bow_epic", "bow_legendary",
            "bow_mythic", "bow_ancestral", "arrow_common", "arrow_rare",
            "arrow_epic", "arrow_legendary", "arrow_mythic",
            "arrow_ancestral", "arrow_ice_rare"
        }, actual);
        Assert.AreEqual(13, actual.Count);
        foreach (string id in actual)
        {
            Assert.IsFalse(id.Contains("crossbow"));
            Assert.IsFalse(id.Contains("bolt"));
        }
    }

    [Test]
    public void EveryRewardHasAnIconAndPositiveRarityWeight()
    {
        foreach (string categoryName in new[] { "Bow", "Arrow" })
        {
            object category = Enum.Parse(categoryType, categoryName);
            IList skins = (IList)Static(
                customizationType, "GetSortedSkins", category);
            foreach (object skin in skins)
            {
                Assert.IsNotEmpty((string)Field(skin, "ResourcePath"));
                object rarity = Field(skin, "Rarity");
                Assert.Greater((float)Static(
                    serviceType, "GetRarityWeight", rarity, 1), 0f);
            }
        }
    }

    [Test]
    public void FragmentRarityWeightsMatchRequiredDistribution()
    {
        var expected = new Dictionary<string, int>
        {
            { "Common", 25 }, { "Rare", 25 }, { "Epic", 25 },
            { "Legendary", 15 }, { "Mythic", 7 }, { "Ancestral", 3 }
        };
        int total = 0;
        foreach (KeyValuePair<string, int> entry in expected)
        {
            object rarity = Enum.Parse(rarityType, entry.Key);
            int weight = (int)(float)Static(
                serviceType, "GetRarityWeight", rarity, 1);
            Assert.AreEqual(entry.Value, weight, entry.Key);
            total += weight;
        }
        Assert.AreEqual(100, total);
        Assert.AreEqual(expected["Common"], expected["Rare"]);
        Assert.AreEqual(expected["Rare"], expected["Epic"]);
        Assert.Less(expected["Legendary"], expected["Epic"]);
        Assert.Less(expected["Mythic"], expected["Legendary"]);
        Assert.Less(expected["Ancestral"], expected["Mythic"]);
        Assert.IsTrue((bool)Static(
            serviceType, "ValidateFragmentRewardTable", false));
    }

    [Test]
    public void RewardGroupsContainExactlyTheExpectedEquipment()
    {
        var expected = new Dictionary<string, string[]>
        {
            { "Common", new[] { "bow_common", "arrow_common" } },
            { "Rare", new[] { "bow_rare", "arrow_rare", "arrow_ice_rare" } },
            { "Epic", new[] { "bow_epic", "arrow_epic" } },
            { "Legendary", new[] { "bow_legendary", "arrow_legendary" } },
            { "Mythic", new[] { "bow_mythic", "arrow_mythic" } },
            { "Ancestral", new[] { "bow_ancestral", "arrow_ancestral" } }
        };
        foreach (KeyValuePair<string, string[]> entry in expected)
        {
            object rarity = Enum.Parse(rarityType, entry.Key);
            var actual = new List<string>();
            foreach (string id in (IEnumerable)Static(
                serviceType, "GetRewardableEquipmentIds", rarity))
                actual.Add(id);
            CollectionAssert.AreEquivalent(entry.Value, actual, entry.Key);
        }
    }

    [Test]
    public void HundredThousandSeededRarityRollsMatchWeights()
    {
        var random = new Random(20260728);
        var counts = new Dictionary<string, int>();
        const int rolls = 100000;
        for (int i = 0; i < rolls; i++)
        {
            object rarity = Static(serviceType, "RollFragmentRarity",
                new Func<float>(() => (float)random.NextDouble()));
            string name = rarity.ToString();
            counts[name] = counts.ContainsKey(name) ? counts[name] + 1 : 1;
        }
        var expected = new Dictionary<string, float>
        {
            { "Common", .25f }, { "Rare", .25f }, { "Epic", .25f },
            { "Legendary", .15f }, { "Mythic", .07f }, { "Ancestral", .03f }
        };
        foreach (KeyValuePair<string, float> entry in expected)
            Assert.AreEqual(entry.Value, counts[entry.Key] / (float)rolls,
                .01f, entry.Key);
    }

    [Test]
    public void SeededSelectionIsFairInsideEveryRarityGroup()
    {
        foreach (string rarityName in new[]
            { "Common", "Rare", "Epic", "Legendary", "Mythic", "Ancestral" })
        {
            object rarity = Enum.Parse(rarityType, rarityName);
            var ids = new List<string>();
            foreach (string id in (IEnumerable)Static(
                serviceType, "GetRewardableEquipmentIds", rarity))
                ids.Add(id);
            var counts = new Dictionary<string, int>();
            foreach (string id in ids) counts[id] = 0;
            var random = new Random(1000 + Convert.ToInt32(rarity));
            const int rolls = 60000;
            for (int i = 0; i < rolls; i++)
            {
                object skin = Static(serviceType, "SelectFragmentEquipment",
                    rarity, new Func<float>(() => (float)random.NextDouble()));
                counts[(string)Field(skin, "FragmentEquipmentId")]++;
            }
            float expected = 1f / ids.Count;
            foreach (string id in ids)
                Assert.AreEqual(expected, counts[id] / (float)rolls, .01f, id);
        }
    }

    [TestCase(1, "bow_common", "arrow_common")]
    [TestCase(20, "bow_rare", "arrow_rare")]
    [TestCase(60, "bow_common", "arrow_common")]
    [TestCase(100, "bow_ancestral", "arrow_ancestral")]
    public void ProfileDoesNotChangeRarityDistribution(
        int rank, string bow, string arrow)
    {
        object save = EligibleSave();
        Set(save, "playerRank", rank);
        Set(save, "selectedWeaponSkinId", bow);
        Set(save, "selectedProjectileSkinId", arrow);
        foreach (string rarityName in new[]
            { "Common", "Rare", "Epic", "Legendary", "Mythic", "Ancestral" })
        {
            object rarity = Enum.Parse(rarityType, rarityName);
            Assert.Greater((float)Static(
                serviceType, "GetRarityWeight", rarity, rank), 0f);
            Assert.Greater(((ICollection)Static(
                serviceType, "GetRewardableEquipmentIds", rarity)).Count, 0);
        }
    }

    [Test]
    public void LowRankAndActiveEquipmentDoNotFilterHighRarityFragments()
    {
        object save = EligibleSave();
        Set(save, "playerRank", 1);
        Set(save, "selectedWeaponSkinId", "bow_common");
        Set(save, "selectedProjectileSkinId", "arrow_common");
        var random = new Random(9147);
        var seen = new HashSet<string>();
        for (int run = 1; run <= 20000; run++)
        {
            IList rewards = Grant(save, 100, run,
                () => (float)random.NextDouble());
            foreach (object reward in rewards)
                seen.Add((string)Field(reward, "equipmentId"));
        }
        Assert.IsTrue(seen.Contains("bow_ancestral"));
        Assert.IsTrue(seen.Contains("arrow_ancestral"));
    }

    [Test]
    public void TenThousandRunsCoverCatalogCategoriesAndMixedRarities()
    {
        object save = EligibleSave();
        var random = new Random(1729);
        var seen = new HashSet<string>();
        bool multiple = false;
        bool mixedRarities = false;
        bool mixedCategories = false;
        for (int run = 1; run <= 10000; run++)
        {
            IList rewards = Grant(
                save, 100, run, () => (float)random.NextDouble());
            var rarities = new HashSet<object>();
            var categories = new HashSet<object>();
            foreach (object reward in rewards)
            {
                seen.Add((string)Field(reward, "equipmentId"));
                rarities.Add(Field(reward, "rarity"));
                categories.Add(Field(reward, "equipmentType"));
            }
            multiple |= rewards.Count > 1;
            mixedRarities |= rarities.Count > 1;
            mixedCategories |= categories.Count > 1;
        }
        Assert.IsTrue(multiple);
        Assert.IsTrue(mixedRarities);
        Assert.IsTrue(mixedCategories);

        foreach (string categoryName in new[] { "Bow", "Arrow" })
        {
            object category = Enum.Parse(categoryType, categoryName);
            IList skins = (IList)Static(
                customizationType, "GetSortedSkins", category);
            foreach (object skin in skins)
            {
                bool rewardable = (bool)Field(skin, "UnlockedByDefault") ||
                    (int)Field(skin, "RequiredFragments") > 0;
                if (rewardable && (int)Field(skin, "RequiredRank") <= 100)
                    Assert.IsTrue(seen.Contains(
                        (string)Field(skin, "FragmentEquipmentId")),
                        (string)Field(skin, "Id"));
            }
        }
    }

    private object EligibleSave()
    {
        object save = Activator.CreateInstance(saveType);
        Set(save, "playerRank", 100);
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

    private static bool ContainsFieldValue(
        IList entries, string field, object expected)
    {
        foreach (object entry in entries)
            if (Equals(Field(entry, field), expected))
                return true;
        return false;
    }

    private static Func<float> Sequence(params float[] values)
    {
        int index = 0;
        return () => values[Math.Min(index++, values.Length - 1)];
    }

    private static object Static(Type type, string name, params object[] args)
    {
        MethodInfo method = null;
        foreach (MethodInfo candidate in type.GetMethods(
            BindingFlags.Public | BindingFlags.Static))
            if (candidate.Name == name &&
                candidate.GetParameters().Length == args.Length)
            {
                method = candidate;
                break;
            }
        Assert.NotNull(method, "Missing method: " + type.Name + "." + name);
        return method.Invoke(null, args);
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
            if (type != null)
                return type;
        }
        throw new InvalidOperationException("Type missing: " + name);
    }
}
