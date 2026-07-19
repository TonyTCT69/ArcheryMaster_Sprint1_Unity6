using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Character selection overlay. The approved 16:9 artwork is rendered verbatim;
/// transparent hit areas retain the existing equipment and navigation behaviour.
/// </summary>
public sealed class MainMenuProfileController : MonoBehaviour
{
    private const float PanelScale = 0.90f;

    public bool IsOpen { get; private set; }

    private MainMenuView view;
    private GameObject root;
    private CanvasGroup group;
    private RectTransform panelRect;
    private GameObject lyraSelectedOverlay;

    public void Initialize(MainMenuView menuView, System.Action unusedCollectionAction)
    {
        view = menuView;
        Build();
    }

    public void Open()
    {
        if (root == null || IsOpen)
            return;

        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ReloadSave();

        RefreshSelectionArtwork();
        IsOpen = true;
        root.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(AnimateOpen());
    }

    public void Close()
    {
        if (root == null || !IsOpen)
            return;

        PlayClick();
        StopAllCoroutines();
        StartCoroutine(AnimateClose());
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    private void Build()
    {
        if (view == null || view.Root == null)
            return;

        root = new GameObject("CharacterSelectionMenu");
        root.transform.SetParent(view.Root.transform, false);

        Image backdrop = root.AddComponent<Image>();
        backdrop.color = Color.black;
        backdrop.raycastTarget = true;
        Stretch(backdrop.rectTransform);
        Button backdropButton = root.AddComponent<Button>();
        backdropButton.targetGraphic = backdrop;
        backdropButton.transition = Selectable.Transition.None;
        backdropButton.onClick.AddListener(Close);

        group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        GameObject panel = new GameObject("PixelPerfectCharacterMenu");
        panel.transform.SetParent(root.transform, false);
        RawImage artwork = panel.AddComponent<RawImage>();
        artwork.texture = Resources.Load<Texture2D>("Textures/UI/character_menu_v2_1");
        // The artwork catches clicks inside the panel so they never reach the
        // full-screen backdrop button. Child hit areas remain interactive.
        artwork.raycastTarget = true;
        Button panelClickBlocker = panel.AddComponent<Button>();
        panelClickBlocker.targetGraphic = artwork;
        panelClickBlocker.transition = Selectable.Transition.None;
        panelRect = artwork.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1920f, 1080f);
        panelRect.localScale = new Vector3(PanelScale, PanelScale, 1f);

        CreateHitArea(panel.transform, "RowanEquipHitArea", new Vector2(-342f, -352f),
            new Vector2(450f, 70f), () => SelectCharacter(0));
        CreateHitArea(panel.transform, "LyraEquipHitArea", new Vector2(345f, -352f),
            new Vector2(450f, 70f), () => SelectCharacter(1));
        CreateHitArea(panel.transform, "ReturnHitArea", new Vector2(0f, -474f),
            new Vector2(400f, 70f), Close);

        lyraSelectedOverlay = new GameObject("LyraSelectedOverlay");
        lyraSelectedOverlay.transform.SetParent(panel.transform, false);
        CreateStateButton(lyraSelectedOverlay.transform, "RowanUnequipped",
            new Vector2(-342f, -352f), new Color32(91, 34, 11, 255), "ÉQUIPER");
        CreateStateButton(lyraSelectedOverlay.transform, "LyraEquipped",
            new Vector2(345f, -352f), new Color32(31, 84, 15, 255), "ÉQUIPÉ");
        lyraSelectedOverlay.SetActive(false);

        root.SetActive(false);
    }

    private static void CreateHitArea(Transform parent, string name, Vector2 position,
        Vector2 size, UnityEngine.Events.UnityAction action)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image target = go.AddComponent<Image>();
        target.color = new Color(1f, 1f, 1f, 0f);
        RectTransform rect = target.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Button button = go.AddComponent<Button>();
        button.targetGraphic = target;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);
    }

    private static void CreateStateButton(Transform parent, string name, Vector2 position,
        Color color, string label)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(450f, 70f);
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color32(205, 132, 27, 255);
        outline.effectDistance = new Vector2(3f, -3f);

        GameObject textObject = new GameObject("Label");
        textObject.transform.SetParent(go.transform, false);
        Text text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = label;
        text.fontSize = 28;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color32(255, 231, 184, 255);
        text.raycastTarget = false;
        Stretch(text.rectTransform);
    }

    private void SelectCharacter(int characterId)
    {
        if (CollectionManager.Instance == null)
            return;

        if (!CollectionManager.Instance.Equip(CollectionCategory.Character, characterId))
            return;

        PlayClick();
        RefreshSelectionArtwork();
    }

    private void RefreshSelectionArtwork()
    {
        if (lyraSelectedOverlay == null)
            return;

        int selectedId = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetSelectedId(CollectionCategory.Character)
            : 0;
        lyraSelectedOverlay.SetActive(selectedId == 1);
    }

    private IEnumerator AnimateOpen()
    {
        group.interactable = false;
        group.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < 0.20f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.20f);
            group.alpha = t;
            panelRect.localScale = Vector3.Lerp(
                new Vector3(PanelScale * 0.90f, PanelScale * 0.90f, 1f),
                new Vector3(PanelScale, PanelScale, 1f),
                1f - Mathf.Pow(1f - t, 3f));
            yield return null;
        }
        group.alpha = 1f;
        panelRect.localScale = new Vector3(PanelScale, PanelScale, 1f);
        group.interactable = true;
    }

    private IEnumerator AnimateClose()
    {
        group.interactable = false;
        float elapsed = 0f;
        while (elapsed < 0.14f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.14f);
            group.alpha = 1f - t;
            panelRect.localScale = Vector3.Lerp(
                new Vector3(PanelScale, PanelScale, 1f),
                new Vector3(PanelScale * 0.96f, PanelScale * 0.96f, 1f), t);
            yield return null;
        }
        group.blocksRaycasts = false;
        group.alpha = 0f;
        panelRect.localScale = new Vector3(PanelScale, PanelScale, 1f);
        root.SetActive(false);
        IsOpen = false;
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClick();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
