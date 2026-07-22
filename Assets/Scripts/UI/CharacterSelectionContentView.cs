using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Character cards for the Armory. Selection and persistence remain owned by
/// CollectionManager; this component only presents and invokes that system.
/// </summary>
public sealed class CharacterSelectionContentView : MonoBehaviour
{
    private static readonly Vector2 ArmoryCardSize = new Vector2(264f, 364f);
    private static readonly Vector2 ArmoryIconSize = new Vector2(248f, 248f);

    private readonly List<Button> cards = new List<Button>();
    private RectTransform content;
    private Button tabButton;
    private Button closeButton;
    private ItemInformationPopup informationPopup;
    private bool initialized;

    public void Initialize(Button ownerTab, Button menuCloseButton, ItemInformationPopup popup)
    {
        tabButton = ownerTab;
        closeButton = menuCloseButton;
        informationPopup = popup;
        Build();
        initialized = true;
        if (isActiveAndEnabled)
        {
            Subscribe();
            Refresh();
        }
    }

    private void OnEnable()
    {
        if (!initialized)
            return;
        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        Unsubscribe();
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.CollectionChanged += Refresh;
    }

    private void Unsubscribe()
    {
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.CollectionChanged -= Refresh;
    }

    public void Refresh()
    {
        if (CollectionManager.Instance == null)
            return;

        int focusedId = GetFocusedCharacterId();
        for (int i = cards.Count - 1; i >= 0; i--)
            Destroy(cards[i].gameObject);
        cards.Clear();

        IReadOnlyList<CollectionItemData> characters =
            CollectionManager.Instance.GetDisplayItems(CollectionCategory.Character);
        for (int i = 0; i < characters.Count; i++)
            CreateCard(characters[i], i);

        ConfigureNavigation();
        Canvas.ForceUpdateCanvases();
        if (focusedId >= 0)
            FocusCard(focusedId);
    }

    public void FocusSelectedCard()
    {
        if (CollectionManager.Instance != null)
            FocusCard(CollectionManager.Instance.GetSelectedId(CollectionCategory.Character));
    }

    private void Build()
    {
        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(transform, false);
        Image viewportImage = viewportObject.AddComponent<Image>();
        viewportImage.sprite = FruitGardenUITheme.GetPanelSprite();
        viewportImage.type = viewportImage.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        viewportImage.color = new Color(0.24f, 0.12f, 0.045f, 0.72f);
        StretchInset(viewportImage.rectTransform, 24f);
        viewportObject.AddComponent<RectMask2D>();

        GameObject contentObject = new GameObject("ContentContainer");
        contentObject.transform.SetParent(viewportObject.transform, false);
        content = contentObject.AddComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        GridLayoutGroup grid = contentObject.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(21, 21, 19, 19);
        grid.spacing = new Vector2(16f, 16f);
        grid.cellSize = ArmoryCardSize;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;
        ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scrollRect = viewportObject.AddComponent<ScrollRect>();
        scrollRect.viewport = viewportImage.rectTransform;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 42f;
    }

    private void CreateCard(CollectionItemData item, int listIndex)
    {
        bool unlocked = CollectionManager.Instance.IsUnlocked(CollectionCategory.Character, item.Id);
        bool selected = CollectionManager.Instance.IsEquipped(CollectionCategory.Character, item.Id);

        GameObject card = CreateImage("Character_" + item.Id, content,
            FruitGardenUITheme.GetPanelSprite(),
            new Color(0.72f, 0.57f, 0.34f, 1f));
        Outline border = card.AddComponent<Outline>();
        border.effectColor = new Color(0.31f, 0.14f, 0.04f, 1f);
        border.effectDistance = new Vector2(3f, -3f);
        Outline selectedFrame = card.AddComponent<Outline>();

        GameObject ribbon = CreateImage("NameRibbon", card.transform,
            FruitGardenUITheme.GetButtonSprite(),
            new Color(0.35f, 0.16f, 0.05f, 1f));
        SetRect(ribbon.GetComponent<RectTransform>(), 0.06f, 0.84f, 0.94f, 0.97f);
        CreateText("Name", ribbon.transform, item.Name.ToUpperInvariant(), 21, FruitGardenUITheme.Cream);

        GameObject portraitFrame = CreateImage("PortraitFrame", card.transform,
            FruitGardenUITheme.GetPanelSprite(), new Color(0.16f, 0.075f, 0.025f, 1f));
        SetRect(portraitFrame.GetComponent<RectTransform>(), 0.15f, 0.35f, 0.85f, 0.80f);
        CreatePortrait(portraitFrame.transform,
            CollectionManager.Instance.LoadPreview(CollectionCategory.Character, item.Id), unlocked);

        Text rarity = CreateText("Rarity", card.transform,
            "★ " + CollectionManager.GetRarityLabel(item.Rarity), 18,
            CollectionManager.GetRarityColor(item.Rarity));
        SetRect(rarity.rectTransform, 0.12f, 0.245f, 0.88f, 0.335f);

        Text bonus = CreateText("FutureBonus", card.transform,
            "BONUS FUTUR : À VENIR", 15, FruitGardenUITheme.Cream);
        SetRect(bonus.rectTransform, 0.07f, 0.165f, 0.93f, 0.255f);

        GameObject action = CreateImage("Action", card.transform,
            FruitGardenUITheme.GetButtonSprite(),
            unlocked ? Color.white : new Color(0.42f, 0.39f, 0.34f, 1f));
        SetRect(action.GetComponent<RectTransform>(), 0.10f, 0.025f, 0.90f, 0.145f);
        action.SetActive(selected);
        CreateText("Status", action.transform,
            selected ? "Équipé" : unlocked ? "DISPONIBLE" :
                "DÉBLOQUÉ AU RANG " + item.RequiredRank,
            21, FruitGardenUITheme.Cream);

        Button button = card.AddComponent<Button>();
        button.targetGraphic = card.GetComponent<Image>();
        button.transition = Selectable.Transition.None;
        int characterId = item.Id;
        button.onClick.AddListener(() => informationPopup.Show(CollectionCategory.Character, characterId, button));
        MainMenuPressFeedback feedback = card.AddComponent<MainMenuPressFeedback>();
        feedback.Target = card.GetComponent<RectTransform>();
        SetSelected(selectedFrame, ribbon.GetComponent<Image>(), action.GetComponent<Image>(), selected);
        cards.Add(button);
        card.transform.SetSiblingIndex(listIndex);
    }

