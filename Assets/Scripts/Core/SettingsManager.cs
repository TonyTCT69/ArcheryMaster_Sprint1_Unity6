using System;
using UnityEngine;

[DefaultExecutionOrder(-9200)]
public sealed class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance
    {
        get;
        private set;
    }

    public event Action SettingsChanged;
    public event Action<bool> MusicChanged;
    public event Action<bool> SoundChanged;
    public event Action<bool> VibrationChanged;
    public event Action<bool> ScreenShakeChanged;
    public event Action<bool> WeatherEffectsChanged;
    public event Action<int> QualityChanged;

    public bool MusicEnabled =>
        save != null &&
        save.musicEnabled;

    public bool SoundEnabled =>
        save != null &&
        save.soundEnabled;

    public bool VibrationEnabled =>
        save != null &&
        save.vibrationEnabled;

    public bool ScreenShakeEnabled =>
        save != null &&
        save.screenShakeEnabled;

    public bool WeatherEffectsEnabled =>
        save != null &&
        save.weatherEffectsEnabled;

    public int QualityLevel =>
        save != null
        ? Mathf.Clamp(
            save.qualityLevel,
            0,
            GetMaximumQualityIndex()
        )
        : 0;

    public string QualityName
    {
        get
        {
            string[] names =
                QualitySettings.names;

            if (names == null ||
                names.Length == 0)
            {
                return "STANDARD";
            }

            return names[
                Mathf.Clamp(
                    QualityLevel,
                    0,
                    names.Length - 1
                )
            ].ToUpperInvariant();
        }
    }

    private SaveData save;
    private bool initialized;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "SettingsManager"
            );

        root.AddComponent<
            SettingsManager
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
        ApplyAll();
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

    public void ApplyAll()
    {
        if (save == null)
            ReloadSave();

        ApplyQuality();
        ApplyAudioSettings();
        ApplyOrientation();

        SettingsChanged?.Invoke();
    }

    public void SetMusicEnabled(
        bool enabled)
    {
        EnsureSave();

        if (save.musicEnabled == enabled)
            return;

        save.musicEnabled = enabled;

        SaveCurrentData();

        MusicChanged?.Invoke(
            enabled
        );

        SettingsChanged?.Invoke();
    }

    public void ToggleMusic()
    {
        SetMusicEnabled(
            !MusicEnabled
        );
    }

    public void SetSoundEnabled(
        bool enabled)
    {
        EnsureSave();

        if (save.soundEnabled == enabled)
            return;

        save.soundEnabled = enabled;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSoundEnabled(
                enabled
            );
        }

        SaveCurrentData();

        SoundChanged?.Invoke(
            enabled
        );

        SettingsChanged?.Invoke();
    }

    public void ToggleSound()
    {
        SetSoundEnabled(
            !SoundEnabled
        );
    }

    public void SetVibrationEnabled(
        bool enabled)
    {
        EnsureSave();

        if (save.vibrationEnabled == enabled)
            return;

        save.vibrationEnabled = enabled;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetVibrationEnabled(
                enabled
            );
        }

        SaveCurrentData();

        VibrationChanged?.Invoke(
            enabled
        );

        SettingsChanged?.Invoke();
    }

    public void ToggleVibration()
    {
        SetVibrationEnabled(
            !VibrationEnabled
        );
    }

    public void SetScreenShakeEnabled(
        bool enabled)
    {
        EnsureSave();

        if (save.screenShakeEnabled == enabled)
            return;

        save.screenShakeEnabled = enabled;

        SaveCurrentData();

        ScreenShakeChanged?.Invoke(
            enabled
        );

        SettingsChanged?.Invoke();
    }

    public void ToggleScreenShake()
    {
        SetScreenShakeEnabled(
            !ScreenShakeEnabled
        );
    }

    public void SetWeatherEffectsEnabled(
        bool enabled)
    {
        EnsureSave();

        if (save.weatherEffectsEnabled == enabled)
            return;

        save.weatherEffectsEnabled = enabled;

        SaveCurrentData();

        WeatherEffectsChanged?.Invoke(
            enabled
        );

        SettingsChanged?.Invoke();
    }

    public void ToggleWeatherEffects()
    {
        SetWeatherEffectsEnabled(
            !WeatherEffectsEnabled
        );
    }

    public void SetQualityLevel(
        int qualityIndex)
    {
        EnsureSave();

        int clamped =
            Mathf.Clamp(
                qualityIndex,
                0,
                GetMaximumQualityIndex()
            );

        if (save.qualityLevel == clamped)
        {
            ApplyQuality();
            return;
        }

        save.qualityLevel = clamped;

        ApplyQuality();
        SaveCurrentData();

        QualityChanged?.Invoke(
            clamped
        );

        SettingsChanged?.Invoke();
    }

    public void SelectNextQuality()
    {
        int maximum =
            GetMaximumQualityIndex();

        if (maximum <= 0)
        {
            SetQualityLevel(0);
            return;
        }

        int next =
            QualityLevel + 1;

        if (next > maximum)
            next = 0;

        SetQualityLevel(
            next
        );
    }

    public void SelectPreviousQuality()
    {
        int maximum =
            GetMaximumQualityIndex();

        if (maximum <= 0)
        {
            SetQualityLevel(0);
            return;
        }

        int previous =
            QualityLevel - 1;

        if (previous < 0)
            previous = maximum;

        SetQualityLevel(
            previous
        );
    }

    public string GetEnabledLabel(
        bool enabled)
    {
        return enabled
            ? "ACTIVÉ"
            : "DÉSACTIVÉ";
    }

    public string GetMusicLabel()
    {
        return GetEnabledLabel(
            MusicEnabled
        );
    }

    public string GetSoundLabel()
    {
        return GetEnabledLabel(
            SoundEnabled
        );
    }

    public string GetVibrationLabel()
    {
        return GetEnabledLabel(
            VibrationEnabled
        );
    }

    public string GetScreenShakeLabel()
    {
        return GetEnabledLabel(
            ScreenShakeEnabled
        );
    }

    public string GetWeatherEffectsLabel()
    {
        return GetEnabledLabel(
            WeatherEffectsEnabled
        );
    }

    public void ResetToRecommendedDefaults()
    {
        EnsureSave();

        save.musicEnabled = true;
        save.soundEnabled = true;
        save.vibrationEnabled = true;
        save.screenShakeEnabled = true;
        save.weatherEffectsEnabled = true;

        int recommendedQuality =
            Mathf.Clamp(
                GetMaximumQualityIndex() / 2,
                0,
                GetMaximumQualityIndex()
            );

        save.qualityLevel =
            recommendedQuality;

        ApplyAll();
        SaveCurrentData();

        MusicChanged?.Invoke(
            save.musicEnabled
        );

        SoundChanged?.Invoke(
            save.soundEnabled
        );

        VibrationChanged?.Invoke(
            save.vibrationEnabled
        );

        ScreenShakeChanged?.Invoke(
            save.screenShakeEnabled
        );

        WeatherEffectsChanged?.Invoke(
            save.weatherEffectsEnabled
        );

        QualityChanged?.Invoke(
            save.qualityLevel
        );

        SettingsChanged?.Invoke();
    }

    private void ApplyAudioSettings()
    {
        if (AudioManager.Instance == null)
            return;

        AudioManager.Instance.SetSoundEnabled(
            save.soundEnabled
        );

        AudioManager.Instance.SetVibrationEnabled(
            save.vibrationEnabled
        );
    }

    private void ApplyQuality()
    {
        int qualityIndex =
            Mathf.Clamp(
                save.qualityLevel,
                0,
                GetMaximumQualityIndex()
            );

        save.qualityLevel =
            qualityIndex;

        if (QualitySettings.names != null &&
            QualitySettings.names.Length > 0)
        {
            QualitySettings.SetQualityLevel(
                qualityIndex,
                true
            );
        }

        Application.targetFrameRate = 60;

        QualitySettings.vSyncCount = 0;
    }

    private void ApplyOrientation()
    {
        Screen.orientation =
            ScreenOrientation.LandscapeLeft;

        Screen.autorotateToLandscapeLeft =
            true;

        Screen.autorotateToLandscapeRight =
            false;

        Screen.autorotateToPortrait =
            false;

        Screen.autorotateToPortraitUpsideDown =
            false;
    }

    private int GetMaximumQualityIndex()
    {
        string[] names =
            QualitySettings.names;

        if (names == null ||
            names.Length == 0)
        {
            return 0;
        }

        return names.Length - 1;
    }

    private void EnsureSave()
    {
        if (save == null)
            ReloadSave();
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
}
