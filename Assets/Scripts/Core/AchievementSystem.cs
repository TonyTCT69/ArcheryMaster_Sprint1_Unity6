using System;
using System.Collections.Generic;
using UnityEngine;

public enum AchievementCategory { Progression, Score, Combo, Endurance, Collection, Special }
public enum AchievementConditionType { GamesPlayed, TotalTargetsHit, TotalFruitsHit, TotalVegetablesHit, SpecificTargetHit, BestCombo, BestScore, HighestLevel, CurrentRank, TotalExperience, SpecialTargetsHit, VictimHits, BowsUnlocked, ArrowsUnlocked, AvatarsUnlocked, GoldTargetsHit, GoldHealingVialsCollected, IceArrowUnlocked, IceArrowFruitHits }
public enum AchievementRewardType { ProfileTitle, Avatar, GoldTargetFeature, GoldHealingVialFeature }
public enum AchievementDifficulty { Easy, Medium, Hard, VeryHard, Exceptional }
public enum AchievementFragmentType { None, Bow, Arrow, RandomEquipment }
public enum ClaimRewardResult { Success, AchievementNotFound, ProgressNotFound, NotCompleted, AlreadyClaimed, RewardDefinitionMissing, RewardGrantFailed }

[Serializable]
public struct AchievementFragmentRewardRange
{
    public AchievementDifficulty difficulty;
    public int minimumFragments;
    public int maximumFragments;

    public AchievementFragmentRewardRange(AchievementDifficulty value, int minimum, int maximum)
    { difficulty=value; minimumFragments=minimum; maximumFragments=maximum; }
}

[Serializable]
public struct AchievementGoldRewardRange
{
    public AchievementDifficulty difficulty;
    public int minimumGold;
    public int maximumGold;

    public AchievementGoldRewardRange(AchievementDifficulty value, int minimum, int maximum)
    { difficulty=value; minimumGold=minimum; maximumGold=maximum; }
}

[Serializable]
public sealed class AchievementRewardDefinition
{
    public int goldAmount;
    public int fragmentAmount;
    public AchievementFragmentType fragmentType;
    public string titleId;
    public string avatarId;
    public AchievementRewardType featureType;
    public bool hasFeature;
    public string displayName;
    public Sprite previewSprite;
}

[Serializable]
public sealed class AchievementProgressData
{
    public string achievementId;
    public long currentValue;
    public bool isCompleted;
    public bool isRewardClaimed;
    public long completedAtUnixTime;
}

[CreateAssetMenu(menuName = "Archery Master/Achievements/Achievement")]
public sealed class AchievementDefinition : ScriptableObject
{
    public string id;
    public string displayName;
    [TextArea] public string description;
    public AchievementCategory category;
    public AchievementConditionType conditionType;
    public long targetValue;
    public Sprite icon;
    public bool hiddenUntilCompleted;
    public AchievementDifficulty difficulty;
    public AchievementRewardDefinition reward;
}

public sealed class RuntimeAchievementDefinition
{
    public readonly string Id, Name, Description;
    public readonly AchievementCategory Category;
    public readonly AchievementConditionType Condition;
    public readonly AchievementDifficulty Difficulty;
    public readonly int Target;
    public readonly string SubjectId;
    public readonly AchievementRewardDefinition[] Rewards;
    public int CoinReward => Rewards.Length == 0 ? 0 : Rewards[0].goldAmount;
    public int XpReward => 0;

    public RuntimeAchievementDefinition(string id, string name, string description,
        AchievementCategory category, AchievementConditionType condition, long target,
        AchievementDifficulty difficulty, AchievementRewardDefinition reward, string subjectId="")
    {
        Id=id; Name=name; Description=description; Category=category; Condition=condition;
        Difficulty=difficulty; Target=(int)Math.Min(int.MaxValue,Math.Max(0,target));
        SubjectId=subjectId??string.Empty;
        Rewards=reward==null?Array.Empty<AchievementRewardDefinition>():new[]{reward};
    }
}

