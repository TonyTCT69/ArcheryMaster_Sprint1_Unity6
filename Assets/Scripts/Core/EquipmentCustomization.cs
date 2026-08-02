using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum EquipmentFamilyKind { Weapon, Projectile }
public enum WeaponType { Bow = 0 }
public enum ProjectileType { Arrow = 0 }
public enum EquipmentBonusType { None, BonusRewardChance }
public enum SkinUnlockObjectiveType { None, HitTargetType, HitSpecificFruit, HitSpecificVegetable, ReachBestCombo, ReachBestScore, ReachHighestLevel, CompleteGames, HitGoldTargets }

[Serializable] public sealed class SkinUnlockObjectiveDefinition
{
    public SkinUnlockObjectiveType Type; public string TargetId; public int RequiredValue;
    public SkinUnlockObjectiveDefinition(SkinUnlockObjectiveType type, int required, string target = "") { Type = type; RequiredValue = Mathf.Max(0, required); TargetId = target ?? ""; }
}
[Serializable] public sealed class EquipmentSkinDefinition
{
    public string Id, DisplayName, Description, ResourcePath, GameplayResourcePath, FragmentEquipmentId; public CollectionRarity Rarity; public EquipmentFamilyKind FamilyKind; public int DisplayOrder, RequiredRank, RequiredFragments, CoinCost, LegacyId; public bool UnlockedByDefault; public SkinUnlockObjectiveDefinition UnlockObjective;
    public float VisualScaleMultiplier = 1f;
    public Vector2 VisualPositionOffset;
    public EquipmentBonusType BonusType;
    public float BonusValueAtLevel1;
    public float BonusValueAtLevel20;
    [Obsolete("Legacy serialized fields; cosmetic arrow skins ignore these values.")]
    public float ExperienceBonus, GoldBonus, ShotPowerModifierPercent;
}
[Serializable] public sealed class ProjectileEffectDefinition
{
    public string EffectId, DisplayName, Icon, Description, TrailPrefabId, LaunchPrefabId, ImpactPrefabId;
    public string LaunchSoundId, ImpactSoundId;
    public List<string> FutureParticlePrefabIds;
    public EquippedArrowEffect EffectType;
    public Color TrailColor;
}
[Serializable] public sealed class EquipmentFamilyDefinition
{
    public string Id, DisplayName, CompatibleFamilyId; public EquipmentFamilyKind Kind; public WeaponType WeaponType; public ProjectileType ProjectileType; public List<EquipmentSkinDefinition> Skins;
}
[Serializable] public sealed class TargetHitCountData { public string targetId; public int count; }
public enum SkinActionState { Selected, Available, RankInsufficient, FragmentsInsufficient, CoinsInsufficient, Unlockable }

