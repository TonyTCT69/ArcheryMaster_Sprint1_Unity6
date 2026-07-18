using UnityEngine;

public static class RetroGUI
{
    private static Font runtimeFont;
    private static bool initialized;

    private static readonly Color OutlineColor =
        new Color(
            0.07f,
            0.045f,
            0.025f,
            1f
        );

    private static readonly Color ShadowColor =
        new Color(
            0f,
            0f,
            0f,
            0.72f
        );

    public static void EnsureInitialized()
    {
        if (initialized)
            return;

        runtimeFont =
            Resources.GetBuiltinResource<Font>(
                "LegacyRuntime.ttf"
            );

        initialized = true;
    }

    public static GUIStyle CreateStyle(
        int fontSize,
        TextAnchor alignment,
        Color textColor)
    {
        EnsureInitialized();

        GUIStyle style =
            new GUIStyle(
                GUI.skin.label
            );

        style.font =
            runtimeFont;

        style.fontSize =
            QuantizeFontSize(
                fontSize
            );

        style.fontStyle =
            FontStyle.Bold;

        style.alignment =
            alignment;

        style.normal.textColor =
            textColor;

        style.wordWrap = true;
        style.clipping =
            TextClipping.Clip;

        return style;
    }

    public static void Label(
        Rect rect,
        string text,
        GUIStyle style)
    {
        Label(
            rect,
            new GUIContent(text),
            style
        );
    }

    public static void Label(
        Rect rect,
        GUIContent content,
        GUIStyle style)
    {
        EnsureInitialized();

        if (style == null)
            style = CreateStyle(
                24,
                TextAnchor.MiddleCenter,
                Color.white
            );

        GUIStyle retroStyle =
            new GUIStyle(style);

        retroStyle.font =
            runtimeFont;

        retroStyle.fontSize =
            QuantizeFontSize(
                retroStyle.fontSize
            );

        retroStyle.fontStyle =
            FontStyle.Bold;

        Color originalColor =
            retroStyle.normal.textColor;

        float outline =
            Mathf.Clamp(
                retroStyle.fontSize *
                0.055f,
                1f,
                4f
            );

        float shadow =
            Mathf.Clamp(
                retroStyle.fontSize *
                0.075f,
                2f,
                6f
            );

        retroStyle.normal.textColor =
            ShadowColor;

        GUI.Label(
            Offset(
                rect,
                shadow,
                shadow
            ),
            content,
            retroStyle
        );

        retroStyle.normal.textColor =
            OutlineColor;

        GUI.Label(
            Offset(rect,-outline,0f),
            content,
            retroStyle
        );

        GUI.Label(
            Offset(rect,outline,0f),
            content,
            retroStyle
        );

        GUI.Label(
            Offset(rect,0f,-outline),
            content,
            retroStyle
        );

        GUI.Label(
            Offset(rect,0f,outline),
            content,
            retroStyle
        );

        retroStyle.normal.textColor =
            originalColor;

        GUI.Label(
            rect,
            content,
            retroStyle
        );
    }

    private static Rect Offset(
        Rect rect,
        float x,
        float y)
    {
        rect.x +=
            Mathf.Round(x);

        rect.y +=
            Mathf.Round(y);

        return rect;
    }

    private static int QuantizeFontSize(
        int size)
    {
        size =
            Mathf.Max(
                8,
                size
            );

        return Mathf.Max(
            8,
            Mathf.RoundToInt(
                size / 2f
            ) * 2
        );
    }
}
