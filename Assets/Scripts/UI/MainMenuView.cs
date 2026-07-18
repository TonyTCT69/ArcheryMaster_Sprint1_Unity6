using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MainMenuView : MonoBehaviour
{
    public GameObject Root { get; private set; }
    public CanvasGroup CanvasGroup { get; private set; }
    public RectTransform BackgroundRect { get; private set; }
    public RectTransform LogoRect { get; private set; }
    public RectTransform PlayRect { get; private set; }
    public RectTransform ProfileRect { get; private set; }
    public RectTransform SettingsRect { get; private set; }
    public RectTransform QuitRect { get; private set; }
    public RectTransform RewardsRect { get; private set; }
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
    private Texture2D playTexture;
    private Texture2D settingsTexture;
    private Texture2D profileTexture;
    private Texture2D quitTexture;
    private Texture2D rewardsTexture;
    private Texture2D coinTexture;

    private Text coinsValueText;
    private int displayedCoins = -1;
    private float nextCoinsRefresh;

    public void Build(
        UnityEngine.Events.UnityAction playAction,
        UnityEngine.Events.UnityAction profileAction,
        UnityEngine.Events.UnityAction settingsAction,
        UnityEngine.Events.UnityAction quitAction,
        UnityEngine.Events.UnityAction rewardsAction)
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
        CreateButtons(
            playAction,
            profileAction,
            settingsAction,
            quitAction,
            rewardsAction
        );

        CreateCoinsDisplay();
        CreateLoadingOverlay();

        UpdateSafeArea();
        UpdateResponsiveLayout();
        RefreshCoins(true);
    }

    private void Update()
    {
        if (Root == null ||
            !Root.activeSelf)
        {
            return;
        }

        if (CoinsPanelRect != null)
        {
            CoinsPanelRect.localScale =
                Vector3.Lerp(
                    CoinsPanelRect.localScale,
                    Vector3.one,
                    1f -
                    Mathf.Exp(
                        -12f *
                        Time.unscaledDeltaTime
                    )
                );
        }

        if (Time.unscaledTime >=
            nextCoinsRefresh)
        {
            nextCoinsRefresh =
                Time.unscaledTime +
                0.25f;

            RefreshCoins(false);
        }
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
        RefreshCoins(true);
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
        logoTexture = Resources.Load<Texture2D>("Textures/Menu/MainLogo");
        playTexture = Resources.Load<Texture2D>("Textures/UI/main_play_button");
        settingsTexture = Resources.Load<Texture2D>("Textures/UI/icon_settings");
        profileTexture = Resources.Load<Texture2D>("Textures/UI/icon_profile");
        quitTexture = Resources.Load<Texture2D>("Textures/UI/icon_quit");
        rewardsTexture = Resources.Load<Texture2D>(
            "Textures/UI/Icons/icon_rewards"
        );

        coinTexture = Resources.Load<Texture2D>(
            "Textures/UI/Icons/icon_coin"
        );

        ConfigureTexture(backgroundTexture);
        ConfigureTexture(logoTexture);
        ConfigureTexture(playTexture);
        ConfigureTexture(settingsTexture);
        ConfigureTexture(profileTexture);
        ConfigureTexture(quitTexture);
        ConfigureTexture(rewardsTexture);
        ConfigureTexture(coinTexture);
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

    private void CreateButtons(
        UnityEngine.Events.UnityAction playAction,
        UnityEngine.Events.UnityAction profileAction,
        UnityEngine.Events.UnityAction settingsAction,
        UnityEngine.Events.UnityAction quitAction,
        UnityEngine.Events.UnityAction rewardsAction)
    {
        PlayRect = CreateTextButton(
            "PlayButton",playTexture,"",playAction
        );

        ProfileRect = CreateIconButton(
            "ProfileButton",
            profileTexture,
            profileAction,
            false
        );

        SettingsRect = CreateIconButton(
            "SettingsButton",
            settingsTexture,
            settingsAction,
            true
        );

        QuitRect = CreateIconButton(
            "QuitButton",
            quitTexture,
            quitAction,
            false
        );

        RewardsRect = CreateIconButton(
            "RewardsButton",
            rewardsTexture,
            rewardsAction,
            false
        );
    }

    private RectTransform CreateTextButton(
        string name,
        Texture2D texture,
        string label,
        UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(safeAreaRect,false);

        RawImage image = go.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = true;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = new Vector2(0.5f,0.5f);
        rect.anchorMax = new Vector2(0.5f,0.5f);
        rect.pivot = new Vector2(0.5f,0.5f);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f,1f,1f,0.96f);
        colors.pressedColor = new Color(0.84f,0.84f,0.84f,1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        button.onClick.AddListener(action);

        if (!string.IsNullOrWhiteSpace(label))
        {
            GameObject labelObject =
                new GameObject(
                    "Label"
                );

            labelObject.transform.SetParent(
                go.transform,
                false
            );

            Text text =
                labelObject.AddComponent<
                    Text
                >();

            text.text =
                label;

            text.font =
                Resources.GetBuiltinResource<
                    Font
                >(
                    "LegacyRuntime.ttf"
                );

            text.fontSize =
                46;

            text.fontStyle =
                FontStyle.Bold;

            text.alignment =
                TextAnchor.MiddleCenter;

            text.color =
                Color.white;

            text.raycastTarget =
                false;

            Outline outline =
                labelObject.AddComponent<
                    Outline
                >();

            outline.effectColor =
                new Color(
                    0f,
                    0f,
                    0f,
                    0.65f
                );

            outline.effectDistance =
                new Vector2(
                    2f,
                    -2f
                );

            Stretch(
                text.rectTransform
            );
        }

        MainMenuPressFeedback feedback = go.AddComponent<MainMenuPressFeedback>();
        feedback.Target = rect;

        return rect;
    }

    private RectTransform CreateIconButton(
        string name,
        Texture2D texture,
        UnityEngine.Events.UnityAction action,
        bool topRight)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(safeAreaRect,false);

        RawImage image = go.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = true;

        RectTransform rect = image.rectTransform;
        rect.anchorMin =
            topRight
            ? new Vector2(1f,1f)
            : new Vector2(0f,1f);

        rect.anchorMax =
            rect.anchorMin;

        rect.pivot =
            topRight
            ? new Vector2(1f,1f)
            : new Vector2(0f,1f);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.86f,0.86f,0.86f,1f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        button.onClick.AddListener(action);

        MainMenuPressFeedback feedback = go.AddComponent<MainMenuPressFeedback>();
        feedback.Target = rect;

        return rect;
    }

    private void CreateCoinsDisplay()
    {
        GameObject panel =
            new GameObject(
                "CoinsDisplay"
            );

        panel.transform.SetParent(
            safeAreaRect,
            false
        );

        Image background =
            panel.AddComponent<Image>();

        background.color =
            new Color(
                0.055f,
                0.075f,
                0.10f,
                0.92f
            );

        background.raycastTarget =
            false;

        CoinsPanelRect =
            background.rectTransform;

        CoinsPanelRect.anchorMin =
            new Vector2(
                0f,
                1f
            );

        CoinsPanelRect.anchorMax =
            new Vector2(
                0f,
                1f
            );

        CoinsPanelRect.pivot =
            new Vector2(
                0f,
                1f
            );

        Outline border =
            panel.AddComponent<Outline>();

        border.effectColor =
            new Color(
                0.78f,
                0.53f,
                0.20f,
                1f
            );

        border.effectDistance =
            new Vector2(
                2f,
                -2f
            );

        GameObject iconObject =
            new GameObject(
                "CoinIcon"
            );

        iconObject.transform.SetParent(
            panel.transform,
            false
        );

        RawImage icon =
            iconObject.AddComponent<RawImage>();

        icon.texture =
            coinTexture;

        icon.raycastTarget =
            false;

        RectTransform iconRect =
            icon.rectTransform;

        iconRect.anchorMin =
            new Vector2(
                0f,
                0.5f
            );

        iconRect.anchorMax =
            new Vector2(
                0f,
                0.5f
            );

        iconRect.pivot =
            new Vector2(
                0f,
                0.5f
            );

        iconRect.anchoredPosition =
            new Vector2(
                14f,
                0f
            );

        iconRect.sizeDelta =
            new Vector2(
                72f,
                72f
            );

        GameObject valueObject =
            new GameObject(
                "Value"
            );

        valueObject.transform.SetParent(
            panel.transform,
            false
        );

        coinsValueText =
            valueObject.AddComponent<Text>();

        coinsValueText.text =
            "0";

        coinsValueText.font =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        coinsValueText.fontSize =
            34;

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

        RectTransform valueRect =
            coinsValueText.rectTransform;

        valueRect.anchorMin =
            new Vector2(
                0f,
                0f
            );

        valueRect.anchorMax =
            new Vector2(
                1f,
                1f
            );

        valueRect.offsetMin =
            new Vector2(
                96f,
                0f
            );

        valueRect.offsetMax =
            new Vector2(
                -18f,
                0f
            );
    }

    private void RefreshCoins(
        bool force)
    {
        if (coinsValueText == null)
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

        if (!force &&
            coins ==
            displayedCoins)
        {
            return;
        }

        displayedCoins =
            coins;

        coinsValueText.text =
            coins.ToString();

        if (CoinsPanelRect != null)
        {
            CoinsPanelRect.localScale =
                Vector3.one *
                1.06f;
        }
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

        LogoRect.sizeDelta =
            new Vector2(
                veryWide
                ? 720f
                : tabletLike
                    ? 650f
                    : 700f,
                veryWide
                ? 620f
                : tabletLike
                    ? 560f
                    : 600f
            );

        LogoRect.anchoredPosition =
            new Vector2(
                0f,
                veryWide
                ? -18f
                : -24f
            );

        float buttonWidth =
            veryWide
                ? 770f
                : tabletLike
                    ? 710f
                    : 750f;

        float buttonHeight =
            veryWide
                ? 188f
                : tabletLike
                    ? 170f
                    : 180f;

        PlayRect.sizeDelta =
            new Vector2(buttonWidth,buttonHeight);

        float playY =
            veryWide
                ? -285f
                : tabletLike
                    ? -245f
                    : -265f;

        PlayRect.anchoredPosition =
            new Vector2(
                0f,
                playY
            );

        float settingsSize =
            veryWide ? 190f : tabletLike ? 170f : 200f;

        SettingsRect.sizeDelta =
            new Vector2(
                settingsSize,
                settingsSize
            );

        SettingsRect.anchoredPosition =
            new Vector2(
                veryWide ? -38f : -46f,
                veryWide ? -38f : -46f
            );

        ProfileRect.sizeDelta =
            new Vector2(
                settingsSize,
                settingsSize
            );

        ProfileRect.anchorMin =
            new Vector2(
                0f,
                1f
            );

        ProfileRect.anchorMax =
            new Vector2(
                0f,
                1f
            );

        ProfileRect.pivot =
            new Vector2(
                0f,
                1f
            );

        ProfileRect.anchoredPosition =
            new Vector2(
                veryWide ? 38f : 46f,
                veryWide ? -38f : -46f
            );

        float coinsHeight =
            settingsSize * 0.52f;

        CoinsPanelRect.sizeDelta =
            new Vector2(
                veryWide
                    ? 245f
                    : tabletLike
                        ? 215f
                        : 235f,
                coinsHeight
            );

        CoinsPanelRect.anchoredPosition =
            new Vector2(
                (
                    veryWide
                    ? 38f
                    : 46f
                ) +
                settingsSize +
                22f,
                veryWide
                    ? -50f
                    : -58f
            );

        QuitRect.sizeDelta =
            new Vector2(
                settingsSize,
                settingsSize
            );

        QuitRect.anchorMin =
            new Vector2(
                1f,
                0f
            );

        QuitRect.anchorMax =
            new Vector2(
                1f,
                0f
            );

        QuitRect.pivot =
            new Vector2(
                1f,
                0f
            );

        QuitRect.anchoredPosition =
            new Vector2(
                veryWide ? -38f : -46f,
                veryWide ? 38f : 46f
            );

        RewardsRect.sizeDelta =
            new Vector2(
                settingsSize,
                settingsSize
            );

        RewardsRect.anchorMin =
            new Vector2(
                0f,
                0f
            );

        RewardsRect.anchorMax =
            new Vector2(
                0f,
                0f
            );

        RewardsRect.pivot =
            new Vector2(
                0f,
                0f
            );

        RewardsRect.anchoredPosition =
            new Vector2(
                veryWide ? 38f : 46f,
                veryWide ? 38f : 46f
            );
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
