using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum CollectionCategory
{
    Character = 0,
    Bow = 1,
    Arrow = 2,
    Effect = 3,
    Target = 4
}


public enum TargetType
{
    Fruit = 0,
    Vegetable = 1
}

public enum TargetSelectionMode
{
    Mixed = 0,
    Fruits = 1,
    Vegetables = 2
}

[Serializable]
public sealed class TargetDefinition
{
    public int Id;
    public string Name;
    public TargetType Type;
    public bool EnabledInRotation=true;
}

public enum CollectionRarity
{
    Common = 0,
    Rare = 1,
    Epic = 2,
    Legendary = 3,
    Mythic = 4,
    Ancestral = 5
}

public static class CollectionRarityRankRequirement
{
    public const int MaximumRank = 100;

    public static int GetMinimumRank(CollectionRarity rarity)
    {
        switch (rarity)
        {
            case CollectionRarity.Common: return 1;
            case CollectionRarity.Rare: return 20;
            case CollectionRarity.Epic: return 40;
            case CollectionRarity.Legendary: return 60;
            case CollectionRarity.Mythic: return 80;
            case CollectionRarity.Ancestral: return 100;
            default: return 0;
        }
    }

    public static int GetRequiredRank(CollectionRarity rarity, int itemRequiredRank = 0)
    {
        return Mathf.Clamp(
            Mathf.Max(itemRequiredRank, GetMinimumRank(rarity)),
            0,
            MaximumRank);
    }
}

public static class CollectionRarityUnlockCost
{
    public static int GetArrowUnlockCostForRarity(CollectionRarity rarity)
    {
        switch (rarity)
        {
            case CollectionRarity.Common: return 10;
            case CollectionRarity.Rare: return 20;
            case CollectionRarity.Epic: return 30;
            case CollectionRarity.Legendary: return 35;
            case CollectionRarity.Mythic: return 40;
            case CollectionRarity.Ancestral: return 50;
            default: return 0;
        }
    }
}

public static class CollectionRarityOrder
{
    public static int Get(CollectionRarity rarity)
    {
        switch (rarity)
        {
            case CollectionRarity.Common: return 0;
            case CollectionRarity.Rare: return 1;
            case CollectionRarity.Epic: return 2;
            case CollectionRarity.Legendary: return 3;
            case CollectionRarity.Mythic: return 4;
            case CollectionRarity.Ancestral: return 5;
            default: return int.MaxValue;
        }
    }

    public static List<CollectionItemData> SortForDisplay(
        IEnumerable<CollectionItemData> source,
        bool descending = false)
    {
        if (source == null)
            return new List<CollectionItemData>();

        // LINQ's stable ordering preserves the catalog's intentional order for ties.
        return descending
            ? source.OrderByDescending(item => Get(item.Rarity)).ToList()
            : source.OrderBy(item => Get(item.Rarity)).ToList();
    }
}

[Serializable]
public sealed class CollectionItemData
{
    public int Id;
    public string StableId;
    public string Name;
    public CollectionCategory Category;
    public CollectionRarity Rarity;
    public int CoinCost;
    public int RequiredLevel;
    public string ResourcePath;
    public string PortraitResourcePath;
    public string ProfileAvatarResourcePath;
    public string Description;
    public TargetType TargetType;
    [Min(0)]
    [Tooltip("Bonus fixe d'XP accorde pour chaque niveau termine avec cet element actif.")]
    public int ExperienceBonusPerCompletedLevel;
    [Min(0)]
    [Tooltip("Emplacement neutre reserve a un futur bonus de personnage.")]
    public int FutureCharacterBonus;
    [Min(0f)]
    public float GameplayHorizontalOffsetPixels;
    public bool RequiresCurrentRank;

    public float ExperiencePercentBonus => 0f;
    public float GoldPercentBonus => 0f;

    public int ExperienceBonus
    {
        get
        {
            return Category == CollectionCategory.Target
                ? 0
                : Mathf.Max(0, ExperienceBonusPerCompletedLevel);
        }
    }

    public int RequiredRank
    {
        get
        {
            return CollectionRarityRankRequirement.GetRequiredRank(Rarity, RequiredLevel);
        }
    }

    public CollectionItemData(
        int id,
        string name,
        CollectionCategory category,
        CollectionRarity rarity,
        int coinCost,
        int requiredLevel,
        string resourcePath,
        TargetType targetType,
        int experienceBonusPerCompletedLevel)
        : this(
            id, name, category, rarity, coinCost, requiredLevel,
            resourcePath, targetType, experienceBonusPerCompletedLevel,
            null, 0, null, 0f, false)
    {
    }

    public CollectionItemData(
        int id,
        string name,
        CollectionCategory category,
        CollectionRarity rarity,
        int coinCost,
        int requiredLevel,
        string resourcePath,
        TargetType targetType = TargetType.Fruit,
        int experienceBonusPerCompletedLevel = 0,
        string portraitResourcePath = null,
        int futureCharacterBonus = 0,
        string description = null,
        float gameplayHorizontalOffsetPixels = 0f,
        bool requiresCurrentRank = false,
        string profileAvatarResourcePath = null)
    {
        Id = id;
        StableId = category == CollectionCategory.Character
            ? "character_" + name.ToLowerInvariant()
            : string.Empty;
        Name = name;
        Category = category;
        Rarity = rarity;
        CoinCost = coinCost;
        RequiredLevel = requiredLevel;
        ResourcePath = resourcePath;
        PortraitResourcePath = portraitResourcePath;
        ProfileAvatarResourcePath = string.IsNullOrEmpty(profileAvatarResourcePath)
            ? portraitResourcePath
            : profileAvatarResourcePath;
        TargetType = targetType;
        ExperienceBonusPerCompletedLevel =
            Mathf.Max(0, experienceBonusPerCompletedLevel);
        FutureCharacterBonus = Mathf.Max(0, futureCharacterBonus);
        Description = description ?? string.Empty;
        GameplayHorizontalOffsetPixels = Mathf.Max(0f, gameplayHorizontalOffsetPixels);
        RequiresCurrentRank = requiresCurrentRank;
    }
}

[DefaultExecutionOrder(-9500)]
public sealed class CollectionManager : MonoBehaviour
{
    public static CollectionManager Instance
    {
        get;
        private set;
    }

