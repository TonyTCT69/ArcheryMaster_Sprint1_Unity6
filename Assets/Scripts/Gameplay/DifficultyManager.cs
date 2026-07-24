using UnityEngine;

public readonly struct DifficultySnapshot
{
    public readonly int Level;
    public readonly float Difficulty01;
    public readonly float TargetSpeed;
    public readonly float TargetAmplitude;
    public readonly float DirectionChangeInterval;
    public readonly float MaximumWind;
    public readonly float FruitScaleMultiplier;
    public readonly float MaximumVerticalOffset;

    public DifficultySnapshot(
        int level,
        float difficulty01,
        float targetSpeed,
        float targetAmplitude,
        float directionChangeInterval,
        float maximumWind,
        float fruitScaleMultiplier,
        float maximumVerticalOffset)
    {
        Level = level;
        Difficulty01 = difficulty01;
        TargetSpeed = targetSpeed;
        TargetAmplitude = targetAmplitude;
        DirectionChangeInterval = directionChangeInterval;
        MaximumWind = maximumWind;
        FruitScaleMultiplier = fruitScaleMultiplier;
        MaximumVerticalOffset = maximumVerticalOffset;
    }
}

[DefaultExecutionOrder(-4700)]
public sealed class DifficultyManager : MonoBehaviour
{
    public const float MinimumTargetSpeed = 0.90f;
    public const float MaximumTargetSpeed = 2.65f;
    public const float MaximumTargetAmplitude = 1.02f;
    public const float MaximumWindStrength = 6.60f;
    public const float MinimumFruitScaleMultiplier = 0.88f;
    public const int MaximumDifficultyLevel = 80;

