using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class AchievementAndGoldRewardTests
{
    private Type saveType, achievementType, goldType;
    [SetUp] public void SetUp(){saveType=Require("SaveData");achievementType=Require("AchievementSystem");goldType=Require("GoldRewardRules");}

    [Test] public void MigrationInitializesMissingCollections()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("achievementProgress").SetValue(save,null);saveType.GetMethod("SanitizeForV4").Invoke(save,null);Assert.NotNull(saveType.GetField("achievementProgress").GetValue(save)); }

    [Test] public void AbsoluteProgressNeverRegressesAndCompletesOnce()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("totalHits").SetValue(save,100);Sync(save);IList list=(IList)saveType.GetField("achievementProgress").GetValue(save);object p=Find(list,"targets_hit_100");long at=(long)p.GetType().GetField("completedAtUnixTime").GetValue(p);saveType.GetField("totalHits").SetValue(save,1);Sync(save);Assert.IsTrue((bool)p.GetType().GetField("isCompleted").GetValue(p));Assert.AreEqual(100L,p.GetType().GetField("currentValue").GetValue(p));Assert.AreEqual(at,p.GetType().GetField("completedAtUnixTime").GetValue(p)); }

    [Test] public void RewardAndLockedSelectionsAreIdempotent()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("totalHits").SetValue(save,1);Sync(save);MethodInfo claim=achievementType.GetMethod("Claim");Assert.IsTrue((bool)claim.Invoke(null,new[]{save,(object)0}));Assert.IsFalse((bool)claim.Invoke(null,new[]{save,(object)0}));Assert.IsFalse((bool)achievementType.GetMethod("SelectTitle").Invoke(null,new[]{save,(object)"locked"})); }

    [Test] public void TitleSelectionSupportsNoneAndRejectsInvalidSavedTitle()
    { object save=Activator.CreateInstance(saveType);IList unlocked=(IList)saveType.GetField("unlockedProfileTitleIds").GetValue(save);unlocked.Add("crossbow_novice");Assert.IsTrue((bool)achievementType.GetMethod("SelectTitle").Invoke(null,new[]{save,(object)"crossbow_novice"}));Assert.AreEqual("crossbow_novice",saveType.GetField("selectedProfileTitleId").GetValue(save));Assert.IsTrue((bool)achievementType.GetMethod("SelectTitle").Invoke(null,new[]{save,(object)""}));Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save));saveType.GetField("selectedProfileTitleId").SetValue(save,"missing");Assert.IsFalse((bool)achievementType.GetMethod("ValidateSelectedTitle").Invoke(null,new[]{save}));Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save)); }

    [Test] public void ClaimingTitleDoesNotAutoSelectIt()
    { object save=Activator.CreateInstance(saveType);saveType.GetField("totalHits").SetValue(save,1);Sync(save);Assert.IsTrue((bool)achievementType.GetMethod("Claim").Invoke(null,new[]{save,(object)0}));Assert.AreEqual("",saveType.GetField("selectedProfileTitleId").GetValue(save)); }

    [Test] public void EveryDefinedRewardHasAVisual()
    { Assert.IsTrue((bool)achievementType.GetMethod("ValidateRewardCatalog").Invoke(null,new object[]{false})); }

    [Test] public void GoldDoublesOnlyTargetBonusAndStaysLocked()
    { Assert.AreEqual(8,goldType.GetMethod("GoldTargetBonus").Invoke(null,new object[]{4,true}));Assert.AreEqual(4,goldType.GetMethod("GoldTargetBonus").Invoke(null,new object[]{4,false}));Assert.IsFalse((bool)goldType.GetMethod("CanSpawnGoldTarget").Invoke(null,new object[]{false,false,4})); }

    [Test] public void GoldVialRequiresMissingLifeAndCooldownAndClamps()
    { MethodInfo can=goldType.GetMethod("CanSpawnGoldVial");Assert.IsFalse((bool)can.Invoke(null,new object[]{true,5,5,20,0,false}));Assert.IsFalse((bool)can.Invoke(null,new object[]{true,1,5,9,0,false}));Assert.IsTrue((bool)can.Invoke(null,new object[]{true,1,5,10,0,false}));Assert.AreEqual(5,goldType.GetMethod("RestoreAllLives").Invoke(null,new object[]{1,5})); }

    private void Sync(object save)=>achievementType.GetMethod("Synchronize").Invoke(null,new[]{save});
    private static object Find(IList list,string id){foreach(object item in list)if((string)item.GetType().GetField("achievementId").GetValue(item)==id)return item;Assert.Fail("Progression absente: "+id);return null;}
    private static Type Require(string name){Type type=Type.GetType(name+", Assembly-CSharp");Assert.NotNull(type,"Type absent: "+name);return type;}
}
