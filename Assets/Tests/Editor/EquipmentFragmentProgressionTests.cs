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

    private static readonly string[] Rarities =
        { "Common", "Rare", "Epic", "Legendary", "Mythic", "Ancestral" };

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

    [TestCase(9, 0, 0, 0, 0, 0, 0)]
    [TestCase(10, 100, 90, 80, 60, 40, 20)]
    [TestCase(20, 100, 91, 82, 63, 44, 25)]
    [TestCase(50, 100, 94, 88, 72, 56, 40)]
    [TestCase(100, 100, 99, 98, 87, 76, 65)]
    public void EffectiveChancesMatchProgression(
        int level, int common, int rare, int epic,
        int legendary, int mythic, int ancestral)
    {
        int[] expected = { common, rare, epic, legendary, mythic, ancestral };
        for (int i = 0; i < Rarities.Length; i++)
            Assert.AreEqual(expected[i], Chance(Rarities[i], level), Rarities[i]);
    }

    [Test]
    public void EffectiveChancesAreCappedAtOneHundred()
    {
        foreach (string rarity in Rarities)
            Assert.AreEqual(100, Chance(rarity, 10000), rarity);
    }

    [TestCase("Common", 1, 3)]
    [TestCase("Rare", 1, 2)]
    [TestCase("Epic", 1, 2)]
    [TestCase("Legendary", 1, 1)]
    [TestCase("Mythic", 1, 1)]
    [TestCase("Ancestral", 1, 1)]
    public void QuantityBoundsAreInclusiveAndNeverZero(
        string rarityName, int minimum, int maximum)
    {
        object rarity = Enum.Parse(rarityType, rarityName);
        Assert.AreEqual(minimum, Static(
            serviceType, "RollQuantity", rarity, new Func<float>(() => 0f)));
        Assert.AreEqual(maximum, Static(
            serviceType, "RollQuantity", rarity, new Func<float>(() => 1f)));
    }

    [Test]
    public void CommonRollsGuaranteeBowAndArrowWithoutExtraReward()
    {
        object save = EligibleSave();
        IList rewards = Grant(save, 10, 1, Sequence(.999f));
        AssertCategoryCount(rewards, "Weapon", 1);
        AssertCategoryCount(rewards, "Projectile", 1);
        Assert.AreEqual(2, rewards.Count);
        foreach (object reward in rewards)
            Assert.AreEqual("Common", Field(reward, "rarity").ToString());
    }

    [Test]
    public void HundredThousandLevelTenRunsNeverMissEitherCategory()
    {
        var random = new Random(20260728);
        object save = EligibleSave();
        for (int run = 1; run <= 100000; run++)
        {
            IList rewards = Grant(save, 10, run,
                () => (float)random.NextDouble());
            AssertCategoryCount(rewards, "Weapon", 1);
            AssertCategoryCount(rewards, "Projectile", 1);
        }
    }

    [TestCase(10, 100, 90, 80, 60, 40, 20)]
    [TestCase(20, 100, 91, 82, 63, 44, 25)]
    [TestCase(50, 100, 94, 88, 72, 56, 40)]
    [TestCase(100, 100, 99, 98, 87, 76, 65)]
    public void DeterministicStatisticsMatchEveryLevel(
        int level, int common, int rare, int epic,
        int legendary, int mythic, int ancestral)
    {
        int[] expected = { common, rare, epic, legendary, mythic, ancestral };
        const int simulations = 100000;
        foreach (string familyName in new[] { "Weapon", "Projectile" })
        {
            object family = Enum.Parse(familyType, familyName);
            var random = new Random(11731 + level + familyName.Length);
            int[] counts = new int[Rarities.Length];
            for (int run = 0; run < simulations; run++)
            {
                IList rewards = GenerateFamily(
                    familyName, level, () => (float)random.NextDouble());
                foreach (object reward in rewards)
                    counts[Array.IndexOf(
                        Rarities, Field(reward, "rarity").ToString())]++;
            }
            for (int i = 0; i < Rarities.Length; i++)
                Assert.AreEqual(expected[i] / 100f,
                    counts[i] / (float)simulations, .01f,
                    familyName + "/" + Rarities[i]);
        }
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
        foreach (string rarityName in Rarities)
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

    [Test]
    public void TwoSuccessiveRunsAccumulateExactFragmentTotals()
    {
        object save = EligibleSave();
        Add(save, "bow_common", 2);
        Add(save, "arrow_common", 4);
        Add(save, "arrow_ice_rare", 1);

        Apply(save, Reward("bow_common", "Weapon", 2),
            Reward("arrow_common", "Projectile", 3),
            Reward("arrow_ice_rare", "Projectile", 1));
        AssertTotals(save, 4, 7, 2);

        Static(serviceType, "BeginRun", save);
        Apply(save, Reward("bow_common", "Weapon", 1),
            Reward("arrow_common", "Projectile", 2),
            Reward("arrow_ice_rare", "Projectile", 2));
        AssertTotals(save, 5, 9, 4);
    }

    [Test]
    public void ThreeSuccessiveReplaysKeepGeneratingAndAccumulating()
    {
        object save = EligibleSave();
        IList previous = null;
        int previousArrowTotal = 0;
        for (int run = 1; run <= 4; run++)
        {
            Static(serviceType, "BeginRun", save);
            IList current = Grant(save, 10, run,
                Sequence(.01f * run, .11f * run, .21f * run));
            Assert.Greater(current.Count, 0);
            if (previous != null)
                Assert.AreNotSame(previous[0], current[0]);
            int currentArrowTotal = TotalForFamily(save, "Projectile");
            Assert.Greater(currentArrowTotal, previousArrowTotal);
            previousArrowTotal = currentArrowTotal;
            previous = current;
        }

        object reloaded = Activator.CreateInstance(saveType);
        reloaded = UnityEngine.JsonUtility.FromJson(
            UnityEngine.JsonUtility.ToJson(save), saveType);
        Assert.AreEqual(previousArrowTotal,
            TotalForFamily(reloaded, "Projectile"));
    }

    private int Chance(string rarityName, int level)
    {
        return (int)Static(serviceType, "GetEffectiveDropChance",
            Enum.Parse(rarityType, rarityName), level);
    }

    private IList GenerateFamily(
        string familyName, int level, Func<float> random)
    {
        var rewards = (IList)Activator.CreateInstance(
            typeof(List<>).MakeGenericType(Require("EquipmentFragmentReward")));
        Static(serviceType,
            familyName == "Weapon"
                ? "GenerateBowFragmentRewards"
                : "GenerateArrowFragmentRewards",
            level, random, rewards);
        return rewards;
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

    private void Add(object save, string id, int amount)
    {
        Static(inventoryType, "AddFragments", save, id, amount);
    }

    private object Reward(
        string id, string familyName, int amount)
    {
        object reward = Activator.CreateInstance(
            Require("EquipmentFragmentReward"));
        Set(reward, "equipmentId", id);
        Set(reward, "equipmentType", Enum.Parse(familyType, familyName));
        Set(reward, "amount", amount);
        return reward;
    }

    private void Apply(object save, params object[] rewards)
    {
        Type rewardType = Require("EquipmentFragmentReward");
        IList list = (IList)Activator.CreateInstance(
            typeof(List<>).MakeGenericType(rewardType));
        foreach (object reward in rewards)
            list.Add(reward);
        Static(serviceType, "ApplyRewards", save, list);
    }

    private void AssertTotals(
        object save, int bowCommon, int arrowCommon, int iceArrow)
    {
        Assert.AreEqual(bowCommon, Fragments(save, "bow_common"));
        Assert.AreEqual(arrowCommon, Fragments(save, "arrow_common"));
        Assert.AreEqual(iceArrow, Fragments(save, "arrow_ice_rare"));
    }

    private int TotalForFamily(object save, string familyName)
    {
        int total = 0;
        foreach (string id in (IEnumerable)Static(
            serviceType, "GetRewardableEquipmentIds"))
            if (id.StartsWith(
                    familyName == "Projectile" ? "arrow_" : "bow_",
                    StringComparison.Ordinal))
                total += Fragments(save, id);
        return total;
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
