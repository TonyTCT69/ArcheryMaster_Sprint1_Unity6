using UnityEngine;

[DefaultExecutionOrder(-5100)]
public sealed class MainMenuController : MonoBehaviour
{
    public static MainMenuController Instance { get; private set; }

    private MainMenuView view;
    private MainMenuAnimator animator;
    private MainMenuQuitDialog quitDialog;
    private MainMenuProfileController profileMenu;
    private StatisticsMenuController statisticsMenu;
    private MainMenuNavigationEnhancer navigationEnhancer;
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

        view.Build(
            HandlePlay,
            HandleProfile,
            HandleSettings,
            HandleQuitButton,
            HandleOpenRewards
        );

        animator.Initialize(view);

        quitDialog =
            gameObject.AddComponent<
                MainMenuQuitDialog
            >();

        quitDialog.Initialize(
            view,
            HandleConfirmedQuit
        );

        profileMenu =
            gameObject.AddComponent<
                MainMenuProfileController
            >();

        profileMenu.Initialize(
            view,
            HandleOpenCollection,
            HandleSettings
        );

        statisticsMenu =
            gameObject.AddComponent<StatisticsMenuController>();

        statisticsMenu.Initialize(view);

        navigationEnhancer =
            gameObject.AddComponent<MainMenuNavigationEnhancer>();

        navigationEnhancer.Initialize(
            view,
            HandleStatistics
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

    private void HandleQuitButton()
    {
        if (transitionRunning ||
            Time.unscaledTime <
            inputBlockedUntil ||
            (
                quitDialog != null &&
                quitDialog.IsOpen
            ) ||
            (
                profileMenu != null &&
                profileMenu.IsOpen
            ) ||
            (
                statisticsMenu != null &&
                statisticsMenu.IsOpen
            ))
        {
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

    private void HandleProfile()
    {
        if (transitionRunning ||
            Time.unscaledTime <
            inputBlockedUntil ||
            (
                quitDialog != null &&
                quitDialog.IsOpen
            ) ||
            (
                profileMenu != null &&
                profileMenu.IsOpen
            ) ||
            (
                statisticsMenu != null &&
                statisticsMenu.IsOpen
            ))
        {
            return;
        }

        PlayClick();

        if (profileMenu != null)
        {
            profileMenu.Open();

            inputBlockedUntil =
                Time.unscaledTime + 0.20f;
        }
    }

    private void HandleOpenCollection()
    {
        if (transitionRunning)
            return;

        PlayClick();

        StartCoroutine(
            animator.ExitRoutine(
                view,
                () =>
                {
                    if (CollectionMenuController.Instance != null)
                    {
                        CollectionMenuController.Instance.Open();
                    }

                    transitionRunning = false;
                }
            )
        );

        transitionRunning = true;
    }

    private void HandleOpenRewards()
    {
        if (transitionRunning ||
            Time.unscaledTime <
            inputBlockedUntil ||
            (
                quitDialog != null &&
                quitDialog.IsOpen
            ) ||
            (
                profileMenu != null &&
                profileMenu.IsOpen
            ) ||
            (
                statisticsMenu != null &&
                statisticsMenu.IsOpen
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
                    if (CollectionMenuController.Instance != null)
                    {
                        CollectionMenuController.Instance.Open();
                    }

                    transitionRunning = false;
                }
            )
        );

        transitionRunning = true;
    }

    private void HandleBackButton(
        bool menuVisible)
    {
        if (!menuVisible ||
            transitionRunning ||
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

        // The character overlay has its own explicit RETOUR control. Android's
        // system Back key must not close it or open another dialog above it.
        if (profileMenu != null &&
            profileMenu.IsOpen)
        {
            return;
        }

        if (statisticsMenu != null &&
            statisticsMenu.IsOpen)
        {
            statisticsMenu.Close();
            inputBlockedUntil =
                Time.unscaledTime + 0.20f;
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

    private void HandleStatistics()
    {
        if (transitionRunning ||
            Time.unscaledTime < inputBlockedUntil ||
            (quitDialog != null && quitDialog.IsOpen) ||
            (profileMenu != null && profileMenu.IsOpen) ||
            (statisticsMenu != null && statisticsMenu.IsOpen))
        {
            return;
        }

        PlayClick();
        statisticsMenu?.Open();
        inputBlockedUntil = Time.unscaledTime + 0.20f;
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

    private void HandlePlay()
    {
        if (transitionRunning ||
            Time.unscaledTime <
            inputBlockedUntil ||
            (
                quitDialog != null &&
                quitDialog.IsOpen
            ) ||
            (
                profileMenu != null &&
                profileMenu.IsOpen
            ) ||
            (
                statisticsMenu != null &&
                statisticsMenu.IsOpen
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
            ) ||
            (
                profileMenu != null &&
                profileMenu.IsOpen
            ) ||
            (
                statisticsMenu != null &&
                statisticsMenu.IsOpen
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
        if (AudioController.Instance != null)
            AudioController.Instance.PlayClick();
        else if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClick();
    }
}
