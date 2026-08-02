using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Runtime view for one equipment category. Data and mutations remain owned by CollectionManager.</summary>
public sealed class EquipmentCollectionContentView : MonoBehaviour
{
    private static readonly Vector2 ArmoryCardSize = new Vector2(264f, 364f);
    private static readonly Vector2 BowIconSize = new Vector2(164f, 164f);
    private static readonly Vector2 ArrowIconSize = new Vector2(200f, 80f);
    private static readonly Vector2 TargetIconSize = new Vector2(152f, 152f);

    private CollectionCategory category;
    private TargetSelectionMode targetMode;
    private bool filtersTargets;
    private bool displaysEffects;
    private RectTransform content;
    private ScrollRect scrollRect;
    private readonly List<Button> cards = new List<Button>();
    private GameObject lockedPopup;
    private Text lockedName;
    private Text lockedCondition;
    private Button popupClose;
    private Button tabButton;
    private Button menuCloseButton;
    private ItemInformationPopup informationPopup;
    private string evolvingFamilyId;

    public void Initialize(CollectionCategory equipmentCategory, Button ownerTab, Button closeButton, ItemInformationPopup popup)
    {
        category = equipmentCategory;
        tabButton = ownerTab;
        menuCloseButton = closeButton;
        informationPopup = popup;
        Build();
    }

    public void SetEvolvingFamily(string familyId)
    {
        evolvingFamilyId = familyId;
        Refresh();
    }

    public void InitializeTarget(TargetSelectionMode mode, Button ownerTab, Button closeButton)
    {
        category = CollectionCategory.Target;
        targetMode = mode;
        filtersTargets = true;
        tabButton = ownerTab;
        menuCloseButton = closeButton;
        Build();
    }

    public void InitializeEffects(
        Button ownerTab, Button closeButton, ItemInformationPopup popup)
    {
        category = CollectionCategory.Effect;
        displaysEffects = true;
        tabButton = ownerTab;
        menuCloseButton = closeButton;
        informationPopup = popup;
        Build();
    }

