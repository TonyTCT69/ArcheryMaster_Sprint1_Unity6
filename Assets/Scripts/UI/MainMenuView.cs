using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MainMenuView : MonoBehaviour
{
    public GameObject Root { get; private set; }
    public CanvasGroup CanvasGroup { get; private set; }
    public RectTransform BackgroundRect { get; private set; }
    public RectTransform LogoRect { get; private set; }
    public RectTransform CoinsPanelRect { get; private set; }
    public CanvasGroup LoadingGroup { get; private set; }
    public RectTransform LoadingSpinnerRect { get; private set; }
    public RectTransform CanvasRect { get; private set; }
    public RectTransform SafeAreaRect
    {
        get;
        private set;
    }

    public bool HasJustBecomeVisible { get; private set; }

    private RectTransform safeAreaRect;
    private Rect lastSafeArea;
    private Vector2 lastScreenSize;
    private bool wasVisible;

    private Texture2D backgroundTexture;
    private Texture2D logoTexture;
    private Sprite coinSprite;

    private Text coinsValueText;
    private Text expValueText;
    private Text rankValueText;
    private Image expBarFill;
    private int displayedCoins = -1;
    private int displayedXp = -1;
    private int displayedRank = -1;
    private GameManager subscribedGameManager;

    private void OnEnable()
    {
        SubscribeToSaveChanges();
        RefreshToolbar();
    }

    private void OnDisable()
    {
        UnsubscribeFromSaveChanges();
    }

    public void Build()
    {
        LoadAssets();
        EnsureEventSystem();
        EnsureMenuCamera();

        Root = new GameObject("MainMenuCanvasRoot");
        Root.transform.SetParent(transform, false);

        CanvasRect =
            Root.AddComponent<RectTransform>();

        Canvas canvas = Root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = Root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f,1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        Root.AddComponent<GraphicRaycaster>();

        CanvasGroup = Root.AddComponent<CanvasGroup>();
        CanvasGroup.alpha = 1f;
        CanvasGroup.interactable = true;
        CanvasGroup.blocksRaycasts = true;

        CreateBackground();
        CreateReadabilityOverlay();
        CreateSafeArea();
        CreateLogo();
        CreateToolbar();
        CreateLoadingOverlay();

        UpdateSafeArea();
        UpdateResponsiveLayout();
        SubscribeToSaveChanges();
        RefreshToolbar();
    }

    public void SetVisible(bool visible)
    {
        HasJustBecomeVisible = false;

        if (Root == null)
            return;

        if (Root.activeSelf != visible)
            Root.SetActive(visible);

        if (visible)
        {
            EnsureEventSystem();

            if (!wasVisible)
                HasJustBecomeVisible = true;

            CanvasGroup.alpha = 1f;
            CanvasGroup.interactable = true;
            CanvasGroup.blocksRaycasts = true;

            ShowLoading(
                false
            );
        }

        wasVisible = visible;

        if (!visible)
            return;

        UpdateSafeArea();
        UpdateResponsiveLayout();
        RefreshToolbar();
    }

    public void ShowLoading(bool visible)
    {
        if (LoadingGroup == null)
            return;

        LoadingGroup.alpha = visible ? 1f : 0f;
        LoadingGroup.blocksRaycasts = visible;
    }

    public void ClearSelectedButton()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(
                null
            );
        }
    }

    private void LoadAssets()
    {
        backgroundTexture = Resources.Load<Texture2D>("Textures/Menu/MainMenuBackground");
        logoTexture = Resources.Load<Texture2D>("Textures/Menu/MainTitlePanel");
        coinSprite = Resources.Load<Sprite>(
            "Textures/UI/Icons/icon_coin"
        );

        ConfigureTexture(backgroundTexture);
        ConfigureTexture(logoTexture);
    }

    private void CreateBackground()
    {
        GameObject go = new GameObject("Background");
        go.transform.SetParent(Root.transform,false);

        RawImage image = go.AddComponent<RawImage>();
        image.texture = backgroundTexture;
        image.raycastTarget = false;

        BackgroundRect = image.rectTransform;
        Stretch(BackgroundRect);

        AspectRatioFitter fitter = go.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio =
            backgroundTexture != null
            ? backgroundTexture.width/(float)backgroundTexture.height
            : 19.5f/9f;
    }

    private void CreateReadabilityOverlay()
    {
        GameObject overlay =
            new GameObject(
                "ReadabilityOverlay"
            );

        overlay.transform.SetParent(
            Root.transform,
            false
        );

        Image image =
            overlay.AddComponent<
                Image
            >();

        image.raycastTarget =
            false;

        image.color =
            new Color(
                0f,
                0f,
                0f,
                0.16f
            );

        Stretch(
            image.rectTransform
        );
    }

    private void CreateSafeArea()
    {
        GameObject go = new GameObject("SafeArea");
        go.transform.SetParent(Root.transform,false);

        safeAreaRect = go.AddComponent<RectTransform>();
        SafeAreaRect = safeAreaRect;
        Stretch(safeAreaRect);
        lastSafeArea = new Rect(-1f,-1f,-1f,-1f);
    }

    private void CreateLogo()
    {
        GameObject go = new GameObject("Logo");
        go.transform.SetParent(safeAreaRect,false);

        RawImage image = go.AddComponent<RawImage>();
        image.texture = logoTexture;
        image.raycastTarget = false;

        LogoRect = image.rectTransform;
        LogoRect.anchorMin = new Vector2(0.5f,1f);
        LogoRect.anchorMax = new Vector2(0.5f,1f);
        LogoRect.pivot = new Vector2(0.5f,1f);
    }

    private void CreateToolbar()
    {
        GameObject panel = new GameObject("MainMenuToolbar");

        panel.transform.SetParent(
            safeAreaRect,
            false
        );

        Image background =
            panel.AddComponent<Image>();

        background.color = FruitGardenUITheme.OrchardBrown;

        background.raycastTarget =
            false;

        CoinsPanelRect =
            background.rectTransform;

        CoinsPanelRect.anchorMin = new Vector2(1f,1f);
        CoinsPanelRect.anchorMax = new Vector2(1f,1f);
        CoinsPanelRect.pivot = new Vector2(1f,1f);

        Outline border =
            panel.AddComponent<Outline>();

        border.effectColor = FruitGardenUITheme.RipeGold;

        border.effectDistance =
            new Vector2(
                2f,
                -2f
            );

        HorizontalLayoutGroup toolbarLayout = panel.AddComponent<HorizontalLayoutGroup>();
        toolbarLayout.padding = new RectOffset(18,18,12,12);
        toolbarLayout.spacing = 18f;
        toolbarLayout.childAlignment = TextAnchor.MiddleCenter;
        toolbarLayout.childControlWidth = true;
        toolbarLayout.childControlHeight = true;
        toolbarLayout.childForceExpandWidth = false;
        toolbarLayout.childForceExpandHeight = true;

        GameObject coinsGroup = CreateGroup(panel.transform,"CoinsGroup",210f);
        ConfigureHorizontal(coinsGroup,8f);

        GameObject iconObject = new GameObject("CoinIcon");

        iconObject.transform.SetParent(
            coinsGroup.transform,
            false
        );

        Image icon = iconObject.AddComponent<Image>();
        icon.sprite = coinSprite;
        icon.preserveAspect = true;

        icon.raycastTarget =
            false;

        LayoutElement iconLayout = iconObject.AddComponent<LayoutElement>();
        iconLayout.preferredWidth = 58f;
        iconLayout.preferredHeight = 58f;

        GameObject valueObject =
            new GameObject(
                "Value"
            );

        valueObject.transform.SetParent(coinsGroup.transform,false);

        coinsValueText =
            valueObject.AddComponent<Text>();

        coinsValueText.text =
            "0";

        coinsValueText.font =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        coinsValueText.fontSize =
            32;

        coinsValueText.fontStyle =
            FontStyle.Bold;

        coinsValueText.alignment =
            TextAnchor.MiddleLeft;

        coinsValueText.color =
            new Color(
                1f,
                0.84f,
                0.28f,
                1f
            );

        coinsValueText.raycastTarget =
            false;

        LayoutElement valueLayout = valueObject.AddComponent<LayoutElement>();
        valueLayout.preferredWidth = 125f;

        GameObject expGroup = CreateGroup(panel.transform,"ExpGroup",300f);
        VerticalLayoutGroup expLayout = expGroup.AddComponent<VerticalLayoutGroup>();
        expLayout.spacing = 3f;
        expLayout.childAlignment = TextAnchor.MiddleCenter;
        expLayout.childControlWidth = true;
        expLayout.childControlHeight = true;
        expLayout.childForceExpandWidth = true;
        expLayout.childForceExpandHeight = false;

        expValueText = CreateToolbarText(expGroup.transform,"ExpLabel",25,TextAnchor.MiddleCenter);
        LayoutElement expTextLayout = expValueText.gameObject.AddComponent<LayoutElement>();
        expTextLayout.preferredHeight = 31f;

        GameObject barBackgroundObject = new GameObject("ExpBarBackground");
        barBackgroundObject.transform.SetParent(expGroup.transform,false);
        Image barBackground = barBackgroundObject.AddComponent<Image>();
        barBackground.color = new Color(0.025f,0.035f,0.045f,1f);
        barBackground.raycastTarget = false;
        Outline barBorder = barBackgroundObject.AddComponent<Outline>();
        barBorder.effectColor = new Color(0.88f,0.58f,0.12f,1f);
        barBorder.effectDistance = new Vector2(2f,-2f);
        LayoutElement barLayout = barBackgroundObject.AddComponent<LayoutElement>();
        barLayout.preferredHeight = 24f;

        GameObject fillObject = new GameObject("ExpBarFill");
        fillObject.transform.SetParent(barBackgroundObject.transform,false);
        expBarFill = fillObject.AddComponent<Image>();
        expBarFill.sprite = CreateRuntimeUiSprite();
        expBarFill.color = FruitGardenUITheme.LeafGreen;
        expBarFill.type = Image.Type.Filled;
        expBarFill.fillMethod = Image.FillMethod.Horizontal;
        expBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        expBarFill.fillAmount = 0f;
        expBarFill.raycastTarget = false;
        RectTransform fillRect = expBarFill.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4f,4f);
        fillRect.offsetMax = new Vector2(-4f,-4f);

        GameObject rankGroup = CreateGroup(panel.transform,"RankGroup",190f);
        ConfigureHorizontal(rankGroup,8f);
        GameObject rankIconObject = new GameObject("RankIcon");
        rankIconObject.transform.SetParent(rankGroup.transform,false);
        Image rankIcon = rankIconObject.AddComponent<Image>();
        rankIcon.color = new Color(0.96f,0.68f,0.16f,1f);
        rankIcon.raycastTarget = false;
        Outline rankOutline = rankIconObject.AddComponent<Outline>();
        rankOutline.effectColor = new Color(0.28f,0.12f,0.015f,1f);
        rankOutline.effectDistance = new Vector2(2f,-2f);
        LayoutElement rankIconLayout = rankIconObject.AddComponent<LayoutElement>();
        rankIconLayout.preferredWidth = 42f;
        rankIconLayout.preferredHeight = 42f;
        rankValueText = CreateToolbarText(rankGroup.transform,"RankLevelText",27,TextAnchor.MiddleLeft);
        rankValueText.fontStyle = FontStyle.Bold;
        LayoutElement rankTextLayout = rankValueText.gameObject.AddComponent<LayoutElement>();
        rankTextLayout.preferredWidth = 125f;
    }

    public void RefreshToolbar()
    {
        RefreshToolbar(true);
    }

    private void RefreshToolbar(bool force)
    {
        if (coinsValueText == null || expValueText == null ||
            rankValueText == null || expBarFill == null)
            return;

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

        int xp = save != null ? Mathf.Max(0,save.playerXp) : 0;
        int rank = save != null ? Mathf.Max(1,save.playerRank) : 1;
        int requiredXp = GameServicesV2.IsInitialized
            ? GameServicesV2.Progression.GetRequiredExperience(rank)
            : 250 + Mathf.Max(0,rank - 1) * 90;
        requiredXp = Mathf.Max(0,requiredXp);

        if (!force &&
            coins == displayedCoins &&
            xp == displayedXp &&
            rank == displayedRank)
        {
            return;
        }

        displayedCoins =
            coins;
        displayedXp = xp;
        displayedRank = rank;

        coinsValueText.text =
            coins.ToString();
        expValueText.text = "EXP " + xp + " / " + requiredXp;
        expBarFill.fillAmount = requiredXp > 0
            ? Mathf.Clamp01(xp / (float)requiredXp)
            : 0f;
        rankValueText.text = "RANG " + rank;

#if UNITY_EDITOR
        Debug.Log(
            "[Toolbar] Coins source = SaveData.coins = " + coins +
            "; Current XP = SaveData.playerXp = " + xp +
            "; XP required = " + requiredXp +
            "; Rank = SaveData.playerRank = " + rank +
            "; Refresh called from = " +
            (force ? "Build/visibility/manual" : "GameManager.SaveChanged") +
            "; Save loaded = " + (save != null) +
            "; Coin text = " + coinsValueText.text +
            "; EXP text = " + expValueText.text +
            "; Rank text = " + rankValueText.text +
            "; fillAmount = " + expBarFill.fillAmount.ToString("F4")
        );
#endif

    }

    private void SubscribeToSaveChanges()
    {
        GameManager manager = GameManager.Instance;

        if (manager == null || manager == subscribedGameManager)
            return;

        UnsubscribeFromSaveChanges();
        subscribedGameManager = manager;
        subscribedGameManager.SaveChanged += HandleSaveChanged;
    }

    private void UnsubscribeFromSaveChanges()
    {
        if (subscribedGameManager == null)
            return;

        subscribedGameManager.SaveChanged -= HandleSaveChanged;
        subscribedGameManager = null;
    }

    private void HandleSaveChanged(SaveData save)
    {
        RefreshToolbar(false);
    }

    private static GameObject CreateGroup(Transform parent,string name,float width)
    {
        GameObject group = new GameObject(name);
        group.transform.SetParent(parent,false);
        LayoutElement layout = group.AddComponent<LayoutElement>();
        layout.preferredWidth = width;
        layout.flexibleWidth = 0f;
        return group;
    }

    private static HorizontalLayoutGroup ConfigureHorizontal(GameObject group,float spacing)
    {
        HorizontalLayoutGroup layout = group.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = spacing;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        return layout;
    }

    private static Text CreateToolbarText(
        Transform parent,string name,int size,TextAnchor alignment)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent,false);
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = new Color(1f,0.88f,0.62f,1f);
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    private static Sprite CreateRuntimeUiSprite()
    {
        return Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0f,0f,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),
            new Vector2(0.5f,0.5f),
            100f
        );
    }

    private void CreateLoadingOverlay()
    {
        GameObject overlay =
            new GameObject(
                "LoadingOverlay"
            );

        overlay.transform.SetParent(
            Root.transform,
            false
        );

        Image background =
            overlay.AddComponent<
                Image
            >();

        background.color =
            new Color(
                0f,
                0f,
                0f,
                0.72f
            );

        Stretch(
            background.rectTransform
        );

        LoadingGroup =
            overlay.AddComponent<
                CanvasGroup
            >();

        LoadingGroup.alpha = 0f;
        LoadingGroup.interactable = false;
        LoadingGroup.blocksRaycasts = false;

        GameObject spinnerObject =
            new GameObject(
                "Spinner"
            );

        spinnerObject.transform.SetParent(
            overlay.transform,
            false
        );

        Image spinner =
            spinnerObject.AddComponent<
                Image
            >();

        spinner.color =
            new Color(
                1f,
                0.78f,
                0.24f,
                1f
            );

        spinner.raycastTarget =
            false;

        LoadingSpinnerRect =
            spinner.rectTransform;

        LoadingSpinnerRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        LoadingSpinnerRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        LoadingSpinnerRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        LoadingSpinnerRect.sizeDelta =
            new Vector2(
                54f,
                54f
            );

        LoadingSpinnerRect.anchoredPosition =
            new Vector2(
                0f,
                46f
            );

        GameObject labelObject =
            new GameObject(
                "Label"
            );

        labelObject.transform.SetParent(
            overlay.transform,
            false
        );

        Text label =
            labelObject.AddComponent<
                Text
            >();

        label.text =
            "CHARGEMENT...";

        label.font =
            Resources.GetBuiltinResource<
                Font
            >(
                "LegacyRuntime.ttf"
            );

        label.fontSize = 38;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;

        RectTransform labelRect =
            label.rectTransform;

        labelRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        labelRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        labelRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        labelRect.sizeDelta =
            new Vector2(
                520f,
                86f
            );

        labelRect.anchoredPosition =
            new Vector2(
                0f,
                -38f
            );
    }

    private void UpdateSafeArea()
    {
        if (safeAreaRect == null)
            return;

        Rect safe = Screen.safeArea;

        if (safe == lastSafeArea)
            return;

        lastSafeArea = safe;

        float width = Mathf.Max(1f,Screen.width);
        float height = Mathf.Max(1f,Screen.height);

        Vector2 min = safe.position;
        Vector2 max = safe.position + safe.size;

        min.x /= width;
        min.y /= height;
        max.x /= width;
        max.y /= height;

        safeAreaRect.anchorMin = min;
        safeAreaRect.anchorMax = max;
        safeAreaRect.offsetMin = Vector2.zero;
        safeAreaRect.offsetMax = Vector2.zero;
    }

    private void UpdateResponsiveLayout()
    {
        Vector2 screen = new Vector2(Screen.width,Screen.height);

        if (screen == lastScreenSize)
            return;

        lastScreenSize = screen;

        float aspect =
            Screen.height > 0
            ? Screen.width/(float)Screen.height
            : 16f/9f;

        bool veryWide = aspect >= 2f;
        bool tabletLike = aspect <= 1.65f;

        float logoWidth =
            veryWide
            ? 760f
            : tabletLike
                ? 680f
                : 720f;

        float logoAspect =
            logoTexture != null && logoTexture.height > 0
            ? logoTexture.width/(float)logoTexture.height
            : 1812f/868f;

        LogoRect.sizeDelta =
            new Vector2(
                logoWidth,
                logoWidth/logoAspect
            );

        LogoRect.anchoredPosition =
            new Vector2(
                0f,
                veryWide
                ? -16f
                : -20f
            );

        float toolbarScale = tabletLike ? 0.64f : veryWide ? 0.78f : 0.70f;
        CoinsPanelRect.sizeDelta = new Vector2(772f,94f);
        CoinsPanelRect.localScale = Vector3.one * toolbarScale;
        CoinsPanelRect.anchoredPosition = new Vector2(-32f,-28f);

    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
        DontDestroyOnLoad(go);
    }

    private static void EnsureMenuCamera()
    {
        if (Camera.main != null)
            return;

        GameObject go = new GameObject("MainMenuCamera");
        Camera camera = go.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.cullingMask = 0;
        camera.depth = -100f;
        camera.orthographic = true;
        go.tag = "MainCamera";
        DontDestroyOnLoad(go);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void ConfigureTexture(Texture2D texture)
    {
        if (texture == null)
            return;

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 0;
    }
}
