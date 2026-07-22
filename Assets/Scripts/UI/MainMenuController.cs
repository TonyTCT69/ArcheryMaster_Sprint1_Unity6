using UnityEngine;

[DefaultExecutionOrder(-5100)]
public sealed class MainMenuController : MonoBehaviour
{
    public static MainMenuController Instance { get; private set; }

    private MainMenuView view;
    private MainMenuAnimator animator;
    private MainMenuQuitDialog quitDialog;
    private MainMenuCenterNavigation centerNavigation;
    private StatisticsMenuController statisticsMenu;
    private LeaderboardPanelController leaderboardPanel;
    private AchievementMenuController achievementMenu;
    private bool transitionRunning;
    private float inputBlockedUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject host = new GameObject("MainMenuController");
        host.AddComponent<MainMenuController>();
        DontDestroyOnLoad(host);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        view = gameObject.AddComponent<MainMenuView>();
        animator = gameObject.AddComponent<MainMenuAnimator>();

        view.Build();

        MainMenuProfileController profile =
            gameObject.AddComponent<MainMenuProfileController>();
        profile.Initialize(view);

        animator.Initialize(view);

        quitDialog =
            gameObject.AddComponent<
                MainMenuQuitDialog
            >();

        quitDialog.Initialize(
            view,
            HandleConfirmedQuit
        );

        centerNavigation =
            gameObject.AddComponent<MainMenuCenterNavigation>();

        centerNavigation.Initialize(
            view,
            HandlePlay,
            HandleCharacters,
            HandleLeaderboard,
            HandleSettings,
            HandleQuit
        );

        statisticsMenu =
            gameObject.AddComponent<StatisticsMenuController>();
        statisticsMenu.Initialize(view);
        leaderboardPanel = gameObject.AddComponent<LeaderboardPanelController>();
        leaderboardPanel.Initialize(view);

        achievementMenu = gameObject.AddComponent<AchievementMenuController>();
        achievementMenu.Initialize(view);
        MainMenuAchievementShortcut achievementShortcut = gameObject.AddComponent<MainMenuAchievementShortcut>();
        achievementShortcut.Initialize(view, achievementMenu.Open);

        MainMenuStatisticsShortcut statisticsShortcut =
            gameObject.AddComponent<MainMenuStatisticsShortcut>();
        statisticsShortcut.Initialize(
            view,
            HandleOpenStatistics
        );
    }

    private void Update()
    {
        if (view == null)
            return;

        bool visible =
            UIManager.Instance == null ||
            UIManager.Instance.Is(UIManager.Screen.MainMenu);

        view.SetVisible(visible);

        if (visible &&
            view.HasJustBecomeVisible)
        {
            inputBlockedUntil =
                Time.unscaledTime + 0.28f;

            view.ClearSelectedButton();

            if (animator != null)
                animator.ForceVisible();
        }

        // Tick doit continuer même lorsque le menu est masqué.
        // Cela permet à MainMenuAnimator de réinitialiser son état
        // avant le prochain retour au menu principal.
        animator.Tick();

        HandleBackButton(
            visible
        );
    }

    public void ForceShow()
    {
        transitionRunning = false;
        inputBlockedUntil =
            Time.unscaledTime + 0.20f;

        if (UIManager.Instance != null)
            UIManager.Instance.ResetToMainMenu();

        if (view != null)
        {
            view.SetVisible(
                true
            );

            view.ShowLoading(
                false
            );

            view.ClearSelectedButton();
        }

        if (animator != null)
            animator.ForceVisible();
    }

    private void HandleCharacters()
    {
        if (transitionRunning ||
            Time.unscaledTime < inputBlockedUntil ||
            (quitDialog != null && quitDialog.IsOpen))
        {
            return;
        }

        PlayClick();

        StartCoroutine(
            animator.ExitRoutine(
                view,
                () =>
                {
                    if (CharacterEquipmentMenuController.Instance != null)
                        CharacterEquipmentMenuController.Instance.Open();

                    transitionRunning = false;
                }
            )
        );

        transitionRunning = true;
    }

    private void HandleOpenStatistics()
    {
        if (transitionRunning ||
            Time.unscaledTime < inputBlockedUntil ||
            (quitDialog != null && quitDialog.IsOpen) ||
            (statisticsMenu != null && statisticsMenu.IsOpen))
        {
            return;
        }

        PlayClick();

        if (statisticsMenu != null)
            statisticsMenu.Open();
    }

    private void HandleLeaderboard()
    {
        if (transitionRunning || Time.unscaledTime < inputBlockedUntil ||
            (quitDialog != null && quitDialog.IsOpen) ||
            (leaderboardPanel != null && leaderboardPanel.IsOpen)) return;
        PlayClick();
        leaderboardPanel?.Open();
    }

    private void HandleBackButton(
        bool menuVisible)
    {
        if (!menuVisible ||
            transitionRunning ||
            (statisticsMenu != null && statisticsMenu.IsOpen) ||
            Time.unscaledTime <
            inputBlockedUntil)
        {
            return;
        }

        if (!Input.GetKeyDown(
                KeyCode.Escape))
        {
            return;
        }

        if (quitDialog != null &&
            quitDialog.IsOpen)
        {
            quitDialog.Close();
            inputBlockedUntil =
                Time.unscaledTime + 0.20f;
            return;
        }

        PlayClick();

        if (quitDialog != null)
        {
            quitDialog.Open();
            inputBlockedUntil =
                Time.unscaledTime + 0.20f;
        }
    }

    private void HandleConfirmedQuit()
    {
        PlayClick();

#if UNITY_EDITOR
        Debug.Log(
            "Quitter l'application demandé."
        );
#else
        Application.Quit();
#endif
    }

    private void HandleQuit()
    {
        if (transitionRunning ||
            Time.unscaledTime < inputBlockedUntil ||
            (quitDialog != null && quitDialog.IsOpen))
        {
            return;
        }

        PlayClick();

        if (quitDialog != null)
        {
            quitDialog.Open();
            inputBlockedUntil = Time.unscaledTime + 0.20f;
        }
    }

    private void HandlePlay()
    {
        if (transitionRunning ||
            Time.unscaledTime <
            inputBlockedUntil ||
            (
                quitDialog != null &&
                quitDialog.IsOpen
            ))
        {
            return;
        }

        PlayClick();
        StartCoroutine(
            animator.ExitRoutine(
                view,
                () =>
                {
                    if (GameManager.Instance != null)
                        GameManager.Instance.StartGame();

                    transitionRunning = false;
                }
            )
        );

        transitionRunning = true;
    }

    private void HandleSettings()
    {
        if (transitionRunning ||
            Time.unscaledTime <
            inputBlockedUntil ||
            (
                quitDialog != null &&
                quitDialog.IsOpen
            ))
        {
            return;
        }

        PlayClick();
        StartCoroutine(
            animator.ExitRoutine(
                view,
                () =>
                {
                    if (SettingsMenuController.Instance != null)
                        SettingsMenuController.Instance.Open();
                    else if (UIManager.Instance != null)
                        UIManager.Instance.ShowSettings();

                    transitionRunning = false;
                }
            )
        );

        transitionRunning = true;
    }

    private static void PlayClick()
    {
        UIInteractionAudio.PlayClickOnce();
    }
}
