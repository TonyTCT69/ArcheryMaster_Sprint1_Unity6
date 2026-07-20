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
    private readonly List<Button> cards = new List<Button>();
    private Button tabButton;
    private Button closeButton;

    public void Initialize(Button ownerTab, Button menuCloseButton)
    {
        tabButton = ownerTab;
        closeButton = menuCloseButton;
        Build();
    }

    private void OnEnable()
    {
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
        HorizontalLayoutGroup layout = gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(115, 115, 42, 42);
        layout.spacing = 70f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
    }

    private void CreateCard(CollectionItemData item, int listIndex)
    {
        bool unlocked = CollectionManager.Instance.IsUnlocked(CollectionCategory.Character, item.Id);
        bool selected = CollectionManager.Instance.IsEquipped(CollectionCategory.Character, item.Id);

        GameObject card = CreateImage("Character_" + item.Id, transform,
            FruitGardenUITheme.GetPanelSprite(),
            selected ? new Color(0.92f, 0.77f, 0.40f, 1f) : new Color(0.72f, 0.57f, 0.34f, 1f));
        Outline border = card.AddComponent<Outline>();
        border.effectColor = selected ? FruitGardenUITheme.RipeGold : new Color(0.31f, 0.14f, 0.04f, 1f);
        border.effectDistance = selected ? new Vector2(6f, -6f) : new Vector2(3f, -3f);

        GameObject ribbon = CreateImage("NameRibbon", card.transform,
            FruitGardenUITheme.GetButtonSprite(),
            selected ? new Color(0.28f, 0.50f, 0.10f, 1f) : new Color(0.35f, 0.16f, 0.05f, 1f));
        SetRect(ribbon.GetComponent<RectTransform>(), 0.08f, 0.82f, 0.92f, 0.96f);
        CreateText("Name", ribbon.transform, item.Name.ToUpperInvariant(), 28, FruitGardenUITheme.Cream);

        GameObject portraitFrame = CreateImage("PortraitFrame", card.transform,
            FruitGardenUITheme.GetPanelSprite(), new Color(0.16f, 0.075f, 0.025f, 1f));
        SetRect(portraitFrame.GetComponent<RectTransform>(), 0.18f, 0.26f, 0.82f, 0.79f);
        CreatePortrait(portraitFrame.transform,
            CollectionManager.Instance.LoadPreview(CollectionCategory.Character, item.Id), unlocked);

        Text rarity = CreateText("Rarity", card.transform,
            "★ " + CollectionManager.GetRarityLabel(item.Rarity), 18,
            CollectionManager.GetRarityColor(item.Rarity));
        SetRect(rarity.rectTransform, 0.18f, 0.205f, 0.82f, 0.265f);

        Text bonus = CreateText("FutureBonus", card.transform,
            "BONUS FUTUR : À VENIR", 15, FruitGardenUITheme.Cream);
        SetRect(bonus.rectTransform, 0.12f, 0.155f, 0.88f, 0.21f);

        GameObject action = CreateImage("Action", card.transform,
            FruitGardenUITheme.GetButtonSprite(),
            selected ? new Color(0.28f, 0.50f, 0.10f, 1f) : unlocked ? Color.white : new Color(0.42f, 0.39f, 0.34f, 1f));
        SetRect(action.GetComponent<RectTransform>(), 0.20f, 0.035f, 0.80f, 0.15f);
        CreateText("Status", action.transform,
            selected ? "SÉLECTIONNÉ" : unlocked ? "DISPONIBLE" :
                "DÉBLOQUÉ AU RANG " + item.RequiredRank,
            21, FruitGardenUITheme.Cream);

        Button button = card.AddComponent<Button>();
        button.targetGraphic = card.GetComponent<Image>();
        button.interactable = unlocked;
        int characterId = item.Id;
        button.onClick.AddListener(() => SelectCharacter(characterId));
        cards.Add(button);
        card.transform.SetSiblingIndex(listIndex);
    }

    private void SelectCharacter(int characterId)
    {
        if (CollectionManager.Instance == null ||
            !CollectionManager.Instance.Equip(CollectionCategory.Character, characterId))
            return;

        PlayClick();
        FocusCard(characterId);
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
        for (int step = 1; step <= cards.Count; step++)
        {
            int index = (start + direction * step) % cards.Count;
            if (index < 0)
                index += cards.Count;
            if (cards[index].interactable)
                return cards[index];
        }
        return null;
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
        rect.sizeDelta = new Vector2(310f, 310f);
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
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(15, size - 7);
        text.resizeTextMaxSize = size;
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
        if (AudioController.Instance != null) AudioController.Instance.PlayClick();
        else if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
    }
}
