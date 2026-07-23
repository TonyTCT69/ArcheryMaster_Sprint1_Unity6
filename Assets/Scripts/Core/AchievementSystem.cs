using System;
using System.Collections.Generic;
using UnityEngine;

public enum AchievementCategory { Progression, Precision, Score, Combo, Endurance, Collection, Special }
public enum AchievementConditionType { GamesPlayed, TotalTargetsHit, TotalFruitsHit, TotalVegetablesHit, SpecificTargetHit, ConsecutiveHits, BestCombo, BestScore, HighestLevel, CurrentRank, TotalExperience, TargetsHitWithoutMiss, SpecialTargetsHit, VictimHits, CrossbowsUnlocked, BoltsUnlocked, AvatarsUnlocked, GoldTargetsHit, GoldHealingVialsCollected, WeaponMasteryLevel, ProjectileMasteryLevel }
public enum AchievementRewardType { ProfileTitle, Avatar, CrossbowSkin, BoltSkin, GoldTargetFeature, GoldHealingVialFeature }
public enum ClaimRewardResult { Success, AchievementNotFound, ProgressNotFound, NotCompleted, AlreadyClaimed, RewardDefinitionMissing, RewardGrantFailed }

[Serializable]
public sealed class AchievementProgressData
{
    public string achievementId;
    public long currentValue;
    public bool isCompleted;
    public bool isRewardClaimed;
    public long completedAtUnixTime;
}

[Serializable]
public sealed class AchievementRewardDefinition
{
    public AchievementRewardType rewardType;
    public string rewardId;
    public string displayName;
    public Sprite previewSprite;

    public AchievementRewardDefinition(AchievementRewardType type, string id, string name)
    { rewardType = type; rewardId = id; displayName = name; }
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
    public AchievementRewardDefinition[] rewards;
}

public sealed class RuntimeAchievementDefinition
{
    public readonly string Id, Name, Description;
    public readonly AchievementCategory Category;
    public readonly AchievementConditionType Condition;
    public readonly int Target;
    public readonly string SubjectId;
    public int CoinReward => 0;
    public int XpReward => 0;
    public readonly AchievementRewardDefinition[] Rewards;
    public RuntimeAchievementDefinition(string id, string name, string description, AchievementCategory category, AchievementConditionType condition, long target, params AchievementRewardDefinition[] rewards)
        : this(id,name,description,category,condition,target,string.Empty,rewards) {}
    public RuntimeAchievementDefinition(string id, string name, string description, AchievementCategory category, AchievementConditionType condition, long target, string subjectId, params AchievementRewardDefinition[] rewards)
    { Id=id; Name=name; Description=description; Category=category; Condition=condition; Target=(int)Math.Min(int.MaxValue,Math.Max(0,target)); SubjectId=subjectId??string.Empty; Rewards=rewards ?? Array.Empty<AchievementRewardDefinition>(); }
}

