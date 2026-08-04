using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public sealed class GameController : MonoBehaviour
{
    public static GameController Instance { get; private set; }
    public int HudScore
    {
        get
        {
            return score;
        }
    }

    // Niveau réel de la partie en cours.
    // Le HUD doit lire cette valeur plutôt que le niveau du système
    // ProgressionManager, qui appartient à une autre boucle de jeu.
    public int HudLevel
    {
        get
        {
            return Mathf.Max(
                1,
                level
            );
        }
    }

    public int HudLives
    {
        get
        {
            return Mathf.Max(
                0,
                lives
            );
        }
    }

    public int HudMaximumLives
    {
        get
        {
            return MaxLives;
        }
    }

    public int HudCombo
    {
        get
        {
            return combo;
        }
    }

    public int HudBestComboThisRun
    {
        get
        {
            return bestComboThisRun;
        }
    }

    public int HudEarnedXpThisRun
    {
        get
        {
            return Mathf.Max(
                0,
                earnedXpThisRun
            );
        }
    }

    // Official reward captured by FinalizeRunReward. Reading it never grants coins.
    public int HudEarnedCoinsThisRun
    {
        get
        {
            return Mathf.Max(0, finalRunCoins);
        }
    }

    public int HudRank
    {
        get
        {
            return
                save != null
                ? Mathf.Max(
                    1,
                    save.playerRank
                )
                : 1;
        }
    }

    public int HudXp
    {
        get
        {
            return
                save != null
                ? Mathf.Max(
                    0,
                    save.playerXp
                )
                : 0;
        }
    }

    public int HudRequiredXp
    {
        get
        {
            return GetXpRequiredForRank(
                HudRank
            );
        }
    }

    public float HudPower
    {
        get
        {
            return Mathf.Clamp01(
                charge01
            );
        }
    }

    public bool HudIsPaused
    {
        get
        {
            return state ==
                GameFlowState.Paused;
        }
    }

    public bool HudIsGameOver
    {
        get
        {
            return state ==
                GameFlowState.GameOver;
        }
    }

    public bool HudNotificationVisible
    {
        get
        {
            return
                Time.unscaledTime <
                notificationUntil &&
                !string.IsNullOrEmpty(
                    notificationText
                );
        }
    }

    public string HudNotificationText
    {
        get
        {
            return notificationText;
        }
    }

    public Color HudNotificationColor
    {
        get
        {
            return notificationColor;
        }
    }

    public float HudNotificationRemaining
    {
        get
        {
            return Mathf.Max(
                0f,
                notificationUntil -
                Time.unscaledTime
            );
        }
    }

    public bool HudXpGainVisible
    {
        get
        {
            return
                Time.unscaledTime <
                xpFlashUntil;
        }
    }

    public int HudLastXpGain
    {
        get
        {
            return lastXpGain;
        }
    }

    public float HudXpGainProgress
    {
        get
        {
            const float duration = 1.10f;
            return Mathf.Clamp01(
                1f - (xpFlashUntil - Time.unscaledTime) / duration
            );
        }
    }

    public bool HudScoreGainVisible
    {
        get
        {
            return Time.unscaledTime < scoreFlashUntil;
        }
    }

    public int HudLastScoreGain
    {
        get
        {
            return lastScoreGain;
        }
    }

    public void TogglePauseFromHud()
    {
        if (state ==
                GameFlowState.Playing ||
            state ==
                GameFlowState.Paused)
        {
            TogglePause();
        }
    }

    public void ResumeFromHud()
    {
        if (state ==
            GameFlowState.Paused)
        {
            TogglePause();
        }
    }

    public void RestartFromHud()
    {
        if (state ==
            GameFlowState.GameOver)
        {
            Restart();
        }
    }

    public void ReturnToMenuFromHud()
    {
        ReturnToMenu();
    }

    private bool generatedSceneCleaned;
    private enum WeatherType
    {
        Clear,
        Windy,
        Rain,
    }
    private Camera cam;
    private Transform world;
    private Transform bowPivot;
    private Vector3 bowReferenceLocalScale;
    private Transform arrowMount;
    private Transform arrowSpawn;
    private Transform arrowContainer;
    private Transform targetRoot;
    private Transform fruit;
    private Transform victim;
    private Transform victimVisual;
    private Transform victimHeadAnchor;
    private Transform victimVisualHeadAnchor;
    private Transform effectsRoot;
    private Transform playerRoot;
    private int layoutScreenWidth;
    private int layoutScreenHeight;
    private Rect layoutSafeArea;

    [SerializeField]
    private GameplayLayoutSettings gameplayLayout = new GameplayLayoutSettings();

    private Vector3 archerVisualRestPosition =
        new Vector3(
            0f,
            0.10f,
            0f
        );

    private Vector3 archerVisualRestScale =
        Vector3.one * 1.62f;

    private float livingAnimationPhase;

    private SpriteRenderer archerRenderer;
    private SpriteRenderer victimRenderer;
    private SpriteRenderer fruitRenderer;
    private PolygonCollider2D fruitCollider;
    private SpriteRenderer backgroundRenderer;
    private SpriteRenderer foregroundRenderer;
    private SpriteRenderer fruitGlowRenderer;
    private SpriteRenderer bowRenderer;
    [SerializeField]
    private IceTargetShatterEffect iceTargetShatterEffect;

    private Sprite[] archerFrames;
    private int currentArcherSkin;
    private Sprite[] victimFrames;
    private Sprite[] fruitSprites;
    private Sprite healingPotionSprite;
    private Sprite bowSprite;
    private Sprite[] bowSprites;
    private Sprite arrowSprite;
    private Sprite backgroundSprite;
    private Sprite foregroundSprite;
    private Sprite sparkSprite;
    private Sprite fragmentSprite;
    private Sprite leafSprite;
    private Sprite fruitHalfLeftSprite;
    private Sprite fruitHalfRightSprite;
    private Sprite brokenHeartSprite;
    private Sprite flashSprite;
    private Sprite rainDropSprite;
    private Sprite dustSprite;
    private Sprite woodSprite;
    private Sprite juiceSprite;
    private Sprite fruitGlowSprite;
    private Sprite chestSprite;
    private Sprite characterShadowSprite;
    private AudioClip forestTheme;
    private AudioSource musicSource;
    private AudioSource weatherAudioSource;
    private AudioClip rainLoopClip;
    private AudioClip windLoopClip;
    private readonly List<Transform> ambientLeaves = new();
    private readonly List<Transform> rainDrops = new();

    private Texture2D panel;
    private Texture2D hudPanel;
    private Texture2D button;
    private Texture2D overlay;
    private Texture2D windIcon;
    private Texture2D retroCard;
    private Texture2D retroTitleRibbon;
    private Texture2D retroButtonBlue;
    private Texture2D retroButtonRed;
    private Texture2D pauseIconResume;
    private Texture2D pauseIconRestart;
    private Texture2D pauseIconSettings;
    private Texture2D pauseIconMenu;
    private Texture2D pauseHudButton;

    private AudioClip perfectClip;
    private AudioClip comboClip;
    private AudioClip coinClip;

    private GameObject loadedArrow;
    private GameObject loadedArrowVisual;
    private Rigidbody2D loadedArrowBody;
    private readonly List<Transform> trajectoryDots = new();

    private SaveData save;
    private GameFlowState state = GameFlowState.Playing;

    private int score;
    private const int MaxLives = ProgressionManager.MaximumLives;
    private int lives = MaxLives;
    private int level = 1;
    private int combo;
    private int bestComboThisRun;
    private int currentFruit;
    [FormerlySerializedAs("healingPotionSpawnChance")]
    [SerializeField, Range(0f, 1f)]
    private float healingVialSpawnChanceAfterLifeLost =
        HealingPotionRules.DefaultSpawnChance;
    private bool currentTargetIsHealingPotion;
    private bool currentTargetIsGoldHealingPotion;
    private bool previousSpawnWasHealingPotion;
    private int pendingHealingVialAttempts;
    [SerializeField, Range(0f, 1f)]
    private float specialGoldTargetSpawnChance =
        SpecialGoldTargetSystem.GlobalSpawnChance;
    [SerializeField, Min(0)] private int minimumLevelsBetweenGoldVials = GoldRewardRules.MinimumLevelsBetweenGoldVials;
    private bool currentTargetIsGold;
    private GoldTargetSparkleFX goldTargetSparkleFx;
    private bool currentTargetResolved;

    private bool heartRestoredAtCheckpoint;
    private int roundCoins;
    private int finalRunCoins;
    private bool runRewardGranted;
    private bool runWasNewScoreRecord;
    private bool runWasNewLevelRecord;
    private bool runWasNewComboRecord;

    private bool charging;
    private bool canShoot = true;
    private float chargeStart;
    private float charge01;
    private float chargedShotPower;
    private float lockedChargedShotPower;
    private float lockedEffectiveShotPower;

    // Contrôle tactile mobile :
    // - la hauteur du doigt oriente l'arc ;
    // - le glissement vers la gauche augmente la puissance ;
    // - le relâchement déclenche le tir.
    private Vector2 shotDragStart;
    private Vector2 shotPointerPosition;
    private float shotStartAngle;
    private const float MinimumReleasePower = 0.04f;
    private const float PowerDragScreenRatio = 0.42f;

    // Correctif 19 : le flèche suit le geste de mise en puissance.
    // Un glissement vers la gauche fait reculer le flèche dans le même sens.
    private const float LoadedArrowMaxPullback = 0.58f;

    // La bande située à droite est laissée libre pour le geste système
    // Android (Retour / affichage de la barre de navigation en paysage).
    // Seul le DEBUT d'un tir y est refusé : un glissement commencé ailleurs
    // peut continuer jusque dans cette zone sans être interrompu.
    private const float AndroidRightGestureZoneRatio = 0.07f;
    private const float AndroidRightGestureZoneMinPixels = 72f;
    private const float AndroidRightGestureZoneMaxPixels = 160f;

    private float targetBaseY;
    private float targetAmplitude;
    private float targetSpeed;
    private float targetPhase;
    private float windStrength;

    private string notificationText = "";
    private Color notificationColor = Color.white;
    private float notificationUntil;
    private Vector3 cameraBasePosition;
    private float shakeUntil;
    private float shakeStrength;
    private float shakeStartedAt;
    private float shakeDuration;
    private Vector2 currentShakeOffset;
    private Vector2 shakeVelocity;
    private float shakeNoiseSeed;
    private float slowMotionUntil;

    // V6.0.3 : détente visible de l'arc, ressort amorti et flash au départ.
    // Le système reste entièrement piloté par script : aucun prefab requis.
    private Vector3 bowRestLocalPosition;
    private Transform weaponRig;
    private EvoraSegmentedRig evoraSegmentedRig;
    private StickmanPoseRig stickmanPoseRig;
    private GameplayLayoutSettings.CharacterWeaponVisualProfile
        activeWeaponVisualProfile;
    private enum EvoraWeaponAnimationState
    {
        Idle,
        BeginAim,
        AimLoop,
        Fire,
        Recover,
        Reload,
        ReturnToIdle
    }

    public bool HudUsesPowerGauge => true;
    private EvoraWeaponAnimationState evoraWeaponAnimationState;
    private float evoraWeaponAnimationStartedAt;
    private bool evoraReleaseEventPending;
    private Vector3 bowPoseReferenceLocalPosition;
    private Quaternion bowPoseReferenceLocalRotation;
    private Vector3 bowPoseReferenceLocalScale;
    private bool bowPoseInitialized;
    private bool runTransformReferencesCaptured;
    private Vector3 worldReferencePosition;
    private Quaternion worldReferenceRotation;
    private Vector3 worldReferenceScale;
    private Vector3 playerReferencePosition;
    private Quaternion playerReferenceRotation;
    private Vector3 playerReferenceScale;
    private Vector3 archerReferenceLocalPosition;
    private Quaternion archerReferenceLocalRotation;
    private Vector3 archerReferenceLocalScale;
    private Vector3 arrowSpawnReferenceLocalPosition;
    private Quaternion arrowSpawnReferenceLocalRotation;
    private Vector3 arrowSpawnReferenceLocalScale;
    private Vector3 targetReferencePosition;
    private Quaternion targetReferenceRotation;
    private Vector3 targetReferenceScale;
    private Vector3 victimReferenceLocalPosition;
    private Quaternion victimReferenceLocalRotation;
    private Vector3 victimReferenceLocalScale;
    private float targetBaseYReference;
    private float bowReleaseStartedAt = -10f;
    private float bowReleaseDuration = 0.42f;
    private float bowReleaseStrength;
    private float bowReleaseSeed;
    private float bowReleaseBaseLocalAngle;
    private float currentAimAngle;
    private float lockedShotAngle;
    private Vector2 lockedShotDirection;
    private Vector3 lockedSpawnPosition;
    private Quaternion lockedSpawnRotation;
    private Quaternion lockedAimRootRotation;
    private bool isShotAngleLocked;
    private bool projectileReleased;

    private int lastXpGain;
    private int earnedXpThisRun;
    private float xpFlashUntil;
    private int activeCharacterId;
    private int activeBowId;
    private int activeArrowId;
    private readonly CompletedLevelExperienceRewardTracker
        completedLevelExperienceRewardTracker =
            new CompletedLevelExperienceRewardTracker();

    // Correctif 31 : le gain de score est animé directement dans
    // l'encart SCORE du HUD, et non dans l'effet central du combo.
    private float scoreFlashUntil;
    private int lastScoreGain;
    private bool chestRewardVisible;
    private int chestCoinReward;

    private WeatherType currentWeather = WeatherType.Clear;
    private SpriteRenderer fogOverlayRenderer;
    private string weatherLabel = "CLAIR";
    private float normalCameraSize = 5f;
    private float targetCameraSize = 5f;
    private float victimReactionUntil;
    private int victimHitCount;
    private float heartBreakUntil;
    private int displayedLives = 3;
    private GUIStyle hudStyle;
    private GUIStyle centerStyle;
    private GUIStyle titleStyle;
    private GUIStyle buttonStyle;
    private GUIStyle notificationStyle;
    private bool pointerWasDown;
    private float blockGameplayInputUntil;
    private bool pauseSettingsOpen;
    private bool pauseQuitConfirmationOpen;
    private bool tutorialVisible;
    private bool roundSummaryVisible;
    private double uncommittedPlayTimeSeconds;
    private bool applicationHasFocus = true;
    private int roundSummaryReward;
    private int roundSummaryLevel;

    private const float ChargeDuration = 1.15f;
    private const float MinPower = 9.5f;
    private const float MaxPower = GameplayTuning.DefaultShotPower;

    // Correctif 14 : taille visuelle unique du Flèche de Base à toutes les étapes.
    private const float ArrowVisualScale = 1.35f;
    // The bow family uses 256 px arrows at 100 PPU. Keep one gameplay scale
    // for every tier and for both the loaded and launched instances.
    private const float BowArrowVisualScale = 0.58f;

    // Échelles de référence des personnages avant le facteur de mise en scène.
    // GameplayLayoutSettings applique le facteur global aux références
    // historiques sans accumulation à chaque nouvelle manche.
    // Visuals only: 20% smaller. Gameplay roots, hitboxes, weapon and fruit
    // retain their existing scales.
    private const float CharacterVisualScaleFactor =
        1.12f * GameplayLayoutSettings.CharacterVisualReduction;
    private const float ArcherBaseScale = 1.62f;
    private const float VictimBaseScale = 1.56f;
    // The 512 px victim texture has 8 transparent pixels below the visible
    // feet and is created at 360 PPU with a centered pivot.
    private const float VictimVisualBaselineY = -248f / 360f;
    private static readonly Vector2 VictimBodyHitboxSize =
        new Vector2(0.34f, 0.86f) *
        GameplayLayoutSettings.CharacterVisualReduction;
    private static readonly Vector2 VictimBodyHitboxOffset =
        new Vector2(
            0.01f * GameplayLayoutSettings.CharacterVisualReduction,
            GameplayLayoutSettings.ScaleFromFixedBaseline(
                -0.16f,
                VictimVisualBaselineY,
                GameplayLayoutSettings.CharacterVisualReduction));
    private static readonly Vector2 VictimHeadHitboxPosition =
        new Vector2(
            0.01f * GameplayLayoutSettings.CharacterVisualReduction,
            GameplayLayoutSettings.ScaleFromFixedBaseline(
                0.55f,
                VictimVisualBaselineY,
                GameplayLayoutSettings.CharacterVisualReduction));
    private const float VictimHeadHitboxRadius =
        0.195f * GameplayLayoutSettings.CharacterVisualReduction;
    private static readonly Vector2 VictimHeadAnchorPosition =
        new Vector2(
            0.01f * GameplayLayoutSettings.CharacterVisualReduction,
            GameplayLayoutSettings.ScaleFromFixedBaseline(
                0.78f,
                VictimVisualBaselineY,
                GameplayLayoutSettings.CharacterVisualReduction));

    // V4 Sprint 5 : fruits smaller and resting directly on the victim's head.
    private const float FruitScaleFactor = 0.60f;
    private const float TargetSizeMultiplier = 1.21f;
    private float currentFruitBaseScale = 0.60f;

    private void AcquireSharedSave()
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

    private void CommitSharedSave()
    {
        if (save == null)
            AcquireSharedSave();

        save.SanitizeForV4();

        if (GameManager.Instance != null)
        {
            if (!object.ReferenceEquals(
                    GameManager.Instance.Save,
                    save))
            {
                GameManager.Instance
                    .ReplaceSharedSave(
                        save,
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
                save
            );
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Le GameController est créé uniquement pour démarrer une partie.
        // L'écran actif devient explicitement le HUD au lieu de passer par
        // Screen.None, qui pouvait masquer le menu et bloquer sa navigation.
        if (UIManager.Instance != null)
            UIManager.Instance.ResetToHUD();

        AcquireSharedSave();

        // Compatibilité des anciennes sauvegardes :
        // la sélection de monde n'est plus utilisée.
        ArenaCatalog.ResolveAndRepair(save);
        DailyQuestSystem.EnsureToday(save);
        tutorialVisible = !save.tutorialCompleted;
        roundSummaryVisible = false;
        chestRewardVisible = false;
        chestCoinReward = 0;
        earnedXpThisRun = 0;
        xpFlashUntil = 0f;
        scoreFlashUntil = 0f;
        lastScoreGain = 0;

        save.totalGames++;
        save.dailyGames++;
        EquipmentFragmentRewardService.BeginRun(save);
        CommitSharedSave();

        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Application.targetFrameRate = 60;
        QualitySettings.SetQualityLevel(
            Mathf.Clamp(save.qualityLevel,0,QualitySettings.names.Length - 1),
            true
        );

        LoadAssets();
        CreateScene();
        SetupAmbientMusic();
        StartRound();
        CaptureRunTransformReferences();

        if (UIManager.Instance != null)
            UIManager.Instance.ResetToHUD();
    }

    private void OnEnable()
    {
        Time.timeScale = 1f;

        if (UIManager.Instance != null)
            UIManager.Instance.ResetToHUD();

        ResetShotInput(
            0.25f
        );
    }

    private bool IsGameplayInterfaceActive()
    {
        // GameController n'existe que pendant une partie.
        // Son état enabled devient donc la source de vérité.
        // Cela évite qu'un écran UIManager mal synchronisé bloque
        // entièrement le HUD et les entrées du gameplay.
        return
            enabled &&
            gameObject.activeInHierarchy;
    }

    private void ResetShotInput(
        float blockDuration = 0.18f)
    {
        charging = false;
        charge01 = 0f;
        chargedShotPower = MinPower;
        lockedChargedShotPower = MinPower;
        lockedEffectiveShotPower = MinPower;
        pointerWasDown = false;
        if (loadedArrow != null)
            SetEvoraWeaponAnimationState(
                EvoraWeaponAnimationState.ReturnToIdle);

        shotDragStart =
            Vector2.zero;

        shotPointerPosition =
            Vector2.zero;

        if (normalCameraSize > 0f)
        {
            targetCameraSize =
                normalCameraSize;
        }

        blockGameplayInputUntil =
            Mathf.Max(
                blockGameplayInputUntil,
                Time.unscaledTime +
                blockDuration
            );

        SetTrajectoryVisible(
            false
        );

        ResetLoadedArrowPullback();
    }

    private bool IsPointerOverGameplayButton()
    {
        Vector2 pointer =
            GetPointerPositionGUI();

        if (GetPauseButtonRect().Contains(
                pointer))
        {
            return true;
        }

        if (state ==
            GameFlowState.Paused)
        {
            if (pauseQuitConfirmationOpen)
            {
                GetPauseQuitConfirmationRects(
                    out Rect confirm,
                    out Rect cancel
                );

                return
                    confirm.Contains(pointer) ||
                    cancel.Contains(pointer);
            }

            GetPauseButtonRects(
                out Rect resume,
                out Rect menu
            );

            return
                resume.Contains(pointer) ||
                menu.Contains(pointer);
        }

        if (state ==
            GameFlowState.GameOver)
        {
            GetGameOverButtonRects(
                out Rect retry,
                out Rect menu
            );

            return
                retry.Contains(pointer) ||
                menu.Contains(pointer);
        }

        return false;
    }

    private void Update()
    {
        if (state == GameFlowState.Playing &&
            Time.timeScale > 0f &&
            applicationHasFocus)
        {
            uncommittedPlayTimeSeconds += Time.unscaledDeltaTime;
        }

        if (!IsGameplayInterfaceActive())
        {
            ResetShotInput();
            return;
        }

        UpdateScreenShake();
        UpdateSlowMotion();
        UpdateAimCamera();
        RefreshGameplayLayoutForDisplayChange();

        if (backgroundRenderer != null)
            FitBackgroundToCamera();
        if (foregroundRenderer != null)
            FitRendererToCamera(foregroundRenderer);
        AnimateCharacters();
        HandleMenuButtons();

        if (tutorialVisible || roundSummaryVisible)
            return;

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            TogglePause();

        if (state != GameFlowState.Playing)
            return;

        if (Time.unscaledTime < blockGameplayInputUntil)
            return;

        AnimateTarget();

        if (!canShoot)
            return;

        if (PointerDownThisFrame() &&
            loadedArrow != null &&
            IsShotStartAllowed(PointerPosition()) &&
            !IsPointerOverGameplayButton())
        {
            BeginTouchShot();
        }

        if (charging && PointerHeld())
        {
            UpdateTouchShot();
        }

        if (charging && PointerUpThisFrame())
        {
            ReleaseTouchShot();
        }
    }

    private void LateUpdate()
    {
        if (isShotAngleLocked && !projectileReleased && bowPivot != null)
            bowPivot.rotation = lockedAimRootRotation;
    }

    private void HandleMenuButtons()
    {
        if (!IsGameplayInterfaceActive())
        {
            pointerWasDown = false;
            return;
        }

        bool pointerDown = Input.GetMouseButton(0) || Input.touchCount > 0;
        bool pointerReleased = pointerWasDown && !pointerDown;
        pointerWasDown = pointerDown;

        if (!pointerReleased)
            return;

        Vector2 pointer = GetPointerPositionGUI();

        if (tutorialVisible)
        {
            Rect tutorialButton = GetTutorialButtonRect();

            if (tutorialButton.Contains(pointer))
            {
                tutorialVisible = false;
                save.tutorialCompleted = true;
                CommitSharedSave();
                AudioManager.Instance.PlayClick();
            }

            return;
        }

        if (roundSummaryVisible)
        {
            Rect continueRect = GetRoundSummaryContinueRect();

            if (continueRect.Contains(pointer))
            {
                roundSummaryVisible = false;
                AudioManager.Instance.PlayClick();
                StartRound();
            }

            return;
        }





        // Le bouton Pause est désormais géré uniquement par le Canvas HUD.
    }

    private Vector2 GetPointerPositionGUI()
    {
        Vector2 position = Input.touchCount > 0
            ? Input.GetTouch(0).position
            : (Vector2)Input.mousePosition;

        position.y = Screen.height - position.y;
        return position;
    }

    private Rect GetPauseButtonRect()
    {
        Rect safe =
            GetSafeScreenRect();

        float margin =
            Mathf.Max(
                20f,
                safe.width * 0.018f
            );

        float size =
            Mathf.Clamp(
                safe.height * 0.12f,
                90f,
                150f
            );

        return new Rect(
            safe.xMax -
            margin -
            size,
            safe.yMax -
            margin -
            size,
            size,
            size
        );
    }

    private void GetPauseButtonRects(
        out Rect resume,
        out Rect menu)
    {
        float width =
            Mathf.Min(
                Screen.width * 0.50f,
                820f
            );

        float height =
            Mathf.Min(
                Screen.height * 0.70f,
                720f
            );

        Rect panelRect =
            new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height
            );

        float buttonWidth =
            width * 0.72f;

        float buttonHeight =
            height * 0.16f;

        float x =
            panelRect.x +
            (width - buttonWidth) * 0.5f;

        resume =
            new Rect(
                x,
                panelRect.y +
                height * 0.36f,
                buttonWidth,
                buttonHeight
            );

        menu =
            new Rect(
                x,
                panelRect.y +
                height * 0.60f,
                buttonWidth,
                buttonHeight
            );
    }

    private void GetPauseSettingsRects(
        out Rect soundRect,
        out Rect vibrationRect,
        out Rect shakeRect,
        out Rect closeRect)
    {
        float width = Mathf.Min(Screen.width * 0.46f,700f);
        float height = Screen.height * 0.68f;
        Rect panelRect = new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height
        );

        soundRect = new Rect(
            panelRect.x + width * 0.14f,
            panelRect.y + height * 0.25f,
            width * 0.72f,
            height * 0.12f
        );
        vibrationRect = new Rect(
            panelRect.x + width * 0.14f,
            panelRect.y + height * 0.42f,
            width * 0.72f,
            height * 0.12f
        );
        shakeRect = new Rect(
            panelRect.x + width * 0.14f,
            panelRect.y + height * 0.59f,
            width * 0.72f,
            height * 0.12f
        );
        closeRect = new Rect(
            panelRect.x + width * 0.29f,
            panelRect.y + height * 0.78f,
            width * 0.42f,
            height * 0.12f
        );
    }

    private void GetGameOverButtonRects(
        out Rect retry,
        out Rect menu)
    {
        Rect safe =
            GetSafeScreenRect();

        float panelWidth =
            Mathf.Min(
                safe.width * 0.72f,
                1120f
            );

        float panelHeight =
            Mathf.Min(
                safe.height * 0.82f,
                820f
            );

        Rect panelRect =
            new Rect(
                safe.x +
                (safe.width - panelWidth) * 0.5f,
                safe.y +
                (safe.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight
            );

        float gap =
            panelWidth * 0.035f;

        float availableWidth =
            panelWidth * 0.78f -
            gap;

        float retryWidth =
            availableWidth * 0.47f;

        float quitWidth =
            availableWidth * 0.53f;

        float buttonHeight =
            Mathf.Clamp(
                panelHeight * 0.12f,
                76f,
                112f
            );

        float startX =
            panelRect.x +
            panelWidth * 0.11f;

        float buttonY =
            panelRect.yMax -
            panelHeight * 0.16f;

        retry =
            new Rect(
                startX,
                buttonY,
                retryWidth,
                buttonHeight
            );

        menu =
            new Rect(
                startX +
                retryWidth +
                gap,
                buttonY,
                quitWidth,
                buttonHeight
            );
    }

    private void GetPauseQuitConfirmationRects(
        out Rect cancelRect,
        out Rect confirmRect)
    {
        float width =
            Mathf.Min(
                Screen.width * 0.58f,
                920f
            );

        float height =
            Mathf.Min(
                Screen.height * 0.64f,
                650f
            );

        Rect panelRect =
            new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height
            );

        float cancelWidth =
            width * 0.34f;

        float confirmWidth =
            width * 0.38f;

        float buttonHeight =
            height * 0.17f;

        float buttonY =
            panelRect.y +
            height * 0.73f;

        cancelRect =
            new Rect(
                panelRect.x +
                width * 0.08f,
                buttonY,
                cancelWidth,
                buttonHeight
            );

        confirmRect =
            new Rect(
                panelRect.xMax -
                width * 0.08f -
                confirmWidth,
                buttonY,
                confirmWidth,
                buttonHeight
            );
    }

    private void UpdateScreenShake()
    {
        if (cam == null)
            return;

        float now = Time.unscaledTime;
        float delta = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        Vector2 desiredOffset = Vector2.zero;

        if (now < shakeUntil && shakeDuration > 0f)
        {
            float progress = Mathf.Clamp01((now - shakeStartedAt) / shakeDuration);
            float envelope = 1f - progress;
            envelope *= envelope;

            float frequency = 31f;
            float sampleTime = now * frequency;
            float noiseX = Mathf.PerlinNoise(shakeNoiseSeed, sampleTime) * 2f - 1f;
            float noiseY = Mathf.PerlinNoise(shakeNoiseSeed + 19.73f, sampleTime) * 2f - 1f;
            desiredOffset = new Vector2(noiseX, noiseY) * shakeStrength * envelope;
        }

        currentShakeOffset = Vector2.SmoothDamp(
            currentShakeOffset,
            desiredOffset,
            ref shakeVelocity,
            now < shakeUntil ? 0.018f : 0.055f,
            Mathf.Infinity,
            delta
        );

        cam.transform.position = cameraBasePosition +
                                 new Vector3(currentShakeOffset.x,currentShakeOffset.y,0f);
    }

    private void StartScreenShake(float duration, float strength)
    {
        if (save == null || !save.screenShakeEnabled)
            return;

        duration = Mathf.Max(0.02f,duration);
        strength = Mathf.Max(0f,strength);

        float now = Time.unscaledTime;
        float remaining = Mathf.Max(0f,shakeUntil - now);
        shakeStartedAt = now;
        shakeDuration = Mathf.Max(duration,remaining);
        shakeUntil = now + shakeDuration;
        shakeStrength = Mathf.Max(shakeStrength * 0.72f,strength);
        shakeNoiseSeed = Random.Range(0f,1000f);
    }

    private void UpdateSlowMotion()
    {
        if (state == GameFlowState.Paused)
            return;

        if (slowMotionUntil > 0f && Time.unscaledTime >= slowMotionUntil)
        {
            slowMotionUntil = 0f;
            Time.timeScale = 1f;
        }
    }

    private void StartPerfectSlowMotion()
    {
        Time.timeScale = 0.35f;
        slowMotionUntil = Time.unscaledTime + 0.28f;
    }

    private void LoadAssets()
    {
        int archerSkin = Mathf.Clamp(save.selectedArcherSkin, 0, 6);
        if (CollectionManager.Instance != null)
        {
            CollectionItemData stableCharacter =
                CollectionManager.Instance.GetCharacter(save.equippedCharacterId);
            if (stableCharacter != null)
                archerSkin = stableCharacter.Id;
        }

        activeCharacterId = archerSkin;
        EquipmentCustomization.Migrate(save);
        EvolvingEquipmentFamilies.Sanitize(save);
        activeBowId = EquipmentCustomization.GetLegacyId(
            EquipmentCustomization.GetFamily(CollectionCategory.Bow), save.equippedBowId);
        activeArrowId = EquipmentCustomization.GetLegacyId(
            EquipmentCustomization.GetFamily(CollectionCategory.Arrow), save.selectedProjectileSkinId);

        currentArcherSkin = archerSkin;

        int evolutionLevel =
            CharacterEvolutionSystem.GetEvolutionLevel(
                save,
                archerSkin
            );

        // Les deux archers utilisent exactement trois poses :
        // 0 = statique, 1 = tir/arc armée, 2 = relâché/recul.
        archerFrames = new Sprite[3];

        for (int poseIndex = 0;
             poseIndex < archerFrames.Length;
             poseIndex++)
        {
            archerFrames[poseIndex] =
                CharacterEvolutionSystem.LoadFrame(
                    archerSkin,
                    evolutionLevel,
                    poseIndex,
                    360f
                );
        }

        victimFrames = new[]
        {
            LoadSprite("Characters/Victims/victim_16bit_0",360f),
            LoadSprite("Characters/Victims/victim_16bit_1",360f),
            LoadSprite("Characters/Victims/victim_16bit_2",360f),
            LoadSprite("Characters/Victims/victim_16bit_3",360f),
            LoadSprite("Characters/Victims/victim_16bit_4",360f)
        };

        // Correctif 33 - Phase 3 : les cibles du gameplay suivent désormais
        // la Collection (17 fruits actifs + 8 légumes). L'index 5 reste vide
        // pour préserver l'identifiant historique de la pêche sans l'activer.
        // Une ressource manquante
        // est exclue par CollectionManager, jamais remplacée par un fruit.
        fruitSprites = new[]
        {
            LoadSprite("Gameplay/Fruits/fruit_00_apple_red",288f),
            LoadSprite("Gameplay/Fruits/fruit_01_grapes_purple",288f),
            LoadSprite("Gameplay/Fruits/fruit_02_pineapple",288f),
            LoadSprite("Gameplay/Fruits/fruit_04_banana",288f),
            LoadSprite("Gameplay/Fruits/fruit_05_watermelon_red",288f),
            null,
            LoadSprite("Gameplay/Fruits/fruit_09_lemon",288f),
            LoadSprite("Gameplay/Fruits/fruit_10_orange",288f),
            LoadSprite("Gameplay/Fruits/fruit_11_pear_green",288f),
            LoadSprite("Gameplay/Fruits/fruit_17_strawberry",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_00_tomato",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_01_carrot",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_02_pepper",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_03_cucumber",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_04_eggplant",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_05_onion",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_06_corn",288f),
            LoadSprite("Gameplay/Vegetables/vegetable_07_broccoli",288f),
            LoadSprite("Gameplay/Fruits/fruit_23_raspberry",288f),
            LoadSprite("Gameplay/Fruits/fruit_03_cherries",288f),
            LoadSprite("Gameplay/Fruits/fruit_26_melon_slice",288f),
            LoadSprite("Gameplay/Fruits/fruit_24_lychee",288f),
            LoadSprite("Gameplay/Fruits/fruit_28_mango",288f),
            LoadSprite("Gameplay/Fruits/fruit_20_dragonfruit",288f),
            LoadSprite("Gameplay/Fruits/fruit_29_papaya",288f),
            LoadSprite("Gameplay/Fruits/fruit_30_guava",288f)
        };

        healingPotionSprite =
            LoadSprite("Gameplay/Special/healing_potion",288f);

        bowSprites = new[]
        {
            LoadSprite("Gameplay/bow_hunter",328f),
            LoadSprite("Gameplay/bow_royal",328f),
            LoadSprite("Gameplay/bow_frost",328f),
            LoadSprite("Gameplay/bow_dragon",328f)
        };

        int bowIndex = Mathf.Clamp(activeBowId,0,bowSprites.Length - 1);
        bowSprite = bowSprites[bowIndex];
        EquipmentSkinDefinition selectedBowSkin =
            EquipmentCustomization.GetSkin(CollectionCategory.Bow,
                save.equippedBowId);
        if (selectedBowSkin != null &&
            !string.IsNullOrWhiteSpace(selectedBowSkin.GameplayResourcePath))
            bowSprite = LoadSprite(
                selectedBowSkin.GameplayResourcePath.Replace("Textures/", ""), 100f);
        bool usingBowFamily = EvolvingEquipmentFamilies.Bow.Tiers.Exists(
            tier => tier.Id == save.equippedBowId);
        if (usingBowFamily)
        {
            EvolvingEquipmentFamily bowFamily = EvolvingEquipmentFamilies.Bow;
            EvolvingEquipmentTier equippedBow = bowFamily.Tiers.Find(
                tier => tier.Id == save.equippedBowId);
            if (equippedBow == null) equippedBow = bowFamily.Tiers[0];
            bowSprite = LoadSprite(
                equippedBow.GameplayResourcePath.Replace("Textures/", ""), 100f);
        }
        EquipmentSkinDefinition evolvedArrow =
            ArrowEvolutionSystem.GetVisualSkin(save, save.selectedProjectileSkinId);
        EquipmentSkinDefinition selectedArrowSkin =
            EquipmentCustomization.GetSkin(CollectionCategory.Arrow,
                save.selectedProjectileSkinId);
        if (selectedArrowSkin != null &&
            !string.IsNullOrWhiteSpace(selectedArrowSkin.GameplayResourcePath))
            evolvedArrow = selectedArrowSkin;
        int arrowIndex = evolvedArrow != null
            ? evolvedArrow.LegacyId : activeArrowId;

        int arrowSpriteIndex = arrowIndex >= 4 ? arrowIndex + 1 : arrowIndex;
        arrowSprite = selectedArrowSkin != null &&
            !string.IsNullOrWhiteSpace(selectedArrowSkin.GameplayResourcePath)
            ? LoadSprite(selectedArrowSkin.GameplayResourcePath.Replace("Textures/",""),100f)
            : LoadSprite("Gameplay/Arrows/arrow_" + arrowSpriteIndex,720f);
        if (usingBowFamily &&
            (selectedArrowSkin == null ||
             string.IsNullOrWhiteSpace(selectedArrowSkin.GameplayResourcePath)))
        {
            EvolvingEquipmentFamily arrowFamily = EvolvingEquipmentFamilies.Arrow;
            EvolvingEquipmentTier equippedArrow = arrowFamily.Tiers.Find(
                tier => tier.Id == save.selectedArrowId);
            if (equippedArrow == null) equippedArrow = arrowFamily.Tiers[0];
            arrowSprite = LoadSprite(
                equippedArrow.GameplayResourcePath.Replace("Textures/", ""), 100f);
        }
        // Les sprites 4 et 5 seront fournis par l'utilisateur. Le flèche neutre
        // existant évite toute référence manquante jusque-là.
        if (arrowSprite == null)
            arrowSprite = LoadSprite("Gameplay/Arrows/arrow_0",720f);
        sparkSprite = LoadSprite("Gameplay/fx_spark",128f);
        fragmentSprite = LoadSprite("Gameplay/fx_fragment",128f);
        rainDropSprite = LoadSprite("Environment/rain_drop",64f);
        dustSprite = LoadSprite("Gameplay/fx_dust",128f);
        woodSprite = LoadSprite("Gameplay/fx_wood",128f);
        juiceSprite = LoadSprite("Gameplay/fx_juice",128f);
        fruitGlowSprite = LoadSprite("Gameplay/fx_fruit_glow",256f);
        chestSprite = LoadSprite("Gameplay/icon_chest",256f);
        characterShadowSprite = null;
        leafSprite = LoadSprite("Environment/leaf",96f);
        fruitHalfLeftSprite = LoadSprite("Gameplay/fruit_half_left",144f);
        fruitHalfRightSprite = LoadSprite("Gameplay/fruit_half_right",144f);
        brokenHeartSprite = LoadSprite("Gameplay/broken_heart",144f);
        flashSprite = LoadSprite("Gameplay/fx_flash",128f);
        forestTheme = Resources.Load<AudioClip>("Audio/forest_theme");

        ArenaDefinition arena = ArenaCatalog.ResolveAndRepair(save);
        Sprite importedArenaSprite = arena != null
            ? Resources.Load<Sprite>(arena.gameplayBackgroundResourcePath)
            : null;
        Texture2D arenaTexture = importedArenaSprite == null && arena != null
            ? Resources.Load<Texture2D>(arena.gameplayBackgroundResourcePath)
            : null;
        backgroundSprite = importedArenaSprite != null
            ? importedArenaSprite
            : arenaTexture != null
            ? Sprite.Create(
                arenaTexture,
                new Rect(0, 0, arenaTexture.width, arenaTexture.height),
                new Vector2(.5f, .5f),
                153.6f)
            : LoadWorldBackground("forest_background");
        foregroundSprite = arena != null &&
            !string.IsNullOrWhiteSpace(arena.optionalForegroundResourcePath)
            ? Resources.Load<Sprite>(arena.optionalForegroundResourcePath)
            : null;

        panel = Resources.Load<Texture2D>("Textures/UI/panel");
        button = Resources.Load<Texture2D>(
            "Textures/Menu/CenterNavigationButton");
        hudPanel = Resources.Load<Texture2D>("Textures/UI/hud_panel");
        windIcon = Resources.Load<Texture2D>("Textures/Gameplay/icon_wind");

        retroCard =
            Resources.Load<Texture2D>("Textures/UI/retro_card");
        retroTitleRibbon =
            Resources.Load<Texture2D>("Textures/UI/retro_title_ribbon");
        retroButtonBlue =
            Resources.Load<Texture2D>("Textures/UI/retro_button_blue");
        retroButtonRed =
            Resources.Load<Texture2D>("Textures/UI/retro_button_red");

        pauseIconResume =
            Resources.Load<Texture2D>("Textures/UI/Icons/icon_play");
        pauseIconRestart =
            Resources.Load<Texture2D>("Textures/UI/Icons/icon_restart");
        pauseIconSettings =
            Resources.Load<Texture2D>("Textures/UI/Icons/icon_settings");
        pauseIconMenu =
            Resources.Load<Texture2D>("Textures/UI/Icons/icon_home");
        pauseHudButton =
            Resources.Load<Texture2D>(
                "Textures/UI/Icons/icon_pause"
            );

        panel.filterMode = FilterMode.Point;
        button.filterMode = FilterMode.Point;

        if (hudPanel != null)
            hudPanel.filterMode = FilterMode.Point;

        if (windIcon != null)
            windIcon.filterMode = FilterMode.Bilinear;

        SetRetroTextureFilter(retroCard);
        SetRetroTextureFilter(retroTitleRibbon);
        SetRetroTextureFilter(retroButtonBlue);
        SetRetroTextureFilter(retroButtonRed);
        SetRetroTextureFilter(pauseIconResume);
        SetRetroTextureFilter(pauseIconRestart);
        SetRetroTextureFilter(pauseIconSettings);
        SetRetroTextureFilter(pauseIconMenu);
        if (pauseHudButton != null)
        {
            pauseHudButton.filterMode =
                FilterMode.Bilinear;

            pauseHudButton.wrapMode =
                TextureWrapMode.Clamp;
        }

        overlay = MakeTexture(new Color(0f,0f,0f,0.58f));

        perfectClip = Resources.Load<AudioClip>("Audio/perfect");
        comboClip = Resources.Load<AudioClip>("Audio/combo");
        coinClip = Resources.Load<AudioClip>("Audio/coin");
        rainLoopClip = Resources.Load<AudioClip>("Audio/rain_loop");
        windLoopClip = Resources.Load<AudioClip>("Audio/wind_loop");
    }

    private Sprite LoadWorldBackground(string resourceName)
    {
        Texture2D texture =
            Resources.Load<Texture2D>(
                "Textures/Environment/" + resourceName
            );

        if (texture == null)
        {
            Debug.LogError("Fond introuvable : " + resourceName);
            return null;
        }

        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        return Sprite.Create(
            texture,
            new Rect(0,0,texture.width,texture.height),
            new Vector2(.5f,.5f),
            153.6f
        );
    }

    private Sprite LoadSprite(string path, float pixelsPerUnit)
    {
        Texture2D texture = Resources.Load<Texture2D>("Textures/" + path);
        if (texture == null)
        {
            Debug.LogError("Texture introuvable : " + path);
            return null;
        }

        bool isFruitTexture =
            path.StartsWith("Gameplay/fruit_") ||
            path.StartsWith("Gameplay/Fruits/fruit_");

        texture.filterMode =
            isFruitTexture
            ? FilterMode.Point
            : FilterMode.Bilinear;

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 0;

        return Sprite.Create(
            texture,
            new Rect(0,0,texture.width,texture.height),
            new Vector2(.5f,.5f),
            pixelsPerUnit
        );
    }

    private void FitBackgroundToCamera()
    {
        FitRendererToCamera(backgroundRenderer);
    }

    private void FitRendererToCamera(SpriteRenderer renderer)
    {
        if (cam == null || renderer == null || renderer.sprite == null)
            return;

        float viewportHeight = cam.orthographicSize * 2f;
        float viewportWidth = viewportHeight * cam.aspect;

        Vector2 spriteSize = renderer.sprite.bounds.size;

        float scaleX = viewportWidth / spriteSize.x;
        float scaleY = viewportHeight / spriteSize.y;

        // Cover the full screen without black/blue borders.
        float coverScale = Mathf.Max(scaleX, scaleY);

        renderer.transform.localScale =
            new Vector3(coverScale, coverScale, 1f);

        renderer.transform.position =
            new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
    }

    private void CreateWeatherObjects()
    {
        // Désactivé : aucune pluie, aucun brouillard et aucune ambiance météo.
        rainDrops.Clear();

        if (weatherAudioSource != null)
        {
            weatherAudioSource.Stop();
            weatherAudioSource.clip = null;
        }
    }

    private void SelectWeather()
    {
        currentWeather = WeatherType.Clear;
        weatherLabel = "CLAIR";

        // Le ventStrength reste utilisé uniquement pour la trajectoire.
        StopWeatherLoop();
        RefreshWeatherObjects();
    }

    private void RefreshWeatherObjects()
    {
        foreach (Transform drop in rainDrops)
        {
            if (drop != null)
                drop.gameObject.SetActive(false);
        }

        if (fogOverlayRenderer != null)
            fogOverlayRenderer.gameObject.SetActive(false);
    }

    private void PlayWeatherLoop(AudioClip clip, float volume)
    {
        StopWeatherLoop();
    }

    private void StopWeatherLoop()
    {
        if (weatherAudioSource != null)
            weatherAudioSource.Stop();
    }

    private void UpdateWeather()
    {
        // Désactivé : aucun événement météo visuel ou sonore.
    }

    private void ApplyTimeOfDayTint()
    {
        if (backgroundRenderer != null)
            backgroundRenderer.color = Color.white;
    }

    private void UpdateAimCamera()
    {
        if (cam == null)
            return;

        // Correctif 23 : aucun zoom ni mouvement de caméra pendant la visée.
        // La caméra conserve exactement son cadrage normal en permanence.
        targetCameraSize = normalCameraSize;
        cam.orthographicSize = normalCameraSize;
    }

    public void RegisterWorldImpact(Vector2 position, bool woodImpact)
    {
        RegisterWorldImpact(position, woodImpact, null);
    }

    public void RegisterWorldImpact(
        Vector2 position,
        bool woodImpact,
        ProjectileEffectDefinition effectDefinition)
    {
        Sprite sprite = woodImpact ? woodSprite : dustSprite;
        int count = woodImpact ? 7 : 5;

        for (int i = 0; i < count; i++)
        {
            GameObject piece = CreateSprite(
                woodImpact ? "WoodFX" : "DustFX",
                sprite,
                effectsRoot,
                position,
                Vector3.one * Random.Range(0.22f,0.48f),
                32
            );

            Rigidbody2D body = piece.AddComponent<Rigidbody2D>();
            body.gravityScale = 0.45f;
            body.linearVelocity = new Vector2(
                Random.Range(-1.8f,1.8f),
                Random.Range(0.7f,2.5f)
            );
            body.angularVelocity = Random.Range(-260f,260f);

            Destroy(piece,0.48f);
        }

        Color worldImpactColor =
            woodImpact
                ? new Color(
                    1f,
                    0.62f,
                    0.24f,
                    0.82f
                )
                : new Color(
                    0.78f,
                    0.76f,
                    0.70f,
                    0.74f
                );

        SpawnImpactRing(
            position,
            worldImpactColor,
            false
        );

        StartScreenShake(
            woodImpact ? 0.11f : 0.08f,
            woodImpact ? 0.052f : 0.036f
        );

        if (woodImpact)
            AudioManager.Instance.PlayWoodImpact();
        else
            AudioManager.Instance.PlayGroundImpact();

        SpawnProjectileImpact(
            effectDefinition, position, Quaternion.identity);
    }

    private void SetupAmbientMusic()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = forestTheme;
        musicSource.loop = true;
        musicSource.volume = 0.22f;
        musicSource.playOnAwake = false;

        if (save.musicEnabled && forestTheme != null)
            musicSource.Play();
    }

    private void CreateAmbientLeaves()
    {
        // Désactivé : aucune feuille d'ambiance n'est créée.
        ambientLeaves.Clear();
    }

    private void UpdateAmbientLeaves()
    {
        // Désactivé : aucune feuille d'ambiance n'est animée.
    }

    private void CreateScene()
    {
        generatedSceneCleaned = false;

        GameObject cameraObject =
            new GameObject(
                "Main Camera"
            );
        cam = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        cam.tag = "MainCamera";
        cam.orthographic = true;
        cam.orthographicSize = 4.75f;
        normalCameraSize = cam.orthographicSize;
        targetCameraSize = normalCameraSize;
        cam.transform.position = new Vector3(0f,0f,-10f);
        cameraBasePosition = cam.transform.position;
        cam.backgroundColor = new Color(0.16f,0.38f,0.48f);

        world = new GameObject("World").transform;
        GameObject backgroundObject = CreateSprite(
            "Background",
            backgroundSprite,
            world,
            Vector3.zero,
            Vector3.one,
            -100
        );

        backgroundRenderer = backgroundObject.GetComponent<SpriteRenderer>();
        FitBackgroundToCamera();
        if (foregroundSprite != null)
        {
            foregroundRenderer = CreateSprite(
                "ArenaForeground", foregroundSprite, world,
                Vector3.zero, Vector3.one, 40).GetComponent<SpriteRenderer>();
            FitRendererToCamera(foregroundRenderer);
        }

        GameObject ground = new GameObject("Ground");
        ground.transform.SetParent(world);
        ground.transform.position = new Vector3(0f,-3.95f,0f);
        BoxCollider2D groundCollider = ground.AddComponent<BoxCollider2D>();
        groundCollider.size = new Vector2(18f,1.3f);

        Transform player = new GameObject("Player").transform;
        player.SetParent(world);
        player.position = new Vector3(-3.35f,-2.35f,0f);
        playerRoot = player;

        GameObject archer =
            CreateSprite(
                "Archer",
                archerFrames[0],
                player,
                new Vector3(
                    0f,
                    0.10f +
                    archerFrames[0].bounds.extents.y *
                    ArcherBaseScale *
                    (
                        CharacterVisualScaleFactor *
                        gameplayLayout.ShooterScaleMultiplier -
                        1f
                    ),
                    0f
                ),
                gameplayLayout.GetShooterScale(
                    Vector3.one *
                    ArcherBaseScale *
                    CharacterVisualScaleFactor),
                5
            );
        archerRenderer = archer.GetComponent<SpriteRenderer>();

        livingAnimationPhase =
            Random.Range(
                0f,
                Mathf.PI * 2f
            );

        archerVisualRestPosition =
            archer.transform.localPosition;

        archerVisualRestScale =
            archer.transform.localScale;

        bowPivot = new GameObject("AimPivot").transform;
        bowPivot.SetParent(player);
        activeWeaponVisualProfile =
            gameplayLayout.GetWeaponVisualProfile(activeCharacterId);
        bowReferenceLocalScale = bowPivot.localScale;
        bowPivot.localScale =
            gameplayLayout.GetBowScale(bowReferenceLocalScale);
        // Correctif 14 : l'arc garde exactement la même taille.
        // Position adaptée à la silhouette du personnage actif.
        Vector2 weaponOffset =
            gameplayLayout.GetWeaponOffset(activeCharacterId);
        bowRestLocalPosition =
            new Vector3(weaponOffset.x, weaponOffset.y, 0f);
        bowPivot.localPosition = bowRestLocalPosition;

        bool usingBowFamily =
            save.selectedWeaponId == EvolvingEquipmentFamilies.BowFamilyId;
        weaponRig = new GameObject("BowAnchor").transform;
        weaponRig.SetParent(bowPivot, false);
        if (activeWeaponVisualProfile != null)
        {
            weaponRig.localPosition =
                activeWeaponVisualProfile.idleWeaponOffset;
            weaponRig.localRotation = Quaternion.Euler(
                0f, 0f, activeWeaponVisualProfile.idleWeaponRotation);
            weaponRig.localScale = Vector3.one;
        }
        if (usingBowFamily)
        {
            weaponRig.localPosition += new Vector3(-0.04f, 0.03f, 0f);
            weaponRig.localRotation *= Quaternion.Euler(0f, 0f, -4f);
        }
        bowRenderer = CreateSprite(
            "EquippedWeapon",
            bowSprite,
            weaponRig,
            Vector3.zero,
            Vector3.one,
            activeWeaponVisualProfile != null
                ? activeWeaponVisualProfile.weaponSortingOrder
                : 8).GetComponent<SpriteRenderer>();
        CreateWeaponAttachmentPoint(
            "RearGripPoint", new Vector2(-0.15f, 0.02f));
        CreateWeaponAttachmentPoint(
            "FrontGripPoint", new Vector2(0.22f, 0.02f));
        CreateWeaponAttachmentPoint(
            "ShoulderStockPoint", new Vector2(-0.34f, 0.01f));
        CreateWeaponAttachmentPoint(
            "ArrowRailPoint", activeWeaponVisualProfile != null
                ? activeWeaponVisualProfile.loadedArrowOffset
                : Vector2.zero);
        arrowMount = new GameObject("ArrowAnchor").transform;
        arrowMount.SetParent(weaponRig, false);
        Vector2 arrowMountOffset = activeWeaponVisualProfile != null
            ? activeWeaponVisualProfile.loadedArrowOffset
            : Vector2.zero;
        arrowMount.localPosition =
            new Vector3(arrowMountOffset.x, arrowMountOffset.y, 0f);
        if (usingBowFamily)
            arrowMount.localPosition += new Vector3(-0.08f, 0.015f, 0f);
        arrowMount.localRotation = Quaternion.identity;
        arrowMount.localScale = Vector3.one;

        arrowSpawn = new GameObject("ArrowSpawnPoint").transform;
        arrowSpawn.SetParent(arrowMount, false);
        // The spawn is expressed only along ArrowAnchor's rail frame and keeps
        // an identity rotation, so its world +X is the physical shot axis.
        Vector2 firePointOffset = activeWeaponVisualProfile != null
            ? activeWeaponVisualProfile.muzzleOffset
            : gameplayLayout.FirePointOffset;
        arrowSpawn.localPosition =
            new Vector3(firePointOffset.x, firePointOffset.y, 0f);
        if (usingBowFamily)
            arrowSpawn.localPosition += new Vector3(0.06f, 0f, 0f);
        arrowSpawn.localRotation = Quaternion.identity;
        arrowSpawn.localScale = Vector3.one;

        if (activeCharacterId == 1)
        {
            evoraSegmentedRig =
                archer.AddComponent<EvoraSegmentedRig>();
            evoraSegmentedRig.Initialize(
                archerRenderer, bowPivot, weaponRig);
        }
        else if (activeCharacterId == 6)
        {
            stickmanPoseRig = archer.AddComponent<StickmanPoseRig>();
            stickmanPoseRig.Initialize(archerRenderer);
        }

        arrowContainer = new GameObject("ArrowContainer").transform;
        arrowContainer.SetParent(world);

        effectsRoot = new GameObject("Effects").transform;
        effectsRoot.SetParent(world);

        targetRoot = new GameObject("TargetRoot").transform;
        targetRoot.SetParent(world);

        GameObject victimObject =
            new GameObject("Victim");
        victimObject.transform.SetParent(targetRoot);
        victimObject.transform.localPosition = Vector3.zero;
        victimObject.transform.localRotation = Quaternion.identity;
        victimObject.transform.localScale =
            gameplayLayout.GetVictimScale(
                Vector3.one * VictimBaseScale);
        victim = victimObject.transform;

        GameObject victimVisualObject =
            CreateSprite(
                "VictimVisual",
                victimFrames[0],
                victim,
                new Vector3(
                    0f,
                    victimFrames[0].bounds.extents.y *
                    (CharacterVisualScaleFactor - 1f),
                    0f
                ),
                Vector3.one * CharacterVisualScaleFactor,
                5
            );
        victimVisual = victimVisualObject.transform;
        victimRenderer =
            victimVisualObject.GetComponent<SpriteRenderer>();

        // V4 Sprint 5.1:
        // precise body/head hitboxes instead of one oversized rectangle.
        BoxCollider2D victimBodyCollider =
            victimObject.AddComponent<BoxCollider2D>();

        victimBodyCollider.isTrigger = true;
        victimBodyCollider.size = VictimBodyHitboxSize;

        victimBodyCollider.offset = VictimBodyHitboxOffset;

        GameObject headHitboxObject =
            new GameObject(
                "VictimHeadHitbox"
            );

        headHitboxObject.transform.SetParent(
            victim,
            false
        );

        headHitboxObject.transform.localPosition =
            VictimHeadHitboxPosition;

        CircleCollider2D victimHeadCollider =
            headHitboxObject.AddComponent<
                CircleCollider2D
            >();

        victimHeadCollider.isTrigger = true;
        // Hitbox légèrement plus généreuse que le dessin visible afin
        // d'éviter qu'un flèche rapide traverse la tête entre deux frames.
        victimHeadCollider.radius = VictimHeadHitboxRadius;

        victimHeadAnchor =
            new GameObject(
                "VictimHeadAnchor"
            ).transform;

        victimHeadAnchor.SetParent(
            victim,
            false
        );

        victimHeadAnchor.localPosition =
            VictimHeadAnchorPosition;

        victimVisualHeadAnchor =
            new GameObject(
                "VictimVisualHeadAnchor"
            ).transform;

        victimVisualHeadAnchor.SetParent(
            victimVisual,
            false
        );

        victimVisualHeadAnchor.localPosition =
            new Vector3(
                victimRenderer.sprite.bounds.center.x,
                victimRenderer.sprite.bounds.max.y,
                0f
            );

        GameObject glowObject =
            CreateSprite(
                "FruitGlow",
                fruitGlowSprite,
                targetRoot,
                Vector3.zero,
                Vector3.one * 0.72f,
                8
            );

        fruitGlowRenderer = glowObject.GetComponent<SpriteRenderer>();

        GameObject fruitObject =
            CreateSprite(
                "Fruit",
                fruitSprites[0],
                targetRoot,
                Vector3.zero,
                Vector3.one * FruitScaleFactor,
                9
            );
        fruit = fruitObject.transform;
        fruitRenderer = fruitObject.GetComponent<SpriteRenderer>();
        goldTargetSparkleFx =
            fruitObject.AddComponent<GoldTargetSparkleFX>();
        goldTargetSparkleFx.Initialize(sparkSprite,10);
        fruit.localScale =
            Vector3.one *
            FruitScaleFactor;

        fruitCollider =
            fruitObject.AddComponent<
                PolygonCollider2D
            >();

        fruitCollider.isTrigger = true;

        RefreshFruitCollider();

        Transform trajectory = new GameObject("Trajectory").transform;
        trajectory.SetParent(world);

        Sprite dotSprite = CreateSolidSprite(8,8,Color.white,100f);
        for (int i = 0; i < 16; i++)
        {
            GameObject dot = CreateSprite(
                "Dot_" + i,
                dotSprite,
                trajectory,
                Vector3.zero,
                new Vector3(0.09f,0.09f,1f),
                20
            );
            trajectoryDots.Add(dot.transform);
        }

        SetTrajectoryVisible(false);
        ApplyGameplayLayout();
    }

    private void ApplyGameplayLayout(bool initializeBowPosition = false)
    {
        if (cam == null || playerRoot == null || targetRoot == null ||
            archerRenderer == null || victimRenderer == null)
        {
            return;
        }

        Vector3 targetPosition = targetRoot.position;
        Vector3 desiredTargetContact = cam.ViewportToWorldPoint(
            new Vector3(
                gameplayLayout.TargetContactViewport.x,
                gameplayLayout.TargetContactViewport.y,
                0f));
        targetPosition.x = GameplayLayoutSettings.AlignRootX(
            targetPosition.x,
            victimVisualHeadAnchor.position.x,
            desiredTargetContact.x);
        float targetVerticalDelta =
            desiredTargetContact.y - victimVisualHeadAnchor.position.y;
        targetPosition.y += targetVerticalDelta;
        targetBaseY += targetVerticalDelta;
        targetRoot.position = targetPosition;

        Vector2 victimFootLocal = gameplayLayout.VictimFootLocalAnchor;
        Vector3 victimFoot = victimVisual.TransformPoint(
            new Vector3(victimFootLocal.x, victimFootLocal.y, 0f));
        Vector3 desiredVictimFoot = cam.ViewportToWorldPoint(
            new Vector3(
                gameplayLayout.VictimFootViewport.x,
                gameplayLayout.VictimFootViewport.y,
                0f));
        Vector3 victimDelta = desiredVictimFoot - victimFoot;
        victimDelta.z = 0f;
        targetRoot.position += victimDelta;
        targetBaseY += victimDelta.y;

        Vector3 playerPosition = playerRoot.position;
        Vector2 frontFootLocal =
            gameplayLayout.GetFrontFootLocalAnchor(activeCharacterId);
        Vector3 currentFrontFoot = archerRenderer.transform.TransformPoint(
            new Vector3(frontFootLocal.x, frontFootLocal.y, 0f));
        Vector3 desiredFrontFoot = cam.ViewportToWorldPoint(
            new Vector3(
                gameplayLayout.ShooterFootViewport.x,
                gameplayLayout.ShooterFootViewport.y,
                0f));
        Vector3 playerDelta = desiredFrontFoot - currentFrontFoot;
        playerDelta.z = 0f;
        playerRoot.position = playerPosition + playerDelta;

        if (bowPivot != null && arrowSpawn != null)
        {
            if (!bowPoseInitialized)
            {
                Vector2 baseWeaponOffset =
                    gameplayLayout.GetWeaponOffset(activeCharacterId);
                bowRestLocalPosition = new Vector3(
                    baseWeaponOffset.x,
                    baseWeaponOffset.y,
                    0f);
                bowPivot.localPosition = bowRestLocalPosition;

                Vector2 weaponSpawnViewport =
                    gameplayLayout.GetWeaponSpawnViewport(activeCharacterId);
                Vector3 desiredWeaponSpawn = cam.ViewportToWorldPoint(
                    new Vector3(
                        weaponSpawnViewport.x,
                        weaponSpawnViewport.y,
                        0f));
                Vector3 weaponDelta = desiredWeaponSpawn - arrowSpawn.position;
                weaponDelta.z = 0f;
                bowRestLocalPosition = bowRestLocalPosition +
                    playerRoot.InverseTransformVector(weaponDelta);

                CollectionItemData activeBow =
                    CollectionManager.Instance != null
                        ? CollectionManager.Instance.GetItem(
                            CollectionCategory.Bow, activeBowId)
                        : null;
                float horizontalOffsetPixels = activeBow != null
                    ? activeBow.GameplayHorizontalOffsetPixels
                    : 0f;
                float horizontalWorldOffset =
                    GetHorizontalWorldOffset(cam, horizontalOffsetPixels);
                bowRestLocalPosition += playerRoot.InverseTransformVector(
                    new Vector3(horizontalWorldOffset, 0f, 0f));
                bowRestLocalPosition += playerRoot.InverseTransformVector(
                    new Vector3(
                        2f * GameplayLayoutSettings.CentimeterInWorldUnits,
                        -GameplayLayoutSettings.CentimeterInWorldUnits,
                        0f));
                bowPivot.localPosition = bowRestLocalPosition;

                if (initializeBowPosition)
                {
                    bowPoseReferenceLocalPosition = bowPivot.localPosition;
                    bowPoseReferenceLocalRotation = bowPivot.localRotation;
                    bowPoseInitialized = true;
                }
            }
            else
            {
                bowRestLocalPosition = bowPoseReferenceLocalPosition;
                bowPivot.localPosition = bowPoseReferenceLocalPosition;
                bowPivot.localRotation = bowPoseReferenceLocalRotation;
            }
        }

        layoutScreenWidth = Screen.width;
        layoutScreenHeight = Screen.height;
        layoutSafeArea = Screen.safeArea;
    }

    public static float GetHorizontalWorldOffset(Camera activeCamera, float pixels)
    {
        if (activeCamera == null || activeCamera.pixelHeight <= 0)
            return 0f;

        return pixels * (activeCamera.orthographicSize * 2f) /
            activeCamera.pixelHeight;
    }

    private void RefreshGameplayLayoutForDisplayChange()
    {
        if (layoutScreenWidth == Screen.width &&
            layoutScreenHeight == Screen.height &&
            layoutSafeArea == Screen.safeArea)
        {
            return;
        }

        ApplyGameplayLayout();
    }

    private void AnimateCharacters()
    {
        if (archerRenderer != null)
        {
            int poseIndex = 0;

            if (charging)
            {
                // Correctif 24 : rétablissement de la pose de visée du personnage.
                // Le zoom reste définitivement désactivé par le Correctif 23.
                poseIndex = 1;
                bowPivot.localScale =
                    gameplayLayout.GetBowScale(bowReferenceLocalScale);
            }
            else
            {
                float releaseElapsed =
                    Time.unscaledTime -
                    bowReleaseStartedAt;

                bool showingReleasePose =
                    releaseElapsed >= 0f &&
                    releaseElapsed < bowReleaseDuration;

                poseIndex =
                    showingReleasePose
                    ? 2
                    : 0;

                bowPivot.localScale =
                    gameplayLayout.GetBowScale(bowReferenceLocalScale);
            }

            ApplyBowReleaseFeel();

            archerRenderer.sprite =
                archerFrames[
                    Mathf.Clamp(
                        poseIndex,
                        0,
                        archerFrames.Length - 1
                    )
                ];

            float livingTime =
                Time.unscaledTime +
                livingAnimationPhase;

            // Pendant la visée, la respiration visuelle est suspendue afin
            // d'éviter toute impression de secousse.
            float breathing =
                charging
                ? 0f
                : Mathf.Sin(
                    livingTime * 1.85f
                );

            float windVisual =
                charging
                ? 0f
                : WindManager.Instance != null
                    ? Mathf.Clamp(
                        WindManager.Instance.Strength /
                        7f,
                        -1f,
                        1f
                    )
                    : 0f;

            archerRenderer.transform.localPosition =
                archerVisualRestPosition +
                new Vector3(
                    -windVisual * 0.012f,
                    breathing * 0.012f,
                    0f
                );

            archerRenderer.transform.localScale =
                new Vector3(
                    archerVisualRestScale.x *
                    (
                        1f -
                        breathing * 0.004f
                    ),
                    archerVisualRestScale.y *
                    (
                        1f +
                        breathing * 0.007f
                    ),
                    archerVisualRestScale.z
                );

            archerRenderer.transform.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    -windVisual * 0.45f
                );

            ApplyEvoraWeaponAnimation();
        }

        if (fruit != null && fruit.gameObject.activeSelf)
        {
            if (currentTargetIsHealingPotion)
            {
                fruit.localRotation = Quaternion.identity;
                fruit.localScale = Vector3.one * currentFruitBaseScale;
            }
            else
            {
            float windVisual =
                WindManager.Instance != null
                ? Mathf.Clamp(
                    WindManager.Instance.Strength /
                    7f,
                    -1f,
                    1f
                )
                : 0f;

            float baseSway =
                Mathf.Sin(
                    Time.unscaledTime * 1.65f +
                    targetPhase
                ) * 2.6f;

            float windFlutter =
                Mathf.Sin(
                    Time.unscaledTime *
                    Mathf.Lerp(
                        3.4f,
                        7.5f,
                        Mathf.Abs(
                            windVisual
                        )
                    ) +
                    targetPhase * 1.7f
                ) *
                Mathf.Abs(
                    windVisual
                ) *
                2.2f;

            float windLean =
                -windVisual * 2.8f;

            fruit.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    baseSway +
                    windFlutter +
                    windLean
                );

            float shine =
                1f +
                Mathf.Max(
                    0f,
                    Mathf.Sin(
                        Time.unscaledTime * 2.4f +
                        targetPhase
                    )
                ) * 0.020f;

            float windCompression =
                Mathf.Abs(
                    windVisual
                ) *
                Mathf.Max(
                    0f,
                    Mathf.Sin(
                        Time.unscaledTime * 5.8f +
                        targetPhase
                    )
                ) *
                0.008f;

            fruit.localScale =
                new Vector3(
                    currentFruitBaseScale *
                    shine *
                    (
                        1f +
                        windCompression
                    ),
                    currentFruitBaseScale *
                    shine *
                    (
                        1f -
                        windCompression * 0.70f
                    ),
                    1f
                );
            }
        }

        if (fruitGlowRenderer != null && fruit != null)
        {
            fruitGlowRenderer.transform.localPosition =
                fruit.localPosition;

            float pulse = currentTargetIsHealingPotion
                ? currentFruitBaseScale * 1.34f
                : currentFruitBaseScale *
                (
                    1.34f +
                    Mathf.Sin(
                        Time.unscaledTime * 3.8f
                    ) * 0.045f
                );

            fruitGlowRenderer.transform.localScale =
                Vector3.one * pulse;

            Color glowColor =
                fruitGlowRenderer.color;

            glowColor.a = currentTargetIsHealingPotion
                ? 0.20f
                : 0.20f +
                Mathf.Sin(
                    Time.unscaledTime * 3.8f
                ) * 0.04f;

            fruitGlowRenderer.color =
                glowColor;

            fruitGlowRenderer.gameObject.SetActive(
                fruit.gameObject.activeSelf
            );
        }

        if (victimRenderer != null && victim != null)
        {
            // Correctif 25 : aucune oscillation, rotation ou animation de visée
            // n'est appliquée à la victime. Seule l'image de réaction à l'impact
            // peut changer, sans déplacer le personnage.
            if (Time.unscaledTime < victimReactionUntil)
            {
                float reactionRemaining =
                    victimReactionUntil -
                    Time.unscaledTime;

                int reactionFrame =
                    reactionRemaining > 0.18f
                    ? 3
                    : 4;

                victimRenderer.sprite =
                    victimFrames[
                        Mathf.Clamp(
                            reactionFrame,
                            0,
                            victimFrames.Length - 1
                        )
                    ];
            }
            else
            {
                victimRenderer.sprite = victimFrames[0];
            }

            victim.localRotation = Quaternion.identity;
        }
    }

    private void StartRound()
    {
        state = GameFlowState.Playing;
        Time.timeScale = 1f;
        canShoot = true;
        currentTargetResolved = false;

        charging = false;
        charge01 = 0f;
        shotDragStart = Vector2.zero;
        shotPointerPosition = Vector2.zero;
        shotStartAngle = 0f;
        displayedLives = lives;

        DifficultySnapshot difficulty = DifficultyManager.Evaluate(level);
        if (DifficultyManager.Instance != null)
            DifficultyManager.Instance.SetLevel(level);
        float victimGroundCompensation =
            victimFrames[0].bounds.extents.y *
            VictimBaseScale *
            (gameplayLayout.VictimScaleMultiplier - 1f);
        targetBaseY =
            -2.55f + difficulty.MaximumVerticalOffset * Random.value +
            victimGroundCompensation;
        targetAmplitude = difficulty.TargetAmplitude;
        targetSpeed = difficulty.TargetSpeed;
        targetPhase = Random.value * Mathf.PI * 2f;

        targetRoot.position = new Vector3(
            targetRoot.position.x,
            targetBaseY,
            0f
        );
        ApplyGameplayLayout(true);

        SpecialGoldTargetSystem.RepairPermanentUnlocks(save);
        currentFruit = GetRandomUnlockedFruit();
        CollectionItemData spawnedTarget = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetItem(CollectionCategory.Target,currentFruit)
            : null;
        bool fruitEligible =
            spawnedTarget == null || spawnedTarget.TargetType == TargetType.Fruit;
        bool healingVialAttemptArmed = pendingHealingVialAttempts > 0;
        if (healingVialAttemptArmed)
            pendingHealingVialAttempts--;

        bool healingVialEligible =
            healingPotionSprite != null &&
            HealingPotionRules.CanSpawn(
                lives,
                MaxLives,
                previousSpawnWasHealingPotion,
                currentTargetIsHealingPotion);
        float healingVialRoll =
            healingVialAttemptArmed
                ? Random.value
                : 1f;
        bool spawnHealingVial =
            HealingPotionRules.RollArmedAttempt(
                healingVialAttemptArmed,
                healingVialEligible,
                healingVialSpawnChanceAfterLifeLost,
                healingVialRoll);

        bool goldPotionEligible =
            healingPotionSprite != null &&
            GoldRewardRules.CanSpawnGoldVial(
                SpecialGoldTargetSystem.IsUnlocked(
                    save,SpecialGoldTargetSystem.GoldHealingPotionId),
                lives,MaxLives,level,save.lastGoldVialSpawnLevel,false) &&
            level - save.lastGoldVialSpawnLevel >= minimumLevelsBetweenGoldVials;
        SpecialGoldTargetType special =
            spawnHealingVial
                ? SpecialGoldTargetType.None
                : SpecialGoldTargetSystem.Roll(
                    fruitEligible && SpecialGoldTargetSystem.IsUnlocked(
                        save,SpecialGoldTargetSystem.GoldFruitId),
                    SpecialGoldTargetSystem.IsUnlocked(
                        save,SpecialGoldTargetSystem.GoldHealingPotionId),
                    goldPotionEligible,
                    specialGoldTargetSpawnChance,
                    Random.value,
                    Random.value);

        currentTargetIsHealingPotion =
            spawnHealingVial ||
            special == SpecialGoldTargetType.GoldHealingPotion;
        currentTargetIsGoldHealingPotion =
            special == SpecialGoldTargetType.GoldHealingPotion;
        currentTargetIsGold =
            special == SpecialGoldTargetType.GoldFruit;
        previousSpawnWasHealingPotion = spawnHealingVial;

        if (currentTargetIsHealingPotion)
        {
            Sprite goldVial = currentTargetIsGoldHealingPotion
                ? LoadSprite(
                    "AchievementRewards/TargetSpecial_GoldHealingVial",
                    288f)
                : null;
            fruitRenderer.sprite =
                goldVial != null ? goldVial : healingPotionSprite;
            fruitRenderer.color = Color.white;
            if (currentTargetIsGoldHealingPotion)
                save.lastGoldVialSpawnLevel = level;
            currentTargetIsGold = false;
        }
        else
        {
            fruitRenderer.sprite = fruitSprites[currentFruit];
            fruitRenderer.color = currentTargetIsGold
                ? new Color(1f,0.72f,0.16f,1f)
                : Color.white;
        }
        fruitRenderer.enabled = true;
        fruitCollider.enabled = true;
        RefreshFruitCollider();
        fruit.gameObject.SetActive(true);
        if (goldTargetSparkleFx != null)
            goldTargetSparkleFx.SetGoldTarget(currentTargetIsGold);
        victimRenderer.sprite = victimFrames[0];
        victim.localScale = gameplayLayout.GetVictimScale(
            Vector3.one * VictimBaseScale);

        currentFruitBaseScale =
            GetFruitScaleForCurrentSprite() *
            difficulty.FruitScaleMultiplier;

        if (currentTargetIsHealingPotion)
            currentFruitBaseScale = HealingPotionRules.GetGameplayScale(currentFruitBaseScale);

        fruit.localScale =
            Vector3.one *
            currentFruitBaseScale;

        AlignFruitToVictimHead();

        float maximumWind = difficulty.MaximumWind;
        windStrength = maximumWind <= 0.01f
            ? 0f
            : Random.Range(-maximumWind,maximumWind);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[Difficulty Runtime] L{level} speed={targetSpeed:0.00} " +
            $"amplitude={targetAmplitude:0.00} " +
            $"direction={difficulty.DirectionChangeInterval:0.00}s " +
            $"wind={windStrength:0.00}/{maximumWind:0.00} " +
            $"targetScale={difficulty.FruitScaleMultiplier:0.000} " +
            $"difficulty={difficulty.Difficulty01:0.000}");
