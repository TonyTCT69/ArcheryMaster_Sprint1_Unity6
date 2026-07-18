using System;
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-4100)]
public sealed class AnimationManager : MonoBehaviour
{
    public static AnimationManager Instance
    {
        get;
        private set;
    }

    public event Action<string> AnimationStarted;
    public event Action<string> AnimationFinished;

    [Header("Durations")]
    [SerializeField]
    private float shortDuration = 0.16f;

    [SerializeField]
    private float normalDuration = 0.28f;

    [SerializeField]
    private float longDuration = 0.42f;

    [Header("Scales")]
    [SerializeField]
    private float buttonPressedScale = 0.92f;

    [SerializeField]
    private float popupStartScale = 0.72f;

    [SerializeField]
    private float rewardBounceScale = 1.12f;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject("AnimationManager");

        root.AddComponent<AnimationManager>();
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

    public Coroutine AnimateButtonPress(
        Transform target,
        Action onComplete = null)
    {
        if (target == null)
        {
            onComplete?.Invoke();
            return null;
        }

        return StartCoroutine(
            AnimateButtonPressRoutine(
                target,
                onComplete
            )
        );
    }

    public Coroutine AnimatePopupOpen(
        Transform target,
        Action onComplete = null)
    {
        if (target == null)
        {
            onComplete?.Invoke();
            return null;
        }

        return StartCoroutine(
            AnimatePopupOpenRoutine(
                target,
                onComplete
            )
        );
    }

    public Coroutine AnimatePopupClose(
        Transform target,
        Action onComplete = null)
    {
        if (target == null)
        {
            onComplete?.Invoke();
            return null;
        }

        return StartCoroutine(
            AnimatePopupCloseRoutine(
                target,
                onComplete
            )
        );
    }

    public Coroutine AnimateFruitSpawn(
        Transform fruit,
        Action onComplete = null)
    {
        if (fruit == null)
        {
            onComplete?.Invoke();
            return null;
        }

        return StartCoroutine(
            AnimateFruitSpawnRoutine(
                fruit,
                onComplete
            )
        );
    }

    public Coroutine AnimateFruitDisappear(
        Transform fruit,
        Action onComplete = null)
    {
        if (fruit == null)
        {
            onComplete?.Invoke();
            return null;
        }

        return StartCoroutine(
            AnimateFruitDisappearRoutine(
                fruit,
                onComplete
            )
        );
    }

    public Coroutine AnimateRewardBounce(
        Transform target,
        Action onComplete = null)
    {
        if (target == null)
        {
            onComplete?.Invoke();
            return null;
        }

        return StartCoroutine(
            AnimateRewardBounceRoutine(
                target,
                onComplete
            )
        );
    }

    public Coroutine AnimateCoinMove(
        Transform coin,
        Vector3 targetWorldPosition,
        Action onComplete = null)
    {
        if (coin == null)
        {
            onComplete?.Invoke();
            return null;
        }

        return StartCoroutine(
            AnimateCoinMoveRoutine(
                coin,
                targetWorldPosition,
                onComplete
            )
        );
    }

    public Coroutine AnimateCheckpointOpen(
        Transform target,
        Action onComplete = null)
    {
        return AnimatePopupOpen(
            target,
            onComplete
        );
    }

    public void StopAnimation(
        Coroutine animation)
    {
        if (animation != null)
            StopCoroutine(animation);
    }

    public void StopAllManagedAnimations()
    {
        StopAllCoroutines();
    }

    private IEnumerator AnimateButtonPressRoutine(
        Transform target,
        Action onComplete)
    {
        const string animationName =
            "ButtonPress";

        AnimationStarted?.Invoke(animationName);

        Vector3 originalScale =
            target.localScale;

        Vector3 pressedScale =
            originalScale *
            buttonPressedScale;

        yield return ScaleRoutine(
            target,
            originalScale,
            pressedScale,
            shortDuration * 0.5f,
            EaseOutQuad
        );

        yield return ScaleRoutine(
            target,
            pressedScale,
            originalScale,
            shortDuration * 0.5f,
            EaseOutBack
        );

        target.localScale =
            originalScale;

        AnimationFinished?.Invoke(animationName);
        onComplete?.Invoke();
    }

    private IEnumerator AnimatePopupOpenRoutine(
        Transform target,
        Action onComplete)
    {
        const string animationName =
            "PopupOpen";

        AnimationStarted?.Invoke(animationName);

        Vector3 finalScale =
            target.localScale == Vector3.zero
            ? Vector3.one
            : target.localScale;

        Vector3 startScale =
            finalScale *
            popupStartScale;

        target.gameObject.SetActive(true);
        target.localScale =
            startScale;

        float elapsed = 0f;

        while (elapsed < normalDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(
                        0.01f,
                        normalDuration
                    )
                );

            target.localScale =
                Vector3.LerpUnclamped(
                    startScale,
                    finalScale,
                    EaseOutBack(t)
                );

            yield return null;
        }

        target.localScale =
            finalScale;