public static class EquipmentCustomization
{
    public const string BowId = "weapon_bow", ArrowId = "projectile_arrow";
    public const string BowBaseSkinId = EvolvingEquipmentFamilies.BowCommonId;
    public const string ArrowBaseSkinId = EvolvingEquipmentFamilies.ArrowCommonId;
    private static readonly EquipmentFamilyDefinition bow = Family(BowId, "ARC", EquipmentFamilyKind.Weapon, ArrowId, new[]
    {
        Skin("bow_common","Arc de novice",CollectionRarity.Common,"Textures/Equipment/Icons/icon_bow_common",1,SkinUnlockObjectiveType.None,0,0,0,true),
        Skin("bow_rare","Arc du chasseur",CollectionRarity.Rare,"Textures/Equipment/Icons/icon_bow_rare",20,SkinUnlockObjectiveType.HitSpecificFruit,50,750,1,false,"apple"),
        Skin("bow_epic","Arc royal",CollectionRarity.Epic,"Textures/Equipment/Icons/icon_bow_epic",40,SkinUnlockObjectiveType.ReachBestScore,25000,2000,2),
        BonusSkin("bow_rainbow","Arc-en-ciel",CollectionRarity.Epic,"Textures/Equipment/Icons/icon_bow_rainbow",40,2000,"Textures/Equipment/Bows/bow_rainbow","Un arc spécial aux couleurs éclatantes qui augmente vos chances de découvrir une récompense supplémentaire.",EquipmentBonusType.BonusRewardChance,1f,5f),
        Skin("bow_legendary","Arc du dragon",CollectionRarity.Legendary,"Textures/Equipment/Icons/icon_bow_legendary",60,SkinUnlockObjectiveType.HitSpecificFruit,200,5000,3,false,"dragon_fruit"),
        Skin("bow_mythic","Arc du phénix",CollectionRarity.Mythic,"Textures/Equipment/Icons/icon_bow_mythic",80,SkinUnlockObjectiveType.ReachBestCombo,20,10000,4),
        Skin("bow_ancestral","Arc ancestral",CollectionRarity.Ancestral,"Textures/Equipment/Icons/icon_bow_ancestral",100,SkinUnlockObjectiveType.HitGoldTargets,500,20000,5)
    });
    private static readonly EquipmentFamilyDefinition arrow = Family(ArrowId, "FLÈCHE", EquipmentFamilyKind.Projectile, BowId, new[]
    {
        Skin("arrow_common","Flèche de novice",CollectionRarity.Common,"Textures/Equipment/Icons/icon_arrow_common",1,SkinUnlockObjectiveType.None,0,0,0,true),
        Skin("arrow_rare","Flèche du chasseur",CollectionRarity.Rare,"Textures/Equipment/Icons/icon_arrow_rare",20,SkinUnlockObjectiveType.HitSpecificFruit,50,750,1,false,"apple"),
        Skin("arrow_epic","Flèche royale",CollectionRarity.Epic,"Textures/Equipment/Icons/icon_arrow_epic",40,SkinUnlockObjectiveType.ReachBestScore,25000,2000,2),
        Skin("arrow_rainbow","Flèche arc-en-ciel",CollectionRarity.Epic,"Textures/Equipment/Icons/icon_arrow_rainbow",40,SkinUnlockObjectiveType.None,0,0,-1,false,"","Textures/Gameplay/Arrows/arrow_rainbow","Une flèche spéciale aux couleurs de l’arc-en-ciel, créée pour celles et ceux qui aiment se faire remarquer à chaque tir."),
        Skin("arrow_legendary","Flèche du dragon",CollectionRarity.Legendary,"Textures/Equipment/Icons/icon_arrow_legendary",60,SkinUnlockObjectiveType.HitSpecificFruit,200,5000,3,false,"dragon_fruit"),
        Skin("arrow_mythic","Flèche du phénix",CollectionRarity.Mythic,"Textures/Equipment/Icons/icon_arrow_mythic",80,SkinUnlockObjectiveType.ReachBestCombo,20,10000,4),
        Skin("arrow_ancestral","Flèche ancestrale",CollectionRarity.Ancestral,"Textures/Equipment/Icons/icon_arrow_ancestral",100,SkinUnlockObjectiveType.HitGoldTargets,500,20000,5)
    });

    static EquipmentCustomization()
    {
        EquipmentSkinDefinition ice=Skin("arrow_ice_rare","Flèche de glace",
            CollectionRarity.Rare,"Textures/Equipment/Icons/icon_arrow_ice_rare",
            20,SkinUnlockObjectiveType.None,0,0,-1,false,"",
            "Textures/Gameplay/Arrows/arrow_ice_rare");
        ice.DisplayOrder=2; ice.FamilyKind=EquipmentFamilyKind.Projectile;
        ice.FragmentEquipmentId=ArrowFragmentResource.Id;
        ice.RequiredRank=CollectionRarityRankRequirement.GetRequiredRank(ice.Rarity);
        ice.RequiredFragments=
            CollectionRarityUnlockCost.GetArrowUnlockCostForRarity(ice.Rarity);
        arrow.Skins.Insert(2,ice);
        EquipmentSkinDefinition electric=Skin("arrow_electric","Flèche électrique",
            CollectionRarity.Rare,"Textures/Equipment/Icons/arrow_electric_icon",
            20,SkinUnlockObjectiveType.None,0,0,-1,false,"",
            "Textures/Gameplay/Arrows/arrow_electric",
            "Une flèche spéciale à la conception conductrice, pensée pour un style précis, moderne et électrisant.");
        electric.DisplayOrder=3; electric.FamilyKind=EquipmentFamilyKind.Projectile;
        electric.FragmentEquipmentId=ArrowFragmentResource.Id;
        electric.RequiredRank=CollectionRarityRankRequirement.GetRequiredRank(electric.Rarity);
        electric.RequiredFragments=
            CollectionRarityUnlockCost.GetArrowUnlockCostForRarity(electric.Rarity);
        arrow.Skins.Insert(3,electric);
        for(int i=4;i<arrow.Skins.Count;i++)arrow.Skins[i].DisplayOrder=i;
        ValidateCatalogs(true);
    }