#endif

        // V5 : météo visuelle, pluie, vent d'ambiance et cycles
        // jour/nuit supprimés. Le vent physique du gameplay est conservé.
        currentWeather = WeatherType.Clear;
        weatherLabel = "CLAIR";
        StopWeatherLoop();

        if (backgroundRenderer != null)
            backgroundRenderer.color = Color.white;

        SpawnArrow();
    }

    private float GetFruitScaleForCurrentSprite()
    {
        if (fruitRenderer == null ||
            fruitRenderer.sprite == null)
        {
            return FruitScaleFactor;
        }

        // Normalize fruits with very different source dimensions so none
        // visually exceeds the width of the victim's head.
        float spriteWidth =
            Mathf.Max(
                0.001f,
                fruitRenderer.sprite.bounds.size.x
            );

        float spriteHeight =
            Mathf.Max(
                0.001f,
                fruitRenderer.sprite.bounds.size.y
            );

        float largestDimension =
            Mathf.Max(
                spriteWidth,
                spriteHeight
            );

        float normalizedScale =
            FruitScaleFactor /
            Mathf.Max(
                0.82f,
                largestDimension
            );

        return Mathf.Clamp(
            normalizedScale,
            0.46f,
            0.64f
        ) * TargetSizeMultiplier;
    }

    private void RefreshFruitCollider()
    {
        if (fruitCollider == null ||
            fruitRenderer == null ||
            fruitRenderer.sprite == null)
        {
            return;
        }

        Sprite sprite = fruitRenderer.sprite;
        int shapeCount = sprite.GetPhysicsShapeCount();

        fruitCollider.offset = Vector2.zero;

        if (shapeCount > 0)
        {
            fruitCollider.pathCount = shapeCount;

            List<Vector2> points =
                new List<Vector2>(32);

            for (int shapeIndex = 0;
                 shapeIndex < shapeCount;
                 shapeIndex++)
            {
                points.Clear();
                sprite.GetPhysicsShape(
                    shapeIndex,
                    points
                );

                // Collision à 100 % de la silhouette physique du sprite.
                // Aucun rétrécissement : toute la forme visible du fruit
                // peut maintenant être touchée par le flèche.
                Vector2 center = Vector2.zero;

                for (int pointIndex = 0;
                     pointIndex < points.Count;
                     pointIndex++)
                {
                    center += points[pointIndex];
                }

                if (points.Count > 0)
                    center /= points.Count;

                for (int pointIndex = 0;
                     pointIndex < points.Count;
                     pointIndex++)
                {
                    points[pointIndex] =
                        Vector2.Lerp(
                            center,
                            points[pointIndex],
                            1.00f
                        );
                }

                fruitCollider.SetPath(
                    shapeIndex,
                    points
                );
            }

            return;
        }

        // Sécurité si Unity ne génère pas de forme physique :
        // création d'une ellipse à huit points d'après les limites du sprite.
        Bounds bounds = sprite.bounds;
        Vector2 colliderCenter = bounds.center;
        float radiusX =
            Mathf.Max(0.08f,bounds.extents.x * 1.00f);
        float radiusY =
            Mathf.Max(0.08f,bounds.extents.y * 1.00f);

        Vector2[] fallback =
            new Vector2[8];

        for (int index = 0; index < fallback.Length; index++)
        {
            float angle =
                index *
                Mathf.PI *
                2f /
                fallback.Length;

            fallback[index] =
                colliderCenter +
                new Vector2(
                    Mathf.Cos(angle) * radiusX,
                    Mathf.Sin(angle) * radiusY
                );
        }

        fruitCollider.pathCount = 1;
        fruitCollider.SetPath(0,fallback);
    }

    private void AlignFruitToVictimHead()
    {
        if (fruit == null ||
            fruitRenderer == null ||
            fruitRenderer.sprite == null ||
            victim == null ||
            victimRenderer == null ||
            victimRenderer.sprite == null)
        {
            return;
        }

        // Use an explicit head contact point instead of reading texture pixels.
        // This works even when the sprite texture is not marked Read/Write.
        Vector3 headContact =
            victimVisualHeadAnchor != null
            ? targetRoot.InverseTransformPoint(
                victimVisualHeadAnchor.position)
            : victim.localPosition +
              Vector3.up * VictimHeadAnchorPosition.y;

        float fruitBottom =
            fruitRenderer.sprite.bounds.min.y *
            Mathf.Abs(
                fruit.localScale.y
            );

        fruit.localPosition =
            new Vector3(
                headContact.x,
                headContact.y -
                fruitBottom +
                gameplayLayout.TargetVerticalGap,
                0f
            );

        if (fruitGlowRenderer != null)
        {
            fruitGlowRenderer.transform.localPosition =
                fruit.localPosition;

            fruitGlowRenderer.transform.localScale =
                Vector3.one *
                currentFruitBaseScale *
                1.20f;
        }
    }

    private int GetRandomUnlockedFruit()
    {
        if (fruitSprites == null || fruitSprites.Length == 0)
            return 0;

        if (CollectionManager.Instance != null)
        {
            return Mathf.Clamp(
                CollectionManager.Instance.GetRandomUnlockedTargetId(currentFruit),
                0,
                fruitSprites.Length - 1
            );
        }

        if (fruitSprites.Length == 1)
            return 0;

        int next = Random.Range(0,fruitSprites.Length);
        if (next == currentFruit)
            next = (next + Random.Range(1,fruitSprites.Length)) % fruitSprites.Length;
        return next;
    }

    private void SpawnArrow()
    {
        if (loadedArrow != null)
            Destroy(loadedArrow);
        if (loadedArrowVisual != null)
            Destroy(loadedArrowVisual);

        bool usingBowFamily =
            save.selectedWeaponId == EvolvingEquipmentFamilies.BowFamilyId;
        float projectileVisualScale =
            usingBowFamily ? BowArrowVisualScale : ArrowVisualScale;
        loadedArrow = CreateSprite(
            "LoadedArrow",
            arrowSprite,
            arrowMount,
            Vector3.zero,
            Vector3.one * projectileVisualScale,
            activeWeaponVisualProfile != null
                ? activeWeaponVisualProfile.arrowSortingOrder
                : 10
        );
        loadedArrow.transform.localRotation = Quaternion.identity;
        loadedArrowVisual = CreateSprite(
            "LoadedArrowVisual",
            loadedArrow.GetComponent<SpriteRenderer>().sprite,
            arrowMount,
            loadedArrow.transform.localPosition,
            loadedArrow.transform.localScale,
            activeWeaponVisualProfile != null
                ? activeWeaponVisualProfile.arrowSortingOrder
                : 10);
        loadedArrowVisual.transform.localRotation =
            loadedArrow.transform.localRotation;
        loadedArrow.GetComponent<SpriteRenderer>().enabled = false;

        loadedArrowBody = loadedArrow.AddComponent<Rigidbody2D>();
        loadedArrowBody.bodyType = RigidbodyType2D.Kinematic;
        loadedArrowBody.gravityScale = 1f;
        loadedArrowBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D collider =
            loadedArrow.AddComponent<
                CircleCollider2D
            >();

        collider.isTrigger = true;
        collider.radius = 0.055f;

        if (arrowSprite != null)
        {
            collider.offset =
                new Vector2(
                    arrowSprite.bounds.max.x -
                    collider.radius,
                    arrowSprite.bounds.center.y
                );
        }

        string equippedArrowId = GetEquippedArrowId();
        string equippedEffectId = GetEquippedEffectId();
        EquipmentSkinDefinition arrowDefinition =
            EquipmentCustomization.GetSkin(
                CollectionCategory.Arrow, equippedArrowId);
        ProjectileEffectDefinition arrowEffect =
            ProjectileEffectCatalog.Get(equippedEffectId);

        SpriteRenderer projectileRenderer =
            loadedArrow.GetComponent<SpriteRenderer>();
        if (projectileRenderer != null && arrowDefinition != null &&
            !string.IsNullOrWhiteSpace(arrowDefinition.GameplayResourcePath))
        {
            Sprite equippedSprite = LoadSprite(
                arrowDefinition.GameplayResourcePath.Replace("Textures/",""),
                100f);
            if (equippedSprite != null)
                projectileRenderer.sprite = equippedSprite;
        }

        // Physics stays on an unscaled root. Only the dedicated visual receives
        // sprite normalization, so colliders, trajectory and VFX remain stable.
        loadedArrow.transform.localScale = Vector3.one;
        SpriteRenderer loadedVisualRenderer = loadedArrowVisual != null
            ? loadedArrowVisual.GetComponent<SpriteRenderer>() : null;
        if (loadedVisualRenderer != null && projectileRenderer != null)
            loadedVisualRenderer.sprite = projectileRenderer.sprite;
        ArrowVisualSettings.ApplyArrowVisualSize(
            loadedVisualRenderer,
            loadedArrowVisual != null ? loadedArrowVisual.transform : null,
            equippedArrowId);

        TrailRenderer trail = loadedArrow.AddComponent<TrailRenderer>();
        trail.time = 0.24f;
        trail.startWidth = 0.060f;
        trail.endWidth = 0.002f;
        trail.minVertexDistance = 0.025f;
        trail.numCornerVertices = 3;
        trail.numCapVertices = 3;
        trail.alignment = LineAlignment.View;
        trail.textureMode = LineTextureMode.Stretch;
        trail.sharedMaterial = ArrowFlightTrailVisual.SharedTrailMaterial;
        // Effet de flèche équipé.
        Color trailColor =
            arrowEffect != null ? arrowEffect.TrailColor : Color.clear;
        trailColor.a = arrowEffect != null ? 0.88f : 0f;

        trail.startColor = trailColor;
        trail.endColor =
            new Color(trailColor.r,trailColor.g,trailColor.b,0f);
        trail.sortingOrder = 9;
        trail.emitting = false;

        loadedArrow.AddComponent<ArrowController>().Configure(
            this, equippedArrowId, arrowEffect);
        if (activeWeaponVisualProfile != null)
        {
            SetEvoraWeaponAnimationState(EvoraWeaponAnimationState.Reload);
        }
    }

    private bool IsShotStartAllowed(Vector2 screenPosition)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        float reservedRightWidth =
            Mathf.Clamp(
                Screen.width * AndroidRightGestureZoneRatio,
                AndroidRightGestureZoneMinPixels,
                AndroidRightGestureZoneMaxPixels
            );

        // Si Android fournit déjà une Safe Area plus petite, on respecte
        // également sa limite. La valeur la plus prudente est retenue.
        Rect safeArea = Screen.safeArea;
        float rightLimit = Mathf.Min(
            Screen.width - reservedRightWidth,
            safeArea.xMax
        );

        return screenPosition.x < rightLimit;
