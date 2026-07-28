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
    public static readonly Color NightPlum = new Color(0.20f, 0.14f, 0.10f, 0.94f);
    public static readonly Color OrchardBrown = new Color(0.43f, 0.28f, 0.16f, 0.98f);
    public static readonly Color LeafGreen = new Color(0.25f, 0.55f, 0.31f, 1f);
    public static readonly Color AvailableBlue = new Color(0.25f, 0.48f, 0.72f, 1f);
    public static readonly Color RipeGold = new Color(0.91f, 0.70f, 0.28f, 1f);
    public static readonly Color TomatoRed = new Color(0.68f, 0.22f, 0.18f, 1f);
    public static readonly Color Cream = new Color(1f, 0.96f, 0.82f, 1f);
    public static readonly Color Parchment = new Color(0.88f, 0.78f, 0.59f, 1f);
    public static readonly Color Stone = new Color(0.72f, 0.70f, 0.64f, 1f);
    public static readonly Color Ink = new Color(0.15f, 0.10f, 0.07f, 1f);
    public static readonly Color Muted = new Color(0.48f, 0.47f, 0.43f, 0.82f);

    private static Sprite panelSprite;
    private static Sprite buttonSprite;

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
        Graphic[] graphics = FindObjectsByType<Graphic>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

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

        text.font = CinzelTypography.For(text);
        text.fontStyle = FontStyle.Normal;
        text.resizeTextForBestFit = false;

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
        shadow.effectColor = new Color(0.12f, 0.07f, 0.03f, 0.58f);
        shadow.effectDistance = new Vector2(1f, -1f);
        shadow.useGraphicAlpha = true;
    }

    private static void ThemeImage(Image image)
    {
        string objectName = image.gameObject.name.ToLowerInvariant();
        Button button = image.GetComponent<Button>();

        if (button != null)
        {
            if (IsArmoryItemOrTargetSubTab(image.gameObject.name))
                return;

            // The Play button owns a dedicated complete artwork. Do not replace
            // it with the shared brown sliced button during the runtime theme pass.
            if (image.gameObject.name == "PlayButton")
                return;

            // Keep invisible hit targets invisible when the approved artwork
            // already contains the complete button visual.
            if (image.color.a <= 0.02f)
                return;

            MainMenuButtonVisualStyle.Apply(button, image, FindButtonLabel(button));
            ColorBlock states = button.colors;
            states.normalColor = Color.white;
            states.highlightedColor = new Color(1f, 0.94f, 0.72f, 1f);
            states.selectedColor = states.highlightedColor;
            states.pressedColor = new Color(0.86f, 0.76f, 0.55f, 1f);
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
            image.sprite = GetPanelSprite();
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = objectName.Contains("card") ? Parchment : Color.white;

            Outline outline = image.GetComponent<Outline>();
            if (outline == null)
                outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.55f, 0.38f, 0.16f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;
        }
    }

    private static bool IsArmoryItemOrTargetSubTab(string objectName)
    {
        return objectName.StartsWith("character_") ||
            objectName.StartsWith("item_") ||
            objectName.StartsWith("avatar_") ||
            objectName.StartsWith("arenacard_") ||
            objectName.StartsWith("tier_") ||
            objectName.StartsWith("family_") ||
            objectName.StartsWith("skin_") ||
            objectName == "fruitssubtab" ||
            objectName == "vegetablessubtab" ||
            objectName == "mixedsubtab";
    }

    public static Sprite GetPanelSprite()
    {
        if (panelSprite != null)
            return panelSprite;

        Texture2D texture = Resources.Load<Texture2D>("Textures/UI/Theme/panel_iron_gold");
        if (texture == null)
            return null;

        float border = Mathf.Min(texture.width, texture.height) * 0.18f;
        panelSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
        panelSprite.name = "ApprovedMockupPanel_RuntimeSliced";
        return panelSprite;
    }

    public static Sprite GetButtonSprite()
    {
        if (buttonSprite != null)
            return buttonSprite;

        Texture2D texture = Resources.Load<Texture2D>("Textures/UI/Theme/button_iron_gold");
        if (texture == null)
            return GetPanelSprite();

        float horizontal = texture.width * 0.15f;
        float vertical = texture.height * 0.28f;
        buttonSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(horizontal, vertical, horizontal, vertical));
        buttonSprite.name = "ApprovedMockupButton_RuntimeSliced";
        return buttonSprite;
    }

    /// <summary>
    /// Armory cards keep their permanent equipped/locked/rarity graphics, but
    /// never render Unity's transient highlighted, selected or pressed states.
    /// </summary>
    public static void ConfigureArmoryItemButton(Button button)
    {
        if (button == null)
            return;

        button.transition = Selectable.Transition.None;
    }

    private static Text FindButtonLabel(Button button)
    {
        Text[] labels = button.GetComponentsInChildren<Text>(true);
        return labels.Length > 0 ? labels[0] : null;
    }
}