public static class AchievementSystem
{
    private static AchievementRewardDefinition R(AchievementRewardType t,string id,string n)
    {
        var reward=new AchievementRewardDefinition(t,id,n);
        reward.previewSprite=Resources.Load<Sprite>(GetRewardSpritePath(t,id));
        return reward;
    }
    public static string GetRewardSpritePath(AchievementRewardType type,string id)
    {
        if(type==AchievementRewardType.ProfileTitle)return "Textures/AchievementRewards/RewardIcon_ProfileTitle";
        if(id=="avatar_hawk")return "Textures/AchievementRewards/Avatar_Achievement_HawkEye";
        if(id=="avatar_champion")return "Textures/AchievementRewards/Avatar_Achievement_Champion";
        if(id=="avatar_adventurer")return "Textures/AchievementRewards/Avatar_Achievement_Adventurer";
        if(id=="avatar_alchemist")return "Textures/AchievementRewards/Avatar_Achievement_Alchemist";
        if(id=="gold_crossbow")return "Textures/AchievementRewards/CrossbowSkin_Gold";
        if(id=="gold_bolt")return "Textures/AchievementRewards/BoltSkin_Gold";
        if(id=="gold_targets")return "Textures/AchievementRewards/RewardIcon_GoldTarget";
        if(id=="gold_healing_vial")return "Textures/AchievementRewards/TargetSpecial_GoldHealingVial";
        return string.Empty;
    }
    public static bool ValidateRewardCatalog(bool logErrors=true)
    {
        bool valid=true;var ids=new HashSet<string>();
        for(int i=0;i<All.Length;i++)for(int j=0;j<All[i].Rewards.Length;j++)
        {var r=All[i].Rewards[j];if(r==null||string.IsNullOrWhiteSpace(r.rewardId)||string.IsNullOrWhiteSpace(r.displayName)||r.previewSprite==null||!ids.Add(r.rewardId))
        {valid=false;if(logErrors)Debug.LogError("Récompense de succès invalide ou sans visuel : "+(r?.rewardId??"<null>"));}}
        return valid;
    }
    public static readonly RuntimeAchievementDefinition[] All =
    {
        new RuntimeAchievementDefinition("first_target_hit","Premier succès","Touchez votre première cible.",AchievementCategory.Precision,AchievementConditionType.TotalTargetsHit,1,R(AchievementRewardType.ProfileTitle,"crossbow_novice","Novice de l'arbalète")),
        new RuntimeAchievementDefinition("targets_hit_100","Tireur confirmé","Touchez 100 cibles.",AchievementCategory.Precision,AchievementConditionType.TotalTargetsHit,100,R(AchievementRewardType.Avatar,"avatar_hawk","Avatar Œil de faucon")),
        new RuntimeAchievementDefinition("combo_10","Infaillible","Atteignez un combo de 10.",AchievementCategory.Combo,AchievementConditionType.BestCombo,10,R(AchievementRewardType.ProfileTitle,"infallible","Infaillible"),R(AchievementRewardType.BoltSkin,"gold_bolt","Carreau Gold")),
        new RuntimeAchievementDefinition("score_1000","Premier millier","Obtenez un score de 1 000.",AchievementCategory.Score,AchievementConditionType.BestScore,1000,R(AchievementRewardType.Avatar,"avatar_champion","Avatar Champion")),
        new RuntimeAchievementDefinition("score_10000","Maître archer","Obtenez un score de 10 000.",AchievementCategory.Score,AchievementConditionType.BestScore,10000,R(AchievementRewardType.ProfileTitle,"master_archer","Maître archer")),
        new RuntimeAchievementDefinition("score_50000","Légende","Obtenez un score de 50 000.",AchievementCategory.Score,AchievementConditionType.BestScore,50000,R(AchievementRewardType.CrossbowSkin,"gold_crossbow","Arbalète Gold")),
        new RuntimeAchievementDefinition("level_25","Aventurier","Atteignez le niveau 25 au cours d'une partie.",AchievementCategory.Progression,AchievementConditionType.HighestLevel,25,R(AchievementRewardType.Avatar,"avatar_adventurer","Avatar Aventurier")),
        new RuntimeAchievementDefinition("level_50","Survivant","Atteignez le niveau 50.",AchievementCategory.Endurance,AchievementConditionType.HighestLevel,50,R(AchievementRewardType.GoldTargetFeature,"gold_targets","Cibles Gold")),
        new RuntimeAchievementDefinition("rank_50","Maître du jeu","Atteignez le rang 50.",AchievementCategory.Progression,AchievementConditionType.CurrentRank,50,R(AchievementRewardType.ProfileTitle,"game_master","Maître du jeu")),
        new RuntimeAchievementDefinition("gold_targets_25","Chasseur d'or","Touchez 25 cibles Gold.",AchievementCategory.Special,AchievementConditionType.GoldTargetsHit,25,R(AchievementRewardType.GoldHealingVialFeature,"gold_healing_vial","Fiole de soin Gold")),
        new RuntimeAchievementDefinition("gold_targets_100","Légende dorée","Touchez 100 cibles Gold.",AchievementCategory.Special,AchievementConditionType.GoldTargetsHit,100,R(AchievementRewardType.ProfileTitle,"golden_legend","Légende dorée")),
        new RuntimeAchievementDefinition("gold_vials_10","Élixir de vie","Récupérez 10 fioles de soin Gold.",AchievementCategory.Special,AchievementConditionType.GoldHealingVialsCollected,10,R(AchievementRewardType.Avatar,"avatar_alchemist","Avatar Alchimiste"))
        ,new RuntimeAchievementDefinition("targets_hit_50","Tireur applique","Touchez 50 cibles.",AchievementCategory.Precision,AchievementConditionType.TotalTargetsHit,50,R(AchievementRewardType.ProfileTitle,"careful_shooter","Tireur applique"))
        ,new RuntimeAchievementDefinition("targets_hit_250","Oeil sur","Touchez 250 cibles.",AchievementCategory.Precision,AchievementConditionType.TotalTargetsHit,250,R(AchievementRewardType.ProfileTitle,"sure_eye","Oeil sur"))
        ,new RuntimeAchievementDefinition("targets_hit_1000","Maitre de la precision","Touchez 1 000 cibles.",AchievementCategory.Precision,AchievementConditionType.TotalTargetsHit,1000,R(AchievementRewardType.ProfileTitle,"precision_master","Maitre de la precision"))
        ,new RuntimeAchievementDefinition("targets_hit_5000","Legende du tir","Touchez 5 000 cibles.",AchievementCategory.Precision,AchievementConditionType.TotalTargetsHit,5000,R(AchievementRewardType.ProfileTitle,"shooting_legend","Legende du tir"))
        ,new RuntimeAchievementDefinition("fruits_hit_50","Panier garni","Touchez 50 fruits.",AchievementCategory.Collection,AchievementConditionType.TotalFruitsHit,50,R(AchievementRewardType.ProfileTitle,"fruit_picker","Cueilleur"))
        ,new RuntimeAchievementDefinition("fruits_hit_250","Vergers en vue","Touchez 250 fruits.",AchievementCategory.Collection,AchievementConditionType.TotalFruitsHit,250,R(AchievementRewardType.ProfileTitle,"orchard_guardian","Gardien du verger"))
        ,new RuntimeAchievementDefinition("fruits_hit_1000","Maitre fruitier","Touchez 1 000 fruits.",AchievementCategory.Collection,AchievementConditionType.TotalFruitsHit,1000,R(AchievementRewardType.ProfileTitle,"fruit_master","Maitre fruitier"))
        ,new RuntimeAchievementDefinition("apple_hit_25","Pommes au panier","Touchez 25 pommes.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,"apple",R(AchievementRewardType.ProfileTitle,"apple_shooter","Tireur de pommes"))
        ,new RuntimeAchievementDefinition("strawberry_hit_25","Rouge fraise","Touchez 25 fraises.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,"strawberry",R(AchievementRewardType.ProfileTitle,"strawberry_shooter","Rouge fraise"))
        ,new RuntimeAchievementDefinition("dragon_fruit_hit_25","Ecailles exotiques","Touchez 25 fruits du dragon.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,"dragon_fruit",R(AchievementRewardType.ProfileTitle,"dragon_fruit_hunter","Chasseur de dragons"))
        ,new RuntimeAchievementDefinition("vegetables_hit_50","Potager precis","Touchez 50 legumes.",AchievementCategory.Collection,AchievementConditionType.TotalVegetablesHit,50,R(AchievementRewardType.ProfileTitle,"garden_shooter","Tireur du potager"))
        ,new RuntimeAchievementDefinition("vegetables_hit_250","Recolte experte","Touchez 250 legumes.",AchievementCategory.Collection,AchievementConditionType.TotalVegetablesHit,250,R(AchievementRewardType.ProfileTitle,"garden_expert","Expert du potager"))
        ,new RuntimeAchievementDefinition("vegetables_hit_1000","Maitre maraicher","Touchez 1 000 legumes.",AchievementCategory.Collection,AchievementConditionType.TotalVegetablesHit,1000,R(AchievementRewardType.ProfileTitle,"garden_master","Maitre maraicher"))
        ,new RuntimeAchievementDefinition("carrot_hit_25","Carottes en serie","Touchez 25 carottes.",AchievementCategory.Collection,AchievementConditionType.SpecificTargetHit,25,"carrot",R(AchievementRewardType.ProfileTitle,"carrot_shooter","Tireur de carottes"))
        ,new RuntimeAchievementDefinition("victim_hit_1","Oups...","Touchez la victime une fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,1,R(AchievementRewardType.ProfileTitle,"oops","Oups..."))
        ,new RuntimeAchievementDefinition("victim_hit_10","Ca devient inquietant","Touchez la victime 10 fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,10,R(AchievementRewardType.ProfileTitle,"worrying_shooter","Tireur inquietant"))
        ,new RuntimeAchievementDefinition("victim_hit_50","Tireur maladroit","Touchez la victime 50 fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,50,R(AchievementRewardType.ProfileTitle,"clumsy_shooter","Tireur maladroit"))
        ,new RuntimeAchievementDefinition("victim_hit_250","Danger public","Touchez la victime 250 fois.",AchievementCategory.Special,AchievementConditionType.VictimHits,250,R(AchievementRewardType.ProfileTitle,"public_danger","Danger public"))
        ,new RuntimeAchievementDefinition("games_50","Habitue du pas de tir","Jouez 50 parties.",AchievementCategory.Endurance,AchievementConditionType.GamesPlayed,50,R(AchievementRewardType.ProfileTitle,"range_regular","Habitue du pas de tir"))
        ,new RuntimeAchievementDefinition("crossbow_mastery_2","Apprenti arbaletrier","Atteignez la maitrise 2 avec l'Arbalete.",AchievementCategory.Progression,AchievementConditionType.WeaponMasteryLevel,2,EquipmentCustomization.CrossbowId,R(AchievementRewardType.ProfileTitle,"crossbow_apprentice","Apprenti arbaletrier"))
        ,new RuntimeAchievementDefinition("crossbow_mastery_6","Expert arbaletrier","Atteignez la maitrise 6 avec l'Arbalete.",AchievementCategory.Progression,AchievementConditionType.WeaponMasteryLevel,6,EquipmentCustomization.CrossbowId,R(AchievementRewardType.ProfileTitle,"crossbow_expert","Expert arbaletrier"))
        ,new RuntimeAchievementDefinition("crossbow_mastery_10","Maitre arbaletrier","Atteignez la maitrise 10 avec l'Arbalete.",AchievementCategory.Progression,AchievementConditionType.WeaponMasteryLevel,10,EquipmentCustomization.CrossbowId,R(AchievementRewardType.ProfileTitle,"crossbow_master","Maitre arbaletrier"))
        ,new RuntimeAchievementDefinition("bolt_mastery_2","Apprenti du carreau","Atteignez la maitrise 2 avec le Carreau.",AchievementCategory.Progression,AchievementConditionType.ProjectileMasteryLevel,2,EquipmentCustomization.BoltId,R(AchievementRewardType.ProfileTitle,"bolt_apprentice","Apprenti du carreau"))
        ,new RuntimeAchievementDefinition("bolt_mastery_10","Maitre du carreau","Atteignez la maitrise 10 avec le Carreau.",AchievementCategory.Progression,AchievementConditionType.ProjectileMasteryLevel,10,EquipmentCustomization.BoltId,R(AchievementRewardType.ProfileTitle,"bolt_master","Maitre du carreau"))
    };

    public static int Count => All.Length;
    public static void Synchronize(SaveData save)
    {
        if (save == null) return;
        EnsureCollections(save);
        var known = new HashSet<string>();
        for (int i=0;i<All.Length;i++)
        {
            var d=All[i];
            if (!known.Add(d.Id)) { Debug.LogError("Identifiant de succès dupliqué : "+d.Id); continue; }
            var p=Find(save,d.Id) ?? Add(save,d.Id);
            long official=GetOfficialValue(save,d);
            p.currentValue=Math.Max(p.currentValue,official);
            if (!p.isCompleted && p.currentValue>=d.Target) { p.isCompleted=true; p.completedAtUnixTime=DateTimeOffset.UtcNow.ToUnixTimeSeconds(); AchievementEvents.RaiseCompleted(d); }
        }
    }

    public static int GetProgress(SaveData save,int index) { Synchronize(save); var p=Valid(index)?Find(save,All[index].Id):null; return (int)Math.Min(int.MaxValue,p?.currentValue ?? 0); }
    public static bool IsComplete(SaveData save,int index) { Synchronize(save); var p=Valid(index)?Find(save,All[index].Id):null; return p != null && p.isCompleted; }
    public static bool IsClaimed(SaveData save,int index) { Synchronize(save); var p=Valid(index)?Find(save,All[index].Id):null; return p != null && p.isRewardClaimed; }
    public static bool HasClaimable(SaveData save) { Synchronize(save); for(int i=0;i<Count;i++) if(IsComplete(save,i)&&!IsClaimed(save,i)) return true; return false; }
    public static int CountClaimed(SaveData save) { Synchronize(save); int n=0; for(int i=0;i<Count;i++) if(IsComplete(save,i)) n++; return n; }
    public static List<int> GetFiltered(bool all,AchievementCategory category) { var r=new List<int>(); for(int i=0;i<Count;i++) if(all||All[i].Category==category) r.Add(i); return r; }

    public static bool Claim(SaveData save,int index)
    {
        return Valid(index) && TryClaimReward(save,All[index].Id)==ClaimRewardResult.Success;
    }

    public static ClaimRewardResult TryClaimReward(SaveData save,string achievementId)
    {
        if(save==null||string.IsNullOrWhiteSpace(achievementId))return ClaimRewardResult.AchievementNotFound;
        Synchronize(save);
        RuntimeAchievementDefinition definition=null;
        for(int i=0;i<All.Length;i++)if(All[i].Id==achievementId){definition=All[i];break;}
        if(definition==null)return ClaimRewardResult.AchievementNotFound;
        var progress=Find(save,achievementId);
        if(progress==null)return ClaimRewardResult.ProgressNotFound;
        if(!progress.isCompleted)return ClaimRewardResult.NotCompleted;
        if(progress.isRewardClaimed)return ClaimRewardResult.AlreadyClaimed;
        if(definition.Rewards==null||definition.Rewards.Length==0)return ClaimRewardResult.RewardDefinitionMissing;
        if(!GrantAll(save,definition.Rewards))return ClaimRewardResult.RewardGrantFailed;
        progress.isRewardClaimed=true;
        SaveSystem.Save(save);
        AchievementEvents.RaiseRewardClaimed(definition);
        return ClaimRewardResult.Success;
    }

    public static bool RepairClaimedRewardState(SaveData save)
    {
        if(save==null)return false;
        EnsureCollections(save);
        bool repaired=false;
        for(int i=0;i<All.Length;i++)
        {
            var progress=Find(save,All[i].Id);
            if(progress==null||!progress.isCompleted||!progress.isRewardClaimed)continue;
            for(int j=0;j<All[i].Rewards.Length;j++)
                if(!IsRewardActuallyOwned(save,All[i].Rewards[j]))
                {
                    Grant(save,All[i].Rewards[j]);
                    repaired=true;
                }
        }
        return repaired;
    }

    public static bool IsRewardActuallyOwned(SaveData save,AchievementRewardDefinition reward)
    {
        if(save==null||reward==null||string.IsNullOrWhiteSpace(reward.rewardId))return false;
        EnsureCollections(save);
        switch(reward.rewardType)
        {
            case AchievementRewardType.ProfileTitle:return save.unlockedProfileTitleIds.Contains(reward.rewardId);
            case AchievementRewardType.Avatar:return save.unlockedAchievementAvatarIds.Contains(reward.rewardId);
            case AchievementRewardType.CrossbowSkin:return save.unlockedCrossbowSkinIds.Contains(reward.rewardId);
            case AchievementRewardType.BoltSkin:return save.unlockedBoltSkinIds.Contains(reward.rewardId);
            case AchievementRewardType.GoldTargetFeature:return save.goldTargetFeatureUnlocked;
            case AchievementRewardType.GoldHealingVialFeature:return save.goldHealingVialFeatureUnlocked;
            default:return false;
        }
    }

    public static bool SelectTitle(SaveData save,string id) { EnsureCollections(save); if(save==null)return false;if(string.IsNullOrEmpty(id)){save.selectedProfileTitleId="";return true;} if(!IsKnownTitle(id)||!save.unlockedProfileTitleIds.Contains(id))return false;save.selectedProfileTitleId=id;return true; }
    public static bool IsKnownTitle(string id){if(string.IsNullOrEmpty(id))return false;for(int i=0;i<All.Length;i++)for(int j=0;j<All[i].Rewards.Length;j++)if(All[i].Rewards[j].rewardType==AchievementRewardType.ProfileTitle&&All[i].Rewards[j].rewardId==id)return true;return false;}
    public static bool ValidateSelectedTitle(SaveData save){EnsureCollections(save);if(save==null||string.IsNullOrEmpty(save.selectedProfileTitleId))return true;if(IsKnownTitle(save.selectedProfileTitleId)&&save.unlockedProfileTitleIds.Contains(save.selectedProfileTitleId))return true;Debug.LogWarning("Titre de profil sauvegardé invalide : "+save.selectedProfileTitleId+". Retour à Aucun titre.");save.selectedProfileTitleId="";return false;}
    public static string GetTitleDisplayName(string id){if(string.IsNullOrEmpty(id))return "Aucun titre";for(int i=0;i<All.Length;i++)for(int j=0;j<All[i].Rewards.Length;j++)if(All[i].Rewards[j].rewardType==AchievementRewardType.ProfileTitle&&All[i].Rewards[j].rewardId==id)return All[i].Rewards[j].displayName;return id;}
    public static List<string> GetUnlockedTitleIds(SaveData save)
    {
        EnsureCollections(save);
        var result=new List<string>();
        if(save==null)return result;
        for(int i=0;i<All.Length;i++)
            for(int j=0;j<All[i].Rewards.Length;j++)
            {
                var reward=All[i].Rewards[j];
                if(reward.rewardType!=AchievementRewardType.ProfileTitle||
                   !save.unlockedProfileTitleIds.Contains(reward.rewardId)||
                   result.Contains(reward.rewardId))continue;
                result.Add(reward.rewardId);
            }
        return result;
    }
    public static bool SelectCrossbowSkin(SaveData save,string id) { EnsureCollections(save); if(string.IsNullOrEmpty(id)||save.unlockedCrossbowSkinIds.Contains(id)){save.selectedCrossbowSkinId=id??"";return true;}return false; }
    public static bool SelectBoltSkin(SaveData save,string id) { EnsureCollections(save); if(string.IsNullOrEmpty(id)||save.unlockedBoltSkinIds.Contains(id)){save.selectedBoltSkinId=id??"";return true;}return false; }

    private static bool GrantAll(SaveData s,AchievementRewardDefinition[] rewards)
    {
        if(s==null||rewards==null||rewards.Length==0)return false;
        EnsureCollections(s);
        for(int i=0;i<rewards.Length;i++) if(rewards[i]==null||string.IsNullOrWhiteSpace(rewards[i].rewardId)) return false;
        for(int i=0;i<rewards.Length;i++)Grant(s,rewards[i]);
        return true;
    }
    private static void Grant(SaveData s,AchievementRewardDefinition r)
    {
        switch(r.rewardType)
        {
            case AchievementRewardType.ProfileTitle:AddUnique(s.unlockedProfileTitleIds,r.rewardId);break;
            case AchievementRewardType.Avatar:AddUnique(s.unlockedAchievementAvatarIds,r.rewardId);break;
            case AchievementRewardType.CrossbowSkin:AddUnique(s.unlockedCrossbowSkinIds,r.rewardId);EquipmentCustomization.GrantRewardSkin(s,CollectionCategory.Bow,r.rewardId);break;
            case AchievementRewardType.BoltSkin:AddUnique(s.unlockedBoltSkinIds,r.rewardId);EquipmentCustomization.GrantRewardSkin(s,CollectionCategory.Arrow,r.rewardId);break;
            case AchievementRewardType.GoldTargetFeature:s.goldTargetFeatureUnlocked=true;break;
            case AchievementRewardType.GoldHealingVialFeature:s.goldHealingVialFeatureUnlocked=true;break;
        }
    }
    private static long GetOfficialValue(SaveData s,RuntimeAchievementDefinition d){switch(d.Condition){case AchievementConditionType.GamesPlayed:return s.totalGames;case AchievementConditionType.TotalTargetsHit:return s.totalHits;case AchievementConditionType.TotalFruitsHit:return s.totalFruitsHit;case AchievementConditionType.TotalVegetablesHit:return s.totalVegetablesHit;case AchievementConditionType.SpecificTargetHit:if(s.targetHitCountsById!=null)foreach(var e in s.targetHitCountsById)if(e!=null&&e.targetId==d.SubjectId)return e.count;return 0;case AchievementConditionType.VictimHits:return s.totalVictimHits;case AchievementConditionType.BestCombo:return s.bestCombo;case AchievementConditionType.BestScore:return s.bestScore;case AchievementConditionType.HighestLevel:return s.highestLevel;case AchievementConditionType.CurrentRank:return s.playerRank;case AchievementConditionType.TotalExperience:return s.totalEarnedExperience;case AchievementConditionType.CrossbowsUnlocked:return CountBits(s.unlockedBowsMask);case AchievementConditionType.BoltsUnlocked:return CountBits(s.unlockedArrowsMask);case AchievementConditionType.GoldTargetsHit:return s.goldTargetsHit;case AchievementConditionType.GoldHealingVialsCollected:return s.goldHealingVialsCollected;case AchievementConditionType.WeaponMasteryLevel:case AchievementConditionType.ProjectileMasteryLevel:return EquipmentCustomization.GetMasteryLevel(s,d.SubjectId);default:return 0;}}
    private static void EnsureCollections(SaveData s){if(s==null)return;if(s.achievementProgress==null)s.achievementProgress=new List<AchievementProgressData>();if(s.unlockedProfileTitleIds==null)s.unlockedProfileTitleIds=new List<string>();if(s.unlockedAchievementAvatarIds==null)s.unlockedAchievementAvatarIds=new List<string>();if(s.unlockedCrossbowSkinIds==null)s.unlockedCrossbowSkinIds=new List<string>();if(s.unlockedBoltSkinIds==null)s.unlockedBoltSkinIds=new List<string>();}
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
        RewardClaimed?.Invoke(d);
        AchievementRewardClaimed?.Invoke(d.Id);
        bool avatarsChanged=false,titlesChanged=false;
        for(int i=0;i<d.Rewards.Length;i++)
        {
            avatarsChanged|=d.Rewards[i].rewardType==AchievementRewardType.Avatar;
            titlesChanged|=d.Rewards[i].rewardType==AchievementRewardType.ProfileTitle;
        }
        if(avatarsChanged)AvatarsUnlockedChanged?.Invoke();
        if(titlesChanged)ProfileTitlesChanged?.Invoke();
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