#else
        return true;
#endif
    }

    private void BeginTouchShot()
    {
        charging = true;
        chargeStart = Time.time;
        charge01 = 0f;
        chargedShotPower = CalculateShotPower(charge01);
        lockedChargedShotPower = chargedShotPower;
        lockedEffectiveShotPower = chargedShotPower;

        shotDragStart =
            PointerPosition();

        shotPointerPosition =
            shotDragStart;

        shotStartAngle =
            NormalizeAngle(
                bowPivot.eulerAngles.z
            );
        currentAimAngle = GetCurrentShotAngle();
        isShotAngleLocked = false;
        projectileReleased = false;

        // Aucun changement de cadrage pendant la charge.
        targetCameraSize = normalCameraSize;

        ResetLoadedArrowPullback();
        SetTrajectoryVisible(false);

        AudioManager.Instance.PlayBowDraw();
        SetEvoraWeaponAnimationState(EvoraWeaponAnimationState.BeginAim);
    }

    private void UpdateTouchShot()
    {
        shotPointerPosition =
            PointerPosition();

        AimFromVerticalTouch(
            shotPointerPosition
        );

        UpdateCurrentShotPower();
        UpdateLoadedArrowPullback();
        UpdateTrajectory();
        SetTrajectoryVisible(charge01 >= MinimumReleasePower);
        if (activeWeaponVisualProfile != null &&
            Time.unscaledTime - evoraWeaponAnimationStartedAt >=
            activeWeaponVisualProfile.aimDuration)
            SetEvoraWeaponAnimationState(EvoraWeaponAnimationState.AimLoop);
    }

    private void UpdateLoadedArrowPullback()
    {
        if (loadedArrow == null)
            return;

        loadedArrow.transform.localPosition =
            new Vector3(
                -LoadedArrowMaxPullback * charge01,
                0f,
                0f
            );
        if (loadedArrowVisual != null)
            loadedArrowVisual.transform.localPosition =
                loadedArrow.transform.localPosition +
                (Vector3)ArrowVisualSettings.GetPositionOffset(GetEquippedArrowId());
    }

    private void ResetLoadedArrowPullback()
    {
        if (loadedArrow == null)
            return;

        loadedArrow.transform.localPosition = Vector3.zero;
        if (loadedArrowVisual != null)
            loadedArrowVisual.transform.localPosition =
                loadedArrow.transform.localPosition +
                (Vector3)ArrowVisualSettings.GetPositionOffset(GetEquippedArrowId());
    }

    private void ReleaseTouchShot()
    {
        // Une dernière lecture évite de perdre les derniers pixels
        // du glissement au moment exact du relâchement.
        shotPointerPosition =
            PointerPosition();

        AimFromVerticalTouch(
            shotPointerPosition
        );

        UpdateCurrentShotPower();
        UpdateLoadedArrowPullback();
        if (charge01 >= MinimumReleasePower)
        {
            LockEffectiveShotPower();
            Shoot();
            return;
        }

        CancelTouchShot();
    }

    private void CancelTouchShot()
    {
        ResetShotInput(
            0.05f
        );
    }

    private void AimAtPointer()
    {
        AimFromVerticalTouch(
            PointerPosition()
        );
    }

    private void AimFromVerticalTouch(
        Vector2 screenPosition)
    {
        if (bowPivot == null)
            return;

        // Visée relative au point de départ du toucher :
        // - glisser vers le bas augmente l'angle ;
        // - glisser vers le haut diminue l'angle.
        float verticalDrag =
            shotDragStart.y -
            screenPosition.y;

        float angleDelta =
            verticalDrag /
            Mathf.Max(
                1f,
                Screen.height
            ) *
            120f;

        float angle =
            Mathf.Clamp(
                shotStartAngle +
                angleDelta,
                -18f,
                72f
            );

        bowPivot.rotation =
            Quaternion.Euler(
                0f,
                0f,
                angle
            );
        currentAimAngle = GetCurrentShotAngle();
    }

    private float GetCurrentShotAngle()
    {
        Vector2 direction = arrowSpawn != null
            ? (Vector2)arrowSpawn.right
            : (Vector2)bowPivot.right;
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    private void LockShotAimSnapshot()
    {
        currentAimAngle = GetCurrentShotAngle();
        lockedShotAngle = currentAimAngle;
        lockedShotDirection = DirectionFromAngle(lockedShotAngle);
        lockedSpawnPosition = arrowSpawn.position;
        lockedSpawnRotation = Quaternion.Euler(0f, 0f, lockedShotAngle);
        lockedAimRootRotation = bowPivot.rotation;
        isShotAngleLocked = true;
        projectileReleased = false;
    }

    private static Vector2 DirectionFromAngle(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)).normalized;
    }

    private static float NormalizeAngle(
        float angle)
    {
        while (angle > 180f)
            angle -= 360f;

        while (angle < -180f)
            angle += 360f;

        return angle;
    }

    private void Shoot()
    {
        if (loadedArrow == null || loadedArrowBody == null ||
            bowPivot == null || arrowContainer == null)
        {
            ResetShotInput(0.05f);
            canShoot = state == GameFlowState.Playing;
            return;
        }

        ArrowController arrowController =
            loadedArrow.GetComponent<ArrowController>();

        if (arrowController == null)
        {
            ClearGeneratedArrowsAndEffects();
            canShoot = state == GameFlowState.Playing;
            return;
        }

        save.totalShots++;
        charging = false;
        targetCameraSize = normalCameraSize;
        canShoot = false;
        SetTrajectoryVisible(false);

        // Equipment modifiers were locked at input release.
        float power = lockedEffectiveShotPower;
        LockShotAimSnapshot();

        SetEvoraWeaponAnimationState(EvoraWeaponAnimationState.Fire);
        if (activeWeaponVisualProfile != null)
        {
            evoraReleaseEventPending = true;
            StartCoroutine(ReleaseLoadedArrowAtAnimationEvent(
                loadedArrow,
                loadedArrowBody,
                arrowController,
                power,
                lockedSpawnPosition,
                lockedSpawnRotation,
                lockedShotDirection));
            return;
        }

        AnimationEvent_ReleaseLoadedArrow(
            loadedArrow,
            loadedArrowBody,
            arrowController,
            power,
            lockedSpawnPosition,
            lockedSpawnRotation,
            lockedShotDirection);
    }

    private IEnumerator ReleaseLoadedArrowAtAnimationEvent(
        GameObject arrow,
        Rigidbody2D arrowBody,
        ArrowController arrowController,
        float power,
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Vector2 launchDirection)
    {
        yield return new WaitForSecondsRealtime(
            activeWeaponVisualProfile.fireAnticipationDuration);

        if (!evoraReleaseEventPending ||
            arrow == null ||
            arrowBody == null ||
            arrowController == null)
        {
            yield break;
        }

        AnimationEvent_ReleaseLoadedArrow(
            arrow,
            arrowBody,
            arrowController,
            power,
            spawnPosition,
            spawnRotation,
            launchDirection);
    }

    // Equivalent procédural d'un Animation Event : l'arme reste dynamique,
    // mais le départ visuel et le départ physique ont une source unique.
    private void AnimationEvent_ReleaseLoadedArrow(
        GameObject arrow,
        Rigidbody2D arrowBody,
        ArrowController arrowController,
        float power,
        Vector3 spawnPosition,
        Quaternion spawnRotation,
        Vector2 launchDirection)
    {
        evoraReleaseEventPending = false;
        projectileReleased = true;
        evoraWeaponAnimationStartedAt = Time.unscaledTime;
        SpriteRenderer projectileRenderer = arrow.GetComponent<SpriteRenderer>();
        ApplyLoadedArrowVisualToProjectile(
            loadedArrowVisual, arrow, arrowContainer);
        arrow.transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        arrowController.CaptureFlightVisualScale();
        if (projectileRenderer != null)
            projectileRenderer.enabled = true;
        if (loadedArrowVisual != null)
        {
            Destroy(loadedArrowVisual);
            loadedArrowVisual = null;
        }
        arrowBody.bodyType = RigidbodyType2D.Dynamic;
        arrowBody.linearVelocity = launchDirection * power;
        isShotAngleLocked = false;

        TrailRenderer trail = arrow.GetComponent<TrailRenderer>();
        if (trail != null)
            trail.emitting = true;

        arrowController.Launch(windStrength);

        StartBowReleaseFeel(charge01);
        SpawnBowReleaseFlash(charge01);

        // V6.0.3 : impulsion volontairement perceptible, mais brève.
        StartScreenShake(
            Mathf.Lerp(0.10f, 0.16f, charge01),
            Mathf.Lerp(0.030f, 0.060f, charge01)
        );

        AudioManager.Instance.PlayShoot();

        if (loadedArrow == arrow)
        {
            loadedArrow = null;
            loadedArrowBody = null;
        }
        charge01 = 0f;
        chargedShotPower = MinPower;
        lockedChargedShotPower = MinPower;
        lockedEffectiveShotPower = MinPower;
    }

    private static void ApplyLoadedArrowVisualToProjectile(
        GameObject sourceVisual,
        GameObject projectile,
        Transform projectileParent)
    {
        if (projectile == null)
            return;

        Transform sourceTransform = sourceVisual != null
            ? sourceVisual.transform
            : projectile.transform;
        Vector3 desiredWorldScale = sourceTransform.lossyScale;
        SpriteRenderer sourceRenderer = null;

        if (sourceVisual != null)
        {
            sourceRenderer = sourceVisual.GetComponent<SpriteRenderer>();
            SpriteRenderer projectileRenderer =
                projectile.GetComponent<SpriteRenderer>();
            if (sourceRenderer != null && projectileRenderer != null)
            {
                projectileRenderer.sprite = sourceRenderer.sprite;
                projectileRenderer.drawMode = sourceRenderer.drawMode;
                projectileRenderer.size = sourceRenderer.size;
                projectileRenderer.flipX = sourceRenderer.flipX;
                projectileRenderer.flipY = sourceRenderer.flipY;
            }
        }

        projectile.transform.SetParent(projectileParent, false);
        Vector3 parentWorldScale = projectileParent != null
            ? projectileParent.lossyScale
            : Vector3.one;
        projectile.transform.localScale = DivideScaleSafely(
            desiredWorldScale, parentWorldScale);

        // The loaded visual is only a preview. Hide it synchronously so the
        // projectile root is the sole arrow renderer on the release frame.
        if (sourceRenderer != null)
            sourceRenderer.enabled = false;
    }

    private static Vector3 DivideScaleSafely(
        Vector3 desiredWorldScale,
        Vector3 parentWorldScale)
    {
        const float MinimumScale = 0.000001f;
        return new Vector3(
            Mathf.Abs(parentWorldScale.x) > MinimumScale
                ? desiredWorldScale.x / parentWorldScale.x
                : desiredWorldScale.x,
            Mathf.Abs(parentWorldScale.y) > MinimumScale
                ? desiredWorldScale.y / parentWorldScale.y
                : desiredWorldScale.y,
            Mathf.Abs(parentWorldScale.z) > MinimumScale
                ? desiredWorldScale.z / parentWorldScale.z
                : desiredWorldScale.z);
    }

    private void SetEvoraWeaponAnimationState(
        EvoraWeaponAnimationState animationState)
    {
        if (activeWeaponVisualProfile == null)
            return;

        if (evoraWeaponAnimationState == animationState)
            return;

        evoraWeaponAnimationState = animationState;
        evoraWeaponAnimationStartedAt = Time.unscaledTime;
        if (evoraSegmentedRig != null)
        {
            EvoraSegmentedRig.VisualState visualState =
                EvoraSegmentedRig.VisualState.Idle;
            switch (animationState)
            {
                case EvoraWeaponAnimationState.BeginAim:
                    visualState = EvoraSegmentedRig.VisualState.BeginAim;
                    break;
                case EvoraWeaponAnimationState.AimLoop:
                    visualState = EvoraSegmentedRig.VisualState.AimHold;
                    break;
                case EvoraWeaponAnimationState.Fire:
                    visualState = EvoraSegmentedRig.VisualState.FireRelease;
                    break;
                case EvoraWeaponAnimationState.Recover:
                    visualState = EvoraSegmentedRig.VisualState.Recover;
                    break;
                case EvoraWeaponAnimationState.Reload:
                    visualState = EvoraSegmentedRig.VisualState.ReloadAction;
                    break;
                case EvoraWeaponAnimationState.ReturnToIdle:
                    visualState = EvoraSegmentedRig.VisualState.ReturnToIdle;
                    break;
            }
            evoraSegmentedRig.SetState(visualState);
        }
        if (stickmanPoseRig != null)
            stickmanPoseRig.SetState((int)animationState);
    }

    private string GetEquippedArrowId()
    {
        if (save == null || string.IsNullOrEmpty(save.equippedArrowId))
            return "arrow_common";
        return save.equippedArrowId;
    }

    private string GetEquippedEffectId()
    {
        if (save == null ||
            string.IsNullOrEmpty(save.equippedEffectId) ||
            ProjectileEffectCatalog.Get(save.equippedEffectId) == null)
            return ProjectileEffectSelection.NoneId;
        return save.equippedEffectId;
    }

    private void ApplyEvoraWeaponAnimation()
    {
        if (activeWeaponVisualProfile == null ||
            weaponRig == null ||
            archerRenderer == null)
        {
            return;
        }

        float elapsed = Time.unscaledTime - evoraWeaponAnimationStartedAt;
        evoraSegmentedRig?.SetAim(
            Mathf.InverseLerp(-65f, 65f, NormalizeAngle(
                bowPivot.localEulerAngles.z)) * 2f - 1f);
        Vector2 weaponPosition = activeWeaponVisualProfile.idleWeaponOffset;
        float weaponRotation = activeWeaponVisualProfile.idleWeaponRotation;
        Vector2 bodyPosition = Vector2.zero;
        float bodyRotation = 0f;

        switch (evoraWeaponAnimationState)
        {
            case EvoraWeaponAnimationState.Idle:
                if (activeCharacterId == 1)
                {
                    float idleBreath = Mathf.Sin(
                        Time.unscaledTime * 1.85f + livingAnimationPhase);
                    bodyPosition.y = idleBreath * 0.012f;
                    bodyRotation = idleBreath * 0.12f;
                    weaponPosition.y += idleBreath * 0.006f;
                }
                break;
            case EvoraWeaponAnimationState.BeginAim:
                float aimT = Smooth01(
                    elapsed / activeWeaponVisualProfile.aimDuration);
                weaponPosition = Vector2.Lerp(
                    activeWeaponVisualProfile.idleWeaponOffset,
                    activeWeaponVisualProfile.aimingWeaponOffset,
                    aimT);
                weaponRotation = Mathf.Lerp(
                    activeWeaponVisualProfile.idleWeaponRotation,
                    activeWeaponVisualProfile.aimingWeaponRotation,
                    aimT);
                bodyPosition = Vector2.Lerp(
                    Vector2.zero,
                    activeWeaponVisualProfile.aimBodyOffset,
                    aimT);
                bodyRotation = Mathf.Lerp(
                    0f, activeWeaponVisualProfile.aimBodyRotation, aimT);
                break;
            case EvoraWeaponAnimationState.AimLoop:
                weaponPosition =
                    activeWeaponVisualProfile.aimingWeaponOffset;
                weaponRotation =
                    activeWeaponVisualProfile.aimingWeaponRotation;
                bodyPosition = activeWeaponVisualProfile.aimBodyOffset;
                bodyRotation = activeWeaponVisualProfile.aimBodyRotation;
                break;
            case EvoraWeaponAnimationState.Fire:
                if (evoraReleaseEventPending)
                {
                    weaponPosition =
                        activeWeaponVisualProfile.aimingWeaponOffset;
                    weaponRotation =
                        activeWeaponVisualProfile.aimingWeaponRotation;
                    bodyPosition = activeWeaponVisualProfile.aimBodyOffset;
                    bodyRotation = activeWeaponVisualProfile.aimBodyRotation;
                    break;
                }
                float fireT = Smooth01(
                    elapsed / activeWeaponVisualProfile.recoilDuration);
                weaponPosition = Vector2.Lerp(
                    activeWeaponVisualProfile.aimingWeaponOffset,
                    activeWeaponVisualProfile.aimingWeaponOffset +
                    activeWeaponVisualProfile.recoilWeaponOffset,
                    fireT);
                weaponRotation = Mathf.Lerp(
                    activeWeaponVisualProfile.aimingWeaponRotation,
                    activeWeaponVisualProfile.aimingWeaponRotation +
                    activeWeaponVisualProfile.recoilWeaponRotation,
                    fireT);
                bodyPosition = Vector2.Lerp(
                    activeWeaponVisualProfile.aimBodyOffset,
                    activeWeaponVisualProfile.aimBodyOffset +
                    activeWeaponVisualProfile.recoilBodyOffset,
                    fireT);
                bodyRotation = Mathf.Lerp(
                    activeWeaponVisualProfile.aimBodyRotation,
                    activeWeaponVisualProfile.aimBodyRotation +
                    activeWeaponVisualProfile.recoilBodyRotation,
                    fireT);
                if (elapsed >= activeWeaponVisualProfile.recoilDuration)
                    SetEvoraWeaponAnimationState(
                        EvoraWeaponAnimationState.Recover);
                break;
            case EvoraWeaponAnimationState.Recover:
                float recoverT = Smooth01(
                    elapsed / activeWeaponVisualProfile.recoverDuration);
                weaponPosition = Vector2.Lerp(
                    activeWeaponVisualProfile.aimingWeaponOffset +
                    activeWeaponVisualProfile.recoilWeaponOffset,
                    activeWeaponVisualProfile.reloadWeaponOffset,
                    recoverT);
                weaponRotation = Mathf.Lerp(
                    activeWeaponVisualProfile.aimingWeaponRotation +
                    activeWeaponVisualProfile.recoilWeaponRotation,
                    activeWeaponVisualProfile.reloadWeaponRotation,
                    recoverT);
                bodyPosition = Vector2.Lerp(
                    activeWeaponVisualProfile.aimBodyOffset +
                    activeWeaponVisualProfile.recoilBodyOffset,
                    Vector2.zero,
                    recoverT);
                bodyRotation = Mathf.Lerp(
                    activeWeaponVisualProfile.aimBodyRotation +
                    activeWeaponVisualProfile.recoilBodyRotation,
                    0f,
                    recoverT);
                break;
            case EvoraWeaponAnimationState.Reload:
                float reloadT = Mathf.Clamp01(
                    elapsed / activeWeaponVisualProfile.reloadDuration);
                float reloadArc = Mathf.Sin(reloadT * Mathf.PI);
                weaponPosition = Vector2.Lerp(
                    activeWeaponVisualProfile.reloadWeaponOffset,
                    activeWeaponVisualProfile.idleWeaponOffset,
                    Smooth01(reloadT));
                weaponPosition.y -= reloadArc * 0.025f;
                weaponRotation = Mathf.Lerp(
                    activeWeaponVisualProfile.reloadWeaponRotation,
                    activeWeaponVisualProfile.idleWeaponRotation,
                    Smooth01(reloadT));
                bodyPosition = new Vector2(0f, -reloadArc * 0.018f);
                bodyRotation = reloadArc * 0.7f;
                if (reloadT >= 1f)
                {
                    SetEvoraWeaponAnimationState(
                        EvoraWeaponAnimationState.ReturnToIdle);
                }
                break;
            case EvoraWeaponAnimationState.ReturnToIdle:
                if (elapsed >=
                    activeWeaponVisualProfile.returnToIdleDuration)
                    SetEvoraWeaponAnimationState(
                        EvoraWeaponAnimationState.Idle);
                break;
        }

        weaponRig.localPosition = new Vector3(
            weaponPosition.x,
            weaponPosition.y,
            0f);
        weaponRig.localRotation =
            Quaternion.Euler(0f, 0f, weaponRotation);
        weaponRig.localScale = Vector3.one;

        if (evoraSegmentedRig == null)
        {
            archerRenderer.transform.localPosition =
                archerVisualRestPosition +
                new Vector3(bodyPosition.x, bodyPosition.y, 0f);
            archerRenderer.transform.localRotation =
                Quaternion.Euler(0f, 0f, bodyRotation);
            archerRenderer.transform.localScale = archerVisualRestScale;
        }
        else
        {
            // The segmented rig owns body motion.  Keep the gameplay root
            // perfectly stable so visual recoil/breathing cannot alter aim.
            archerRenderer.transform.localPosition =
                archerVisualRestPosition;
            archerRenderer.transform.localRotation = Quaternion.identity;
            archerRenderer.transform.localScale = archerVisualRestScale;
        }
    }

    private static float Smooth01(float value)
    {
        value = Mathf.Clamp01(value);
        return value * value * (3f - 2f * value);
    }

    private Transform CreateWeaponAttachmentPoint(
        string pointName,
        Vector2 localPosition)
    {
        Transform point = new GameObject(pointName).transform;
        point.SetParent(weaponRig, false);
        point.localPosition =
            new Vector3(localPosition.x, localPosition.y, 0f);
        point.localRotation = Quaternion.identity;
        point.localScale = Vector3.one;
        return point;
    }

    private void StartBowReleaseFeel(float releasePower)
    {
        bowReleaseStartedAt = Time.unscaledTime;
        bowReleaseDuration = Mathf.Lerp(0.34f, 0.46f, releasePower);
        bowReleaseStrength = Mathf.Lerp(0.72f, 1f, releasePower);
        bowReleaseSeed = Random.Range(0f, 1000f);
        bowReleaseBaseLocalAngle = NormalizeAngle(
            bowPivot != null
                ? bowPivot.localEulerAngles.z
                : 0f
        );
    }

    private void ApplyBowReleaseFeel()
    {
        if (bowPivot == null)
            return;

        float elapsed = Time.unscaledTime - bowReleaseStartedAt;

        if (elapsed < 0f || elapsed >= bowReleaseDuration)
        {
            bowPivot.localPosition = bowRestLocalPosition;

            // On conserve exactement l'angle de visée utilisé au départ.
            if (bowReleaseStartedAt > -9f)
            {
                bowPivot.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    bowReleaseBaseLocalAngle
                );
            }

            return;
        }

        float progress = Mathf.Clamp01(elapsed / bowReleaseDuration);

        // Ressort amorti : impact immédiat, léger dépassement, puis stabilisation.
        float spring = Mathf.Exp(-5.8f * progress);
        float recoilWave = Mathf.Cos(progress * Mathf.PI * 3.4f);
        float recoil = spring * recoilWave * bowReleaseStrength;

        // Petite vibration haute fréquence, visible surtout dans les premières images.
        float vibration =
            Mathf.Sin(elapsed * 92f + bowReleaseSeed) *
            Mathf.Exp(-9f * progress) *
            bowReleaseStrength;

        bowPivot.localPosition = bowRestLocalPosition +
            new Vector3(
                -0.255f * recoil,
                -0.050f * recoil + 0.010f * vibration,
                0f
            );

        bowPivot.localRotation = Quaternion.Euler(
            0f,
            0f,
            bowReleaseBaseLocalAngle -
            8.5f * recoil +
            0.8f * vibration
        );

        // AnimateCharacters réinitialise l'échelle de base avant cet appel,
        // donc cette déformation ne s'accumule pas d'une image à l'autre.
        Vector3 baseScale = bowPivot.localScale;
        float squash = 0.075f * recoil + 0.012f * vibration;

        bowPivot.localScale = new Vector3(
            baseScale.x * (1f - squash),
            baseScale.y * (1f + squash * 1.35f),
            baseScale.z
        );
    }

    private void SpawnBowReleaseFlash(float releasePower)
    {
        if (flashSprite == null || arrowSpawn == null || effectsRoot == null)
            return;

        float strength = Mathf.Lerp(0.70f, 1f, releasePower);

        GameObject flash = CreateSprite(
            "BowReleaseFlash",
            flashSprite,
            effectsRoot,
            arrowSpawn.position,
            Vector3.one * Mathf.Lerp(0.42f, 0.68f, strength),
            35
        );

        SpriteRenderer renderer = flash.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.color = new Color(
                1f,
                0.88f,
                0.48f,
                0.82f
            );
        }

        StartCoroutine(AnimateBowReleaseFlash(flash.transform));
    }

    private IEnumerator AnimateBowReleaseFlash(Transform flash)
    {
        const float duration = 0.12f;
        float startedAt = Time.unscaledTime;

        while (flash != null &&
               Time.unscaledTime - startedAt < duration)
        {
            float progress =
                (Time.unscaledTime - startedAt) / duration;

            flash.localScale = Vector3.one *
                Mathf.Lerp(0.38f, 1.05f, progress);

            flash.Rotate(
                0f,
                0f,
                720f * Time.unscaledDeltaTime
            );

            SpriteRenderer renderer =
                flash.GetComponent<SpriteRenderer>();

            if (renderer != null)
            {
                Color color = renderer.color;
                color.a = 0.82f * (1f - progress);
                renderer.color = color;
            }

            yield return null;
        }

        if (flash != null)
            Destroy(flash.gameObject);
    }

    private void AnimateTarget()
    {
        if (targetRoot == null)
            return;

        float verticalOffset = currentTargetIsHealingPotion
            ? 0f
            : Mathf.Sin(Time.time * targetSpeed + targetPhase) * targetAmplitude;
        targetRoot.position =
            new Vector3(
                targetRoot.position.x,
                targetBaseY + verticalOffset,
                0f
            );
    }

    private void UpdateTrajectory()
    {
        // The aiming preview intentionally reflects player charge only.
        float power = chargedShotPower;

        Vector2 velocity = (Vector2)arrowSpawn.right * power;
        Vector2 start = arrowSpawn.position;
        Vector2 effectiveAcceleration =
            Physics2D.gravity + Vector2.right * windStrength;

        for (int i = 0; i < trajectoryDots.Count; i++)
        {
            float time = (i + 1) * 0.105f;
            trajectoryDots[i].position =
                start + velocity * time + 0.5f * effectiveAcceleration * time * time;
        }
    }

    private void SetTrajectoryVisible(bool visible)
    {
        foreach (Transform dot in trajectoryDots)
            dot.gameObject.SetActive(visible);
    }

    private void UpdateCurrentShotPower()
    {
        float requiredDrag = Mathf.Max(
            120f, Screen.width * PowerDragScreenRatio);
        float horizontalPull = Mathf.Max(
            0f, shotDragStart.x - shotPointerPosition.x);
        charge01 = Mathf.Clamp01(horizontalPull / requiredDrag);
        chargedShotPower = CalculateShotPower(charge01);
    }

    private static float CalculateShotPower(float normalizedPower)
    {
        return Mathf.Lerp(MinPower, MaxPower, Mathf.Clamp01(normalizedPower));
    }

    private void LockEffectiveShotPower()
    {
        lockedChargedShotPower = chargedShotPower;
        float bowModifierPercent =
            EquipmentBonusProvider.GetEquippedBowShotPowerModifierPercent(save);
        const float arrowModifierPercent = 0f;
        lockedEffectiveShotPower =
            EquipmentShotPowerModifiers.CalculateEffectiveShotPower(
                lockedChargedShotPower,
                bowModifierPercent,
                arrowModifierPercent);
    }

    // Compatibilité avec ArrowController V3.
    // Les boss sont entièrement désactivés en V4.
    public bool IsBossRound()
    {
        return false;
    }

    public void RegisterBossHit(Vector2 impactPoint)
    {
        RegisterWorldImpact(impactPoint,false);
    }

    public bool IsFruit(Collider2D collider) =>
        collider != null && collider.transform == fruit;

    public bool IsVictim(Collider2D collider)
    {
        if (collider == null ||
            victim == null)
        {
            return false;
        }

        Transform hitTransform =
            collider.transform;

        return hitTransform == victim ||
               hitTransform.IsChildOf(
                   victim
               );
    }

    private int GetXpRequiredForRank(int rank)
    {
        return 250 + Mathf.Max(0,rank - 1) * 90;
    }

    private void AddCompletedLevelExperience(int completedLevel)
    {
        if (!completedLevelExperienceRewardTracker.TryClaim(completedLevel))
            return;

        CollectionManager collection = CollectionManager.Instance;
        CollectionItemData character = collection != null
            ? collection.GetItem(CollectionCategory.Character, activeCharacterId)
            : null;
        CollectionItemData target = collection != null
            ? collection.GetItem(CollectionCategory.Target, currentFruit)
            : null;

        LevelExperienceRewardContext rewardContext =
            new LevelExperienceRewardContext
            {
                CharacterExperienceBonus = GetLevelExperienceBonus(character),
                SpecialTargetExperienceBonus = currentTargetIsGold && target != null
                    ? RarityExperienceBonusResolver.GetFruitBonus((int)target.Rarity) * 2
                    : 0,
                ArrowExperiencePercentBonus = 0f
            };

        int experience =
            LevelExperienceRewardCalculator.Calculate(rewardContext);

        lastXpGain = experience;
        earnedXpThisRun += experience;
        xpFlashUntil = Time.unscaledTime + 1.10f;
        save.playerXp += experience;

        int required = GetXpRequiredForRank(save.playerRank);

        while (save.playerXp >= required)
        {
            save.playerXp -= required;
            save.playerRank++;
            required = GetXpRequiredForRank(save.playerRank);

            ShowNotification(
                "RANG " + save.playerRank + " !",
                new Color(0.38f,0.92f,1f)
            );

            AudioManager.Instance.Vibrate();
        }
    }

    private static int GetLevelExperienceBonus(CollectionItemData item)
    {
        return item != null
            ? item.ExperienceBonus
            : 0;
    }

    private void SpawnPremiumFruitFx(Vector2 position, bool perfect)
    {
        int juiceCount = perfect ? 16 : 9;

        for (int i = 0; i < juiceCount; i++)
        {
            CreateEffectPiece(
                juiceSprite,
                position,
                perfect ? 2.2f : 1.6f,
                perfect ? 5.4f : 4.0f,
                perfect ? 0.72f : 0.54f
            );
        }
    }

    public void RegisterHit(float normalizedDistance, Vector2 impactPoint)
    {
        RegisterHit(normalizedDistance, impactPoint, null);
    }

    public void RegisterHit(
        float normalizedDistance,
        Vector2 impactPoint,
        ProjectileEffectDefinition effectDefinition)
    {
        if (state != GameFlowState.Playing || canShoot || currentTargetResolved)
            return;
        currentTargetResolved = true;

        if (currentTargetIsHealingPotion)
        {
            bool healed = TryRestoreLifeFromHealingPotion();
            currentTargetIsHealingPotion = false;
            currentTargetIsGoldHealingPotion = false;
            fruit.gameObject.SetActive(false);
            ClearResolvedArrows();

            if (healed)
            {
                ShowNotification(
                    SpecialTargetLocalization.LifeRestoredFr.ToUpperInvariant(),
                    new Color(1f,0.30f,0.48f));
                AudioManager.Instance.PlayHit();
                AudioManager.Instance.Vibrate();
                SpawnFlash(impactPoint);
            }

            StartCoroutine(NextSpecialTargetRound());
            return;
        }

        bool perfect = normalizedDistance <= 0.30f;

        save.totalHits++;
        EquipmentCustomization.RegisterTargetHit(save,currentFruit);
        CollectionItemData hitTarget = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetItem(CollectionCategory.Target,currentFruit)
            : null;
        if (hitTarget != null && hitTarget.TargetType == TargetType.Vegetable)
            save.totalVegetablesHit++;
        else
            save.totalFruitsHit++;
        if (currentTargetIsGold)
            SpecialGoldTargetSystem.RegisterGoldFruitHit(
                save,EquipmentCustomization.TargetStableId(currentFruit));
        save.dailyHits++;
        MissionSystem.AddProgress(save, MissionProgressType.Hits);

        if (perfect)
        {
            save.perfectHits++;
            save.dailyPerfectHits++;
        }

        combo++;
        bestComboThisRun = Mathf.Max(
            bestComboThisRun,
            combo
        );

        if (ComboRunRules.IsNewHistoricalRecord(combo, save.bestCombo))
        {
            runWasNewComboRecord = true;
            save.bestCombo = combo;
        }

        if (combo > save.dailyBestCombo)
            save.dailyBestCombo = combo;

        float multiplier =
            GetScoreMultiplier(
                combo
            );

        int basePoints = 100;
        int perfectBonus =
            perfect
            ? 50
            : 0;

        float bowScoreBonus =
            EquipmentBonusProvider.GetEquippedBowScoreBonus(save);
        int earned =
            Mathf.RoundToInt(
                (
                    basePoints +
                    perfectBonus
                ) *
                multiplier *
                (1f + bowScoreBonus)
            );

        score += earned;

        // Correctif 31 : transmet le gain au panneau SCORE du HUD.
        lastScoreGain = earned;
        scoreFlashUntil = Time.unscaledTime + 1.10f;

        // Correctif 29 :
        // L'effet complet (+points / parfait / combo) n'apparaît plus au
        // point d'impact au-dessus de la victime. Il est placé au centre de
        // la caméra et devient l'unique message de combo affiché.
        Vector2 comboDisplayPosition =
            cam != null
                ? new Vector2(
                    cam.transform.position.x,
                    cam.transform.position.y + 0.18f
                )
                : impactPoint;

        FloatingScoreFx.Spawn(
            comboDisplayPosition,
            perfect,
            combo,
            effectsRoot
        );

        string effectId = effectDefinition != null
            ? effectDefinition.EffectId
            : ProjectileEffectSelection.NoneId;
        bool iceArrow = effectId == "effect_ice";

        if (iceArrow)
        {
            if (iceTargetShatterEffect == null)
                iceTargetShatterEffect =
                    GetComponent<IceTargetShatterEffect>();
            if (iceTargetShatterEffect == null)
                iceTargetShatterEffect =
                    gameObject.AddComponent<IceTargetShatterEffect>();

            iceTargetShatterEffect.Play(
                fruitRenderer, fruit, effectsRoot, impactPoint);
            if (fruitCollider != null)
                fruitCollider.enabled = false;
        }
        else
        {
            StartCoroutine(AnimateFruitImpact());
        }

        if (ShouldSpawnSpecificFruitImpact(effectId))
        {
            SpawnProjectileImpact(
                effectDefinition, impactPoint, Quaternion.identity);
        }

        SaveProgress();

        // Le deuxième message ShowNotification a été supprimé :
        // FloatingScoreFx est maintenant le seul affichage central du combo.

        if (perfect)
        {
            AudioManager.Instance.PlayClip(perfectClip);
            AudioManager.Instance.Vibrate();
            StartScreenShake(0.28f,0.14f);
            StartPerfectSlowMotion();
            SpawnFlash(impactPoint);
        }
        else if (combo >= 2)
        {
            if (combo >= 10)
                AudioManager.Instance.PlayLegendary();
            else
                AudioManager.Instance.PlayClip(comboClip);
        }

        if (!perfect)
        {
            StartScreenShake(
                combo >= 5 ? 0.14f : 0.11f,
                combo >= 5 ? 0.062f : 0.048f
            );
        }

        if (!iceArrow && effectId != "effect_rainbow" &&
            effectId != "effect_lightning")
            AudioManager.Instance.PlayHit();
        StartCoroutine(NextRound());
    }

    private bool TryRestoreLifeFromHealingPotion()
    {
        if (state != GameFlowState.Playing || lives <= 0)
        {
            return false;
        }

        int restoredLives = currentTargetIsGoldHealingPotion
            ? SpecialGoldTargetSystem.RestoreGoldLives(lives, MaxLives)
            : HealingPotionRules.RestoreOneLife(lives, MaxLives);
        if (restoredLives == lives)
            return false;

        lives = restoredLives;
        displayedLives = lives;
        if (currentTargetIsGoldHealingPotion)
        {
            SpecialGoldTargetSystem.RegisterGoldHealingPotionHit(save);
            AchievementSystem.Synchronize(save);
        }
        CommitSharedSave();

        return true;
    }

    public void RegisterVictimHit()
    {
        if (state != GameFlowState.Playing || canShoot || currentTargetResolved)
            return;
        currentTargetResolved = true;

        if (currentTargetIsHealingPotion)
        {
            currentTargetIsHealingPotion = false;
            currentTargetIsGoldHealingPotion = false;
            fruit.gameObject.SetActive(false);
            ClearResolvedArrows();
            StartCoroutine(NextSpecialTargetRound());
            return;
        }

        victimHitCount++;
        save.totalVictimHits++;
        save.totalMisses++;
        ResetCurrentCombo();
        victimReactionUntil = Time.unscaledTime + 0.65f;

        AudioManager.Instance.PlayMiss();
        AudioManager.Instance.Vibrate();

        ClearResolvedArrows();

        ShowNotification(
            "VICTIME TOUCHÉE " +
            victimHitCount,
            new Color(
                1f,
                0.30f,
                0.22f
            )
        );

        if (!LoseLife())
            return;

        StartCoroutine(RetryRound());
    }

    public void RegisterMiss()
    {
        if (state != GameFlowState.Playing || canShoot || currentTargetResolved)
            return;
        currentTargetResolved = true;

        // La fiole est un bonus facultatif : la manquer ne retire aucune vie,
        // ne casse pas le combo et n'alimente aucune statistique de cible.
        if (currentTargetIsHealingPotion)
        {
            currentTargetIsHealingPotion = false;
            currentTargetIsGoldHealingPotion = false;
            fruit.gameObject.SetActive(false);
            ClearResolvedArrows();
            StartCoroutine(NextSpecialTargetRound());
            return;
        }

        save.totalMisses++;

        int lostCombo = ResetCurrentCombo();
        victimReactionUntil = Time.unscaledTime + 0.65f;
        AudioManager.Instance.PlayMiss();
        AudioManager.Instance.Vibrate();

        ClearResolvedArrows();

        if (lostCombo > 0)
        {
            ShowNotification(
                "COMBO x" +
                lostCombo +
                " PERDU",
                new Color(
                    1f,
                    0.25f,
                    0.18f
                )
            );
        }
        else
        {
            ShowNotification(
                "TIR RATÉ",
                new Color(
                    1f,
                    0.42f,
                    0.35f
                )
            );
        }

        if (!LoseLife())
            return;

        StartCoroutine(RetryRound());
    }

    private bool LoseLife()
    {
        displayedLives = lives;
        int livesBeforeLoss = lives;
        lives = VictimHitRules.GetLivesAfterHit(lives);
        pendingHealingVialAttempts =
            HealingPotionRules.ArmAttemptAfterLifeLost(
                pendingHealingVialAttempts,
                livesBeforeLoss,
                lives,
                MaxLives);

        heartBreakUntil = Time.unscaledTime + 1.10f;
        AudioManager.Instance.PlayHeartBreak();
        StartScreenShake(0.18f,0.075f);

        if (!VictimHitRules.IsGameOver(lives))
            return true;

        TryEndGame();
        return false;
    }

    private int ResetCurrentCombo()
    {
        int lostCombo = combo;
        combo = ComboRunRules.ResetCurrentCombo();
        return lostCombo;
    }

    private bool TryEndGame()
    {
        if (state == GameFlowState.GameOver)
            return false;

        state = GameFlowState.GameOver;
        canShoot = false;
        ResetShotInput(0.30f);

        if (runWasNewComboRecord)
        {
            ShowNotification(
                "NOUVEAU RECORD\nCOMBO",
                new Color(1f, 0.82f, 0.20f));
        }

        FinalizeRunReward();
        CommitFragmentRewards();
        if (UIManager.Instance != null)
            UIManager.Instance.ShowGameOver();
        AchievementSystem.Synchronize(save);
        OnlineLeaderboardManager.NotifyValidatedGameOver(score);
        AudioManager.Instance.PlayGameOver();
        return true;
    }

    public bool CheckNearMiss(Vector2 arrowPosition)
    {
        if (victim == null || state != GameFlowState.Playing)
            return false;

        Vector2 headPosition =
            victimHeadAnchor != null
            ? (Vector2)victimHeadAnchor.position
            : (Vector2)victim.position +
              new Vector2(
                  0f,
                  0.78f
              );

        float distance = Vector2.Distance(arrowPosition,headPosition);

        return distance < 0.58f && distance > 0.25f;
    }

    public void RegisterNearMiss()
    {
        victimReactionUntil = Time.unscaledTime + 0.75f;
        AudioManager.Instance.PlayNearMiss();
        ShowNotification(
            "TOUT PRÈS !",
            new Color(1f,0.72f,0.32f)
        );
    }

    private float GetScoreMultiplier(
        int currentCombo)
    {
        if (currentCombo >= 11)
            return 2.5f;

        if (currentCombo >= 8)
            return 2.0f;

        if (currentCombo >= 5)
            return 1.5f;

        if (currentCombo >= 3)
            return 1.2f;

        return 1.0f;
    }

    private string GetComboRank(int currentCombo, bool perfect)
    {
        if (perfect && currentCombo >= 10)
            return "LÉGENDAIRE";

        if (perfect)
            return "PARFAIT";

        if (currentCombo >= 10)
            return "LÉGENDAIRE";

        if (currentCombo >= 7)
            return "INCROYABLE";

        if (currentCombo >= 5)
            return "EXCELLENT";

        if (currentCombo >= 3)
            return "SUPER";

        return "BON TIR";
    }

    private Color GetComboColor(int currentCombo)
    {
        if (currentCombo >= 10)
            return new Color(1f,0.52f,0.14f);

        if (currentCombo >= 7)
            return new Color(0.88f,0.38f,1f);

        if (currentCombo >= 5)
            return new Color(0.30f,0.86f,1f);

        return new Color(0.45f,1f,0.52f);
    }

    private void SpawnFlash(Vector2 position)
    {
        GameObject flash = CreateSprite(
            "PerfectFlash",
            flashSprite,
            effectsRoot,
            position,
            Vector3.one * 1.35f,
            40
        );

        StartCoroutine(AnimateFlash(flash.transform));
    }

    private IEnumerator AnimateFlash(Transform flash)
    {
        float duration = 0.26f;
        float start = Time.unscaledTime;

        while (flash != null && Time.unscaledTime - start < duration)
        {
            float t = (Time.unscaledTime - start) / duration;
            flash.localScale = Vector3.one * Mathf.Lerp(0.45f,2.15f,t);

            SpriteRenderer renderer = flash.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                Color color = renderer.color;
                color.a = 1f - t;
                renderer.color = color;
            }

            yield return null;
        }

        if (flash != null)
            Destroy(flash.gameObject);
    }

    private void SpawnFruitSplit(Vector2 position)
    {
        Sprite source =
            fruitRenderer != null
            ? fruitRenderer.sprite
            : null;

        if (source == null ||
            source.texture == null)
        {
            return;
        }

        const int columns = 3;
        const int rows = 2;

        Rect sourceRect = source.rect;

        float fragmentWidth =
            sourceRect.width / columns;

        float fragmentHeight =
            sourceRect.height / rows;

        Color fruitColor =
            GetFruitParticleColor();

        int fragmentIndex = 0;

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0;
                 column < columns;
                 column++)
            {
                Rect fragmentRect =
                    new Rect(
                        sourceRect.x +
                        column * fragmentWidth,
                        sourceRect.y +
                        row * fragmentHeight,
                        fragmentWidth,
                        fragmentHeight
                    );

                Sprite fragmentSprite =
                    Sprite.Create(
                        source.texture,
                        fragmentRect,
                        new Vector2(0.5f,0.5f),
                        source.pixelsPerUnit,
                        0u,
                        SpriteMeshType.FullRect
                    );

                float horizontalDirection =
                    column - 1f;

                float verticalDirection =
                    row == 0 ? -0.20f : 0.65f;

                Vector2 velocity =
                    new Vector2(
                        horizontalDirection *
                        Random.Range(1.8f,3.2f) +
                        Random.Range(-0.55f,0.55f),
                        Random.Range(2.5f,4.8f) +
                        verticalDirection
                    );

                CreateFruitFragment(
                    fragmentSprite,
                    position,
                    velocity,
                    fragmentIndex,
                    fruitColor
                );

                fragmentIndex++;
            }
        }

        SpawnFruitJuiceBurst(
            position,
            fruitColor,
            18
        );

        SpawnFruitLeaves(
            position,
            4
        );
    }

    private void CreateFruitFragment(
        Sprite fragmentSprite,
        Vector2 position,
        Vector2 velocity,
        int fragmentIndex,
        Color fruitColor)
    {
        GameObject fragment =
            CreateSprite(
                "FruitFragment_" +
                fragmentIndex,
                fragmentSprite,
                effectsRoot,
                position +
                Random.insideUnitCircle * 0.10f,
                Vector3.one *
                Random.Range(0.88f,1.05f),
                31
            );

        SpriteRenderer renderer =
            fragment.GetComponent<SpriteRenderer>();

        if (renderer != null)
            renderer.color = Color.white;

        Rigidbody2D body =
            fragment.AddComponent<Rigidbody2D>();

        body.gravityScale =
            Random.Range(0.72f,0.95f);

        body.linearVelocity =
            velocity;

        body.angularVelocity =
            Random.Range(-520f,520f);

        StartCoroutine(
            FadeFruitFragment(
                fragment,
                fragmentSprite,
                1.20f +
                Random.Range(0f,0.28f)
            )
        );
    }

    private IEnumerator FadeFruitFragment(
        GameObject fragment,
        Sprite runtimeSprite,
        float lifetime)
    {
        float start =
            Time.unscaledTime;

        Vector3 initialScale =
            fragment != null
            ? fragment.transform.localScale
            : Vector3.one;

        while (fragment != null &&
               Time.unscaledTime - start <
               lifetime)
        {
            float progress =
                (Time.unscaledTime - start) /
                lifetime;

            if (progress > 0.58f)
            {
                float fadeProgress =
                    Mathf.InverseLerp(
                        0.58f,
                        1f,
                        progress
                    );

                SpriteRenderer renderer =
                    fragment.GetComponent<SpriteRenderer>();

                if (renderer != null)
                {
                    Color color =
                        renderer.color;

                    color.a =
                        1f - fadeProgress;

                    renderer.color =
                        color;
                }

                fragment.transform.localScale =
                    Vector3.Lerp(
                        initialScale,
                        initialScale * 0.54f,
                        fadeProgress
                    );
            }

            yield return null;
        }

        if (fragment != null)
            Destroy(fragment);

        if (runtimeSprite != null)
            Destroy(runtimeSprite);
    }

    private void SpawnFruitJuiceBurst(
        Vector2 position,
        Color fruitColor,
        int count)
    {
        if (juiceSprite == null)
            return;

        for (int i = 0; i < count; i++)
        {
            GameObject drop =
                CreateSprite(
                    "FruitJuice",
                    juiceSprite,
                    effectsRoot,
                    position +
                    Random.insideUnitCircle *
                    0.12f,
                    Vector3.one *
                    Random.Range(0.18f,0.42f),
                    33
                );

            SpriteRenderer renderer =
                drop.GetComponent<SpriteRenderer>();

            if (renderer != null)
            {
                renderer.color =
                    new Color(
                        fruitColor.r,
                        fruitColor.g,
                        fruitColor.b,
                        Random.Range(0.72f,1f)
                    );
            }

            Rigidbody2D body =
                drop.AddComponent<Rigidbody2D>();

            body.gravityScale =
                Random.Range(0.45f,0.78f);

            float angle =
                Random.Range(
                    12f,
                    168f
                ) * Mathf.Deg2Rad;

            float speed =
                Random.Range(
                    2.3f,
                    6.2f
                );

            body.linearVelocity =
                new Vector2(
                    Mathf.Cos(angle),
                    Mathf.Sin(angle)
                ) * speed;

            body.angularVelocity =
                Random.Range(
                    -650f,
                    650f
                );

            Destroy(
                drop,
                Random.Range(0.50f,0.82f)
            );
        }
    }

    private void SpawnFruitLeaves(
        Vector2 position,
        int count)
    {
        if (leafSprite == null)
            return;

        for (int i = 0; i < count; i++)
        {
            GameObject leaf =
                CreateSprite(
                    "FruitLeaf",
                    leafSprite,
                    effectsRoot,
                    position,
                    Vector3.one *
                    Random.Range(0.20f,0.40f),
                    32
                );

            Rigidbody2D body =
                leaf.AddComponent<Rigidbody2D>();

            body.gravityScale =
                Random.Range(0.40f,0.66f);

            body.linearVelocity =
                new Vector2(
                    Random.Range(-3.4f,3.4f),
                    Random.Range(2.1f,5.0f)
                );

            body.angularVelocity =
                Random.Range(-520f,520f);

            Destroy(
                leaf,
                Random.Range(0.75f,1.10f)
            );
        }
    }

    private Color GetFruitParticleColor()
    {
        switch (currentFruit)
        {
            case 0:
                return new Color(
                    0.92f,
                    0.10f,
                    0.08f
                );

            case 1:
                return new Color(
                    1f,
                    0.48f,
                    0.05f
                );

            case 2:
                return new Color(
                    0.72f,
                    0.86f,
                    0.12f
                );

            case 3:
                return new Color(
                    0.52f,
                    0.10f,
                    0.62f
                );

            case 4:
                return new Color(
                    0.32f,
                    0.76f,
                    0.20f
                );

            default:
                return new Color(
                    0.96f,
                    0.12f,
                    0.18f
                );
        }
    }

    private void SpawnImpactEffect(Vector2 position, bool perfect)
    {
        Color fruitColor = GetFruitParticleColor();
        int particleCount = perfect ? 15 : 10;

        GameObject flash = CreateSprite(
            "FruitImpactFlash",
            flashSprite,
            effectsRoot,
            position,
            Vector3.one * (perfect ? 0.26f : 0.20f),
            39);
        SpriteRenderer flashRenderer = flash.GetComponent<SpriteRenderer>();
        if (flashRenderer != null)
        {
            Color flashColor = Color.Lerp(fruitColor, Color.white, 0.28f);
            flashColor.a = 0.82f;
            flashRenderer.color = flashColor;
        }
        StartCoroutine(AnimateFruitImpactFlash(flash.transform));

        for (int i = 0; i < particleCount; i++)
        {
            bool juicePixel = i % 3 == 0;
            CreateEffectPieceTinted(
                juicePixel ? juiceSprite : fragmentSprite,
                position,
                1.0f,
                perfect ? 4.1f : 3.4f,
                Random.Range(0.25f, 0.45f),
                Color.Lerp(fruitColor, Color.white,
                    juicePixel ? 0.18f : Random.Range(0f, 0.12f)),
                Random.Range(0.16f, 0.34f),
                0.78f
            );
        }
    }

    private static bool ShouldSpawnSpecificFruitImpact(string effectId)
    {
        return effectId == "effect_ice" || effectId == "effect_fire" ||
            effectId == "effect_hunt" || effectId == "effect_rainbow" ||
            effectId == "effect_lightning";
    }

    public void SpawnProjectileImpact(
        ProjectileEffectDefinition effectDefinition,
        Vector2 position,
        Quaternion rotation)
    {
        if (effectDefinition == null ||
            string.IsNullOrEmpty(effectDefinition.ImpactPrefabId))
            return;

        GameObject impactPrefab = Resources.Load<GameObject>(
            effectDefinition.ImpactPrefabId);
        if (impactPrefab != null)
        {
            GameObject impact = Instantiate(
                impactPrefab, position, rotation, effectsRoot);
            Destroy(impact, 2f);
            if (!string.IsNullOrEmpty(effectDefinition.ImpactSoundId) &&
                AudioController.Instance != null)
                AudioController.Instance.PlayEffect(Resources.Load<AudioClip>(
                    effectDefinition.ImpactSoundId), 1f);
            return;
        }

        SpawnImpactRing(position, effectDefinition.TrailColor, false);
        SpawnElementalImpactBurst(
            position,
            effectDefinition.EffectType,
            effectDefinition.TrailColor,
            false);
    }

    private IEnumerator AnimateFruitImpactFlash(Transform flash)
    {
        const float duration = 0.10f;
        float start = Time.unscaledTime;
        Vector3 startScale = flash != null ? flash.localScale : Vector3.one;
        while (flash != null && Time.unscaledTime - start < duration)
        {
            float t = (Time.unscaledTime - start) / duration;
            flash.localScale = startScale * Mathf.Lerp(0.72f, 1.18f, t);
            SpriteRenderer renderer = flash.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                Color color = renderer.color;
                color.a = 0.82f * (1f - t);
                renderer.color = color;
            }
            yield return null;
        }
        if (flash != null)
            Destroy(flash.gameObject);
    }

    private IEnumerator AnimateFruitImpact()
    {
        if (fruit == null)
            yield break;
        Vector3 originalScale = fruit.localScale;
        const float duration = 0.14f;
        float start = Time.unscaledTime;
        CircleCollider2D fruitCollider = fruit.GetComponent<CircleCollider2D>();
        if (fruitCollider != null)
            fruitCollider.enabled = false;
        while (fruit != null && Time.unscaledTime - start < duration)
        {
            float t = (Time.unscaledTime - start) / duration;
            float squash = Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI);
            fruit.localScale = new Vector3(
                originalScale.x * (1f + squash * 0.10f),
                originalScale.y * (1f - squash * 0.24f),
                originalScale.z);
            if (fruitRenderer != null)
            {
                Color color = fruitRenderer.color;
                color.a = 1f - Mathf.Clamp01((t - 0.45f) / 0.55f);
                fruitRenderer.color = color;
            }
            yield return null;
        }
        if (fruit != null)
        {
            fruit.localScale = originalScale;
            fruit.gameObject.SetActive(false);
        }
    }

    private void SpawnElementalImpactBurst(
        Vector2 position,
        EquippedArrowEffect effect,
        Color color,
        bool perfect)
    {
        int count;
        float minimumSpeed;
        float maximumSpeed;
        float lifetime;
        float gravity;

        switch (effect)
        {
            case EquippedArrowEffect.Phoenix:
                count = perfect ? 22 : 13;
                minimumSpeed = 1.8f;
                maximumSpeed = perfect ? 7.0f : 5.3f;
                lifetime = 0.72f;
                gravity = -0.20f;
                break;

            case EquippedArrowEffect.Royal:
                count = perfect ? 14 : 8;
                minimumSpeed = 1.4f;
                maximumSpeed = perfect ? 4.8f : 3.7f;
                lifetime = 0.54f;
                gravity = 0.08f;
                break;

            case EquippedArrowEffect.Hunting:
                count = perfect ? 9 : 5;
                minimumSpeed = 0.9f;
                maximumSpeed = perfect ? 3.5f : 2.7f;
                lifetime = 0.42f;
                gravity = 0.48f;
                break;

            case EquippedArrowEffect.DragonScale:
                count = perfect ? 17 : 10;
                minimumSpeed = 1.1f;
                maximumSpeed = perfect ? 4.5f : 3.4f;
                lifetime = 0.68f;
                gravity = 0.62f;
                break;

            case EquippedArrowEffect.Divine:
                count = perfect ? 20 : 12;
                minimumSpeed = 1.25f;
                maximumSpeed = perfect ? 5.2f : 4.0f;
                lifetime = 0.64f;
                gravity = -0.05f;
                break;



            default:
                count = perfect ? 12 : 7;
                minimumSpeed = 1.5f;
                maximumSpeed = perfect ? 5.4f : 4.1f;
                lifetime = 0.58f;
                gravity = 0.35f;
                break;
        }

        for (int i = 0; i < count; i++)
        {
            Sprite particleSprite =
                effect == EquippedArrowEffect.DragonScale
                    ? fragmentSprite
                    : sparkSprite;

            Color particleColor =
                Color.Lerp(
                    color,
                    Color.white,
                    Random.Range(0.0f,0.42f)
                );

            CreateEffectPieceTinted(
                particleSprite,
                position,
                minimumSpeed,
                maximumSpeed,
                lifetime * Random.Range(0.76f,1.16f),
                particleColor,
                effect == EquippedArrowEffect.Standard
                    ? Random.Range(0.16f,0.34f)
                    : Random.Range(0.26f,0.60f),
                gravity
            );
        }
    }

    private void SpawnImpactRing(
        Vector2 position,
        Color color,
        bool perfect)
    {
        GameObject ring = CreateSprite(
            perfect
                ? "PerfectImpactRing"
                : "ImpactRing",
            flashSprite,
            effectsRoot,
            position,
            Vector3.one * (perfect ? 0.62f : 0.38f),
            39
        );

        SpriteRenderer renderer =
            ring.GetComponent<SpriteRenderer>();

        if (renderer != null)
        {
            Color ringColor =
                Color.Lerp(
                    color,
                    Color.white,
                    perfect ? 0.58f : 0.26f
                );

            ringColor.a =
                perfect ? 0.92f : 0.58f;

            renderer.color = ringColor;
        }

        StartCoroutine(
            AnimateImpactRing(
                ring.transform,
                perfect
            )
        );

        if (perfect)
        {
            GameObject secondRing = CreateSprite(
                "PerfectImpactRingOuter",
                flashSprite,
                effectsRoot,
                position,
                Vector3.one * 0.30f,
                38
            );

            SpriteRenderer secondRenderer =
                secondRing.GetComponent<SpriteRenderer>();

            if (secondRenderer != null)
            {
                Color outerColor =
                    Color.Lerp(
                        color,
                        Color.white,
                        0.76f
                    );

                outerColor.a = 0.70f;
                secondRenderer.color = outerColor;
            }

            StartCoroutine(
                AnimateImpactRingDelayed(
                    secondRing.transform,
                    0.055f
                )
            );
        }
    }

    private IEnumerator AnimateImpactRing(
        Transform ring,
        bool perfect)
    {
        float duration =
            perfect ? 0.42f : 0.28f;

        float start =
            Time.unscaledTime;

        Vector3 startScale =
            ring != null
                ? ring.localScale
                : Vector3.one;

        float targetMultiplier =
            perfect ? 4.2f : 3.0f;

        while (
            ring != null &&
            Time.unscaledTime - start < duration
        )
        {
            float t =
                (Time.unscaledTime - start) /
                duration;

            float eased =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            ring.localScale =
                startScale *
                Mathf.Lerp(
                    1f,
                    targetMultiplier,
                    eased
                );

            SpriteRenderer renderer =
                ring.GetComponent<SpriteRenderer>();

            if (renderer != null)
            {
                Color current =
                    renderer.color;

                current.a =
                    Mathf.Lerp(
                        current.a,
                        0f,
                        t
                    );

                renderer.color = current;
            }

            yield return null;
        }

        if (ring != null)
            Destroy(ring.gameObject);
    }

    private IEnumerator AnimateImpactRingDelayed(
        Transform ring,
        float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        yield return AnimateImpactRing(ring,true);
    }

    private void CreateEffectPiece(
        Sprite sprite,
        Vector2 position,
        float minimumSpeed,
        float maximumSpeed,
        float lifetime)
    {
        CreateEffectPieceTinted(
            sprite,
            position,
            minimumSpeed,
            maximumSpeed,
            lifetime,
            Color.white,
            Random.Range(0.35f,0.68f),
            0.65f
        );
    }

    private void CreateEffectPieceTinted(
        Sprite sprite,
        Vector2 position,
        float minimumSpeed,
        float maximumSpeed,
        float lifetime,
        Color color,
        float scale,
        float gravity)
    {
        GameObject piece = CreateSprite(
            "ImpactFX",
            sprite,
            effectsRoot,
            position,
            Vector3.one * scale,
            30
        );

        SpriteRenderer renderer =
            piece.GetComponent<SpriteRenderer>();

        if (renderer != null)
            renderer.color = color;

        Rigidbody2D body =
            piece.AddComponent<Rigidbody2D>();

        body.gravityScale = gravity;

        float angle =
            Random.Range(
                12f,
                168f
            ) *
            Mathf.Deg2Rad;

        float speed =
            Random.Range(
                minimumSpeed,
                maximumSpeed
            );

        body.linearVelocity =
            new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            ) *
            speed;

        body.angularVelocity =
            Random.Range(
                -520f,
                520f
            );

        Destroy(piece,lifetime);
    }

    private void ShowNotification(string text, Color color)
    {
        notificationText = text;
        notificationColor = color;
        notificationUntil = Time.unscaledTime + 1.35f;
    }

    private IEnumerator NextRound()
    {
        // Correctif 33 - Phase 3 : la disparition est déclenchée dès la fin
        // du tir réussi, avant même le délai de changement de niveau. Cela
        // rend l'effet visible et supprime aussi les anciens flèches ratés.
        ClearResolvedArrows();

        yield return new WaitForSeconds(0.85f);

        AddCompletedLevelExperience(level);
        score += Mathf.RoundToInt(
            250f * (1f + EquipmentBonusProvider.GetEquippedBowScoreBonus(save)));
        level++;
        save.highestLevel = Mathf.Max(save.highestLevel,level);
        AchievementSystem.Synchronize(save);

        MissionSystem.AddProgress(
            save,
            MissionProgressType.Levels
        );

        SaveProgress();
        StartRound();
    }

    private IEnumerator NextSpecialTargetRound()
    {
        yield return new WaitForSeconds(0.55f);
        if (state != GameFlowState.GameOver)
            StartRound();
    }

    private IEnumerator RetryRound()
    {
        yield return new WaitForSeconds(0.85f);
        StartRetryAttempt();
    }

    // Après un tir raté, on conserve exactement la même cible et le même
    // niveau. Seul un nouveau flèche est préparé. Le fruit ne sera remplacé
    // qu'après avoir été touché, lorsque NextRound() augmente le niveau.
    private void StartRetryAttempt()
    {
        if (state == GameFlowState.GameOver)
            return;

        state = GameFlowState.Playing;
        Time.timeScale = 1f;
        canShoot = true;
        currentTargetResolved = false;

        charging = false;
        charge01 = 0f;
        shotDragStart = Vector2.zero;
        shotPointerPosition = Vector2.zero;
        shotStartAngle = 0f;
        displayedLives = lives;

        // La cible actuelle reste visible et conserve son fruit, sa position,
        // son mouvement et le vent du niveau en cours.
        if (fruit != null)
            fruit.gameObject.SetActive(true);

        SpawnArrow();
    }

    private void EvaluateAchievements()
    {
        AchievementSystem.Synchronize(save);
    }

    private void UnlockAchievement(int achievementIndex, bool condition)
    {
        if (!condition)
            return;

        int bit = 1 << achievementIndex;
        save.achievementsMask |= bit;
    }

    private void ApplyCosmeticProgressionUnlocks()
    {
        // Version 3.1 :
        // les objets cosmétiques sont maintenant achetés
        // avec des pièces depuis la Collection.
        // Le premier modèle de chaque catégorie reste gratuit.
        save.unlockedBowsMask |= 1;
        save.unlockedArrowsMask |= 1;
        save.unlockedArcherSkinsMask |= 1;
        save.unlockedEffectsMask |= 1;
    }

    private void FinalizeRunReward()
    {
        if (runRewardGranted)
            return;

        runRewardGranted = true;

        int levelsReached =
            Mathf.Max(
                1,
                level
            );

        int baseRunCoins =
            GetCoinsForDistance(
                levelsReached
            );

        runWasNewScoreRecord =
            score >
            save.bestScore;

        runWasNewLevelRecord =
            levelsReached >
            save.highestLevel;

        if (runWasNewScoreRecord ||
            runWasNewLevelRecord)
        {
            baseRunCoins += 15;
        }

        float bowGoldBonus =
            EquipmentBonusProvider.GetEquippedBowGoldBonus(save);
        finalRunCoins = RunRewardCalculator.CalculateGold(
            baseRunCoins,
            0,
            bowGoldBonus);

        save.coins +=
            finalRunCoins;

        save.totalRunRewardCoinsV4 +=
            finalRunCoins;

        save.bestRunRewardCoinsV4 =
            Mathf.Max(
                save.bestRunRewardCoinsV4,
                finalRunCoins
            );
    }

    private int GetCoinsForDistance(
        int levelsReached)
    {
        if (levelsReached >= 100)
            return 200;

        if (levelsReached >= 50)
            return 90;

        if (levelsReached >= 30)
            return 50;

        if (levelsReached >= 20)
            return 30;

        if (levelsReached >= 10)
            return 12;

        return Mathf.Max(
            1,
            levelsReached
        );
    }

    private void SaveProgress()
    {
        CommitPlayTime();

        if (score > save.bestScore)
            save.bestScore = score;

        if (level > save.highestLevel)
            save.highestLevel = level;

        // Les fruits ne sont plus des récompenses. Le masque historique des
        // fruits est désormais utilisé par la collection d'effets V5.
        ApplyCosmeticProgressionUnlocks();

        if (CollectionManager.Instance != null)
            CollectionManager.Instance.RefreshTargetUnlocks();

        EvaluateAchievements();

        // La sauvegarde centrale est écrite avant que GameManager ne demande
        // aux récompenses et à la collection de relire les nouvelles valeurs.
        CommitSharedSave();
    }

    private bool fragmentRewardsCommitted;

    private void CommitFragmentRewards()
    {
        if (fragmentRewardsCommitted)
            return;

        EquipmentFragmentRewardService.TryGrantForRunAndSave(
            save, Mathf.Max(1, level), save.totalGames, SaveProgress);
        fragmentRewardsCommitted = true;
    }

    private void TogglePause()
    {
        if (state == GameFlowState.GameOver)
            return;

        if (state == GameFlowState.Paused)
        {
            state = GameFlowState.Playing;
            pauseSettingsOpen = false;
            pauseQuitConfirmationOpen = false;
            Time.timeScale = 1f;

            ResetShotInput(
                0.28f
            );

            if (UIManager.Instance != null)
                UIManager.Instance.ShowHUD();
        }
        else
        {
            state = GameFlowState.Paused;
            Time.timeScale = 0f;

            ResetShotInput(
                0.28f
            );

            if (UIManager.Instance != null)
                UIManager.Instance.ShowPause();
        }
    }

    private void Restart()
    {
        CommitFragmentRewards();
        SaveProgress();
        AcquireSharedSave();

        Time.timeScale = 1f;
        targetCameraSize = normalCameraSize;
        pauseSettingsOpen = false;
        pauseQuitConfirmationOpen = false;
        slowMotionUntil = 0f;
        StopAllCoroutines();

        ClearGeneratedArrowsAndEffects();

        score = 0;
        lives = MaxLives;
        level = 1;
        combo = 0;
        currentTargetIsHealingPotion = false;
        currentTargetIsGoldHealingPotion = false;
        currentTargetIsGold = false;
        previousSpawnWasHealingPotion = false;
        pendingHealingVialAttempts = 0;
        bestComboThisRun = 0;
        earnedXpThisRun = 0;
        completedLevelExperienceRewardTracker.Reset();
        roundCoins = 0;
        finalRunCoins = 0;
        runRewardGranted = false;
        fragmentRewardsCommitted = false;
        save.totalGames++;
        save.dailyGames++;
        EquipmentFragmentRewardService.BeginRun(save);
        CommitSharedSave();
        runWasNewScoreRecord = false;
        runWasNewLevelRecord = false;
        runWasNewComboRecord = false;
        state = GameFlowState.Playing;
        canShoot = true;

        ResetShotInput(
            0.30f
        );

        if (UIManager.Instance != null)
            UIManager.Instance.ShowHUD();
        notificationText = "";
        notificationUntil = 0f;
        roundSummaryVisible = false;
        heartBreakUntil = 0f;
        victimReactionUntil = 0f;
        victimHitCount = 0;

        RestoreRunTransformReferences();

        if (HUDController.Instance != null)
            HUDController.Instance.RestoreGameplayTransformReferences();

        StartRound();
    }

    private void CaptureRunTransformReferences()
    {
        if (world == null || playerRoot == null || archerRenderer == null ||
            bowPivot == null || arrowSpawn == null || targetRoot == null ||
            victim == null)
        {
            return;
        }

        worldReferencePosition = world.position;
        worldReferenceRotation = world.rotation;
        worldReferenceScale = world.localScale;

        playerReferencePosition = playerRoot.position;
        playerReferenceRotation = playerRoot.rotation;
        playerReferenceScale = playerRoot.localScale;

        archerReferenceLocalPosition = archerRenderer.transform.localPosition;
        archerReferenceLocalRotation = archerRenderer.transform.localRotation;
        archerReferenceLocalScale = archerRenderer.transform.localScale;

        bowPoseReferenceLocalPosition = bowPivot.localPosition;
        bowPoseReferenceLocalRotation = bowPivot.localRotation;
        bowPoseReferenceLocalScale = bowPivot.localScale;

        arrowSpawnReferenceLocalPosition = arrowSpawn.localPosition;
        arrowSpawnReferenceLocalRotation = arrowSpawn.localRotation;
        arrowSpawnReferenceLocalScale = arrowSpawn.localScale;

        targetReferencePosition = targetRoot.position;
        targetReferenceRotation = targetRoot.rotation;
        targetReferenceScale = targetRoot.localScale;

        victimReferenceLocalPosition = victim.localPosition;
        victimReferenceLocalRotation = victim.localRotation;
        victimReferenceLocalScale = victim.localScale;
        targetBaseYReference = targetBaseY;

        runTransformReferencesCaptured = true;
    }

    private void RestoreRunTransformReferences()
    {
        if (!runTransformReferencesCaptured)
            return;

        world.position = worldReferencePosition;
        world.rotation = worldReferenceRotation;
        world.localScale = worldReferenceScale;

        playerRoot.position = playerReferencePosition;
        playerRoot.rotation = playerReferenceRotation;
        playerRoot.localScale = playerReferenceScale;

        archerRenderer.transform.localPosition = archerReferenceLocalPosition;
        archerRenderer.transform.localRotation = archerReferenceLocalRotation;
        archerRenderer.transform.localScale = archerReferenceLocalScale;

        bowPivot.localPosition = bowPoseReferenceLocalPosition;
        bowPivot.localRotation = bowPoseReferenceLocalRotation;
        bowPivot.localScale = bowPoseReferenceLocalScale;
        bowRestLocalPosition = bowPoseReferenceLocalPosition;
        bowPoseInitialized = true;
        bowReleaseStartedAt = -10f;
        bowReleaseStrength = 0f;

        arrowSpawn.localPosition = arrowSpawnReferenceLocalPosition;
        arrowSpawn.localRotation = arrowSpawnReferenceLocalRotation;
        arrowSpawn.localScale = arrowSpawnReferenceLocalScale;

        targetRoot.position = targetReferencePosition;
        targetRoot.rotation = targetReferenceRotation;
        targetRoot.localScale = targetReferenceScale;

        victim.localPosition = victimReferenceLocalPosition;
        victim.localRotation = victimReferenceLocalRotation;
        victim.localScale = victimReferenceLocalScale;
        targetBaseY = targetBaseYReference;
    }

    private void ReturnToMenu()
    {
        SaveProgress();
        Time.timeScale = 1f;
        StopAllCoroutines();

        pauseSettingsOpen = false;
        pauseQuitConfirmationOpen = false;

        ResetShotInput(
            0.30f
        );

        enabled = false;
        CleanupGeneratedScene();

        if (UIManager.Instance != null)
            UIManager.Instance.ResetToMainMenu();

        MainMenuController menu =
            FindFirstObjectByType<
                MainMenuController
            >();

        if (menu == null)
        {
            GameObject host =
                new GameObject(
                    "MainMenuController"
                );

            menu =
                host.AddComponent<
                    MainMenuController
                >();
        }

        menu.ForceShow();

        Destroy(gameObject);
    }

    private void ClearResolvedArrows()
    {
        ClearArrows(true);
    }

    private void ClearArrows(bool preserveLoadedArrow)
    {
#if UNITY_2023_1_OR_NEWER
        ArrowController[] arrows = FindObjectsByType<ArrowController>(
            FindObjectsInactive.Include
        );
#else
        ArrowController[] arrows = FindObjectsOfType<ArrowController>();
#endif
        foreach (ArrowController arrow in arrows)
        {
            if (arrow == null ||
                (preserveLoadedArrow && arrow.gameObject == loadedArrow))
                continue;

            arrow.gameObject.SetActive(false);
            Destroy(arrow.gameObject);
        }

        if (!preserveLoadedArrow)
        {
            if (loadedArrowVisual != null)
                Destroy(loadedArrowVisual);
            loadedArrowVisual = null;
            loadedArrow = null;
            loadedArrowBody = null;
        }
    }

    private void ClearGeneratedArrowsAndEffects()
    {
        ClearArrows(false);

        if (effectsRoot != null)
        {
            for (int i = effectsRoot.childCount - 1; i >= 0; i--)
                Destroy(effectsRoot.GetChild(i).gameObject);
        }

        SetTrajectoryVisible(false);
    }

    private void CleanupGeneratedScene()
    {
        if (generatedSceneCleaned)
            return;

        generatedSceneCleaned = true;

        StopWeatherLoop();
        StopAllCoroutines();

        ClearArrows(false);

        if (cam != null)
            Destroy(cam.gameObject);

        if (world != null)
            Destroy(world.gameObject);

        cam = null;
        world = null;
        loadedArrow = null;
        loadedArrowBody = null;
        arrowContainer = null;
        effectsRoot = null;
        targetRoot = null;
        fruit = null;
        victim = null;
        bowPivot = null;
        arrowMount = null;
        arrowSpawn = null;

        trajectoryDots.Clear();
    }

    private void OnGUI()
    {
        if (!IsGameplayInterfaceActive())
            return;

        EnsureStyles();

        // Seuls le tutoriel et le résumé de manche restent provisoirement
        // en IMGUI. HUD, Pause, confirmation et Game Over sont exclusivement
        // affichés par HUDController sur un Canvas Unity.

        if (tutorialVisible)
            DrawTutorial();

        if (roundSummaryVisible)
            DrawRoundSummary();

        // Pause et Game Over sont désormais affichés par le Canvas HUD.
    }

    private Rect GetSafeScreenRect()
    {
        Rect safe = Screen.safeArea;

        if (safe.width <= 0f || safe.height <= 0f)
            return new Rect(0f,0f,Screen.width,Screen.height);

        return new Rect(
            safe.x,
            Screen.height - safe.yMax,
            safe.width,
            safe.height
        );
    }

    private Rect GetTutorialButtonRect()
    {
        Rect safe = GetSafeScreenRect();
        float width = Mathf.Min(safe.width * 0.34f,520f);
        float height = safe.height * 0.10f;

        return new Rect(
            safe.x + (safe.width - width) * 0.5f,
            safe.y + safe.height * 0.72f,
            width,
            height
        );
    }

    private void DrawTutorial()
    {
        GUI.color = new Color(0f,0f,0f,0.70f);
        GUI.DrawTexture(
            new Rect(0f,0f,Screen.width,Screen.height),
            Texture2D.whiteTexture
        );
        GUI.color = Color.white;

        Rect safe = GetSafeScreenRect();
        float width = Mathf.Min(safe.width * 0.62f,900f);
        float height = safe.height * 0.54f;

        Rect panelRect = new Rect(
            safe.x + (safe.width - width) * 0.5f,
            safe.y + safe.height * 0.14f,
            width,
            height
        );

        DrawPanel(panelRect);

        RetroGUI.Label(
            new Rect(
                panelRect.x,
                panelRect.y + height * 0.06f,
                width,
                height * 0.16f
            ),
            "COMMENT JOUER",
            titleStyle
        );

        GUIStyle tutorialStyle = new GUIStyle(centerStyle);
        tutorialStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.032f);
        tutorialStyle.alignment = TextAnchor.MiddleCenter;

        string tutorialText =
            "1. MAINTIENS POUR CHARGER\n\n" +
            "2. DÉPLACE TON DOIGT POUR VISER\n\n" +
            "3. RELÂCHE POUR TIRER\n\n" +
            "TOUCHE LE FRUIT, PAS LE PERSONNAGE !";

        RetroGUI.Label(
            new Rect(
                panelRect.x + width * 0.08f,
                panelRect.y + height * 0.24f,
                width * 0.84f,
                height * 0.44f
            ),
            tutorialText,
            tutorialStyle
        );

        DrawButton(GetTutorialButtonRect(),"COMMENCER");
    }

    private void ShowRoundSummary()
    {
        canShoot = false;
        charging = false;
        SetTrajectoryVisible(false);

        roundSummaryVisible = true;
        roundSummaryLevel = level - 1;
        roundSummaryReward = 0;

        save.levelsCompletedV4++;

        heartRestoredAtCheckpoint = false;

        // Récompenses de palier conservées sans étoiles ni boss.
        if (save.levelsCompletedV4 % 4 == 0)
        {
            ChestSystem.AddChest(
                save,
                ChestRarity.Bronze,
                1
            );
        }

        if (save.levelsCompletedV4 % 2 == 0)
        {
            ChestSystem.AddKey(
                save,
                ChestRarity.Bronze,
                1
            );
        }

        chestRewardVisible = false;
        chestCoinReward = 0;

        SaveProgress();
    }

    private Rect GetRoundSummaryContinueRect()
    {
        Rect safe =
            GetSafeScreenRect();

        float width =
            Mathf.Min(
                safe.width * 0.30f,
                520f
            );

        float height =
            safe.height * 0.095f;

        return new Rect(
            safe.x +
            (safe.width - width) * 0.5f,
            safe.y +
            safe.height * 0.825f,
            width,
            height
        );
    }

    private void DrawRetroPauseOverlay()
    {
        // Stub de compatibilité.
        // L'ancien écran Pause n'est plus dessiné.
    }

    private void DrawRetroPausePanel(
        Rect rect)
    {
        // Stub de compatibilité.
        // Le panneau Pause est désormais un Canvas Unity.
    }

    private void DrawRetroPauseButton(
        Rect rect,
        string label,
        Texture2D icon,
        bool destructive,
        bool blue = false)
    {
        // Cette fonction reste utilisée par le résumé de manche.
        // Elle dessine uniquement le bouton demandé, sans restaurer
        // l'ancien menu Pause complet.
        Texture2D background =
            destructive
            ? retroButtonRed
            : retroButtonBlue;

        if (background != null)
        {
            GUI.DrawTexture(
                rect,
                background,
                ScaleMode.StretchToFill
            );
        }
        else
        {
            GUI.Box(
                rect,
                GUIContent.none,
                buttonStyle
            );
        }

        float padding =
            rect.height * 0.14f;

        if (icon != null)
        {
            float iconSize =
                rect.height * 0.58f;

            GUI.DrawTexture(
                new Rect(
                    rect.x + padding,
                    rect.y +
                    (rect.height - iconSize) *
                    0.5f,
                    iconSize,
                    iconSize
                ),
                icon,
                ScaleMode.ScaleToFit
            );
        }

        GUIStyle labelStyle =
            new GUIStyle(
                buttonStyle
            );

        labelStyle.alignment =
            TextAnchor.MiddleCenter;

        labelStyle.fontSize =
            Mathf.Clamp(
                Mathf.RoundToInt(
                    rect.height * 0.28f
                ),
                18,
                34
            );

        labelStyle.fontStyle =
            FontStyle.Bold;

        labelStyle.normal.textColor =
            Color.white;

        Rect labelRect =
            rect;

        if (icon != null)
        {
            labelRect.x +=
                rect.height * 0.36f;

            labelRect.width -=
                rect.height * 0.36f;
        }

        RetroGUI.Label(
            labelRect,
            label,
            labelStyle
        );
    }

    private void DrawRoundSummary()
    {
        DrawRetroPauseOverlay();

        Rect safe =
            GetSafeScreenRect();

        float width =
            Mathf.Min(
                safe.width * 0.90f,
                1380f
            );

        float height =
            safe.height * 0.88f;

        Rect panelRect =
            new Rect(
                safe.x +
                (safe.width - width) * 0.5f,
                safe.y +
                (safe.height - height) * 0.5f,
                width,
                height
            );

        DrawRetroPausePanel(
            panelRect
        );

        Rect titleRect =
            new Rect(
                panelRect.x +
                panelRect.width * 0.17f,
                panelRect.y +
                panelRect.height * 0.025f,
                panelRect.width * 0.66f,
                panelRect.height * 0.14f
            );

        GUI.DrawTexture(
            titleRect,
            retroTitleRibbon != null
                ? retroTitleRibbon
                : panel,
            ScaleMode.StretchToFill
        );

        GUIStyle checkpointTitle =
            new GUIStyle(titleStyle);

        checkpointTitle.fontSize =
            Mathf.RoundToInt(
                Screen.height * 0.060f
            );

        checkpointTitle.normal.textColor =
            new Color(
                1f,
                0.78f,
                0.18f
            );

        RetroGUI.Label(
            titleRect,
            "PALIER  " +
            roundSummaryLevel,
            checkpointTitle
        );

        GUIStyle congratulationsStyle =
            new GUIStyle(centerStyle);

        congratulationsStyle.fontSize =
            Mathf.RoundToInt(
                Screen.height * 0.030f
            );

        congratulationsStyle.normal.textColor =
            Color.white;

        RetroGUI.Label(
            new Rect(
                panelRect.x +
                panelRect.width * 0.12f,
                panelRect.y +
                panelRect.height * 0.165f,
                panelRect.width * 0.76f,
                panelRect.height * 0.09f
            ),
            "FÉLICITATIONS !  TU AS ATTEINT LE PALIER " +
            roundSummaryLevel +
            " !",
            congratulationsStyle
        );

        GUIStyle sectionStyle =
            new GUIStyle(centerStyle);

        sectionStyle.fontSize =
            Mathf.RoundToInt(
                Screen.height * 0.026f
            );

        sectionStyle.normal.textColor =
            new Color(
                1f,
                0.72f,
                0.16f
            );

        RetroGUI.Label(
            new Rect(
                panelRect.x +
                panelRect.width * 0.17f,
                panelRect.y +
                panelRect.height * 0.245f,
                panelRect.width * 0.66f,
                panelRect.height * 0.07f
            ),
            "RÉCOMPENSES DU PALIER",
            sectionStyle
        );

        float cardsY =
            panelRect.y +
            panelRect.height * 0.315f;

        float cardsHeight =
            panelRect.height * 0.365f;

        float cardGap =
            panelRect.width * 0.025f;

        float cardWidth =
            (
                panelRect.width * 0.78f -
                cardGap * 2f
            ) /
            3f;

        float cardsStartX =
            panelRect.x +
            panelRect.width * 0.11f;

        Rect coinsCard =
            new Rect(
                cardsStartX,
                cardsY,
                cardWidth,
                cardsHeight
            );

        Rect livesCard =
            new Rect(
                cardsStartX +
                cardWidth +
                cardGap,
                cardsY,
                cardWidth,
                cardsHeight
            );

        Rect bonusCard =
            new Rect(
                cardsStartX +
                (cardWidth + cardGap) * 2f,
                cardsY,
                cardWidth,
                cardsHeight
            );

        DrawCheckpointRewardCard(
            coinsCard,
            "PIÈCES",
            "●",
            "+" +
            roundSummaryReward,
            new Color(
                1f,
                0.78f,
                0.18f
            ),
            true
        );

        DrawCheckpointRewardCard(
            livesCard,
            "VIES",
            "♥",
            heartRestoredAtCheckpoint
                ? "+1 COEUR"
                : "DÉJÀ AU MAXIMUM",
            heartRestoredAtCheckpoint
                ? new Color(
                    1f,
                    0.25f,
                    0.28f
                )
                : new Color(
                    0.78f,
                    0.78f,
                    0.78f
                ),
            false
        );

        string bonusText =
            chestRewardVisible
            ? "+" +
              chestCoinReward +
              " PIÈCES"
            : "AUCUN BONUS";

        DrawCheckpointRewardCard(
            bonusCard,
            "BONUS",
            "◆",
            bonusText,
            chestRewardVisible
                ? new Color(
                    1f,
                    0.62f,
                    0.18f
                )
                : new Color(
                    0.58f,
                    0.58f,
                    0.58f
                ),
            false
        );

        if (chestRewardVisible &&
            chestSprite != null)
        {
            Rect chestIconRect =
                new Rect(
                    bonusCard.x +
                    bonusCard.width * 0.29f,
                    bonusCard.y +
                    bonusCard.height * 0.24f,
                    bonusCard.width * 0.42f,
                    bonusCard.height * 0.38f
                );

            GUI.DrawTexture(
                chestIconRect,
                chestSprite.texture,
                ScaleMode.ScaleToFit,
                true
            );
        }

        RetroGUI.Label(
            new Rect(
                panelRect.x +
                panelRect.width * 0.17f,
                panelRect.y +
                panelRect.height * 0.700f,
                panelRect.width * 0.66f,
                panelRect.height * 0.065f
            ),
            "PROGRESSION",
            sectionStyle
        );

        Rect progressionRect =
            new Rect(
                panelRect.x +
                panelRect.width * 0.11f,
                panelRect.y +
                panelRect.height * 0.755f,
                panelRect.width * 0.78f,
                panelRect.height * 0.075f
            );

        GUI.DrawTexture(
            progressionRect,
            retroCard != null
                ? retroCard
                : panel,
            ScaleMode.StretchToFill
        );

        Rect fillBackground =
            new Rect(
                progressionRect.x +
                progressionRect.width * 0.26f,
                progressionRect.y +
                progressionRect.height * 0.28f,
                progressionRect.width * 0.58f,
                progressionRect.height * 0.44f
            );

        GUI.color =
            new Color(
                0.04f,
                0.08f,
                0.05f,
                1f
            );

        GUI.DrawTexture(
            fillBackground,
            Texture2D.whiteTexture
        );

        GUI.color =
            new Color(
                0.18f,
                0.62f,
                0.12f,
                1f
            );

        GUI.DrawTexture(
            new Rect(
                fillBackground.x,
                fillBackground.y,
                fillBackground.width,
                fillBackground.height
            ),
            Texture2D.whiteTexture
        );

        GUI.color =
            Color.white;

        GUIStyle progressStyle =
            new GUIStyle(centerStyle);

        progressStyle.fontSize =
            Mathf.RoundToInt(
                Screen.height * 0.020f
            );

        progressStyle.normal.textColor =
            Color.white;

        RetroGUI.Label(
            new Rect(
                progressionRect.x +
                progressionRect.width * 0.025f,
                progressionRect.y,
                progressionRect.width * 0.23f,
                progressionRect.height
            ),
            "PALIER " +
            roundSummaryLevel +
            " TERMINÉ",
            progressStyle
        );

        RetroGUI.Label(
            fillBackground,
            roundSummaryLevel +
            " / " +
            roundSummaryLevel,
            progressStyle
        );

        DrawRetroPauseButton(
            GetRoundSummaryContinueRect(),
            "CONTINUER",
            pauseIconResume,
            false,
            true
        );
    }

    private void DrawCheckpointRewardCard(
        Rect cardRect,
        string title,
        string icon,
        string value,
        Color accentColor,
        bool largeIcon)
    {
        GUI.DrawTexture(
            cardRect,
            retroCard != null
                ? retroCard
                : panel,
            ScaleMode.StretchToFill
        );

        GUIStyle cardTitle =
            new GUIStyle(centerStyle);

        cardTitle.fontSize =
            Mathf.RoundToInt(
                Screen.height * 0.025f
            );

        cardTitle.normal.textColor =
            Color.white;

        RetroGUI.Label(
            new Rect(
                cardRect.x,
                cardRect.y +
                cardRect.height * 0.045f,
                cardRect.width,
                cardRect.height * 0.15f
            ),
            title,
            cardTitle
        );

        GUIStyle iconStyle =
            new GUIStyle(centerStyle);

        iconStyle.fontSize =
            Mathf.RoundToInt(
                Screen.height *
                (
                    largeIcon
                    ? 0.080f
                    : 0.070f
                )
            );

        iconStyle.normal.textColor =
            accentColor;

        RetroGUI.Label(
            new Rect(
                cardRect.x,
                cardRect.y +
                cardRect.height * 0.20f,
                cardRect.width,
                cardRect.height * 0.42f
            ),
            icon,
            iconStyle
        );

        GUIStyle valueStyle =
            new GUIStyle(centerStyle);

        valueStyle.fontSize =
            Mathf.RoundToInt(
                Screen.height * 0.027f
            );

        valueStyle.normal.textColor =
            accentColor;

        RetroGUI.Label(
            new Rect(
                cardRect.x +
                cardRect.width * 0.08f,
                cardRect.y +
                cardRect.height * 0.68f,
                cardRect.width * 0.84f,
                cardRect.height * 0.22f
            ),
            value,
            valueStyle
        );
    }

    private void SetRetroTextureFilter(Texture2D texture)
    {
        if (texture == null)
            return;

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 0;
    }

    private void DrawPanel(Rect rect)
    {
        Texture2D texture =
            hudPanel != null && rect.height < Screen.height * 0.16f
            ? hudPanel
            : panel;

        GUI.DrawTexture(rect,texture,ScaleMode.StretchToFill);
    }

    private void DrawButton(Rect rect,string label)
    {
        GUI.DrawTexture(rect,button,ScaleMode.StretchToFill);
        RetroGUI.Label(rect,label,buttonStyle);
    }

    private void EnsureStyles()
    {
        if (hudStyle != null)
            return;

        RetroGUI.EnsureInitialized();

        hudStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.034f
                ),
                TextAnchor.MiddleLeft,
                Color.white
            );

        centerStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.032f
                ),
                TextAnchor.MiddleCenter,
                Color.white
            );

        titleStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.066f
                ),
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.76f,
                    0.18f
                )
            );

        buttonStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.035f
                ),
                TextAnchor.MiddleCenter,
                new Color(
                    0.96f,
                    0.95f,
                    0.85f
                )
            );

        notificationStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.048f
                ),
                TextAnchor.MiddleCenter,
                Color.white
            );
    }

    private Vector2 PointerPosition()
    {
        if (Input.touchCount > 0)
        {
            return Input.GetTouch(0).position;
        }

        return Input.mousePosition;
    }

    private bool PointerDownThisFrame()
    {
        return
            Input.GetMouseButtonDown(0) ||
            (
                Input.touchCount > 0 &&
                Input.GetTouch(0).phase ==
                TouchPhase.Began
            );
    }

    private bool PointerHeld()
    {
        if (Input.touchCount > 0)
        {
            TouchPhase phase =
                Input.GetTouch(0).phase;

            return
                phase == TouchPhase.Began ||
                phase == TouchPhase.Moved ||
                phase == TouchPhase.Stationary;
        }

        return Input.GetMouseButton(0);
    }

    private bool PointerUpThisFrame()
    {
        return Input.GetMouseButtonUp(0) ||
               (Input.touchCount > 0 &&
               (Input.GetTouch(0).phase == TouchPhase.Ended ||
                Input.GetTouch(0).phase == TouchPhase.Canceled));
    }

    private GameObject CreateSprite(
        string name,
        Sprite sprite,
        Transform parent,
        Vector3 localPosition,
        Vector3 scale,
        int sortingOrder)
    {
        GameObject gameObject = new GameObject(name);
        gameObject.transform.SetParent(parent);
        gameObject.transform.localPosition = localPosition;
        gameObject.transform.localRotation = Quaternion.identity;
        gameObject.transform.localScale = scale;

        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;

        return gameObject;
    }

    private Sprite CreateSolidSprite(
        int width,
        int height,
        Color color,
        float pixelsPerUnit)
    {
        Texture2D texture =
            new Texture2D(width,height,TextureFormat.RGBA32,false);

        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;

        texture.SetPixels(pixels);
        texture.Apply();
        texture.filterMode = FilterMode.Point;

        return Sprite.Create(
            texture,
            new Rect(0,0,width,height),
            new Vector2(.5f,.5f),
            pixelsPerUnit
        );
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D texture = new Texture2D(1,1);
        texture.SetPixel(0,0,color);
        texture.Apply();
        return texture;
    }
    private void OnDisable()
    {
        if (Instance != this)
            return;

        CommitPlayTimeAndSave();

        charging = false;
        charge01 = 0f;
        pointerWasDown = false;
        Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            CleanupGeneratedScene();
            Instance = null;
        }

        Time.timeScale = 1f;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        applicationHasFocus = hasFocus;
        if (!hasFocus)
            CommitPlayTimeAndSave();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            CommitPlayTimeAndSave();
    }

    private void OnApplicationQuit()
    {
        CommitPlayTimeAndSave();
    }

    private void CommitPlayTime()
    {
        if (save == null || uncommittedPlayTimeSeconds <= 0d)
            return;

        save.totalPlayTimeSeconds += uncommittedPlayTimeSeconds;
        uncommittedPlayTimeSeconds = 0d;
        save.SanitizeForV4();
    }

    private void CommitPlayTimeAndSave()
    {
        if (uncommittedPlayTimeSeconds <= 0d)
            return;

        CommitPlayTime();
        CommitSharedSave();
    }

}

