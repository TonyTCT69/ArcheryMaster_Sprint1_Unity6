using System;
using System.Collections.Generic;
using UnityEngine;

public enum EquipmentFamilyKind { Weapon, Projectile }
public enum WeaponType { Crossbow }
public enum ProjectileType { Bolt }
public enum SkinUnlockObjectiveType { None, HitTargetType, HitSpecificFruit, HitSpecificVegetable, ReachBestCombo, ReachBestScore, ReachHighestLevel, CompleteGames, HitGoldTargets }

[Serializable] public sealed class SkinUnlockObjectiveDefinition
{
    public SkinUnlockObjectiveType Type; public string TargetId; public int RequiredValue;
    public SkinUnlockObjectiveDefinition(SkinUnlockObjectiveType type, int required, string target = "") { Type = type; RequiredValue = Mathf.Max(0, required); TargetId = target ?? ""; }
}
[Serializable] public sealed class EquipmentSkinDefinition
{
    public string Id, DisplayName, ResourcePath; public CollectionRarity Rarity; public int RequiredRank, CoinCost, LegacyId; public bool UnlockedByDefault; public SkinUnlockObjectiveDefinition UnlockObjective;
}
[Serializable] public sealed class EquipmentFamilyDefinition
{
    public string Id, DisplayName, CompatibleFamilyId; public EquipmentFamilyKind Kind; public WeaponType WeaponType; public ProjectileType ProjectileType; public List<EquipmentSkinDefinition> Skins;
}
[Serializable] public sealed class TargetHitCountData { public string targetId; public int count; }
public enum SkinActionState { Selected, Available, RankInsufficient, ObjectiveIncomplete, CoinsInsufficient, Unlockable }

public static class EquipmentCustomization
{
    public const string CrossbowId = "weapon_crossbow", BoltId = "projectile_bolt";
    public const string CrossbowBaseSkinId = "weapon_skin_crossbow_base", BoltBaseSkinId = "projectile_skin_bolt_base";
    private static readonly EquipmentFamilyDefinition crossbow = Family(CrossbowId, "ARBALETE", EquipmentFamilyKind.Weapon, BoltId, new[]
    {
        Skin(CrossbowBaseSkinId,"BASE",CollectionRarity.Common,"Textures/Collection/Crossbows/crossbow_base",1,SkinUnlockObjectiveType.None,0,0,0,true),
        Skin("weapon_skin_crossbow_royal","ROYALE",CollectionRarity.Rare,"Textures/Collection/Crossbows/crossbow_royal",20,SkinUnlockObjectiveType.ReachBestScore,10000,750,1),
        Skin("weapon_skin_crossbow_phoenix","PHENIX",CollectionRarity.Mythic,"Textures/Collection/Crossbows/crossbow_frost",80,SkinUnlockObjectiveType.ReachBestCombo,20,10000,2),
        Skin("weapon_skin_crossbow_dragon","DRAGON",CollectionRarity.Legendary,"Textures/Collection/Crossbows/crossbow_dragon",60,SkinUnlockObjectiveType.HitSpecificFruit,200,5000,3,false,"dragon_fruit"),
        Skin("gold_crossbow","OR",CollectionRarity.Legendary,"AchievementRewards/CrossbowSkin_Gold",1,SkinUnlockObjectiveType.None,0,0,-1)
    });
    private static readonly EquipmentFamilyDefinition bolt = Family(BoltId, "CARREAU", EquipmentFamilyKind.Projectile, CrossbowId, new[]
    {
        Skin(BoltBaseSkinId,"BASE",CollectionRarity.Common,"Textures/Gameplay/Arrows/arrow_0",1,SkinUnlockObjectiveType.None,0,0,0,true),
        Skin("projectile_skin_bolt_phoenix","PHENIX",CollectionRarity.Mythic,"Textures/Gameplay/Arrows/arrow_1",80,SkinUnlockObjectiveType.ReachBestCombo,20,10000,1),
        Skin("projectile_skin_bolt_royal","ROYAL",CollectionRarity.Epic,"Textures/Gameplay/Arrows/arrow_2",40,SkinUnlockObjectiveType.ReachBestScore,25000,2000,2),
        Skin("projectile_skin_bolt_hunting","CHASSE",CollectionRarity.Rare,"Textures/Gameplay/Arrows/arrow_3",20,SkinUnlockObjectiveType.HitSpecificFruit,50,750,3,false,"apple"),
        Skin("projectile_skin_bolt_dragon_scale","ECAILLE DE DRAGON",CollectionRarity.Legendary,"Textures/Gameplay/Arrows/arrow_5",60,SkinUnlockObjectiveType.HitSpecificFruit,200,5000,4,false,"dragon_fruit"),
        Skin("projectile_skin_bolt_divine","DIVIN",CollectionRarity.Ancestral,"Textures/Gameplay/Arrows/arrow_6",100,SkinUnlockObjectiveType.HitGoldTargets,500,20000,5),
        Skin("gold_bolt","OR",CollectionRarity.Legendary,"AchievementRewards/BoltSkin_Gold",1,SkinUnlockObjectiveType.None,0,0,-1)
    });

