using System;
using UnityEngine;

[DefaultExecutionOrder(-4350)]
public sealed class LevelController : MonoBehaviour
{
    public static LevelController Instance
    {
        get;
        private set;
    }

    public event Action<int> LevelStarted;
    public event Action<int> LevelCompleted;

    public bool IsLevelActive
    {
        get;
        private set;
    }

    public float TargetBaseY
    {
        get;
        private set;
    }

    public string WeatherLabel
    {
        get;
        private set;
    } = "CLAIR";

    private Transform victimRoot;
    private float levelStartedAt;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "LevelController"
            );

        root.AddComponent<
            LevelController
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
        if (!IsLevelActive ||
            victimRoot == null)
        {
            return;
        }

        if (VictimController.Instance != null)
        {
            VictimController.Instance.ApplyMovement(
                TargetBaseY,
                Time.time
            );
        }
    }

    public void Initialize(
        Transform victim)
    {
        victimRoot = victim;
        initialized = victimRoot != null;

        if (initialized)
            TargetBaseY = victimRoot.position.y;
    }

    public void BeginFirstLevel()
    {
        if (!initialized &&
            VictimController.Instance != null)
        {
            victimRoot =
                VictimController.Instance.Root;

            initialized =
                victimRoot != null;

            if (initialized)
                TargetBaseY = victimRoot.position.y;
        }

        StartCurrentLevel();
    }

    public void StartCurrentLevel()
    {
        if (ProgressionManager.Instance == null)
            return;

        int level =
            ProgressionManager.Instance.Level;

        if (DifficultyManager.Instance != null)
            DifficultyManager.Instance.SetLevel(level);

        if (WindManager.Instance != null)
            WindManager.Instance.GenerateForLevel(level);

        if (FruitController.Instance != null)
        {
            FruitController.Instance.RefreshForCurrentDifficulty();
            FruitController.Instance.SpawnRandomUnlockedFruit();
        }

        if (BowController.Instance != null)
            BowController.Instance.SetCanShoot(true);

        WeatherLabel =
            WindManager.Instance != null
            ? WindManager.Instance.GetIntensityLabel()
            : "CLAIR";

        if (HUDController.Instance != null &&
            WindManager.Instance != null)
        {
            HUDController.Instance.SetWind(
                WindManager.Instance.Strength,
                WeatherLabel
            );
        }

        levelStartedAt = Time.time;
        IsLevelActive = true;

        LevelStarted?.Invoke(level);
    }

    public void CompleteCurrentLevel()
    {
        if (!IsLevelActive ||
            ProgressionManager.Instance == null)
        {
            return;
        }

        int completedLevel =
            ProgressionManager.Instance.Level;

        IsLevelActive = false;

        if (BowController.Instance != null)
            BowController.Instance.SetCanShoot(false);

        ProgressionManager.Instance.CompleteLevel();

        // Tous les 10 niveaux terminés, un coeur est ajouté
        // automatiquement si le combo actuel est au moins de 5.
        // Aucun menu de palier n'est affiché.
        ProgressionManager.Instance
            .TryGrantAutomaticMilestoneHeart(
                completedLevel,
                5
            );

        LevelCompleted?.Invoke(
            completedLevel
        );

        StartCurrentLevel();
    }

    public void FailCurrentLevel()
    {
        IsLevelActive = false;

        if (BowController.Instance != null)
            BowController.Instance.SetCanShoot(false);

        if (ProgressionManager.Instance != null &&
            ProgressionManager.Instance.Lives <= 0)
        {
            if (GameSessionController.Instance != null)
                GameSessionController.Instance.EndSession();

            return;
        }

        StartCurrentLevel();
    }

    public float GetElapsedTime()
    {
        return Mathf.Max(
            0f,
            Time.time - levelStartedAt
        );
    }
}
