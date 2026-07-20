using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Shared pointer, touch and Submit feedback for the game's Selectables.
/// Selection/equipped/locked visuals remain owned by their existing views.
/// </summary>
public sealed class MainMenuPressFeedback : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerExitHandler,
    ISubmitHandler
{
    public const float PressedScale = 0.96f;
    public const float PressDuration = 0.08f;
    public const float ReleaseDuration = 0.10f;

    public RectTransform Target;

    private Vector3 originalScale = Vector3.one;
    private Selectable selectable;
    private Button button;
    private Coroutine animationRoutine;

    private void Awake()
    {
        if (Target == null)
            Target = transform as RectTransform;

        selectable = GetComponent<Selectable>();
        button = selectable as Button;
        CaptureOriginalScale();
    }

    private void OnEnable()
    {
        CaptureOriginalScale();

        if (button != null)
            button.onClick.AddListener(PlayValidationSound);
    }

    private void OnDisable()
    {
        if (button != null)
            button.onClick.RemoveListener(PlayValidationSound);

        StopAnimationAndRestore();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && IsInteractable())
            AnimateTo(originalScale * PressedScale, PressDuration);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        RestoreAnimated();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        RestoreAnimated();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (IsInteractable())
        {
            if (animationRoutine != null)
                StopCoroutine(animationRoutine);

            animationRoutine = StartCoroutine(AnimateSubmit());
        }
    }

    private IEnumerator AnimateSubmit()
    {
        yield return AnimateScale(originalScale * PressedScale, PressDuration);
        yield return AnimateScale(originalScale, ReleaseDuration);
        animationRoutine = null;
    }

    private void PlayValidationSound()
    {
        if (IsInteractable())
            UIInteractionAudio.PlayClickOnce();
    }

    private bool IsInteractable()
    {
        return isActiveAndEnabled &&
            (selectable == null || selectable.IsInteractable());
    }

    private void CaptureOriginalScale()
    {
        if (Target != null)
            originalScale = Target.localScale;
    }

    private void RestoreAnimated()
    {
        if (Target != null)
            AnimateTo(originalScale, ReleaseDuration);
    }

    private void AnimateTo(Vector3 destination, float duration)
    {
        if (Target == null)
            return;

        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = StartCoroutine(AnimateAndClear(destination, duration));
    }

    private IEnumerator AnimateAndClear(Vector3 destination, float duration)
    {
        yield return AnimateScale(destination, duration);
        animationRoutine = null;
    }

    private IEnumerator AnimateScale(Vector3 destination, float duration)
    {
        Vector3 start = Target.localScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            Target.localScale = Vector3.LerpUnclamped(start, destination, t);
            yield return null;
        }

        Target.localScale = destination;
    }

    private void StopAnimationAndRestore()
    {
        if (animationRoutine != null)
        {
            StopCoroutine(animationRoutine);
            animationRoutine = null;
        }

        if (Target != null)
            Target.localScale = originalScale;
    }
}

/// <summary>Prevents overlapping standard click sounds in the same frame.</summary>
public static class UIInteractionAudio
{
    private static int lastPlayedFrame = -1;

    public static void PlayClickOnce()
    {
        if (lastPlayedFrame == Time.frameCount)
            return;

        lastPlayedFrame = Time.frameCount;

        if (AudioController.Instance != null)
            AudioController.Instance.PlayClick();
        else if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClick();
    }
}
