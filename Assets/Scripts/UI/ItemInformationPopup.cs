using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Single persistent information and equip popup shared by armory categories.</summary>
public sealed class ItemInformationPopup : MonoBehaviour
{
    public bool IsVisible { get { return root != null && root.activeSelf; } }

    private GameObject root;
    private RawImage icon;
    private Text itemName;
    private Text description;
    private Text rarity;
    private Text state;
    private Text unlockCondition;
    private Text equipLabel;
    private Button equipButton;
    private Text upgradeLabel;
    private Button upgradeButton;
    private GameObject arrowCostPanel;
    private Text fragmentCostText;
    private Text goldCostText;
    private Text maximumLevelText;
    private Button closeButton;
    private Button returnButton;
    private CollectionCategory category;
    private int itemId;
    private Action refreshMenu;
    private bool customizationMode;
    private bool evolvingMode;
    private string evolvingFamilyId;
    private string evolvingTierId;
    private int skinIndex;
    private string selectedArrowId;
    private bool awaitingConfirmation;
    private bool transactionBusy;
    private bool effectMode;
    private string selectedEffectId;
    private Button previousButton;
    private Button nextButton;
    private int observedCoins = int.MinValue;
    private int observedFragments = int.MinValue;
    private int observedLevel = int.MinValue;
    private List<EquipmentSkinDefinition> displayedSkins =
        new List<EquipmentSkinDefinition>();

    public void Initialize(Transform parent, Action refresh)
    {
        refreshMenu = refresh;
        Build(parent);
    }

    private void Update()
    {
        if (!IsVisible ||
            (category != CollectionCategory.Arrow &&
             category != CollectionCategory.Bow) ||
            (!customizationMode && !evolvingMode))
            return;

        SaveData save = CurrentSave();
        string equipmentId = evolvingMode ? evolvingTierId :
            category == CollectionCategory.Arrow ? selectedArrowId :
            skinIndex >= 0 && skinIndex < displayedSkins.Count
                ? displayedSkins[skinIndex].Id : null;
        if (save == null || string.IsNullOrEmpty(equipmentId))
            return;

        int coins = save.coins;
        int fragments = EquipmentFragmentInventory.GetFragments(
            save, equipmentId);
        int level = EquipmentUpgradeSystem.GetLevel(save, equipmentId);
        if (coins == observedCoins && fragments == observedFragments &&
            level == observedLevel)
            return;

        if (evolvingMode)
            RefreshEvolvingTier();
        else
            RefreshCustomization();
    }

    public void Show(CollectionCategory selectedCategory, int selectedItemId, Button source)
    {
        if (root == null || CollectionManager.Instance == null)
            return;

        CollectionItemData item = CollectionManager.Instance.GetItem(selectedCategory, selectedItemId);
        if (item == null)
            return;

        customizationMode = false;
        evolvingMode = false;
        effectMode = false;
        SetArrowCostsVisible(false);
        equipButton.onClick.RemoveAllListeners();
        equipButton.onClick.AddListener(Equip);
        if (selectedCategory == CollectionCategory.Character)
            upgradeButton.gameObject.SetActive(false);
        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        category = selectedCategory;
        itemId = selectedItemId;
        returnButton = source;
        bool unlocked = CollectionManager.Instance.IsUnlocked(category, itemId);
        bool equipped = CollectionManager.Instance.IsEquipped(category, itemId);

        itemName.text = item.Name;
        icon.texture = CollectionManager.Instance.LoadPreview(category, itemId);
        description.text = GetItemDescription(item);
        rarity.text = "★ " + CollectionManager.GetRarityLabel(item.Rarity);
        rarity.color = CollectionManager.GetRarityColor(item.Rarity);
        state.text = equipped ? "ÉQUIPÉ" : unlocked ? "ÉQUIPER" : "VERROUILLÉ";
        unlockCondition.text = item.RequiredRank > 0
            ? "Rang " + item.RequiredRank
            : string.Empty;
        equipLabel.text = state.text;
        equipButton.interactable = unlocked && !equipped;

        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Select(equipButton.interactable ? equipButton : closeButton);
    }

    private static string GetItemDescription(CollectionItemData item)
    {
        string baseDescription = item.Description ?? string.Empty;
        if (item.Category == CollectionCategory.Bow)
            return baseDescription + "\n\n" +
                FormatEquipmentBonuses(
                    item.Category,
                    item.ExperiencePercentBonus,
                    item.GoldPercentBonus);
        if (item.Category == CollectionCategory.Arrow)
            return string.Empty;
        return baseDescription;
    }

    private static string GetSkinBonuses(
        CollectionCategory selectedCategory,
        CollectionRarity selectedRarity)
    {
        if (selectedCategory == CollectionCategory.Bow)
            return FormatEquipmentBonuses(
                selectedCategory,
                0f,
                0f);

        if (selectedCategory == CollectionCategory.Arrow)
            return string.Empty;

        return string.Empty;
    }

    private static string FormatEquipmentBonuses(
        CollectionCategory selectedCategory,
        float experienceBonus,
        float goldBonus)
    {
        if (selectedCategory == CollectionCategory.Bow)
            return "Bonus de score : +0 %\nBonus de pièces : +0 %";

        if (selectedCategory == CollectionCategory.Arrow)
            return "EXP : +" +
                Mathf.RoundToInt(experienceBonus * 100f) +
                " %\nPièces : +" +
                Mathf.RoundToInt(goldBonus * 100f) + " %";

        return string.Empty;
    }

    public void ShowFamily(CollectionCategory selectedCategory, Button source)
    {
        ShowSkin(selectedCategory, null, source);
    }

