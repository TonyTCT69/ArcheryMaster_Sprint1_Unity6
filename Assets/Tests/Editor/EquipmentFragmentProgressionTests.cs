using System;
using System.Collections.Generic;
using NUnit.Framework;

public sealed class EquipmentFragmentProgressionTests
{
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
            EquipmentFragmentRewardService.GetBaseDropChance(level), 0.0001f);
    }

    [TestCase(5)]
    [TestCase(9)]
    public void NoGuaranteeBeforeLevelTen(int level)
    {
        SaveData save = EligibleSave();
        IReadOnlyList<EquipmentFragmentReward> rewards =
            EquipmentFragmentRewardService.TryGrantForRun(
                save, level, 1, Sequence(0.999f));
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
        SaveData save = EligibleSave();
        IReadOnlyList<EquipmentFragmentReward> rewards =
            EquipmentFragmentRewardService.TryGrantForRun(
                save, level, 1, Sequence(0f));
        Assert.IsTrue(ContainsRarity(rewards, CollectionRarity.Common));
    }

    [Test]
    public void MultipleRewardsMergeDuplicatesAndCreditOnlyOnce()
    {
        SaveData save = EligibleSave();
        IReadOnlyList<EquipmentFragmentReward> first =
            EquipmentFragmentRewardService.TryGrantForRun(
                save, 100, 17, Sequence(0f));
        Assert.GreaterOrEqual(first.Count, 1);
        var ids = new HashSet<string>();
        foreach (EquipmentFragmentReward reward in first)
            Assert.IsTrue(ids.Add(reward.equipmentId), "Duplicate reward was not merged.");
        var balances = new Dictionary<string, int>();
        foreach (EquipmentFragmentReward reward in first)
            balances[reward.equipmentId] =
                EquipmentFragmentInventory.GetFragments(save, reward.equipmentId);

        IReadOnlyList<EquipmentFragmentReward> reopened =
            EquipmentFragmentRewardService.TryGrantForRun(
                save, 100, 17, Sequence(0.5f));
        Assert.AreEqual(first.Count, reopened.Count);
        foreach (KeyValuePair<string, int> balance in balances)
            Assert.AreEqual(balance.Value,
                EquipmentFragmentInventory.GetFragments(save, balance.Key));
    }

    [Test]
    public void TenThousandRunSimulationCoversCatalogCategoriesAndMixedRarities()
    {
        SaveData save = EligibleSave();
        var random = new Random(1729);
        var seen = new HashSet<string>();
        bool multiple = false;
        bool mixedRarities = false;
        bool mixedCategories = false;
        for (int run = 1; run <= 10000; run++)
        {
            IReadOnlyList<EquipmentFragmentReward> rewards =
                EquipmentFragmentRewardService.TryGrantForRun(
                    save, 100, run, () => (float)random.NextDouble());
            var rarities = new HashSet<CollectionRarity>();
            var categories = new HashSet<EquipmentFamilyKind>();
            foreach (EquipmentFragmentReward reward in rewards)
            {
                seen.Add(reward.equipmentId);
                rarities.Add(reward.rarity);
                categories.Add(reward.equipmentType);
            }
            multiple |= rewards.Count > 1;
            mixedRarities |= rarities.Count > 1;
            mixedCategories |= categories.Count > 1;
        }
        Assert.IsTrue(multiple);
        Assert.IsTrue(mixedRarities);
        Assert.IsTrue(mixedCategories);
        foreach (CollectionCategory category in new[]
                 { CollectionCategory.Bow, CollectionCategory.Arrow })
            foreach (EquipmentSkinDefinition skin in
                     EquipmentCustomization.GetSortedSkins(category))
                if (!string.IsNullOrWhiteSpace(skin.FragmentEquipmentId) &&
                    (skin.UnlockedByDefault || skin.RequiredFragments > 0) &&
                    skin.RequiredRank <= 100)
                    Assert.IsTrue(seen.Contains(skin.FragmentEquipmentId), skin.Id);
    }

    private static SaveData EligibleSave()
    {
        SaveData save = new SaveData { playerRank = 100 };
        EquipmentCustomization.Migrate(save);
        return save;
    }

    private static bool ContainsRarity(
        IReadOnlyList<EquipmentFragmentReward> rewards, CollectionRarity rarity)
    {
        for (int i = 0; i < rewards.Count; i++)
            if (rewards[i].rarity == rarity)
                return true;
        return false;
    }

    private static Func<float> Sequence(params float[] values)
    {
        int index = 0;
        return () => values[Math.Min(index++, values.Length - 1)];
    }
}
