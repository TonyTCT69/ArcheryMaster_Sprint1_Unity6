using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Builds the character menu from the approved 16:9 composition. The artwork is
/// kept intact and opaque; only invisible hit targets and the selected-state
/// button slices are layered above it.
/// </summary>
public sealed class MainMenuProfileController : MonoBehaviour
{
    private const float PanelScale = 0.90f;
    private static readonly Vector2 ReferenceSize = new Vector2(1920f, 1080f);
    private static readonly Vector2 RowanButtonPosition = new Vector2(-342f, -352f);
    private static readonly Vector2 LyraButtonPosition = new Vector2(345f, -352f);
    private static readonly Vector2 EquipButtonSize = new Vector2(450f, 70f);

    // Normalized crops from the approved artwork. Reusing these pixels gives
    // Lyra's selected state the exact same wood, gold trim and typography.
    private static readonly Rect RowanEquippedUv = new Rect(0.2057f, 0.1424f, 0.2327f, 0.0701f);
    private static readonly Rect LyraUnequippedUv = new Rect(0.5616f, 0.1424f, 0.2327f, 0.0701f);

    public bool IsOpen { get; private set; }

    private MainMenuView view;
    private GameObject root;
    private CanvasGroup interactionGroup;
    private RectTransform panelRect;
    private GameObject lyraSelectedState;
    private Texture2D approvedArtwork;
    private UnityAction openCollection;
    private UnityAction openSettings;

    public void Initialize(
        MainMenuView menuView,
        UnityAction collectionAction,
        UnityAction settingsAction)
    {
        view = menuView;
        openCollection = collectionAction;
        openSettings = settingsAction;
        BuildCleanHierarchy();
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
        interactionGroup.alpha = 1f;
        interactionGroup.blocksRaycasts = true;
        interactionGroup.interactable = false;
        StopAllCoroutines();
        StartCoroutine(AnimateOpen());
    }

    public void Close()
    {
        if (root == null || !IsOpen)
            return;

        PlayClick();
        HideImmediately();
    }

    private void BuildCleanHierarchy()
    {
        if (view == null || view.Root == null)
            return;

        approvedArtwork = Resources.Load<Texture2D>("Textures/UI/character_menu_v2_1");
        if (approvedArtwork == null)
        {
            Debug.LogError("Character menu artwork is missing: Textures/UI/character_menu_v2_1");
            return;
        }

        root = new GameObject("CharacterMenu");
        root.transform.SetParent(view.Root.transform, false);
        RectTransform rootRect = root.AddComponent<RectTransform>();
        Stretch(rootRect);

        // This transparent blocker deliberately has no click listener: touching
        // outside the composition must never close the character menu.
        Image outsideInputBlocker = root.AddComponent<Image>();
        outsideInputBlocker.color = Color.clear;
        outsideInputBlocker.raycastTarget = true;

        interactionGroup = root.AddComponent<CanvasGroup>();
        interactionGroup.alpha = 1f;
        interactionGroup.interactable = false;
        interactionGroup.blocksRaycasts = false;

        GameObject panel = new GameObject("ApprovedCharacterMenuArtwork");
        panel.transform.SetParent(root.transform, false);
        RawImage artwork = panel.AddComponent<RawImage>();
        artwork.texture = approvedArtwork;
        artwork.color = Color.white;
        artwork.raycastTarget = true;

        panelRect = artwork.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = ReferenceSize;
        panelRect.localScale = Vector3.one * PanelScale;

        AspectRatioFitter aspect = panel.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = approvedArtwork.width / (float)approvedArtwork.height;

        GameObject controls = new GameObject("Controls");
        controls.transform.SetParent(panel.transform, false);
        RectTransform controlsRect = controls.AddComponent<RectTransform>();
        Stretch(controlsRect);

        CreateHitArea(controls.transform, "RowanEquipButton", RowanButtonPosition,
            EquipButtonSize, () => SelectCharacter(0));
        CreateHitArea(controls.transform, "LyraEquipButton", LyraButtonPosition,
            EquipButtonSize, () => SelectCharacter(1));
        CreateHitArea(controls.transform, "ReturnButton", new Vector2(0f, -474f),
            new Vector2(400f, 70f), Close);

        // The three navigation controls shown in the official composition.
        CreateHitArea(controls.transform, "CharacterNavigationButton", new Vector2(-842f, 410f),
            new Vector2(190f, 210f), KeepCharacterMenuOpen);
        CreateHitArea(controls.transform, "CollectionNavigationButton", new Vector2(-842f, -280f),
            new Vector2(190f, 230f), () => NavigateTo(openCollection));
        CreateHitArea(controls.transform, "SettingsNavigationButton", new Vector2(842f, 410f),
            new Vector2(190f, 210f), () => NavigateTo(openSettings));

        lyraSelectedState = new GameObject("LyraSelectedState");
        lyraSelectedState.transform.SetParent(panel.transform, false);
        RectTransform stateRect = lyraSelectedState.AddComponent<RectTransform>();
        Stretch(stateRect);
        CreateArtworkSlice(lyraSelectedState.transform, "RowanUnequippedButton",
            RowanButtonPosition, LyraUnequippedUv);
        CreateArtworkSlice(lyraSelectedState.transform, "LyraEquippedButton",
            LyraButtonPosition, RowanEquippedUv);
        lyraSelectedState.SetActive(false);

        root.SetActive(false);
    }

