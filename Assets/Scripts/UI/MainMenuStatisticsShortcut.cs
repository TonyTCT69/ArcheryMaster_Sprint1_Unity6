using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Petite entrée secondaire vers les statistiques, séparée de la navigation
/// principale afin de conserver la hiérarchie visuelle du menu.
/// </summary>
public sealed class MainMenuStatisticsShortcut : MonoBehaviour
{
    private const float ButtonSize = 82f;

    private MainMenuView view;
    private RectTransform buttonRect;
    private Vector2 lastScreenSize;

    public void Initialize(MainMenuView menuView, UnityAction onClick)
    {
        view = menuView;

        if (view == null || view.SafeAreaRect == null)
            return;

        GameObject buttonObject = new GameObject("StatisticsIconButton");
        buttonObject.transform.SetParent(view.SafeAreaRect, false);

        Image background = buttonObject.AddComponent<Image>();
        background.color = new Color(0.20f, 0.105f, 0.035f, 0.96f);

        Outline border = buttonObject.AddComponent<Outline>();
        border.effectColor = new Color(0.92f, 0.63f, 0.16f, 1f);
        border.effectDistance = new Vector2(2f, -2f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.92f, 0.66f, 1f);
        colors.pressedColor = new Color(0.72f, 0.62f, 0.48f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        buttonRect = background.rectTransform;
        buttonRect.anchorMin = new Vector2(0f, 1f);
        buttonRect.anchorMax = new Vector2(0f, 1f);
        buttonRect.pivot = new Vector2(0f, 1f);
        buttonRect.sizeDelta = Vector2.one * ButtonSize;

        MainMenuPressFeedback feedback =
            buttonObject.AddComponent<MainMenuPressFeedback>();
        feedback.Target = buttonRect;

        GameObject iconObject = new GameObject("StatisticsIcon");
        iconObject.transform.SetParent(buttonObject.transform, false);

        RawImage icon = iconObject.AddComponent<RawImage>();
        icon.texture = Resources.Load<Texture2D>(
            "Textures/UI/Icons/icon_achievements"
        );
        icon.raycastTarget = false;

        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(13f, 13f);
        iconRect.offsetMax = new Vector2(-13f, -13f);

        UpdateResponsiveLayout(true);
    }

    private void Update()
    {
        UpdateResponsiveLayout(false);
    }

    private void UpdateResponsiveLayout(bool force)
    {
        if (buttonRect == null)
            return;

        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        if (!force && screenSize == lastScreenSize)
            return;

        lastScreenSize = screenSize;

        float aspect = Screen.height > 0
            ? Screen.width / (float)Screen.height
            : 16f / 9f;

        float scale = aspect <= 1.65f ? 0.84f : 1f;
        buttonRect.localScale = Vector3.one * scale;
        buttonRect.anchoredPosition = new Vector2(32f, -164f);
    }
}
