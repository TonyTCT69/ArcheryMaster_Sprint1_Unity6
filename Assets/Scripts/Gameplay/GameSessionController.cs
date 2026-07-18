using System;
using UnityEngine;

[DefaultExecutionOrder(-4400)]
public sealed class GameSessionController : MonoBehaviour
{
    public static GameSessionController Instance
    {
        get;
        private set;
    }

    public event Action SessionStarted;
    public event Action SessionPaused;
    public event Action SessionResumed;
    public event Action SessionEnded;

    public bool IsRunning
    {
        get;
        private set;
    }

    public bool IsPaused
    {
        get;
        private set;
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "GameSessionController"
            );

        root.AddComponent<
            GameSessionController
        >();

        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void StartSession()
    {
        Time.timeScale = 1f;

        IsRunning = true;
        IsPaused = false;

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.BeginRun();

        if (DifficultyManager.Instance != null)
            DifficultyManager.Instance.RefreshFromProgression();

        if (LevelController.Instance != null)
            LevelController.Instance.BeginFirstLevel();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowHUD();

        SessionStarted?.Invoke();
    }

    public void PauseSession()
    {
        if (!IsRunning ||
            IsPaused)
        {
            return;
        }

        IsPaused = true;
        Time.timeScale = 0f;

        if (GameManager.Instance != null)
            GameManager.Instance.Pause();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowPause();

        SessionPaused?.Invoke();
    }

    public void ResumeSession()
    {
        if (!IsRunning ||
            !IsPaused)
        {
            return;
        }

        IsPaused = false;
        Time.timeScale = 1f;

        if (GameManager.Instance != null)
            GameManager.Instance.Resume();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowHUD();

        SessionResumed?.Invoke();
    }

    public void EndSession()
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        IsPaused = false;

        Time.timeScale = 1f;

        if (BowController.Instance != null)
            BowController.Instance.SetCanShoot(false);

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.EndRun();

        if (GameManager.Instance != null)
            GameManager.Instance.GameOver();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowGameOver();

        SessionEnded?.Invoke();
    }

    public void RestartSession()
    {
        Time.timeScale = 1f;

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.CancelRunWithoutReward();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartRun();
            return;
        }

        StartSession();
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;

        IsRunning = false;
        IsPaused = false;

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.CancelRunWithoutReward();

        if (GameManager.Instance != null)
            GameManager.Instance.ReturnToMenu();
    }
}
