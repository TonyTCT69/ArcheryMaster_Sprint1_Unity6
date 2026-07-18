using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Première étape de la nouvelle navigation : renomme visuellement les accès
/// principaux sans remplacer les illustrations approuvées.
/// </summary>
public sealed class MainMenuNavigationEnhancer : MonoBehaviour
{
    private MainMenuView view;
    private UnityAction statisticsAction;
    private RectTransform statisticsRect;

    public void Initialize(MainMenuView menuView, UnityAction onStatistics)
    {
        view = menuView;
        statisticsAction = onStatistics;

        if (view == null)
            return;

        AddCaption(view.ProfileRect, "PERSONNAGE");
        AddCaption(view.RewardsRect, "COLLECTION");
        CreateStatisticsButton();
    }

    private void CreateStatisticsButton()
    {
        if (view.SafeAreaRect == null || statisticsRect != null)
            return;

        GameObject go = new GameObject("StatisticsButton");
        go.transform.SetParent(view.SafeAreaRect, false);

        Image background = go.AddComponent<Image>();
        background.color = new Color(0.055f, 0.075f, 0.10f, 0.96f);

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.78f, 0.53f, 0.20f, 1f);
        outline.effectDistance = new Vector2(3f, -3f);

        statisticsRect = background.rectTransform;
        statisticsRect.anchorMin = new Vector2(0.5f, 0f);
        statisticsRect.anchorMax = new Vector2(0.5f, 0f);
        statisticsRect.pivot = new Vector2(0.5f, 0f);
        statisticsRect.sizeDelta = new Vector2(360f, 112f);
        statisticsRect.anchoredPosition = new Vector2(0f, 42f);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(statisticsAction);

        Text icon = CreateText(go.transform, "Icon", "★", 44, TextAnchor.MiddleCenter);
        icon.rectTransform.anchorMin = new Vector2(0f, 0f);
        icon.rectTransform.anchorMax = new Vector2(0.28f, 1f);
        icon.rectTransform.offsetMin = Vector2.zero;
        icon.rectTransform.offsetMax = Vector2.zero;
        icon.color = new Color(1f, 0.78f, 0.27f, 1f);

        Text label = CreateText(go.transform, "Label", "STATISTIQUES", 29, TextAnchor.MiddleCenter);
        label.rectTransform.anchorMin = new Vector2(0.25f, 0f);
        label.rectTransform.anchorMax = new Vector2(1f, 1f);
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = new Vector2(-14f, 0f);
    }

    private static void AddCaption(RectTransform target, string caption)
    {
        if (target == null || target.Find("NavigationCaption") != null)
            return;

        Text text = CreateText(target, "NavigationCaption", caption, 23, TextAnchor.MiddleCenter);
        text.rectTransform.anchorMin = new Vector2(0f, 0f);
        text.rectTransform.anchorMax = new Vector2(1f, 0f);
        text.rectTransform.pivot = new Vector2(0.5f, 1f);
        text.rectTransform.sizeDelta = new Vector2(40f, 38f);
        text.rectTransform.anchoredPosition = new Vector2(0f, -8f);

        Outline outline = text.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private static Text CreateText(Transform parent, string name, string value, int size, TextAnchor alignment)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
