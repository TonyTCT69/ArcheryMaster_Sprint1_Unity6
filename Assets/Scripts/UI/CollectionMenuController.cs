using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-5000)]
public sealed class CollectionMenuController : MonoBehaviour
{
    private const float PanelScale = 0.90f;
    public static CollectionMenuController Instance
    {
        get;
        private set;
    }

    private enum CollectionTab
    {
        Character = 0,
        Bow = 1,
        Arrow = 2,
        Effect = 3,
        Rewards = 4,
        Target = 5
    }

    public bool IsOpen
    {
        get;
        private set;
    }

    public bool IsRewardsOnly
    {
        get
        {
            return
                IsOpen &&
                currentTab ==
                CollectionTab.Rewards;
        }
    }

    private CollectionTab currentTab =
        CollectionTab.Bow;

    private GameObject root;
    private RectTransform safeAreaRect;
    private RectTransform panelRect;
    private RectTransform contentRect;

    private Text titleText;
    private Text subtitleText;
    private Text currencyText;

    private readonly List<Button> tabButtons =
        new List<Button>();

    private readonly List<Image> tabImages =
        new List<Image>();

    private GameObject targetModeBar;
    private readonly List<Image> targetModeImages = new List<Image>();
    private readonly List<Outline> targetModeOutlines = new List<Outline>();
    private readonly List<Image> targetModeAccents = new List<Image>();
    private readonly List<TargetSelectionMode> targetModeValues =
        new List<TargetSelectionMode>();
    private readonly List<Text> targetModeLabels = new List<Text>();
    private ScrollRect collectionScrollRect;
    private GameObject lockedPopup;
    private Text lockedPopupName;
    private Text lockedPopupCondition;
    private Text lockedPopupProgress;
    private Image lockedPopupFill;

    private Rect lastSafeArea;
    private Vector2 lastScreenSize;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject host =
            new GameObject(
                "CollectionMenuController"
            );

        host.AddComponent<
            CollectionMenuController
        >();

        DontDestroyOnLoad(
            host
        );
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(
                gameObject
            );