public sealed class GoldTargetSparkleFX : MonoBehaviour
{
    private const int SparkleCount = 6;
    private static readonly Color GoldColor =
        new Color(1f,0.78f,0.18f,1f);

    private readonly List<SpriteRenderer> sparkles = new();
    private bool isGoldTarget;

    public bool IsActiveForGoldTarget => isGoldTarget;
    public int ActiveSparkleCount => isGoldTarget ? sparkles.Count : 0;

    public void Initialize(Sprite sparkleSprite, int sortingOrder)
    {
        if (sparkles.Count > 0 || sparkleSprite == null)
            return;

        for (int index = 0; index < SparkleCount; index++)
        {
            GameObject sparkle = new GameObject(
                "GoldSparkle_" + index);
            sparkle.transform.SetParent(transform,false);

            SpriteRenderer renderer =
                sparkle.AddComponent<SpriteRenderer>();
            renderer.sprite = sparkleSprite;
            renderer.color = GoldColor;
            renderer.sortingOrder = sortingOrder;
            sparkles.Add(renderer);
        }

        ApplyVisibility();
    }

    public void SetGoldTarget(bool active)
    {
        isGoldTarget = active;
        ApplyVisibility();
        if (active)
            UpdateSparkles();
    }

    private void Update()
    {
        if (isGoldTarget)
            UpdateSparkles();
    }

