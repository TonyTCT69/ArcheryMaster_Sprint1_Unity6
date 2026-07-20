using UnityEngine;

[DefaultExecutionOrder(-4150)]
public sealed class V5RuntimeBridge : MonoBehaviour
{
    public static V5RuntimeBridge Instance
    {
        get;
        private set;
    }

    private bool bound;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "V5RuntimeBridge"
            );

        root.AddComponent<
            V5RuntimeBridge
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

    private void Update()
    {
        TryBind();
    }

    private void TryBind()
    {
        if (ProgressionManager.Instance == null)
            return;

        ProgressionManager.Instance.RunStarted +=
            HandleRunStarted;

        ProgressionManager.Instance.RunEnded +=
            HandleRunEnded;

        ProgressionManager.Instance.LevelChanged +=
            HandleLevelChanged;

        ProgressionManager.Instance.LivesChanged +=
            HandleLivesChanged;

        bound = true;

        // Catch an already completed run once, then rely exclusively on the
        // progression events instead of polling for the lifetime of the app.
        SyncGameOver();
        enabled = false;
    }

    private void HandleRunStarted()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.ShowHUD();

        if (AudioController.Instance != null)
        {
            AudioController.Instance.PlayForestMusic();
            AudioController.Instance.PlayForestAmbience();
        }
    }

    private void HandleRunEnded()
    {
        if (UIManager.Instance != null)
            UIManager.Instance.ShowGameOver();
    }

    private void HandleLevelChanged(
        int level)
    {
        if (DifficultyManager.Instance != null)
            DifficultyManager.Instance.SetLevel(level);

        if (WindManager.Instance != null)
            WindManager.Instance.GenerateForLevel(level);
    }

    private void HandleLivesChanged(
        int lives)
    {
        if (lives > 0)
            return;

        if (GameSessionController.Instance != null &&
            GameSessionController.Instance.IsRunning)
        {
            GameSessionController.Instance.EndSession();
        }
    }

    private void SyncGameOver()
    {
        if (ProgressionManager.Instance == null ||
            !ProgressionManager.Instance.IsGameOver)
        {
            return;
        }

        if (UIManager.Instance != null &&
            !UIManager.Instance.Is(
                UIManager.Screen.GameOver
            ))
        {
            UIManager.Instance.ShowGameOver();
        }
    }

    private void OnDestroy()
    {
        if (!bound ||
            ProgressionManager.Instance == null)
        {
            return;
        }

        ProgressionManager.Instance.RunStarted -=
            HandleRunStarted;

        ProgressionManager.Instance.RunEnded -=
            HandleRunEnded;

        ProgressionManager.Instance.LevelChanged -=
            HandleLevelChanged;

        ProgressionManager.Instance.LivesChanged -=
            HandleLivesChanged;
    }
}