public static class AchievementSystem
{
    public static readonly AchievementFragmentRewardRange[] EquipmentFragmentRanges =
    {
        new AchievementFragmentRewardRange(AchievementDifficulty.Easy,2,3),
        new AchievementFragmentRewardRange(AchievementDifficulty.Medium,4,6),
        new AchievementFragmentRewardRange(AchievementDifficulty.Hard,7,10),
        new AchievementFragmentRewardRange(AchievementDifficulty.VeryHard,12,16),
        new AchievementFragmentRewardRange(AchievementDifficulty.Exceptional,18,25)
    };

    public static readonly AchievementGoldRewardRange[] GoldRanges =
    {
        new AchievementGoldRewardRange(AchievementDifficulty.Easy,100,250),
        new AchievementGoldRewardRange(AchievementDifficulty.Medium,300,600),
        new AchievementGoldRewardRange(AchievementDifficulty.Hard,750,1200),
        new AchievementGoldRewardRange(AchievementDifficulty.VeryHard,1500,2500),
        new AchievementGoldRewardRange(AchievementDifficulty.Exceptional,3000,5000)
    };

    private static AchievementRewardDefinition Reward(int gold, int fragments=0,
        AchievementFragmentType fragmentType=AchievementFragmentType.None,
        string titleId="", string avatarId="", AchievementRewardType? feature=null)
    {
        var reward=new AchievementRewardDefinition
        {
            goldAmount=Mathf.Max(0,gold), fragmentAmount=Mathf.Max(0,fragments),
            fragmentType=fragments>0?fragmentType:AchievementFragmentType.None,
            titleId=titleId??"", avatarId=avatarId??"",
            featureType=feature.GetValueOrDefault(), hasFeature=feature.HasValue
        };
        reward.displayName=FormatReward(reward);
        reward.previewSprite=Resources.Load<Sprite>(GetPrimaryRewardSpritePath(reward));
        return reward;
    }