    private static void SetSelected(Outline selectedFrame, Image ribbon, Image action, bool selected)
    {
        selectedFrame.effectColor = new Color(0.28f, 0.70f, 0.16f, 1f);
        selectedFrame.effectDistance = new Vector2(5f, -5f);
        selectedFrame.enabled = selected;
        ribbon.color = selected ? new Color(0.28f, 0.50f, 0.10f, 1f) : new Color(0.35f, 0.16f, 0.05f, 1f);
        if (selected)
            action.color = new Color(0.28f, 0.50f, 0.10f, 1f);
    }

    private void ConfigureNavigation()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            Navigation navigation = cards[i].navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnLeft = FindInteractable(i, -1);
            navigation.selectOnRight = FindInteractable(i, 1);
            navigation.selectOnUp = tabButton;
            navigation.selectOnDown = closeButton;
            cards[i].navigation = navigation;
        }

        Button first = FindInteractable(-1, 1);
        if (first == null)
            return;

        Navigation tabNavigation = tabButton.navigation;
        tabNavigation.selectOnDown = first;
        tabButton.navigation = tabNavigation;
        Navigation closeNavigation = closeButton.navigation;
        closeNavigation.selectOnUp = first;
        closeButton.navigation = closeNavigation;
    }

    private Button FindInteractable(int start, int direction)
    {
        if (cards.Count == 0)
            return null;
        int index = (start + direction) % cards.Count;
        if (index < 0)
            index += cards.Count;
        return cards[index];
    }

    private void FocusCard(int characterId)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].name == "Character_" + characterId)
            {
                Select(cards[i].interactable ? cards[i] : FindInteractable(i, 1));
                return;
            }
        }
    }

    private static int GetFocusedCharacterId()
    {
        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (current == null || !current.name.StartsWith("Character_"))
            return -1;
        int id;
        return int.TryParse(current.name.Substring(10), out id) ? id : -1;
    }

    private static void CreatePortrait(Transform parent, Texture2D texture, bool unlocked)
    {
        GameObject portraitObject = new GameObject("Portrait");
        portraitObject.transform.SetParent(parent, false);
        RawImage portrait = portraitObject.AddComponent<RawImage>();
        portrait.texture = texture;
        portrait.color = unlocked ? Color.white : new Color(0.16f, 0.16f, 0.16f, 1f);
        portrait.raycastTarget = false;
        RectTransform rect = portrait.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = ArmoryIconSize;
        AspectRatioFitter fitter = portraitObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (texture != null)
            fitter.aspectRatio = texture.width / (float)texture.height;
    }

    private static GameObject CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject result = new GameObject(name);
        result.transform.SetParent(parent, false);
        Image image = result.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return result;
    }

    private static Text CreateText(string name, Transform parent, string value, int size, Color color)
    {
        GameObject result = new GameObject(name);
        result.transform.SetParent(parent, false);
        Text text = result.AddComponent<Text>();
        text.text = value;
        text.font = CinzelTypography.Bold;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(15, size - 7);
        text.resizeTextMaxSize = size;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        StretchInset(text.rectTransform, 8f);
        MainMenuButtonVisualStyle.ApplyLabel(text);
        return text;
    }

    private static void SetRect(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchInset(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void Select(Button button)
    {
        if (EventSystem.current != null && button != null && button.gameObject.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static void PlayClick()
    {
        UIInteractionAudio.PlayClickOnce();
    }
}
