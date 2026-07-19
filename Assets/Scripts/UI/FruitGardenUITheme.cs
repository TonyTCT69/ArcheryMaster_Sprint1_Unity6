using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared visual pass for the runtime-built uGUI screens. It deliberately
/// leaves hierarchy, labels, navigation and UnityEvents untouched.
/// </summary>
[DisallowMultipleComponent]
public sealed class FruitGardenUITheme : MonoBehaviour
{
    public static readonly Color NightPlum = new Color(0.075f, 0.045f, 0.075f, 0.98f);
    public static readonly Color OrchardBrown = new Color(0.16f, 0.075f, 0.025f, 0.98f);
    public static readonly Color LeafGreen = new Color(0.42f, 0.68f, 0.15f, 1f);
    public static readonly Color RipeGold = new Color(1f, 0.72f, 0.18f, 1f);
    public static readonly Color TomatoRed = new Color(0.78f, 0.18f, 0.10f, 1f);
    public static readonly Color Cream = new Color(1f, 0.91f, 0.66f, 1f);
    public static readonly Color Muted = new Color(0.47f, 0.43f, 0.37f, 0.78f);

    private readonly HashSet<Graphic> themed = new HashSet<Graphic>();
    private float nextRefresh;

    private void Awake()
    {
        gameObject.hideFlags = HideFlags.DontSave;
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextRefresh)
            return;

        nextRefresh = Time.unscaledTime + 0.2f;
        ApplyToNewGraphics();
    }

    private void ApplyToNewGraphics()
    {
        Graphic[] graphics = FindObjectsByType<Graphic>(FindObjectsInactive.Include);

        for (int i = 0; i < graphics.Length; i++)
        {
            Graphic graphic = graphics[i];
            if (graphic == null || !themed.Add(graphic))
                continue;

            Text text = graphic as Text;
            if (text != null)
            {
                ThemeText(text);
                continue;
            }

            Image image = graphic as Image;
            if (image != null)
                ThemeImage(image);
        }
    }

    private static void ThemeText(Text text)
    {
        // Transparent labels are intentional hit/layout proxies over recent
        // menu artworks. Restyling them would reveal the legacy layer twice.
        if (text.color.a <= 0.01f)
            return;

        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontStyle = FontStyle.Bold;

        string objectName = text.gameObject.name.ToLowerInvariant();
        if (objectName.Contains("title") || objectName.Contains("header"))
            text.color = RipeGold;
        else if (objectName.Contains("hint") || objectName.Contains("subtitle"))
            text.color = new Color(0.80f, 0.82f, 0.61f, 1f);
        else if (!objectName.Contains("value") && !objectName.Contains("coin"))
            text.color = Cream;

        Shadow shadow = text.GetComponent<Shadow>();
        if (shadow == null)
            shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.035f, 0.012f, 0.025f, 0.88f);
        shadow.effectDistance = new Vector2(2f, -3f);
        shadow.useGraphicAlpha = true;
    }

    private static void ThemeImage(Image image)
    {
        string objectName = image.gameObject.name.ToLowerInvariant();
        Button button = image.GetComponent<Button>();

        if (button != null)
        {
            // Keep invisible hit targets invisible when the approved artwork
            // already contains the complete button visual.
            if (image.color.a <= 0.02f)
                return;

            MainMenuButtonVisualStyle.Apply(button, image, FindButtonLabel(button));
            ColorBlock states = button.colors;
            states.normalColor = Color.white;
            states.highlightedColor = new Color(0.82f, 1f, 0.58f, 1f);
            states.selectedColor = states.highlightedColor;
            states.pressedColor = new Color(0.64f, 0.80f, 0.38f, 1f);
            states.disabledColor = Muted;
            states.fadeDuration = 0.08f;
            button.colors = states;

            if (objectName.Contains("quit") || objectName.Contains("danger") ||
                objectName.Contains("delete") || objectName.Contains("confirmquit"))
                image.color = new Color(1f, 0.72f, 0.66f, 1f);
            return;
        }

        // Preserve artwork, icons, progress fills and gameplay HUD imagery.
        if (image.sprite != null || objectName.Contains("icon") ||
            objectName.Contains("fill") || objectName.Contains("overlay") ||
            objectName.Contains("dim") || objectName.Contains("background"))
            return;

        if (objectName.Contains("panel") || objectName.Contains("card") ||
            objectName.Contains("toolbar") || objectName.Contains("row"))
        {
            image.color = objectName.Contains("card")
                ? new Color(0.18f, 0.095f, 0.055f, 0.98f)
                : OrchardBrown;

            Outline outline = image.GetComponent<Outline>();
            if (outline == null)
                outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(RipeGold.r, RipeGold.g, RipeGold.b, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
        }
    }

    private static Text FindButtonLabel(Button button)
    {
        Text[] labels = button.GetComponentsInChildren<Text>(true);
        return labels.Length > 0 ? labels[0] : null;
    }
}