    public static EquipmentFamilyDefinition GetFamily(CollectionCategory c) { return c == CollectionCategory.Bow ? crossbow : c == CollectionCategory.Arrow ? bolt : null; }
    public static EquipmentSkinDefinition GetSkin(CollectionCategory c, string id) { var f=GetFamily(c); if(f!=null) foreach(var s in f.Skins) if(s.Id==id)return s; return null; }
    public static string GetSelectedSkinId(SaveData s, CollectionCategory c) { Migrate(s); return c==CollectionCategory.Bow?s.selectedWeaponSkinId:s.selectedProjectileSkinId; }
    public static List<string> GetUnlockedSkinIds(SaveData s, CollectionCategory c) { Migrate(s); return c==CollectionCategory.Bow?s.unlockedWeaponSkinIds:s.unlockedProjectileSkinIds; }
    public static void Migrate(SaveData s)
    {
        if(s==null)return; Ensure(s); s.selectedWeaponId=CrossbowId;s.selectedProjectileId=BoltId;
        MigrateMask(s.unlockedBowsMask,crossbow.Skins,s.unlockedWeaponSkinIds);MigrateMask(s.unlockedArrowsMask,bolt.Skins,s.unlockedProjectileSkinIds);
        Copy(s.unlockedCrossbowSkinIds,s.unlockedWeaponSkinIds);Copy(s.unlockedBoltSkinIds,s.unlockedProjectileSkinIds);
        Add(s.unlockedWeaponSkinIds,CrossbowBaseSkinId);Add(s.unlockedProjectileSkinIds,BoltBaseSkinId);
        if(string.IsNullOrEmpty(s.selectedWeaponSkinId))s.selectedWeaponSkinId=Legacy(crossbow,s.selectedBow,CrossbowBaseSkinId);
        if(string.IsNullOrEmpty(s.selectedProjectileSkinId))s.selectedProjectileSkinId=Legacy(bolt,s.selectedArrow,BoltBaseSkinId);
        if(!s.unlockedWeaponSkinIds.Contains(s.selectedWeaponSkinId))s.selectedWeaponSkinId=CrossbowBaseSkinId;
        if(!s.unlockedProjectileSkinIds.Contains(s.selectedProjectileSkinId))s.selectedProjectileSkinId=BoltBaseSkinId;
        s.selectedCrossbowSkinId=s.selectedWeaponSkinId;s.selectedBoltSkinId=s.selectedProjectileSkinId;s.equipmentCustomizationVersion=1;
    }
    public static SkinActionState GetState(SaveData s,CollectionCategory c,EquipmentSkinDefinition skin)
    {
        if(GetSelectedSkinId(s,c)==skin.Id)return SkinActionState.Selected;if(GetUnlockedSkinIds(s,c).Contains(skin.Id))return SkinActionState.Available;
        if(s.playerRank<skin.RequiredRank)return SkinActionState.RankInsufficient;if(!SkinObjectiveEvaluator.IsComplete(s,skin.UnlockObjective))return SkinActionState.ObjectiveIncomplete;
        return s.coins<skin.CoinCost?SkinActionState.CoinsInsufficient:SkinActionState.Unlockable;
    }
    public static bool TryUnlock(SaveData s,CollectionCategory c,string id)
    {
        var skin=GetSkin(c,id);if(s==null||skin==null)return false;var list=GetUnlockedSkinIds(s,c);if(list.Contains(id))return true;
        if(GetState(s,c,skin)!=SkinActionState.Unlockable||!TrySpendCoins(s,skin.CoinCost))return false;Add(list,id);Persist(s);return true;
    }
    public static bool Select(SaveData s,CollectionCategory c,string id)
    {
        if(s==null||!GetUnlockedSkinIds(s,c).Contains(id))return false;
        if(c==CollectionCategory.Bow){s.selectedWeaponSkinId=id;s.selectedCrossbowSkinId=id;}else{s.selectedProjectileSkinId=id;s.selectedBoltSkinId=id;}Persist(s);return true;
    }
    public static bool GrantRewardSkin(SaveData s,CollectionCategory c,string id) { if(s==null||GetSkin(c,id)==null)return false;Add(GetUnlockedSkinIds(s,c),id);Persist(s);return true; }
    public static bool TrySpendCoins(SaveData s,int amount){if(s==null||amount<0||s.coins<amount)return false;s.coins-=amount;return true;}
    public static void RegisterTargetHit(SaveData s,int targetId)
    {
        if(s==null)return;Ensure(s);string id=TargetStableId(targetId);foreach(var e in s.targetHitCountsById)if(e.targetId==id){e.count++;return;}s.targetHitCountsById.Add(new TargetHitCountData{targetId=id,count=1});
    }
    public static string TargetStableId(int id){switch(id){case 0:return "apple";case 9:return "strawberry";case 23:return "dragon_fruit";default:return "target_"+id;}}
    public static int GetLegacyId(EquipmentFamilyDefinition f,string id){if(f!=null)foreach(var s in f.Skins)if(s.Id==id&&s.LegacyId>=0)return s.LegacyId;return 0;}
    private static EquipmentFamilyDefinition Family(string id,string name,EquipmentFamilyKind kind,string compatible,EquipmentSkinDefinition[] skins){return new EquipmentFamilyDefinition{Id=id,DisplayName=name,Kind=kind,CompatibleFamilyId=compatible,WeaponType=WeaponType.Crossbow,ProjectileType=ProjectileType.Bolt,Skins=new List<EquipmentSkinDefinition>(skins)};}
    private static EquipmentSkinDefinition Skin(string id,string name,CollectionRarity rarity,string path,int rank,SkinUnlockObjectiveType type,int required,int cost,int legacy,bool def=false,string target=""){return new EquipmentSkinDefinition{Id=id,DisplayName=name,Rarity=rarity,ResourcePath=path,RequiredRank=rank,UnlockObjective=new SkinUnlockObjectiveDefinition(type,required,target),CoinCost=cost,LegacyId=legacy,UnlockedByDefault=def};}
    private static void Ensure(SaveData s){if(s.unlockedWeaponSkinIds==null)s.unlockedWeaponSkinIds=new List<string>();if(s.unlockedProjectileSkinIds==null)s.unlockedProjectileSkinIds=new List<string>();if(s.targetHitCountsById==null)s.targetHitCountsById=new List<TargetHitCountData>();}
    private static void MigrateMask(int mask,List<EquipmentSkinDefinition> skins,List<string> to){foreach(var skin in skins)if(skin.LegacyId>=0&&(mask&(1<<skin.LegacyId))!=0)Add(to,skin.Id);}
    private static string Legacy(EquipmentFamilyDefinition f,int legacy,string fallback){foreach(var s in f.Skins)if(s.LegacyId==legacy)return s.Id;return fallback;}
    private static void Copy(List<string> from,List<string> to){if(from!=null)foreach(string id in from)Add(to,id);}
    private static void Add(List<string> list,string id){if(!string.IsNullOrEmpty(id)&&!list.Contains(id))list.Add(id);}
    private static void Persist(SaveData s){if(GameManager.Instance!=null&&GameManager.Instance.GetSharedSave()==s)GameManager.Instance.SaveGame();else SaveSystem.Save(s);}
}

