using UnityEngine;

public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private AudioSource source;
    private SaveData save;

    private AudioClip click;
    private AudioClip shoot;
    private AudioClip hit;
    private AudioClip miss;
    private AudioClip gameOver;
    private AudioClip bowDraw;
    private AudioClip nearMiss;
    private AudioClip heartBreak;
    private AudioClip legendary;
    private AudioClip groundImpact;
    private AudioClip woodImpact;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;

        save = SaveSystem.Load();
        click = Resources.Load<AudioClip>("Audio/click");
        shoot = Resources.Load<AudioClip>("Audio/shoot");
        hit = Resources.Load<AudioClip>("Audio/hit");
        miss = Resources.Load<AudioClip>("Audio/miss");
        gameOver = Resources.Load<AudioClip>("Audio/gameover");
        bowDraw = Resources.Load<AudioClip>("Audio/bow_draw");
        nearMiss = Resources.Load<AudioClip>("Audio/near_miss");
        heartBreak = Resources.Load<AudioClip>("Audio/heart_break");
        legendary = Resources.Load<AudioClip>("Audio/legendary");
        groundImpact = Resources.Load<AudioClip>("Audio/ground_impact");
        woodImpact = Resources.Load<AudioClip>("Audio/wood_impact");
    }

    public void PlayClick() => PlayClip(click);
    public void PlayShoot() => PlayClip(shoot);
    public void PlayHit() => PlayClip(hit);
    public void PlayMiss() => PlayClip(miss);
    public void PlayGameOver() => PlayClip(gameOver);
    public void PlayBowDraw() => PlayClip(bowDraw);
    public void PlayNearMiss() => PlayClip(nearMiss);
    public void PlayHeartBreak() => PlayClip(heartBreak);
    public void PlayLegendary() => PlayClip(legendary);
    public void PlayGroundImpact() => PlayClip(groundImpact);
    public void PlayWoodImpact() => PlayClip(woodImpact);

    public bool SoundEnabled => save.soundEnabled;
    public bool VibrationEnabled => save.vibrationEnabled;

    public void SetSoundEnabled(bool enabled)
    {
        save.soundEnabled = enabled;
        SaveSystem.Save(save);
    }

    public void SetVibrationEnabled(bool enabled)
    {
        save.vibrationEnabled = enabled;
        SaveSystem.Save(save);
    }

    public void Vibrate()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (save.vibrationEnabled)
            Handheld.Vibrate();
#endif
    }

    public void PlayClip(AudioClip clip)
    {
        if (save.soundEnabled && clip != null)
            source.PlayOneShot(clip);
    }
}
