using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Provides the single Cinzel family used by every runtime UI text element.
/// </summary>
public static class CinzelTypography
{
    private const string FontRoot = "Fonts/Cinzel/";

    private static Font regular;
    private static Font medium;
    private static Font semiBold;
    private static Font bold;

    public static Font Regular => Load(ref regular, "Cinzel-Regular");
    public static Font Medium => Load(ref medium, "Cinzel-Medium");
    public static Font SemiBold => Load(ref semiBold, "Cinzel-SemiBold");
    public static Font Bold => Load(ref bold, "Cinzel-Bold");

    public static Font For(Text text)
    {
        if (text == null)
            return Regular;

        string objectName = text.gameObject.name.ToLowerInvariant();
        if (objectName.Contains("title") || objectName.Contains("heading"))
            return Bold;

        if (objectName.Contains("subtitle") || objectName.Contains("description"))
            return Medium;

        if (text.GetComponentInParent<Button>() != null)
            return SemiBold;

        return text.fontStyle == FontStyle.Bold ||
               text.fontStyle == FontStyle.BoldAndItalic
            ? Bold
            : Regular;
    }

    private static Font Load(ref Font cache, string resourceName)
    {
        if (cache == null)
            cache = Resources.Load<Font>(FontRoot + resourceName);

        return cache;
    }
}