    public void ShowSkin(
        CollectionCategory selectedCategory, string skinId, Button source)
    {
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(selectedCategory);
        if (root == null || family == null) return;
        category = selectedCategory;
        returnButton = source;
        customizationMode = true;
        evolvingMode = false;
        effectMode = false;
        awaitingConfirmation = false;
        SetCloseLabel("FERMER");
        displayedSkins = EquipmentCustomization.GetSortedSkins(category);
        if (displayedSkins.Count == 0)
            return;
        string selected = EquipmentCustomization.GetSelectedSkinId(CurrentSave(), category);
        skinIndex = 0;
        for (int i = 0; i < displayedSkins.Count; i++)
            if (displayedSkins[i].Id ==
                (string.IsNullOrEmpty(skinId) ? selected : skinId))
                skinIndex = i;
        selectedArrowId = category == CollectionCategory.Arrow
            ? displayedSkins[skinIndex].Id : null;
        BindSkinCallbacks(displayedSkins[skinIndex].Id);
#if DEVELOPMENT_BUILD
        LogIceArrowState("POPUP_OPEN");
#endif
        bool singleArrow = category == CollectionCategory.Arrow;
        previousButton.gameObject.SetActive(!singleArrow);
        nextButton.gameObject.SetActive(!singleArrow);
        upgradeButton.gameObject.SetActive(category == CollectionCategory.Bow);
        RefreshCustomization();
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Select(equipButton);
    }

    public void ShowEvolvingTier(string familyId, string tierId, Button source)
    {
        EvolvingEquipmentFamily family = EvolvingEquipmentFamilies.Get(familyId);
        EvolvingEquipmentTier tier = FindEvolvingTier(family, tierId);
        if (root == null || family == null || tier == null) return;
        category = family.Kind == EquipmentFamilyKind.Weapon
            ? CollectionCategory.Bow : CollectionCategory.Arrow;
        returnButton = source;
        customizationMode = false;
        evolvingMode = true;
        effectMode = false;
        equipButton.onClick.RemoveAllListeners();
        equipButton.onClick.AddListener(Equip);
        upgradeButton.onClick.RemoveAllListeners();
        upgradeButton.onClick.AddListener(UpgradeArrow);
        evolvingFamilyId = familyId;
        evolvingTierId = tierId;
        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        upgradeButton.gameObject.SetActive(true);
        RefreshEvolvingTier();
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Select(equipButton.interactable ? equipButton : closeButton);
    }

    public void ShowEffect(string effectId, Button source)
    {
        ProjectileEffectSelectionData effect =
            ProjectileEffectSelection.Get(effectId);
        SaveData save = CurrentSave();
        if (root == null || effect == null || save == null)
            return;

        category = CollectionCategory.Effect;
        selectedEffectId = effect.effectId;
        returnButton = source;
        customizationMode = false;
        evolvingMode = false;
        effectMode = true;
        SetArrowCostsVisible(false);
        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        upgradeButton.gameObject.SetActive(false);
        equipButton.onClick.RemoveAllListeners();
        string capturedEffectId = selectedEffectId;
        equipButton.onClick.AddListener(() =>
        {
            ActOnEffect(capturedEffectId);
        });

        bool equipped = save.equippedEffectId == effect.effectId;
        bool unlocked = ProjectileEffectSelection.IsUnlocked(
            save, effect.effectId);
        itemName.text = effect.displayName;
        icon.texture = Resources.Load<Texture2D>(effect.icon);
        string requirements = "Rang requis : " + effect.requiredRank +
            "\nFragments d'effet : " + save.effectFragments + " / " +
            effect.unlockFragmentCost;
        description.text = requirements +
            (string.IsNullOrEmpty(effect.description) ? "" : "\n" + effect.description);
        rarity.text = "★ " +
            CollectionManager.GetRarityLabel(effect.rarity);
        rarity.color = CollectionManager.GetRarityColor(effect.rarity);
        state.text = equipped ? "ÉQUIPÉ" :
            unlocked ? "ÉQUIPER" : "VERROUILLÉ";
        bool rankEnough = Mathf.Max(1, save.playerRank) >= effect.requiredRank;
        bool fragmentsEnough =
            save.effectFragments >= effect.unlockFragmentCost;
        unlockCondition.text = unlocked ? string.Empty :
            !rankEnough ? "Rang " + effect.requiredRank + " requis" :
            !fragmentsEnough ? "Fragments d'effet insuffisants" :
            string.Empty;
        equipLabel.text = equipped ? "ÉQUIPÉ" :
            unlocked ? "ÉQUIPER" : "DÉVERROUILLER";
        equipButton.interactable = !equipped &&
            (unlocked || (rankEnough && fragmentsEnough));
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Select(equipButton.interactable ? equipButton : closeButton);
    }

    public void Hide()
    {
        if (root == null || !root.activeSelf)
            return;
        root.SetActive(false);
        Select(returnButton);
    }

    public void EquipEffect(string effectId)
    {
        SaveData save = CurrentSave();
        if (!ProjectileEffectSelection.Equip(save, effectId))
            return;

        ShowEffect(effectId, returnButton);
        refreshMenu?.Invoke();
    }

    public void ActOnEffect(string effectId)
    {
        SaveData save = CurrentSave();
        if (save == null)
            return;
        if (ProjectileEffectSelection.IsUnlocked(save, effectId))
        {
            EquipEffect(effectId);
            return;
        }

        // Disable immediately to make repeated UI clicks harmless.
        equipButton.interactable = false;
        ProjectileEffectSelection.Unlock(save, effectId);
        ShowEffect(effectId, returnButton);
        refreshMenu?.Invoke();
    }

    private void Equip()
    {
        if (effectMode)
        {
            EquipEffect(selectedEffectId);
            return;
        }
        if (evolvingMode)
        {
            ActOnEvolvingTier();
            return;
        }
        if (customizationMode)
        {
            if (category == CollectionCategory.Arrow)
            {
                ActOnSkin();
                return;
            }
            ActOnSkin();
            return;
        }
        if (CollectionManager.Instance == null ||
            !CollectionManager.Instance.IsUnlocked(category, itemId) ||
            !CollectionManager.Instance.Equip(category, itemId))
            return;

        root.SetActive(false);
        refreshMenu?.Invoke();
        Select(returnButton);
    }

    private void EquipArrow()
    {
        SaveData save = CurrentSave();
        if (save == null || skinIndex < 0 ||
            skinIndex >= displayedSkins.Count) return;
        EquipmentSkinDefinition selectedArrow =
            EquipmentCustomization.GetSkin(
                CollectionCategory.Arrow, selectedArrowId);
        if (!EquipmentCustomization.Select(
                save, CollectionCategory.Arrow, selectedArrow.Id))
            return;
        RefreshCustomization();
        refreshMenu?.Invoke();
    }

