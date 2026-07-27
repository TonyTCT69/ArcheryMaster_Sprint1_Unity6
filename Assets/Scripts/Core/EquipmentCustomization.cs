using System;
using System.Collections.Generic;
using System.Linq;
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
    public string Id, DisplayName, ResourcePath, FragmentEquipmentId; public CollectionRarity Rarity; public EquipmentFamilyKind FamilyKind; public int DisplayOrder, RequiredRank, RequiredFragments, CoinCost, LegacyId; public bool UnlockedByDefault; public SkinUnlockObjectiveDefinition UnlockObjective;
}
[Serializable] public sealed class EquipmentFamilyDefinition
{
    public string Id, DisplayName, CompatibleFamilyId; public EquipmentFamilyKind Kind; public WeaponType WeaponType; public ProjectileType ProjectileType; public List<EquipmentSkinDefinition> Skins;
}
[Serializable] public sealed class TargetHitCountData { public string targetId; public int count; }
[Serializable] public sealed class EquipmentMasteryEntry
{
    public string equipmentId;
    public EquipmentFamilyKind category;
    public long experience;
    public int level;
}
public enum SkinActionState { Selected, Available, RankInsufficient, FragmentsInsufficient, CoinsInsufficient, Unlockable }

public static class EquipmentCustomization
{
    private static readonly long[] masteryThresholds = { 0L, 100L, 250L, 500L, 900L, 1500L, 2300L, 3400L, 4800L, 6500L };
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

    static EquipmentCustomization(){ValidateCatalogs(true);}