    public static EquipmentFamilyDefinition GetFamily(CollectionCategory c) { return c == CollectionCategory.Bow ? bow : c == CollectionCategory.Arrow ? arrow : null; }
    public static List<EquipmentSkinDefinition> GetSortedSkins(CollectionCategory category)
    {
        EquipmentFamilyDefinition family=GetFamily(category);
        if(family==null||family.Skins==null)return new List<EquipmentSkinDefinition>();
        List<EquipmentSkinDefinition> result=SortSkinsForDisplay(family.Skins,family.Id);
        if(category==CollectionCategory.Arrow)foreach(var skin in result)ApplyVisualCalibration(skin);
        return result;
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
        valid&=ValidateFamily(bow,EquipmentFamilyKind.Weapon,logWarnings);
        valid&=ValidateFamily(arrow,EquipmentFamilyKind.Projectile,logWarnings);
        return valid;
    }
    public static EquipmentSkinDefinition GetSkin(CollectionCategory c, string id) { var f=GetFamily(c); if(f!=null) foreach(var s in f.Skins) if(s.Id==id){if(c==CollectionCategory.Arrow)ApplyVisualCalibration(s);return s;} return null; }
    private static void ApplyVisualCalibration(EquipmentSkinDefinition skin)
    {
        ArrowVisualSettings settings=ArrowVisualSettings.Instance;
        ArrowVisualCalibration entry=settings!=null&&skin!=null?settings.Find(skin.Id):null;
        if(entry==null)return;
        skin.VisualScaleMultiplier=entry.visualScaleMultiplier;
        skin.VisualPositionOffset=entry.visualPositionOffset;
    }
    public static string GetSelectedSkinId(SaveData s, CollectionCategory c) { Migrate(s); return c==CollectionCategory.Bow?s.equippedBowId:s.selectedProjectileSkinId; }
    public static List<string> GetUnlockedSkinIds(SaveData s, CollectionCategory c) { Migrate(s); return c==CollectionCategory.Bow?s.unlockedWeaponSkinIds:s.unlockedProjectileSkinIds; }
    public static void Migrate(SaveData s)
    {
        if(s==null)return; Ensure(s);
        bool usesBow=s.selectedWeaponId==EvolvingEquipmentFamilies.BowFamilyId;
        if(!usesBow)s.selectedWeaponId=BowId;
        if(!usesBow)s.selectedProjectileId=ArrowId;
        MigrateMask(s.unlockedBowsMask,bow.Skins,s.unlockedWeaponSkinIds);MigrateMask(s.unlockedArrowsMask,arrow.Skins,s.unlockedProjectileSkinIds);
        Copy(s.unlockedBowSkinIds,s.unlockedWeaponSkinIds);Copy(s.unlockedArrowSkinIds,s.unlockedProjectileSkinIds);
        Add(s.unlockedWeaponSkinIds,BowBaseSkinId);Add(s.unlockedProjectileSkinIds,ArrowBaseSkinId);
        if(GetSkin(CollectionCategory.Arrow,s.equippedArrowId)!=null)
            Add(s.unlockedProjectileSkinIds,s.equippedArrowId);
        if(GetSkin(CollectionCategory.Arrow,s.selectedArrowId)!=null)
            Add(s.unlockedProjectileSkinIds,s.selectedArrowId);
        if(string.IsNullOrEmpty(s.selectedWeaponSkinId))s.selectedWeaponSkinId=Legacy(bow,s.selectedBow,BowBaseSkinId);
        if(string.IsNullOrEmpty(s.selectedProjectileSkinId))s.selectedProjectileSkinId=Legacy(arrow,s.selectedArrow,ArrowBaseSkinId);
        if(!s.unlockedWeaponSkinIds.Contains(s.selectedWeaponSkinId))s.selectedWeaponSkinId=BowBaseSkinId;
        EquipmentSkinDefinition selectedBow=GetSkin(CollectionCategory.Bow,s.selectedWeaponSkinId);
        EquipmentSkinDefinition selectedArrow=GetSkin(CollectionCategory.Arrow,s.selectedProjectileSkinId);
        if(!EquipmentRankAccess.CanUseEquipment(s,selectedBow))s.selectedWeaponSkinId=BowBaseSkinId;
        if(!EquipmentRankAccess.CanUseEquipment(s,selectedArrow))s.selectedProjectileSkinId=ArrowBaseSkinId;
        if(!usesBow)s.selectedProjectileSkinId=ArrowBaseSkinId;
        RepairEquippedBow(s);
        s.selectedBowSkinId=s.selectedWeaponSkinId;s.selectedArrowSkinId=s.selectedProjectileSkinId;s.equipmentCustomizationVersion=2;
    }
    public static SkinActionState GetState(SaveData s,CollectionCategory c,EquipmentSkinDefinition skin)
    {
        if(!EquipmentRankAccess.CanUseEquipment(s,skin))return SkinActionState.RankInsufficient;
        if(GetSelectedSkinId(s,c)==skin.Id)return SkinActionState.Selected;if(GetUnlockedSkinIds(s,c).Contains(skin.Id))return SkinActionState.Available;
        if(!EquipmentFragmentInventory.HasEnoughFragments(s,skin.FragmentEquipmentId,skin.RequiredFragments))return SkinActionState.FragmentsInsufficient;
        if(s.coins<EquipmentUnlockService.GetCoinCost(c,skin))return SkinActionState.CoinsInsufficient;
        return SkinActionState.Unlockable;
    }
    public static bool TryUnlock(SaveData s,CollectionCategory c,string id)
    {
        var skin=GetSkin(c,id);if(s==null||skin==null)return false;var list=GetUnlockedSkinIds(s,c);if(list.Contains(id))return false;
        return EquipmentUnlockService.TryUnlock(s,c,skin);
    }
    public static bool Select(SaveData s,CollectionCategory c,string id)
    {
        EquipmentSkinDefinition skin=GetSkin(c,id);
        if(s==null||!EquipmentRankAccess.CanUseEquipment(s,skin)||!GetUnlockedSkinIds(s,c).Contains(id))return false;
        if(c==CollectionCategory.Bow)return EquipBow(s,id);
        else
        {
            s.selectedProjectileSkinId=id;
            s.selectedArrowSkinId=id;
            s.selectedProjectileId=EvolvingEquipmentFamilies.ArrowFamilyId;
            s.selectedArrowId=id;
            s.equippedArrowId=id;
            s.lastSelectedArrowId=id;
            if(s.unlockedArrowIds==null)s.unlockedArrowIds=new List<string>();
            Add(s.unlockedArrowIds,id);
        }
        Persist(s);return true;
    }
    public static bool EquipBow(SaveData s,string id)
    {
        if(s==null||string.IsNullOrEmpty(id))return false;
        EquipmentSkinDefinition skin=GetSkin(CollectionCategory.Bow,id);
        EvolvingEquipmentTier tier=EvolvingEquipmentFamilies.Bow.Tiers.Find(t=>t.Id==id);
        Ensure(s);
        bool unlocked=skin!=null&&EquipmentRankAccess.CanUseEquipment(s,skin)&&s.unlockedWeaponSkinIds.Contains(id);
        if(tier!=null)
            unlocked|=EquipmentRankAccess.CanUseEquipment(s,tier)&&s.unlockedBowIds!=null&&s.unlockedBowIds.Contains(id);
        if(!unlocked)return false;
        s.equippedBowId=id;
        // Miroirs de compatibilite derives, jamais relus comme autorite.
        s.selectedWeaponId=tier!=null?EvolvingEquipmentFamilies.BowFamilyId:BowId;
        s.selectedBowId=id;
        s.selectedWeaponSkinId=id;
        s.selectedBowSkinId=id;
        s.lastSelectedBowId=id;
        Persist(s);return true;
    }
    public static void RepairEquippedBow(SaveData s)
    {
        if(s==null)return;
        string candidate=s.equippedBowId;
        if(s.singleEquippedBowMigrationVersion<1)
        {
            // Les arcs autonomes (dont l'Arc-en-ciel) etaient ecrits dans
            // selectedWeaponSkinId sans effacer selectedBowId. Lorsqu'il
            // existe, ce choix non commun est donc le plus recent.
            candidate=!string.IsNullOrEmpty(candidate)&&
                candidate!=BowBaseSkinId
                ?candidate:!string.IsNullOrEmpty(s.selectedWeaponSkinId)&&
                s.selectedWeaponSkinId!=BowBaseSkinId
                ?s.selectedWeaponSkinId:s.selectedBowId;
        }
        EquipmentSkinDefinition skin=GetSkin(CollectionCategory.Bow,candidate);
        EvolvingEquipmentTier tier=EvolvingEquipmentFamilies.Bow.Tiers.Find(t=>t.Id==candidate);
        bool valid=skin!=null&&EquipmentRankAccess.CanUseEquipment(s,skin)&&s.unlockedWeaponSkinIds.Contains(candidate);
        if(tier!=null)
            valid|=EquipmentRankAccess.CanUseEquipment(s,tier)&&s.unlockedBowIds!=null&&s.unlockedBowIds.Contains(candidate);
        if(!valid)candidate=BowBaseSkinId;
        tier=EvolvingEquipmentFamilies.Bow.Tiers.Find(t=>t.Id==candidate);
        s.equippedBowId=candidate;
        s.selectedWeaponId=tier!=null?EvolvingEquipmentFamilies.BowFamilyId:BowId;
        s.selectedBowId=candidate;
        s.selectedWeaponSkinId=candidate;
        s.selectedBowSkinId=candidate;
        s.lastSelectedBowId=candidate;
        s.singleEquippedBowMigrationVersion=1;
    }
    public static bool GrantRewardSkin(SaveData s,CollectionCategory c,string id) { if(s==null||GetSkin(c,id)==null)return false;Add(GetUnlockedSkinIds(s,c),id);Persist(s);return true; }
    public static bool TrySpendCoins(SaveData s,int amount){if(s==null||amount<0||s.coins<amount)return false;s.coins-=amount;return true;}
    public static void RegisterTargetHit(SaveData s,int targetId)
    {
        if(s==null)return;Ensure(s);string id=TargetStableId(targetId);foreach(var e in s.targetHitCountsById)if(e.targetId==id){e.count++;return;}s.targetHitCountsById.Add(new TargetHitCountData{targetId=id,count=1});
    }
    public static string TargetStableId(int id){switch(id){case 0:return "apple";case 1:return "grapes";case 2:return "pineapple";case 3:return "banana";case 4:return "watermelon";case 6:return "lemon";case 7:return "orange";case 8:return "pear";case 9:return "strawberry";case 10:return "tomato";case 11:return "carrot";case 12:return "pepper";case 13:return "cucumber";case 14:return "eggplant";case 15:return "onion";case 16:return "corn";case 17:return "broccoli";case 18:return "raspberry";case 19:return "cherries";case 20:return "melon";case 21:return "lychee";case 22:return "mango";case 23:return "dragon_fruit";case 24:return "papaya";case 25:return "guava";default:return "target_"+id;}}
    public static int GetLegacyId(EquipmentFamilyDefinition f,string id){if(f!=null)foreach(var s in f.Skins)if(s.Id==id&&s.LegacyId>=0)return s.LegacyId;return 0;}
    private static EquipmentFamilyDefinition Family(string id,string name,EquipmentFamilyKind kind,string compatible,EquipmentSkinDefinition[] skins){for(int i=0;i<skins.Length;i++)if(skins[i]!=null){skins[i].DisplayOrder=i;skins[i].FamilyKind=kind;skins[i].FragmentEquipmentId=kind==EquipmentFamilyKind.Weapon?BowFragmentResource.Id:ArrowFragmentResource.Id;if(kind==EquipmentFamilyKind.Projectile){skins[i].RequiredRank=CollectionRarityRankRequirement.GetRequiredRank(skins[i].Rarity);skins[i].RequiredFragments=skins[i].UnlockedByDefault?0:CollectionRarityUnlockCost.GetArrowUnlockCostForRarity(skins[i].Rarity);}else if(!skins[i].UnlockedByDefault)skins[i].RequiredFragments=EquipmentUnlockService.RequiredFragmentsToUnlock;else skins[i].RequiredFragments=0;}return new EquipmentFamilyDefinition{Id=id,DisplayName=name,Kind=kind,CompatibleFamilyId=compatible,WeaponType=WeaponType.Bow,ProjectileType=ProjectileType.Arrow,Skins=new List<EquipmentSkinDefinition>(skins)};}
    private static EquipmentSkinDefinition Skin(string id,string name,CollectionRarity rarity,string path,int rank,SkinUnlockObjectiveType type,int required,int cost,int legacy,bool def=false,string target="",string gameplayPath="",string description="")
    {
        return new EquipmentSkinDefinition {
            Id=id,DisplayName=name,Description=description,Rarity=rarity,ResourcePath=path,
            GameplayResourcePath=gameplayPath,RequiredRank=rank,
            UnlockObjective=new SkinUnlockObjectiveDefinition(type,required,target),
            CoinCost=cost,LegacyId=legacy,UnlockedByDefault=def
        };
    }
    private static EquipmentSkinDefinition BonusSkin(string id,string name,CollectionRarity rarity,string path,int rank,int cost,string gameplayPath,string description,EquipmentBonusType bonusType,float level1,float level20)
    {
        EquipmentSkinDefinition skin=Skin(id,name,rarity,path,rank,SkinUnlockObjectiveType.None,0,cost,-1,false,"",gameplayPath,description);
        skin.BonusType=bonusType;skin.BonusValueAtLevel1=level1;skin.BonusValueAtLevel20=level20;
        return skin;
    }
    public static ProjectileEffectDefinition GetProjectileEffect(string id)
    {
        return null;
    }
    private static void Ensure(SaveData s){if(s.unlockedWeaponSkinIds==null)s.unlockedWeaponSkinIds=new List<string>();if(s.unlockedProjectileSkinIds==null)s.unlockedProjectileSkinIds=new List<string>();if(s.targetHitCountsById==null)s.targetHitCountsById=new List<TargetHitCountData>();}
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

public static class EquipmentBonusProvider
{
    public static float GetBonusValue(EquipmentSkinDefinition equipment, int level)
    {
        if (equipment == null || equipment.BonusType == EquipmentBonusType.None)
            return 0f;
        int clampedLevel = Mathf.Clamp(level,
            EquipmentUpgradeSystem.MinimumLevel,
            EquipmentUpgradeSystem.MaximumLevel);
        return Mathf.Lerp(equipment.BonusValueAtLevel1,
            equipment.BonusValueAtLevel20, (clampedLevel - 1f) / 19f);
    }