    public event Action CollectionChanged;

    private readonly Dictionary<
        CollectionCategory,
        List<CollectionItemData>
    > catalog =
        new Dictionary<
            CollectionCategory,
            List<CollectionItemData>
        >();

    private SaveData save;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "CollectionManager"
            );

        root.AddComponent<
            CollectionManager
        >();

        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Initialize();
    }

    private void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveChanged +=
                HandleSharedSaveChanged;
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveChanged -=
                HandleSharedSaveChanged;
        }
    }

    private void HandleSharedSaveChanged(
        SaveData sharedSave)
    {
        if (sharedSave == null)
            return;

        save = sharedSave;
        save.SanitizeForV4();
        RefreshArrowRankUnlocks();

        CollectionChanged?.Invoke();
    }

    public void Initialize()
    {
        if (initialized)
            return;

        initialized = true;

        BuildCatalog();
        ReloadSave();
        EnsureDefaultItems();
    }

    public void ReloadSave()
    {
        if (GameManager.Instance != null)
        {
            save =
                GameManager.Instance
                    .GetSharedSave();
        }
        else
        {
            save =
                SaveSystem.Load();

            if (save == null)
                save = new SaveData();

            save.SanitizeForV4();
        }
    }

    private SaveData GetSharedSave()
    {
        if (GameManager.Instance != null)
        {
            SaveData shared =
                GameManager.Instance
                    .GetSharedSave();

            if (!object.ReferenceEquals(
                    save,
                    shared))
            {
                save = shared;
            }
        }
        else if (save == null)
        {
            ReloadSave();
        }

        return save;
    }

    public IReadOnlyList<CollectionItemData> GetItems(
        CollectionCategory category)
    {
        Initialize();
        GetSharedSave();

        List<CollectionItemData> items;

        if (catalog.TryGetValue(
                category,
                out items))
        {
            return items;
        }

        return Array.Empty<CollectionItemData>();
    }

    public IReadOnlyList<CollectionItemData> GetDisplayItems(
        CollectionCategory category,
        bool descending = false)
    {
        return CollectionRarityOrder.SortForDisplay(
            GetItems(category),
            descending);
    }

    public CollectionItemData GetItem(
        CollectionCategory category,
        int id)
    {
        IReadOnlyList<CollectionItemData> items =
            GetItems(category);

        for (int i = 0;
             i < items.Count;
             i++)
        {
            if (items[i].Id == id)
                return items[i];
        }

        return null;
    }

    public CollectionItemData GetCharacter(string stableId)
    {
        IReadOnlyList<CollectionItemData> items = GetItems(CollectionCategory.Character);
        for (int i = 0; i < items.Count; i++)
            if (string.Equals(items[i].StableId, stableId, StringComparison.Ordinal))
                return items[i];
        return null;
    }

    public CollectionItemData GetEquippedItem(
        CollectionCategory category)
    {
        return GetItem(
            category,
            GetSelectedId(category)
        );
    }

    public int GetSelectedId(
        CollectionCategory category)
    {
        Initialize();

        switch (category)
        {
            case CollectionCategory.Character:
                CollectionItemData selectedCharacter = GetCharacter(save.equippedCharacterId);
                return selectedCharacter != null ? selectedCharacter.Id : save.selectedArcherSkin;

            case CollectionCategory.Bow:
                return save.selectedBow;

            case CollectionCategory.Arrow:
                return save.selectedArrow;

            case CollectionCategory.Effect:
                // Effet de flèche actuellement équipé.
                return save.selectedEffect;

            case CollectionCategory.Target:
                return save.selectedTarget;

            default:
                return 0;
        }
    }

    public bool IsUnlocked(
        CollectionCategory category,
        int id)
    {
        Initialize();

        if (id < 0 ||
            id > 30)
        {
            return false;
        }

        int mask =
            GetUnlockedMask(category);

        bool owned = (mask & (1 << id)) != 0;
        CollectionItemData item = GetItem(category, id);
        if (category == CollectionCategory.Character && item != null &&
            save.unlockedCharacterIds != null)
            owned |= save.unlockedCharacterIds.Contains(item.StableId);
        bool rankAllowsUse = CanUseEquipment(item);
        bool availableByRank = item != null && item.RequiresCurrentRank &&
            rankAllowsUse;
        return ((owned || availableByRank) && rankAllowsUse) ||
            (category == CollectionCategory.Character &&
             MeetsRankRequirement(category, id));
    }

    public bool IsEquipped(
        CollectionCategory category,
        int id)
    {
        // Les cibles ne sont plus équipées individuellement. L'ancien champ
        // selectedTarget reste dans la sauvegarde uniquement pour compatibilité.
        if (category == CollectionCategory.Target)
            return false;

        return GetSelectedId(category) == id &&
            CanUseEquipment(GetItem(category, id));
    }

    public int GetRequiredRank(
        CollectionCategory category,
        int id,
        int existingRequiredRank = 0)
    {
        CollectionItemData item = GetItem(category, id);
        if (item == null)
            return Mathf.Clamp(existingRequiredRank, 0, CollectionRarityRankRequirement.MaximumRank);

        return CollectionRarityRankRequirement.GetRequiredRank(
            item.Rarity,
            Mathf.Max(item.RequiredLevel, existingRequiredRank));
    }

    public bool MeetsRankRequirement(
        CollectionCategory category,
        int id,
        int existingRequiredRank = 0)
    {
        GetSharedSave();
        return save != null &&
            Mathf.Clamp(save.playerRank, 1, CollectionRarityRankRequirement.MaximumRank) >=
            GetRequiredRank(category, id, existingRequiredRank);
    }

    public bool CanUseEquipment(CollectionItemData item)
    {
        if (item == null)
            return false;
        if (item.Category != CollectionCategory.Bow &&
            item.Category != CollectionCategory.Arrow &&
            !item.RequiresCurrentRank)
            return true;
        GetSharedSave();
        return save != null &&
            EquipmentRankAccess.CanUseEquipment(
                save, item.Rarity, item.RequiredLevel);
    }

    public bool CanPurchase(
        CollectionCategory category,
        int id,
        out string reason)
    {
        Initialize();
        GetSharedSave();

        reason =
            "Cet objet se débloque par le Rang ou dans Récompenses.";

        return false;
    }

    public bool Purchase(
        CollectionCategory category,
        int id)
    {
        // Les achats directs depuis la Collection sont désactivés.
        // Les objets sont obtenus par le Rang permanent ou via Récompenses.
        return false;
    }

    public bool Equip(
        CollectionCategory category,
        int id)
    {
        Initialize();
        GetSharedSave();

        if (category == CollectionCategory.Target)
            return false;

        if (!IsUnlocked(category, id) ||
            !CanUseEquipment(GetItem(category, id)))
        {
            return false;
        }

        if (IsEquipped(
                category,
                id))
        {
            return true;
        }

        SetSelectedId(
            category,
            id
        );

        if (category == CollectionCategory.Arrow)
        {
            int effectId = GetEffectIdForArrow(id);
            SetUnlocked(CollectionCategory.Effect, effectId, true);
            SetSelectedId(CollectionCategory.Effect, effectId);
        }

        SaveAndNotify();
        return true;
    }

    public bool Unlock(
        CollectionCategory category,
        int id,
        bool equipImmediately = false)
    {
        Initialize();
        GetSharedSave();

        CollectionItemData item =
            GetItem(
                category,
                id
            );

        if (item == null)
            return false;

        // Existing save masks remain authoritative: only a future unlock is gated.
        if (!IsUnlocked(category, id) &&
            !MeetsRankRequirement(category, id))
        {
            return false;
        }

        bool changed =
            !IsUnlocked(
                category,
                id
            );

        SetUnlocked(
            category,
            id,
            true
        );

        if (category == CollectionCategory.Arrow)
        {
            SetUnlocked(
                CollectionCategory.Effect,
                GetEffectIdForArrow(id),
                true
            );
        }

        if (equipImmediately)
        {
            SetSelectedId(
                category,
                id
            );

            if (category == CollectionCategory.Arrow)
            {
                SetSelectedId(
                    CollectionCategory.Effect,
                    GetEffectIdForArrow(id)
                );
            }

            changed = true;
        }

        if (changed)
            SaveAndNotify();

        return true;
    }

    public int CountUnlocked(
        CollectionCategory category)
    {
        GetSharedSave();
        IReadOnlyList<CollectionItemData> items =
            GetItems(category);

        int count = 0;

        for (int i = 0;
             i < items.Count;
             i++)
        {
            if (IsUnlocked(
                    category,
                    items[i].Id))
            {
                count++;
            }
        }

        return count;
    }

    public float GetCompletion01(
        CollectionCategory category)
    {
        IReadOnlyList<CollectionItemData> items =
            GetItems(category);

        if (items.Count == 0)
            return 0f;

        return
            CountUnlocked(category) /
            (float)items.Count;
    }

    public float GetTotalCompletion01()
    {
        int total = 0;
        int unlocked = 0;

        foreach (
            KeyValuePair<
                CollectionCategory,
                List<CollectionItemData>
            > pair in catalog)
        {
            total +=
                pair.Value.Count;

            unlocked +=
                CountUnlocked(
                    pair.Key
                );
        }

        if (total <= 0)
            return 0f;

        return
            unlocked /
            (float)total;
    }

    public Texture2D LoadPreview(
        CollectionCategory category,
        int id)
    {
        CollectionItemData item =
            GetItem(
                category,
                id
            );

        // Rowan utilise un portrait dédié correspondant à son évolution actuelle.
        // Les autres personnages utilisent leur portrait de catalogue dédié.
        if (category == CollectionCategory.Character && id == 0)
        {
            SaveData currentSave =
                GameManager.Instance != null
                ? GameManager.Instance.GetSharedSave()
                : SaveSystem.Load();

            int evolution =
                CharacterEvolutionSystem.GetEvolutionLevel(
                    currentSave,
                    0
                );

            Texture2D rowanPortrait =
                Resources.Load<Texture2D>(
                    "Textures/Characters/Icons/rowan_icon_evo_" +
                    evolution
                );

            if (rowanPortrait != null)
            {
                rowanPortrait.filterMode = FilterMode.Bilinear;
                rowanPortrait.wrapMode = TextureWrapMode.Clamp;
                return rowanPortrait;
            }
        }

        if (category == CollectionCategory.Character && item != null &&
            !string.IsNullOrEmpty(item.PortraitResourcePath))
        {
            Texture2D portrait = Resources.Load<Texture2D>(item.PortraitResourcePath);
            if (portrait != null)
            {
                portrait.filterMode = FilterMode.Bilinear;
                portrait.wrapMode = TextureWrapMode.Clamp;
                return portrait;
            }
        }

        if (item == null ||
            string.IsNullOrEmpty(
                item.ResourcePath))
        {
            return null;
        }

        Texture2D texture =
            Resources.Load<Texture2D>(
                item.ResourcePath
            );

        // Emplacement temporaire pour arrow_4 et arrow_5 : aucun nouveau sprite
        // n'est créé, et l'Armurerie reste fonctionnelle jusqu'à leur livraison.
        if (texture == null && category == CollectionCategory.Arrow && id >= 4)
            texture = Resources.Load<Texture2D>("Textures/Gameplay/Arrows/arrow_0");

        if (texture == null && category == CollectionCategory.Target)
        {
            Debug.LogWarning(
                "[Collection] Visuel de cible manquant : id=" + item.Id +
                ", nom=" + item.Name + ", chemin attendu=" + item.ResourcePath);
        }

        if (texture != null)
        {
            texture.filterMode =
                FilterMode.Point;

            texture.wrapMode =
                TextureWrapMode.Clamp;

            texture.anisoLevel = 0;
        }

        return texture;
    }

    public static string GetRarityLabel(
        CollectionRarity rarity)
    {
        switch (rarity)
        {
            case CollectionRarity.Rare:
                return "RARE";

            case CollectionRarity.Epic:
                return "ÉPIQUE";

            case CollectionRarity.Legendary:
                return "LÉGENDAIRE";

            case CollectionRarity.Mythic:
                return "MYTHIQUE";

            case CollectionRarity.Ancestral:
                return "ANCESTRAL";

            default:
                return "COMMUN";
        }
    }

    public static Color GetRarityColor(
        CollectionRarity rarity)
    {
        switch (rarity)
        {
            case CollectionRarity.Rare:
                return new Color(
                    0.40f,
                    0.76f,
                    1f
                );

            case CollectionRarity.Epic:
                return new Color(
                    0.82f,
                    0.48f,
                    1f
                );

            case CollectionRarity.Legendary:
                return new Color(
                    1f,
                    0.66f,
                    0.18f
                );

            case CollectionRarity.Mythic:
                return new Color(
                    0.72f,
                    0.24f,
                    0.62f
                );

            case CollectionRarity.Ancestral:
                return new Color(
                    0.94f,
                    0.76f,
                    0.36f
                );

            default:
                return new Color(
                    0.64f,
                    1f,
                    0.62f
                );
        }
    }

    private void EnsureDefaultItems()
    {
        MigrateCharacterStableIds();
        SetUnlocked(
            CollectionCategory.Character,
            0,
            true
        );

        SetUnlocked(
            CollectionCategory.Bow,
            0,
            true
        );

        SetUnlocked(
            CollectionCategory.Arrow,
            0,
            true
        );

        SetUnlocked(
            CollectionCategory.Effect,
            0,
            true
        );

        RefreshArrowRankUnlocks();

        // Quatre fruits de départ pour que chaque mode possède
        // immédiatement une rotation jouable et lisible.
        for (int targetId = 0; targetId < 4; targetId++)
            SetUnlocked(CollectionCategory.Target, targetId, true);

        RefreshTargetUnlocks();

        save.selectedArcherSkin =
            ClampSelected(
                CollectionCategory.Character,
                save.selectedArcherSkin
            );

        save.selectedBow =
            ClampSelected(
                CollectionCategory.Bow,
                save.selectedBow
            );

        // Une ancienne sauvegarde peut encore avoir l'arc d'id 2 équipée.
        // Elle revient uniquement à l'arc de base si son nouveau rang
        // Mythique n'est pas atteint; la possession reste intacte.
        CollectionItemData selectedBow = GetItem(
            CollectionCategory.Bow, save.selectedBow);
        if (selectedBow != null && !CanUseEquipment(selectedBow))
            save.selectedBow = 0;

        save.selectedArrow =
            ClampSelected(
                CollectionCategory.Arrow,
                save.selectedArrow
            );
        CollectionItemData selectedArrow = GetItem(
            CollectionCategory.Arrow, save.selectedArrow);
        if (selectedArrow != null && !CanUseEquipment(selectedArrow))
            save.selectedArrow = 0;

        // L'effet suit toujours le flèche équipé. Les IDs 0 à 3 sont conservés,
        // ce qui préserve automatiquement les anciennes sélections.
        save.selectedEffect = GetEffectIdForArrow(save.selectedArrow);

        save.selectedTarget =
            ClampSelected(
                CollectionCategory.Target,
                save.selectedTarget
            );

        SaveCurrentData();
    }

    private void MigrateCharacterStableIds()
    {
        if (save.unlockedCharacterIds == null)
            save.unlockedCharacterIds = new List<string>();
        if (save.characterStableIdMigrationVersion >= 1)
            return;

        IReadOnlyList<CollectionItemData> characters = GetItems(CollectionCategory.Character);
        for (int i = 0; i < characters.Count; i++)
        {
            CollectionItemData character = characters[i];
            if ((save.unlockedArcherSkinsMask & (1 << character.Id)) != 0 &&
                !save.unlockedCharacterIds.Contains(character.StableId))
                save.unlockedCharacterIds.Add(character.StableId);
        }

        CollectionItemData selected = GetItem(
            CollectionCategory.Character, save.selectedArcherSkin);
        save.equippedCharacterId = selected != null
            ? selected.StableId : "character_rowan";
        save.characterStableIdMigrationVersion = 1;
    }

    private void RefreshArrowRankUnlocks()
    {
        // Les bits déjà acquis restent intacts. Les nouveaux flèches deviennent
        // disponibles dès que le rang partagé atteint le seuil de leur rareté.
        IReadOnlyList<CollectionItemData> arrows = GetItems(CollectionCategory.Arrow);
        for (int i = 0; i < arrows.Count; i++)
        {
            CollectionItemData arrow = arrows[i];
            if (save.playerRank >= arrow.RequiredRank)
            {
                SetUnlocked(CollectionCategory.Arrow, arrow.Id, true);
                SetUnlocked(CollectionCategory.Effect, GetEffectIdForArrow(arrow.Id), true);
            }
        }
    }

    private int ClampSelected(
        CollectionCategory category,
        int selected)
    {
        IReadOnlyList<CollectionItemData> items =
            GetItems(category);

        if (items.Count <= 0)
            return 0;

        // Les identifiants de cible sont persistants et peuvent contenir des
        // trous (l'id 5 de la pêche reste réservé pour les anciennes saves).
        // Une ancienne sélection inactive revient au premier contenu valide
        // sans modifier le reste du profil.
        if (GetItem(category, selected) != null)
            return selected;

        return items[0].Id;
    }

    private int GetUnlockedMask(
        CollectionCategory category)
    {
        switch (category)
        {
            case CollectionCategory.Character:
                return
                    save.unlockedArcherSkinsMask;

            case CollectionCategory.Bow:
                return
                    save.unlockedBowsMask;

            case CollectionCategory.Arrow:
                return
                    save.unlockedArrowsMask;

            case CollectionCategory.Effect:
                // Effets de flèche débloqués.
                return save.unlockedEffectsMask;

            case CollectionCategory.Target:
                return save.unlockedTargetsMask;

            default:
                return 0;
        }
    }

    private void SetUnlocked(
        CollectionCategory category,
        int id,
        bool unlocked)
    {
        int bit =
            1 << id;

        switch (category)
        {
            case CollectionCategory.Character:
                save.unlockedArcherSkinsMask =
                    unlocked
                    ? save.unlockedArcherSkinsMask | bit
                    : save.unlockedArcherSkinsMask & ~bit;
                CollectionItemData character = GetItem(category, id);
                if (character != null)
                {
                    if (save.unlockedCharacterIds == null)
                        save.unlockedCharacterIds = new List<string>();
                    if (unlocked && !save.unlockedCharacterIds.Contains(character.StableId))
                        save.unlockedCharacterIds.Add(character.StableId);
                    else if (!unlocked)
                        save.unlockedCharacterIds.Remove(character.StableId);
                }
                break;

            case CollectionCategory.Bow:
                save.unlockedBowsMask =
                    unlocked
                    ? save.unlockedBowsMask | bit
                    : save.unlockedBowsMask & ~bit;
                break;

            case CollectionCategory.Arrow:
                save.unlockedArrowsMask =
                    unlocked
                    ? save.unlockedArrowsMask | bit
                    : save.unlockedArrowsMask & ~bit;
                break;

            case CollectionCategory.Effect:
                save.unlockedEffectsMask =
                    unlocked
                    ? save.unlockedEffectsMask | bit
                    : save.unlockedEffectsMask & ~bit;
                break;

            case CollectionCategory.Target:
                save.unlockedTargetsMask =
                    unlocked
                    ? save.unlockedTargetsMask | bit
                    : save.unlockedTargetsMask & ~bit;
                break;
        }
    }

    private void SetSelectedId(
        CollectionCategory category,
        int id)
    {
        int max =
            Mathf.Max(
                0,
                GetItems(category).Count - 1
            );

        int clamped =
            Mathf.Clamp(
                id,
                0,
                max
            );

        switch (category)
        {
            case CollectionCategory.Character:
                save.selectedArcherSkin =
                    clamped;
                CollectionItemData character = GetItem(category, clamped);
                if (character != null)
                    save.equippedCharacterId = character.StableId;
                break;

            case CollectionCategory.Bow:
                save.selectedBow =
                    clamped;
                break;

            case CollectionCategory.Arrow:
                save.selectedArrow =
                    clamped;
                break;

            case CollectionCategory.Effect:
                save.selectedEffect = clamped;
                break;

            case CollectionCategory.Target:
                save.selectedTarget = clamped;
                break;
        }
    }

    public TargetSelectionMode GetTargetSelectionMode()
    {
        Initialize();
        GetSharedSave();
        return (TargetSelectionMode)Mathf.Clamp(save.selectedTargetMode, 0, 2);
    }

    public void SetTargetSelectionMode(TargetSelectionMode mode)
    {
        Initialize();
        GetSharedSave();
        int value = Mathf.Clamp((int)mode, 0, 2);
        if (save.selectedTargetMode == value)
            return;

        save.selectedTargetMode = value;
        SaveAndNotify();
    }

    public bool HasUnlockedTargets(TargetType type)
    {
        Initialize();
        RefreshTargetUnlocks();

        IReadOnlyList<CollectionItemData> targets =
            GetItems(CollectionCategory.Target);
        for (int index = 0; index < targets.Count; index++)
        {
            CollectionItemData target = targets[index];
            if (target.TargetType == type &&
                IsUnlocked(CollectionCategory.Target, target.Id) &&
                HasValidTargetResource(target))
                return true;
        }

        return false;
    }

    public TargetType GetTargetType(int targetId)
    {
        CollectionItemData target =
            GetItem(CollectionCategory.Target, targetId);
        return target != null ? target.TargetType : TargetType.Fruit;
    }

    // Correctif 33 - Phase 3 : fournit au gameplay une cible réellement
    // débloquée et compatible avec le mode choisi dans la Collection.
    public int GetRandomUnlockedTargetId(int previousTargetId = -1)
    {
        Initialize();
        RefreshTargetUnlocks();

        TargetSelectionMode mode = GetTargetSelectionMode();
        List<CollectionItemData> candidates = new List<CollectionItemData>();

        IReadOnlyList<CollectionItemData> targets =
            GetItems(CollectionCategory.Target);
        for (int index = 0; index < targets.Count; index++)
        {
            CollectionItemData target = targets[index];
            if (!IsUnlocked(CollectionCategory.Target, target.Id) ||
                !HasValidTargetResource(target))
                continue;

            TargetType type = target.TargetType;
            bool accepted =
                mode == TargetSelectionMode.Mixed ||
                (mode == TargetSelectionMode.Fruits && type == TargetType.Fruit) ||
                (mode == TargetSelectionMode.Vegetables && type == TargetType.Vegetable);

            if (accepted && target.Rarity != CollectionRarity.Ancestral)
                candidates.Add(target);
        }

        // Sécurité : si aucun légume n'est encore débloqué, on utilise les
        // fruits disponibles au lieu de laisser le niveau sans cible.
        if (candidates.Count == 0)
        {
            for (int index = 0; index < targets.Count; index++)
            {
                CollectionItemData target = targets[index];
                if (target.TargetType == TargetType.Fruit &&
                    target.Rarity != CollectionRarity.Ancestral &&
                    IsUnlocked(CollectionCategory.Target, target.Id) &&
                    HasValidTargetResource(target))
                    candidates.Add(target);
            }

            Debug.LogWarning(
                "[TargetSelection] Aucun candidat valide pour le mode " + mode +
                ". Fallback vers les fruits sans modifier le mode sauvegardé.");
        }

        if (candidates.Count == 0)
            return 0;

        if (candidates.Count == 1)
            return candidates[0].Id;

        HashSet<CollectionRarity> availableRarities =
            new HashSet<CollectionRarity>();
        for (int index = 0; index < candidates.Count; index++)
            availableRarities.Add(candidates[index].Rarity);

        // Les raretes absentes de la categorie active sont retirees pour ce
        // cycle. Le tirage sur leur total restant renormalise naturellement
        // les proportions sans modifier la table officielle 60/25/10/4/1.
        List<RaritySpawnWeight> availableWeights =
            TargetRaritySelector.GetAvailableWeights(availableRarities);
        int rarityRoll = UnityEngine.Random.Range(
            0,
            TargetRaritySelector.GetTotalWeight(availableWeights));
        CollectionRarity selectedRarity =
            TargetRaritySelector.RollAvailable(availableWeights, rarityRoll);

        List<int> rarityCandidates = new List<int>();
        for (int index = 0; index < candidates.Count; index++)
        {
            if (candidates[index].Rarity == selectedRarity)
                rarityCandidates.Add(candidates[index].Id);
        }

        int selected = rarityCandidates[
            UnityEngine.Random.Range(0, rarityCandidates.Count)];
        if (selected == previousTargetId && rarityCandidates.Count > 1)
        {
            int previousIndex = rarityCandidates.IndexOf(selected);
            selected = rarityCandidates[
                (previousIndex + UnityEngine.Random.Range(1, rarityCandidates.Count)) %
                rarityCandidates.Count];
        }

        #if UNITY_EDITOR
        CollectionItemData selectedTarget =
            GetItem(CollectionCategory.Target, selected);
        Debug.Log(
            "[TargetSelection] nom=" + selectedTarget.Name +
            ", id=" + selectedTarget.Id +
            ", type=" + selectedTarget.TargetType +
            ", mode=" + mode);
        #endif

        return selected;
    }

    private static bool HasValidTargetResource(CollectionItemData target)
    {
        return target != null &&
            !string.IsNullOrEmpty(target.ResourcePath) &&
            Resources.Load<Sprite>(target.ResourcePath) != null;
    }

    public void RefreshTargetUnlocks()
    {
        GetSharedSave();
        if (save == null)
            return;

        // Fruits supplémentaires historiques.
        if (save.totalHits >= 25) TryUnlockTarget(4);
        if (save.totalHits >= 150) TryUnlockTarget(6);
        if (save.bestCombo >= 10) TryUnlockTarget(7);
        if (save.playerRank >= 8) TryUnlockTarget(8, 8);
        if (save.playerRank >= 12) TryUnlockTarget(9, 12);

        // Nouveau roster demandé : disponible immédiatement et soumis à la
        // même sélection uniforme que les autres fruits actifs.
        for (int targetId = 18; targetId <= 25; targetId++)
            TryUnlockTarget(targetId);

        // Légumes : ils apparaissent progressivement dans la rotation.
        if (save.totalHits >= 100) TryUnlockTarget(10);
        if (save.totalHits >= 200) TryUnlockTarget(11);
        if (save.bestCombo >= 15) TryUnlockTarget(12);
        if (save.playerRank >= 15) TryUnlockTarget(13, 15);
        if (save.totalHits >= 250) TryUnlockTarget(14);
        if (save.totalHits >= 300) TryUnlockTarget(15);
        if (save.bestCombo >= 25) TryUnlockTarget(16);
        if (save.playerRank >= 30) TryUnlockTarget(17, 30);
    }

    private void TryUnlockTarget(int targetId, int existingRequiredRank = 0)
    {
        if (IsUnlocked(CollectionCategory.Target, targetId) ||
            MeetsRankRequirement(CollectionCategory.Target, targetId, existingRequiredRank))
        {
            SetUnlocked(CollectionCategory.Target, targetId, true);
        }
    }

    public string GetTargetUnlockDescription(int targetId)
    {
        string historicalRequirement;
        switch (targetId)
        {
            case 4: historicalRequirement = "Toucher 25 cibles"; break;
            case 6: historicalRequirement = "Toucher 150 cibles"; break;
            case 7: historicalRequirement = "Atteindre un combo de 10"; break;
            case 8: historicalRequirement = "Atteindre le rang 8"; break;
            case 9: historicalRequirement = "Atteindre le rang 12"; break;
            case 10: historicalRequirement = "Toucher 100 cibles"; break;
            case 11: historicalRequirement = "Toucher 200 cibles"; break;
            case 12: historicalRequirement = "Atteindre un combo de 15"; break;
            case 13: historicalRequirement = "Atteindre le rang 15"; break;
            case 14: historicalRequirement = "Toucher 250 cibles"; break;
            case 15: historicalRequirement = "Toucher 300 cibles"; break;
            case 16: historicalRequirement = "Atteindre un combo de 25"; break;
            case 17: historicalRequirement = "Atteindre le rang 30"; break;
            default: historicalRequirement = "Disponible dès le départ"; break;
        }

        int historicalRank = targetId == 8 ? 8 : targetId == 9 ? 12 :
            targetId == 13 ? 15 : targetId == 17 ? 30 : 0;
        int requiredRank = GetRequiredRank(CollectionCategory.Target, targetId, historicalRank);
        return requiredRank > 0
            ? historicalRequirement + "\nDébloqué au rang " + requiredRank
            : historicalRequirement;
    }

    public void GetTargetUnlockProgress(int targetId, out int current, out int required)
    {
        GetSharedSave();
        current = 1;
        required = 1;
        if (save == null) return;

        switch (targetId)
        {
            case 4: current = save.totalHits; required = 25; break;
            case 5: current = save.totalHits; required = 75; break;
            case 6: current = save.totalHits; required = 150; break;
            case 7: current = save.bestCombo; required = 10; break;
            case 8: current = save.playerRank; required = 8; break;
            case 9: current = save.playerRank; required = 12; break;
            case 10: current = save.totalHits; required = 100; break;
            case 11: current = save.totalHits; required = 200; break;
            case 12: current = save.bestCombo; required = 15; break;
            case 13: current = save.playerRank; required = 15; break;
            case 14: current = save.totalHits; required = 250; break;
            case 15: current = save.totalHits; required = 300; break;
            case 16: current = save.bestCombo; required = 25; break;
            case 17: current = save.playerRank; required = 30; break;
        }
        current = Mathf.Clamp(current, 0, required);
    }

    private void SaveAndNotify()
    {
        SaveCurrentData();
        CollectionChanged?.Invoke();
    }

    private void SaveCurrentData()
    {
        SaveData current =
            GetSharedSave();

        current.SanitizeForV4();

        if (GameManager.Instance != null)
        {
            if (!object.ReferenceEquals(
                    GameManager.Instance.Save,
                    current))
            {
                GameManager.Instance
                    .ReplaceSharedSave(
                        current,
                        false
                    );
            }

            GameManager.Instance
                .SaveGame();

            save =
                GameManager.Instance
                    .GetSharedSave();
        }
        else
        {
            SaveSystem.Save(
                current
            );
        }
    }

    public int GetEffectIdForArrow(int arrowId)
    {
        // Les IDs persistants des flèches et de leurs effets sont identiques.
        return Mathf.Clamp(arrowId, 0, 5);
    }

    private void BuildCatalog()
    {
        catalog.Clear();

        catalog[
            CollectionCategory.Character
        ] =
            new List<CollectionItemData>
            {
                new CollectionItemData(
                    0,
                    "ROWAN",
                    CollectionCategory.Character,
                    CollectionRarity.Common,
                    0,
                    1,
                    "Textures/Characters/Skins/archer_skin_0_0"
                ),
                new CollectionItemData(
                    1,
                    "EVORA",
                    CollectionCategory.Character,
                    CollectionRarity.Common,
                    0,
                    1,
                    "Textures/Characters/Roster/Gameplay/evora_gameplay",
                    portraitResourcePath: "Textures/Characters/Roster/Portraits/evora_portrait"
                ),
                new CollectionItemData(
                    2, "HÉLINE", CollectionCategory.Character,
                    CollectionRarity.Epic, 0, 40,
                    "Textures/Characters/Roster/Gameplay/heline_gameplay",
                    portraitResourcePath: "Textures/Characters/Roster/Portraits/heline_portrait"
                ),
                new CollectionItemData(
                    3, "KAËLYS", CollectionCategory.Character,
                    CollectionRarity.Legendary, 0, 60,
                    "Textures/Characters/Roster/Gameplay/kaelys_gameplay",
                    portraitResourcePath: "Textures/Characters/Roster/Portraits/kaelys_portrait"
                ),
                new CollectionItemData(
                    4, "GAVRON", CollectionCategory.Character,
                    CollectionRarity.Mythic, 0, 80,
                    "Textures/Characters/Roster/Gameplay/gavron_gameplay",
                    portraitResourcePath: "Textures/Characters/Roster/Portraits/gavron_portrait"
                ),
                new CollectionItemData(
                    5, "ANTHOR", CollectionCategory.Character,
                    CollectionRarity.Ancestral, 0, 100,
                    "Textures/Characters/Roster/Gameplay/anthor_gameplay",
                    portraitResourcePath: "Textures/Characters/Roster/Portraits/anthor_portrait"
                ),
                new CollectionItemData(
                    6, "STICKMAN", CollectionCategory.Character,
                    CollectionRarity.Common, 0, 1,
                    "Textures/Characters/Roster/Gameplay/Stickman/stickman_pose_0",
                    portraitResourcePath: "Textures/Characters/Roster/Portraits/character_stickman_icon_v2",
                    profileAvatarResourcePath: "Textures/Characters/Roster/Portraits/avatar_stickman_v2",
                    description: "Un archer minimaliste, simple en apparence mais toujours prêt à viser juste."
                )
            };

        catalog[
            CollectionCategory.Bow
        ] =
            new List<CollectionItemData>
            {
                new CollectionItemData(
                    0,
                    "ARC DE BASE",
                    CollectionCategory.Bow,
                    CollectionRarity.Common,
                    0,
                    1,
                    "Textures/Equipment/Icons/icon_bow_common"
                ),
                new CollectionItemData(
                    1,
                    "ARC ROYALE",
                    CollectionCategory.Bow,
                    CollectionRarity.Rare,
                    350,
                    10,
                    "Textures/Equipment/Icons/icon_bow_epic"
                ),
                new CollectionItemData(
                    2,
                    "ARC DU PHÉNIX",
                    CollectionCategory.Bow,
                    CollectionRarity.Mythic,
                    750,
                    80,
                    "Textures/Equipment/Icons/icon_bow_mythic",
                    gameplayHorizontalOffsetPixels: 70f,
                    requiresCurrentRank: true
                ),
                new CollectionItemData(
                    3,
                    "ARC DU DRAGON",
                    CollectionCategory.Bow,
                    CollectionRarity.Legendary,
                    1500,
                    50,
                    "Textures/Equipment/Icons/icon_bow_legendary"
                )
            };

        catalog[
            CollectionCategory.Arrow
        ] =
            new List<CollectionItemData>
            {
                new CollectionItemData(
                    0,
                    "FLÈCHE DE BASE",
                    CollectionCategory.Arrow,
                    CollectionRarity.Common,
                    0,
                    1,
                    "Textures/Gameplay/Arrows/arrow_0",
                    description: "Un flèche simple et fiable, sans effet particulier."
                ),
                new CollectionItemData(
                    1,
                    "FLÈCHE DU PHÉNIX",
                    CollectionCategory.Arrow,
                    CollectionRarity.Mythic,
                    250,
                    80,
                    "Textures/Gameplay/Arrows/arrow_1",
                    description: "Un flèche mythique enveloppé des flammes renaissantes du phénix."
                ),
                new CollectionItemData(
                    2,
                    "FLÈCHE ROYAL",
                    CollectionCategory.Arrow,
                    CollectionRarity.Epic,
                    500,
                    40,
                    "Textures/Gameplay/Arrows/arrow_2",
                    description: "Un flèche noble dont chaque impact porte la marque de la couronne."
                ),
                new CollectionItemData(
                    3,
                    "FLÈCHE DE CHASSE",
                    CollectionCategory.Arrow,
                    CollectionRarity.Rare,
                    900,
                    20,
                    "Textures/Gameplay/Arrows/arrow_3",
                    description: "Un flèche discret conçu pour les tireurs précis."
                ),
                new CollectionItemData(
                    4,
                    "FLÈCHE ÉCAILLE DE DRAGON",
                    CollectionCategory.Arrow,
                    CollectionRarity.Legendary,
                    0,
                    60,
                    "Textures/Gameplay/Arrows/arrow_5",
                    description: "Un projectile forgé dans une matière draconique légendaire."
                ),
                new CollectionItemData(
                    5,
                    "FLÈCHE DIVIN",
                    CollectionCategory.Arrow,
                    CollectionRarity.Ancestral,
                    0,
                    100,
                    "Textures/Gameplay/Arrows/arrow_6",
                    description: "Un flèche ancestral chargé d’une puissance céleste."
                )
            };

        catalog[
            CollectionCategory.Effect
        ] =
            new List<CollectionItemData>
            {
                new CollectionItemData(
                    0,
                    "STANDARD",
                    CollectionCategory.Effect,
                    CollectionRarity.Common,
                    0,
                    1,
                    "Textures/Gameplay/Effects/effect_spark"
                ),
                new CollectionItemData(
                    1,
                    "FLAMME RENAISSANTE",
                    CollectionCategory.Effect,
                    CollectionRarity.Mythic,
                    450,
                    25,
                    "Textures/Gameplay/Effects/effect_fire"
                ),
                new CollectionItemData(
                    2,
                    "PRÉCISION ROYALE",
                    CollectionCategory.Effect,
                    CollectionRarity.Epic,
                    700,
                    40,
                    "Textures/Gameplay/Effects/effect_spark"
                ),
                new CollectionItemData(
                    3,
                    "INSTINCT DU CHASSEUR",
                    CollectionCategory.Effect,
                    CollectionRarity.Rare,
                    1000,
                    60,
                    "Textures/Gameplay/Effects/effect_poison"
                ),
                new CollectionItemData(
                    4, "IMPACT DRACONIQUE", CollectionCategory.Effect,
                    CollectionRarity.Legendary, 0, 60,
                    "Textures/Gameplay/Effects/effect_fire"
                ),
                new CollectionItemData(
                    5, "BÉNÉDICTION DIVINE", CollectionCategory.Effect,
                    CollectionRarity.Ancestral, 0, 100,
                    "Textures/Gameplay/Effects/effect_spark"
                )
            };

        catalog[CollectionCategory.Target] =
            new List<CollectionItemData>
            {
                new CollectionItemData(0, "POMME", CollectionCategory.Target, CollectionRarity.Common, 0, 1, "Textures/Gameplay/Fruits/fruit_00_apple_red"),
                new CollectionItemData(1, "RAISIN", CollectionCategory.Target, CollectionRarity.Rare, 0, 1, "Textures/Gameplay/Fruits/fruit_01_grapes_purple"),
                new CollectionItemData(2, "ANANAS", CollectionCategory.Target, CollectionRarity.Epic, 0, 1, "Textures/Gameplay/Fruits/fruit_02_pineapple"),
                new CollectionItemData(3, "BANANE", CollectionCategory.Target, CollectionRarity.Common, 0, 1, "Textures/Gameplay/Fruits/fruit_04_banana"),
                new CollectionItemData(4, "PASTÈQUE", CollectionCategory.Target, CollectionRarity.Epic, 0, 1, "Textures/Gameplay/Fruits/fruit_05_watermelon_red"),
                new CollectionItemData(6, "CITRON", CollectionCategory.Target, CollectionRarity.Common, 0, 1, "Textures/Gameplay/Fruits/fruit_09_lemon"),
                new CollectionItemData(7, "ORANGE", CollectionCategory.Target, CollectionRarity.Common, 0, 1, "Textures/Gameplay/Fruits/fruit_10_orange"),
                new CollectionItemData(8, "POIRE", CollectionCategory.Target, CollectionRarity.Common, 0, 1, "Textures/Gameplay/Fruits/fruit_11_pear_green"),
                new CollectionItemData(9, "FRAISE", CollectionCategory.Target, CollectionRarity.Rare, 0, 1, "Textures/Gameplay/Fruits/fruit_17_strawberry"),
                new CollectionItemData(18, "FRAMBOISE", CollectionCategory.Target, CollectionRarity.Rare, 0, 1, "Textures/Gameplay/Fruits/fruit_23_raspberry"),
                new CollectionItemData(19, "CERISE", CollectionCategory.Target, CollectionRarity.Rare, 0, 1, "Textures/Gameplay/Fruits/fruit_03_cherries"),
                new CollectionItemData(20, "MELON", CollectionCategory.Target, CollectionRarity.Epic, 0, 1, "Textures/Gameplay/Fruits/fruit_26_melon_slice"),
                new CollectionItemData(21, "LITCHI", CollectionCategory.Target, CollectionRarity.Legendary, 0, 1, "Textures/Gameplay/Fruits/fruit_24_lychee"),
                new CollectionItemData(22, "MANGUE", CollectionCategory.Target, CollectionRarity.Legendary, 0, 1, "Textures/Gameplay/Fruits/fruit_28_mango"),
                new CollectionItemData(23, "FRUIT DU DRAGON", CollectionCategory.Target, CollectionRarity.Mythic, 0, 1, "Textures/Gameplay/Fruits/fruit_20_dragonfruit"),
                new CollectionItemData(24, "PAPAYE", CollectionCategory.Target, CollectionRarity.Mythic, 0, 1, "Textures/Gameplay/Fruits/fruit_29_papaya"),
                new CollectionItemData(25, "GOYAVE", CollectionCategory.Target, CollectionRarity.Legendary, 0, 1, "Textures/Gameplay/Fruits/fruit_30_guava"),
                new CollectionItemData(10, "TOMATE", CollectionCategory.Target, CollectionRarity.Common, 0, 1, "Textures/Gameplay/Vegetables/vegetable_00_tomato", TargetType.Vegetable),
                new CollectionItemData(11, "CAROTTE", CollectionCategory.Target, CollectionRarity.Rare, 0, 1, "Textures/Gameplay/Vegetables/vegetable_01_carrot", TargetType.Vegetable),
                new CollectionItemData(12, "POIVRON", CollectionCategory.Target, CollectionRarity.Rare, 0, 1, "Textures/Gameplay/Vegetables/vegetable_02_pepper", TargetType.Vegetable),
                new CollectionItemData(13, "CONCOMBRE", CollectionCategory.Target, CollectionRarity.Rare, 0, 1, "Textures/Gameplay/Vegetables/vegetable_03_cucumber", TargetType.Vegetable),
                new CollectionItemData(14, "AUBERGINE", CollectionCategory.Target, CollectionRarity.Epic, 0, 1, "Textures/Gameplay/Vegetables/vegetable_04_eggplant", TargetType.Vegetable),
                new CollectionItemData(15, "OIGNON", CollectionCategory.Target, CollectionRarity.Epic, 0, 1, "Textures/Gameplay/Vegetables/vegetable_05_onion", TargetType.Vegetable),
                new CollectionItemData(16, "MAÏS", CollectionCategory.Target, CollectionRarity.Epic, 0, 1, "Textures/Gameplay/Vegetables/vegetable_06_corn", TargetType.Vegetable),
                new CollectionItemData(17, "BROCOLI", CollectionCategory.Target, CollectionRarity.Legendary, 0, 1, "Textures/Gameplay/Vegetables/vegetable_07_broccoli", TargetType.Vegetable)
            };
    }
}