    public static EquipmentFamilyDefinition GetFamily(CollectionCategory c) { return c == CollectionCategory.Bow ? crossbow : c == CollectionCategory.Arrow ? bolt : null; }
    public static List<EquipmentSkinDefinition> GetSortedSkins(CollectionCategory category)
    {
        EquipmentFamilyDefinition family=GetFamily(category);
        if(family==null||family.Skins==null)return new List<EquipmentSkinDefinition>();
        return SortSkinsForDisplay(family.Skins,family.Id);
    }
    public static List<EquipmentSkinDefinition> SortSkinsForDisplay(
        IEnumerable<EquipmentSkinDefinition> source,
        string catalogName="")
    {
        if(source==null)return new List<EquipmentSkinDefinition>();
        var valid=new List<EquipmentSkinDefinition>();
        foreach(EquipmentSkinDefinition skin in source)
        {
            if(skin==null||string.IsNullOrWhiteSpace(skin.Id))
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning("Skin invalide ignoré dans le catalogue "+catalogName+" : identifiant absent.");
#endif
                continue;
            }
            if(CollectionRarityOrder.Get(skin.Rarity)==int.MaxValue)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning("Rareté invalide pour le skin "+skin.Id+" ; placement en fin de liste.");
#endif
            }
            valid.Add(skin);
        }
        return valid.OrderBy(s=>CollectionRarityOrder.Get(s.Rarity))
            .ThenBy(s=>s.DisplayOrder)
            .ThenBy(s=>s.Id,StringComparer.Ordinal)
            .ToList();
    }
    public static bool ValidateCatalogs(bool logWarnings=true)
    {
        bool valid=true;
        valid&=ValidateFamily(crossbow,EquipmentFamilyKind.Weapon,logWarnings);
        valid&=ValidateFamily(bolt,EquipmentFamilyKind.Projectile,logWarnings);
        return valid;
    }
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
        MigrateMastery(s,crossbow,s.unlockedWeaponSkinIds);
        MigrateMastery(s,bolt,s.unlockedProjectileSkinIds);
        s.selectedCrossbowSkinId=s.selectedWeaponSkinId;s.selectedBoltSkinId=s.selectedProjectileSkinId;s.equipmentCustomizationVersion=2;
    }
    public static SkinActionState GetState(SaveData s,CollectionCategory c,EquipmentSkinDefinition skin)
    {
        if(GetSelectedSkinId(s,c)==skin.Id)return SkinActionState.Selected;if(GetUnlockedSkinIds(s,c).Contains(skin.Id))return SkinActionState.Available;
        if(s.playerRank<skin.RequiredRank)return SkinActionState.RankInsufficient;
        if(!EquipmentFragmentInventory.HasEnoughFragments(s,skin.FragmentEquipmentId,skin.RequiredFragments))return SkinActionState.FragmentsInsufficient;
        return s.coins<skin.CoinCost?SkinActionState.CoinsInsufficient:SkinActionState.Unlockable;
    }
    public static bool TryUnlock(SaveData s,CollectionCategory c,string id)
    {
        var skin=GetSkin(c,id);if(s==null||skin==null)return false;var list=GetUnlockedSkinIds(s,c);if(list.Contains(id))return true;
        return EquipmentUnlockService.TryUnlock(s,c,skin);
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
    public static void AddShotMastery(SaveData s,string weaponId,string projectileId){AddMasteryExperience(s,weaponId,EquipmentFamilyKind.Weapon,1);AddMasteryExperience(s,projectileId,EquipmentFamilyKind.Projectile,1);}
    public static void AddTargetHitMastery(SaveData s,string weaponId,string projectileId,bool gold){long amount=gold?6L:4L;AddMasteryExperience(s,weaponId,EquipmentFamilyKind.Weapon,amount);AddMasteryExperience(s,projectileId,EquipmentFamilyKind.Projectile,amount);}
    public static void AddMasteryExperience(SaveData s,string id,EquipmentFamilyKind kind,long amount)
    {
        if(s==null||string.IsNullOrWhiteSpace(id)||amount<=0)return;Ensure(s);var e=GetMasteryEntry(s,id,kind,true);e.experience=Math.Max(0L,e.experience)+amount;e.level=GetLevelForExperience(e.experience);
    }
    public static EquipmentMasteryEntry GetMasteryEntry(SaveData s,string id,EquipmentFamilyKind kind,bool create=false)
    {
        if(s==null)return null;Ensure(s);foreach(var e in s.equipmentMasteryEntries)if(e!=null&&e.equipmentId==id&&e.category==kind)return e;
        if(!create)return null;var added=new EquipmentMasteryEntry{equipmentId=id,category=kind,experience=0L,level=1};s.equipmentMasteryEntries.Add(added);return added;
    }
    public static int GetMasteryLevel(SaveData s,string id){var f=id==CrossbowId?EquipmentFamilyKind.Weapon:EquipmentFamilyKind.Projectile;var e=GetMasteryEntry(s,id,f);return e==null?1:Mathf.Clamp(e.level,1,10);}
    public static long GetMasteryExperience(SaveData s,string id){var f=id==CrossbowId?EquipmentFamilyKind.Weapon:EquipmentFamilyKind.Projectile;var e=GetMasteryEntry(s,id,f);return e==null?0L:Math.Max(0L,e.experience);}
    public static int GetLevelForExperience(long xp){int level=1;for(int i=1;i<masteryThresholds.Length;i++){if(xp<masteryThresholds[i])break;level=i+1;}return level;}
    public static long GetThresholdForLevel(int level){return masteryThresholds[Mathf.Clamp(level,1,10)-1];}
    public static int GetRequiredMasteryLevel(CollectionRarity rarity){switch(rarity){case CollectionRarity.Rare:return 2;case CollectionRarity.Epic:return 4;case CollectionRarity.Legendary:return 6;case CollectionRarity.Mythic:return 8;case CollectionRarity.Ancestral:return 10;default:return 1;}}
    public static string TargetStableId(int id){switch(id){case 0:return "apple";case 1:return "grapes";case 2:return "pineapple";case 3:return "banana";case 4:return "watermelon";case 6:return "lemon";case 7:return "orange";case 8:return "pear";case 9:return "strawberry";case 10:return "tomato";case 11:return "carrot";case 12:return "pepper";case 13:return "cucumber";case 14:return "eggplant";case 15:return "onion";case 16:return "corn";case 17:return "broccoli";case 18:return "raspberry";case 19:return "cherries";case 20:return "melon";case 21:return "lychee";case 22:return "mango";case 23:return "dragon_fruit";case 24:return "papaya";case 25:return "guava";default:return "target_"+id;}}
    public static int GetLegacyId(EquipmentFamilyDefinition f,string id){if(f!=null)foreach(var s in f.Skins)if(s.Id==id&&s.LegacyId>=0)return s.LegacyId;return 0;}
    private static EquipmentFamilyDefinition Family(string id,string name,EquipmentFamilyKind kind,string compatible,EquipmentSkinDefinition[] skins){for(int i=0;i<skins.Length;i++)if(skins[i]!=null){skins[i].DisplayOrder=i;skins[i].FamilyKind=kind;skins[i].FragmentEquipmentId=skins[i].Id;if(!skins[i].UnlockedByDefault&&skins[i].LegacyId>=0){skins[i].RequiredFragments=FragmentCost(kind,skins[i].Rarity);skins[i].CoinCost=GoldCost(kind,skins[i].Rarity);}else skins[i].RequiredFragments=0;}return new EquipmentFamilyDefinition{Id=id,DisplayName=name,Kind=kind,CompatibleFamilyId=compatible,WeaponType=WeaponType.Crossbow,ProjectileType=ProjectileType.Bolt,Skins=new List<EquipmentSkinDefinition>(skins)};}
    private static EquipmentSkinDefinition Skin(string id,string name,CollectionRarity rarity,string path,int rank,SkinUnlockObjectiveType type,int required,int cost,int legacy,bool def=false,string target=""){return new EquipmentSkinDefinition{Id=id,DisplayName=name,Rarity=rarity,ResourcePath=path,RequiredRank=rank,UnlockObjective=new SkinUnlockObjectiveDefinition(type,required,target),CoinCost=cost,LegacyId=legacy,UnlockedByDefault=def};}
    private static int FragmentCost(EquipmentFamilyKind kind,CollectionRarity rarity)
    {
        if(kind==EquipmentFamilyKind.Projectile){switch(rarity){case CollectionRarity.Common:return 8;case CollectionRarity.Rare:return 16;case CollectionRarity.Epic:return 28;case CollectionRarity.Legendary:return 45;case CollectionRarity.Mythic:return 65;default:return 100;}}
        switch(rarity){case CollectionRarity.Common:return 10;case CollectionRarity.Rare:return 20;case CollectionRarity.Epic:return 35;case CollectionRarity.Legendary:return 55;case CollectionRarity.Mythic:return 80;default:return 120;}
    }
    private static int GoldCost(EquipmentFamilyKind kind,CollectionRarity rarity)
    {
        if(kind==EquipmentFamilyKind.Projectile){switch(rarity){case CollectionRarity.Common:return 350;case CollectionRarity.Rare:return 1000;case CollectionRarity.Epic:return 2500;case CollectionRarity.Legendary:return 5000;case CollectionRarity.Mythic:return 9000;default:return 15000;}}
        switch(rarity){case CollectionRarity.Common:return 500;case CollectionRarity.Rare:return 1500;case CollectionRarity.Epic:return 3500;case CollectionRarity.Legendary:return 7000;case CollectionRarity.Mythic:return 12000;default:return 20000;}
    }
    private static void Ensure(SaveData s){if(s.unlockedWeaponSkinIds==null)s.unlockedWeaponSkinIds=new List<string>();if(s.unlockedProjectileSkinIds==null)s.unlockedProjectileSkinIds=new List<string>();if(s.targetHitCountsById==null)s.targetHitCountsById=new List<TargetHitCountData>();if(s.equipmentMasteryEntries==null)s.equipmentMasteryEntries=new List<EquipmentMasteryEntry>();}
    private static void MigrateMastery(SaveData s,EquipmentFamilyDefinition family,List<string> unlocked)
    {
        var entry=GetMasteryEntry(s,family.Id,family.Kind,true);int minimum=1;
        foreach(var skin in family.Skins)if(unlocked.Contains(skin.Id))minimum=Math.Max(minimum,GetRequiredMasteryLevel(skin.Rarity));
        entry.level=Math.Max(GetLevelForExperience(entry.experience),minimum);entry.experience=Math.Max(entry.experience,GetThresholdForLevel(entry.level));
    }
    private static void MigrateMask(int mask,List<EquipmentSkinDefinition> skins,List<string> to){foreach(var skin in skins)if(skin.LegacyId>=0&&(mask&(1<<skin.LegacyId))!=0)Add(to,skin.Id);}
    private static string Legacy(EquipmentFamilyDefinition f,int legacy,string fallback){foreach(var s in f.Skins)if(s.LegacyId==legacy)return s.Id;return fallback;}
    private static void Copy(List<string> from,List<string> to){if(from!=null)foreach(string id in from)Add(to,id);}
    private static void Add(List<string> list,string id){if(!string.IsNullOrEmpty(id)&&!list.Contains(id))list.Add(id);}
    private static void Persist(SaveData s){if(GameManager.Instance!=null&&GameManager.Instance.GetSharedSave()==s)GameManager.Instance.SaveGame();else SaveSystem.Save(s);}
    private static bool ValidateFamily(EquipmentFamilyDefinition family,EquipmentFamilyKind expectedKind,bool log)
    {
        if(family==null||string.IsNullOrWhiteSpace(family.Id)||family.Skins==null){if(log)Debug.LogWarning("Catalogue de skins absent ou sans famille.");return false;}
        bool valid=family.Kind==expectedKind;
        var ids=new HashSet<string>(StringComparer.Ordinal);
        var orders=new HashSet<string>(StringComparer.Ordinal);
        foreach(EquipmentSkinDefinition skin in family.Skins)
        {
            if(skin==null||string.IsNullOrWhiteSpace(skin.Id)||!ids.Add(skin.Id)){valid=false;if(log)Debug.LogWarning("Skin sans identifiant ou dupliqué dans "+family.Id+".");continue;}
            if(CollectionRarityOrder.Get(skin.Rarity)==int.MaxValue){valid=false;if(log)Debug.LogWarning("Rareté invalide pour "+skin.Id+".");}
            string orderKey=CollectionRarityOrder.Get(skin.Rarity)+":"+skin.DisplayOrder;
            if(!orders.Add(orderKey)){valid=false;if(log)Debug.LogWarning("DisplayOrder dupliqué pour "+skin.Id+" dans "+family.Id+".");}
            if(skin.FamilyKind!=expectedKind){valid=false;if(log)Debug.LogWarning("Skin placé dans la mauvaise famille : "+skin.Id+".");}
        }
        return valid;
    }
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