    public static readonly RuntimeAchievementDefinition[] All =
    {
        A("ice_arrow_unlock","Cœur de glace","Débloquez la Flèche de glace.",AchievementCategory.Collection,AchievementConditionType.IceArrowUnlocked,1,AchievementDifficulty.Medium,Reward(400,3,AchievementFragmentType.Arrow)),
        A("ice_arrow_hits_10","Première gelée","Détruisez 10 fruits avec la Flèche de glace.",AchievementCategory.Special,AchievementConditionType.IceArrowFruitHits,10,AchievementDifficulty.Medium,Reward(500,4,AchievementFragmentType.Arrow)),
        A("ice_arrow_hits_100","Hiver éternel","Détruisez 100 fruits avec la Flèche de glace.",AchievementCategory.Special,AchievementConditionType.IceArrowFruitHits,100,AchievementDifficulty.Hard,Reward(1200,7,AchievementFragmentType.Arrow)),
        A("best_combo_5","Première série","Atteignez un combo de 5.",AchievementCategory.Combo,AchievementConditionType.BestCombo,5,AchievementDifficulty.Easy,Reward(200)),
        A("best_combo_10","Combo confirmé","Atteignez un combo de 10.",AchievementCategory.Combo,AchievementConditionType.BestCombo,10,AchievementDifficulty.Medium,Reward(500,4,AchievementFragmentType.Arrow,"bow_novice")),
        A("score_1000","Premier millier","Obtenez un score de 1 000.",AchievementCategory.Score,AchievementConditionType.BestScore,1000,AchievementDifficulty.Easy,Reward(200,2,AchievementFragmentType.RandomEquipment,"","avatar_champion")),
        A("score_10000","Maître archer","Obtenez un score de 10 000.",AchievementCategory.Score,AchievementConditionType.BestScore,10000,AchievementDifficulty.Hard,Reward(1000,6,AchievementFragmentType.Bow,"master_archer")),
        A("level_25","Aventurier","Atteignez le niveau 25 au cours d'une partie.",AchievementCategory.Progression,AchievementConditionType.HighestLevel,25,AchievementDifficulty.Medium,Reward(500,3,AchievementFragmentType.RandomEquipment,"","avatar_adventurer")),
        A("level_50","Survivant","Atteignez le niveau 50.",AchievementCategory.Endurance,AchievementConditionType.HighestLevel,50,AchievementDifficulty.VeryHard,Reward(2000,10,AchievementFragmentType.RandomEquipment,feature:AchievementRewardType.GoldTargetFeature)),
        A("rank_50","Maître du jeu","Atteignez le rang 50.",AchievementCategory.Progression,AchievementConditionType.CurrentRank,50,AchievementDifficulty.Exceptional,Reward(4000,16,AchievementFragmentType.RandomEquipment,"game_master")),
        A("gold_targets_25","Chasseur d'or","Touchez 25 cibles Gold.",AchievementCategory.Special,AchievementConditionType.GoldTargetsHit,25,AchievementDifficulty.Hard,Reward(1000,6,AchievementFragmentType.RandomEquipment,feature:AchievementRewardType.GoldHealingVialFeature)),
        A("gold_targets_100","Légende dorée","Touchez 100 cibles Gold.",AchievementCategory.Special,AchievementConditionType.GoldTargetsHit,100,AchievementDifficulty.Exceptional,Reward(4500,18,AchievementFragmentType.RandomEquipment,"golden_legend")),
        A("gold_vials_10","Élixir de vie","Récupérez 10 fioles de soin Gold.",AchievementCategory.Special,AchievementConditionType.GoldHealingVialsCollected,10,AchievementDifficulty.VeryHard,Reward(2000,10,AchievementFragmentType.Arrow,"","avatar_alchemist")),
        A("best_combo_20","Combo redoutable","Atteignez un combo de 20.",AchievementCategory.Combo,AchievementConditionType.BestCombo,20,AchievementDifficulty.Hard,Reward(900,7,AchievementFragmentType.Bow,"careful_shooter")),
        A("best_combo_35","Combo implacable","Atteignez un combo de 35.",AchievementCategory.Combo,AchievementConditionType.BestCombo,35,AchievementDifficulty.VeryHard,Reward(1800,12,AchievementFragmentType.Arrow,"sure_eye")),
        A("best_combo_50","Maître du combo","Atteignez un combo de 50.",AchievementCategory.Combo,AchievementConditionType.BestCombo,50,AchievementDifficulty.VeryHard,Reward(2500,16,AchievementFragmentType.RandomEquipment,"precision_master")),
        A("best_combo_100","Légende du combo","Atteignez un combo de 100.",AchievementCategory.Combo,AchievementConditionType.BestCombo,100,AchievementDifficulty.Exceptional,Reward(5000,25,AchievementFragmentType.RandomEquipment,"shooting_legend")),
        A("fruits_hit_50","Panier garni","Touchez 50 fruits.",AchievementCategory.Collection,AchievementConditionType.TotalFruitsHit,50,AchievementDifficulty.Easy,Reward(200,0,AchievementFragmentType.None,"fruit_picker")),
        A("fruits_hit_250","Vergers en vue","Touchez 250 fruits.",AchievementCategory.Collection,AchievementConditionType.TotalFruitsHit,250,AchievementDifficulty.Medium,Reward(500,3,AchievementFragmentType.RandomEquipment,"orchard_guardian")),
        A("fruits_hit_1000","Maître fruitier","Touchez 1 000 fruits.",AchievementCategory.Collection,AchievementConditionType.TotalFruitsHit,1000,AchievementDifficulty.Hard,Reward(1000,6,AchievementFragmentType.RandomEquipment,"fruit_master")),
        A("apple_hit_25","Pommes au panier","Touchez 25 pommes.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,AchievementDifficulty.Easy,Reward(200,0,AchievementFragmentType.None,"apple_shooter"),"apple"),
        A("strawberry_hit_25","Rouge fraise","Touchez 25 fraises.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,AchievementDifficulty.Easy,Reward(200,0,AchievementFragmentType.None,"strawberry_shooter"),"strawberry"),
        A("dragon_fruit_hit_25","Écailles exotiques","Touchez 25 fruits du dragon.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,AchievementDifficulty.Hard,Reward(900,5,AchievementFragmentType.Bow,"dragon_fruit_hunter"),"dragon_fruit"),
        A("vegetables_hit_50","Potager précis","Touchez 50 légumes.",AchievementCategory.Collection,AchievementConditionType.TotalVegetablesHit,50,AchievementDifficulty.Easy,Reward(200,0,AchievementFragmentType.None,"garden_shooter")),
        A("vegetables_hit_250","Récolte experte","Touchez 250 légumes.",AchievementCategory.Collection,AchievementConditionType.TotalVegetablesHit,250,AchievementDifficulty.Medium,Reward(500,3,AchievementFragmentType.RandomEquipment,"garden_expert")),
        A("vegetables_hit_1000","Maître maraîcher","Touchez 1 000 légumes.",AchievementCategory.Collection,AchievementConditionType.TotalVegetablesHit,1000,AchievementDifficulty.Hard,Reward(1000,6,AchievementFragmentType.RandomEquipment,"garden_master")),
        A("carrot_hit_25","Carottes en série","Touchez 25 carottes.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,AchievementDifficulty.Easy,Reward(200,0,AchievementFragmentType.None,"carrot_shooter"),"carrot"),
        A("victim_hit_1","Oups...","Touchez la victime une fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,1,AchievementDifficulty.Easy,Reward(100,0,AchievementFragmentType.None,"oops")),
        A("victim_hit_10","Ça devient inquiétant","Touchez la victime 10 fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,10,AchievementDifficulty.Medium,Reward(400,2,AchievementFragmentType.RandomEquipment,"worrying_shooter")),
        A("victim_hit_50","Tireur maladroit","Touchez la victime 50 fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,50,AchievementDifficulty.Hard,Reward(800,4,AchievementFragmentType.RandomEquipment,"clumsy_shooter")),
        A("victim_hit_250","Danger public","Touchez la victime 250 fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,250,AchievementDifficulty.VeryHard,Reward(1800,8,AchievementFragmentType.RandomEquipment,"public_danger")),
        A("games_50","Habitué du pas de tir","Jouez 50 parties.",AchievementCategory.Endurance,AchievementConditionType.GamesPlayed,50,AchievementDifficulty.Hard,Reward(1000,6,AchievementFragmentType.RandomEquipment,"range_regular"))
    };

    private static RuntimeAchievementDefinition A(string id,string name,string description,
        AchievementCategory category,AchievementConditionType condition,long target,
        AchievementDifficulty difficulty,AchievementRewardDefinition reward,string subject="")
    {
        if(reward!=null)reward.displayName=FormatReward(reward,id);
        return new RuntimeAchievementDefinition(id,name,description,category,condition,target,difficulty,reward,subject);
    }

    public static int Count=>All.Length;
    public static void Synchronize(SaveData save)
    {
        if(save==null)return; EnsureCollections(save);
        var known=new HashSet<string>();
        for(int i=0;i<All.Length;i++)
        {
            var d=All[i]; if(!known.Add(d.Id)){Debug.LogError("Identifiant de succès dupliqué : "+d.Id);continue;}
            var p=Find(save,d.Id)??Add(save,d.Id);
            long official=d.Condition==AchievementConditionType.IceArrowUnlocked
                ? (save.unlockedProjectileSkinIds!=null&&save.unlockedProjectileSkinIds.Contains("arrow_ice_rare")?1:0)
                : d.Condition==AchievementConditionType.IceArrowFruitHits
                    ? save.iceArrowFruitHits : GetOfficialValue(save,d);
            p.currentValue=Math.Max(p.currentValue,official);
            if(!p.isCompleted&&p.currentValue>=d.Target)
            {p.isCompleted=true;p.completedAtUnixTime=DateTimeOffset.UtcNow.ToUnixTimeSeconds();AchievementEvents.RaiseCompleted(d);}
        }
    }

    public static int GetProgress(SaveData save,int index){Synchronize(save);var p=Valid(index)?Find(save,All[index].Id):null;return(int)Math.Min(int.MaxValue,p?.currentValue??0);}
    public static bool IsComplete(SaveData save,int index){Synchronize(save);var p=Valid(index)?Find(save,All[index].Id):null;return p!=null&&p.isCompleted;}
    public static bool IsClaimed(SaveData save,int index){Synchronize(save);var p=Valid(index)?Find(save,All[index].Id):null;return p!=null&&p.isRewardClaimed;}
    public static bool HasClaimable(SaveData save){Synchronize(save);for(int i=0;i<Count;i++)if(IsComplete(save,i)&&!IsClaimed(save,i))return true;return false;}
    public static int CountClaimed(SaveData save){Synchronize(save);int n=0;for(int i=0;i<Count;i++)if(IsComplete(save,i))n++;return n;}
    public static List<int> GetFiltered(bool all,AchievementCategory category){var r=new List<int>();for(int i=0;i<Count;i++)if(all||All[i].Category==category)r.Add(i);return r;}
    public static bool Claim(SaveData save,int index)=>Valid(index)&&TryClaimReward(save,All[index].Id)==ClaimRewardResult.Success;

    public static ClaimRewardResult TryClaimReward(SaveData save,string achievementId)
    {
        if(save==null||string.IsNullOrWhiteSpace(achievementId))return ClaimRewardResult.AchievementNotFound;
        Synchronize(save); RuntimeAchievementDefinition definition=FindDefinition(achievementId);
        if(definition==null)return ClaimRewardResult.AchievementNotFound;
        var progress=Find(save,achievementId);
        if(progress==null)return ClaimRewardResult.ProgressNotFound;
        if(!progress.isCompleted)return ClaimRewardResult.NotCompleted;
        if(progress.isRewardClaimed)return ClaimRewardResult.AlreadyClaimed;
        if(definition.Rewards.Length!=1)return ClaimRewardResult.RewardDefinitionMissing;

        AchievementRewardDefinition reward=definition.Rewards[0];
        if(!ValidateReward(reward))return ClaimRewardResult.RewardGrantFailed;
        Grant(save,reward,achievementId);
        progress.isRewardClaimed=true;
        SaveSystem.Save(save);
        AchievementEvents.RaiseRewardClaimed(definition);
        return ClaimRewardResult.Success;
    }

    public static bool RepairClaimedRewardState(SaveData save)
    {
        if(save==null)return false;EnsureCollections(save);bool repaired=false;
        for(int i=0;i<All.Length;i++)
        {
            var progress=Find(save,All[i].Id);
            if(progress==null||!progress.isCompleted||!progress.isRewardClaimed)continue;
            var reward=All[i].Rewards[0];
            if(!string.IsNullOrEmpty(reward.titleId)&&!save.unlockedProfileTitleIds.Contains(reward.titleId)){AddUnique(save.unlockedProfileTitleIds,reward.titleId);repaired=true;}
            if(!string.IsNullOrEmpty(reward.avatarId)&&!save.unlockedAchievementAvatarIds.Contains(reward.avatarId)){AddUnique(save.unlockedAchievementAvatarIds,reward.avatarId);repaired=true;}
            if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldTargetFeature&&!save.goldTargetFeatureUnlocked){save.goldTargetFeatureUnlocked=true;repaired=true;}
            if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldHealingVialFeature&&!save.goldHealingVialFeatureUnlocked){save.goldHealingVialFeatureUnlocked=true;repaired=true;}
        }
        return repaired;
    }

    public static bool IsRewardActuallyOwned(SaveData save,AchievementRewardDefinition reward)
    {
        if(save==null||reward==null)return false;EnsureCollections(save);
        if(!string.IsNullOrEmpty(reward.titleId)&&!save.unlockedProfileTitleIds.Contains(reward.titleId))return false;
        if(!string.IsNullOrEmpty(reward.avatarId)&&!save.unlockedAchievementAvatarIds.Contains(reward.avatarId))return false;
        if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldTargetFeature&&!save.goldTargetFeatureUnlocked)return false;
        if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldHealingVialFeature&&!save.goldHealingVialFeatureUnlocked)return false;
        return true;
    }

    public static bool SelectTitle(SaveData save,string id){EnsureCollections(save);if(save==null)return false;if(string.IsNullOrEmpty(id)){save.selectedProfileTitleId="";return true;}if(!IsKnownTitle(id)||!save.unlockedProfileTitleIds.Contains(id))return false;save.selectedProfileTitleId=id;return true;}
    public static bool IsKnownTitle(string id){if(string.IsNullOrEmpty(id))return false;for(int i=0;i<All.Length;i++)if(All[i].Rewards[0].titleId==id)return true;return false;}
    public static bool ValidateSelectedTitle(SaveData save){EnsureCollections(save);if(save==null||string.IsNullOrEmpty(save.selectedProfileTitleId))return true;if(IsKnownTitle(save.selectedProfileTitleId)&&save.unlockedProfileTitleIds.Contains(save.selectedProfileTitleId))return true;save.selectedProfileTitleId="";return false;}
    public static string GetTitleDisplayName(string id){if(string.IsNullOrEmpty(id))return"Aucun titre";return TitleName(id);}
    public static List<string> GetUnlockedTitleIds(SaveData save){EnsureCollections(save);var result=new List<string>();if(save==null)return result;for(int i=0;i<All.Length;i++){string id=All[i].Rewards[0].titleId;if(!string.IsNullOrEmpty(id)&&save.unlockedProfileTitleIds.Contains(id)&&!result.Contains(id))result.Add(id);}return result;}
    public static bool SelectBowSkin(SaveData save,string id){EnsureCollections(save);if(string.IsNullOrEmpty(id)||save.unlockedBowSkinIds.Contains(id)){save.selectedBowSkinId=id??"";return true;}return false;}
    public static bool SelectArrowSkin(SaveData save,string id){EnsureCollections(save);if(string.IsNullOrEmpty(id)||save.unlockedArrowSkinIds.Contains(id)){save.selectedArrowSkinId=id??"";return true;}return false;}

    public static bool ValidateRewardCatalog(bool logErrors=true)
    {
        bool valid=true;var ids=new HashSet<string>();
        for(int i=0;i<All.Length;i++)
        {
            var d=All[i];var r=d.Rewards.Length==1?d.Rewards[0]:null;
            if(r==null||!ids.Add(d.Id)||!ValidateReward(r)||r.previewSprite==null)
            {valid=false;if(logErrors)Debug.LogError("Récompense de succès invalide : "+d.Id);}
        }
        return valid;
    }

    public static string GetRewardSpritePath(AchievementRewardType type,string id)
    {
        if(type==AchievementRewardType.ProfileTitle)return"Textures/AchievementRewards/RewardIcon_ProfileTitle";
        if(id=="avatar_hawk")return"Textures/AchievementRewards/Avatar_Achievement_HawkEye";
        if(id=="avatar_champion")return"Textures/AchievementRewards/Avatar_Achievement_Champion";
        if(id=="avatar_adventurer")return"Textures/AchievementRewards/Avatar_Achievement_Adventurer";
        if(id=="avatar_alchemist")return"Textures/AchievementRewards/Avatar_Achievement_Alchemist";
        if(type==AchievementRewardType.GoldTargetFeature)return"Textures/AchievementRewards/RewardIcon_GoldTarget";
        if(type==AchievementRewardType.GoldHealingVialFeature)return"Textures/AchievementRewards/TargetSpecial_GoldHealingVial";
        return string.Empty;
    }

    private static string GetPrimaryRewardSpritePath(AchievementRewardDefinition reward)
    {
        if(!string.IsNullOrEmpty(reward.avatarId))return GetRewardSpritePath(AchievementRewardType.Avatar,reward.avatarId);
        if(!string.IsNullOrEmpty(reward.titleId))return GetRewardSpritePath(AchievementRewardType.ProfileTitle,reward.titleId);
        if(reward.hasFeature)return GetRewardSpritePath(reward.featureType,"");
        if(reward.fragmentAmount>0)return"Textures/Gameplay/fx_fragment";
        return"Textures/UI/Icons/icon_coin";
    }

    private static string FormatReward(AchievementRewardDefinition reward,string achievementId="")
    {
        var parts=new List<string>();
        if(reward.goldAmount>0)parts.Add(reward.goldAmount.ToString("N0")+" pièces");
        if(reward.fragmentAmount>0)parts.Add("+"+reward.fragmentAmount+" "+GetFragmentRewardLabel(achievementId,reward.fragmentType));
        if(!string.IsNullOrEmpty(reward.titleId))parts.Add("Titre : "+TitleName(reward.titleId));
        if(!string.IsNullOrEmpty(reward.avatarId))parts.Add("Avatar : "+AvatarName(reward.avatarId));
        if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldTargetFeature)parts.Add("Cibles Gold");
        if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldHealingVialFeature)parts.Add("Fiole de soin Gold");
        return string.Join("\n",parts);
    }

    private static bool ValidateReward(AchievementRewardDefinition reward)
        =>reward!=null&&reward.goldAmount>=0&&reward.fragmentAmount>=0&&
          (reward.goldAmount>0||reward.fragmentAmount>0||!string.IsNullOrEmpty(reward.titleId)||
           !string.IsNullOrEmpty(reward.avatarId)||reward.hasFeature)&&
          (reward.fragmentAmount==0||reward.fragmentType!=AchievementFragmentType.None);

    private static void Grant(SaveData save,AchievementRewardDefinition reward,string achievementId)
    {
        save.coins=Math.Max(0,save.coins+reward.goldAmount);
        if(reward.fragmentAmount>0)GrantFragments(save,reward.fragmentType,reward.fragmentAmount,achievementId);
        if(!string.IsNullOrEmpty(reward.titleId))AddUnique(save.unlockedProfileTitleIds,reward.titleId);
        if(!string.IsNullOrEmpty(reward.avatarId))AddUnique(save.unlockedAchievementAvatarIds,reward.avatarId);
        if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldTargetFeature)save.goldTargetFeatureUnlocked=true;
        if(reward.hasFeature&&reward.featureType==AchievementRewardType.GoldHealingVialFeature)save.goldHealingVialFeatureUnlocked=true;
    }

    private static void GrantFragments(SaveData save,AchievementFragmentType type,int amount,string achievementId)
    {
        if(type==AchievementFragmentType.RandomEquipment)
            type=(StableHash(achievementId)&1)==0?AchievementFragmentType.Bow:AchievementFragmentType.Arrow;
        if(type==AchievementFragmentType.Arrow)
        {
            EquipmentFragmentInventory.AddFragments(
                save,ArrowFragmentResource.Id,amount);
            return;
        }
        if(type!=AchievementFragmentType.Bow)return;
        EquipmentFragmentInventory.AddFragments(
            save,BowFragmentResource.Id,amount);
    }

    private static int StableHash(string value){unchecked{int hash=17;for(int i=0;i<(value?.Length??0);i++)hash=hash*31+value[i];return hash;}}
    public static string GetFragmentRewardLabel(string achievementId,AchievementFragmentType type)
    {
        if(type==AchievementFragmentType.RandomEquipment)
            type=(StableHash(achievementId)&1)==0?AchievementFragmentType.Bow:AchievementFragmentType.Arrow;
        return type==AchievementFragmentType.Arrow
            ? "Fragments de flèche" : "Fragments d'arc";
    }
    private static string TitleName(string id){switch(id){case"bow_novice":return"Novice de l'arc";case"master_archer":return"Maître archer";case"game_master":return"Maître du jeu";case"golden_legend":return"Légende dorée";case"careful_shooter":return"Tireur appliqué";case"sure_eye":return"Œil sûr";case"precision_master":return"Maître du combo";case"shooting_legend":return"Légende du combo";case"fruit_picker":return"Cueilleur";case"orchard_guardian":return"Gardien du verger";case"fruit_master":return"Maître fruitier";case"apple_shooter":return"Tireur de pommes";case"strawberry_shooter":return"Rouge fraise";case"dragon_fruit_hunter":return"Chasseur de dragons";case"garden_shooter":return"Tireur du potager";case"garden_expert":return"Expert du potager";case"garden_master":return"Maître maraîcher";case"carrot_shooter":return"Tireur de carottes";case"oops":return"Oups...";case"worrying_shooter":return"Tireur inquiétant";case"clumsy_shooter":return"Tireur maladroit";case"public_danger":return"Danger public";case"range_regular":return"Habitué du pas de tir";default:return id;}}
    private static string AvatarName(string id){switch(id){case"avatar_hawk":return"Œil de faucon";case"avatar_champion":return"Champion";case"avatar_adventurer":return"Aventurier";case"avatar_alchemist":return"Alchimiste";default:return id;}}
    private static RuntimeAchievementDefinition FindDefinition(string id){for(int i=0;i<All.Length;i++)if(All[i].Id==id)return All[i];return null;}
    private static long GetOfficialValue(SaveData s,RuntimeAchievementDefinition d){switch(d.Condition){case AchievementConditionType.GamesPlayed:return s.totalGames;case AchievementConditionType.TotalTargetsHit:return s.totalHits;case AchievementConditionType.TotalFruitsHit:return s.totalFruitsHit;case AchievementConditionType.TotalVegetablesHit:return s.totalVegetablesHit;case AchievementConditionType.SpecificTargetHit:if(s.targetHitCountsById!=null)foreach(var e in s.targetHitCountsById)if(e!=null&&e.targetId==d.SubjectId)return e.count;return 0;case AchievementConditionType.VictimHits:return s.totalVictimHits;case AchievementConditionType.BestCombo:return s.bestCombo;case AchievementConditionType.BestScore:return s.bestScore;case AchievementConditionType.HighestLevel:return s.highestLevel;case AchievementConditionType.CurrentRank:return s.playerRank;case AchievementConditionType.TotalExperience:return s.totalEarnedExperience;case AchievementConditionType.BowsUnlocked:return CountBits(s.unlockedBowsMask);case AchievementConditionType.ArrowsUnlocked:return CountBits(s.unlockedArrowsMask);case AchievementConditionType.GoldTargetsHit:return s.goldTargetsHit;case AchievementConditionType.GoldHealingVialsCollected:return s.goldHealingVialsCollected;default:return 0;}}
    private static void EnsureCollections(SaveData s){if(s==null)return;if(s.achievementProgress==null)s.achievementProgress=new List<AchievementProgressData>();if(s.unlockedProfileTitleIds==null)s.unlockedProfileTitleIds=new List<string>();if(s.unlockedAchievementAvatarIds==null)s.unlockedAchievementAvatarIds=new List<string>();if(s.unlockedBowSkinIds==null)s.unlockedBowSkinIds=new List<string>();if(s.unlockedArrowSkinIds==null)s.unlockedArrowSkinIds=new List<string>();if(s.equipmentFragments==null)s.equipmentFragments=new List<EquipmentFragmentEntry>();}
    private static AchievementProgressData Find(SaveData s,string id){for(int i=0;i<s.achievementProgress.Count;i++)if(s.achievementProgress[i]!=null&&s.achievementProgress[i].achievementId==id)return s.achievementProgress[i];return null;}
    private static AchievementProgressData Add(SaveData s,string id){var p=new AchievementProgressData{achievementId=id};s.achievementProgress.Add(p);return p;}
    private static void AddUnique(List<string> list,string id){if(!list.Contains(id))list.Add(id);}
    private static bool Valid(int i)=>i>=0&&i<All.Length;
    private static int CountBits(int value){int n=0;uint v=unchecked((uint)value);while(v!=0){n+=(int)(v&1);v>>=1;}return n;}
}

public static class AchievementEvents
{
    public static event Action<RuntimeAchievementDefinition> Completed;
    public static event Action<RuntimeAchievementDefinition> RewardClaimed;
    public static event Action<string> AchievementRewardClaimed;
    public static event Action AvatarsUnlockedChanged;
    public static event Action ProfileTitlesChanged;
    internal static void RaiseCompleted(RuntimeAchievementDefinition d)=>Completed?.Invoke(d);
    internal static void RaiseRewardClaimed(RuntimeAchievementDefinition d)
    {
        RewardClaimed?.Invoke(d);AchievementRewardClaimed?.Invoke(d.Id);
        var reward=d.Rewards.Length==0?null:d.Rewards[0];
        if(reward!=null&&!string.IsNullOrEmpty(reward.avatarId))AvatarsUnlockedChanged?.Invoke();
        if(reward!=null&&!string.IsNullOrEmpty(reward.titleId))ProfileTitlesChanged?.Invoke();
    }
}

public static class GoldRewardRules
{
    public const float GoldTargetSpawnChance=0.05f;
    public const float GoldVialSpawnChance=0.02f;
    public const int MinimumLevelsBetweenGoldVials=10;
    public static bool CanSpawnGoldTarget(bool unlocked,bool specialActive,int targetBonus)=>unlocked&&!specialActive&&targetBonus>0;
    public static int GoldTargetBonus(int normalTargetBonus,bool isGold)=>isGold?Math.Max(0,normalTargetBonus)*2:Math.Max(0,normalTargetBonus);
    public static bool CanSpawnGoldVial(bool unlocked,int lives,int maximum,int level,int lastLevel,bool otherSpecialActive)=>unlocked&&lives>0&&lives<maximum&&!otherSpecialActive&&level-lastLevel>=MinimumLevelsBetweenGoldVials;
    public static int RestoreAllLives(int lives,int maximum)=>Math.Min(Math.Max(0,maximum),Math.Max(0,lives)<Math.Max(0,maximum)?Math.Max(0,maximum):Math.Max(0,lives));
}
