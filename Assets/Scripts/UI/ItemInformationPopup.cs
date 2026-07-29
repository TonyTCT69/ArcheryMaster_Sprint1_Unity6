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
    private bool awaitingConfirmation;
    private bool transactionBusy;
    private Button previousButton;
    private Button nextButton;
    private List<EquipmentSkinDefinition> displayedSkins =
        new List<EquipmentSkinDefinition>();

    public void Initialize(Transform parent, Action refresh)
    {
        refreshMenu = refresh;
        Build(parent);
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
            return baseDescription + "\n\n" +
                FormatEquipmentBonuses(
                    item.Category,
                    item.ExperiencePercentBonus,
                    item.GoldPercentBonus);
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
        {
            ProjectileRarityBonuses bonuses =
                EquipmentRarityBonusTable.GetProjectileBonuses(
                    (int)selectedRarity);
            return FormatEquipmentBonuses(
                selectedCategory,
                bonuses.experienceBonus,
                bonuses.goldBonus);
        }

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
        bool singleArrow = category == CollectionCategory.Arrow;
        previousButton.gameObject.SetActive(!singleArrow);
        nextButton.gameObject.SetActive(!singleArrow);
        upgradeButton.gameObject.SetActive(singleArrow);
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

    public void Hide()
    {
        if (root == null || !root.activeSelf)
            return;
        root.SetActive(false);
        Select(returnButton);
    }

    private void Equip()
    {
        if (evolvingMode)
        {
            ActOnEvolvingTier();
            return;
        }
        if (customizationMode)
        {
            if (category == CollectionCategory.Arrow)
            {
                EquipArrow();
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
        EquipmentSkinDefinition selectedArrow = displayedSkins[skinIndex];
        if (!EquipmentCustomization.Select(
                save, CollectionCategory.Arrow, selectedArrow.Id))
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
            skinIndex >= 0 && skinIndex < displayedSkins.Count
                ? displayedSkins[skinIndex] : null;
        if (save == null || arrow == null) return;
        transactionBusy = true;
        EquipmentUpgradeSystem.TryUpgrade(
            save, CollectionCategory.Arrow, arrow);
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
        EvolvingEquipmentFamilies.EquipTier(save, tier.Id);
        Persist(save);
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
                ? save.selectedBowId == tier.Id
                : save.selectedProjectileId == EvolvingEquipmentFamilies.ArrowFamilyId &&
                  save.selectedArrowId == tier.Id);
        EquipmentSkinDefinition skin = EvolvingSkin(family, tier);
        int level = EquipmentUpgradeSystem.GetLevel(save, tier.Id);
        int fragments = EquipmentFragmentInventory.GetFragments(save, tier.Id);
        bool maximum = level >= EquipmentUpgradeSystem.MaximumLevel;
        UpgradeCost cost = maximum ? default(UpgradeCost) :
            EquipmentUpgradeSystem.GetCostForTargetLevel(level + 1);
        itemName.text = tier.DisplayName;
        icon.texture = Resources.Load<Texture2D>(tier.IconResourcePath);
        rarity.text = "★ " + CollectionManager.GetRarityLabel(tier.Rarity);
        rarity.color = CollectionManager.GetRarityColor(tier.Rarity);
        description.text = FormatUpgradeBonuses(
            category, tier.Rarity, level,
            Mathf.Min(EquipmentUpgradeSystem.MaximumLevel, level + 1));
        if (category == CollectionCategory.Arrow)
            description.text += "\n\n" + FormatArrowEffect(tier.Id);
        if (!maximum)
            description.text += "\n\nFragments : " + fragments + " / " +
                cost.fragmentCost + "\nPièces d'or : " +
                save.coins.ToString("N0") + " / " + cost.goldCost.ToString("N0");
        state.text = "NIVEAU " + level + " / " +
            EquipmentUpgradeSystem.MaximumLevel;
        unlockCondition.text = !rankUnlocked
            ? "Débloqué au rang " +
                EquipmentRankAccess.GetRequiredRank(tier.Rarity)
            : unlocked
            ? maximum ? "Niveau maximum" : "Objet débloqué"
            : "Objet verrouillé";
        equipLabel.text = equipped ? "ÉQUIPÉ" :
            rankUnlocked ? unlocked ? "ÉQUIPER" : "DÉBLOQUER" : "VERROUILLÉ";
        equipButton.interactable = rankUnlocked && !equipped;
        upgradeButton.gameObject.SetActive(true);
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
        awaitingConfirmation = false;
        SetCloseLabel("FERMER");
        RefreshCustomization();
    }

    private void ActOnSkin()
    {
        if (transactionBusy) return;
        SaveData save = CurrentSave();
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(category);
        if (save == null || family == null || displayedSkins.Count == 0) return;
        EquipmentSkinDefinition skin =
            displayedSkins[Mathf.Clamp(skinIndex,0,displayedSkins.Count-1)];
        SkinActionState actionState = EquipmentCustomization.GetState(save, category, skin);
        if (actionState == SkinActionState.Selected)
        {
            transactionBusy = true;
            EquipmentUpgradeSystem.TryUpgrade(save, category, skin);
            transactionBusy = false;
        }
        else if (actionState == SkinActionState.Available)
            EquipmentCustomization.Select(save, category, skin.Id);
        else if (actionState == SkinActionState.Unlockable)
        {
            if (!awaitingConfirmation)
            {
                awaitingConfirmation = true;
                equipLabel.text = "CONFIRMER";
                SetCloseLabel("ANNULER");
                return;
            }
            transactionBusy = true;
            EquipmentCustomization.TryUnlock(save, category, skin.Id);
            transactionBusy = false;
            awaitingConfirmation = false;
            SetCloseLabel("FERMER");
        }
        RefreshCustomization();
        refreshMenu?.Invoke();
    }

    private void RefreshCustomization()
    {
        SaveData save = CurrentSave();
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(category);
        if (save == null || family == null) return;
        displayedSkins = EquipmentCustomization.GetSortedSkins(category);
        if (displayedSkins.Count == 0) return;
        skinIndex=Mathf.Clamp(skinIndex,0,displayedSkins.Count-1);
        EquipmentSkinDefinition skin = displayedSkins[skinIndex];
        EquipmentSkinDefinition visualSkin = category == CollectionCategory.Arrow
            ? ArrowEvolutionSystem.GetVisualSkin(save, skin.Id) : skin;
        SkinActionState actionState = EquipmentCustomization.GetState(save, category, skin);
        itemName.text = family.DisplayName + " - " + visualSkin.DisplayName;
        icon.texture = Resources.Load<Texture2D>(visualSkin.ResourcePath);
        rarity.text = "★ " + CollectionManager.GetRarityLabel(visualSkin.Rarity);
        rarity.color = CollectionManager.GetRarityColor(visualSkin.Rarity);
        int fragments = EquipmentFragmentInventory.GetFragments(save, skin.FragmentEquipmentId);
        int upgradeLevel = EquipmentUpgradeSystem.GetLevel(save, skin.Id);
        bool maximum = upgradeLevel >= EquipmentUpgradeSystem.MaximumLevel;
        bool unlocked = actionState == SkinActionState.Selected ||
            actionState == SkinActionState.Available;
        UpgradeCost upgradeCost = maximum
            ? default(UpgradeCost)
            : EquipmentUpgradeSystem.GetCostForTargetLevel(upgradeLevel + 1);
        int requiredFragments = unlocked
            ? upgradeCost.fragmentCost : skin.RequiredFragments;
        int requiredGold = unlocked ? upgradeCost.goldCost :
            EquipmentUnlockService.GetCoinCost(category, skin);
        description.text = FormatUpgradeBonuses(
                category, visualSkin.Rarity, upgradeLevel,
                Mathf.Min(EquipmentUpgradeSystem.MaximumLevel, upgradeLevel + 1));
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
        if (!maximum && unlocked)
            description.text += "\n\n" + FormatResourceSummary(
                fragments, requiredFragments, save.coins, requiredGold);
        else if (!unlocked)
            description.text += "\n\nRang requis : " + skin.RequiredRank +
                "\n" + FormatResourceSummary(
                    fragments, requiredFragments, save.coins, requiredGold);
        state.text = "NIVEAU " + upgradeLevel + " / " +
            EquipmentUpgradeSystem.MaximumLevel;
        unlockCondition.text = actionState == SkinActionState.RankInsufficient
            ? "Débloqué au rang " + skin.RequiredRank
            : actionState == SkinActionState.FragmentsInsufficient
                ? "Il manque " + Mathf.Max(0,
                    EquipmentUnlockService.RequiredFragmentsToUnlock - fragments) +
                    " fragments"
                : actionState == SkinActionState.CoinsInsufficient
                    ? "Pièces insuffisantes"
                : actionState == SkinActionState.Unlockable
                    ? "Prêt à débloquer"
                    : maximum ? "Niveau maximum" : "Objet débloqué";
        equipLabel.text = actionState == SkinActionState.Selected
            ? category == CollectionCategory.Arrow
                ? "ÉQUIPÉ"
                : maximum ? "NIVEAU MAXIMUM" : "AMÉLIORER"
            : actionState == SkinActionState.Available
                ? "ÉQUIPER"
                : "DÉBLOQUER";
        equipButton.interactable =
            actionState == SkinActionState.Available ||
            actionState == SkinActionState.Unlockable ||
            (category == CollectionCategory.Bow &&
             actionState == SkinActionState.Selected &&
             EquipmentUpgradeSystem.CanUpgrade(save, category, skin));
        upgradeButton.gameObject.SetActive(
            category == CollectionCategory.Arrow && unlocked);
        upgradeLabel.text = maximum ? "NIVEAU MAXIMUM" : "AMÉLIORER";
        upgradeButton.interactable = !maximum &&
            EquipmentUpgradeSystem.CanUpgrade(save, category, skin);
    }

    private static string FormatResourceSummary(
        int ownedFragments, int requiredFragments,
        int ownedCoins, int requiredCoins)
    {
        return "Fragments : " + FormatNumber(ownedFragments) + " / " +
            FormatNumber(requiredFragments) + "\nPièces d'or : " +
            FormatNumber(ownedCoins) + " / " + FormatNumber(requiredCoins);
    }

    private static string FormatNumber(int value)
    {
        return value.ToString("N0", CultureInfo.GetCultureInfo("fr-FR"))
            .Replace('\u00A0', ' ').Replace('\u202F', ' ');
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
        SetRect(footer.AddComponent<RectTransform>(), 0.07f, 0.055f, 0.93f, 0.195f);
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