    private void EquipSelectedArrow(string arrowId)
    {
        if (transactionBusy || arrowId != "arrow_ice_rare")
            return;
        SaveData save = CurrentSave();
        EquipmentSkinDefinition arrow = EquipmentCustomization.GetSkin(
            CollectionCategory.Arrow, arrowId);
        if (save == null || arrow == null)
            return;

        SkinActionState actionState = EquipmentCustomization.GetState(
            save, CollectionCategory.Arrow, arrow);
        if (actionState != SkinActionState.Available ||
            !EquipmentCustomization.Select(
                save, CollectionCategory.Arrow, arrowId))
            return;

        RefreshCustomization();
        refreshMenu?.Invoke();
    }

    private void UpgradeArrow()
    {
        if (evolvingMode)
        {
            UpgradeEvolvingTier();
            return;
        }
        if (!customizationMode || category != CollectionCategory.Arrow ||
            transactionBusy) return;
        SaveData save = CurrentSave();
        EquipmentSkinDefinition arrow =
            EquipmentCustomization.GetSkin(
                CollectionCategory.Arrow, selectedArrowId);
        if (save == null || arrow == null) return;
#if DEVELOPMENT_BUILD
        if (arrow.Id == "arrow_ice_rare")
            Debug.Log("[ICE_ARROW][UPGRADE_BUTTON_CALLBACK] SelectedId=" + arrow.Id);
#endif
        transactionBusy = true;
        EquipmentUpgradeSystem.TryUpgrade(
            save, CollectionCategory.Arrow, arrow);
        transactionBusy = false;
        RefreshCustomization();
        refreshMenu?.Invoke();
    }

    private void UpgradeSkin(string skinId)
    {
        if (!customizationMode || transactionBusy)
            return;
        SaveData save = CurrentSave();
        EquipmentSkinDefinition skin =
            EquipmentCustomization.GetSkin(category, skinId);
        if (save == null || skin == null)
            return;
        transactionBusy = true;
        EquipmentUpgradeSystem.TryUpgrade(save, category, skin);
        transactionBusy = false;
        RefreshCustomization();
        refreshMenu?.Invoke();
    }

    private void ActOnEvolvingTier()
    {
        SaveData save = CurrentSave();
        EvolvingEquipmentFamily family =
            EvolvingEquipmentFamilies.Get(evolvingFamilyId);
        EvolvingEquipmentTier tier = FindEvolvingTier(family, evolvingTierId);
        if (save == null || family == null || tier == null) return;
        if (!EquipmentRankAccess.CanUseEquipment(save, tier)) return;
        List<string> owned = family.Kind == EquipmentFamilyKind.Weapon
            ? save.unlockedBowIds : save.unlockedArrowIds;
        if (!owned.Contains(tier.Id))
            owned.Add(tier.Id);
        if (family.Kind == EquipmentFamilyKind.Weapon)
            EquipmentCustomization.EquipBow(save, tier.Id);
        else
        {
            EvolvingEquipmentFamilies.EquipTier(save, tier.Id);
            Persist(save);
        }
        RefreshEvolvingTier();
        refreshMenu?.Invoke();
    }

    private void UpgradeEvolvingTier()
    {
        if (transactionBusy) return;
        SaveData save = CurrentSave();
        EvolvingEquipmentFamily family =
            EvolvingEquipmentFamilies.Get(evolvingFamilyId);
        EvolvingEquipmentTier tier = FindEvolvingTier(family, evolvingTierId);
        if (save == null || family == null || tier == null) return;
        EquipmentSkinDefinition skin = EvolvingSkin(family, tier);
        transactionBusy = true;
        EquipmentUpgradeSystem.TryUpgrade(save, category, skin);
        transactionBusy = false;
        RefreshEvolvingTier();
        refreshMenu?.Invoke();
    }

    private void RefreshEvolvingTier()
    {
        SaveData save = CurrentSave();
        EvolvingEquipmentFamily family =
            EvolvingEquipmentFamilies.Get(evolvingFamilyId);
        EvolvingEquipmentTier tier = FindEvolvingTier(family, evolvingTierId);
        if (save == null || family == null || tier == null) return;
        EvolvingEquipmentFamilies.Sanitize(save);
        List<string> owned = family.Kind == EquipmentFamilyKind.Weapon
            ? save.unlockedBowIds : save.unlockedArrowIds;
        bool unlocked = owned.Contains(tier.Id);
        bool rankUnlocked = EquipmentRankAccess.CanUseEquipment(save, tier);
        bool equipped = rankUnlocked && unlocked &&
            save.selectedWeaponId == EvolvingEquipmentFamilies.BowFamilyId &&
            (family.Kind == EquipmentFamilyKind.Weapon
                ? save.equippedBowId == tier.Id
                : save.selectedProjectileId == EvolvingEquipmentFamilies.ArrowFamilyId &&
                  save.selectedArrowId == tier.Id);
        EquipmentSkinDefinition skin = EvolvingSkin(family, tier);
        SetUpgradeCostsRect(false);
        int level = EquipmentUpgradeSystem.GetLevel(save, tier.Id);
        int fragments = EquipmentFragmentInventory.GetFragments(save, tier.Id);
        bool maximum = level >= EquipmentUpgradeSystem.MaximumLevel;
        UpgradeCost cost = maximum ? default(UpgradeCost) :
            EquipmentUpgradeSystem.GetCostForTargetLevel(level + 1);
        itemName.text = tier.DisplayName;
        icon.texture = Resources.Load<Texture2D>(tier.IconResourcePath);
        rarity.text = "★ " + CollectionManager.GetRarityLabel(tier.Rarity);
        rarity.color = CollectionManager.GetRarityColor(tier.Rarity);
        description.text = category == CollectionCategory.Arrow
            ? string.Empty
            : FormatUpgradeBonuses(
                category, tier.Rarity, level,
                Mathf.Min(EquipmentUpgradeSystem.MaximumLevel, level + 1));
        UpdateArrowCosts(
            ShouldShowArrowUpgradeCosts(
                category == CollectionCategory.Arrow ||
                category == CollectionCategory.Bow, unlocked),
            category == CollectionCategory.Bow,
            maximum,
            fragments, cost.fragmentCost, save.coins, cost.goldCost);
        observedLevel = level;
        state.text = category == CollectionCategory.Arrow
            ? (equipped ? "ÉQUIPÉ" : unlocked ? "ÉQUIPER" : "VERROUILLÉ")
            : "NIVEAU " + level + " / " + EquipmentUpgradeSystem.MaximumLevel;
        unlockCondition.text = !rankUnlocked
            ? "Débloqué au rang " +
                EquipmentRankAccess.GetRequiredRank(tier.Rarity)
            : unlocked
            ? maximum ? "Niveau maximum" : "Objet débloqué"
            : "Objet verrouillé";
        equipLabel.text = equipped ? "ÉQUIPÉ" :
            rankUnlocked ? unlocked ? "ÉQUIPER" : "DÉBLOQUER" : "VERROUILLÉ";
        equipButton.interactable = rankUnlocked && !equipped;
        upgradeButton.gameObject.SetActive(category != CollectionCategory.Arrow);
        upgradeLabel.text = maximum ? "NIVEAU MAXIMUM" : "AMÉLIORER";
        upgradeButton.interactable = unlocked && !maximum &&
            EquipmentUpgradeSystem.CanUpgrade(save, category, skin);
    }

