using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-5000)]
public sealed class HUDController : MonoBehaviour
{
    public static HUDController Instance
    {
        get;
        private set;
    }

    private GameObject root;
    private RectTransform safeAreaRect;

    private Text scoreValue;
    private Text levelValue;
    private Text rankValue;
    private Text xpValue;
    private Text livesValue;
    private Text powerValue;
    private Text notificationText;
    private Text xpGainText;
    private Text scoreGainText;

    private Image xpFill;
    private Image powerFill;
    private Image pauseImage;
    private Button pauseButton;

    private CanvasGroup notificationGroup;
    private CanvasGroup xpGainGroup;
    private CanvasGroup scoreGainGroup;

    private GameObject pauseOverlay;
    private GameObject gameOverOverlay;

    private GameObject pauseQuitConfirmationOverlay;

    private Text gameOverScoreValue;
    private Text gameOverRankValue;
    private Text gameOverComboValue;

    private Rect lastSafeArea;
    private Vector2 lastScreenSize;

    private Texture2D pauseTexture;

    private float displayedXpFill;
    private float displayedPowerFill;

    private CanvasGroup rootCanvasGroup;
    private RectTransform scorePanelRect;
    private RectTransform levelPanelRect;
    private RectTransform rankPanelRect;
    private RectTransform livesPanelRect;
    private RectTransform powerBarRect;
    private RectTransform pauseButtonRect;

    private int previousScore = -1;
    private int previousRank = -1;
    private int previousLives = -1;
    private float scorePulse;
    private float rankPulse;
    private float livesPulse;
    private float powerPulse;
    private bool hudWasVisible;
    private Coroutine hudEntranceRoutine;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject host =
            new GameObject(
                "HUDController"
            );

        host.AddComponent<
            HUDController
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
        GameController gameplay =
            GameController.Instance;

        bool visible =
            gameplay != null &&
            gameplay.isActiveAndEnabled &&
            gameplay.gameObject.activeInHierarchy;

        if (root != null &&
            root.activeSelf != visible)
        {
            root.SetActive(
                visible
            );
        }

        if (visible &&
            !hudWasVisible)
        {
            PlayHudEntrance();
        }

        hudWasVisible = visible;

        if (!visible)
        {
            displayedXpFill = 0f;
            displayedPowerFill = 0f;
            previousScore = -1;
            previousRank = -1;
            previousLives = -1;
            return;
        }

        UpdateSafeArea();
        UpdateResponsiveLayout();
        RefreshValues(
            gameplay
        );
        RefreshFeedback(
            gameplay
        );

        UpdateHudAnimations(
            gameplay
        );

