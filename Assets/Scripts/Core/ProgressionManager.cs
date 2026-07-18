using System;
using UnityEngine;

[DefaultExecutionOrder(-9300)]
public sealed class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance
    {
        get;
        private set;
    }

    public event Action ProgressionChanged;
    public event Action RunStarted;
    public event Action RunEnded;
    public event Action<int> LevelChanged;
    public event Action<int> LivesChanged;
    public event Action<int> ScoreChanged;
    public event Action<int> ComboChanged;

    public const int MaximumLives = 3;

    public int Score
    {
        get;
        private set;
    }

    public int Level
    {
        get;
        private set;
    } = 1;

    public int Combo
    {
        get;
        private set;
    }

    public int BestComboThisRun
    {
        get;
        private set;
    }

    public int Lives
    {
        get;
        private set;
    } = MaximumLives;

    public int FinalRunCoins
    {
        get;
        private set;
    }

    public bool IsRunActive
    {
        get;
        private set;
    }

    public bool IsGameOver =>
        IsRunActive &&
        Lives <= 0;

    public bool IsNewScoreRecord
    {
        get;
        private set;
    }

    public bool IsNewLevelRecord
    {
        get;
        private set;
    }

    private SaveData save;
    private bool initialized;
    private bool finalRewardGranted;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "ProgressionManager"
            );

        root.AddComponent<
            ProgressionManager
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

        Initialize();
    }

    public void Initialize()
    {
        if (initialized)
            return;

        initialized = true;
        ReloadSave();
        ResetRuntimeValues();
    }

    public void ReloadSave()
    {
        save =
            GameManager.Instance != null &&
            GameManager.Instance.Save != null
            ? GameManager.Instance.Save
            : SaveSystem.Load();

        if (save == null)
            save = new SaveData();

        save.SanitizeForV4();
    }

    public void BeginRun()
    {
        Initialize();
        ReloadSave();
        ResetRuntimeValues();

        IsRunActive = true;

        save.totalGames++;

        SaveCurrentData();

        RunStarted?.Invoke();
        NotifyAll();
    }

    public int RegisterFruitHit(
        bool perfect)
    {
        if (!IsRunActive ||
            Lives <= 0)
        {
            return 0;
        }

        save.totalHits++;

        if (perfect)
            save.perfectHits++;

        Combo++;

        BestComboThisRun =
            Mathf.Max(
                BestComboThisRun,
                Combo
            );

        save.bestCombo =
            Mathf.Max(
                save.bestCombo,
                Combo
            );

        float multiplier =
            GetComboMultiplier(
                Combo
            );

        int basePoints = 100;
        int perfectBonus =
            perfect
            ? 50
            : 0;

        int earned =
            Mathf.RoundToInt(
                (
                    basePoints +
                    perfectBonus
                ) *
                multiplier
            );

        AddScoreInternal(
            earned
        );

        ComboChanged?.Invoke(
            Combo
        );

        SaveCurrentData();
        RefreshRewards();
        ProgressionChanged?.Invoke();

        return earned;
    }

    public void RegisterMiss()
    {
        if (!IsRunActive ||
            Lives <= 0)
        {
            return;
        }

        Combo = 0;
        Lives =
            Mathf.Max(
                0,
                Lives - 1
            );

        ComboChanged?.Invoke(
            Combo
        );

        LivesChanged?.Invoke(
            Lives
        );

        if (Lives <= 0)
            EndRun();

        ProgressionChanged?.Invoke();
    }

    public void CompleteLevel()
    {
        if (!IsRunActive ||
            Lives <= 0)
        {
            return;
        }

        AddScoreInternal(
            250
        );

        Level++;

        LevelChanged?.Invoke(
            Level
        );

        SaveCurrentData();
        RefreshRewards();
        ProgressionChanged?.Invoke();
    }

    public bool TryRestoreHeart()
    {
        if (!IsRunActive ||
            Lives <= 0 ||
            Lives >= MaximumLives)
        {
            return false;
        }

        Lives++;

        LivesChanged?.Invoke(
            Lives
        );

        ProgressionChanged?.Invoke();
        return true;
    }

    public bool TryGrantAutomaticMilestoneHeart(
        int completedLevel,
        int requiredCombo = 5)
    {
        if (!IsRunActive ||
            Lives <= 0 ||
            Lives >= MaximumLives)
        {
            return false;
        }

        if (completedLevel <= 0 ||
            completedLevel % 10 != 0)
        {
            return false;
        }

        if (Combo < Mathf.Max(
                1,
                requiredCombo))
        {
            return false;
        }

        Lives++;

        LivesChanged?.Invoke(
            Lives
        );

        ProgressionChanged?.Invoke();

        return true;
    }

    // Conservée uniquement pour compatibilité avec d'anciens appels.
    // La V5 n'affiche plus de menu de palier.
    public bool ShouldOfferCheckpointHeart()
    {
        return false;
    }

    public void EndRun()
    {
        if (!IsRunActive)
            return;

        GrantFinalRunReward();

        IsRunActive = false;

        save.bestScore =
            Mathf.Max(
                save.bestScore,
                Score
            );

        save.highestLevel =
            Mathf.Max(
                save.highestLevel,
                Level
            );

        SaveCurrentData();
        RefreshRewards();

        RunEnded?.Invoke();
        ProgressionChanged?.Invoke();
    }

    public void CancelRunWithoutReward()
    {
        IsRunActive = false;
        ResetRuntimeValues();
        ProgressionChanged?.Invoke();
    }

    public float GetComboMultiplier()
    {
        return
            GetComboMultiplier(
                Combo
            );
    }

    public static float GetComboMultiplier(
        int combo)
    {
        if (combo >= 11)
            return 2.5f;

        if (combo >= 8)
            return 2.0f;

        if (combo >= 5)
            return 1.5f;

        if (combo >= 3)
            return 1.2f;

        return 1.0f;
    }

    public float GetDifficulty01()
    {
        return Mathf.Clamp01(
            (Level - 1) /
            49f
        );
    }

    public float GetTargetSpeed()
    {
        return Mathf.Lerp(
            0.90f,
            3.10f,
            GetDifficulty01()
        );
    }

    public float GetTargetAmplitude()
    {
        if (Level < 3)
            return 0f;

        return Mathf.Lerp(
            0.18f,
            1.10f,
            GetDifficulty01()
        );
    }

    public float GetMaximumWind()
    {
        if (Level < 3)
            return 0f;

        return Mathf.Lerp(
            0f,
            7.2f,
            GetDifficulty01()
        );
    }

    public float GetFruitScaleFactor()
    {
        return Mathf.Lerp(
            1f,
            0.82f,
            GetDifficulty01()
        );
    }

    public int GetCoinsForDistance(
        int levelReached)
    {
        levelReached =
            Mathf.Max(
                1,
                levelReached
            );

        if (levelReached >= 100)
            return 200;

        if (levelReached >= 75)
            return 140;

        if (levelReached >= 50)
            return 90;

        if (levelReached >= 30)
            return 50;

        if (levelReached >= 20)
            return 30;

        if (levelReached >= 10)
            return 12;

        return levelReached;
    }

    public string GetComboRank()
    {
        if (Combo >= 11)
            return "LÉGENDAIRE";

        if (Combo >= 8)
            return "INCROYABLE";

        if (Combo >= 5)
            return "EXCELLENT";

        if (Combo >= 3)
            return "SUPER";

        return "BON TIR";
    }

    private void AddScoreInternal(
        int amount)
    {
        if (amount <= 0)
            return;

        Score += amount;

        ScoreChanged?.Invoke(
            Score
        );
    }

    private void GrantFinalRunReward()
    {
        if (finalRewardGranted)
            return;

        finalRewardGranted = true;

        IsNewScoreRecord =
            Score >
            save.bestScore;

        IsNewLevelRecord =
            Level >
            save.highestLevel;

        FinalRunCoins =
            GetCoinsForDistance(
                Level
            );

        if (IsNewScoreRecord ||
            IsNewLevelRecord)
        {
            FinalRunCoins += 15;
        }

        save.coins +=
            FinalRunCoins;
    }

    private void ResetRuntimeValues()
    {
        Score = 0;
        Level = 1;
        Combo = 0;
        BestComboThisRun = 0;
        Lives = MaximumLives;
        FinalRunCoins = 0;

        IsRunActive = false;
        IsNewScoreRecord = false;
        IsNewLevelRecord = false;
        finalRewardGranted = false;
    }

    private void SaveCurrentData()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveGame();
        }
        else
        {
            SaveSystem.Save(save);
        }
    }

    private void RefreshRewards()
    {
        if (RewardManager.Instance == null)
            return;

        RewardManager.Instance.ReloadSave();
        RewardManager.Instance.RefreshAvailability();
    }

    private void NotifyAll()
    {
        ScoreChanged?.Invoke(
            Score
        );

        LevelChanged?.Invoke(
            Level
        );

        ComboChanged?.Invoke(
            Combo
        );

        LivesChanged?.Invoke(
            Lives
        );

        ProgressionChanged?.Invoke();
    }
}
