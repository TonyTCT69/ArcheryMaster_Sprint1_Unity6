using UnityEngine;

[DefaultExecutionOrder(-9800)]
public sealed class UIManager : MonoBehaviour
{
    private static UIManager instance;

    public static UIManager Instance
    {
        get
        {
            if (instance != null)
                return instance;

            instance =
                FindFirstObjectByType<UIManager>();

            if (instance != null)
                return instance;

            GameObject root =
                new GameObject("UIManager");

            instance =
                root.AddComponent<UIManager>();

            DontDestroyOnLoad(root);

            return instance;
        }
    }

    public enum Screen
    {
        None = 0,
        MainMenu = 1,
        Collection = 2,
        Settings = 3,
        Pause = 4,
        HUD = 5,
        GameOver = 6,
        RewardPopup = 7,
        CharacterEquipment = 8
    }

    public Screen CurrentScreen
    {
        get;
        private set;
    } = Screen.MainMenu;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureRuntimeInstance()
    {
        _ = Instance;
    }

    private void Awake()
    {
        if (instance != null &&
            instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void HideAll()
    {
        CurrentScreen =
            Screen.None;
    }

    public void ShowMainMenu()
    {
        CurrentScreen =
            Screen.MainMenu;

        Time.timeScale = 1f;
    }

    public void ShowCollection()
    {
        CurrentScreen =
            Screen.Collection;
    }

    public void ShowSettings()
    {
        CurrentScreen =
            Screen.Settings;
    }

    public void ShowCharacterEquipment()
    {
        CurrentScreen = Screen.CharacterEquipment;
    }

    public void ShowHUD()
    {
        CurrentScreen =
            Screen.HUD;

        Time.timeScale = 1f;
    }

    public void ShowPause()
    {
        CurrentScreen =
            Screen.Pause;

        Time.timeScale = 0f;
    }

    public void ShowGameOver()
    {
        CurrentScreen =
            Screen.GameOver;

        Time.timeScale = 1f;
    }

    public void ShowRewardPopup()
    {
        CurrentScreen =
            Screen.RewardPopup;
    }

    public bool Is(
        Screen screen)
    {
        return
            CurrentScreen ==
            screen;
    }

    public void ResetToMainMenu()
    {
        Time.timeScale = 1f;
        CurrentScreen =
            Screen.MainMenu;
    }

    public void ResetToHUD()
    {
        Time.timeScale = 1f;
        CurrentScreen =
            Screen.HUD;
    }

    public void TogglePause()
    {
        if (CurrentScreen ==
            Screen.Pause)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.Resume();

            ShowHUD();
        }
        else if (CurrentScreen ==
                 Screen.HUD)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.Pause();

            ShowPause();
        }
    }
}