    public static DifficultyManager Instance { get; private set; }
    public float Difficulty01 { get; private set; }
    public float TargetSpeed { get; private set; }
    public float TargetAmplitude { get; private set; }
    public float DirectionChangeInterval { get; private set; }
    public float MaximumWind { get; private set; }
    public float FruitScaleMultiplier { get; private set; } = 1f;
    public float MaximumVerticalOffset { get; private set; }
    public int CurrentLevel { get; private set; } = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root = new GameObject("DifficultyManager");
        root.AddComponent<DifficultyManager>();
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
        RefreshFromProgression();
    }

    private void OnEnable()
    {
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.LevelChanged += HandleLevelChanged;
    }

    private void OnDisable()
    {
        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.LevelChanged -= HandleLevelChanged;
    }

    public static DifficultySnapshot Evaluate(int level)
    {
        level = Mathf.Max(1, level);
        float difficulty01 = Mathf.Clamp01((level - 1f) / (MaximumDifficultyLevel - 1f));

        // Each parameter has its own staged curve so difficult modifiers do not
        // all reach their maximum together during the first twenty levels.
        float speedProgress = EvaluateStages(
            level, 1, 0f, 10, 0.15f, 20, 0.30f,
            30, 0.45f, 50, 0.70f, 80, 1f);
        float amplitudeProgress = EvaluateStages(
            level, 1, 0f, 10, 0.08f, 20, 0.22f,
            30, 0.38f, 50, 0.65f, 80, 1f);
        float windProgress = EvaluateStages(
            level, 1, 0f, 5, 0f, 15, 1.2f / MaximumWindStrength,
            30, 2.8f / MaximumWindStrength, 50, 4.6f / MaximumWindStrength,
            80, 1f);
        float scaleProgress = EvaluateStages(
            level, 1, 0f, 10, 0f, 20, 0f, 30, 0.25f,
            50, 0.67f, 80, 1f);
        float verticalProgress = EvaluateStages(
            level, 1, 0f, 10, 0.10f, 20, 0.25f,
            30, 0.42f, 50, 0.70f, 80, 1f);

        float speed = Mathf.Lerp(MinimumTargetSpeed, MaximumTargetSpeed, speedProgress);
        float amplitude = level < 3
            ? 0f
            : MaximumTargetAmplitude * amplitudeProgress;
        float directionInterval = Mathf.PI / Mathf.Max(MinimumTargetSpeed, speed);

        return new DifficultySnapshot(
            level,
            difficulty01,
            Mathf.Clamp(speed, MinimumTargetSpeed, MaximumTargetSpeed),
            Mathf.Clamp(amplitude, 0f, MaximumTargetAmplitude),
            Mathf.Max(1.18f, directionInterval),
            Mathf.Clamp(MaximumWindStrength * windProgress, 0f, MaximumWindStrength),
            Mathf.Clamp(
                Mathf.Lerp(1f, MinimumFruitScaleMultiplier, scaleProgress),
                MinimumFruitScaleMultiplier,
                1f),
            Mathf.Clamp(0.35f * verticalProgress, 0f, 0.35f));
    }

    private static float EvaluateStages(
        int level,
        int level0, float value0,
        int level1, float value1,
        int level2, float value2,
        int level3, float value3,
        int level4, float value4,
        int level5, float value5)
    {
        if (level <= level1)
            return Mathf.Lerp(value0, value1, Mathf.InverseLerp(level0, level1, level));
        if (level <= level2)
            return Mathf.Lerp(value1, value2, Mathf.InverseLerp(level1, level2, level));
        if (level <= level3)
            return Mathf.Lerp(value2, value3, Mathf.InverseLerp(level2, level3, level));
        if (level <= level4)
            return Mathf.Lerp(value3, value4, Mathf.InverseLerp(level3, level4, level));

        return Mathf.Lerp(value4, value5, Mathf.InverseLerp(level4, level5, level));
    }

    public void RefreshFromProgression()
    {
        SetLevel(ProgressionManager.Instance != null ? ProgressionManager.Instance.Level : 1);
    }

    public void SetLevel(int level)
    {
        DifficultySnapshot snapshot = Evaluate(level);
        CurrentLevel = snapshot.Level;
        Difficulty01 = snapshot.Difficulty01;
        TargetSpeed = snapshot.TargetSpeed;
        TargetAmplitude = snapshot.TargetAmplitude;
        DirectionChangeInterval = snapshot.DirectionChangeInterval;
        MaximumWind = snapshot.MaximumWind;
        FruitScaleMultiplier = snapshot.FruitScaleMultiplier;
        MaximumVerticalOffset = snapshot.MaximumVerticalOffset;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[Difficulty] L{CurrentLevel} speed={TargetSpeed:0.00} " +
            $"amplitude={TargetAmplitude:0.00} direction={DirectionChangeInterval:0.00}s " +
            $"windMax={MaximumWind:0.00} targetScale={FruitScaleMultiplier:0.000} " +
            $"difficulty={Difficulty01:0.000}");
#endif
    }

    public float GetRandomWind()
    {
        if (MaximumWind <= 0.01f)
            return 0f;

        float wind = Random.Range(-MaximumWind, MaximumWind);
        return Mathf.Abs(wind) < 0.35f ? 0f : wind;
    }

    public float GetTargetPhaseSpeed() => TargetSpeed;

    public float GetTargetVerticalOffset(float time, float phase)
    {
        return TargetAmplitude <= 0f
            ? 0f
            : Mathf.Sin(time * TargetSpeed + phase) * TargetAmplitude;
    }

    public float GetFruitScale(float baseScale)
    {
        return Mathf.Max(baseScale * MinimumFruitScaleMultiplier, baseScale * FruitScaleMultiplier);
    }

    public float GetChargeTolerance() => Mathf.Lerp(0.18f, 0.08f, Difficulty01);
    public float GetPerfectShotRadiusMultiplier() => Mathf.Lerp(1f, 0.72f, Difficulty01);

    public string GetDifficultyLabel()
    {
        if (Difficulty01 >= 0.85f) return "LÉGENDAIRE";
        if (Difficulty01 >= 0.65f) return "EXTRÊME";
        if (Difficulty01 >= 0.40f) return "DIFFICILE";
        if (Difficulty01 >= 0.18f) return "NORMAL";
        return "FACILE";
    }

    private void HandleLevelChanged(int level) => SetLevel(level);
}