    private static string FormatArrowEffect(string arrowId)
    {
        ProjectileEffectDefinition effect =
            EquipmentCustomization.GetProjectileEffect(arrowId);
        if (effect == null || string.IsNullOrWhiteSpace(effect.DisplayName))
            return "Effet : Aucun effet spécial";
        return "Effet : " + effect.DisplayName + "\n" +
            (string.IsNullOrWhiteSpace(effect.Description)
                ? "Aucun effet spécial." : effect.Description);
    }

    private static EquipmentSkinDefinition EvolvingSkin(
        EvolvingEquipmentFamily family, EvolvingEquipmentTier tier)
    {
        return new EquipmentSkinDefinition {
            Id = tier.Id, DisplayName = tier.DisplayName,
            FragmentEquipmentId = tier.Id, Rarity = tier.Rarity,
            FamilyKind = family.Kind
        };
    }

    private static EvolvingEquipmentTier FindEvolvingTier(
        EvolvingEquipmentFamily family, string tierId)
    {
        if (family == null) return null;
        for (int i = 0; i < family.Tiers.Count; i++)
            if (family.Tiers[i].Id == tierId) return family.Tiers[i];
        return null;
    }

    private static void Persist(SaveData save)
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.GetSharedSave() == save)
            GameManager.Instance.SaveGame();
        else
            SaveSystem.Save(save);
    }

    private void ChangeSkin(int direction)
    {
        displayedSkins = EquipmentCustomization.GetSortedSkins(category);
        if (displayedSkins.Count == 0) return;
        skinIndex = (skinIndex + direction + displayedSkins.Count) % displayedSkins.Count;
        if (category == CollectionCategory.Arrow)
            selectedArrowId = displayedSkins[skinIndex].Id;
        BindSkinCallbacks(displayedSkins[skinIndex].Id);
        awaitingConfirmation = false;
        SetCloseLabel("FERMER");
        RefreshCustomization();
    }

    private void ActOnSkin()
    {
        if (displayedSkins == null || displayedSkins.Count == 0)
            return;
        EquipmentSkinDefinition selected = category == CollectionCategory.Arrow
            ? EquipmentCustomization.GetSkin(category, selectedArrowId)
            : displayedSkins[Mathf.Clamp(skinIndex, 0, displayedSkins.Count - 1)];
        if (selected != null)
            ActOnSkin(selected.Id);
    }

    private void ActOnSkin(string skinId)
    {
        if (transactionBusy) return;
        SaveData save = CurrentSave();
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(category);
        if (save == null || family == null || displayedSkins.Count == 0) return;
        EquipmentSkinDefinition skin =
            EquipmentCustomization.GetSkin(category, skinId);
        if (skin == null) return;
#if DEVELOPMENT_BUILD
        if (skin.Id == "arrow_ice_rare")
            Debug.Log("[ICE_ARROW][UNLOCK_BUTTON_CALLBACK] SelectedId=" + skin.Id +
                " AwaitingConfirmation=" + awaitingConfirmation);
#endif
        SkinActionState actionState = EquipmentCustomization.GetState(save, category, skin);
        if (actionState == SkinActionState.Available)
            EquipmentCustomization.Select(save, category, skin.Id);
        else if (actionState == SkinActionState.Unlockable)
        {
            transactionBusy = true;
            equipButton.interactable = false;
            EquipmentCustomization.TryUnlock(save, category, skin.Id);
            transactionBusy = false;
            awaitingConfirmation = false;
            SetCloseLabel("FERMER");
        }
        RefreshCustomization();
        refreshMenu?.Invoke();
    }

    private void BindSkinCallbacks(string skinId)
    {
        string stableSkinId = skinId;
        equipButton.onClick.RemoveAllListeners();
        upgradeButton.onClick.RemoveAllListeners();
        equipButton.onClick.AddListener(() => ActOnSkin(stableSkinId));
        upgradeButton.onClick.AddListener(() => UpgradeSkin(stableSkinId));
    }

    private void RefreshCustomization()
    {
        SaveData save = CurrentSave();
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(category);
        if (save == null || family == null) return;
        displayedSkins = EquipmentCustomization.GetSortedSkins(category);
        if (displayedSkins.Count == 0) return;
        if (category == CollectionCategory.Arrow)
        {
            skinIndex = displayedSkins.FindIndex(s => s.Id == selectedArrowId);
            if (skinIndex < 0)
            {
                selectedArrowId = EquipmentCustomization.GetSelectedSkinId(
                    save, category);
                skinIndex = displayedSkins.FindIndex(
                    s => s.Id == selectedArrowId);
            }
        }
        skinIndex=Mathf.Clamp(skinIndex,0,displayedSkins.Count-1);
        EquipmentSkinDefinition skin = category == CollectionCategory.Arrow
            ? EquipmentCustomization.GetSkin(category, selectedArrowId)
            : displayedSkins[skinIndex];
        if (skin == null) return;
        SetUpgradeCostsRect(category == CollectionCategory.Bow);
        EquipmentSkinDefinition visualSkin = skin;
        SkinActionState actionState = EquipmentCustomization.GetState(save, category, skin);
        itemName.text = family.DisplayName + " - " + visualSkin.DisplayName;
        icon.texture = Resources.Load<Texture2D>(visualSkin.ResourcePath);
        rarity.text = "★ " + CollectionManager.GetRarityLabel(visualSkin.Rarity);
        rarity.color = CollectionManager.GetRarityColor(visualSkin.Rarity);
        int fragments = EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId);
        bool unlocked = actionState == SkinActionState.Selected ||
            actionState == SkinActionState.Available;
        if (category == CollectionCategory.Arrow)
        {
            int arrowRequiredFragments =
                EquipmentUnlockService.GetFragmentCost(skin);
            string arrowUnlockDetails =
                "Rang requis : " + skin.RequiredRank + "\n" +
                FormatArrowFragmentCost(fragments, arrowRequiredFragments);
            description.text = !string.IsNullOrWhiteSpace(skin.Description)
                ? arrowUnlockDetails + "\n\n" + skin.Description
                : unlocked ? string.Empty : arrowUnlockDetails;
            SetArrowCostsVisible(false);
            observedCoins = save.coins;
            observedFragments = fragments;
            observedLevel = EquipmentUpgradeSystem.MinimumLevel;
            state.text = actionState == SkinActionState.Selected
                ? "ÉQUIPÉ" : unlocked ? "ÉQUIPER" : "VERROUILLÉ";
            unlockCondition.text = actionState == SkinActionState.RankInsufficient
                ? "Rang " + skin.RequiredRank + " requis"
                : actionState == SkinActionState.FragmentsInsufficient
                    ? "Fragments de flèche insuffisants"
                    : string.Empty;
            equipLabel.text = actionState == SkinActionState.Selected
                ? "ÉQUIPÉ" : actionState == SkinActionState.Available
                    ? "ÉQUIPER" : "DÉBLOQUER";
            equipButton.interactable =
                actionState == SkinActionState.Available ||
                actionState == SkinActionState.Unlockable;
            upgradeButton.gameObject.SetActive(false);
            return;
        }
        int upgradeLevel = EquipmentUpgradeSystem.GetLevel(save, skin.Id);
        bool maximum = upgradeLevel >= EquipmentUpgradeSystem.MaximumLevel;
        UpgradeCost upgradeCost = maximum
            ? default(UpgradeCost)
            : EquipmentUpgradeSystem.GetCostForTargetLevel(upgradeLevel + 1);
        int requiredFragments = unlocked
            ? upgradeCost.fragmentCost : skin.RequiredFragments;
        int requiredGold = unlocked ? upgradeCost.goldCost :
            EquipmentUnlockService.GetCoinCost(category, skin);
        description.text = visualSkin.BonusType == EquipmentBonusType.None
            ? FormatUpgradeBonuses(
                category, visualSkin, upgradeLevel,
                Mathf.Min(EquipmentUpgradeSystem.MaximumLevel, upgradeLevel + 1))
            : FormatEquipmentSpecialBonus(visualSkin, upgradeLevel);
        if (!string.IsNullOrWhiteSpace(visualSkin.Description))
            description.text += "\n\n" + visualSkin.Description;
        if (category == CollectionCategory.Arrow)
            description.text += "\n\n" + FormatArrowEffect(skin.Id);
        if (category == CollectionCategory.Arrow &&
            ArrowEvolutionSystem.IsEvolutionProgression(skin.Id) && !maximum)
        {
            ArrowEvolutionTier currentTier = ArrowEvolutionSystem.GetTier(upgradeLevel);
            ArrowEvolutionTier nextTier = ArrowEvolutionSystem.GetTier(upgradeLevel + 1);
            if (currentTier.visualArrowId != nextTier.visualArrowId)
            {
                EquipmentSkinDefinition nextVisual =
                    ArrowEvolutionSystem.GetVisualSkin(skin.Id, upgradeLevel + 1);
                description.text += "\n\nProchaine amélioration :\nNiveau " +
                    (upgradeLevel + 1) + "\n" +
                    CollectionManager.GetRarityLabel(nextVisual.Rarity) + "\n" +
                    nextVisual.DisplayName;
            }
        }
        bool iceArrow = category == CollectionCategory.Arrow &&
            skin.Id == "arrow_ice_rare";
        if (!unlocked && !iceArrow)
            description.text += "\n\nRang requis : " + skin.RequiredRank;
        UpdateArrowCosts(
            category == CollectionCategory.Bow ||
                ShouldShowArrowUpgradeCosts(
                    category == CollectionCategory.Arrow, unlocked),
            category == CollectionCategory.Bow,
            maximum,
            fragments, requiredFragments, save.coins, requiredGold);
        observedLevel = upgradeLevel;
        state.text = "NIVEAU " + upgradeLevel + " / " +
            EquipmentUpgradeSystem.MaximumLevel;
        unlockCondition.text = actionState == SkinActionState.RankInsufficient
            ? "Débloqué au rang " + skin.RequiredRank
            : actionState == SkinActionState.FragmentsInsufficient
                ? "Il manque " + Mathf.Max(0,
                    EquipmentUnlockService.GetFragmentCost(skin) - fragments) +
                    " fragments"
                : actionState == SkinActionState.CoinsInsufficient
                    ? "Pièces insuffisantes"
                : actionState == SkinActionState.Unlockable
                    ? "Prêt à débloquer"
                    : maximum ? "Niveau maximum" : "Objet débloqué";
        equipLabel.text = actionState == SkinActionState.Selected
            ? "ÉQUIPÉ"
            : actionState == SkinActionState.Available
                ? "ÉQUIPER"
                : "DÉBLOQUER";
        equipButton.interactable =
            actionState == SkinActionState.Available ||
            (!iceArrow && actionState == SkinActionState.Unlockable);
        upgradeButton.gameObject.SetActive(
            category == CollectionCategory.Bow && unlocked);
        upgradeLabel.text = maximum ? "NIVEAU MAXIMUM" : "AMÉLIORER";
        upgradeButton.interactable = !maximum &&
            EquipmentUpgradeSystem.CanUpgrade(save, category, skin);
