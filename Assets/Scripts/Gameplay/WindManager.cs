using System;
using UnityEngine;

public enum WindDirection
{
    None = 0,
    Left = -1,
    Right = 1
}

[DefaultExecutionOrder(-4650)]
public sealed class WindManager : MonoBehaviour
{
    public static WindManager Instance
    {
        get;
        private set;
    }

    public event Action<float> WindChanged;

    public float Strength
    {
        get;
        private set;
    }

    public float AbsoluteStrength =>
        Mathf.Abs(
            Strength
        );

    public WindDirection Direction
    {
        get
        {
            if (Mathf.Abs(Strength) < 0.05f)
                return WindDirection.None;

            return Strength > 0f
                ? WindDirection.Right
                : WindDirection.Left;
        }
    }

    public string DirectionLabel
    {
        get
        {
            switch (Direction)
            {
                case WindDirection.Left:
                    return "←";

                case WindDirection.Right:
                    return "→";

                default:
                    return "—";
            }
        }
    }

    public string StrengthLabel =>
        AbsoluteStrength.ToString(
            "0.0"
        );

    private bool initialized;
    private float smoothingVelocity;
    private float targetStrength;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "WindManager"
            );

        root.AddComponent<
            WindManager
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

    private void Update()
    {
        if (!initialized)
            return;

        float previous =
            Strength;

        Strength =
            Mathf.SmoothDamp(
                Strength,
                targetStrength,
                ref smoothingVelocity,
                0.22f,
                Mathf.Infinity,
                Time.unscaledDeltaTime
            );

        if (Mathf.Abs(
                Strength -
                targetStrength) < 0.01f)
        {
            Strength =
                targetStrength;
        }

        if (Mathf.Abs(
                previous -
                Strength) >= 0.01f)
        {
            NotifyWindChanged();
        }
    }

    public void Initialize()
    {
        if (initialized)
            return;

        initialized = true;
        Strength = 0f;
        targetStrength = 0f;
        smoothingVelocity = 0f;
    }

    public void GenerateForCurrentLevel()
    {
        if (DifficultyManager.Instance == null)
        {
            SetImmediate(0f);
            return;
        }

        float generated =
            DifficultyManager.Instance.GetRandomWind();

        SetTarget(
            generated
        );
    }

    public void GenerateForLevel(
        int level)
    {
        if (DifficultyManager.Instance == null)
        {
            SetImmediate(0f);
            return;
        }

        DifficultyManager.Instance.SetLevel(
            level
        );

        GenerateForCurrentLevel();
    }

    public void SetTarget(
        float strength)
    {
        float maximum =
            GetMaximumAllowedStrength();

        targetStrength =
            Mathf.Clamp(
                strength,
                -maximum,
                maximum
            );

        if (Mathf.Abs(targetStrength) < 0.05f)
            targetStrength = 0f;
    }

    public void SetImmediate(
        float strength)
    {
        float maximum =
            GetMaximumAllowedStrength();

        Strength =
            Mathf.Clamp(
                strength,
                -maximum,
                maximum
            );

        if (Mathf.Abs(Strength) < 0.05f)
            Strength = 0f;

        targetStrength =
            Strength;

        smoothingVelocity = 0f;

        NotifyWindChanged();
    }

    public void Clear()
    {
        SetTarget(0f);
    }

    public Vector2 GetForce(
        float multiplier = 1f)
    {
        return new Vector2(
            Strength *
            multiplier,
            0f
        );
    }

    public Vector2 GetArrowAcceleration(
        float multiplier = 1f)
    {
        return new Vector2(
            Strength *
            multiplier,
            0f
        );
    }

    public float GetTrajectoryOffset(
        float flightTime,
        float multiplier = 1f)
    {
        float time =
            Mathf.Max(
                0f,
                flightTime
            );

        return
            0.5f *
            Strength *
            multiplier *
            time *
            time;
    }

    public Vector2 PredictPosition(
        Vector2 startPosition,
        Vector2 initialVelocity,
        float gravityScale,
        float flightTime,
        float windMultiplier = 1f)
    {
        float time =
            Mathf.Max(
                0f,
                flightTime
            );

        Vector2 gravity =
            Physics2D.gravity *
            gravityScale;

        Vector2 wind =
            GetArrowAcceleration(
                windMultiplier
            );

        return
            startPosition +
            initialVelocity *
            time +
            0.5f *
            (
                gravity +
                wind
            ) *
            time *
            time;
    }

    public void ApplyToRigidbody(
        Rigidbody2D body,
        float multiplier = 1f)
    {
        if (body == null)
            return;

        body.AddForce(
            GetForce(multiplier),
            ForceMode2D.Force
        );
    }

    public string GetDisplayLabel()
    {
        return
            DirectionLabel +
            "  " +
            StrengthLabel;
    }

    public string GetIntensityLabel()
    {
        float value =
            AbsoluteStrength;

        if (value < 0.05f)
            return "CALME";

        if (value < 1.8f)
            return "LÉGER";

        if (value < 3.8f)
            return "MODÉRÉ";

        if (value < 5.8f)
            return "FORT";

        return "EXTRÊME";
    }

    private float GetMaximumAllowedStrength()
    {
        if (DifficultyManager.Instance == null)
            return 0f;

        return Mathf.Max(
            0f,
            DifficultyManager.Instance.MaximumWind
        );
    }

    private void NotifyWindChanged()
    {
        WindChanged?.Invoke(
            Strength
        );

        if (HUDController.Instance != null)
        {
            HUDController.Instance.SetWind(
                Strength,
                GetIntensityLabel()
            );
        }
    }
}
