using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-4050)]
public sealed class AudioController : MonoBehaviour
{
    public static AudioController Instance
    {
        get;
        private set;
    }

    [Header("Volumes")]
    [SerializeField]
    [Range(0f,1f)]
    private float musicVolume = 0.22f;

    [SerializeField]
    [Range(0f,1f)]
    private float ambienceVolume = 0.16f;

    [SerializeField]
    [Range(0f,1f)]
    private float effectsVolume = 0.85f;

    [Header("Crossfade")]
    [SerializeField]
    private float defaultFadeDuration = 0.65f;

    private AudioSource musicSourceA;
    private AudioSource musicSourceB;
    private AudioSource ambienceSource;
    private AudioSource effectsSource;

    private AudioSource activeMusicSource;
    private AudioSource inactiveMusicSource;

    private Coroutine musicFadeRoutine;

    private AudioClip menuMusic;
    private AudioClip forestMusic;
    private AudioClip forestAmbience;
    private AudioClip rainAmbience;
    private AudioClip windAmbience;

    private AudioClip clickClip;
    private AudioClip perfectClip;
    private AudioClip comboClip;
    private AudioClip coinClip;
    private AudioClip bowDrawClip;
    private AudioClip bowReleaseClip;
    private AudioClip woodImpactClip;
    private AudioClip groundImpactClip;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "AudioController"
            );

        root.AddComponent<
            AudioController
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

        CreateSources();
        LoadClips();
        ApplySettings();
    }

    private void OnEnable()
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.MusicChanged +=
                HandleMusicChanged;

            SettingsManager.Instance.SoundChanged +=
                HandleSoundChanged;
        }
    }

    private void OnDisable()
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.MusicChanged -=
                HandleMusicChanged;

            SettingsManager.Instance.SoundChanged -=
                HandleSoundChanged;
        }
    }

    public void PlayMenuMusic()
    {
        PlayMusic(
            menuMusic != null
                ? menuMusic
                : forestMusic,
            true
        );
    }

    public void PlayForestMusic()
    {
        PlayMusic(
            forestMusic,
            true
        );
    }

    public void PlayMusic(
        AudioClip clip,
        bool loop,
        float fadeDuration = -1f)
    {
        if (clip == null)
            return;

        if (!IsMusicEnabled())
        {
            StopMusic();
            return;
        }

        if (activeMusicSource.clip == clip &&
            activeMusicSource.isPlaying)
        {
            activeMusicSource.loop = loop;
            return;
        }

        if (musicFadeRoutine != null)
            StopCoroutine(musicFadeRoutine);

        musicFadeRoutine =
            StartCoroutine(
                CrossfadeMusicRoutine(
                    clip,
                    loop,
                    fadeDuration < 0f
                        ? defaultFadeDuration
                        : fadeDuration
                )
            );
    }

    public void StopMusic(
        float fadeDuration = -1f)
    {
        if (musicFadeRoutine != null)
            StopCoroutine(musicFadeRoutine);

        musicFadeRoutine =
            StartCoroutine(
                FadeOutMusicRoutine(
                    fadeDuration < 0f
                        ? defaultFadeDuration
                        : fadeDuration
                )
            );
    }

    public void PlayForestAmbience()
    {
        PlayAmbience(
            forestAmbience,
            true
        );
    }

    public void PlayRainAmbience()
    {
        PlayAmbience(
            rainAmbience,
            true
        );
    }

    public void PlayWindAmbience()
    {
        PlayAmbience(
            windAmbience,
            true
        );
    }

    public void PlayAmbience(
        AudioClip clip,
        bool loop)
    {
        if (clip == null ||
            !IsSoundEnabled())
        {
            StopAmbience();
            return;
        }

        if (ambienceSource.clip == clip &&
            ambienceSource.isPlaying)
        {
            ambienceSource.loop = loop;
            return;
        }

        ambienceSource.Stop();
        ambienceSource.clip = clip;
        ambienceSource.loop = loop;
        ambienceSource.volume =
            ambienceVolume;
        ambienceSource.Play();
    }

    public void StopAmbience()
    {
        ambienceSource.Stop();
        ambienceSource.clip = null;
    }

    public void PlayClick()
    {
        PlayEffect(
            clickClip,
            1f
        );
    }

    public void PlayPerfect()
    {
        PlayEffect(
            perfectClip,
            1f
        );
    }

    public void PlayCombo()
    {
        PlayEffect(
            comboClip,
            1f
        );
    }

    public void PlayCoin()
    {
        PlayEffect(
            coinClip,
            1f
        );
    }

    public void PlayBowDraw()
    {
        PlayEffect(
            bowDrawClip,
            0.95f
        );
    }

    public void PlayBowRelease()
    {
        PlayEffect(
            bowReleaseClip,
            1f
        );
    }

    public void PlayWoodImpact()
    {
        PlayEffect(
            woodImpactClip,
            Random.Range(
                0.94f,
                1.06f
            )
        );
    }

    public void PlayGroundImpact()
    {
        PlayEffect(
            groundImpactClip,
            Random.Range(
                0.92f,
                1.04f
            )
        );
    }

    public void PlayEffect(
        AudioClip clip,
        float pitch = 1f)
    {
        if (clip == null ||
            !IsSoundEnabled())
        {
            return;
        }

        effectsSource.pitch =
            Mathf.Clamp(
                pitch,
                0.5f,
                1.5f
            );

        effectsSource.PlayOneShot(
            clip,
            effectsVolume
        );
    }

    public void SetMusicVolume(
        float value)
    {
        musicVolume =
            Mathf.Clamp01(value);

        activeMusicSource.volume =
            IsMusicEnabled()
            ? musicVolume
            : 0f;
    }

    public void SetAmbienceVolume(
        float value)
    {
        ambienceVolume =
            Mathf.Clamp01(value);

        ambienceSource.volume =
            IsSoundEnabled()
            ? ambienceVolume
            : 0f;
    }

    public void SetEffectsVolume(
        float value)
    {
        effectsVolume =
            Mathf.Clamp01(value);
    }

    public void ApplySettings()
    {
        bool musicEnabled =
            IsMusicEnabled();

        bool soundEnabled =
            IsSoundEnabled();

        activeMusicSource.mute =
            !musicEnabled;

        inactiveMusicSource.mute =
            !musicEnabled;

        ambienceSource.mute =
            !soundEnabled;

        effectsSource.mute =
            !soundEnabled;

        if (!musicEnabled)
            StopMusic(0.05f);

        if (!soundEnabled)
            StopAmbience();
    }

    private IEnumerator CrossfadeMusicRoutine(
        AudioClip nextClip,
        bool loop,
        float duration)
    {
        float safeDuration =
            Mathf.Max(
                0.01f,
                duration
            );

        inactiveMusicSource.Stop();
        inactiveMusicSource.clip =
            nextClip;
        inactiveMusicSource.loop =
            loop;
        inactiveMusicSource.volume =
            0f;
        inactiveMusicSource.mute =
            !IsMusicEnabled();
        inactiveMusicSource.Play();

        float startActiveVolume =
            activeMusicSource.volume;

        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    safeDuration
                );

            activeMusicSource.volume =
                Mathf.Lerp(
                    startActiveVolume,
                    0f,
                    t
                );

            inactiveMusicSource.volume =
                Mathf.Lerp(
                    0f,
                    musicVolume,
                    t
                );

            yield return null;
        }

        activeMusicSource.Stop();
        activeMusicSource.volume =
            0f;

        AudioSource oldActive =
            activeMusicSource;

        activeMusicSource =
            inactiveMusicSource;

        inactiveMusicSource =
            oldActive;

        activeMusicSource.volume =
            musicVolume;

        musicFadeRoutine = null;
    }

    private IEnumerator FadeOutMusicRoutine(
        float duration)
    {
        float safeDuration =
            Mathf.Max(
                0.01f,
                duration
            );

        float startVolume =
            activeMusicSource.volume;

        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    safeDuration
                );

            activeMusicSource.volume =
                Mathf.Lerp(
                    startVolume,
                    0f,
                    t
                );

            yield return null;
        }

        activeMusicSource.Stop();
        activeMusicSource.clip = null;
        activeMusicSource.volume =
            musicVolume;

        musicFadeRoutine = null;
    }

    private void HandleMusicChanged(
        bool enabled)
    {
        activeMusicSource.mute =
            !enabled;

        inactiveMusicSource.mute =
            !enabled;

        if (!enabled)
            StopMusic(0.15f);
    }

    private void HandleSoundChanged(
        bool enabled)
    {
        ambienceSource.mute =
            !enabled;

        effectsSource.mute =
            !enabled;

        if (!enabled)
            StopAmbience();
    }

    private bool IsMusicEnabled()
    {
        if (SettingsManager.Instance != null)
        {
            return
                SettingsManager.Instance
                    .MusicEnabled;
        }

        if (GameManager.Instance != null &&
            GameManager.Instance.Save != null)
        {
            return
                GameManager.Instance.Save
                    .musicEnabled;
        }

        return true;
    }

    private bool IsSoundEnabled()
    {
        if (SettingsManager.Instance != null)
        {
            return
                SettingsManager.Instance
                    .SoundEnabled;
        }

        if (GameManager.Instance != null &&
            GameManager.Instance.Save != null)
        {
            return
                GameManager.Instance.Save
                    .soundEnabled;
        }

        return true;
    }

    private void CreateSources()
    {
        musicSourceA =
            gameObject.AddComponent<
                AudioSource
            >();

        musicSourceB =
            gameObject.AddComponent<
                AudioSource
            >();

        ambienceSource =
            gameObject.AddComponent<
                AudioSource
            >();

        effectsSource =
            gameObject.AddComponent<
                AudioSource
            >();

        ConfigureSource(
            musicSourceA,
            true
        );

        ConfigureSource(
            musicSourceB,
            true
        );

        ConfigureSource(
            ambienceSource,
            true
        );

        ConfigureSource(
            effectsSource,
            false
        );

        activeMusicSource =
            musicSourceA;

        inactiveMusicSource =
            musicSourceB;
    }

    private static void ConfigureSource(
        AudioSource source,
        bool loop)
    {
        source.playOnAwake =
            false;

        source.loop =
            loop;

        source.spatialBlend =
            0f;

        source.dopplerLevel =
            0f;
    }

    private void LoadClips()
    {
        menuMusic =
            LoadClip(
                "Audio/menu_theme"
            );

        forestMusic =
            LoadClip(
                "Audio/forest_theme"
            );

        forestAmbience =
            LoadClip(
                "Audio/forest_ambience"
            );

        rainAmbience =
            LoadClip(
                "Audio/rain_loop"
            );

        windAmbience =
            LoadClip(
                "Audio/wind_loop"
            );

        clickClip =
            LoadClip(
                "Audio/click"
            );

        perfectClip =
            LoadClip(
                "Audio/perfect"
            );

        comboClip =
            LoadClip(
                "Audio/combo"
            );

        coinClip =
            LoadClip(
                "Audio/coin"
            );

        bowDrawClip =
            LoadClip(
                "Audio/bow_draw"
            );

        bowReleaseClip =
            LoadClip(
                "Audio/bow_release"
            );

        woodImpactClip =
            LoadClip(
                "Audio/wood_impact"
            );

        groundImpactClip =
            LoadClip(
                "Audio/ground_impact"
            );
    }

    private static AudioClip LoadClip(
        string path)
    {
        return
            Resources.Load<AudioClip>(
                path
            );
    }
}
