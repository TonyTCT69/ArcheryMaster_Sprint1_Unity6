using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Builds the main navigation column.
/// </summary>
public sealed class MainMenuCenterNavigation : MonoBehaviour
{
    private MainMenuView view;
    private RectTransform columnRect;
    private Texture2D buttonTexture;
    private Texture2D playButtonTexture;
    private RectTransform shopButtonRect;
    private RectTransform settingsButtonRect;
    private Vector2 lastScreenSize;

    public void Initialize(
        MainMenuView menuView,
        UnityAction onPlay,
        UnityAction onCharacters,
        UnityAction onLeaderboard,
        UnityAction onSettings,
        UnityAction onQuit)
    {
        view = menuView;

        if (view == null || view.SafeAreaRect == null)
            return;

        buttonTexture = Resources.Load<Texture2D>(
            "Textures/UI/Theme/button_iron_gold"
        );
        playButtonTexture = Resources.Load<Texture2D>(
            "Textures/UI/Theme/button_play_logo_frame"
        );

        CreateColumn();
        CreateNavigationButton("PlayButton", "JOUER", onPlay);
        CreateNavigationButton("LeaderboardButton", "CLASSEMENT", onLeaderboard);
        CreateNavigationButton("QuitButton", "QUITTER", onQuit);
        CreateShopButton(onCharacters);
        CreateSettingsButton(onSettings);
        UpdateResponsiveLayout(true);
    }

