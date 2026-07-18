using UnityEngine;

public sealed class MainMenuAnimator : MonoBehaviour
{
    private MainMenuView view;
    private bool entrancePlayed;
    private Vector2 parallaxCurrent;

    public void Initialize(
        MainMenuView menuView)
    {
        view =
            menuView;
    }

    public void Tick()
    {
        if (view == null ||
            view.Root == null)
        {
            return;
        }

        if (!view.Root.activeSelf)
        {
            entrancePlayed = false;

            if (view.CanvasGroup != null)
            {
                view.CanvasGroup.alpha = 1f;
                view.CanvasGroup.interactable = false;
                view.CanvasGroup.blocksRaycasts = false;
            }

            return;
        }

        if (!entrancePlayed)
        {
            entrancePlayed = true;

            StopAllCoroutines();
            StartCoroutine(
                EntranceRoutine()
            );
        }

        if (view.LoadingGroup != null &&
            view.LoadingGroup.alpha > 0.01f &&
            view.LoadingSpinnerRect != null)
        {
            view.LoadingSpinnerRect.Rotate(
                0f,
                0f,
                -220f *
                Time.unscaledDeltaTime
            );
        }

        if (view.LogoRect != null)
        {
            float pulse =
                1f +
                Mathf.Sin(
                    Time.unscaledTime *
                    1.6f
                ) *
                0.008f;

            view.LogoRect.localScale =
                Vector3.one *
                pulse;
        }

        UpdateParallax();
    }

    private void ApplyImmediateEntrance()
    {
        view.ShowLoading(
            false
        );

        if (view.LoadingSpinnerRect != null)
        {
            view.LoadingSpinnerRect.localRotation =
                Quaternion.identity;
        }

        if (view.CanvasGroup != null)
        {
            view.CanvasGroup.alpha = 1f;
            view.CanvasGroup.interactable = true;
            view.CanvasGroup.blocksRaycasts = true;
        }

        if (view.LogoRect != null)
            view.LogoRect.localScale = Vector3.one;

        if (view.PlayRect != null)
            view.PlayRect.localScale = Vector3.one;

        if (view.ProfileRect != null)
            view.ProfileRect.localScale = Vector3.one;

        if (view.SettingsRect != null)
            view.SettingsRect.localScale = Vector3.one;

        if (view.QuitRect != null)
            view.QuitRect.localScale = Vector3.one;

        if (view.RewardsRect != null)
            view.RewardsRect.localScale = Vector3.one;
    }

    public void ForceVisible()
    {
        entrancePlayed = true;
        StopAllCoroutines();

        if (view == null ||
            view.Root == null)
        {
            return;
        }

        if (!view.Root.activeSelf)
            view.Root.SetActive(true);

        ApplyImmediateEntrance();
    }

    public System.Collections.IEnumerator ExitRoutine(
        MainMenuView menuView,
        System.Action onComplete)
    {
        if (menuView == null ||
            menuView.CanvasGroup == null)
        {
            onComplete?.Invoke();
            yield break;
        }

        CanvasGroup group =
            menuView.CanvasGroup;

        group.interactable = false;
        group.blocksRaycasts = false;

        float duration = 0.16f;
        float elapsed = 0f;
        float startAlpha = group.alpha;

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration
                );

            float eased =
                t * t;

            group.alpha =
                Mathf.Lerp(
                    startAlpha,
                    0f,
                    eased
                );

            yield return null;
        }

        group.alpha = 0f;
        onComplete?.Invoke();
    }

    private System.Collections.IEnumerator EntranceRoutine()
    {
        view.ShowLoading(false);

        CanvasGroup group =
            view.CanvasGroup;

        if (group != null)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        SetScale(
            view.LogoRect,
            0.88f
        );

        SetScale(
            view.PlayRect,
            0.82f
        );

        SetScale(
            view.ProfileRect,
            0.82f
        );

        SetScale(
            view.SettingsRect,
            0.82f
        );

        SetScale(
            view.QuitRect,
            0.82f
        );

        SetScale(
            view.RewardsRect,
            0.82f
        );

        float duration = 0.34f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration
                );

            float smooth =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            float bounce =
                smooth +
                Mathf.Sin(
                    smooth *
                    Mathf.PI
                ) *
                0.055f *
                (1f - smooth);

            if (group != null)
            {
                group.alpha =
                    Mathf.Clamp01(
                        t / 0.72f
                    );
            }

            SetScale(
                view.LogoRect,
                Mathf.Lerp(
                    0.88f,
                    1f,
                    bounce
                )
            );

            AnimateButton(
                view.PlayRect,
                t,
                0.00f
            );

            AnimateButton(
                view.ProfileRect,
                t,
                0.10f
            );

            AnimateButton(
                view.RewardsRect,
                t,
                0.16f
            );

            AnimateButton(
                view.SettingsRect,
                t,
                0.22f
            );

            AnimateButton(
                view.QuitRect,
                t,
                0.28f
            );

            yield return null;
        }

        ApplyImmediateEntrance();
    }

    private static void AnimateButton(
        RectTransform rect,
        float globalT,
        float delay)
    {
        if (rect == null)
            return;

        float localT =
            Mathf.Clamp01(
                (globalT - delay) /
                Mathf.Max(
                    0.01f,
                    1f - delay
                )
            );

        float eased =
            1f -
            Mathf.Pow(
                1f - localT,
                3f
            );

        float overshoot =
            eased +
            Mathf.Sin(
                eased *
                Mathf.PI
            ) *
            0.08f *
            (1f - eased);

        SetScale(
            rect,
            Mathf.Lerp(
                0.82f,
                1f,
                overshoot
            )
        );
    }

    private static void SetScale(
        RectTransform rect,
        float scale)
    {
        if (rect != null)
        {
            rect.localScale =
                Vector3.one *
                scale;
        }
    }

    private void UpdateParallax()
    {
        if (view.BackgroundRect == null)
            return;

        Vector2 normalized =
            Vector2.zero;

        if (Input.touchCount > 0)
        {
            Vector2 touch =
                Input.GetTouch(0).position;

            normalized =
                new Vector2(
                    touch.x /
                    Mathf.Max(
                        1f,
                        Screen.width
                    ) -
                    0.5f,
                    touch.y /
                    Mathf.Max(
                        1f,
                        Screen.height
                    ) -
                    0.5f
                );
        }
        else
        {
            Vector2 mouse =
                Input.mousePosition;

            normalized =
                new Vector2(
                    mouse.x /
                    Mathf.Max(
                        1f,
                        Screen.width
                    ) -
                    0.5f,
                    mouse.y /
                    Mathf.Max(
                        1f,
                        Screen.height
                    ) -
                    0.5f
                );
        }

        Vector2 target =
            new Vector2(
                normalized.x *
                -10f,
                normalized.y *
                -5f
            );

        parallaxCurrent =
            Vector2.Lerp(
                parallaxCurrent,
                target,
                1f -
                Mathf.Exp(
                    -3.2f *
                    Time.unscaledDeltaTime
                )
            );

        float ambientDrift =
            Mathf.Sin(
                Time.unscaledTime *
                0.10f
            ) *
            2f;

        view.BackgroundRect.anchoredPosition =
            new Vector2(
                parallaxCurrent.x +
                ambientDrift,
                parallaxCurrent.y
            );
    }
}