#if DEVELOPMENT_BUILD
        LogIceArrowState("REFRESH");
#endif
    }

#if DEVELOPMENT_BUILD
    private void LogIceArrowState(string context)
    {
        if (category != CollectionCategory.Arrow || displayedSkins == null ||
            skinIndex < 0 || skinIndex >= displayedSkins.Count ||
            displayedSkins[skinIndex].Id != "arrow_ice_rare")
            return;
        SaveData save = CurrentSave();
        EquipmentSkinDefinition skin = displayedSkins[skinIndex];
        if (save == null || skin == null) return;
        int level = EquipmentUpgradeSystem.GetLevel(save, skin.Id);
        bool maximum = level >= EquipmentUpgradeSystem.MaximumLevel;
        UpgradeCost upgradeCost = maximum ? default(UpgradeCost) :
            EquipmentUpgradeSystem.GetCostForTargetLevel(level + 1);
        bool unlocked = EquipmentCustomization.GetUnlockedSkinIds(save, category)
            .Contains(skin.Id);
        int requiredFragments = unlocked ? upgradeCost.fragmentCost :
            EquipmentUnlockService.GetFragmentCost(skin);
        int requiredCoins = unlocked ? upgradeCost.goldCost :
            EquipmentUnlockService.GetCoinCost(category, skin);
        Debug.Log("[ICE_ARROW][" + context + "] SelectedId=" + skin.Id +
            " DefinitionId=" + skin.Id + " EquipmentType=" + skin.FamilyKind +
            " Rarity=" + skin.Rarity + " Unlocked=" + unlocked +
            " CurrentRank=" + save.playerRank + " RequiredRank=" + skin.RequiredRank +
            " OwnedFragments=" + EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId) +
            " RequiredFragments=" + requiredFragments + " OwnedCoins=" + save.coins +
            " RequiredCoins=" + requiredCoins + " CurrentLevel=" + level +
            " MaxLevel=" + EquipmentUpgradeSystem.MaximumLevel +
            " CanUnlock=" + EquipmentUnlockService.CanUnlock(save, category, skin) +
            " CanUpgrade=" + EquipmentUpgradeSystem.CanUpgrade(save, category, skin) +
            " FragmentKey=" + skin.FragmentEquipmentId +
            " HunterFragments=" + EquipmentFragmentInventory.GetFragments(save, "arrow_rare") +
            " PersistentUnlockListeners=" + equipButton.onClick.GetPersistentEventCount() +
            " PersistentUpgradeListeners=" + upgradeButton.onClick.GetPersistentEventCount());
    }
