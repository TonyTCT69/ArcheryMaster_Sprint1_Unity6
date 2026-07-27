using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class AchievementAndGoldRewardTests
{
    private Type saveType, achievementType, goldType;
    [SetUp] public void SetUp(){saveType=Require("SaveData");achievementType=Require("AchievementSystem");goldType=Require("GoldRewardRules");}

    [Test] public void MigrationInitializesMissingCollections()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("achievementProgress").SetValue(save,null);saveType.GetMethod("SanitizeForV4").Invoke(save,null);Assert.NotNull(saveType.GetField("achievementProgress").GetValue(save)); }

    [Test] public void AbsoluteProgressNeverRegressesAndCompletesOnce()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("bestCombo").SetValue(save,10);Sync(save);IList list=(IList)saveType.GetField("achievementProgress").GetValue(save);object p=Find(list,"best_combo_10");long at=(long)p.GetType().GetField("completedAtUnixTime").GetValue(p);saveType.GetField("bestCombo").SetValue(save,1);Sync(save);Assert.IsTrue((bool)p.GetType().GetField("isCompleted").GetValue(p));Assert.AreEqual(10L,p.GetType().GetField("currentValue").GetValue(p));Assert.AreEqual(at,p.GetType().GetField("completedAtUnixTime").GetValue(p)); }

    [Test] public void RewardAndLockedSelectionsAreIdempotent()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("bestCombo").SetValue(save,5);Sync(save);MethodInfo claim=achievementType.GetMethod("Claim");Assert.IsTrue((bool)claim.Invoke(null,new[]{save,(object)0}));Assert.IsFalse((bool)claim.Invoke(null,new[]{save,(object)0}));Assert.IsFalse((bool)achievementType.GetMethod("SelectTitle").Invoke(null,new[]{save,(object)"locked"})); }

    [Test] public void OnlyCompletedUnclaimedAchievementCanBeClaimed()
    { object save=Activator.CreateInstance(saveType);MethodInfo claim=achievementType.GetMethod("TryClaimReward");Assert.AreEqual("NotCompleted",claim.Invoke(null,new[]{save,(object)"best_combo_5"}).ToString());saveType.GetField("bestCombo").SetValue(save,5);Sync(save);Assert.AreEqual("Success",claim.Invoke(null,new[]{save,(object)"best_combo_5"}).ToString());Assert.AreEqual("AlreadyClaimed",claim.Invoke(null,new[]{save,(object)"best_combo_5"}).ToString()); }

    [Test] public void OwnedRewardIsIdempotentAndFinalizesClaim()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("bestCombo").SetValue(save,10);Sync(save);IList titles=(IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save);titles.Add("crossbow_novice");Assert.AreEqual("Success",achievementType.GetMethod("TryClaimReward").Invoke(null,new[]{save,(object)"best_combo_10"}).ToString());Assert.AreEqual(1,titles.Count); }

    [Test] public void InconsistentClaimRestoresRewardWithoutChangingClaimOrSelection()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("bestScore").SetValue(save,1000);Sync(save);IList progress=(IList)saveType.GetField("achievementProgress").GetValue(save);object item=Find(progress,"score_1000");item.GetType().GetField("isRewardClaimed").SetValue(item,true);Assert.IsTrue((bool)achievementType.GetMethod("RepairClaimedRewardState").Invoke(null,new[]{save}));Assert.IsTrue((bool)item.GetType().GetField("isRewardClaimed").GetValue(item));Assert.Contains("avatar_champion",(IList)saveType.GetField("unlockedAchievementAvatarIds").GetValue(save));Assert.AreEqual(-1,saveType.GetField("selectedAvatarId").GetValue(save));Assert.IsFalse((bool)achievementType.GetMethod("RepairClaimedRewardState").Invoke(null,new[]{save})); }

    [Test] public void ClaimedTitleIsRestoredAndUnclaimedTitleIsNotGranted()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("bestCombo").SetValue(save,10);Sync(save);IList progress=(IList)saveType.GetField("achievementProgress").GetValue(save);object item=Find(progress,"best_combo_10");Assert.IsFalse((bool)achievementType.GetMethod("RepairClaimedRewardState").Invoke(null,new[]{save}));Assert.IsFalse(((IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save)).Contains("crossbow_novice"));item.GetType().GetField("isRewardClaimed").SetValue(item,true);Assert.IsTrue((bool)achievementType.GetMethod("RepairClaimedRewardState").Invoke(null,new[]{save}));Assert.Contains("crossbow_novice",(IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save));Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save)); }

    [Test] public void AchievementAvatarSelectionSurvivesSanitization()
    { object save=Activator.CreateInstance(saveType);((IList)saveType.GetField("unlockedAchievementAvatarIds").GetValue(save)).Add("avatar_hawk");saveType.GetField("selectedAvatarId").SetValue(save,-1001);saveType.GetMethod("SanitizeForV4").Invoke(save,null);Assert.AreEqual(-1001,saveType.GetField("selectedAvatarId").GetValue(save));saveType.GetField("selectedAvatarId").SetValue(save,-1002);saveType.GetMethod("SanitizeForV4").Invoke(save,null);Assert.AreEqual(saveType.GetField("selectedArcherSkin").GetValue(save),saveType.GetField("selectedAvatarId").GetValue(save)); }

    [Test] public void RemovedGoldAchievementsAreIgnoredWithoutRevokingOwnedSkins()
    {
        object save=Activator.CreateInstance(saveType);
        IList progress=(IList)saveType.GetField("achievementProgress").GetValue(save);
        Type progressType=Require("AchievementProgressData");
        foreach(string id in new[]{"combo_10","accuracy_90","score_50000"})
        {
            object old=Activator.CreateInstance(progressType);
            old.GetType().GetField("achievementId").SetValue(old,id);
            old.GetType().GetField("isCompleted").SetValue(old,true);
            progress.Add(old);
        }
        ((IList)saveType.GetField("unlockedBoltSkinIds").GetValue(save)).Add("gold_bolt");
        ((IList)saveType.GetField("unlockedCrossbowSkinIds").GetValue(save)).Add("gold_crossbow");
        Sync(save);
        Assert.AreEqual("AchievementNotFound",achievementType.GetMethod("TryClaimReward").Invoke(null,new[]{save,(object)"combo_10"}).ToString());
        Assert.AreEqual("AchievementNotFound",achievementType.GetMethod("TryClaimReward").Invoke(null,new[]{save,(object)"accuracy_90"}).ToString());
        Assert.AreEqual("AchievementNotFound",achievementType.GetMethod("TryClaimReward").Invoke(null,new[]{save,(object)"score_50000"}).ToString());
        Assert.Contains("gold_bolt",(IList)saveType.GetField("unlockedBoltSkinIds").GetValue(save));
        Assert.Contains("gold_crossbow",(IList)saveType.GetField("unlockedCrossbowSkinIds").GetValue(save));
    }

    [Test] public void EveryRewardTypeCanBeClaimed()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("bestCombo").SetValue(save,10);saveType.GetField("bestScore").SetValue(save,1000);saveType.GetField("highestLevel").SetValue(save,50);saveType.GetField("goldTargetsHit").SetValue(save,25L);Sync(save);MethodInfo claim=achievementType.GetMethod("TryClaimReward");foreach(string id in new[]{"best_combo_5","best_combo_10","score_1000","level_50","gold_targets_25"})Assert.AreEqual("Success",claim.Invoke(null,new[]{save,(object)id}).ToString(),id);Assert.IsTrue((bool)saveType.GetField("goldTargetFeatureUnlocked").GetValue(save));Assert.IsTrue((bool)saveType.GetField("goldHealingVialFeatureUnlocked").GetValue(save)); }

    [Test] public void TitleSelectionSupportsNoneAndRejectsInvalidSavedTitle()
    { object save=Activator.CreateInstance(saveType);IList unlocked=(IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save);unlocked.Add("crossbow_novice");Assert.IsTrue((bool)achievementType.GetMethod("SelectTitle").Invoke(null,new[]{save,(object)"crossbow_novice"}));Assert.AreEqual("crossbow_novice",saveType.GetField("selectedProfileTitleId").GetValue(save));Assert.IsTrue((bool)achievementType.GetMethod("SelectTitle").Invoke(null,new[]{save,(object)""}));Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save));saveType.GetField("selectedProfileTitleId").SetValue(save,"missing");Assert.IsFalse((bool)achievementType.GetMethod("ValidateSelectedTitle").Invoke(null,new[]{save}));Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save)); }

    [Test] public void SelectedTitleAndNoneSurviveSaveReload()
    {
        const string key="ARCHERY_MASTER_ACHIEVEMENT_REWARD_STATE";
        bool existed=PlayerPrefs.HasKey(key);string backup=PlayerPrefs.GetString(key,"");
        try
        {
            Type saveSystem=Require("SaveSystem");object save=Activator.CreateInstance(saveType);
            IList unlocked=(IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save);
            unlocked.Add("crossbow_novice");
            saveType.GetField("selectedProfileTitleId").SetValue(save,"crossbow_novice");
            saveSystem.GetMethod("Save").Invoke(null,new[]{save});
            object loaded=saveSystem.GetMethod("Load").Invoke(null,null);
            Assert.AreEqual("crossbow_novice",saveType.GetField("selectedProfileTitleId").GetValue(loaded));
            saveType.GetField("selectedProfileTitleId").SetValue(loaded,"");
            saveSystem.GetMethod("Save").Invoke(null,new[]{loaded});
            object loadedNone=saveSystem.GetMethod("Load").Invoke(null,null);
            Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(loadedNone));
        }
        finally
        {
            if(existed)PlayerPrefs.SetString(key,backup);else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    [Test] public void UnknownUnlockedTitleCannotBeSelected()
    { object save=Activator.CreateInstance(saveType);((IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save)).Add("missing");Assert.IsFalse((bool)achievementType.GetMethod("SelectTitle").Invoke(null,new[]{save,(object)"missing"}));Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save)); }

    [Test] public void ClaimingTitleDoesNotAutoSelectIt()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("bestCombo").SetValue(save,10);Sync(save);Assert.AreEqual("Success",achievementType.GetMethod("TryClaimReward").Invoke(null,new[]{save,(object)"best_combo_10"}).ToString());Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save)); }

    [Test] public void PrecisionAchievementsAreReplacedBySavedBestComboThresholds()
    {
        Array all=(Array)achievementType.GetField("All").GetValue(null);
        int[] thresholds={5,10,20,35,50,100};int found=0;
        foreach(object definition in all)
        {
            Assert.AreNotEqual("Precision",definition.GetType().GetField("Category").GetValue(definition).ToString());
            if(definition.GetType().GetField("Condition").GetValue(definition).ToString()!="BestCombo")continue;
            Assert.Contains((int)definition.GetType().GetField("Target").GetValue(definition),thresholds);
            found++;
        }
        Assert.AreEqual(thresholds.Length,found);
    }

    [Test] public void ComboRewardCreditsGoldAndSingleBoltProgressionWithoutUnlockingEquipment()
    {
        object save=Activator.CreateInstance(saveType);
        saveType.GetField("bestCombo").SetValue(save,10);Sync(save);
        int before=(int)saveType.GetField("coins").GetValue(save);
        Assert.AreEqual("Success",achievementType.GetMethod("TryClaimReward").Invoke(null,new[]{save,(object)"best_combo_10"}).ToString());
        Assert.AreEqual(before+500,saveType.GetField("coins").GetValue(save));
        Type inventory=Require("EquipmentFragmentInventory");
        Type evolution=Require("BoltEvolutionSystem");
        string boltId=(string)evolution.GetField("ProgressionId").GetValue(null);
        Assert.AreEqual(4,inventory.GetMethod("GetFragments").Invoke(null,new[]{save,(object)boltId}));
        Assert.AreEqual(0,((IList)saveType.GetField("unlockedBoltSkinIds").GetValue(save)).Count);
        Assert.AreEqual(0,((IList)saveType.GetField("unlockedCrossbowSkinIds").GetValue(save)).Count);
    }

    [Test] public void EveryDefinedRewardHasAVisual()
    { Assert.IsTrue((bool)achievementType.GetMethod("ValidateRewardCatalog").Invoke(null,new object[]{false})); }

    [Test] public void AchievementFragmentLabelsNeverExposeEquipmentNames()
    {
        MethodInfo label=achievementType.GetMethod("GetFragmentRewardLabel");
        Assert.AreEqual("Fragments de carreau",label.Invoke(null,new object[]{"bolt",Enum.Parse(Require("AchievementFragmentType"),"Bolt")}));
        Assert.AreEqual("Fragments d'arbalète",label.Invoke(null,new object[]{"crossbow",Enum.Parse(Require("AchievementFragmentType"),"Crossbow")}));
        Array all=(Array)achievementType.GetField("All").GetValue(null);
        foreach(object definition in all)
        {
            Array rewards=(Array)definition.GetType().GetField("Rewards").GetValue(definition);
            foreach(object reward in rewards)
            {
                string display=(string)reward.GetType().GetField("displayName").GetValue(reward);
                Assert.IsFalse(display.Contains("Royal"),display);
                Assert.IsFalse(display.Contains("Phénix"),display);
                Assert.IsFalse(display.Contains("Dragon"),display);
                Assert.IsFalse(display.Contains("d'équipement"),display);
            }
        }
    }

    [Test] public void GoldDoublesOnlyTargetBonusAndStaysLocked()
    { Assert.AreEqual(8,goldType.GetMethod("GoldTargetBonus").Invoke(null,new object[]{4,true}));Assert.AreEqual(4,goldType.GetMethod("GoldTargetBonus").Invoke(null,new object[]{4,false}));Assert.IsFalse((bool)goldType.GetMethod("CanSpawnGoldTarget").Invoke(null,new object[]{false,false,4})); }

    [Test] public void GoldVialRequiresMissingLifeAndCooldownAndClamps()
    { MethodInfo can=goldType.GetMethod("CanSpawnGoldVial");Assert.IsFalse((bool)can.Invoke(null,new object[]{true,5,5,20,0,false}));Assert.IsFalse((bool)can.Invoke(null,new object[]{true,1,5,9,0,false}));Assert.IsTrue((bool)can.Invoke(null,new object[]{true,1,5,10,0,false}));Assert.AreEqual(5,goldType.GetMethod("RestoreAllLives").Invoke(null,new object[]{1,5})); }

    [Test] public void SelectableTitlesFollowCatalogOrderWithoutDuplicates()
    {
        object save=Activator.CreateInstance(saveType);
        IList titles=(IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save);
        titles.Add("crossbow_novice");titles.Add("crossbow_novice");titles.Add("missing");
        IList result=(IList)achievementType.GetMethod("GetUnlockedTitleIds").Invoke(null,new[]{save});
        Assert.AreEqual(1,result.Count);Assert.AreEqual("crossbow_novice",result[0]);
    }

    [Test] public void PermanentGoldRewardsRepairSpecialTargetUnlocks()
    {
        Type special=Require("SpecialGoldTargetSystem");object save=Activator.CreateInstance(saveType);
        saveType.GetField("goldTargetFeatureUnlocked").SetValue(save,true);
        Assert.IsTrue((bool)special.GetMethod("RepairPermanentUnlocks").Invoke(null,new[]{save}));
        IList ids=(IList)saveType.GetField("unlockedSpecialGoldTargetIds").GetValue(save);
        Assert.Contains("special_gold_fruit",ids);Assert.IsFalse((bool)special.GetMethod("RepairPermanentUnlocks").Invoke(null,new[]{save}));
        saveType.GetField("goldHealingVialFeatureUnlocked").SetValue(save,true);
        Assert.IsTrue((bool)special.GetMethod("RepairPermanentUnlocks").Invoke(null,new[]{save}));
        Assert.Contains("special_gold_healing_potion",ids);
    }

    [Test] public void GlobalGoldRollIsNearFourPercentOverTenThousandDraws()
    {
        Type special=Require("SpecialGoldTargetSystem");MethodInfo roll=special.GetMethod("Roll",new[]{typeof(bool),typeof(bool),typeof(bool),typeof(float),typeof(float)});
        System.Random random=new System.Random(230726);int hits=0;
        for(int i=0;i<10000;i++)if(roll.Invoke(null,new object[]{true,true,true,(float)random.NextDouble(),(float)random.NextDouble()}).ToString()!="None")hits++;
        double observed=hits/10000d;Assert.That(observed,Is.EqualTo(0.04d).Within(0.0075d),"observé="+observed);
    }

    [Test] public void GoldFruitAndPotionCountersKeepTheirClassifications()
    {
        Type special=Require("SpecialGoldTargetSystem");object save=Activator.CreateInstance(saveType);
        saveType.GetField("totalHits").SetValue(save,10);saveType.GetField("totalFruitsHit").SetValue(save,4L);
        special.GetMethod("RegisterGoldFruitHit").Invoke(null,new[]{save,(object)"apple"});
        Assert.AreEqual(1L,saveType.GetField("goldTargetsHit").GetValue(save));Assert.AreEqual(4L,saveType.GetField("totalFruitsHit").GetValue(save));
        special.GetMethod("RegisterGoldHealingPotionHit").Invoke(null,new[]{save});
        Assert.AreEqual(11,saveType.GetField("totalHits").GetValue(save));Assert.AreEqual(4L,saveType.GetField("totalFruitsHit").GetValue(save));Assert.AreEqual(2L,saveType.GetField("goldTargetsHit").GetValue(save));Assert.AreEqual(1L,saveType.GetField("goldHealingVialsCollected").GetValue(save));
        MethodInfo restoreGold = special.GetMethod("RestoreGoldLives");
        Assert.AreEqual(3,restoreGold.Invoke(null,new object[]{1,3}));
        Assert.AreEqual(3,restoreGold.Invoke(null,new object[]{2,3}));
        Assert.AreEqual(3,restoreGold.Invoke(null,new object[]{3,3}));
    }

    private void Sync(object save)=>achievementType.GetMethod("Synchronize").Invoke(null,new[]{save});
    private static object Find(IList list,string id){foreach(object item in list)if((string)item.GetType().GetField("achievementId").GetValue(item)==id)return item;Assert.Fail("Progression absente: "+id);return null;}
    private static Type Require(string name){Type type=Type.GetType(name+", Assembly-CSharp");Assert.NotNull(type,"Type absent: "+name);return type;}
}
