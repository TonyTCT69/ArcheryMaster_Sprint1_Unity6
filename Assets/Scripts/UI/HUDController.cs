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
    private Text powerValue;
    private Text windValue;
    private Text notificationText;
    private Text xpGainText;
    private Text scoreGainText;

    private Image powerFill;
    private Image pauseImage;
    private readonly Image[] heartImages = new Image[3];
    private Sprite heartFullSprite;
    private Sprite heartEmptySprite;
    private Button pauseButton;

    private CanvasGroup notificationGroup;
    private CanvasGroup xpGainGroup;
    private CanvasGroup scoreGainGroup;

    private GameObject pauseOverlay;
    private GameObject gameOverOverlay;

    private GameObject pauseQuitConfirmationOverlay;

    private Text gameOverLevelValue;
    private Text gameOverScoreValue;
    private Text gameOverEarnedXpValue;
    private Text gameOverEarnedCoinsValue;
    private GameObject gameOverFragmentPanel;
    private RectTransform gameOverFragmentContent;
    private string gameOverFragmentSignature = "";
    private bool gameOverActionHandled;

    private Rect lastSafeArea;
    private Vector2 lastScreenSize;

    private Texture2D pauseTexture;

    private float displayedPowerFill;

    private CanvasGroup rootCanvasGroup;
    private RectTransform scorePanelRect;
    private RectTransform levelPanelRect;
    private RectTransform livesPanelRect;
    private RectTransform powerBarRect;
    private RectTransform pauseButtonRect;
    private RectTransform windIndicatorRect;
    private bool gameplayTransformReferencesCaptured;
    private Vector2 pauseButtonReferenceAnchoredPosition;
    private Quaternion pauseButtonReferenceLocalRotation;
    private Vector3 pauseButtonReferenceLocalScale;

    private int previousScore = -1;
    private int previousLives = -1;
    private float scorePulse;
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
            displayedPowerFill = 0f;
            previousScore = -1;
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
        CreateWindIndicator();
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

        RectTransform lives =
            CreatePanel(
                "LivesPanel"
            );

        livesPanelRect = lives;

        CreateLivesDisplay(lives);
    }

    private void CreateLivesDisplay(RectTransform parent)
    {
        Text title =
            CreateText(
                parent,
                "Title",
                "VIES",
                21,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.82f, 0.28f, 1f)
            );

        title.rectTransform.anchorMin = new Vector2(0f, 0.58f);
        title.rectTransform.anchorMax = Vector2.one;
        title.rectTransform.offsetMin = Vector2.zero;
        title.rectTransform.offsetMax = Vector2.zero;

        heartFullSprite =
            Resources.Load<Sprite>(
                "Textures/UI/Hearts/Heart_Full");
        heartEmptySprite =
            Resources.Load<Sprite>(
                "Textures/UI/Hearts/Heart_Empty");

        GameObject containerObject =
            new GameObject(
                "HeartContainer",
                typeof(RectTransform),
                typeof(HorizontalLayoutGroup)
            );

        containerObject.transform.SetParent(parent, false);

        RectTransform container =
            containerObject.GetComponent<RectTransform>();
        container.anchorMin = new Vector2(0f, 0f);
        container.anchorMax = new Vector2(1f, 0.62f);
        container.offsetMin = new Vector2(24f, 4f);
        container.offsetMax = new Vector2(-24f, -2f);

        HorizontalLayoutGroup layout =
            containerObject.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 4f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        for (int index = 0; index < heartImages.Length; index++)
        {
            GameObject heartObject =
                new GameObject(
                    "HeartUI_" + (index + 1),
                    typeof(RectTransform),
                    typeof(Image),
                    typeof(LayoutElement)
                );

            heartObject.transform.SetParent(container, false);

            Image heart = heartObject.GetComponent<Image>();
            heart.sprite = heartFullSprite;
            heart.color = Color.white;
            heart.preserveAspect = true;
            heart.raycastTarget = false;

            LayoutElement element =
                heartObject.GetComponent<LayoutElement>();
            element.preferredWidth = 58f;
            element.preferredHeight = 58f;

            heartImages[index] = heart;
        }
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

        Image buttonHitArea = buttonObject.AddComponent<Image>();
        buttonHitArea.color = new Color(1f, 1f, 1f, 0.001f);

        GameObject iconObject = new GameObject("PauseIcon");
        iconObject.transform.SetParent(buttonObject.transform, false);
        pauseImage = iconObject.AddComponent<Image>();
        pauseImage.color = Color.white;
        pauseImage.preserveAspect = true;
        pauseImage.raycastTarget = false;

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
            buttonHitArea;

        MainMenuPressFeedback pauseFeedback =
            buttonObject.AddComponent<
                MainMenuPressFeedback
            >();

        pauseButton.onClick.AddListener(
            HandlePause
        );

        RectTransform rect = buttonHitArea.rectTransform;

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

        RectTransform iconRect = pauseImage.rectTransform;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;
    }

    private void CreateWindIndicator()
    {
        GameObject indicator = new GameObject("WindIndicator");
        indicator.transform.SetParent(safeAreaRect, false);
        Image background = indicator.AddComponent<Image>();
        background.color = new Color(0.12f, 0.07f, 0.025f, 0.92f);
        background.raycastTarget = false;
        Outline outline = indicator.AddComponent<Outline>();
        outline.effectColor = FruitGardenUITheme.RipeGold;
        outline.effectDistance = new Vector2(2f, -2f);
        windIndicatorRect = background.rectTransform;
        windIndicatorRect.anchorMin = windIndicatorRect.anchorMax = new Vector2(0.5f, 0f);
        windIndicatorRect.pivot = new Vector2(0.5f, 0f);
        windIndicatorRect.sizeDelta = new Vector2(170f, 58f);
        windValue = CreateText(indicator.transform, "Value", "0.0", 21,
            FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        Stretch(windValue.rectTransform);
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

        notificationText.font = CinzelTypography.Bold;

        notificationText.fontSize =
            44;

        notificationText.fontStyle = FontStyle.Normal;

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

        scoreGainText.font = CinzelTypography.Bold;

        scoreGainText.fontSize =
            27;

        scoreGainText.fontStyle = FontStyle.Normal;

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
            safeAreaRect,
            false
        );

        xpGainText =
            xpObject.AddComponent<
                Text
            >();

        xpGainText.font = CinzelTypography.Bold;

        xpGainText.fontSize =
            31;

        xpGainText.fontStyle = FontStyle.Normal;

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
                    820f
                )
            );

        CreateModalTitle(
            panel,
            "PARTIE TERMINÉE"
        );

        gameOverLevelValue =
            CreateStatLine(
                panel,
                "NIVEAU ATTEINT",
                new Vector2(
                    0f,
                    190f
                )
            );

        gameOverScoreValue =
            CreateStatLine(
                panel,
                "SCORE",
                new Vector2(
                    0f,
                    110f
                )
            );

        gameOverEarnedXpValue =
            CreateStatLine(
                panel,
                "EXP GAGNÉE",
                new Vector2(
                    0f,
                    30f
                )
            );

        gameOverEarnedCoinsValue =
            CreateStatLine(
                panel,
                "PIÈCES REMPORTÉES",
                new Vector2(
                    0f,
                    -50f
                )
            );

        CreateFragmentRewardPanel(panel);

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
                -325f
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
                -325f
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

    private void CreateFragmentRewardPanel(RectTransform parent)
    {
        gameOverFragmentPanel = new GameObject("FragmentRewardsPanel");
        gameOverFragmentPanel.transform.SetParent(parent, false);
        Image background = gameOverFragmentPanel.AddComponent<Image>();
        background.sprite = FruitGardenUITheme.GetPanelSprite();
        background.type = background.sprite != null
            ? Image.Type.Sliced : Image.Type.Simple;
        background.color = new Color(0.19f, 0.08f, 0.025f, 0.98f);
        Outline outline = gameOverFragmentPanel.AddComponent<Outline>();
        outline.effectColor = FruitGardenUITheme.RipeGold;
        outline.effectDistance = new Vector2(3f, -3f);
        RectTransform panelRect = background.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax =
            new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760f, 210f);
        panelRect.anchoredPosition = new Vector2(0f, -175f);

        Text title = CreateText(panelRect, "Title", "FRAGMENTS OBTENUS", 22,
            FontStyle.Bold, TextAnchor.MiddleCenter,
            FruitGardenUITheme.RipeGold);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0f, 42f);
        titleRect.anchoredPosition = new Vector2(0f, -8f);

        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(panelRect, false);
        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = new Vector2(22f, 15f);
        viewportRect.offsetMax = new Vector2(-22f, -54f);
        viewport.AddComponent<RectMask2D>();

        GameObject contentObject = new GameObject("Rewards");
        contentObject.transform.SetParent(viewport.transform, false);
        gameOverFragmentContent = contentObject.AddComponent<RectTransform>();
        gameOverFragmentContent.anchorMin = new Vector2(0f, 1f);
        gameOverFragmentContent.anchorMax = new Vector2(1f, 1f);
        gameOverFragmentContent.pivot = new Vector2(0.5f, 1f);
        gameOverFragmentContent.anchoredPosition = Vector2.zero;
        GridLayoutGroup grid = contentObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(345f, 66f);
        grid.spacing = new Vector2(18f, 8f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;
        ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = gameOverFragmentPanel.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = gameOverFragmentContent;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 24f;
    }

    private void RefreshFragmentRewardPanel(
        System.Collections.Generic.IReadOnlyList<EquipmentFragmentReward> rewards)
    {
        if (gameOverFragmentPanel == null || gameOverFragmentContent == null)
            return;
        gameOverFragmentPanel.SetActive(rewards != null && rewards.Count > 0);
        if (rewards == null || rewards.Count == 0)
        {
            gameOverFragmentSignature = "";
            return;
        }

        System.Text.StringBuilder signature = new System.Text.StringBuilder();
        for (int i = 0; i < rewards.Count; i++)
            signature.Append(rewards[i].equipmentId).Append(':')
                .Append(rewards[i].amount).Append(';');
        if (signature.ToString() == gameOverFragmentSignature)
            return;
        gameOverFragmentSignature = signature.ToString();

        for (int i = gameOverFragmentContent.childCount - 1; i >= 0; i--)
            Destroy(gameOverFragmentContent.GetChild(i).gameObject);
        for (int i = 0; i < rewards.Count; i++)
        {
            EquipmentFragmentReward reward = rewards[i];
            bool isEffectFragment =
                reward.equipmentId == EffectFragmentResource.Id;
            bool isBowFragment =
                reward.equipmentId == BowFragmentResource.Id;
            bool isArrowFragment =
                reward.equipmentId == ArrowFragmentResource.Id;
            CollectionCategory category =
                reward.equipmentType == EquipmentFamilyKind.Weapon
                    ? CollectionCategory.Bow : CollectionCategory.Arrow;
            EquipmentSkinDefinition skin = isEffectFragment ? null :
                EquipmentCustomization.GetSkin(category,
                    isBowFragment ? EquipmentCustomization.BowBaseSkinId :
                    EquipmentCustomization.ArrowBaseSkinId);

            GameObject row = new GameObject("Reward_" + reward.equipmentId);
            row.transform.SetParent(gameOverFragmentContent, false);
            Image rowBackground = row.AddComponent<Image>();
            rowBackground.sprite = FruitGardenUITheme.GetButtonSprite();
            rowBackground.type = rowBackground.sprite != null
                ? Image.Type.Sliced : Image.Type.Simple;
            rowBackground.color = new Color(0.31f, 0.14f, 0.04f, 0.92f);

            GameObject iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(row.transform, false);
            RawImage icon = iconObject.AddComponent<RawImage>();
            icon.texture = Resources.Load<Texture2D>(
                isEffectFragment
                    ? EffectFragmentResource.IconResourcePath
                    : skin.ResourcePath);
            icon.raycastTarget = false;
            RectTransform iconRect = icon.rectTransform;
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(54f, 54f);
            iconRect.anchoredPosition = new Vector2(9f, 0f);

            string resourceName = isEffectFragment
                ? EffectFragmentResource.DisplayName
                : isBowFragment ? BowFragmentResource.DisplayName
                : ArrowFragmentResource.DisplayName;
            if (reward.amount > 1)
                resourceName = resourceName.Replace("Fragment ", "Fragments ");
            Text name = CreateText(row.transform, "Name",
                "+" + reward.amount + " " + resourceName, 17,
                FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            name.rectTransform.anchorMin = Vector2.zero;
            name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(72f, 5f);
            name.rectTransform.offsetMax = new Vector2(-72f, -5f);

            Text amount = CreateText(row.transform, "Amount",
                string.Empty, 25, FontStyle.Bold,
                TextAnchor.MiddleCenter, FruitGardenUITheme.RipeGold);
            RectTransform amountRect = amount.rectTransform;
            amountRect.anchorMin = amountRect.anchorMax = new Vector2(1f, 0.5f);
            amountRect.pivot = new Vector2(1f, 0.5f);
            amountRect.sizeDelta = new Vector2(66f, 54f);
            amountRect.anchoredPosition = new Vector2(-8f, 0f);
        }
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

        MainMenuButtonVisualStyle.Apply(button, image, text);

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

        if (!gameOver)
            gameOverActionHandled = false;

        if (gameOver)
        {
            gameOverLevelValue.text =
                gameplay.HudLevel
                    .ToString("N0");

            gameOverScoreValue.text =
                gameplay.HudScore
                    .ToString();

            gameOverEarnedXpValue.text =
                "+" +
                gameplay.HudEarnedXpThisRun
                    .ToString("N0");

            gameOverEarnedCoinsValue.text =
                "+" +
                gameplay.HudEarnedCoinsThisRun
                    .ToString("N0");

            System.Collections.Generic.IReadOnlyList<EquipmentFragmentReward> fragmentRewards =
                EquipmentFragmentRewardService.GetSavedRewards(
                    GameManager.Instance != null
                        ? GameManager.Instance.GetSharedSave()
                        : SaveSystem.Load());
            RefreshFragmentRewardPanel(fragmentRewards);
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
        if (gameOverActionHandled)
            return;

        gameOverActionHandled = true;

        if (gameOverOverlay != null)
            gameOverOverlay.SetActive(false);

        GameController gameplay =
            GameController.Instance;

        if (gameplay != null)
            gameplay.RestartFromHud();
    }

    private void HandleReturnToMenu()
    {
        if (gameOverOverlay != null && gameOverOverlay.activeSelf)
        {
            if (gameOverActionHandled)
                return;

            gameOverActionHandled = true;
            gameOverOverlay.SetActive(false);
        }

        GameController gameplay =
            GameController.Instance;

        if (gameplay != null)
            gameplay.ReturnToMenuFromHud();
    }

    public void SetWind(
        float strength,
        string intensityLabel)
    {
        if (windValue != null)
        {
            string value = Mathf.Abs(strength).ToString("0.0");
            windValue.text = strength < -0.005f
                ? "← " + value
                : strength > 0.005f ? value + " →" : value;
        }

        // Valeur réelle fournie par LevelController et WindManager.
    }

    private void RefreshValues(
        GameController gameplay)
    {
        int currentScore =
            gameplay.HudScore;

        int currentLives =
            gameplay.HudLives;

        if (previousScore >= 0 &&
            currentScore != previousScore)
        {
            scorePulse = 1f;
        }

        if (previousLives >= 0 &&
            currentLives != previousLives)
        {
            livesPulse = 1f;
        }

        previousScore = currentScore;
        previousLives = currentLives;

        scoreValue.text =
            currentScore
                .ToString();

        if (levelValue != null)
            levelValue.text = gameplay.HudLevel.ToString();

        RefreshHeartSprites(currentLives);

        float power =
            gameplay.HudPower;

        bool showPowerGauge = gameplay.HudUsesPowerGauge;
        if (powerBarRect != null &&
            powerBarRect.gameObject.activeSelf != showPowerGauge)
            powerBarRect.gameObject.SetActive(showPowerGauge);

        if (showPowerGauge)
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

    public static string BuildLivesDisplay(int currentLives, int maximumLives)
    {
        int slots = Mathf.Max(0, maximumLives);
        int filled = Mathf.Clamp(currentLives, 0, slots);
        System.Text.StringBuilder display =
            new System.Text.StringBuilder(slots * 32);

        for (int index = 0; index < slots; index++)
        {
            if (index > 0)
                display.Append("  ");

            display.Append(
                index < filled
                    ? "<color=#EF3340>♥</color>"
                    : "<color=#FFFFFF>♥</color>");
        }

        return display.ToString();
    }

    private void RefreshHeartSprites(int currentLives)
    {
        int filled = Mathf.Clamp(currentLives, 0, heartImages.Length);

        for (int index = 0; index < heartImages.Length; index++)
        {
            Image heart = heartImages[index];
            if (heart == null)
                continue;

            Sprite expected =
                index < filled
                    ? heartFullSprite
                    : heartEmptySprite;

            if (heart.sprite != expected)
                heart.sprite = expected;
        }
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

        lives.sizeDelta =
            new Vector2(
                sideWidth,
                panelHeight
            );

        lives.anchoredPosition =
            new Vector2(
                margin +
                totalWidth -
                sideWidth,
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

        if (windIndicatorRect != null)
        {
            float powerRight = power.anchoredPosition.x + power.sizeDelta.x * 0.5f;
            float pauseLeft = 960f + pause.anchoredPosition.x - pause.sizeDelta.x;
            windIndicatorRect.anchoredPosition = new Vector2(
                (powerRight + pauseLeft) * 0.5f,
                42f);
        }

        pauseButtonReferenceAnchoredPosition =
            pause.anchoredPosition;
        pauseButtonReferenceLocalRotation =
            pause.localRotation;
        pauseButtonReferenceLocalScale =
            Vector3.one;
        gameplayTransformReferencesCaptured = true;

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

        // Le gain d'EXP reste une notification temporaire, sans recréer de
        // jauge ni de panneau de rang permanent.
        xpGain.anchorMin =
            new Vector2(0.5f, 1f);

        xpGain.anchorMax =
            new Vector2(0.5f, 1f);

        xpGain.pivot =
            new Vector2(0.5f, 1f);

        xpGain.sizeDelta =
            new Vector2(
                520f,
                wide ? 34f : 36f
            );

        xpGain.anchoredPosition =
            new Vector2(
                0f,
                -margin - 12f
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

    public void RestoreGameplayTransformReferences()
    {
        if (!gameplayTransformReferencesCaptured || pauseButtonRect == null)
            return;

        pauseButtonRect.anchoredPosition =
            pauseButtonReferenceAnchoredPosition;
        pauseButtonRect.localRotation =
            pauseButtonReferenceLocalRotation;
        pauseButtonRect.localScale =
            pauseButtonReferenceLocalScale;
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

        text.font = style == FontStyle.Normal
            ? CinzelTypography.Regular
            : CinzelTypography.Bold;

        text.fontSize =
            fontSize;

        text.fontStyle = FontStyle.Normal;

        text.alignment =
            alignment;

        text.color =
            color;

        text.raycastTarget =
            false;

        return text;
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