        RefreshModalState(
            gameplay
        );
    }

    private void Build()
    {
        EnsureEventSystem();

        root =
            new GameObject(
                "GameplayHUDCanvas"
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
            250;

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

        rootCanvasGroup =
            root.AddComponent<
                CanvasGroup
            >();

        rootCanvasGroup.alpha = 1f;
        rootCanvasGroup.interactable = true;
        rootCanvasGroup.blocksRaycasts = true;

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

        CreateTopPanels();
        CreateLevelPanel();
        CreatePowerBar();
        CreatePauseButton();
        CreateFeedback();
        CreatePauseOverlay();
        CreatePauseQuitConfirmationOverlay();
        CreateGameOverOverlay();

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

    private void CreateTopPanels()
    {
        RectTransform score =
            CreatePanel(
                "ScorePanel"
            );

        scorePanelRect = score;

        scoreValue =
            CreatePanelValue(
                score,
                "SCORE"
            );

        // Dedicated normalized zones keep the permanent total and temporary
        // gain readable together at every panel size.
        scoreValue.resizeTextForBestFit = true;
        scoreValue.resizeTextMinSize = 24;
        scoreValue.resizeTextMaxSize = 38;
        scoreValue.rectTransform.anchorMax =
            new Vector2(0.70f, 0.65f);
        scoreValue.rectTransform.offsetMin =
            new Vector2(18f, 0f);
        scoreValue.rectTransform.offsetMax =
            new Vector2(-6f, 0f);

        RectTransform rank =
            CreatePanel(
                "RankPanel"
            );

        rankPanelRect = rank;

        rankValue =
            CreateText(
                rank,
                "RankValue",
                "RANG 1",
                30,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white
            );

        rankValue.rectTransform.anchorMin =
            new Vector2(
                0f,
                0.66f
            );

        rankValue.rectTransform.anchorMax =
            new Vector2(
                1f,
                1f
            );

        rankValue.rectTransform.offsetMin =
            new Vector2(
                28f,
                0f
            );

        rankValue.rectTransform.offsetMax =
            new Vector2(
                -28f,
                -4f
            );

        GameObject xpBackgroundObject =
            new GameObject(
                "XpBackground"
            );

        xpBackgroundObject.transform.SetParent(
            rank,
            false
        );

        Image xpBackground =
            xpBackgroundObject.AddComponent<
                Image
            >();

        xpBackground.color =
            new Color(
                0.04f,
                0.07f,
                0.10f,
                1f
            );

        RectTransform xpBackgroundRect =
            xpBackground.rectTransform;

        xpBackgroundRect.anchorMin =
            new Vector2(
                0f,
                0f
            );

        xpBackgroundRect.anchorMax =
            new Vector2(
                1f,
                0.46f
            );

        xpBackgroundRect.offsetMin =
            new Vector2(
                28f,
                18f
            );

        xpBackgroundRect.offsetMax =
            new Vector2(
                -28f,
                -10f
            );

        GameObject xpFillObject =
            new GameObject(
                "XpFill"
            );

        xpFillObject.transform.SetParent(
            xpBackgroundObject.transform,
            false
        );

        xpFill =
            xpFillObject.AddComponent<
                Image
            >();

        xpFill.color =
            new Color(
                0.35f,
                0.78f,
                0.16f,
                1f
            );

        xpFill.type =
            Image.Type.Simple;

        RectTransform xpFillRect =
            xpFill.rectTransform;

        xpFillRect.anchorMin =
            new Vector2(
                0f,
                0f
            );

        xpFillRect.anchorMax =
            new Vector2(
                0f,
                1f
            );

        xpFillRect.offsetMin =
            Vector2.zero;

        xpFillRect.offsetMax =
            Vector2.zero;

        displayedXpFill = 0f;

        xpValue =
            CreateText(
                xpBackgroundObject.transform,
                "XpValue",
                "0 / 100 EXP",
                20,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        Stretch(
            xpValue.rectTransform
        );

        RectTransform lives =
            CreatePanel(
                "LivesPanel"
            );

        livesPanelRect = lives;

        livesValue =
            CreatePanelValue(
                lives,
                "VIES"
            );
    }

    private void CreateLevelPanel()
    {
        RectTransform level = CreatePanel("LevelPanel");
        levelPanelRect = level;
        levelValue = CreatePanelValue(level, "NIVEAU");

        // L'encart Niveau est ancré indépendamment en bas à gauche.
        level.anchorMin = new Vector2(0f, 0f);
        level.anchorMax = new Vector2(0f, 0f);
        level.pivot = new Vector2(0f, 0f);
    }

    private RectTransform CreatePanel(
        string name)
    {
        GameObject panelObject =
            new GameObject(
                name
            );

        panelObject.transform.SetParent(
            safeAreaRect,
            false
        );

        Image background =
            panelObject.AddComponent<
                Image
            >();

        background.color =
            new Color(
                0.035f,
                0.048f,
                0.065f,
                0.96f
            );

        Outline outline =
            panelObject.AddComponent<
                Outline
            >();

        outline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

        outline.effectDistance =
            new Vector2(
                3f,
                -3f
            );

        RectTransform rect =
            background.rectTransform;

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

        return rect;
    }

    private Text CreatePanelValue(
        RectTransform parent,
        string label)
    {
        Text title =
            CreateText(
                parent,
                "Title",
                label,
                21,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.28f,
                    1f
                )
            );

        title.rectTransform.anchorMin =
            new Vector2(
                0f,
                0.58f
            );

        title.rectTransform.anchorMax =
            new Vector2(
                1f,
                1f
            );

        title.rectTransform.offsetMin =
            Vector2.zero;

        title.rectTransform.offsetMax =
            Vector2.zero;

        Text value =
            CreateText(
                parent,
                "Value",
                "0",
                38,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        value.rectTransform.anchorMin =
            new Vector2(
                0f,
                0f
            );

        value.rectTransform.anchorMax =
            new Vector2(
                1f,
                0.65f
            );

        value.rectTransform.offsetMin =
            Vector2.zero;

        value.rectTransform.offsetMax =
            Vector2.zero;

        return value;
    }

    private void CreatePowerBar()
    {
        GameObject frameObject =
            new GameObject(
                "PowerBar"
            );

        frameObject.transform.SetParent(
            safeAreaRect,
            false
        );

        Image frame =
            frameObject.AddComponent<
                Image
            >();

        frame.color =
            new Color(
                0.035f,
                0.048f,
                0.065f,
                0.96f
            );

        Outline outline =
            frameObject.AddComponent<
                Outline
            >();

        outline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

        outline.effectDistance =
            new Vector2(
                3f,
                -3f
            );

        RectTransform frameRect =
            frame.rectTransform;

        powerBarRect = frameRect;

        frameRect.anchorMin =
            new Vector2(
                0.5f,
                0f
            );

        frameRect.anchorMax =
            new Vector2(
                0.5f,
                0f
            );

        frameRect.pivot =
            new Vector2(
                0.5f,
                0f
            );

        GameObject backgroundObject =
            new GameObject(
                "Background"
            );

        backgroundObject.transform.SetParent(
            frameObject.transform,
            false
        );

        Image background =
            backgroundObject.AddComponent<
                Image
            >();

        background.color =
            new Color(
                0.06f,
                0.08f,
                0.10f,
                1f
            );

        RectTransform backgroundRect =
            background.rectTransform;

        backgroundRect.anchorMin =
            Vector2.zero;

        backgroundRect.anchorMax =
            Vector2.one;

        backgroundRect.offsetMin =
            new Vector2(
                10f,
                10f
            );

        backgroundRect.offsetMax =
            new Vector2(
                -10f,
                -10f
            );

        GameObject fillObject =
            new GameObject(
                "Fill"
            );

        fillObject.transform.SetParent(
            backgroundObject.transform,
            false
        );

        powerFill =
            fillObject.AddComponent<
                Image
            >();

        powerFill.type =
            Image.Type.Simple;

        RectTransform powerFillRect =
            powerFill.rectTransform;

        powerFillRect.anchorMin =
            new Vector2(
                0f,
                0f
            );

        powerFillRect.anchorMax =
            new Vector2(
                0f,
                1f
            );

        powerFillRect.offsetMin =
            Vector2.zero;

        powerFillRect.offsetMax =
            Vector2.zero;

        displayedPowerFill = 0f;

        powerValue =
            CreateText(
                frameObject.transform,
                "Value",
                "PUISSANCE 0 %",
                22,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        Stretch(
            powerValue.rectTransform
        );
    }

    private void CreatePauseButton()
    {
        pauseTexture =
            Resources.Load<Texture2D>(
                "Textures/UI/Icons/icon_pause"
            );

        GameObject buttonObject =
            new GameObject(
                "PauseButton"
            );

        buttonObject.transform.SetParent(
            safeAreaRect,
            false
        );

        pauseImage =
            buttonObject.AddComponent<
                Image
            >();

        pauseImage.color =
            Color.white;

        if (pauseTexture != null)
        {
            pauseImage.sprite =
                Sprite.Create(
                    pauseTexture,
                    new Rect(
                        0f,
                        0f,
                        pauseTexture.width,
                        pauseTexture.height
                    ),
                    new Vector2(
                        0.5f,
                        0.5f
                    ),
                    100f
                );
        }

        pauseButton =
            buttonObject.AddComponent<
                Button
            >();

        pauseButton.targetGraphic =
            pauseImage;

        MainMenuPressFeedback pauseFeedback =
            buttonObject.AddComponent<
                MainMenuPressFeedback
            >();

        pauseButton.onClick.AddListener(
            HandlePause
        );

        RectTransform rect =
            pauseImage.rectTransform;

        pauseButtonRect = rect;
        pauseFeedback.Target = rect;

        rect.anchorMin =
            new Vector2(
                1f,
                0f
            );

        rect.anchorMax =
            new Vector2(
                1f,
                0f
            );

        rect.pivot =
            new Vector2(
                1f,
                0f
            );
    }

    private void CreateFeedback()
    {
        GameObject notificationObject =
            new GameObject(
                "ComboFeedback"
            );

        notificationObject.transform.SetParent(
            safeAreaRect,
            false
        );

        notificationText =
            notificationObject.AddComponent<
                Text
            >();

        notificationText.font =
            GetFont();

        notificationText.fontSize =
            44;

        notificationText.fontStyle =
            FontStyle.Bold;

        notificationText.alignment =
            TextAnchor.MiddleCenter;

        notificationText.raycastTarget =
            false;

        notificationGroup =
            notificationObject.AddComponent<
                CanvasGroup
            >();

        RectTransform notificationRect =
            notificationText.rectTransform;

        notificationRect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        notificationRect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        notificationRect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        // Correctif 31 : gain de score directement dans l'encart SCORE.
        GameObject scoreGainObject =
            new GameObject(
                "ScoreGain"
            );

        scoreGainObject.transform.SetParent(
            scorePanelRect,
            false
        );

        scoreGainText =
            scoreGainObject.AddComponent<
                Text
            >();

        scoreGainText.font =
            GetFont();

        scoreGainText.fontSize =
            27;

        scoreGainText.fontStyle =
            FontStyle.Bold;

        scoreGainText.alignment =
            TextAnchor.MiddleCenter;

        scoreGainText.resizeTextForBestFit = true;
        scoreGainText.resizeTextMinSize = 20;
        scoreGainText.resizeTextMaxSize = 27;

        scoreGainText.color =
            new Color(
                1f,
                0.82f,
                0.28f,
                1f
            );

        scoreGainText.raycastTarget =
            false;

        scoreGainGroup =
            scoreGainObject.AddComponent<
                CanvasGroup
            >();

        scoreGainGroup.alpha = 0f;

        RectTransform scoreGainRect =
            scoreGainText.rectTransform;

        scoreGainRect.anchorMin =
            new Vector2(
                0.70f,
                0f
            );

        scoreGainRect.anchorMax =
            new Vector2(
                1f,
                0.65f
            );

        scoreGainRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        scoreGainRect.offsetMin =
            new Vector2(6f, 0f);

        scoreGainRect.offsetMax =
            new Vector2(-18f, 0f);

        GameObject xpObject =
            new GameObject(
                "XpGain"
            );

        xpObject.transform.SetParent(
            rankPanelRect,
            false
        );

        xpGainText =
            xpObject.AddComponent<
                Text
            >();

        xpGainText.font =
            GetFont();

        xpGainText.fontSize =
            31;

        xpGainText.fontStyle =
            FontStyle.Bold;

        xpGainText.alignment =
            TextAnchor.MiddleCenter;

        xpGainText.color =
            new Color(
                0.36f,
                0.92f,
                1f,
                1f
            );

        xpGainText.raycastTarget =
            false;

        xpGainText.resizeTextForBestFit = true;
        xpGainText.resizeTextMinSize = 20;
        xpGainText.resizeTextMaxSize = 31;

        xpGainGroup =
            xpObject.AddComponent<
                CanvasGroup
            >();

        RectTransform xpRect =
            xpGainText.rectTransform;

        xpRect.anchorMin =
            new Vector2(
                0.5f,
                0f
            );

        xpRect.anchorMax =
            new Vector2(
                0.5f,
                0f
            );

        xpRect.pivot =
            new Vector2(
                0.5f,
                0f
            );

        xpGainGroup.alpha = 0f;
    }

    private void CreatePauseOverlay()
    {
        pauseOverlay =
            CreateModalRoot(
                "PauseOverlay"
            );

        RectTransform panel =
            CreateModalPanel(
                pauseOverlay.transform,
                "PausePanel",
                new Vector2(
                    760f,
                    620f
                )
            );

        CreateModalTitle(
            panel,
            "PAUSE"
        );

        CreateActionButton(
            panel,
            "ResumeButton",
            "CONTINUER",
            new Vector2(
                0f,
                35f
            ),
            new Color(
                0.16f,
                0.48f,
                0.18f,
                1f
            ),
            HandleResume
        );

        CreateActionButton(
            panel,
            "QuitButton",
            "QUITTER",
            new Vector2(
                0f,
                -125f
            ),
            new Color(
                0.58f,
                0.16f,
                0.08f,
                1f
            ),
            HandleOpenPauseQuitConfirmation
        );

        pauseOverlay.SetActive(
            false
        );
    }

    private void CreatePauseQuitConfirmationOverlay()
    {
        pauseQuitConfirmationOverlay =
            CreateModalRoot(
                "PauseQuitConfirmationOverlay"
            );

        RectTransform panel =
            CreateModalPanel(
                pauseQuitConfirmationOverlay.transform,
                "PauseQuitConfirmationPanel",
                new Vector2(
                    760f,
                    460f
                )
            );

        CreateModalTitle(
            panel,
            "QUITTER LA PARTIE ?"
        );

        Text warning =
            CreateText(
                panel,
                "Warning",
                "La progression de cette partie sera perdue.",
                25,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(
                    0.78f,
                    0.82f,
                    0.88f,
                    1f
                )
            );

        RectTransform warningRect =
            warning.rectTransform;

        warningRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        warningRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        warningRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        warningRect.anchoredPosition =
            new Vector2(
                0f,
                35f
            );

        warningRect.sizeDelta =
            new Vector2(
                650f,
                90f
            );

        Vector2 buttonSize =
            new Vector2(
                290f,
                100f
            );

        CreateActionButton(
            panel,
            "ConfirmButton",
            "CONFIRMER",
            new Vector2(
                -165f,
                -135f
            ),
            new Color(
                0.58f,
                0.16f,
                0.08f,
                1f
            ),
            HandleConfirmPauseQuit,
            buttonSize
        );

        CreateActionButton(
            panel,
            "CancelButton",
            "ANNULER",
            new Vector2(
                165f,
                -135f
            ),
            new Color(
                0.20f,
                0.30f,
                0.46f,
                1f
            ),
            HandleCancelPauseQuit,
            buttonSize
        );

        pauseQuitConfirmationOverlay.SetActive(
            false
        );
    }

    private void CreateGameOverOverlay()
    {
        gameOverOverlay =
            CreateModalRoot(
                "GameOverOverlay"
            );

        RectTransform panel =
            CreateModalPanel(
                gameOverOverlay.transform,
                "GameOverPanel",
                new Vector2(
                    920f,
                    700f
                )
            );

        CreateModalTitle(
            panel,
            "PARTIE TERMINÉE"
        );

        gameOverScoreValue =
            CreateStatLine(
                panel,
                "SCORE",
                new Vector2(
                    0f,
                    130f
                )
            );

        gameOverRankValue =
            CreateStatLine(
                panel,
                "RANG",
                new Vector2(
                    0f,
                    35f
                )
            );

        gameOverComboValue =
            CreateStatLine(
                panel,
                "COMBO MAX",
                new Vector2(
                    0f,
                    -60f
                )
            );

        Vector2 gameOverButtonSize =
            new Vector2(
                300f,
                100f
            );

        CreateActionButton(
            panel,
            "RetryButton",
            "REJOUER",
            new Vector2(
                -175f,
                -235f
            ),
            new Color(
                0.16f,
                0.48f,
                0.18f,
                1f
            ),
            HandleRestart,
            gameOverButtonSize
        );

        CreateActionButton(
            panel,
            "QuitButton",
            "QUITTER",
            new Vector2(
                175f,
                -235f
            ),
            new Color(
                0.20f,
                0.30f,
                0.46f,
                1f
            ),
            HandleReturnToMenu,
            gameOverButtonSize
        );

        gameOverOverlay.SetActive(
            false
        );
    }

    private GameObject CreateModalRoot(
        string name)
    {
        GameObject modal =
            new GameObject(
                name
            );

        modal.transform.SetParent(
            root.transform,
            false
        );

        Image dimmer =
            modal.AddComponent<
                Image
            >();

        dimmer.color =
            new Color(
                0f,
                0f,
                0f,
                0.76f
            );

        dimmer.raycastTarget =
            true;

        Stretch(
            dimmer.rectTransform
        );

        CanvasGroup group =
            modal.AddComponent<
                CanvasGroup
            >();

        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        return modal;
    }

    private RectTransform CreateModalPanel(
        Transform parent,
        string name,
        Vector2 size)
    {
        GameObject panelObject =
            new GameObject(
                name
            );

        panelObject.transform.SetParent(
            parent,
            false
        );

        Image panel =
            panelObject.AddComponent<
                Image
            >();

        panel.color =
            new Color(
                0.055f,
                0.075f,
                0.105f,
                0.99f
            );

        Outline outline =
            panelObject.AddComponent<
                Outline
            >();

        outline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

        outline.effectDistance =
            new Vector2(
                4f,
                -4f
            );

        RectTransform rect =
            panel.rectTransform;

        rect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.sizeDelta =
            size;

        return rect;
    }

    private void CreateModalTitle(
        RectTransform parent,
        string value)
    {
        Text title =
            CreateText(
                parent,
                "Title",
                value,
                48,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.28f,
                    1f
                )
            );

        RectTransform rect =
            title.rectTransform;

        rect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        rect.anchoredPosition =
            new Vector2(
                0f,
                -44f
            );

        rect.sizeDelta =
            new Vector2(
                760f,
                90f
            );
    }

    private Text CreateStatLine(
        RectTransform parent,
        string label,
        Vector2 position)
    {
        GameObject rowObject =
            new GameObject(
                label.Replace(
                    " ",
                    ""
                ) +
                "Row"
            );

        rowObject.transform.SetParent(
            parent,
            false
        );

        RectTransform row =
            rowObject.AddComponent<
                RectTransform
            >();

        row.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        row.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        row.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        row.anchoredPosition =
            position;

        row.sizeDelta =
            new Vector2(
                700f,
                78f
            );

        Text labelText =
            CreateText(
                row,
                "Label",
                label,
                26,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(
                    0.70f,
                    0.78f,
                    0.88f,
                    1f
                )
            );

        labelText.rectTransform.anchorMin =
            new Vector2(
                0f,
                0f
            );

        labelText.rectTransform.anchorMax =
            new Vector2(
                0.55f,
                1f
            );

        labelText.rectTransform.offsetMin =
            Vector2.zero;

        labelText.rectTransform.offsetMax =
            Vector2.zero;

        Text valueText =
            CreateText(
                row,
                "Value",
                "0",
                36,
                FontStyle.Bold,
                TextAnchor.MiddleRight,
                Color.white
            );

        valueText.rectTransform.anchorMin =
            new Vector2(
                0.55f,
                0f
            );

        valueText.rectTransform.anchorMax =
            Vector2.one;

        valueText.rectTransform.offsetMin =
            Vector2.zero;

        valueText.rectTransform.offsetMax =
            Vector2.zero;

        return valueText;
    }

    private Button CreateActionButton(
        RectTransform parent,
        string name,
        string label,
        Vector2 position,
        Color color,
        UnityEngine.Events.UnityAction action,
        Vector2? customSize = null)
    {
        GameObject buttonObject =
            new GameObject(
                name
            );

        buttonObject.transform.SetParent(
            parent,
            false
        );

        Image image =
            buttonObject.AddComponent<
                Image
            >();

        image.color =
            color;

        Outline outline =
            buttonObject.AddComponent<
                Outline
            >();

        outline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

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
                0.5f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchoredPosition =
            position;

        rect.sizeDelta =
            customSize ??
            new Vector2(
                560f,
                115f
            );

        Button button =
            buttonObject.AddComponent<
                Button
            >();

        button.targetGraphic =
            image;

        button.onClick.AddListener(
            action
        );

        Text text =
            CreateText(
                buttonObject.transform,
                "Label",
                label,
                31,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        Stretch(
            text.rectTransform
        );

        MainMenuPressFeedback feedback =
            buttonObject.AddComponent<
                MainMenuPressFeedback
            >();

        feedback.Target = rect;

        return button;
    }

    private void RefreshModalState(
        GameController gameplay)
    {
        bool paused =
            gameplay.HudIsPaused;

        bool gameOver =
            gameplay.HudIsGameOver;

        bool confirmationOpen =
            pauseQuitConfirmationOverlay != null &&
            pauseQuitConfirmationOverlay.activeSelf;

        if (pauseOverlay != null)
        {
            bool showPause =
                paused &&
                !confirmationOpen;

            if (pauseOverlay.activeSelf != showPause)
            {
                if (showPause)
                {
                    AnimateModalIn(
                        pauseOverlay
                    );
                }
                else
                {
                    pauseOverlay.SetActive(
                        false
                    );
                }
            }
        }

        if (!paused &&
            confirmationOpen)
        {
            pauseQuitConfirmationOverlay.SetActive(
                false
            );

            confirmationOpen = false;
        }

        if (gameOverOverlay != null &&
            gameOverOverlay.activeSelf != gameOver)
        {
            if (gameOver)
            {
                AnimateModalIn(
                    gameOverOverlay
                );
            }
            else
            {
                gameOverOverlay.SetActive(
                    false
                );
            }
        }

        if (gameOver)
        {
            gameOverScoreValue.text =
                gameplay.HudScore
                    .ToString();

            gameOverRankValue.text =
                gameplay.HudRank
                    .ToString();

            gameOverComboValue.text =
                gameplay.HudBestComboThisRun
                    .ToString();
        }

        pauseButton.gameObject.SetActive(
            !paused &&
            !gameOver &&
            !confirmationOpen
        );
    }

    private void HandleOpenPauseQuitConfirmation()
    {
        if (pauseOverlay != null)
        {
            pauseOverlay.SetActive(
                false
            );
        }

        if (pauseQuitConfirmationOverlay != null)
        {
            AnimateModalIn(
                pauseQuitConfirmationOverlay
            );
        }
    }

    private void HandleCancelPauseQuit()
    {
        if (pauseQuitConfirmationOverlay != null)
        {
            pauseQuitConfirmationOverlay.SetActive(
                false
            );
        }

        GameController gameplay =
            GameController.Instance;

        if (gameplay != null &&
            gameplay.HudIsPaused &&
            pauseOverlay != null)
        {
            AnimateModalIn(
                pauseOverlay
            );
        }
    }

    private void HandleConfirmPauseQuit()
    {
        if (pauseQuitConfirmationOverlay != null)
        {
            pauseQuitConfirmationOverlay.SetActive(
                false
            );
        }

        HandleReturnToMenu();
    }

    private void HandleResume()
    {
        GameController gameplay =
            GameController.Instance;

        if (gameplay != null)
            gameplay.ResumeFromHud();
    }

    private void HandleRestart()
    {
        GameController gameplay =
            GameController.Instance;

        if (gameplay != null)
            gameplay.RestartFromHud();
    }

    private void HandleReturnToMenu()
    {
        GameController gameplay =
            GameController.Instance;

        if (gameplay != null)
            gameplay.ReturnToMenuFromHud();
    }

    public void SetWind(
        float strength,
        string intensityLabel)
    {
        // Compatibilité avec LevelController et WindManager.
        // Le vent n'est pas affiché dans ce nouveau HUD Canvas,
        // mais la méthode reste disponible pour ne pas casser
        // les systèmes existants du projet.
    }

    private void RefreshValues(
        GameController gameplay)
    {
        int currentScore =
            gameplay.HudScore;

        int currentRank =
            gameplay.HudRank;

        int currentLives =
            gameplay.HudLives;

        if (previousScore >= 0 &&
            currentScore != previousScore)
        {
            scorePulse = 1f;
        }

        if (previousRank >= 0 &&
            currentRank != previousRank)
        {
            rankPulse = 1f;
        }

        if (previousLives >= 0 &&
            currentLives != previousLives)
        {
            livesPulse = 1f;
        }

        previousScore = currentScore;
        previousRank = currentRank;
        previousLives = currentLives;

        scoreValue.text =
            currentScore
                .ToString();

        if (levelValue != null)
            levelValue.text = gameplay.HudLevel.ToString();

        rankValue.text =
            "RANG " +
            gameplay.HudRank;

        int required =
            Mathf.Max(
                1,
                gameplay.HudRequiredXp
            );

        xpValue.text =
            gameplay.HudXp +
            " / " +
            required +
            " EXP";

        float targetXpFill =
            Mathf.Clamp01(
                gameplay.HudXp /
                (float)required
            );

        displayedXpFill =
            Mathf.MoveTowards(
                displayedXpFill,
                targetXpFill,
                Time.unscaledDeltaTime *
                2.8f
            );

        RectTransform xpFillRect =
            xpFill.rectTransform;

        xpFillRect.anchorMax =
            new Vector2(
                displayedXpFill,
                1f
            );

        livesValue.text =
            "♥  x" +
            gameplay.HudLives;

        float power =
            gameplay.HudPower;

        powerValue.text =
            "PUISSANCE  " +
            Mathf.RoundToInt(
                power *
                100f
            ) +
            " %";

        displayedPowerFill =
            Mathf.MoveTowards(
                displayedPowerFill,
                power,
                Time.unscaledDeltaTime *
                7.5f
            );

        if (power >= 0.92f)
        {
            powerPulse =
                Mathf.Max(
                    powerPulse,
                    Mathf.InverseLerp(
                        0.92f,
                        1f,
                        power
                    )
                );
        }

        RectTransform powerFillRect =
            powerFill.rectTransform;

        powerFillRect.anchorMax =
            new Vector2(
                displayedPowerFill,
                1f
            );

        powerFill.color =
            GetPowerColor(
                displayedPowerFill
            );

        pauseButton.interactable =
            !gameplay.HudIsGameOver;

        pauseImage.color =
            gameplay.HudIsPaused
            ? new Color(
                0.72f,
                0.72f,
                0.72f,
                1f
            )
            : Color.white;
    }

    private void RefreshFeedback(
        GameController gameplay)
    {
        bool notificationVisible =
            gameplay
                .HudNotificationVisible;

        notificationGroup.alpha =
            Mathf.MoveTowards(
                notificationGroup.alpha,
                notificationVisible
                    ? 1f
                    : 0f,
                Time.unscaledDeltaTime *
                (notificationVisible ? 9f : 5f)
            );

        if (notificationVisible)
        {
            notificationText.text =
                gameplay
                    .HudNotificationText;

            notificationText.color =
                gameplay
                    .HudNotificationColor;

            float remaining =
                gameplay
                    .HudNotificationRemaining;

            float progress =
                1f -
                Mathf.Clamp01(
                    remaining /
                    1.35f
                );

            float entrance =
                Mathf.Clamp01(
                    progress * 5f
                );

            float overshoot =
                1f +
                Mathf.Sin(
                    entrance * Mathf.PI
                ) *
                0.22f *
                (1f - entrance * 0.55f);

            float scale =
                Mathf.Lerp(
                    0.78f,
                    1f,
                    1f -
                    Mathf.Pow(
                        1f - entrance,
                        3f
                    )
                ) *
                overshoot;

            notificationText.rectTransform
                .localScale =
                Vector3.one *
                scale;

            notificationText.rectTransform
                .localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Sin(
                        progress *
                        Mathf.PI *
                        2f
                    ) *
                    2.5f *
                    (1f - progress)
                );
        }

        bool scoreGainVisible =
            gameplay
                .HudScoreGainVisible;

        scoreGainGroup.alpha =
            Mathf.MoveTowards(
                scoreGainGroup.alpha,
                scoreGainVisible
                    ? 1f
                    : 0f,
                Time.unscaledDeltaTime *
                (scoreGainVisible ? 12f : 6f)
            );

        if (scoreGainVisible)
        {
            scoreGainText.text =
                "+" +
                gameplay.HudLastScoreGain;

            float pulse =
                1f +
                Mathf.Sin(
                    Mathf.Clamp01(
                        scoreGainGroup.alpha
                    ) *
                    Mathf.PI
                ) *
                0.16f;

            scoreGainText.rectTransform.localScale =
                Vector3.one * pulse;
        }
        else
        {
            scoreGainText.rectTransform.localScale =
                Vector3.one;
        }

        bool xpVisible =
            gameplay
                .HudXpGainVisible;

        xpGainGroup.alpha =
            Mathf.MoveTowards(
                xpGainGroup.alpha,
                xpVisible
                    ? 1f
                    : 0f,
                Time.unscaledDeltaTime *
                (xpVisible ? 10f : 5f)
            );

        if (xpVisible)
        {
            xpGainText.text =
                "+" +
                gameplay
                    .HudLastXpGain +
                " XP";

            // Chaque gain remet proprement a zero l'animation du texte unique.
            float xpProgress =
                gameplay.HudXpGainProgress;

            xpGainText.rectTransform.localScale =
                Vector3.one *
                (
                    1f +
                    Mathf.Sin(
                        Mathf.Clamp01(
                            xpProgress * 4f
                        ) *
                        Mathf.PI
                    ) *
                    0.18f
                );

            xpGainText.rectTransform.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Sin(
                        xpProgress *
                        Mathf.PI *
                        2f
                    ) *
                    2f *
                    (1f - xpProgress)
                );
        }
        else
        {
            xpGainText.rectTransform.localScale =
                Vector3.one;

            xpGainText.rectTransform.localRotation =
                Quaternion.identity;
        }
    }

    private void UpdateHudAnimations(
        GameController gameplay)
    {
        float delta =
            Mathf.Max(
                0.0001f,
                Time.unscaledDeltaTime
            );

        scorePulse =
            Mathf.MoveTowards(
                scorePulse,
                0f,
                delta * 4.8f
            );

        rankPulse =
            Mathf.MoveTowards(
                rankPulse,
                0f,
                delta * 3.8f
            );

        livesPulse =
            Mathf.MoveTowards(
                livesPulse,
                0f,
                delta * 4.2f
            );

        powerPulse =
            Mathf.MoveTowards(
                powerPulse,
                0f,
                delta * 3.5f
            );

        ApplyPanelPulse(
            scorePanelRect,
            scorePulse,
            0.10f
        );

        ApplyPanelPulse(
            rankPanelRect,
            rankPulse,
            0.075f
        );

        ApplyPanelPulse(
            livesPanelRect,
            livesPulse,
            0.12f
        );

        if (powerBarRect != null)
        {
            float chargingWave =
                gameplay.HudPower > 0.04f
                ? Mathf.Sin(
                    Time.unscaledTime *
                    Mathf.Lerp(
                        7f,
                        13f,
                        gameplay.HudPower
                    )
                ) *
                  0.008f *
                  gameplay.HudPower
                : 0f;

            float highPowerWave =
                powerPulse *
                Mathf.Sin(
                    Time.unscaledTime * 18f
                ) *
                0.016f;

            powerBarRect.localScale =
                Vector3.one *
                (
                    1f +
                    chargingWave +
                    highPowerWave
                );
        }

        if (pauseButtonRect != null &&
            !Input.GetMouseButton(0) &&
            Input.touchCount == 0)
        {
            pauseButtonRect.localRotation =
                Quaternion.Lerp(
                    pauseButtonRect.localRotation,
                    Quaternion.identity,
                    1f -
                    Mathf.Exp(
                        -12f * delta
                    )
                );
        }
    }

    private static void ApplyPanelPulse(
        RectTransform target,
        float pulse,
        float strength)
    {
        if (target == null)
            return;

        float wave =
            Mathf.Sin(
                pulse * Mathf.PI
            );

        target.localScale =
            Vector3.one *
            (
                1f +
                wave * strength
            );
    }

    private void PlayHudEntrance()
    {
        if (rootCanvasGroup == null)
            return;

        if (hudEntranceRoutine != null)
        {
            StopCoroutine(
                hudEntranceRoutine
            );
        }

        hudEntranceRoutine =
            StartCoroutine(
                AnimateHudEntrance()
            );
    }

    private IEnumerator AnimateHudEntrance()
    {
        rootCanvasGroup.alpha = 0f;
        rootCanvasGroup.interactable = false;
        rootCanvasGroup.blocksRaycasts = false;

        SetHudElementScale(
            0.86f
        );

        float elapsed = 0f;
        const float duration = 0.34f;

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration
                );

            float eased =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            float overshoot =
                eased +
                Mathf.Sin(
                    eased * Mathf.PI
                ) *
                0.08f *
                (1f - eased);

            rootCanvasGroup.alpha =
                eased;

            SetHudElementScale(
                Mathf.Lerp(
                    0.86f,
                    1f,
                    overshoot
                )
            );

            yield return null;
        }

        rootCanvasGroup.alpha = 1f;
        rootCanvasGroup.interactable = true;
        rootCanvasGroup.blocksRaycasts = true;

        SetHudElementScale(
            1f
        );

        hudEntranceRoutine = null;
    }

    private void SetHudElementScale(
        float scale)
    {
        Vector3 value =
            Vector3.one *
            scale;

        if (scorePanelRect != null)
            scorePanelRect.localScale = value;

        if (rankPanelRect != null)
            rankPanelRect.localScale = value;

        if (livesPanelRect != null)
            livesPanelRect.localScale = value;

        if (powerBarRect != null)
            powerBarRect.localScale = value;

        if (pauseButtonRect != null)
            pauseButtonRect.localScale = value;
    }

    private void AnimateModalIn(
        GameObject modal)
    {
        if (modal == null)
            return;

        modal.SetActive(
            true
        );

        modal.transform.SetAsLastSibling();

        StartCoroutine(
            AnimateModalRoutine(
                modal
            )
        );
    }

    private IEnumerator AnimateModalRoutine(
        GameObject modal)
    {
        CanvasGroup group =
            modal.GetComponent<
                CanvasGroup
            >();

        if (group == null)
        {
            group =
                modal.AddComponent<
                    CanvasGroup
                >();
        }

        RectTransform panel =
            modal.transform.childCount > 0
            ? modal.transform.GetChild(0)
                as RectTransform
            : null;

        group.alpha = 0f;

        if (panel != null)
            panel.localScale = Vector3.one * 0.76f;

        float elapsed = 0f;
        const float duration = 0.24f;

        while (modal != null &&
               modal.activeSelf &&
               elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration
                );

            float eased =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            group.alpha = eased;

            if (panel != null)
            {
                float scale =
                    Mathf.Lerp(
                        0.76f,
                        1f,
                        eased
                    ) +
                    Mathf.Sin(
                        eased * Mathf.PI
                    ) *
                    0.055f *
                    (1f - eased);

                panel.localScale =
                    Vector3.one *
                    scale;
            }

            yield return null;
        }

        if (modal == null)
            yield break;

        group.alpha = 1f;

        if (panel != null)
            panel.localScale = Vector3.one;
    }

    private void UpdateResponsiveLayout()
    {
        Vector2 size =
            new Vector2(
                Screen.width,
                Screen.height
            );

        if (size ==
            lastScreenSize)
        {
            return;
        }

        lastScreenSize =
            size;

        RectTransform score =
            FindRect(
                "ScorePanel"
            );

        RectTransform level =
            FindRect(
                "LevelPanel"
            );

        RectTransform rank =
            FindRect(
                "RankPanel"
            );

        RectTransform lives =
            FindRect(
                "LivesPanel"
            );

        RectTransform power =
            FindRect(
                "PowerBar"
            );

        RectTransform pause =
            FindRect(
                "PauseButton"
            );

        RectTransform feedback =
            notificationText
                .rectTransform;

        RectTransform xpGain =
            xpGainText
                .rectTransform;

        float aspect =
            Screen.height > 0
            ? Screen.width /
                (float)Screen.height
            : 16f / 9f;

        bool wide =
            aspect >= 2f;

        float margin =
            wide
            ? 34f
            : 42f;

        float gap =
            wide
            ? 26f
            : 22f;

        float panelHeight =
            wide
            ? 122f
            : 132f;

        float totalWidth =
            1920f -
            margin * 2f -
            gap * 2f;

        float sideWidth =
            totalWidth *
            0.245f;

        float rankWidth =
            totalWidth -
            sideWidth * 2f;

        score.sizeDelta =
            new Vector2(
                sideWidth,
                panelHeight
            );

        score.anchoredPosition =
            new Vector2(
                margin,
                -margin
            );

        if (level != null)
        {
            level.sizeDelta = new Vector2(wide ? 250f : 230f, wide ? 104f : 112f);
            level.anchoredPosition = new Vector2(margin, 34f);
        }

        rank.sizeDelta =
            new Vector2(
                rankWidth,
                panelHeight
            );

        rank.anchoredPosition =
            new Vector2(
                margin +
                sideWidth +
                gap,
                -margin
            );

        lives.sizeDelta =
            new Vector2(
                sideWidth,
                panelHeight
            );

        lives.anchoredPosition =
            new Vector2(
                margin +
                sideWidth +
                gap +
                rankWidth +
                gap,
                -margin
            );

        power.sizeDelta =
            new Vector2(
                wide
                ? 870f
                : 760f,
                66f
            );

        power.anchoredPosition =
            new Vector2(
                wide
                ? -90f
                : -80f,
                38f
            );

        pause.sizeDelta =
            new Vector2(
                wide
                ? 132f
                : 122f,
                wide
                ? 132f
                : 122f
            );

        pause.anchoredPosition =
            new Vector2(
                -38f,
                38f
            );

        feedback.sizeDelta =
            new Vector2(
                940f,
                100f
            );

        feedback.anchoredPosition =
            new Vector2(
                0f,
                -margin -
                panelHeight -
                18f
            );

        // Les gains restent à l'intérieur de leurs encarts respectifs.
        xpGain.anchorMin =
            new Vector2(0.5f, 0.46f);

        xpGain.anchorMax =
            new Vector2(0.5f, 0.46f);

        xpGain.pivot =
            new Vector2(0.5f, 0f);

        xpGain.sizeDelta =
            new Vector2(
                rankWidth - 56f,
                wide ? 34f : 36f
            );

        xpGain.anchoredPosition =
            new Vector2(
                0f,
                3f
            );
    }

    private void UpdateSafeArea()
    {
        if (safeAreaRect == null)
            return;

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

    private void HandlePause()
    {
        GameController gameplay =
            GameController.Instance;

        if (gameplay == null)
            return;

        gameplay.TogglePauseFromHud();
    }

    private RectTransform FindRect(
        string name)
    {
        Transform child =
            safeAreaRect.Find(
                name
            );

        return
            child != null
            ? child as RectTransform
            : null;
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
            GetFont();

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

    private static Font GetFont()
    {
        return
            Resources.GetBuiltinResource<
                Font
            >(
                "LegacyRuntime.ttf"
            );
    }

    private static Color GetPowerColor(
        float power)
    {
        if (power < 0.55f)
        {
            return Color.Lerp(
                new Color(
                    0.18f,
                    0.72f,
                    0.22f,
                    1f
                ),
                new Color(
                    0.95f,
                    0.78f,
                    0.12f,
                    1f
                ),
                power /
                0.55f
            );
        }

        return Color.Lerp(
            new Color(
                0.95f,
                0.78f,
                0.12f,
                1f
            ),
            new Color(
                0.92f,
                0.18f,
                0.10f,
                1f
            ),
            (
                power -
                0.55f
            ) /
            0.45f
        );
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
}
