using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-9900)]
public sealed class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public SaveData Save
    {
        get;
        private set;
    }

    public event System.Action<SaveData> SaveChanged;
    public event System.Action<string> ProfileTitleChanged;
    public bool IsPaused => Time.timeScale <= 0f;

    private Coroutine startRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root = new GameObject("GameManager");
        root.AddComponent<GameManager>();
        DontDestroyOnLoad(root);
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
        ReloadSave();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveGameSafely();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            SaveGameSafely();
    }

    private void OnApplicationQuit()
    {
        SaveGameSafely();
    }

    private void SaveGameSafely()
    {
        if (Save == null)
            return;

        Save.SanitizeForV4();
        SaveSystem.Save(Save);
    }

    public void ReloadSave()
    {
        SaveData loaded =
            SaveSystem.Load();

        if (loaded == null)
            loaded = new SaveData();

        loaded.SanitizeForV4();

        Save = loaded;

        SaveChanged?.Invoke(
            Save
        );
    }

    public void SaveGame()
    {
        if (Save == null)
            ReloadSave();

        Save.SanitizeForV4();
        SaveSystem.Save(Save);

        SaveChanged?.Invoke(
            Save
        );

        if (RewardManager.Instance != null)
        {
            RewardManager.Instance.ReloadSave();
            RewardManager.Instance.RefreshAvailability();
        }

        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ReloadSave();
    }

    public SaveData GetSharedSave()
    {
        if (Save == null)
            ReloadSave();

        return Save;
    }

    public void ReplaceSharedSave(
        SaveData newSave,
        bool saveImmediately = true)
    {
        if (newSave == null)
            newSave = new SaveData();

        newSave.SanitizeForV4();
        Save = newSave;

        if (saveImmediately)
            SaveGame();
        else
            SaveChanged?.Invoke(Save);
    }

    public void MutateSave(
        System.Action<SaveData> mutation,
        bool saveImmediately = true)
    {
        if (mutation == null)
            return;

        SaveData shared =
            GetSharedSave();

        mutation(shared);
        shared.SanitizeForV4();

        if (saveImmediately)
            SaveGame();
        else
            SaveChanged?.Invoke(shared);
    }

    public bool TrySelectProfileTitle(string titleId)
    {
        SaveData shared = GetSharedSave();
        string normalizedId = titleId ?? string.Empty;
        string previousId = shared.selectedProfileTitleId ?? string.Empty;

        if (!AchievementSystem.SelectTitle(shared, normalizedId))
            return false;

        if (string.Equals(
                previousId,
                normalizedId,
                System.StringComparison.Ordinal))
        {
            return true;
        }

        shared.selectedProfileTitleId = normalizedId;
        SaveGame();
        ProfileTitleChanged?.Invoke(normalizedId);
        return true;
    }

    public void StartGame()
    {
        if (startRoutine != null)
            return;

        startRoutine = StartCoroutine(StartGameRoutine());
    }

    private void CleanupStaleGameplayObjects()
    {
        GameController[] controllers =
            FindObjectsByType<GameController>(
                FindObjectsSortMode.None
            );

        for (int i = 0;
             i < controllers.Length;
             i++)
        {
            if (controllers[i] != null)
                Destroy(controllers[i].gameObject);
        }

        Transform[] transforms =
            FindObjectsByType<Transform>(
                FindObjectsSortMode.None
            );

        for (int i = 0;
             i < transforms.Length;
             i++)
        {
            Transform candidate =
                transforms[i];

            if (candidate == null ||
                candidate.parent != null)
            {
                continue;
            }

            if (candidate.name == "World")
                Destroy(candidate.gameObject);
        }

    }

    private IEnumerator StartGameRoutine()
    {
        Time.timeScale = 1f;

        if (UIManager.Instance != null)
            UIManager.Instance.ResetToHUD();

        CleanupStaleGameplayObjects();

        // Deux frames garantissent que les Destroy différés de Unity
        // sont terminés avant la création de la nouvelle partie.
        yield return null;
        yield return null;

        CleanupStaleGameplayObjects();

        yield return null;

        GameObject gameplay =
            new GameObject(
                "GameController"
            );

        gameplay.AddComponent<GameController>();

        if (UIManager.Instance != null)
            UIManager.Instance.ResetToHUD();

        startRoutine = null;
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SaveGame();
        ReloadSave();

        if (startRoutine != null)
        {
            StopCoroutine(
                startRoutine
            );

            startRoutine = null;
        }

        CleanupStaleGameplayObjects();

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
    }

    public void RestartRun()
    {
        StartGame();
    }

    public void Pause()
    {
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        Time.timeScale = 1f;
    }

    public void GameOver()
    {
        Time.timeScale = 1f;
        SaveGame();
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        MutateSave(
            data =>
            {
                data.coins += amount;
            }
        );
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0)
            return true;

        SaveData shared =
            GetSharedSave();

        if (shared.coins < amount)
            return false;

        shared.coins -= amount;
        SaveGame();
        return true;
    }

    public void SetHighestLevel(int level)
    {
        SaveData shared =
            GetSharedSave();

        if (level <= shared.highestLevel)
            return;

        shared.highestLevel = level;
        SaveGame();
    }

    // Méthodes conservées pour les anciens appels V5.
    public void BeginRun() { }
    public void EndRun() { SaveGame(); }
    private void OnDisable()
    {
        if (startRoutine != null)
        {
            StopCoroutine(
                startRoutine
            );

            startRoutine = null;
        }

        Time.timeScale = 1f;
    }

}