    private void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
        if (lockedPopup != null)
            lockedPopup.SetActive(false);
    }

    private void Subscribe()
    {
        Unsubscribe();
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.CollectionChanged += Refresh;
        if (RewardManager.Instance != null)
            RewardManager.Instance.RewardsChanged += Refresh;
    }

    private void Unsubscribe()
    {
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.CollectionChanged -= Refresh;
        if (RewardManager.Instance != null)
            RewardManager.Instance.RewardsChanged -= Refresh;
    }

    public void Refresh()
    {
        if (content == null || CollectionManager.Instance == null)
            return;

        GameObject previous = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        int selectedId = ParseItemId(previous);
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            content.GetChild(i).gameObject.SetActive(false);
            Destroy(content.GetChild(i).gameObject);
        }
        cards.Clear();

        if (displaysEffects)
        {
            CreateEffectCards();
            Canvas.ForceUpdateCanvases();
            ConfigureNavigation();
            return;
        }

        IReadOnlyList<CollectionItemData> items = CollectionManager.Instance.GetDisplayItems(category);
        if (!filtersTargets && (category == CollectionCategory.Bow || category == CollectionCategory.Arrow))
        {
            if (category == CollectionCategory.Arrow)
            {
                CreateProjectileCards();
                Canvas.ForceUpdateCanvases();
                ConfigureNavigation();
                return;
            }
            if (!string.IsNullOrEmpty(evolvingFamilyId))
            {
                CreateEvolvingCards();
                Canvas.ForceUpdateCanvases();
                ConfigureNavigation();
                return;
            }
            CreateFamilyCard();
            Canvas.ForceUpdateCanvases();
            ConfigureNavigation();
            return;
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (!filtersTargets || targetMode == TargetSelectionMode.Mixed ||
                (targetMode == TargetSelectionMode.Fruits && items[i].TargetType == TargetType.Fruit) ||
                (targetMode == TargetSelectionMode.Vegetables && items[i].TargetType == TargetType.Vegetable))
                CreateCard(items[i]);
        }

        Canvas.ForceUpdateCanvases();
        ConfigureNavigation();
        if (selectedId >= 0)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i].name == "Item_" + selectedId)
                {
                    Select(cards[i]);
                    break;
                }
            }
        }
    }

    private void CreateProjectileCards()
    {
        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        if (save == null) return;
        EquipmentCustomization.Migrate(save);
        List<EquipmentSkinDefinition> projectiles =
            EquipmentCustomization.GetSortedSkins(CollectionCategory.Arrow);
        string selected = EquipmentCustomization.GetSelectedSkinId(
            save, CollectionCategory.Arrow);
        for (int i = 0; i < projectiles.Count; i++)
        {
            EquipmentSkinDefinition projectile = projectiles[i];
            SkinActionState actionState = EquipmentCustomization.GetState(
                save, CollectionCategory.Arrow, projectile);
            bool equipped = projectile.Id == selected &&
                actionState == SkinActionState.Selected;

            GameObject card = CreateImage("Projectile_" + projectile.Id, content,
                FruitGardenUITheme.GetPanelSprite(),
                new Color(0.72f, 0.57f, 0.34f, 1f));
            Outline frameOutline = card.AddComponent<Outline>();
            frameOutline.effectColor = equipped
                ? FruitGardenUITheme.LeafGreen
                : new Color(0.31f, 0.14f, 0.04f, 1f);
            frameOutline.enabled = equipped;
            GameObject ribbon = CreateImage("NameRibbon", card.transform,
                FruitGardenUITheme.GetButtonSprite(), Color.white);
            SetRect(ribbon.GetComponent<RectTransform>(), 0.06f, 0.84f, 0.94f, 0.97f);
            CreateText("Name", ribbon.transform, projectile.DisplayName, 19,
                FruitGardenUITheme.Cream);
            GameObject previewFrame = CreateImage("PreviewFrame", card.transform,
                FruitGardenUITheme.GetPanelSprite(),
                new Color(0.16f, 0.075f, 0.025f, 1f));
            SetRect(previewFrame.GetComponent<RectTransform>(),
                0.12f, 0.39f, 0.88f, 0.81f);
            CreatePreview(previewFrame.transform,
                Resources.Load<Texture2D>(projectile.ResourcePath), true);
            Text rarityLabel = CreateText("Rarity", card.transform,
                CollectionManager.GetRarityLabel(projectile.Rarity), 16,
                CollectionManager.GetRarityColor(projectile.Rarity));
            SetRect(rarityLabel.rectTransform, 0.08f, 0.29f, 0.92f, 0.38f);
            if (actionState == SkinActionState.RankInsufficient)
            {
                Text requirementLabel = CreateText(
                    "UnlockRequirement", card.transform,
                    "RANG REQUIS : " + projectile.RequiredRank,
                    20, new Color(0.30f, 0.20f, 0.12f, 1f));
                SetRect(
                    requirementLabel.rectTransform,
                    0.06f, 0.14f, 0.94f, 0.29f);
            }
            GameObject action = CreateImage("Action", card.transform,
                FruitGardenUITheme.GetButtonSprite(),
                equipped ? FruitGardenUITheme.LeafGreen :
                actionState == SkinActionState.RankInsufficient
                    ? new Color(0.42f, 0.39f, 0.34f, 1f) : Color.white);
            SetRect(action.GetComponent<RectTransform>(),
                0.08f, 0.025f, 0.92f, 0.145f);
            string status = equipped ? "ÉQUIPÉ" :
                actionState == SkinActionState.Available ? "ÉQUIPER" :
                actionState == SkinActionState.Unlockable ? "DÉBLOQUER" :
                "VERROUILLÉ";
            CreateText("Status", action.transform, status, 17,
                FruitGardenUITheme.Cream);
            Button button = card.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            FruitGardenUITheme.ConfigureArmoryItemButton(button);
            string projectileId = projectile.Id;
            button.onClick.AddListener(() => informationPopup.ShowSkin(
                CollectionCategory.Arrow, projectileId, button));
            cards.Add(button);
        }
    }

    private void CreateEffectCards()
    {
        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        if (save == null) return;
        ProjectileEffectSelection.Sanitize(save);
        IReadOnlyList<ProjectileEffectSelectionData> effects =
            ProjectileEffectSelection.Effects;
        for (int i = 0; i < effects.Count; i++)
        {
            ProjectileEffectSelectionData effect = effects[i];
            bool equipped = effect.effectId == save.equippedEffectId;
            bool unlocked = ProjectileEffectSelection.IsUnlocked(
                save, effect.effectId);
            GameObject card = CreateImage("Effect_" + effect.effectId, content,
                FruitGardenUITheme.GetPanelSprite(),
                new Color(0.72f, 0.57f, 0.34f, 1f));
            Outline outline = card.AddComponent<Outline>();
            outline.effectColor = FruitGardenUITheme.LeafGreen;
            outline.enabled = equipped;
            GameObject ribbon = CreateImage("NameRibbon", card.transform,
                FruitGardenUITheme.GetButtonSprite(), Color.white);
            SetRect(ribbon.GetComponent<RectTransform>(),
                0.06f, 0.84f, 0.94f, 0.97f);
            CreateText("Name", ribbon.transform, effect.displayName, 19,
                FruitGardenUITheme.Cream);
            GameObject previewFrame = CreateImage("PreviewFrame", card.transform,
                FruitGardenUITheme.GetPanelSprite(),
                new Color(0.16f, 0.075f, 0.025f, 1f));
            SetRect(previewFrame.GetComponent<RectTransform>(),
                0.12f, 0.30f, 0.88f, 0.81f);
            CreatePreview(previewFrame.transform,
                Resources.Load<Texture2D>(effect.icon), unlocked);
            Text rarityLabel = CreateText(
                "Rarity", card.transform,
                CollectionManager.GetRarityLabel(effect.rarity), 16,
                CollectionManager.GetRarityColor(effect.rarity));
            SetRect(rarityLabel.rectTransform, 0.08f, 0.20f, 0.92f, 0.29f);
            GameObject action = CreateImage("Action", card.transform,
                FruitGardenUITheme.GetButtonSprite(),
                equipped ? FruitGardenUITheme.LeafGreen : Color.white);
            SetRect(action.GetComponent<RectTransform>(),
                0.08f, 0.025f, 0.92f, 0.145f);
            CreateText("Status", action.transform,
                equipped ? "ÉQUIPÉ" : unlocked ? "ÉQUIPER" : "VERROUILLÉ",
                17, FruitGardenUITheme.Cream);
            Button button = card.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.interactable = true;
            FruitGardenUITheme.ConfigureArmoryItemButton(button);
            string effectId = effect.effectId;
            button.onClick.AddListener(
                () => informationPopup.ShowEffect(effectId, button));
            cards.Add(button);
        }
    }

    private void CreateEvolvingCards()
    {
        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        EvolvingEquipmentFamilies.Sanitize(save);
        EvolvingEquipmentFamily family = EvolvingEquipmentFamilies.Get(evolvingFamilyId);
        if (family == null) return;
        string selected = family.Kind == EquipmentFamilyKind.Weapon
            ? save.equippedBowId : save.selectedArrowId;
        for (int i = 0; i < family.Tiers.Count; i++)
        {
            EvolvingEquipmentTier tier = family.Tiers[i];
            bool rankUnlocked = EquipmentRankAccess.CanUseEquipment(save, tier);
            bool owned = (family.Kind == EquipmentFamilyKind.Weapon
                ? save.unlockedBowIds : save.unlockedArrowIds).Contains(tier.Id);
            bool equipped = rankUnlocked && owned && tier.Id == selected;
            GameObject card = CreateImage("Tier_" + tier.Id, content,
                FruitGardenUITheme.GetPanelSprite(), new Color(0.72f,0.57f,0.34f,1f));
            Outline frameOutline = card.AddComponent<Outline>();
            frameOutline.effectColor = equipped
                ? FruitGardenUITheme.LeafGreen : new Color(0.31f,0.14f,0.04f,1f);
            frameOutline.enabled = equipped;
            GameObject ribbon = CreateImage("NameRibbon", card.transform,
                FruitGardenUITheme.GetButtonSprite(), Color.white);
            SetRect(ribbon.GetComponent<RectTransform>(),0.06f,0.84f,0.94f,0.97f);
            CreateText("Name",ribbon.transform,tier.DisplayName,19,FruitGardenUITheme.Cream);
            GameObject previewFrame = CreateImage("PreviewFrame",card.transform,
                FruitGardenUITheme.GetPanelSprite(),new Color(0.16f,0.075f,0.025f,1f));
            SetRect(previewFrame.GetComponent<RectTransform>(),0.12f,0.39f,0.88f,0.81f);
            CreatePreview(previewFrame.transform,
                Resources.Load<Texture2D>(tier.IconResourcePath),rankUnlocked);
            Text rarityLabel=CreateText("Rarity",card.transform,
                CollectionManager.GetRarityLabel(tier.Rarity),16,
                CollectionManager.GetRarityColor(tier.Rarity));
            SetRect(rarityLabel.rectTransform,0.08f,0.29f,0.92f,0.38f);
            if (family.Kind == EquipmentFamilyKind.Weapon)
            {
                int level=EquipmentUpgradeSystem.GetLevel(save,tier.Id);
                Text progress=CreateText("Level",card.transform,
                    "NIVEAU "+level+" / 20",24,
                    new Color(0.30f,0.20f,0.12f,1f));
                SetRect(progress.rectTransform,0.06f,0.14f,0.94f,0.29f);
            }
            GameObject action=CreateImage("Action",card.transform,
                FruitGardenUITheme.GetButtonSprite(),
                equipped ? FruitGardenUITheme.LeafGreen :
                rankUnlocked ? Color.white : new Color(0.42f,0.39f,0.34f,1f));
            SetRect(action.GetComponent<RectTransform>(),0.08f,0.025f,0.92f,0.145f);
            CreateText("Status",action.transform,equipped?"ÉQUIPÉ":
                rankUnlocked ? owned ? "ÉQUIPER" : "INDISPONIBLE" :
                "RANG "+EquipmentRankAccess.GetRequiredRank(tier.Rarity),
                17,FruitGardenUITheme.Cream);
            Button button=card.AddComponent<Button>();
            button.targetGraphic=card.GetComponent<Image>();
            FruitGardenUITheme.ConfigureArmoryItemButton(button);
            string tierId=tier.Id;
            button.onClick.AddListener(() =>
                informationPopup.ShowEvolvingTier(evolvingFamilyId, tierId, button));
            cards.Add(button);

            if (family.Kind == EquipmentFamilyKind.Weapon)
                CreateStandaloneBowCards(save, family, tier.Rarity);
        }
    }

    private void CreateStandaloneBowCards(
        SaveData save, EvolvingEquipmentFamily evolvingFamily,
        CollectionRarity rarity)
    {
        List<EquipmentSkinDefinition> bows =
            EquipmentCustomization.GetSortedSkins(CollectionCategory.Bow);
        for (int i = 0; i < bows.Count; i++)
        {
            EquipmentSkinDefinition bow = bows[i];
            if (bow.Rarity != rarity) continue;
            bool representedByTier = false;
            for (int tierIndex = 0;
                 tierIndex < evolvingFamily.Tiers.Count;
                 tierIndex++)
            {
                if (evolvingFamily.Tiers[tierIndex].Id == bow.Id)
                {
                    representedByTier = true;
                    break;
                }
            }
            if (representedByTier) continue;

            SkinActionState actionState = EquipmentCustomization.GetState(
                save, CollectionCategory.Bow, bow);
            bool unlocked = actionState == SkinActionState.Selected ||
                actionState == SkinActionState.Available;
            bool equipped = actionState == SkinActionState.Selected;
            GameObject card = CreateImage("Bow_" + bow.Id, content,
                FruitGardenUITheme.GetPanelSprite(),
                new Color(0.72f, 0.57f, 0.34f, 1f));
            Outline frameOutline = card.AddComponent<Outline>();
            frameOutline.effectColor = equipped
                ? FruitGardenUITheme.LeafGreen
                : new Color(0.31f, 0.14f, 0.04f, 1f);
            frameOutline.enabled = equipped;
            GameObject ribbon = CreateImage("NameRibbon", card.transform,
                FruitGardenUITheme.GetButtonSprite(), Color.white);
            SetRect(ribbon.GetComponent<RectTransform>(),
                0.06f, 0.84f, 0.94f, 0.97f);
            CreateText("Name", ribbon.transform, bow.DisplayName, 19,
                FruitGardenUITheme.Cream);
            GameObject previewFrame = CreateImage("PreviewFrame", card.transform,
                FruitGardenUITheme.GetPanelSprite(),
                new Color(0.16f, 0.075f, 0.025f, 1f));
            SetRect(previewFrame.GetComponent<RectTransform>(),
                0.12f, 0.39f, 0.88f, 0.81f);
            CreatePreview(previewFrame.transform,
                Resources.Load<Texture2D>(bow.ResourcePath), unlocked);
            Text rarityLabel = CreateText("Rarity", card.transform,
                CollectionManager.GetRarityLabel(bow.Rarity), 16,
                CollectionManager.GetRarityColor(bow.Rarity));
            SetRect(rarityLabel.rectTransform,
                0.08f, 0.29f, 0.92f, 0.38f);
            int level = EquipmentUpgradeSystem.GetLevel(save, bow.Id);
            Text progress = CreateText("Level", card.transform,
                "NIVEAU " + level + " / " +
                    EquipmentUpgradeSystem.MaximumLevel,
                24, new Color(0.30f, 0.20f, 0.12f, 1f));
            SetRect(progress.rectTransform,
                0.06f, 0.14f, 0.94f, 0.29f);
            GameObject action = CreateImage("Action", card.transform,
                FruitGardenUITheme.GetButtonSprite(),
                equipped ? FruitGardenUITheme.LeafGreen :
                unlocked ? Color.white : new Color(0.42f, 0.39f, 0.34f, 1f));
            SetRect(action.GetComponent<RectTransform>(),
                0.08f, 0.025f, 0.92f, 0.145f);
            CreateText("Status", action.transform,
                equipped ? "ÉQUIPÉ" : unlocked ? "ÉQUIPER" : "VERROUILLÉ",
                17, FruitGardenUITheme.Cream);
            Button button = card.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            FruitGardenUITheme.ConfigureArmoryItemButton(button);
            string bowId = bow.Id;
            button.onClick.AddListener(() =>
                informationPopup.ShowSkin(CollectionCategory.Bow, bowId, button));
            cards.Add(button);
        }
    }

    private void CreateFamilyCard()
    {
        SaveData save = GameManager.Instance != null ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(category);
        if (save == null || family == null) return;
        string selectedId = EquipmentCustomization.GetSelectedSkinId(save, category);
        EquipmentSkinDefinition skin = EquipmentCustomization.GetSkin(category, selectedId) ?? family.Skins[0];
        EquipmentSkinDefinition visualSkin = skin;
        GameObject card = CreateImage("Family_" + family.Id, content, FruitGardenUITheme.GetPanelSprite(), new Color(0.72f, 0.57f, 0.34f, 1f));
        card.AddComponent<Outline>().effectColor = new Color(0.31f, 0.14f, 0.04f, 1f);
        GameObject ribbon = CreateImage("NameRibbon", card.transform, FruitGardenUITheme.GetButtonSprite(), new Color(0.35f, 0.16f, 0.05f, 1f));
        SetRect(ribbon.GetComponent<RectTransform>(), 0.06f, 0.84f, 0.94f, 0.97f);
        CreateText("Name", ribbon.transform, family.DisplayName, 23, FruitGardenUITheme.Cream);
        GameObject frame = CreateImage("PreviewFrame", card.transform, FruitGardenUITheme.GetPanelSprite(), new Color(0.16f, 0.075f, 0.025f, 1f));
        SetRect(frame.GetComponent<RectTransform>(), 0.15f, 0.34f, 0.85f, 0.80f);
        Texture2D preview = Resources.Load<Texture2D>(visualSkin.ResourcePath);
        CreatePreview(frame.transform, preview, true);
        Text current = CreateText("CurrentSkin", card.transform, "APPARENCE ACTUELLE : " + visualSkin.DisplayName, 15, new Color(0.30f, 0.20f, 0.12f, 1f));
        SetRect(current.rectTransform, 0.08f, 0.25f, 0.92f, 0.34f);
        if (category == CollectionCategory.Bow)
        {
            int upgradeLevel = EquipmentUpgradeSystem.GetLevel(save, skin.Id);
            Text upgrade = CreateText(
                "UpgradeLevel", card.transform,
                "NIVEAU " + upgradeLevel + " / " +
                    EquipmentUpgradeSystem.MaximumLevel,
                24, FruitGardenUITheme.LeafGreen);
            SetRect(upgrade.rectTransform, 0.06f, 0.155f, 0.94f, 0.25f);
        }
        GameObject action = CreateImage("Action", card.transform, FruitGardenUITheme.GetButtonSprite(), Color.white);
        SetRect(action.GetComponent<RectTransform>(), 0.10f, 0.025f, 0.90f, 0.145f);
        CreateText("Status", action.transform, "PERSONNALISER", 18, FruitGardenUITheme.Cream);
        Button button = card.AddComponent<Button>();
        button.targetGraphic = card.GetComponent<Image>();
        FruitGardenUITheme.ConfigureArmoryItemButton(button);
        button.onClick.AddListener(() => informationPopup.ShowFamily(category, button));
        cards.Add(button);
    }

    public void FocusFirstCard()
    {
        if (cards.Count > 0)
            Select(cards[0]);
    }

    private void Build()
    {
        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(transform, false);
        Image viewportImage = viewportObject.AddComponent<Image>();
        viewportImage.sprite = FruitGardenUITheme.GetPanelSprite();
        viewportImage.type = viewportImage.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        viewportImage.color = new Color(0.24f, 0.12f, 0.045f, 0.72f);
        StretchInset(viewportImage.rectTransform, 24f);
        viewportObject.AddComponent<RectMask2D>();

        GameObject contentObject = new GameObject("ContentContainer");
        contentObject.transform.SetParent(viewportObject.transform, false);
        content = contentObject.AddComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        GridLayoutGroup grid = contentObject.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(21, 21, 19, 19);
        grid.spacing = new Vector2(16f, 16f);
        grid.cellSize = ArmoryCardSize;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;
        ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect = viewportObject.AddComponent<ScrollRect>();
        scrollRect.viewport = viewportImage.rectTransform;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 42f;
        CreateLockedPopup();
    }

    private void CreateSkinCard()
    {
        SaveData save=GameManager.Instance!=null?GameManager.Instance.GetSharedSave():SaveSystem.Load();
        if(save==null)return;
        bool bow=category==CollectionCategory.Bow;
        string id=bow?"gold_bow":"gold_arrow";
        List<string> unlocked=bow?save.unlockedBowSkinIds:save.unlockedArrowSkinIds;
        if(unlocked==null||!unlocked.Contains(id))return;
        string selected=bow?save.selectedBowSkinId:save.selectedArrowSkinId;
        GameObject card=CreateImage("Skin_Gold",content,FruitGardenUITheme.GetPanelSprite(),new Color(0.30f,0.15f,0.035f,1f));
        CreateText("Label",card.transform,"SKINS\nGOLD\n"+(selected==id?"SÉLECTIONNÉ":"SÉLECTIONNER"),22,FruitGardenUITheme.RipeGold);
        Button button=card.AddComponent<Button>();button.targetGraphic=card.GetComponent<Image>();
        FruitGardenUITheme.ConfigureArmoryItemButton(button);
        button.onClick.AddListener(()=>{string next=selected==id?"":id;bool ok=bow?AchievementSystem.SelectBowSkin(save,next):AchievementSystem.SelectArrowSkin(save,next);if(!ok)return;if(GameManager.Instance!=null)GameManager.Instance.SaveGame();else SaveSystem.Save(save);PlayClick();Refresh();});
        cards.Add(button);
    }

    private void CreateCard(CollectionItemData item)
    {
        bool unlocked = CollectionManager.Instance.IsUnlocked(category, item.Id);
        bool equipped = !filtersTargets && CollectionManager.Instance.IsEquipped(category, item.Id);
        GameObject cardObject = CreateImage("Item_" + item.Id, content, FruitGardenUITheme.GetPanelSprite(),
            new Color(0.72f, 0.57f, 0.34f, 1f));
        Outline border = cardObject.AddComponent<Outline>();
        border.effectColor = new Color(0.31f, 0.14f, 0.04f, 1f);
        border.effectDistance = new Vector2(3f, -3f);
        Outline selectedFrame = cardObject.AddComponent<Outline>();

        GameObject ribbon = CreateImage("NameRibbon", cardObject.transform, FruitGardenUITheme.GetButtonSprite(),
            new Color(0.35f, 0.16f, 0.05f, 1f));
        SetRect(ribbon.GetComponent<RectTransform>(), 0.06f, 0.84f, 0.94f, 0.97f);
        CreateText("Name", ribbon.transform, item.Name.ToUpperInvariant(), 21, FruitGardenUITheme.Cream);

        GameObject previewFrame = CreateImage("PreviewFrame", cardObject.transform, FruitGardenUITheme.GetPanelSprite(), new Color(0.16f, 0.075f, 0.025f, 1f));
        SetRect(previewFrame.GetComponent<RectTransform>(), 0.15f, 0.35f, 0.85f, 0.80f);
        CreatePreview(previewFrame.transform, CollectionManager.Instance.LoadPreview(category, item.Id), unlocked);

        Text rarity = CreateText("Rarity", cardObject.transform,
            "★ " + CollectionManager.GetRarityLabel(item.Rarity), 17, CollectionManager.GetRarityColor(item.Rarity));
        SetRect(rarity.rectTransform, 0.12f, 0.245f, 0.88f, 0.335f);

        if (category == CollectionCategory.Bow)
        {
            Text experienceBonus = CreateText("EquipmentBonuses", cardObject.transform,
                "SCORE : +0 %  PIÈCES : +0 %", 14,
                new Color(0.30f, 0.20f, 0.12f, 1f));
            SetRect(experienceBonus.rectTransform, 0.07f, 0.165f, 0.93f, 0.255f);
        }
        else if (false && category == CollectionCategory.Arrow)
        {
            Text bonuses = CreateText("EquipmentBonuses", cardObject.transform,
                "EXP : +" + Mathf.RoundToInt(item.ExperiencePercentBonus * 100f) +
                " %  PIÈCES : +" + Mathf.RoundToInt(item.GoldPercentBonus * 100f) +
                " %", 14,
                new Color(0.30f, 0.20f, 0.12f, 1f));
            SetRect(bonuses.rectTransform, 0.05f, 0.155f, 0.95f, 0.275f);
        }

        if (false && category == CollectionCategory.Arrow)
        {
            Text effect = CreateText("ArrowEffect", cardObject.transform, "EFFET : " + GetArrowEffectName(item.Id), 16,
                new Color(0.14f, 0.31f, 0.43f, 1f));
            SetRect(effect.rectTransform, 0.07f, 0.36f, 0.93f, 0.45f);
        }

        RewardDefinition reward = FindReward(item.Id);
        if (!unlocked && filtersTargets)
        {
            int current;
            int required;
            CollectionManager.Instance.GetTargetUnlockProgress(item.Id, out current, out required);
            Text condition = CreateText("UnlockCondition", cardObject.transform,
                CollectionManager.Instance.GetTargetUnlockDescription(item.Id) + "\n" + Mathf.Min(current, required) + " / " + required,
                14, new Color(0.30f, 0.20f, 0.12f, 1f));
            SetRect(condition.rectTransform, 0.06f, 0.105f, 0.94f, 0.235f);
        }
        else if (!unlocked && reward != null && RewardManager.Instance != null)
        {
            Text condition = CreateText("UnlockCondition", cardObject.transform,
                RewardManager.Instance.GetUnlockDescription(reward) + "\n" + Mathf.Min(RewardManager.Instance.GetProgress(reward.Id), reward.RequiredValue) + " / " + reward.RequiredValue,
                14, new Color(0.30f, 0.20f, 0.12f, 1f));
            SetRect(condition.rectTransform, 0.06f, 0.105f, 0.94f, 0.235f);
        }

        GameObject action = CreateImage("Action", cardObject.transform, FruitGardenUITheme.GetButtonSprite(),
            unlocked ? Color.white : new Color(0.42f, 0.39f, 0.34f, 1f));
        SetRect(action.GetComponent<RectTransform>(), 0.10f, 0.025f, 0.90f, 0.145f);
        action.SetActive(filtersTargets || equipped);
        string status = filtersTargets
            ? unlocked ? "DÉBLOQUÉ" : "VERROUILLÉ"
            : equipped
                ? category == CollectionCategory.Character ? "Équipé" : "ÉQUIPÉ"
                : unlocked ? "SÉLECTIONNER" : reward != null && RewardManager.Instance != null && RewardManager.Instance.CanClaim(reward.Id) ? "DÉBLOQUER" : "VERROUILLÉ";
        CreateText("Status", action.transform, status, 18, FruitGardenUITheme.Cream);

        SetEquipped(selectedFrame, ribbon.GetComponent<Image>(), action.GetComponent<Image>(), equipped);

        // Les cibles sont présentées comme un catalogue : toucher un fruit ou
        // un légume ne doit déclencher ni action, ni retour visuel d'appui.
        if (!filtersTargets)
        {
            Button button = cardObject.AddComponent<Button>();
            button.targetGraphic = cardObject.GetComponent<Image>();
            FruitGardenUITheme.ConfigureArmoryItemButton(button);
            button.onClick.AddListener(() => ActivateItem(item.Id));
            cards.Add(button);
        }
    }

    private static void SetEquipped(Outline equippedFrame, Image ribbon, Image action, bool equipped)
    {
        equippedFrame.effectColor = new Color(0.28f, 0.70f, 0.16f, 1f);
        equippedFrame.effectDistance = new Vector2(5f, -5f);
        equippedFrame.enabled = equipped;
        ribbon.color = equipped ? new Color(0.28f, 0.50f, 0.10f, 1f) : new Color(0.35f, 0.16f, 0.05f, 1f);
        action.color = equipped ? new Color(0.28f, 0.50f, 0.10f, 1f) : Color.white;
    }

    private void ActivateItem(int itemId)
    {
        if (!filtersTargets)
        {
            informationPopup.Show(category, itemId, FindCard(itemId));
            return;
        }

        if (!CollectionManager.Instance.IsUnlocked(category, itemId))
        {
            RewardDefinition reward = FindReward(itemId);
            if (!filtersTargets && reward != null && RewardManager.Instance != null && RewardManager.Instance.CanClaim(reward.Id))
                RewardManager.Instance.Claim(reward.Id, false);
            else
            {
                ShowLockedPopup(itemId, reward);
                PlayClick();
                return;
            }
        }
        if (!filtersTargets)
            CollectionManager.Instance.Equip(category, itemId);
        PlayClick();
        Refresh();
    }

    private Button FindCard(int itemId)
    {
        for (int i = 0; i < cards.Count; i++)
            if (cards[i].name == "Item_" + itemId)
                return cards[i];
        return null;
    }

    private RewardDefinition FindReward(int itemId)
    {
        if (RewardManager.Instance == null)
            return null;
        IReadOnlyList<RewardDefinition> rewards = RewardManager.Instance.GetRewards();
        for (int i = 0; i < rewards.Count; i++)
            if (rewards[i].Category == category && rewards[i].CollectionItemId == itemId)
                return rewards[i];
        return null;
    }

    private void CreateLockedPopup()
    {
        lockedPopup = CreateImage("LockedPopup", transform, FruitGardenUITheme.GetPanelSprite(), new Color(0.20f, 0.09f, 0.025f, 0.98f));
        RectTransform rect = lockedPopup.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(760f, 380f);
        Outline outline = lockedPopup.AddComponent<Outline>();
        outline.effectColor = FruitGardenUITheme.RipeGold;
        outline.effectDistance = new Vector2(5f, -5f);
        lockedName = CreateText("ItemName", lockedPopup.transform, "", 30, FruitGardenUITheme.RipeGold);
        lockedName.resizeTextMinSize = 21;
        lockedName.verticalOverflow = VerticalWrapMode.Truncate;
        SetRect(lockedName.rectTransform, 0.09f, 0.70f, 0.91f, 0.91f);
        lockedCondition = CreateText("Condition", lockedPopup.transform, "", 21, FruitGardenUITheme.Cream);
        lockedCondition.resizeTextMinSize = 17;
        lockedCondition.horizontalOverflow = HorizontalWrapMode.Wrap;
        lockedCondition.verticalOverflow = VerticalWrapMode.Truncate;
        SetRect(lockedCondition.rectTransform, 0.09f, 0.34f, 0.91f, 0.68f);
        GameObject close = CreateImage("ClosePopup", lockedPopup.transform, FruitGardenUITheme.GetButtonSprite(), Color.white);
        SetRect(close.GetComponent<RectTransform>(), 0.27f, 0.08f, 0.73f, 0.27f);
        Text closeLabel = CreateText("Label", close.transform, "FERMER", 22, FruitGardenUITheme.Cream);
        closeLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        closeLabel.verticalOverflow = VerticalWrapMode.Truncate;
        closeLabel.resizeTextMinSize = 20;
        popupClose = close.AddComponent<Button>();
        popupClose.onClick.AddListener(() => { lockedPopup.SetActive(false); FocusFirstCard(); PlayClick(); });
        lockedPopup.SetActive(false);
    }

    private void ShowLockedPopup(int itemId, RewardDefinition reward)
    {
        CollectionItemData item = CollectionManager.Instance.GetItem(category, itemId);
        lockedName.text = item != null ? item.Name : "OBJET VERROUILLÉ";
        lockedCondition.text = filtersTargets
            ? CollectionManager.Instance.GetTargetUnlockDescription(itemId)
            : reward != null && RewardManager.Instance != null
                ? RewardManager.Instance.GetUnlockDescription(reward)
                : item != null && item.RequiredRank > 0
                    ? "Débloqué au rang " + item.RequiredRank
                    : "Cet objet se débloque avec la progression.";
        lockedPopup.SetActive(true);
        lockedPopup.transform.SetAsLastSibling();
        Select(popupClose);
    }

    private void ConfigureNavigation()
    {
        if (cards.Count == 0)
            return;

        for (int i = 0; i < cards.Count; i++)
        {
            Navigation nav = cards[i].navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = cards[(i + cards.Count - 1) % cards.Count];
            nav.selectOnRight = cards[(i + 1) % cards.Count];
            nav.selectOnUp = tabButton;
            nav.selectOnDown = menuCloseButton;
            cards[i].navigation = nav;
        }

        Navigation tabNavigation = tabButton.navigation;
        tabNavigation.selectOnDown = cards[0];
        tabButton.navigation = tabNavigation;

        Navigation closeNavigation = menuCloseButton.navigation;
        closeNavigation.selectOnUp = cards[0];
        menuCloseButton.navigation = closeNavigation;
    }

    private void CreatePreview(Transform parent, Texture2D texture, bool unlocked)
    {
        GameObject go = new GameObject("Preview");
        go.transform.SetParent(parent, false);
        RawImage image = go.AddComponent<RawImage>();
        image.texture = texture;
        image.color = unlocked ? Color.white : new Color(0.16f, 0.16f, 0.16f, 1f);
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = category == CollectionCategory.Bow
            ? BowIconSize
            : filtersTargets ? TargetIconSize : ArrowIconSize;
        AspectRatioFitter fitter = go.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (texture != null)
            fitter.aspectRatio = texture.width / (float)texture.height;
        if (!unlocked)
            CreateText("Lock", parent, "VERROUILLÉ", 17, new Color(0.90f, 0.28f, 0.16f, 1f));
    }

    private static int ParseItemId(GameObject selected)
    {
        if (selected == null || !selected.name.StartsWith("Item_"))
            return -1;
        int id;
        return int.TryParse(selected.name.Substring(5), out id) ? id : -1;
    }

    private static string GetArrowEffectName(int id)
    {
        switch (id)
        {
            case 1: return "FLAMME RENAISSANTE";
            case 2: return "PRÉCISION ROYALE";
            case 3: return "INSTINCT DU CHASSEUR";
            case 4: return "IMPACT DRACONIQUE";
            case 5: return "BÉNÉDICTION DIVINE";
            default: return "AUCUN BONUS";
        }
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

    private static Text CreateText(string name, Transform parent, string value, int size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = value;
        text.font = CinzelTypography.Bold;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(13, size - 7);
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        StretchInset(text.rectTransform, 8f);
        MainMenuButtonVisualStyle.ApplyLabel(text);
        return text;
    }

    private static void SetRect(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY); rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    private static void StretchInset(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset); rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Select(Button button)
    {
        if (EventSystem.current != null && button != null && button.gameObject.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static void PlayClick()
    {
        UIInteractionAudio.PlayClickOnce();
    }
}
