using UnityEngine;

[DefaultExecutionOrder(-4200)]
public sealed class CameraEffectsController : MonoBehaviour
{
    public static CameraEffectsController Instance
    {
        get;
        private set;
    }

    public Camera TargetCamera
    {
        get;
        private set;
    }

    public bool IsSlowMotionActive =>
        slowMotionUntil >
        Time.unscaledTime;

    private Vector3 basePosition;
    private float normalOrthographicSize = 5f;
    private float targetOrthographicSize = 5f;

    private float shakeUntil;
    private float shakeStrength;
    private float shakeStartedAt;
    private float shakeDuration;
    private Vector2 currentShakeOffset;
    private Vector2 shakeVelocity;
    private float shakeNoiseSeed;

    private float slowMotionUntil;
    private float previousTimeScale = 1f;

    private bool initialized;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "CameraEffectsController"
            );

        root.AddComponent<
            CameraEffectsController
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
        UpdateShake();
        UpdateZoom();
        UpdateSlowMotion();
    }

    public void Initialize(
        Camera camera)
    {
        TargetCamera =
            camera;

        initialized =
            TargetCamera != null;

        if (!initialized)
        {
            Debug.LogError(
                "CameraEffectsController : caméra manquante."
            );

            return;
        }

        basePosition =
            TargetCamera.transform.position;

        normalOrthographicSize =
            TargetCamera.orthographicSize;

        targetOrthographicSize =
            normalOrthographicSize;
    }

    public void RefreshBasePosition()
    {
        if (TargetCamera == null)
            return;

        basePosition =
            TargetCamera.transform.position;
    }

    public void Shake(
        float duration,
        float strength)
    {
        if (!initialized ||
            !CanUseScreenShake())
        {
            return;
        }

        float now = Time.unscaledTime;
        float safeDuration = Mathf.Max(0.02f, duration);
        float remaining = Mathf.Max(0f, shakeUntil - now);

        shakeStartedAt = now;
        shakeDuration = Mathf.Max(safeDuration, remaining);
        shakeUntil = now + shakeDuration;
        shakeStrength = Mathf.Max(shakeStrength * 0.72f, Mathf.Max(0f, strength));
        shakeNoiseSeed = Random.Range(0f, 1000f);
    }

    public void StopShake()
    {
        shakeUntil = 0f;
        shakeStrength = 0f;
        shakeDuration = 0f;
        currentShakeOffset = Vector2.zero;
        shakeVelocity = Vector2.zero;

        if (TargetCamera != null)
        {
            TargetCamera.transform.position =
                basePosition;
        }
    }

    public void SetZoom(
        float orthographicSize)
    {
        if (!initialized)
            return;

        targetOrthographicSize =
            Mathf.Max(
                0.5f,
                orthographicSize
            );
    }

    public void FocusAim()
    {
        SetZoom(
            normalOrthographicSize *
            0.958f
        );
    }

    public void RestoreNormalZoom()
    {
        SetZoom(
            normalOrthographicSize
        );
    }

    public void SetNormalZoom(
        float orthographicSize,
        bool applyImmediately)
    {
        normalOrthographicSize =
            Mathf.Max(
                0.5f,
                orthographicSize
            );

        targetOrthographicSize =
            normalOrthographicSize;

        if (applyImmediately &&
            TargetCamera != null)
        {
            TargetCamera.orthographicSize =
                normalOrthographicSize;
        }
    }

    public void StartSlowMotion(
        float timeScale,
        float realDuration)
    {
        float clampedScale =
            Mathf.Clamp(
                timeScale,
                0.05f,
                1f
            );

        previousTimeScale =
            Time.timeScale > 0f
            ? Time.timeScale
            : 1f;

        Time.timeScale =
            clampedScale;

        slowMotionUntil =
            Time.unscaledTime +
            Mathf.Max(
                0.01f,
                realDuration
            );
    }

    public void PlayPerfectShotEffect()
    {
        Shake(
            0.16f,
            0.08f
        );

        StartSlowMotion(
            0.35f,
            0.28f
        );
    }

    public void PlayVictimImpactEffect()
    {
        Shake(
            0.20f,
            0.11f
        );
    }

    public void PlayWorldImpactEffect()
    {
        Shake(
            0.10f,
            0.045f
        );
    }

    public void StopSlowMotion()
    {
        slowMotionUntil = 0f;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsPaused)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale =
                Mathf.Max(
                    0.01f,
                    previousTimeScale
                );
        }
    }

    private void UpdateShake()
    {
        if (!initialized ||
            TargetCamera == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        float delta = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
        Vector2 desiredOffset = Vector2.zero;

        if (now < shakeUntil && shakeDuration > 0f)
        {
            float progress = Mathf.Clamp01((now - shakeStartedAt) / shakeDuration);
            float envelope = 1f - progress;
            envelope *= envelope;

            float sampleTime = now * 31f;
            float noiseX = Mathf.PerlinNoise(shakeNoiseSeed, sampleTime) * 2f - 1f;
            float noiseY = Mathf.PerlinNoise(shakeNoiseSeed + 19.73f, sampleTime) * 2f - 1f;
            desiredOffset = new Vector2(noiseX, noiseY) * shakeStrength * envelope;
        }

        currentShakeOffset = Vector2.SmoothDamp(
            currentShakeOffset,
            desiredOffset,
            ref shakeVelocity,
            now < shakeUntil ? 0.018f : 0.055f,
            Mathf.Infinity,
            delta
        );

        TargetCamera.transform.position = basePosition +
            new Vector3(currentShakeOffset.x, currentShakeOffset.y, 0f);

        if (now >= shakeUntil)
        {
            shakeStrength = Mathf.MoveTowards(shakeStrength, 0f, delta * 3f);
        }
    }

    private void UpdateZoom()
    {
        if (!initialized ||
            TargetCamera == null)
        {
            return;
        }

        TargetCamera.orthographicSize =
            Mathf.Lerp(
                TargetCamera.orthographicSize,
                targetOrthographicSize,
                1f -
                Mathf.Exp(
                    -7f *
                    Time.unscaledDeltaTime
                )
            );
    }

    private void UpdateSlowMotion()
    {
        if (slowMotionUntil <= 0f)
            return;

        if (Time.unscaledTime <
            slowMotionUntil)
        {
            return;
        }

        StopSlowMotion();
    }

    private static bool CanUseScreenShake()
    {
        if (SettingsManager.Instance != null)
        {
            return
                SettingsManager.Instance
                    .ScreenShakeEnabled;
        }

        if (GameManager.Instance != null &&
            GameManager.Instance.Save != null)
        {
            return
                GameManager.Instance.Save
                    .screenShakeEnabled;
        }

        return true;
    }
}