    public static float GetEquippedBowRewardBonusChance(SaveData save)
    {
        if (save == null)
            return 0f;
        EquipmentCustomization.Migrate(save);
        EquipmentSkinDefinition equipped = EquipmentCustomization.GetSkin(
            CollectionCategory.Bow, save.equippedBowId);
        if (equipped == null ||
            equipped.BonusType != EquipmentBonusType.BonusRewardChance)
            return 0f;
        return GetBonusValue(equipped,
            EquipmentUpgradeSystem.GetLevel(save, equipped.Id));
    }

    public static float GetFinalBonusRewardChancePercent(
        float baseChancePercent, SaveData save)
    {
        return Mathf.Clamp(baseChancePercent +
            GetEquippedBowRewardBonusChance(save), 0f, 100f);
    }

    public static float GetEquippedBowScoreBonus(SaveData save)
    {
        EquipmentSkinDefinition equipped = GetEquippedBow(save);
        return equipped != null && equipped.BonusType != EquipmentBonusType.None
            ? 0f : EquipmentUpgradeSystem.GetBowScoreBonus(
                EquipmentUpgradeSystem.GetLevel(save,
                    save == null ? null : save.equippedBowId));
    }

    public static float GetEquippedBowGoldBonus(SaveData save)
    {
        EquipmentSkinDefinition equipped = GetEquippedBow(save);
        return equipped != null && equipped.BonusType != EquipmentBonusType.None
            ? 0f : EquipmentUpgradeSystem.GetBowGoldBonus(
                EquipmentUpgradeSystem.GetLevel(save,
                    save == null ? null : save.equippedBowId));
    }

    public static float GetEquippedBowShotPowerModifierPercent(SaveData save)
    {
        EquipmentSkinDefinition equipped = GetEquippedBow(save);
        return equipped == null || equipped.BonusType != EquipmentBonusType.None
            ? 0f : EquipmentShotPowerModifiers.GetBowPowerModifierPercent(
                (int)equipped.Rarity);
    }

    private static EquipmentSkinDefinition GetEquippedBow(SaveData save)
    {
        return save == null ? null : EquipmentCustomization.GetSkin(
            CollectionCategory.Bow, save.equippedBowId);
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
