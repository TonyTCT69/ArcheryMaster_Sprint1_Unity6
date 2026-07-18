using UnityEngine;

[DefaultExecutionOrder(-4700)]
public sealed class DifficultyManager : MonoBehaviour
{
    public static DifficultyManager Instance
    {
        get;
        private set;
    }

    [Header("Target movement")]
    [SerializeField]
    private float minimumTargetSpeed = 0.90f;

    [SerializeField]
    private float maximumTargetSpeed = 3.10f;

    [SerializeField]
    private float minimumTargetAmplitude = 0.18f;

    [SerializeField]
    private float maximumTargetAmplitude = 1.10f;

    [Header("Wind")]
    [SerializeField]
    private float maximumWindStrength = 7.20f;

    [Header("Fruit")]
    [SerializeField]
    private float minimumFruitScaleMultiplier = 0.82f;

    [Header("Progression")]
    [SerializeField]
    private int maximumDifficultyLevel = 50;

    public float Difficulty01
    {
        get;
        private set;
    }

    public float TargetSpeed
    {
        get;
        private set;
    }

    public float TargetAmplitude
    {
        get;
        private set;
    }

    public float MaximumWind
    {
        get;
        private set;
    }

    public float FruitScaleMultiplier
    {
        get;
        private set;
    } = 1f;

    public int CurrentLevel
    {
        get;
        private set;
    } = 1;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "DifficultyManager"
            );

        root.AddComponent<
            DifficultyManager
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

        RefreshFromProgression();
    }

    private void OnEnable()
    {
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.LevelChanged +=
                HandleLevelChanged;
        }
    }

    private void OnDisable()
    {
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.LevelChanged -=
                HandleLevelChanged;
        }
    }

    public void RefreshFromProgression()
    {
        int level =
            ProgressionManager.Instance != null
            ? ProgressionManager.Instance.Level
            : 1;

        SetLevel(level);
    }

    public void SetLevel(
        int level)
    {
        CurrentLevel =
            Mathf.Max(
                1,
                level
            );

        Difficulty01 =
            Mathf.Clamp01(
                (
                    CurrentLevel -
                    1
                ) /
                Mathf.Max(
                    1f,
                    maximumDifficultyLevel -
                    1f
                )
            );

        TargetSpeed =
            Mathf.Lerp(
                minimumTargetSpeed,
                maximumTargetSpeed,
                Difficulty01
            );

        TargetAmplitude =
            CurrentLevel < 3
            ? 0f
            : Mathf.Lerp(
                minimumTargetAmplitude,
                maximumTargetAmplitude,
                Difficulty01
            );

        MaximumWind =
            CurrentLevel < 3
            ? 0f
            : Mathf.Lerp(
                0f,
                maximumWindStrength,
                Difficulty01
            );

        FruitScaleMultiplier =
            Mathf.Lerp(
                1f,
                minimumFruitScaleMultiplier,
                Difficulty01
            );
    }

    public float GetRandomWind()
    {
        if (MaximumWind <= 0.01f)
            return 0f;

        float wind =
            Random.Range(
                -MaximumWind,
                MaximumWind
            );

        if (Mathf.Abs(wind) < 0.35f)
            wind = 0f;

        return wind;
    }

    public float GetTargetPhaseSpeed()
    {
        return TargetSpeed;
    }

    public float GetTargetVerticalOffset(
        float time,
        float phase)
    {
        if (TargetAmplitude <= 0f)
            return 0f;

        return
            Mathf.Sin(
                time *
                TargetSpeed +
                phase
            ) *
            TargetAmplitude;
    }

    public float GetFruitScale(
        float baseScale)
    {
        return
            Mathf.Max(
                0.10f,
                baseScale *
                FruitScaleMultiplier
            );
    }

    public float GetChargeTolerance()
    {
        return Mathf.Lerp(
            0.18f,
            0.08f,
            Difficulty01
        );
    }

    public float GetPerfectShotRadiusMultiplier()
    {
        return Mathf.Lerp(
            1f,
            0.72f,
            Difficulty01
        );
    }

    public string GetDifficultyLabel()
    {
        if (Difficulty01 >= 0.85f)
            return "LÉGENDAIRE";

        if (Difficulty01 >= 0.65f)
            return "EXTRÊME";

        if (Difficulty01 >= 0.40f)
            return "DIFFICILE";

        if (Difficulty01 >= 0.18f)
            return "NORMAL";

        return "FACILE";
    }

    private void HandleLevelChanged(
        int level)
    {
        SetLevel(level);
    }
}