    private void CreateShopButton(UnityAction action)
    {
        GameObject go = new GameObject("ShopCrossbowIconButton");
        go.transform.SetParent(view.SafeAreaRect, false);

        Image background = go.AddComponent<Image>();
        background.sprite = Resources.Load<Sprite>(
            "Textures/UI/Theme/button_iron_gold"
        );
        background.type = Image.Type.Sliced;
        background.color = Color.white;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.78f, 1f);
        colors.pressedColor = new Color(0.78f, 0.70f, 0.58f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(action);

        shopButtonRect = background.rectTransform;
        shopButtonRect.anchorMin = new Vector2(1f, 1f);
        shopButtonRect.anchorMax = new Vector2(1f, 1f);
        shopButtonRect.pivot = new Vector2(1f, 1f);
        shopButtonRect.sizeDelta = new Vector2(164f, 164f);

        MainMenuPressFeedback feedback = go.AddComponent<MainMenuPressFeedback>();
        feedback.Target = shopButtonRect;

        GameObject iconObject = new GameObject("CrossbowIcon");
        iconObject.transform.SetParent(go.transform, false);
        RawImage icon = iconObject.AddComponent<RawImage>();
        icon.texture = Resources.Load<Texture2D>(
            "Textures/UI/Icons/icon_shop_crossbow"
        );
        icon.raycastTarget = false;

        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(20f, 32f);
        iconRect.offsetMax = new Vector2(-20f, -8f);

        GameObject labelObject = new GameObject("ShopLabel");
        labelObject.transform.SetParent(go.transform, false);
        Text label = labelObject.AddComponent<Text>();
        label.text = "ÉCHOPPE";
        label.font = CinzelTypography.SemiBold;
        label.fontSize = 19;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.88f, 0.58f, 1f);
        label.raycastTarget = false;

        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.sizeDelta = new Vector2(0f, 28f);
        labelRect.anchoredPosition = Vector2.zero;
    }

    private void CreateSettingsButton(UnityAction action)
    {
        GameObject go = new GameObject("SettingsIconButton");
        go.transform.SetParent(view.SafeAreaRect, false);

        Image background = go.AddComponent<Image>();
        background.sprite = Resources.Load<Sprite>(
            "Textures/UI/Theme/button_iron_gold"
        );
        background.type = Image.Type.Sliced;
        background.color = Color.white;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.94f, 0.78f, 1f);
        colors.pressedColor = new Color(0.78f, 0.70f, 0.58f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(action);

        settingsButtonRect = background.rectTransform;
        settingsButtonRect.anchorMin = new Vector2(1f, 1f);
        settingsButtonRect.anchorMax = new Vector2(1f, 1f);
        settingsButtonRect.pivot = new Vector2(1f, 1f);
        settingsButtonRect.sizeDelta = new Vector2(82f, 82f);

        MainMenuPressFeedback feedback = go.AddComponent<MainMenuPressFeedback>();
        feedback.Target = settingsButtonRect;

        GameObject iconObject = new GameObject("SettingsIcon");
        iconObject.transform.SetParent(go.transform, false);
        RawImage icon = iconObject.AddComponent<RawImage>();
        icon.texture = Resources.Load<Texture2D>(
            "Textures/UI/Icons/icon_settings"
        );
        icon.raycastTarget = false;

        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(15f, 15f);
        iconRect.offsetMax = new Vector2(-15f, -15f);
    }

    private void Update()
    {
        UpdateResponsiveLayout(false);
    }

    private void CreateColumn()
    {
        GameObject column = new GameObject("CenterNavigationColumn");
        column.transform.SetParent(view.SafeAreaRect, false);

        columnRect = column.AddComponent<RectTransform>();
        columnRect.anchorMin = new Vector2(0.5f, 0.5f);
        columnRect.anchorMax = new Vector2(0.5f, 0.5f);
        columnRect.pivot = new Vector2(0.5f, 0.5f);

        VerticalLayoutGroup layout = column.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        layout.spacing = 6f;
        layout.padding = new RectOffset(0, 0, 0, 0);
    }

    private void CreateNavigationButton(
        string name,
        string label,
        UnityAction action)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(columnRect, false);

        RawImage background = go.AddComponent<RawImage>();
        background.texture = name == "PlayButton"
            ? Texture2D.whiteTexture
            : buttonTexture;
        background.color = name == "PlayButton"
            ? new Color(0.502f, 0.388f, 0.153f, 1f)
            : Color.white;
        background.raycastTarget = true;

        LayoutElement size = go.AddComponent<LayoutElement>();
        size.minWidth = 640f;
        size.preferredWidth = 640f;
        size.minHeight = 100f;
        size.preferredHeight = 100f;
        size.flexibleWidth = 0f;
        size.flexibleHeight = 0f;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        bool isPlayButton = name == "PlayButton";
        ColorBlock colors = button.colors;
        colors.normalColor = isPlayButton
            ? Color.white
            : Color.white;
        colors.highlightedColor = isPlayButton
            ? new Color(1.22f, 1.22f, 1.22f, 1f)
            : new Color(1f, 0.94f, 0.78f, 1f);
        colors.pressedColor = isPlayButton
            ? new Color(0.72f, 0.72f, 0.72f, 1f)
            : new Color(0.78f, 0.70f, 0.58f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = isPlayButton
            ? new Color(0.48f, 0.48f, 0.48f, 0.72f)
            : new Color(0.45f, 0.45f, 0.45f, 0.7f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = isPlayButton ? 0.12f : 0.08f;
        button.colors = colors;
        button.onClick.AddListener(action);

        if (isPlayButton)
        {
            GameObject goldFiletObject = new GameObject("GoldInnerFilet");
            goldFiletObject.transform.SetParent(go.transform, false);
            Image goldFilet = goldFiletObject.AddComponent<Image>();
            goldFilet.color = new Color(0.941f, 0.843f, 0.510f, 1f);
            goldFilet.raycastTarget = false;
            RectTransform goldRect = goldFilet.rectTransform;
            goldRect.anchorMin = Vector2.zero;
            goldRect.anchorMax = Vector2.one;
            goldRect.offsetMin = new Vector2(3f, 3f);
            goldRect.offsetMax = new Vector2(-3f, -3f);

            GameObject junglePanelObject = new GameObject("JunglePanel");
            junglePanelObject.transform.SetParent(go.transform, false);
            Image junglePanel = junglePanelObject.AddComponent<Image>();
            junglePanel.color = new Color(0.071f, 0.239f, 0.169f, 1f);
            junglePanel.raycastTarget = false;
            RectTransform jungleRect = junglePanel.rectTransform;
            jungleRect.anchorMin = Vector2.zero;
            jungleRect.anchorMax = Vector2.one;
            jungleRect.offsetMin = new Vector2(7f, 7f);
            jungleRect.offsetMax = new Vector2(-7f, -7f);
            button.targetGraphic = junglePanel;

            GameObject reliefObject = new GameObject("JungleRelief");
            reliefObject.transform.SetParent(junglePanelObject.transform, false);
            Image relief = reliefObject.AddComponent<Image>();
            relief.color = new Color(0.18f, 0.44f, 0.29f, 0.22f);
            relief.raycastTarget = false;
            RectTransform reliefRect = relief.rectTransform;
            reliefRect.anchorMin = new Vector2(0.18f, 0.18f);
            reliefRect.anchorMax = new Vector2(0.82f, 0.82f);
            reliefRect.offsetMin = Vector2.zero;
            reliefRect.offsetMax = Vector2.zero;
        }

        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;

        MainMenuPressFeedback feedback = go.AddComponent<MainMenuPressFeedback>();
        feedback.Target = background.rectTransform;

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(go.transform, false);

        Text text = labelObject.AddComponent<Text>();
        text.text = label;
        text.font = CinzelTypography.SemiBold;
        text.fontSize = name == "PlayButton" ? 52 : 38;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = isPlayButton
            ? new Color(0.941f, 0.843f, 0.510f, 1f)
            : new Color(1f, 0.88f, 0.58f, 1f);
        text.raycastTarget = false;

        Shadow shadow = labelObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2f, -3f);
        shadow.useGraphicAlpha = true;

        Outline outline = labelObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.16f, 0.07f, 0.015f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        outline.useGraphicAlpha = true;

        RectTransform labelRect = text.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(44f, 10f);
        labelRect.offsetMax = new Vector2(-44f, -10f);
    }

    private void UpdateResponsiveLayout(bool force)
    {
        if (columnRect == null)
            return;

        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        if (!force && screenSize == lastScreenSize)
            return;

        lastScreenSize = screenSize;

        float aspect = Screen.height > 0
            ? Screen.width / (float)Screen.height
            : 16f / 9f;

        float width = aspect >= 2f ? 680f : aspect <= 1.7f ? 580f : 640f;
        float height = aspect >= 2f ? 96f : 100f;
        // Le bouton Jouer conserve sa hauteur double, mais sa largeur actuelle
        // est divisée exactement par deux (2 * width -> width).
        float playWidth = width;
        float playHeight = height * 2f;
        float spacing = 12f;
        float columnHeight = playHeight + height * 2f + spacing * 2f;

        columnRect.sizeDelta = new Vector2(playWidth, columnHeight);
        columnRect.anchoredPosition = new Vector2(0f, -140f);

        VerticalLayoutGroup layout = columnRect.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
            layout.spacing = spacing;

        for (int i = 0; i < columnRect.childCount; i++)
        {
            LayoutElement element = columnRect.GetChild(i).GetComponent<LayoutElement>();
            if (element == null)
                continue;

            bool isPlay = columnRect.GetChild(i).name == "PlayButton";
            element.minWidth = isPlay ? playWidth : width;
            element.preferredWidth = isPlay ? playWidth : width;
            element.minHeight = isPlay ? playHeight : height;
            element.preferredHeight = isPlay ? playHeight : height;
        }

        // CanvasScaler already handles physical resolution. The safe-area parent
        // and aspect-specific dimensions keep the column stable across devices.
        columnRect.localScale = Vector3.one;

        if (settingsButtonRect != null)
        {
            float settingsScale = aspect <= 1.65f ? 0.84f : 1f;
            settingsButtonRect.localScale = Vector3.one * settingsScale;
            settingsButtonRect.anchoredPosition = new Vector2(-32f, -132f);
        }

        if (shopButtonRect != null)
        {
            float shopScale = aspect <= 1.65f ? 0.84f : 1f;
            shopButtonRect.localScale = Vector3.one * shopScale;
            shopButtonRect.anchoredPosition = new Vector2(-132f, -132f);
        }
    }
}
