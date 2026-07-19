using UnityEngine;
using UnityEngine.UI;

public static class RetroGUI
{
    private static Font runtimeFont;
    private static bool initialized;

    private static readonly Color OutlineColor =
        new Color(
            0.035f,
            0.012f,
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

/// <summary>
/// Reuses the approved main-menu button artwork and visual states without
/// changing any button action, navigation, label, or interactable state.
/// </summary>
public static class MainMenuButtonVisualStyle
{
    private const string TexturePath =
        "Textures/Menu/CenterNavigationButton";

    private static Sprite slicedSprite;

    public static void Apply(Button button, Image background, Text label = null)
    {
        if (button == null || background == null)
            return;

        background.sprite = GetSlicedSprite();
        background.type = Image.Type.Sliced;
        background.fillCenter = true;
        background.pixelsPerUnitMultiplier = 1f;
        background.color = Color.white;

        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.82f, 1f, 0.58f, 1f);
        colors.pressedColor = new Color(0.64f, 0.80f, 0.38f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.47f, 0.43f, 0.37f, 0.78f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        if (button.GetComponent<MainMenuPressFeedback>() == null)
        {
            MainMenuPressFeedback feedback =
                button.gameObject.AddComponent<MainMenuPressFeedback>();
            feedback.Target = background.rectTransform;
        }

        if (label != null)
            ApplyLabel(label);
    }

    public static void ApplyLabel(Text label)
    {
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.91f, 0.66f, 1f);

        Shadow shadow = label.GetComponent<Shadow>();
        if (shadow == null)
            shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2f, -3f);
        shadow.useGraphicAlpha = true;

        Outline outline = label.GetComponent<Outline>();
        if (outline == null)
            outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.035f, 0.012f, 0.025f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;
    }

    private static Sprite GetSlicedSprite()
    {
        if (slicedSprite != null)
            return slicedSprite;

        Texture2D texture = Resources.Load<Texture2D>(TexturePath);
        if (texture == null)
            return null;

        float horizontalBorder = Mathf.Min(150f, texture.width * 0.22f);
        float verticalBorder = Mathf.Min(72f, texture.height * 0.24f);
        slicedSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(
                horizontalBorder,
                verticalBorder,
                horizontalBorder,
                verticalBorder));
        slicedSprite.name = "CenterNavigationButton_RuntimeSliced";
        return slicedSprite;
    }
}