    private static void CreateHitArea(
        Transform parent,
        string name,
        Vector2 position,
        Vector2 size,
        UnityAction action)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image target = go.AddComponent<Image>();
        target.color = Color.clear;
        target.raycastTarget = true;
        RectTransform rect = target.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        if (action == null)
            return;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = target;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);
    }

    private void CreateArtworkSlice(Transform parent, string name, Vector2 position, Rect uvRect)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RawImage slice = go.AddComponent<RawImage>();
        slice.texture = approvedArtwork;
        slice.uvRect = uvRect;
        slice.color = Color.white;
        slice.raycastTarget = false;
        RectTransform rect = slice.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = EquipButtonSize;
    }

    private void SelectCharacter(int characterId)
    {
        if (CollectionManager.Instance == null ||
            !CollectionManager.Instance.Equip(CollectionCategory.Character, characterId))
        {
            return;
        }

        PlayClick();
        RefreshSelectionArtwork();
    }

    private void RefreshSelectionArtwork()
    {
        if (lyraSelectedState == null)
            return;

        int selectedId = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetSelectedId(CollectionCategory.Character)
            : 0;
        lyraSelectedState.SetActive(selectedId == 1);
    }

    private void NavigateTo(UnityAction action)
    {
        if (action == null)
            return;

        HideImmediately();
        action.Invoke();
    }

    private void KeepCharacterMenuOpen()
    {
        PlayClick();
        RefreshSelectionArtwork();
    }

    private IEnumerator AnimateOpen()
    {
        float elapsed = 0f;
        Vector3 start = Vector3.one * (PanelScale * 0.90f);
        Vector3 end = Vector3.one * PanelScale;
        start.z = end.z = 1f;

        while (elapsed < 0.20f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / 0.20f), 3f);
            panelRect.localScale = Vector3.Lerp(start, end, t);
            yield return null;
        }

        panelRect.localScale = end;
        interactionGroup.alpha = 1f;
        interactionGroup.interactable = true;
    }

    private void HideImmediately()
    {
        StopAllCoroutines();
        interactionGroup.interactable = false;
        interactionGroup.blocksRaycasts = false;
        interactionGroup.alpha = 1f;
        panelRect.localScale = new Vector3(PanelScale, PanelScale, 1f);
        root.SetActive(false);
        IsOpen = false;
    }

    private static void PlayClick()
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