            return;
        }

        Instance = this;

        DontDestroyOnLoad(
            gameObject
        );

        Build();
    }

    private void Update()
    {
        if (!IsOpen ||
            root == null)
        {
            return;
        }

        UpdateSafeArea();
        UpdateResponsiveLayout();
        RefreshCurrency();
    }

    public void Open()
    {
        currentTab =
            CollectionTab.Bow;

        OpenInternal();
    }

    public void OpenRewards()
    {
        // Compatibilité : l’ancien bouton Récompenses ouvre désormais la Collection.
        Open();
    }

    private void OpenInternal()
    {
        IsOpen = true;

        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ReloadSave();

        if (RewardManager.Instance != null)
        {
            RewardManager.Instance.ReloadSave();
            RewardManager.Instance.RefreshAvailability();
        }

        if (UIManager.Instance != null)
            UIManager.Instance.ShowCollection();

        root.SetActive(
            true
        );

        UpdateSafeArea();
        UpdateResponsiveLayout();
        RebuildContent();
        RefreshCurrency();
    }

    public void Close()
    {
        IsOpen = false;

        if (root != null)
        {
            root.SetActive(
                false
            );
        }

        if (UIManager.Instance != null)
            UIManager.Instance.ShowMainMenu();

        PlayClick();
    }

    private void Build()
    {
        EnsureEventSystem();

        root =
            new GameObject(
                "CollectionCanvas"
            );

        root.transform.SetParent(
            transform,
            false
        );

        Canvas canvas =
            root.AddComponent<
                Canvas
            >();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder =
            310;

        CanvasScaler scaler =
            root.AddComponent<
                CanvasScaler
            >();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode
                .ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(
                1920f,
                1080f
            );

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode
                .MatchWidthOrHeight;

        scaler.matchWidthOrHeight =
            0.5f;

        root.AddComponent<
            GraphicRaycaster
        >();

        GameObject dimmerObject =
            new GameObject(
                "Dimmer"
            );

        dimmerObject.transform.SetParent(
            root.transform,
            false
        );

        Image dimmer =
            dimmerObject.AddComponent<
                Image
            >();

        dimmer.color =
            new Color(
                0f,
                0f,
                0f,
                0.70f
            );

        dimmer.raycastTarget =
            true;

        Button dimmerButton = dimmerObject.AddComponent<Button>();
        dimmerButton.targetGraphic = dimmer;
        dimmerButton.transition = Selectable.Transition.None;
        dimmerButton.onClick.AddListener(Close);

        Stretch(
            dimmer.rectTransform
        );

        GameObject safe =
            new GameObject(
                "SafeArea"
            );

        safe.transform.SetParent(
            root.transform,
            false
        );

        safeAreaRect =
            safe.AddComponent<
                RectTransform
            >();

        Stretch(
            safeAreaRect
        );

        GameObject panelObject =
            new GameObject(
                "CollectionPanel"
            );

        panelObject.transform.SetParent(
            safeAreaRect,
            false
        );

        Image panel =
            panelObject.AddComponent<
                Image
            >();

        // Correctif 26 : panneau principal en bois sombre, harmonisé
        // avec le menu de sélection de personnage.
        panel.color = Color.clear;
        panel.raycastTarget = true;

        Outline panelOutline =
            panelObject.AddComponent<
                Outline
            >();

        panelOutline.effectColor = Color.clear;

        panelOutline.effectDistance =
            new Vector2(
                4f,
                -4f
            );

        panelRect =
            panel.rectTransform;

        panelRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.sizeDelta = new Vector2(1920f, 1080f);
        panelRect.localScale = new Vector3(PanelScale, PanelScale, 1f);

        GameObject artworkObject = new GameObject("CollectionMenuArtwork");
        artworkObject.transform.SetParent(panelRect, false);
        RawImage artwork = artworkObject.AddComponent<RawImage>();
        artwork.texture = Resources.Load<Texture2D>(
            "Textures/UI/collection_menu_v2_1_1");
        artwork.raycastTarget = false;
        Stretch(artwork.rectTransform);
        artwork.rectTransform.offsetMin = new Vector2(36f, 36f);
        artwork.rectTransform.offsetMax = new Vector2(-36f, -36f);
        artworkObject.transform.SetAsFirstSibling();

        CreateHeader();
        CreateTabs();
        CreateTargetModeBar();
        CreateScrollArea();
        CreateCloseButton();
        CreateLockedPopup();

        lastSafeArea =
            new Rect(
                -1f,
                -1f,
                -1f,
                -1f
            );

        lastScreenSize =
            Vector2.zero;

        root.SetActive(
            false
        );
    }

    private void CreateHeader()
    {
        // Bandeau de titre.
        GameObject headerObject =
            new GameObject(
                "HeaderBanner"
            );

        headerObject.transform.SetParent(
            panelRect,
            false
        );

        Image headerImage =
            headerObject.AddComponent<Image>();

        headerImage.color =
            Color.clear;

        Outline headerOutline =
            headerObject.AddComponent<Outline>();

        headerOutline.effectColor = Color.clear;

        headerOutline.effectDistance =
            new Vector2(
                3f,
                -3f
            );

        RectTransform headerRect =
            headerImage.rectTransform;

        headerRect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        headerRect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        headerRect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        headerRect.anchoredPosition =
            new Vector2(
                0f,
                -18f
            );

        headerRect.sizeDelta =
            new Vector2(
                790f,
                82f
            );

        titleText =
            CreateText(
                headerRect,
                "Title",
                "COLLECTION",
                43,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.84f,
                    0.45f,
                    1f
                )
            );
        titleText.color = Color.clear;

        RectTransform titleRect =
            titleText.rectTransform;

        titleRect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        titleRect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        titleRect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        titleRect.anchoredPosition =
            Vector2.zero;

        titleRect.sizeDelta =
            new Vector2(
                750f,
                60f
            );

        subtitleText =
            CreateText(
                panelRect,
                "Subtitle",
                "CHOISISSEZ VOTRE ÉQUIPEMENT",
                20,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(
                    0.96f,
                    0.81f,
                    0.43f,
                    1f
                )
            );
        subtitleText.color = Color.clear;

        RectTransform subtitleRect =
            subtitleText.rectTransform;

        subtitleRect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        subtitleRect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        subtitleRect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        subtitleRect.anchoredPosition =
            new Vector2(
                0f,
                -108f
            );

        subtitleRect.sizeDelta =
            new Vector2(
                900f,
                38f
            );

        currencyText =
            CreateText(
                panelRect,
                "Currency",
                "0 PIÈCES",
                22,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                new Color(
                    1f,
                    0.82f,
                    0.28f,
                    1f
                )
            );

        RectTransform currencyRect =
            currencyText.rectTransform;

        currencyRect.anchorMin =
            new Vector2(
                1f,
                1f
            );

        currencyRect.anchorMax =
            new Vector2(
                1f,
                1f
            );

        currencyRect.pivot =
            new Vector2(
                1f,
                1f
            );

        currencyRect.anchoredPosition =
            new Vector2(
                -34f,
                -38f
            );

        currencyRect.sizeDelta =
            new Vector2(
                300f,
                54f
            );
    }

    private void CreateTabs()
    {
        string[] labels =
        {
            "ARBALÈTES",
            "CARREAUX",
            "CIBLES"
        };

        for (int i = 0;
             i < labels.Length;
             i++)
        {
            int tabIndex = i == 0
                ? (int)CollectionTab.Bow
                : i == 1
                    ? (int)CollectionTab.Arrow
                    : (int)CollectionTab.Target;

            GameObject buttonObject =
                new GameObject(
                    "Tab" +
                    i
                );

            buttonObject.transform.SetParent(
                panelRect,
                false
            );

            Image image =
                buttonObject.AddComponent<
                    Image
                >();

            image.color =
                new Color(0.15f, 0.055f, 0.015f, 0.12f);

            Outline outline =
                buttonObject.AddComponent<
                    Outline
                >();

            outline.effectColor = Color.clear;

            outline.effectDistance =
                new Vector2(
                    2f,
                    -2f
                );

            RectTransform rect =
                image.rectTransform;

            rect.anchorMin =
                new Vector2(
                    0f,
                    1f
                );

            rect.anchorMax =
                new Vector2(
                    0f,
                    1f
                );

            rect.pivot =
                new Vector2(
                    0f,
                    1f
                );

            rect.sizeDelta =
                new Vector2(
                    300f,
                    64f
                );

            Button button =
                buttonObject.AddComponent<
                    Button
                >();

            button.targetGraphic =
                image;

            button.onClick.AddListener(
                () =>
                {
                    SelectTab(
                        tabIndex
                    );
                }
            );

            Text text =
                CreateText(
                    rect,
                    "Label",
                    labels[i],
                    20,
                    FontStyle.Bold,
                    TextAnchor.MiddleCenter,
                    Color.white
                );

            text.color = Color.clear;

            Stretch(
                text.rectTransform
            );

            tabButtons.Add(
                button
            );

            tabImages.Add(
                image
            );

            MainMenuButtonVisualStyle.Apply(button, image, text);
        }
    }


    private void CreateTargetModeBar()
    {
        targetModeBar = new GameObject("TargetModeBar");
        targetModeBar.transform.SetParent(panelRect, false);
        RectTransform bar = targetModeBar.AddComponent<RectTransform>();
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.anchoredPosition = new Vector2(0f, -226f);
        bar.sizeDelta = new Vector2(900f, 64f);

        HorizontalLayoutGroup layout =
            targetModeBar.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(0, 0, 0, 0);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        string[] labels = { "FRUITS", "LÉGUMES", "MIXTES" };
        TargetSelectionMode[] modes =
        {
            TargetSelectionMode.Fruits,
            TargetSelectionMode.Vegetables,
            TargetSelectionMode.Mixed
        };
        for (int i = 0; i < labels.Length; i++)
        {
            TargetSelectionMode mode = modes[i];
            GameObject obj = new GameObject("TargetMode_" + labels[i]);
            obj.transform.SetParent(bar, false);
            Image image = obj.AddComponent<Image>();
            image.color = GetInactiveTabColor();
            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.025f, 0.012f, 0.006f, 0.85f);
            shadow.effectDistance = new Vector2(0f, -5f);
            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = new Color(0.93f, 0.63f, 0.17f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            RectTransform rect = image.rectTransform;
            LayoutElement element = obj.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = 288f;
            element.minHeight = element.preferredHeight = 60f;
            element.flexibleWidth = 0f;
            element.flexibleHeight = 0f;
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => SetTargetMode(mode));

            GameObject accentObject = new GameObject("ModeAccent");
            accentObject.transform.SetParent(rect, false);
            Image accent = accentObject.AddComponent<Image>();
            accent.raycastTarget = false;
            SetRect(accent.rectTransform, 0f, 0f, 1f, 0.09f);

            Text label = CreateText(rect, "Label", labels[i], 18, FontStyle.Bold,
                TextAnchor.MiddleCenter, new Color(1f, 0.91f, 0.68f, 1f));
            SetRect(label.rectTransform, 0.30f, 0f, 0.96f, 1f);
            CreateTargetModeIcons(rect, mode);
            targetModeImages.Add(image);
            targetModeOutlines.Add(outline);
            targetModeAccents.Add(accent);
            targetModeValues.Add(mode);
            targetModeLabels.Add(label);

            MainMenuButtonVisualStyle.Apply(button, image, label);
        }
        targetModeBar.SetActive(false);
    }

    private void SetTargetMode(TargetSelectionMode mode)
    {
        if (CollectionManager.Instance == null)
            return;
        if (mode == TargetSelectionMode.Vegetables &&
            !CollectionManager.Instance.HasUnlockedTargets(TargetType.Vegetable))
        {
            ShowUnavailableVegetablesPopup();
            PlayClick();
            return;
        }

        CollectionManager.Instance.SetTargetSelectionMode(mode);
        RebuildContent();
        PlayClick();
    }

    private void RefreshTargetModeButtons()
    {
        if (targetModeImages.Count == 0 || CollectionManager.Instance == null)
            return;
        TargetSelectionMode selected =
            CollectionManager.Instance.GetTargetSelectionMode();
        for (int i = 0; i < targetModeImages.Count; i++)
        {
            bool active = targetModeValues[i] == selected;
            targetModeImages[i].color = GetTargetModeColor(
                targetModeValues[i], active);
            targetModeOutlines[i].effectColor = active
                ? new Color(1f, 0.79f, 0.28f, 1f)
                : new Color(0.93f, 0.63f, 0.17f, 0.9f);
            targetModeOutlines[i].effectDistance = active
                ? new Vector2(3f, -3f)
                : new Vector2(2f, -2f);
            targetModeAccents[i].color = active
                ? GetTargetModeAccentColor(targetModeValues[i])
                : new Color(0.30f, 0.14f, 0.04f, 0.65f);
            targetModeLabels[i].text = GetTargetModeLabel(targetModeValues[i]);
            targetModeLabels[i].color = active
                ? Color.white
                : new Color(1f, 0.91f, 0.68f, 1f);
        }
    }

    private static string GetTargetModeLabel(TargetSelectionMode mode)
    {
        if (mode == TargetSelectionMode.Fruits) return "FRUITS";
        if (mode == TargetSelectionMode.Vegetables) return "LÉGUMES";
        return "MIXTES";
    }

    private void ShowUnavailableVegetablesPopup()
    {
        if (lockedPopup == null)
            return;

        lockedPopupName.text = "AUCUN LÉGUME DISPONIBLE";
        lockedPopupCondition.text =
            "Débloquez au moins un légume avant d’activer ce mode. " +
            "Votre dernier mode valide est conservé.";
        lockedPopupProgress.text = "MODE INCHANGÉ";
        lockedPopupFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        lockedPopup.SetActive(true);
    }

    private static void CreateTargetModeIcons(
        RectTransform parent,
        TargetSelectionMode mode)
    {
        string firstPath = mode == TargetSelectionMode.Vegetables
            ? "Textures/Gameplay/Vegetables/vegetable_01_carrot"
            : "Textures/Gameplay/Fruits/fruit_00_apple_red";
        CreateTargetModeIcon(parent, firstPath,
            mode == TargetSelectionMode.Mixed ? 0.13f : 0.19f);

        if (mode == TargetSelectionMode.Mixed)
        {
            CreateTargetModeIcon(
                parent,
                "Textures/Gameplay/Vegetables/vegetable_01_carrot",
                0.24f);
        }
    }

    private static void CreateTargetModeIcon(
        RectTransform parent,
        string resourcePath,
        float anchorX)
    {
        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(parent, false);
        RawImage icon = iconObject.AddComponent<RawImage>();
        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        icon.texture = texture;
        icon.raycastTarget = false;

        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(anchorX, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(42f, 42f);

        AspectRatioFitter ratio = iconObject.AddComponent<AspectRatioFitter>();
        ratio.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
        ratio.aspectRatio = texture != null && texture.height > 0
            ? texture.width / (float)texture.height
            : 1f;
    }

    private void CreateLockedPopup()
    {
        lockedPopup = new GameObject("LockedItemPopup");
        lockedPopup.transform.SetParent(root.transform, false);
        Image dim = lockedPopup.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.78f);
        Stretch(dim.rectTransform);

        GameObject panelObject = new GameObject("Panel");
        panelObject.transform.SetParent(lockedPopup.transform, false);
        Image panel = panelObject.AddComponent<Image>();
        panel.color = new Color(0.20f, 0.09f, 0.035f, 0.99f);
        Outline outline = panelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.93f, 0.63f, 0.17f, 1f);
        outline.effectDistance = new Vector2(4f, -4f);
        RectTransform rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(720f, 480f);

        Text title = CreateText(rect, "Title", "OBJET VERROUILLÉ", 34,
            FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.28f, 1f));
        SetRect(title.rectTransform, 0.08f, 0.78f, 0.92f, 0.95f);
        lockedPopupName = CreateText(rect, "ItemName", "", 30, FontStyle.Bold,
            TextAnchor.MiddleCenter, Color.white);
        SetRect(lockedPopupName.rectTransform, 0.08f, 0.61f, 0.92f, 0.78f);
        lockedPopupCondition = CreateText(rect, "Condition", "", 23, FontStyle.Normal,
            TextAnchor.MiddleCenter, new Color(1f, 0.91f, 0.69f, 1f));
        SetRect(lockedPopupCondition.rectTransform, 0.08f, 0.40f, 0.92f, 0.61f);

        GameObject progressBgObj = new GameObject("ProgressBackground");
        progressBgObj.transform.SetParent(rect, false);
        Image progressBg = progressBgObj.AddComponent<Image>();
        progressBg.color = new Color(0.07f, 0.035f, 0.02f, 1f);
        SetRect(progressBg.rectTransform, 0.14f, 0.29f, 0.86f, 0.36f);
        GameObject fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(progressBgObj.transform, false);
        lockedPopupFill = fillObj.AddComponent<Image>();
        lockedPopupFill.color = new Color(0.35f, 0.78f, 0.16f, 1f);
        lockedPopupFill.rectTransform.anchorMin = Vector2.zero;
        lockedPopupFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        lockedPopupFill.rectTransform.offsetMin = Vector2.zero;
        lockedPopupFill.rectTransform.offsetMax = Vector2.zero;
        lockedPopupProgress = CreateText(progressBgObj.transform, "Progress", "0 / 1", 19,
            FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        Stretch(lockedPopupProgress.rectTransform);

        GameObject closeObj = new GameObject("CloseButton");
        closeObj.transform.SetParent(rect, false);
        Image closeImage = closeObj.AddComponent<Image>();
        closeImage.color = new Color(0.34f, 0.16f, 0.055f, 1f);
        Outline closeOutline = closeObj.AddComponent<Outline>();
        closeOutline.effectColor = new Color(0.93f, 0.63f, 0.17f, 1f);
        closeOutline.effectDistance = new Vector2(2f, -2f);
        SetRect(closeImage.rectTransform, 0.30f, 0.08f, 0.70f, 0.22f);
        Button close = closeObj.AddComponent<Button>();
        close.targetGraphic = closeImage;
        close.onClick.AddListener(HideLockedPopup);
        Text closeLabel = CreateText(closeImage.rectTransform, "Label", "FERMER", 22,
            FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        Stretch(closeLabel.rectTransform);
        lockedPopup.SetActive(false);
    }

    private void ShowLockedPopup(CollectionCategory category, int itemId)
    {
        if (lockedPopup == null || CollectionManager.Instance == null)
            return;
        CollectionItemData item = CollectionManager.Instance.GetItem(category, itemId);
        lockedPopupName.text = item != null ? item.Name : "OBJET";
        int current = 0;
        int required = 1;
        string condition = "Continuez votre progression pour débloquer cet objet.";
        if (category == CollectionCategory.Target)
        {
            condition = CollectionManager.Instance.GetTargetUnlockDescription(itemId);
            CollectionManager.Instance.GetTargetUnlockProgress(itemId, out current, out required);
        }
        else
        {
            RewardDefinition reward = FindRewardForItem(category, itemId);
            if (reward != null && RewardManager.Instance != null)
            {
                condition = reward.Description;
                current = RewardManager.Instance.GetProgress(reward.Id);
                required = reward.RequiredValue;
            }
        }
        required = Mathf.Max(1, required);
        current = Mathf.Clamp(current, 0, required);
        lockedPopupCondition.text = condition;
        lockedPopupProgress.text = current + " / " + required;
        lockedPopupFill.rectTransform.anchorMax = new Vector2(current / (float)required, 1f);
        lockedPopup.SetActive(true);
        PlayClick();
    }

    private void HideLockedPopup()
    {
        if (lockedPopup != null)
            lockedPopup.SetActive(false);
        PlayClick();
    }

    private void CreateScrollArea()
    {
        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(panelRect, false);

        Image viewportImage = viewportObject.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.08f);

        Outline viewportOutline = viewportObject.AddComponent<Outline>();
        viewportOutline.effectColor = Color.clear;
        viewportOutline.effectDistance = new Vector2(2f, -2f);

        Mask mask = viewportObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;

        RectTransform viewportRect = viewportImage.rectTransform;
        viewportRect.anchorMin = viewportRect.anchorMax = new Vector2(0.5f, 0.5f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.anchoredPosition = new Vector2(0f, -74f);
        viewportRect.sizeDelta = new Vector2(1380f, 500f);

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewportObject.transform, false);

        contentRect = contentObject.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;

        GridLayoutGroup grid = contentObject.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(22, 22, 24, 24);
        grid.spacing = new Vector2(18f, 20f);
        grid.cellSize = new Vector2(320f, 420f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;

        ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        collectionScrollRect = viewportObject.AddComponent<ScrollRect>();
        collectionScrollRect.viewport = viewportRect;
        collectionScrollRect.content = contentRect;
        collectionScrollRect.horizontal = false;
        collectionScrollRect.vertical = true;
        collectionScrollRect.movementType = ScrollRect.MovementType.Clamped;
        collectionScrollRect.scrollSensitivity = 42f;
    }


    private void CreateCloseButton()
    {
        GameObject buttonObject =
            new GameObject(
                "CloseButton"
            );

        buttonObject.transform.SetParent(
            panelRect,
            false
        );

        Image image =
            buttonObject.AddComponent<
                Image
            >();

        image.color = Color.clear;

        Outline outline =
            buttonObject.AddComponent<
                Outline
            >();

        outline.effectColor = Color.clear;

        outline.effectDistance =
            new Vector2(
                3f,
                -3f
            );

        RectTransform rect =
            image.rectTransform;

        rect.anchorMin =
            new Vector2(
                0.5f,
                0f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                0f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                0f
            );

        rect.anchoredPosition =
            new Vector2(
                0f,
                26f
            );

        rect.sizeDelta =
            new Vector2(
                320f,
                60f
            );

        Button button =
            buttonObject.AddComponent<
                Button
            >();

        button.targetGraphic =
            image;

        button.onClick.AddListener(
            Close
        );
    }

    private void SelectTab(
        int tabIndex)
    {
        currentTab =
            tabIndex == (int)CollectionTab.Arrow
            ? CollectionTab.Arrow
            : tabIndex == (int)CollectionTab.Target
                ? CollectionTab.Target
                : CollectionTab.Bow;

        lastScreenSize = Vector2.zero;
        UpdateResponsiveLayout();
        PlayClick();
        RebuildContent();
    }

    private void RebuildContent()
    {
        ClearContent();

        titleText.text = "COLLECTION";
        subtitleText.text =
            currentTab == CollectionTab.Arrow
            ? "CHOISISSEZ LE CARREAU À ÉQUIPER"
            : currentTab == CollectionTab.Target
                ? "FRUITS ET LÉGUMES DÉBLOQUÉS"
                : "CHOISISSEZ L’ARBALÈTE À ÉQUIPER";

        if (targetModeBar != null)
            targetModeBar.SetActive(currentTab == CollectionTab.Target);
        RefreshTargetModeButtons();

        for (int i = 0; i < tabButtons.Count; i++)
        {
            tabButtons[i].gameObject.SetActive(true);

            CollectionTab representedTab =
                i == 0
                ? CollectionTab.Bow
                : i == 1
                    ? CollectionTab.Arrow
                    : CollectionTab.Target;

            tabImages[i].color =
                representedTab == currentTab
                ? new Color(0.93f, 0.63f, 0.17f, 0.20f)
                : new Color(0f, 0f, 0f, 0.02f);
        }

        BuildCollectionItems();
    }

    private void BuildCollectionItems()
    {
        if (CollectionManager.Instance == null)
            return;

        CollectionCategory category =
            GetCurrentCategory();

        IReadOnlyList<CollectionItemData> items =
            CollectionManager.Instance.GetItems(
                category
            );

        for (int i = 0;
             i < items.Count;
             i++)
        {
            if (category == CollectionCategory.Target)
            {
                TargetSelectionMode mode =
                    CollectionManager.Instance.GetTargetSelectionMode();
                TargetType type =
                    CollectionManager.Instance.GetTargetType(items[i].Id);

                if ((mode == TargetSelectionMode.Fruits &&
                     type != TargetType.Fruit) ||
                    (mode == TargetSelectionMode.Vegetables &&
                     type != TargetType.Vegetable))
                {
                    continue;
                }
            }

            CreateCollectionCard(
                category,
                items[i]
            );
        }

        Canvas.ForceUpdateCanvases();
        if (collectionScrollRect != null)
        {
            collectionScrollRect.StopMovement();
            collectionScrollRect.verticalNormalizedPosition = 1f;
        }
    }


    private void CreateCollectionCard(
        CollectionCategory category,
        CollectionItemData item)
    {
        bool unlocked = CollectionManager.Instance.IsUnlocked(category, item.Id);
        bool equipped = category != CollectionCategory.Target &&
            CollectionManager.Instance.IsEquipped(category, item.Id);

        GameObject cardObject = CreateCardRoot("Item_" + item.Id, equipped);
        RectTransform cardRect = cardObject.GetComponent<RectTransform>();

        RewardDefinition linkedReward = FindRewardForItem(category, item.Id);

        // Ruban supérieur identique pour toutes les cartes.
        GameObject ribbonObject = new GameObject("NameRibbon");
        ribbonObject.transform.SetParent(cardRect, false);
        Image ribbon = ribbonObject.AddComponent<Image>();
        ribbon.color = equipped
            ? new Color(0.20f, 0.46f, 0.08f, 1f)
            : new Color(0.34f, 0.16f, 0.055f, 1f);
        Outline ribbonOutline = ribbonObject.AddComponent<Outline>();
        ribbonOutline.effectColor = new Color(0.93f, 0.63f, 0.17f, 1f);
        ribbonOutline.effectDistance = new Vector2(2f, -2f);
        SetRect(ribbon.rectTransform, 0.08f, 0.835f, 0.92f, 0.965f);

        Text name = CreateText(
            ribbon.rectTransform,
            "Name",
            item.Name.ToUpperInvariant(),
            21,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.91f, 0.69f, 1f));
        Stretch(name.rectTransform);

        // Cadre d'aperçu : carré pour les arbalètes, rectangle pour les carreaux.
        GameObject previewFrameObject = new GameObject("PreviewFrame");
        previewFrameObject.transform.SetParent(cardRect, false);
        Image previewFrame = previewFrameObject.AddComponent<Image>();
        previewFrame.color = new Color(0.18f, 0.085f, 0.035f, 0.96f);
        Outline previewOutline = previewFrameObject.AddComponent<Outline>();
        previewOutline.effectColor = new Color(0.55f, 0.35f, 0.12f, 0.90f);
        previewOutline.effectDistance = new Vector2(2f, -2f);

        if (category == CollectionCategory.Bow)
            SetRect(previewFrame.rectTransform, 0.16f, 0.35f, 0.84f, 0.80f);
        else if (category == CollectionCategory.Target)
        {
            RectTransform targetFrame = previewFrame.rectTransform;
            targetFrame.anchorMin = new Vector2(0.18f, 0.575f);
            targetFrame.anchorMax = new Vector2(0.82f, 0.575f);
            targetFrame.pivot = new Vector2(0.5f, 0.5f);
            targetFrame.offsetMin = Vector2.zero;
            targetFrame.offsetMax = Vector2.zero;
            AspectRatioFitter ratio =
                previewFrameObject.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            ratio.aspectRatio = 1f;
        }
        else
            SetRect(previewFrame.rectTransform, 0.08f, 0.47f, 0.92f, 0.73f);

        Texture2D preview = CollectionManager.Instance.LoadPreview(category, item.Id);
        CreatePreview(previewFrame.rectTransform, preview, unlocked, category);
        if (category == CollectionCategory.Target && preview == null)
        {
            Text placeholder = CreateText(
                previewFrame.rectTransform,
                "MissingTargetPreview",
                item.Name,
                18,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.78f, 0.66f, 0.46f, 1f));
            Stretch(placeholder.rectTransform);
        }

        // Badge de rareté harmonisé.
        GameObject rarityObject = new GameObject("RarityBadge");
        rarityObject.transform.SetParent(cardRect, false);
        Image rarityBackground = rarityObject.AddComponent<Image>();
        rarityBackground.color = new Color(0.24f, 0.10f, 0.035f, 0.96f);
        Outline rarityOutline = rarityObject.AddComponent<Outline>();
        rarityOutline.effectColor = CollectionManager.GetRarityColor(item.Rarity);
        rarityOutline.effectDistance = new Vector2(2f, -2f);
        SetRect(rarityBackground.rectTransform, 0.18f, 0.245f, 0.82f, 0.335f);

        Text rarity = CreateText(
            rarityBackground.rectTransform,
            "Rarity",
            "★ " + CollectionManager.GetRarityLabel(item.Rarity).ToUpperInvariant(),
            16,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            CollectionManager.GetRarityColor(item.Rarity));
        Stretch(rarity.rectTransform);

        if (category == CollectionCategory.Arrow)
        {
            Text effectText = CreateText(
                cardRect,
                "ArrowEffect",
                "EFFET : " + GetArrowEffectName(item.Id),
                15,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.17f, 0.36f, 0.50f, 1f));
            SetRect(effectText.rectTransform, 0.07f, 0.36f, 0.93f, 0.45f);
        }

        if (!unlocked && linkedReward != null && RewardManager.Instance != null)
        {
            Text unlockText = CreateText(
                cardRect,
                "UnlockCondition",
                linkedReward.Description + "\n" +
                Mathf.Min(RewardManager.Instance.GetProgress(linkedReward.Id), linkedReward.RequiredValue) +
                " / " + linkedReward.RequiredValue,
                14,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(0.35f, 0.25f, 0.16f, 1f));
            SetRect(unlockText.rectTransform, 0.06f, 0.105f, 0.94f, 0.235f);
            CreateProgressBar(cardRect, RewardManager.Instance.GetProgress01(linkedReward.Id));
        }

        string status = GetItemStatus(category, item, unlocked, equipped);

        GameObject actionObject = new GameObject("ActionButton");
        actionObject.transform.SetParent(cardRect, false);
        Image actionBackground = actionObject.AddComponent<Image>();
        actionBackground.color = equipped
            ? new Color(0.20f, 0.46f, 0.08f, 1f)
            : unlocked
                ? new Color(0.34f, 0.16f, 0.055f, 1f)
                : new Color(0.30f, 0.25f, 0.20f, 1f);
        Outline actionOutline = actionObject.AddComponent<Outline>();
        actionOutline.effectColor = new Color(0.93f, 0.63f, 0.17f, 1f);
        actionOutline.effectDistance = new Vector2(2f, -2f);
        SetRect(actionBackground.rectTransform, 0.12f, 0.025f, 0.88f, 0.145f);

        Text statusText = CreateText(
            actionBackground.rectTransform,
            "Status",
            status,
            18,
            FontStyle.Bold,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.91f, 0.69f, 1f));
        Stretch(statusText.rectTransform);

        Button button = cardObject.AddComponent<Button>();
        button.targetGraphic = cardObject.GetComponent<Image>();
        // Les cartes verrouillées restent cliquables afin d'afficher
        // la condition de déblocage dans le popup médiéval.
        button.interactable = true;
        button.onClick.AddListener(() => HandleCollectionItem(category, item.Id));
    }


    private void BuildRewards()
    {
        if (RewardManager.Instance == null)
            return;

        // Afficher toutes les récompenses encore à obtenir :
        // celles liées à la progression de rang et celles liées aux défis.
        IReadOnlyList<RewardDefinition> rewards =
            RewardManager.Instance.GetRewards();

        int visibleRewardCount = 0;

        for (int i = 0;
             i < rewards.Count;
             i++)
        {
            RewardDefinition reward =
                rewards[i];

            RewardState state =
                RewardManager.Instance.GetState(
                    reward.Id
                );

            // Une récompense déjà obtenue ne doit plus apparaître
            // dans le menu Récompenses.
            if (state == RewardState.Claimed)
                continue;

            visibleRewardCount++;

            GameObject cardObject =
                CreateCardRoot(
                    "Reward_" +
                    reward.Id,
                    state ==
                    RewardState.Available
                );

            RectTransform cardRect =
                cardObject.GetComponent<
                    RectTransform
                >();

            Texture2D preview =
                RewardManager.Instance.LoadRewardPreview(
                    reward.Id
                );

            CreatePreview(
                cardRect,
                preview,
                state !=
                    RewardState.Locked,
                CollectionCategory.Effect
            );

            Text name =
                CreateText(
                    cardRect,
                    "Name",
                    reward.Name,
                    20,
                    FontStyle.Bold,
                    TextAnchor.MiddleCenter,
                    state ==
                    RewardState.Available
                    ? new Color(
                        1f,
                        0.82f,
                        0.28f,
                        1f
                    )
                    : Color.white
                );

            SetRect(
                name.rectTransform,
                0.04f,
                0.82f,
                0.96f,
                0.98f
            );

            Text description =
                CreateText(
                    cardRect,
                    "Description",
                    reward.Description,
                    15,
                    FontStyle.Normal,
                    TextAnchor.MiddleCenter,
                    new Color(
                        0.72f,
                        0.78f,
                        0.86f,
                        1f
                    )
                );

            SetRect(
                description.rectTransform,
                0.06f,
                0.21f,
                0.94f,
                0.39f
            );

            CreateProgressBar(
                cardRect,
                RewardManager.Instance.GetProgress01(
                    reward.Id
                )
            );

            Text stateText =
                CreateText(
                    cardRect,
                    "State",
                    RewardManager.Instance.GetStateLabel(
                        reward.Id
                    ),
                    17,
                    FontStyle.Bold,
                    TextAnchor.MiddleCenter,
                    state ==
                    RewardState.Available
                    ? new Color(
                        1f,
                        0.82f,
                        0.28f,
                        1f
                    )
                    : Color.white
                );

            SetRect(
                stateText.rectTransform,
                0.05f,
                0.03f,
                0.95f,
                0.17f
            );

            Button button =
                cardObject.AddComponent<
                    Button
                >();

            button.targetGraphic =
                cardObject.GetComponent<
                    Image
                >();

            button.interactable =
                RewardManager.Instance.CanClaim(
                    reward.Id
                );

            button.onClick.AddListener(
                () =>
                {
                    HandleReward(
                        reward.Id
                    );
                }
            );
        }

        if (visibleRewardCount == 0 &&
            subtitleText != null)
        {
            subtitleText.text =
                "TOUTES LES RÉCOMPENSES ONT ÉTÉ RÉCUPÉRÉES";
        }
    }


    private GameObject CreateCardRoot(
        string name,
        bool highlighted)
    {
        GameObject cardObject = new GameObject(name);
        cardObject.transform.SetParent(contentRect, false);

        Image card = cardObject.AddComponent<Image>();
        card.color = highlighted
            ? new Color(0.93f, 0.78f, 0.49f, 1f)
            : new Color(0.78f, 0.66f, 0.46f, 1f);

        Outline outline = cardObject.AddComponent<Outline>();
        outline.effectColor = highlighted
            ? new Color(1f, 0.68f, 0.12f, 1f)
            : new Color(0.28f, 0.12f, 0.035f, 1f);
        outline.effectDistance = highlighted
            ? new Vector2(5f, -5f)
            : new Vector2(3f, -3f);

        Shadow depth = cardObject.AddComponent<Shadow>();
        depth.effectColor = new Color(0.025f, 0.012f, 0.005f, 0.82f);
        depth.effectDistance = new Vector2(8f, -10f);

        GameObject innerObject = new GameObject("InnerParchment");
        innerObject.transform.SetParent(cardObject.transform, false);
        Image inner = innerObject.AddComponent<Image>();
        inner.color = new Color(0.91f, 0.82f, 0.63f, 1f);
        inner.raycastTarget = false;
        SetRect(inner.rectTransform, 0.035f, 0.035f, 0.965f, 0.965f);
        innerObject.transform.SetAsFirstSibling();

        return cardObject;
    }



    private void CreatePreview(
        RectTransform parent,
        Texture2D texture,
        bool visible,
        CollectionCategory category)
    {
        GameObject previewObject = new GameObject("Preview");
        previewObject.transform.SetParent(parent, false);

        RawImage preview = previewObject.AddComponent<RawImage>();
        preview.texture = texture;
        preview.color = visible
            ? Color.white
            : new Color(0.18f, 0.18f, 0.18f, 1f);
        preview.raycastTarget = false;
        preview.uvRect = category == CollectionCategory.Target
            ? new Rect(0f, 0f, 1f, 1f)
            : GetVisibleUvRect(texture);

        RectTransform previewRect = preview.rectTransform;
        previewRect.pivot = new Vector2(0.5f, 0.5f);

        if (category == CollectionCategory.Target)
        {
            previewRect.anchorMin = Vector2.zero;
            previewRect.anchorMax = Vector2.one;
            previewRect.offsetMin = new Vector2(12f, 12f);
            previewRect.offsetMax = new Vector2(-12f, -12f);

            AspectRatioFitter preserveAspect =
                previewObject.AddComponent<AspectRatioFitter>();
            preserveAspect.aspectMode =
                AspectRatioFitter.AspectMode.FitInParent;
            preserveAspect.aspectRatio = texture != null && texture.height > 0
                ? texture.width / (float)texture.height
                : 1f;
        }
        else
        {
            previewRect.anchorMin = previewRect.anchorMax =
                new Vector2(0.5f, 0.5f);
            previewRect.anchoredPosition = Vector2.zero;
        }

        // Le contenant d'arbalète reste strictement carré.
        // Le contenant de carreau reste strictement rectangulaire horizontal.
        if (category != CollectionCategory.Target)
        {
            previewRect.sizeDelta = category == CollectionCategory.Bow
                ? new Vector2(188f, 188f)
                : new Vector2(242f, 96f);
        }

        if (!visible)
        {
            Text lockText = CreateText(
                parent,
                "Lock",
                "VERROUILLÉ",
                17,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.90f, 0.28f, 0.16f, 1f));
            Stretch(lockText.rectTransform);
        }
    }



    private void CreateProgressBar(
        RectTransform parent,
        float progress)
    {
        GameObject backgroundObject = new GameObject("ProgressBackground");
        backgroundObject.transform.SetParent(parent, false);

        Image background = backgroundObject.AddComponent<Image>();
        background.color = new Color(0.20f, 0.11f, 0.055f, 1f);
        SetRect(background.rectTransform, 0.14f, 0.155f, 0.86f, 0.185f);

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(backgroundObject.transform, false);

        Image fill = fillObject.AddComponent<Image>();
        fill.color = new Color(0.35f, 0.65f, 0.14f, 1f);

        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
    }


    private string GetItemStatus(
        CollectionCategory category,
        CollectionItemData item,
        bool unlocked,
        bool equipped)
    {
        if (category == CollectionCategory.Target && unlocked)
            return "DÉBLOQUÉ";

        if (equipped)
            return "ÉQUIPÉ";

        if (unlocked)
            return "TOUCHER POUR ÉQUIPER";

        RewardDefinition reward = FindRewardForItem(category, item.Id);
        if (reward == null || RewardManager.Instance == null)
            return "VERROUILLÉ";

        return RewardManager.Instance.CanClaim(reward.Id)
            ? "TOUCHER POUR DÉBLOQUER"
            : "PROGRESSION EN COURS";
    }

    private RewardDefinition FindRewardForItem(
        CollectionCategory category,
        int itemId)
    {
        if (RewardManager.Instance == null)
            return null;

        IReadOnlyList<RewardDefinition> rewards =
            RewardManager.Instance.GetRewards();

        for (int i = 0; i < rewards.Count; i++)
        {
            RewardDefinition reward = rewards[i];
            if (reward.Category == category &&
                reward.CollectionItemId == itemId)
            {
                return reward;
            }
        }

        return null;
    }

    private string GetArrowEffectName(int arrowId)
    {
        switch (arrowId)
        {
            case 1: return "FEU";
            case 2: return "GLACE";
            case 3: return "POISON";
            default: return "ÉTINCELLE";
        }
    }

    private int GetArrowEffectId(int arrowId)
    {
        switch (arrowId)
        {
            case 1: return 3;
            case 2: return 1;
            case 3: return 2;
            default: return 0;
        }
    }

    private void HandleCollectionItem(
        CollectionCategory category,
        int itemId)
    {
        if (CollectionManager.Instance == null)
            return;

        if (!CollectionManager.Instance.IsUnlocked(category, itemId))
        {
            RewardDefinition reward = FindRewardForItem(category, itemId);
            if (category != CollectionCategory.Target &&
                reward != null &&
                RewardManager.Instance != null &&
                RewardManager.Instance.CanClaim(reward.Id))
            {
                RewardManager.Instance.Claim(reward.Id, false);
            }
            else
            {
                ShowLockedPopup(category, itemId);
                return;
            }
        }

        if (category == CollectionCategory.Target)
        {
            PlayClick();
            return;
        }

        CollectionManager.Instance.Equip(category, itemId);

        // Les effets ne sont plus choisis séparément : chaque carreau équipe
        // automatiquement son effet associé.
        if (category == CollectionCategory.Arrow)
        {
            int effectId = GetArrowEffectId(itemId);
            CollectionManager.Instance.Unlock(CollectionCategory.Effect, effectId, true);
        }

        PlayClick();
        RebuildContent();
        RefreshCurrency();
    }

    private void HandleReward(
        int rewardId)
    {
        if (RewardManager.Instance == null)
            return;

        if (RewardManager.Instance.CanClaim(
                rewardId))
        {
            RewardManager.Instance.Claim(
                rewardId,
                false
            );

            PlayClick();
            RebuildContent();
            RefreshCurrency();
        }
    }

    private void RefreshCurrency()
    {
        SaveData save =
            GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();

        int coins =
            save != null
            ? Mathf.Max(
                0,
                save.coins
            )
            : 0;

        currencyText.text =
            coins +
            " PIÈCES";
    }

    private void ClearContent()
    {
        for (int i =
                 contentRect.childCount - 1;
             i >= 0;
             i--)
        {
            Destroy(
                contentRect
                    .GetChild(i)
                    .gameObject
            );
        }
    }

    private CollectionCategory GetCurrentCategory()
    {
        switch (currentTab)
        {
            case CollectionTab.Bow:
                return
                    CollectionCategory.Bow;

            case CollectionTab.Arrow:
                return
                    CollectionCategory.Arrow;

            case CollectionTab.Effect:
                return CollectionCategory.Effect;

            case CollectionTab.Target:
                return CollectionCategory.Target;

            default:
                return
                    CollectionCategory.Bow;
        }
    }


    private void UpdateResponsiveLayout()
    {
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        if (screen == lastScreenSize)
            return;

        lastScreenSize = screen;

        // Comme l'artwork Personnages, toute la composition 1920 x 1080 est
        // réduite uniformément de 10 %. Aucun enfant n'est redimensionné seul.
        panelRect.sizeDelta = new Vector2(1920f, 1080f);
        panelRect.localScale = new Vector3(PanelScale, PanelScale, 1f);

        const float tabWidth = 350f;
        const float tabGap = 58f;

        for (int i = 0; i < tabButtons.Count; i++)
        {
            RectTransform tab = tabButtons[i].GetComponent<RectTransform>();
            tab.anchorMin = tab.anchorMax = new Vector2(0.5f, 1f);
            tab.pivot = new Vector2(0.5f, 1f);
            tab.sizeDelta = new Vector2(tabWidth, 88f);
            tab.anchoredPosition = new Vector2(
                (i - 1) * (tabWidth + tabGap),
                -214f);
        }

        if (targetModeBar != null)
        {
            RectTransform bar = targetModeBar.GetComponent<RectTransform>();
            float modeBarWidth = 900f;
            const float modeGap = 18f;
            float modeWidth = (modeBarWidth - modeGap * 2f) / 3f;
            bar.sizeDelta = new Vector2(modeBarWidth, 60f);
            bar.anchoredPosition = new Vector2(0f, -304f);

            for (int i = 0; i < targetModeImages.Count; i++)
            {
                RectTransform modeRect = targetModeImages[i].rectTransform;
                modeRect.sizeDelta = new Vector2(modeWidth, 56f);
                modeRect.anchoredPosition = new Vector2(
                    i * (modeWidth + modeGap), 0f);
            }
        }

        Transform viewport = panelRect.Find("Viewport");
        if (viewport != null)
        {
            RectTransform viewportRect = viewport as RectTransform;
            bool targets = currentTab == CollectionTab.Target;
            viewportRect.sizeDelta = new Vector2(1210f, targets ? 470f : 535f);
            viewportRect.anchoredPosition = new Vector2(0f, targets ? -118f : -83f);

            GridLayoutGroup grid = contentRect.GetComponent<GridLayoutGroup>();
            float available =
                viewportRect.sizeDelta.x -
                grid.padding.left -
                grid.padding.right -
                grid.spacing.x * 3f;

            grid.cellSize = new Vector2(available / 4f, targets ? 390f : 420f);
        }
    }


    private void UpdateSafeArea()
    {
        Rect safe =
            Screen.safeArea;

        if (safe ==
            lastSafeArea)
        {
            return;
        }

        lastSafeArea =
            safe;

        float width =
            Mathf.Max(
                1f,
                Screen.width
            );

        float height =
            Mathf.Max(
                1f,
                Screen.height
            );

        Vector2 min =
            safe.position;

        Vector2 max =
            safe.position +
            safe.size;

        min.x /= width;
        min.y /= height;
        max.x /= width;
        max.y /= height;

        safeAreaRect.anchorMin =
            min;

        safeAreaRect.anchorMax =
            max;

        safeAreaRect.offsetMin =
            Vector2.zero;

        safeAreaRect.offsetMax =
            Vector2.zero;

        lastScreenSize =
            Vector2.zero;
    }

    private static Color GetActiveTabColor()
    {
        return new Color(
            0.34f,
            0.16f,
            0.055f,
            1f
        );
    }

    private static Color GetInactiveTabColor()
    {
        return new Color(
            0.12f,
            0.055f,
            0.025f,
            1f
        );
    }

    private static Color GetTargetModeColor(
        TargetSelectionMode mode,
        bool active)
    {
        if (!active)
            return GetInactiveTabColor();

        switch (mode)
        {
            case TargetSelectionMode.Fruits:
                return new Color(0.15f, 0.18f, 0.045f, 1f);

            case TargetSelectionMode.Vegetables:
                return new Color(0.24f, 0.105f, 0.025f, 1f);

            default:
                return new Color(0.19f, 0.075f, 0.17f, 1f);
        }
    }

    private static Color GetTargetModeAccentColor(TargetSelectionMode mode)
    {
        if (mode == TargetSelectionMode.Fruits)
            return new Color(0.36f, 0.78f, 0.20f, 1f);
        if (mode == TargetSelectionMode.Vegetables)
            return new Color(0.92f, 0.43f, 0.10f, 1f);
        return new Color(0.66f, 0.30f, 0.78f, 1f);
    }

    private static Text CreateText(
        Transform parent,
        string name,
        string value,
        int fontSize,
        FontStyle style,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject =
            new GameObject(
                name
            );

        textObject.transform.SetParent(
            parent,
            false
        );

        Text text =
            textObject.AddComponent<
                Text
            >();

        text.text =
            value;

        text.font =
            Resources.GetBuiltinResource<
                Font
            >(
                "LegacyRuntime.ttf"
            );

        text.fontSize =
            fontSize;

        text.fontStyle =
            style;

        text.alignment =
            alignment;

        text.color =
            color;

        text.raycastTarget =
            false;

        return text;
    }

    private static Rect GetVisibleUvRect(Texture2D texture)
    {
        if (texture == null || !texture.isReadable)
            return new Rect(0f, 0f, 1f, 1f);

        try
        {
            Color32[] pixels = texture.GetPixels32();
            int width = texture.width;
            int height = texture.height;
            int minX = width;
            int minY = height;
            int maxX = -1;
            int maxY = -1;

            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[row + x].a <= 8)
                        continue;

                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < minX || maxY < minY)
                return new Rect(0f, 0f, 1f, 1f);

            const float padding = 0.035f;
            float xMin = Mathf.Clamp01((float)minX / width - padding);
            float yMin = Mathf.Clamp01((float)minY / height - padding);
            float xMax = Mathf.Clamp01((float)(maxX + 1) / width + padding);
            float yMax = Mathf.Clamp01((float)(maxY + 1) / height + padding);

            return new Rect(
                xMin,
                yMin,
                Mathf.Max(0.001f, xMax - xMin),
                Mathf.Max(0.001f, yMax - yMin)
            );
        }
        catch (UnityException)
        {
            return new Rect(0f, 0f, 1f, 1f);
        }
    }

    private static void SetRect(
        RectTransform rect,
        float minX,
        float minY,
        float maxX,
        float maxY)
    {
        rect.anchorMin =
            new Vector2(
                minX,
                minY
            );

        rect.anchorMax =
            new Vector2(
                maxX,
                maxY
            );

        rect.offsetMin =
            Vector2.zero;

        rect.offsetMax =
            Vector2.zero;
    }

    private static void Stretch(
        RectTransform rect)
    {
        rect.anchorMin =
            Vector2.zero;

        rect.anchorMax =
            Vector2.one;

        rect.offsetMin =
            Vector2.zero;

        rect.offsetMax =
            Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject eventSystem =
            new GameObject(
                "EventSystem"
            );

        eventSystem.AddComponent<
            EventSystem
        >();

        eventSystem.AddComponent<
            StandaloneInputModule
        >();

        DontDestroyOnLoad(
            eventSystem
        );
    }

    private static void PlayClick()
    {
        if (AudioController.Instance != null)
        {
            AudioController.Instance.PlayClick();
            return;
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClick();
    }
}
