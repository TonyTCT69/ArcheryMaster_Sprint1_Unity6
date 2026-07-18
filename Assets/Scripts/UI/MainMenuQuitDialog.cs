using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuQuitDialog : MonoBehaviour
{
    public bool IsOpen
    {
        get;
        private set;
    }

    private MainMenuView view;
    private System.Action onConfirm;

    private GameObject root;
    private CanvasGroup group;
    private RectTransform panelRect;
    private RectTransform cancelRect;
    private RectTransform confirmRect;

    private bool animating;

    public void Initialize(
        MainMenuView menuView,
        System.Action confirmAction)
    {
        view =
            menuView;

        onConfirm =
            confirmAction;

        Build();
    }

    public void Open()
    {
        if (root == null ||
            IsOpen)
        {
            return;
        }

        IsOpen = true;
        root.SetActive(true);

        StopAllCoroutines();
        StartCoroutine(
            AnimateOpen()
        );
    }

    public void Close()
    {
        if (root == null ||
            !IsOpen)
        {
            return;
        }

        StopAllCoroutines();
        StartCoroutine(
            AnimateClose()
        );
    }

    private void Build()
    {
        if (view == null ||
            view.Root == null)
        {
            return;
        }

        root =
            new GameObject(
                "QuitApplicationDialog"
            );

        root.transform.SetParent(
            view.Root.transform,
            false
        );

        Image dimmer =
            root.AddComponent<
                Image
            >();

        dimmer.color =
            new Color(
                0f,
                0f,
                0f,
                0.72f
            );

        dimmer.raycastTarget =
            true;

        Stretch(
            dimmer.rectTransform
        );

        group =
            root.AddComponent<
                CanvasGroup
            >();

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        GameObject panel =
            new GameObject(
                "Panel"
            );

        panel.transform.SetParent(
            root.transform,
            false
        );

        Image panelImage =
            panel.AddComponent<
                Image
            >();

        panelImage.color =
            new Color(
                0.12f,
                0.15f,
                0.19f,
                0.98f
            );

        panelRect =
            panelImage.rectTransform;

        panelRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.sizeDelta =
            new Vector2(
                780f,
                480f
            );

        Outline border =
            panel.AddComponent<
                Outline
            >();

        border.effectColor =
            new Color(
                0.72f,
                0.48f,
                0.20f,
                1f
            );

        border.effectDistance =
            new Vector2(
                3f,
                -3f
            );

        CreateText(
            panel.transform,
            "Title",
            "QUITTER LE JEU ?",
            42,
            FontStyle.Bold,
            new Vector2(
                0f,
                130f
            ),
            new Vector2(
                650f,
                80f
            ),
            new Color(
                1f,
                0.82f,
                0.30f,
                1f
            )
        );

        CreateText(
            panel.transform,
            "Message",
            "VOULEZ-VOUS VRAIMENT FERMER\nARCHERY MASTER ?",
            27,
            FontStyle.Normal,
            new Vector2(
                0f,
                30f
            ),
            new Vector2(
                650f,
                120f
            ),
            Color.white
        );

        cancelRect =
            CreateButton(
                panel.transform,
                "CancelButton",
                "ANNULER",
                new Vector2(
                    -185f,
                    -135f
                ),
                new Vector2(
                    300f,
                    100f
                ),
                new Color(
                    0.12f,
                    0.42f,
                    0.22f,
                    1f
                ),
                HandleCancel
            );

        confirmRect =
            CreateButton(
                panel.transform,
                "ConfirmButton",
                "QUITTER",
                new Vector2(
                    185f,
                    -135f
                ),
                new Vector2(
                    300f,
                    100f
                ),
                new Color(
                    0.62f,
                    0.14f,
                    0.12f,
                    1f
                ),
                HandleConfirm
            );

        root.SetActive(
            false
        );
    }

    private void HandleCancel()
    {
        PlayClick();
        Close();
    }

    private void HandleConfirm()
    {
        if (animating)
            return;

        onConfirm?.Invoke();
    }

    private System.Collections.IEnumerator AnimateOpen()
    {
        animating = true;

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = true;

        panelRect.localScale =
            Vector3.one *
            0.88f;

        float duration =
            0.18f;

        float elapsed =
            0f;

        while (elapsed <
               duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    duration
                );

            float eased =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            group.alpha =
                eased;

            panelRect.localScale =
                Vector3.one *
                Mathf.Lerp(
                    0.88f,
                    1f,
                    eased
                );

            yield return null;
        }

        panelRect.localScale =
            Vector3.one;

        group.alpha = 1f;
        group.interactable = true;
        animating = false;
    }

    private System.Collections.IEnumerator AnimateClose()
    {
        animating = true;
        group.interactable = false;

        float duration =
            0.14f;

        float elapsed =
            0f;

        while (elapsed <
               duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    duration
                );

            group.alpha =
                1f - t;

            panelRect.localScale =
                Vector3.one *
                Mathf.Lerp(
                    1f,
                    0.94f,
                    t
                );

            yield return null;
        }

        IsOpen = false;
        animating = false;

        group.alpha = 0f;
        group.blocksRaycasts = false;

        root.SetActive(
            false
        );
    }

    private static RectTransform CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 position,
        Vector2 size,
        Color color,
        UnityEngine.Events.UnityAction action)
    {
        GameObject go =
            new GameObject(
                name
            );

        go.transform.SetParent(
            parent,
            false
        );

        Image image =
            go.AddComponent<
                Image
            >();

        image.color =
            color;

        RectTransform rect =
            image.rectTransform;

        rect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchoredPosition =
            position;

        rect.sizeDelta =
            size;

        Button button =
            go.AddComponent<
                Button
            >();

        button.targetGraphic =
            image;

        button.transition =
            Selectable.Transition.ColorTint;

        ColorBlock colors =
            button.colors;

        colors.normalColor =
            Color.white;

        colors.highlightedColor =
            Color.white;

        colors.pressedColor =
            new Color(
                0.82f,
                0.82f,
                0.82f,
                1f
            );

        colors.selectedColor =
            Color.white;

        colors.fadeDuration =
            0.05f;

        button.colors =
            colors;

        button.onClick.AddListener(
            action
        );

        CreateText(
            go.transform,
            "Label",
            label,
            29,
            FontStyle.Bold,
            Vector2.zero,
            size,
            Color.white
        );

        MainMenuPressFeedback feedback =
            go.AddComponent<
                MainMenuPressFeedback
            >();

        feedback.Target =
            rect;

        return rect;
    }

    private static Text CreateText(
        Transform parent,
        string name,
        string content,
        int fontSize,
        FontStyle style,
        Vector2 position,
        Vector2 size,
        Color color)
    {
        GameObject go =
            new GameObject(
                name
            );

        go.transform.SetParent(
            parent,
            false
        );

        Text text =
            go.AddComponent<
                Text
            >();

        text.text =
            content;

        text.font =
            Resources.GetBuiltinResource<
                Font
            >(
                "LegacyRuntime.ttf"
            );

        text.fontSize =
            fontSize;

        text.fontStyle =
            style;

        text.alignment =
            TextAnchor.MiddleCenter;

        text.color =
            color;

        text.raycastTarget =
            false;

        RectTransform rect =
            text.rectTransform;

        rect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchoredPosition =
            position;

        rect.sizeDelta =
            size;

        return text;
    }

    private static void Stretch(
        RectTransform rect)
    {
        rect.anchorMin =
            Vector2.zero;

        rect.anchorMax =
            Vector2.one;

        rect.offsetMin =
            Vector2.zero;

        rect.offsetMax =
            Vector2.zero;
    }

    private static void PlayClick()
    {
        if (AudioController.Instance != null)
        {
            AudioController.Instance.PlayClick();
        }
        else if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClick();
        }
    }
}
