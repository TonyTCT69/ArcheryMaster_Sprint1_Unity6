using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public sealed class PlayButtonAlphaRaycastFilter :
    MonoBehaviour,
    ICanvasRaycastFilter
{
    private const float MinimumVisibleAlpha = 1f / 255f;
    private RawImage image;

    private void Awake()
    {
        image = GetComponent<RawImage>();
    }

    public bool IsRaycastLocationValid(
        Vector2 screenPoint,
        Camera eventCamera)
    {
        if (image == null)
            image = GetComponent<RawImage>();

        RectTransform rect = image.rectTransform;
        Vector2 localPoint;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect,
                screenPoint,
                eventCamera,
                out localPoint))
        {
            return false;
        }

        Rect localRect = rect.rect;
        Vector2 normalized = new Vector2(
            Mathf.InverseLerp(localRect.xMin, localRect.xMax, localPoint.x),
            Mathf.InverseLerp(localRect.yMin, localRect.yMax, localPoint.y));

        return IsOpaqueAtNormalizedPosition(
            image.texture as Texture2D,
            image.uvRect,
            normalized);
    }

    public static bool IsOpaqueAtNormalizedPosition(
        Texture2D texture,
        Rect uvRect,
        Vector2 normalized)
    {
        if (texture == null ||
            normalized.x < 0f || normalized.x > 1f ||
            normalized.y < 0f || normalized.y > 1f)
        {
            return false;
        }

        float u = Mathf.Lerp(uvRect.xMin, uvRect.xMax, normalized.x);
        float v = Mathf.Lerp(uvRect.yMin, uvRect.yMax, normalized.y);
        return texture.GetPixelBilinear(u, v).a >= MinimumVisibleAlpha;
    }
}
