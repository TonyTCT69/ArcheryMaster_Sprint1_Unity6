using UnityEngine;

public sealed class MainMenuPressFeedback : MonoBehaviour
{
    public RectTransform Target;

    private Vector3 originalScale = Vector3.one;
    private Vector3 desiredScale = Vector3.one;
    private Canvas parentCanvas;
    private bool wasPressed;

    private void Awake()
    {
        if (Target == null)
            Target = transform as RectTransform;

        if (Target != null)
            originalScale = Target.localScale;

        parentCanvas = GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        desiredScale = originalScale;

        if (Target != null)
            Target.localScale = originalScale;
    }

    private void Update()
    {
        if (Target == null)
            return;

        bool pressed =
            IsPointerHeldInside();

        if (wasPressed &&
            !pressed)
        {
            Target.localScale =
                originalScale *
                1.025f;
        }

        wasPressed =
            pressed;

        desiredScale =
            pressed
            ? originalScale *
              0.90f
            : originalScale;

        Target.localScale =
            Vector3.Lerp(
                Target.localScale,
                desiredScale,
                1f - Mathf.Exp(-22f * Time.unscaledDeltaTime)
            );
    }

    private bool IsPointerHeldInside()
    {
        Vector2 pointerPosition;

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Ended ||
                touch.phase == TouchPhase.Canceled)
                return false;

            pointerPosition = touch.position;
        }
        else
        {
            if (!Input.GetMouseButton(0))
                return false;

            pointerPosition = Input.mousePosition;
        }

        Camera eventCamera =
            parentCanvas != null &&
            parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? parentCanvas.worldCamera
            : null;

        return RectTransformUtility.RectangleContainsScreenPoint(
            Target,
            pointerPosition,
            eventCamera
        );
    }

    private void OnDisable()
    {
        if (Target != null)
            Target.localScale = originalScale;
    }
}