#endif

    private static string FormatResourceSummary(
        int ownedFragments, int requiredFragments,
        int ownedCoins, int requiredCoins)
    {
        return "Fragments d'arc : " + FormatNumber(ownedFragments) + " / " +
            FormatNumber(requiredFragments) + "\nPièces d'or : " +
            FormatNumber(ownedCoins) + " / " + FormatNumber(requiredCoins);
    }

    private void UpdateArrowCosts(
        bool visible, bool isBow, bool maximum, int ownedFragments,
        int requiredFragments, int ownedCoins, int requiredCoins)
    {
        observedCoins = ownedCoins;
        observedFragments = ownedFragments;
        SetArrowCostsVisible(visible);
        if (!visible)
            return;

        maximumLevelText.gameObject.SetActive(maximum);
        fragmentCostText.gameObject.SetActive(!maximum);
        goldCostText.gameObject.SetActive(!maximum);
        if (maximum)
            return;

        fragmentCostText.text = isBow
            ? FormatBowFragmentCost(ownedFragments, requiredFragments)
            : FormatArrowFragmentCost(ownedFragments, requiredFragments);
        goldCostText.text = FormatArrowGoldCost(requiredCoins);
        fragmentCostText.color = ownedFragments >= requiredFragments
            ? FruitGardenUITheme.LeafGreen : FruitGardenUITheme.TomatoRed;
        goldCostText.color = ownedCoins >= requiredCoins
            ? FruitGardenUITheme.LeafGreen : FruitGardenUITheme.TomatoRed;
    }

    private static bool ShouldShowArrowUpgradeCosts(
        bool isArrow, bool unlocked)
    {
        return isArrow && unlocked;
    }

    private void SetArrowCostsVisible(bool visible)
    {
        if (arrowCostPanel != null)
            arrowCostPanel.SetActive(visible);
    }

    private void SetUpgradeCostsRect(bool abovePrimaryButton)
    {
        if (arrowCostPanel == null)
            return;
        SetRect(
            arrowCostPanel.GetComponent<RectTransform>(),
            abovePrimaryButton ? 0.087f : 0.362f,
            0.192f,
            abovePrimaryButton ? 0.363f : 0.638f,
            0.305f);
    }

    private static string FormatArrowFragmentCost(
        int ownedFragments, int requiredFragments)
    {
        return "Fragments de flèche : " + FormatNumber(ownedFragments) + " / " +
            FormatNumber(requiredFragments);
    }

    private static string FormatBowFragmentCost(
        int ownedFragments, int requiredFragments)
    {
        return "Fragments d'arc : " + FormatNumber(ownedFragments) + " / " +
            FormatNumber(requiredFragments);
    }

    private static string FormatArrowGoldCost(int requiredCoins)
    {
        return "Pièces d'or : " + FormatNumber(requiredCoins);
    }

    private static string FormatNumber(int value)
    {
        return value.ToString("N0", CultureInfo.GetCultureInfo("fr-FR"))
            .Replace('\u00A0', ' ').Replace('\u202F', ' ');
    }

    private static string FormatUpgradeBonuses(
        CollectionCategory selectedCategory, EquipmentSkinDefinition equipment,
        int currentLevel, int nextLevel)
    {
        if (equipment == null)
            return string.Empty;
        if (selectedCategory != CollectionCategory.Arrow)
            return FormatUpgradeBonuses(
                selectedCategory, equipment.Rarity, currentLevel, nextLevel);

        float shotPowerModifier = equipment.ShotPowerModifierPercent;
        int currentExperience = Mathf.RoundToInt((
            equipment.ExperienceBonus +
            EquipmentUpgradeSystem.GetArrowExperienceBonus(currentLevel)) * 100f);
        int nextExperience = Mathf.RoundToInt((
            equipment.ExperienceBonus +
            EquipmentUpgradeSystem.GetArrowExperienceBonus(nextLevel)) * 100f);
        int currentGold = Mathf.RoundToInt((
            equipment.GoldBonus +
            EquipmentUpgradeSystem.GetArrowGoldBonus(currentLevel)) * 100f);
        int nextGold = Mathf.RoundToInt((
            equipment.GoldBonus +
            EquipmentUpgradeSystem.GetArrowGoldBonus(nextLevel)) * 100f);
        return "Puissance de tir : " +
            (shotPowerModifier > 0f ? "+" : "") +
            shotPowerModifier.ToString("0") + " %\nBonus d'EXP : +" +
            currentExperience + " % -> +" + nextExperience +
            " %\nBonus de piÃ¨ces : +" + currentGold + " % -> +" +
            nextGold + " %";
    }

    private static string FormatEquipmentSpecialBonus(
        EquipmentSkinDefinition equipment, int currentLevel)
    {
        float current = EquipmentBonusProvider.GetBonusValue(
            equipment, currentLevel);
        string text = "Bonus actuel : +" + FormatPercent(current) +
            " % de chance de récompense bonus";
        if (currentLevel >= EquipmentUpgradeSystem.MaximumLevel)
            return text + "\nBonus maximal atteint : +" +
                FormatPercent(equipment.BonusValueAtLevel20) + " %";
        float next = EquipmentBonusProvider.GetBonusValue(
            equipment, currentLevel + 1);
        return text + "\nBonus au niveau suivant : +" +
            FormatPercent(next) + " %";
    }

    private static string FormatPercent(float value)
    {
        return value.ToString("0.##", CultureInfo.GetCultureInfo("fr-FR"));
    }

    private static string FormatUpgradeBonuses(
        CollectionCategory selectedCategory, CollectionRarity selectedRarity,
        int currentLevel, int nextLevel)
    {
        float shotPowerModifier = selectedCategory == CollectionCategory.Bow
            ? EquipmentShotPowerModifiers.GetBowPowerModifierPercent(
                (int)selectedRarity)
            : EquipmentShotPowerModifiers.GetArrowPowerModifierPercent(
                (int)selectedRarity);
        string shotPowerText = "Puissance de tir : " +
            (shotPowerModifier > 0f ? "+" : "") +
            shotPowerModifier.ToString("0") + " %";

        if (selectedCategory == CollectionCategory.Bow)
        {
            int currentScore = Mathf.RoundToInt(
                EquipmentUpgradeSystem.GetBowScoreBonus(currentLevel) * 100f);
            int nextScore = Mathf.RoundToInt(
                EquipmentUpgradeSystem.GetBowScoreBonus(nextLevel) * 100f);
            int currentGold = Mathf.RoundToInt(
                EquipmentUpgradeSystem.GetBowGoldBonus(currentLevel) * 100f);
            int nextGold = Mathf.RoundToInt(
                EquipmentUpgradeSystem.GetBowGoldBonus(nextLevel) * 100f);
            return shotPowerText + "\nBonus de score : +" +
                currentScore + " % -> +" + nextScore +
                " %\nBonus de pièces : +" + currentGold + " % -> +" + nextGold +
                " %";
        }

        ProjectileRarityBonuses baseBonuses =
            EquipmentRarityBonusTable.GetProjectileBonuses((int)selectedRarity);
        int currentExperience = Mathf.RoundToInt((baseBonuses.experienceBonus +
            EquipmentUpgradeSystem.GetArrowExperienceBonus(currentLevel)) * 100f);
        int nextExperience = Mathf.RoundToInt((baseBonuses.experienceBonus +
            EquipmentUpgradeSystem.GetArrowExperienceBonus(nextLevel)) * 100f);
        int currentGoldBonus = Mathf.RoundToInt((baseBonuses.goldBonus +
            EquipmentUpgradeSystem.GetArrowGoldBonus(currentLevel)) * 100f);
        int nextGoldBonus = Mathf.RoundToInt((baseBonuses.goldBonus +
            EquipmentUpgradeSystem.GetArrowGoldBonus(nextLevel)) * 100f);
        return shotPowerText + "\nBonus d'EXP : +" +
            currentExperience + " % -> +" +
            nextExperience + " %\nBonus de pièces : +" + currentGoldBonus +
            " % -> +" + nextGoldBonus + " %";
    }

    private static SaveData CurrentSave()
    {
        return GameManager.Instance != null ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
    }

    private void SetCloseLabel(string value)
    {
        if (closeButton == null)
            return;
        Text label = closeButton.GetComponentInChildren<Text>();
        if (label != null)
            label.text = value;
    }

    private void Build(Transform parent)
    {
        root = CreateImage("ItemInformationPopup", parent, null, new Color(0f, 0f, 0f, 0.55f));
        RectTransform overlay = root.GetComponent<RectTransform>();
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = Vector2.zero;
        overlay.offsetMax = Vector2.zero;

        GameObject panelObject = CreateImage("Window", root.transform, FruitGardenUITheme.GetPanelSprite(), new Color(0.20f, 0.09f, 0.025f, 0.99f));
        RectTransform panel = panelObject.GetComponent<RectTransform>();
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(1120f, 720f);
        Outline outline = panelObject.AddComponent<Outline>();
        outline.effectColor = FruitGardenUITheme.RipeGold;
        outline.effectDistance = new Vector2(5f, -5f);

        GameObject header = new GameObject("Header");
        header.transform.SetParent(panelObject.transform, false);
        SetRect(header.AddComponent<RectTransform>(), 0.07f, 0.83f, 0.93f, 0.95f);
        itemName = CreateText("Title", header.transform, 38, FruitGardenUITheme.RipeGold);
        StretchInset(itemName.rectTransform, 10f);

        GameObject content = new GameObject("Content");
        content.transform.SetParent(panelObject.transform, false);
        SetRect(content.AddComponent<RectTransform>(), 0.07f, 0.23f, 0.93f, 0.81f);

        GameObject iconFrame = CreateImage("Preview", content.transform, FruitGardenUITheme.GetPanelSprite(), new Color(0.16f, 0.075f, 0.025f, 1f));
        SetRect(iconFrame.GetComponent<RectTransform>(), 0.01f, 0.18f, 0.43f, 0.98f);
        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(iconFrame.transform, false);
        icon = iconObject.AddComponent<RawImage>();
        icon.raycastTarget = false;
        StretchInset(icon.rectTransform, 24f);

        arrowCostPanel = new GameObject("ArrowUpgradeCosts");
        arrowCostPanel.transform.SetParent(panelObject.transform, false);
        SetRect(
            arrowCostPanel.AddComponent<RectTransform>(),
            0.362f, 0.192f, 0.638f, 0.305f);
        fragmentCostText = CreateText(
            "FragmentCostValue", arrowCostPanel.transform, 24,
            FruitGardenUITheme.Cream);
        fragmentCostText.alignment = TextAnchor.MiddleLeft;
        fragmentCostText.resizeTextForBestFit = false;
        SetRect(fragmentCostText.rectTransform, 0.06f, 0.51f, 0.94f, 0.96f);
        goldCostText = CreateText(
            "GoldCostValue", arrowCostPanel.transform, 24,
            FruitGardenUITheme.Cream);
        goldCostText.alignment = TextAnchor.MiddleLeft;
        goldCostText.resizeTextForBestFit = false;
        SetRect(goldCostText.rectTransform, 0.06f, 0.04f, 0.94f, 0.49f);
        maximumLevelText = CreateText(
            "MaximumLevelValue", arrowCostPanel.transform, 25,
            FruitGardenUITheme.RipeGold);
        maximumLevelText.text = "NIVEAU MAXIMAL";
        maximumLevelText.resizeTextForBestFit = false;
        StretchInset(maximumLevelText.rectTransform, 12f);
        arrowCostPanel.SetActive(false);

        rarity = CreateText("Rarity", content.transform, 24, Color.white);
        SetRect(rarity.rectTransform, 0.49f, 0.78f, 0.99f, 0.98f);
        description = CreateText("Description", content.transform, 22, FruitGardenUITheme.Cream);
        description.alignment = TextAnchor.UpperLeft;
        description.horizontalOverflow = HorizontalWrapMode.Wrap;
        description.verticalOverflow = VerticalWrapMode.Truncate;
        description.resizeTextMinSize = 18;
        SetRect(description.rectTransform, 0.49f, 0.35f, 0.99f, 0.77f);
        state = CreateText("State", content.transform, 25, FruitGardenUITheme.Cream);
        SetRect(state.rectTransform, 0.49f, 0.19f, 0.99f, 0.34f);
        unlockCondition = CreateText("UnlockCondition", content.transform, 22, FruitGardenUITheme.Cream);
        unlockCondition.horizontalOverflow = HorizontalWrapMode.Wrap;
        unlockCondition.verticalOverflow = VerticalWrapMode.Truncate;
        unlockCondition.resizeTextMinSize = 18;
        SetRect(unlockCondition.rectTransform, 0.49f, 0.01f, 0.99f, 0.18f);

        GameObject footer = new GameObject("Footer");
        footer.transform.SetParent(panelObject.transform, false);
        SetRect(footer.AddComponent<RectTransform>(), 0.07f, 0.055f, 0.93f, 0.185f);
        equipButton = CreateButton("PrimaryButton", footer.transform, out equipLabel, Equip);
        SetRect(equipButton.GetComponent<RectTransform>(), 0.02f, 0f, 0.32f, 1f);
        upgradeButton = CreateButton(
            "UpgradeButton", footer.transform, out upgradeLabel, UpgradeArrow);
        upgradeLabel.text = "AMÉLIORER";
        SetRect(upgradeButton.GetComponent<RectTransform>(), 0.34f, 0f, 0.64f, 1f);
        upgradeButton.gameObject.SetActive(false);
        closeButton = CreateButton("SecondaryButton", footer.transform, out Text closeLabel, Hide);
        closeLabel.text = "FERMER";
        SetRect(closeButton.GetComponent<RectTransform>(), 0.67f, 0f, 0.98f, 1f);
        previousButton = CreateButton("PreviousSkin", content.transform, out Text previousLabel, () => ChangeSkin(-1));
        previousLabel.text = "PRÉCÉDENT";
        previousLabel.resizeTextForBestFit = false;
        previousLabel.fontSize = 20;
        SetRect(previousButton.GetComponent<RectTransform>(), 0.01f, 0.01f, 0.215f, 0.14f);
        StretchInset(previousLabel.rectTransform, 0f);
        nextButton = CreateButton("NextSkin", content.transform, out Text nextLabel, () => ChangeSkin(1));
        nextLabel.text = "SUIVANT";
        nextLabel.resizeTextForBestFit = false;
        nextLabel.fontSize = 20;
        SetRect(nextButton.GetComponent<RectTransform>(), 0.225f, 0.01f, 0.43f, 0.14f);
        StretchInset(nextLabel.rectTransform, 0f);
        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
        root.SetActive(false);
    }

    private static Button CreateButton(string name, Transform parent, out Text label, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreateImage(name, parent, FruitGardenUITheme.GetButtonSprite(), Color.white);
        Button button = go.AddComponent<Button>();
        button.onClick.AddListener(action);
        label = CreateText("Label", go.transform, 25, FruitGardenUITheme.Cream);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.supportRichText = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 20;
        label.resizeTextMaxSize = 25;
        StretchHorizontalInset(label.rectTransform, 18f);
        MainMenuButtonVisualStyle.Apply(button, go.GetComponent<Image>(), label);
        return button;
    }

    private static GameObject CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return go;
    }

    private static Text CreateText(string name, Transform parent, int size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = CinzelTypography.Bold;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(15, size - 8);
        text.resizeTextMaxSize = size;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        MainMenuButtonVisualStyle.ApplyLabel(text);
        return text;
    }

    private static void SetRect(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchInset(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void StretchHorizontalInset(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, 0f);
        rect.offsetMax = new Vector2(-inset, 0f);
    }

    private static void Select(Button button)
    {
        if (EventSystem.current != null && button != null && button.gameObject.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