public static class SkinObjectiveEvaluator
{
    public static int GetProgress(SaveData s,SkinUnlockObjectiveDefinition o)
    {
        if(s==null||o==null)return 0;switch(o.Type){case SkinUnlockObjectiveType.None:return o.RequiredValue;case SkinUnlockObjectiveType.ReachBestCombo:return s.bestCombo;case SkinUnlockObjectiveType.ReachBestScore:return s.bestScore;case SkinUnlockObjectiveType.ReachHighestLevel:return s.highestLevel;case SkinUnlockObjectiveType.CompleteGames:return s.totalGames;case SkinUnlockObjectiveType.HitGoldTargets:return (int)Math.Min(int.MaxValue,s.goldTargetsHit);case SkinUnlockObjectiveType.HitSpecificFruit:case SkinUnlockObjectiveType.HitSpecificVegetable:if(s.targetHitCountsById!=null)foreach(var e in s.targetHitCountsById)if(e.targetId==o.TargetId)return e.count;return 0;default:return s.totalHits;}
    }
    public static bool IsComplete(SaveData s,SkinUnlockObjectiveDefinition o){return o==null||o.Type==SkinUnlockObjectiveType.None||GetProgress(s,o)>=o.RequiredValue;}
    public static string Describe(SaveData s,SkinUnlockObjectiveDefinition o)
    {
        if(o==null||o.Type==SkinUnlockObjectiveType.None)return "Objectif : aucun";string label=o.Type==SkinUnlockObjectiveType.ReachBestCombo?"Combo maximum":o.Type==SkinUnlockObjectiveType.ReachBestScore?"Meilleur score":o.Type==SkinUnlockObjectiveType.HitGoldTargets?"Cibles Gold touchees":o.TargetId=="dragon_fruit"?"Fruits du dragon touches":o.TargetId=="apple"?"Pommes touchees":"Progression";
        return label+" : "+Mathf.Min(GetProgress(s,o),o.RequiredValue)+" / "+o.RequiredValue;
    }
}