    private void UpdateSparkles()
    {
        float time = Time.time;
        int count = sparkles.Count;

        for (int index = 0; index < count; index++)
        {
            SpriteRenderer renderer = sparkles[index];
            if (renderer == null)
                continue;

            float phase =
                time * 1.35f +
                index * (Mathf.PI * 2f / SparkleCount);
            float radius =
                0.88f +
                Mathf.Sin(time * 2.1f + index * 1.7f) * 0.10f;
            renderer.transform.localPosition =
                new Vector3(
                    Mathf.Cos(phase) * radius,
                    Mathf.Sin(phase) * radius,
                    -0.01f);
            renderer.transform.localRotation =
                Quaternion.Euler(0f,0f,-phase * Mathf.Rad2Deg);

            float pulse =
                0.18f +
                Mathf.Max(0f,Mathf.Sin(time * 4.2f + index * 1.3f)) *
                0.12f;
            renderer.transform.localScale = Vector3.one * pulse;

            Color color = GoldColor;
            color.a =
                0.42f +
                Mathf.Max(0f,Mathf.Sin(time * 4.2f + index * 1.3f)) *
                0.48f;
            renderer.color = color;
        }
    }

    private void ApplyVisibility()
    {
        for (int index = 0; index < sparkles.Count; index++)
        {
            if (sparkles[index] != null)
                sparkles[index].gameObject.SetActive(isGoldTarget);
        }
    }
}