        AnimationFinished?.Invoke(animationName);
        onComplete?.Invoke();
    }

    private IEnumerator AnimatePopupCloseRoutine(
        Transform target,
        Action onComplete)
    {
        const string animationName =
            "PopupClose";

        AnimationStarted?.Invoke(animationName);

        Vector3 startScale =
            target.localScale;

        Vector3 endScale =
            startScale *
            0.84f;

        float elapsed = 0f;

        while (elapsed < shortDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(
                        0.01f,
                        shortDuration
                    )
                );

            target.localScale =
                Vector3.Lerp(
                    startScale,
                    endScale,
                    EaseInQuad(t)
                );

            yield return null;
        }

        target.gameObject.SetActive(false);
        target.localScale =
            startScale;

        AnimationFinished?.Invoke(animationName);
        onComplete?.Invoke();
    }

    private IEnumerator AnimateFruitSpawnRoutine(
        Transform fruit,
        Action onComplete)
    {
        const string animationName =
            "FruitSpawn";

        AnimationStarted?.Invoke(animationName);

        Vector3 finalScale =
            fruit.localScale == Vector3.zero
            ? Vector3.one
            : fruit.localScale;

        Vector3 startScale =
            finalScale *
            0.25f;

        fruit.gameObject.SetActive(true);
        fruit.localScale =
            startScale;

        float elapsed = 0f;

        while (elapsed < normalDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(
                        0.01f,
                        normalDuration
                    )
                );

            fruit.localScale =
                Vector3.LerpUnclamped(
                    startScale,
                    finalScale,
                    EaseOutBack(t)
                );

            fruit.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Lerp(
                        -18f,
                        0f,
                        EaseOutQuad(t)
                    )
                );

            yield return null;
        }

        fruit.localScale =
            finalScale;

        fruit.localRotation =
            Quaternion.identity;

        AnimationFinished?.Invoke(animationName);
        onComplete?.Invoke();
    }

    private IEnumerator AnimateFruitDisappearRoutine(
        Transform fruit,
        Action onComplete)
    {
        const string animationName =
            "FruitDisappear";

        AnimationStarted?.Invoke(animationName);

        Vector3 startScale =
            fruit.localScale;

        float elapsed = 0f;

        while (elapsed < shortDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(
                        0.01f,
                        shortDuration
                    )
                );

            fruit.localScale =
                Vector3.Lerp(
                    startScale,
                    Vector3.zero,
                    EaseInBack(t)
                );

            fruit.Rotate(
                0f,
                0f,
                240f *
                Time.unscaledDeltaTime
            );

            yield return null;
        }

        fruit.localScale =
            startScale;

        fruit.gameObject.SetActive(false);

        AnimationFinished?.Invoke(animationName);
        onComplete?.Invoke();
    }

    private IEnumerator AnimateRewardBounceRoutine(
        Transform target,
        Action onComplete)
    {
        const string animationName =
            "RewardBounce";

        AnimationStarted?.Invoke(animationName);

        Vector3 originalScale =
            target.localScale;

        Vector3 peakScale =
            originalScale *
            rewardBounceScale;

        yield return ScaleRoutine(
            target,
            originalScale,
            peakScale,
            normalDuration * 0.45f,
            EaseOutQuad
        );

        yield return ScaleRoutine(
            target,
            peakScale,
            originalScale,
            normalDuration * 0.55f,
            EaseOutBack
        );

        target.localScale =
            originalScale;

        AnimationFinished?.Invoke(animationName);
        onComplete?.Invoke();
    }

    private IEnumerator AnimateCoinMoveRoutine(
        Transform coin,
        Vector3 targetWorldPosition,
        Action onComplete)
    {
        const string animationName =
            "CoinMove";

        AnimationStarted?.Invoke(animationName);

        Vector3 startPosition =
            coin.position;

        Vector3 controlPoint =
            (
                startPosition +
                targetWorldPosition
            ) *
            0.5f +
            Vector3.up *
            1.5f;

        Vector3 originalScale =
            coin.localScale;

        float elapsed = 0f;

        while (elapsed < longDuration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    Mathf.Max(
                        0.01f,
                        longDuration
                    )
                );

            float eased =
                EaseInOutQuad(t);

            coin.position =
                QuadraticBezier(
                    startPosition,
                    controlPoint,
                    targetWorldPosition,
                    eased
                );

            coin.localScale =
                originalScale *
                Mathf.Lerp(
                    1f,
                    0.55f,
                    EaseInQuad(t)
                );

            coin.Rotate(
                0f,
                0f,
                540f *
                Time.unscaledDeltaTime
            );

            yield return null;
        }

        coin.position =
            targetWorldPosition;

        coin.localScale =
            originalScale;

        AnimationFinished?.Invoke(animationName);
        onComplete?.Invoke();
    }

    private static IEnumerator ScaleRoutine(
        Transform target,
        Vector3 from,
        Vector3 to,
        float duration,
        Func<float,float> easing)
    {
        float safeDuration =
            Mathf.Max(
                0.01f,
                duration
            );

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

            target.localScale =
                Vector3.LerpUnclamped(
                    from,
                    to,
                    easing(t)
                );

            yield return null;
        }

        target.localScale =
            to;
    }

    private static Vector3 QuadraticBezier(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        float t)
    {
        float oneMinusT =
            1f - t;

        return
            oneMinusT *
            oneMinusT *
            a +
            2f *
            oneMinusT *
            t *
            b +
            t *
            t *
            c;
    }

    private static float EaseInQuad(
        float t)
    {
        return t * t;
    }

    private static float EaseOutQuad(
        float t)
    {
        return
            1f -
            (
                1f - t
            ) *
            (
                1f - t
            );
    }

    private static float EaseInOutQuad(
        float t)
    {
        return
            t < 0.5f
            ? 2f *
              t *
              t
            : 1f -
              Mathf.Pow(
                  -2f *
                  t +
                  2f,
                  2f
              ) /
              2f;
    }

    private static float EaseInBack(
        float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        return
            c3 *
            t *
            t *
            t -
            c1 *
            t *
            t;
    }

    private static float EaseOutBack(
        float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;

        return
            1f +
            c3 *
            Mathf.Pow(
                t - 1f,
                3f
            ) +
            c1 *
            Mathf.Pow(
                t - 1f,
                2f
            );
    }
}
