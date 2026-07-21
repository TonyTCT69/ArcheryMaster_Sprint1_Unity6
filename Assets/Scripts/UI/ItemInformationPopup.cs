using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Single persistent information and equip popup shared by armory categories.</summary>
public sealed class ItemInformationPopup : MonoBehaviour
{
    public bool IsVisible { get { return root != null && root.activeSelf; } }

    private GameObject root;
    private RawImage icon;
    private Text itemName;
    private Text description;
    private Text rarity;
    private Text state;
    private Text unlockCondition;
    private Text equipLabel;
    private Button equipButton;
    private Button closeButton;
    private Button returnButton;
    private CollectionCategory category;
    private int itemId;
    private Action refreshMenu;

    public void Initialize(Transform parent, Action refresh)
    {
        refreshMenu = refresh;
        Build(parent);
    }

    public void Show(CollectionCategory selectedCategory, int selectedItemId, Button source)
    {
        if (root == null || CollectionManager.Instance == null)
            return;

        CollectionItemData item = CollectionManager.Instance.GetItem(selectedCategory, selectedItemId);
        if (item == null)
            return;

        category = selectedCategory;
        itemId = selectedItemId;
        returnButton = source;
        bool unlocked = CollectionManager.Instance.IsUnlocked(category, itemId);
        bool equipped = CollectionManager.Instance.IsEquipped(category, itemId);

        itemName.text = item.Name;
        icon.texture = CollectionManager.Instance.LoadPreview(category, itemId);
        description.text = item.Description;
        rarity.text = "★ " + CollectionManager.GetRarityLabel(item.Rarity);
        rarity.color = CollectionManager.GetRarityColor(item.Rarity);
        state.text = equipped ? "ÉQUIPÉ" : unlocked ? "ÉQUIPER" : "VERROUILLÉ";
        unlockCondition.text = item.RequiredRank > 0
            ? "Rang " + item.RequiredRank
            : string.Empty;
        equipLabel.text = state.text;
        equipButton.interactable = unlocked && !equipped;

        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Select(equipButton.interactable ? equipButton : closeButton);
    }

    public void Hide()
    {
        if (root == null || !root.activeSelf)
            return;
        root.SetActive(false);
        Select(returnButton);
    }

    private void Equip()
    {
        if (CollectionManager.Instance == null ||
            !CollectionManager.Instance.IsUnlocked(category, itemId) ||
            !CollectionManager.Instance.Equip(category, itemId))
            return;

        root.SetActive(false);
        refreshMenu?.Invoke();
        Select(returnButton);
    }

    private void Build(Transform parent)
    {
        root = CreateImage("ItemInformationPopup", parent, null, new Color(0f, 0f, 0f, 0.55f));
        RectTransform overlay = root.GetComponent<RectTransform>();
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = new Vector2(-400f, -300f);
        overlay.offsetMax = new Vector2(400f, 300f);

        GameObject panelObject = CreateImage("Panel", root.transform, FruitGardenUITheme.GetPanelSprite(), new Color(0.20f, 0.09f, 0.025f, 0.99f));
        RectTransform panel = panelObject.GetComponent<RectTransform>();
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(900f, 700f);
        Outline outline = panelObject.AddComponent<Outline>();
        outline.effectColor = FruitGardenUITheme.RipeGold;
        outline.effectDistance = new Vector2(5f, -5f);

        itemName = CreateText("Name", panelObject.transform, 38, FruitGardenUITheme.RipeGold);
        SetRect(itemName.rectTransform, 0.08f, 0.84f, 0.92f, 0.96f);

        GameObject iconFrame = CreateImage("IconFrame", panelObject.transform, FruitGardenUITheme.GetPanelSprite(), new Color(0.16f, 0.075f, 0.025f, 1f));
        SetRect(iconFrame.GetComponent<RectTransform>(), 0.08f, 0.37f, 0.43f, 0.80f);
        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(iconFrame.transform, false);
        icon = iconObject.AddComponent<RawImage>();
        icon.raycastTarget = false;
        StretchInset(icon.rectTransform, 24f);

        rarity = CreateText("Rarity", panelObject.transform, 24, Color.white);
        SetRect(rarity.rectTransform, 0.49f, 0.68f, 0.92f, 0.79f);
        description = CreateText("Description", panelObject.transform, 22, FruitGardenUITheme.Cream);
        SetRect(description.rectTransform, 0.49f, 0.43f, 0.92f, 0.67f);
        state = CreateText("State", panelObject.transform, 25, FruitGardenUITheme.Cream);
        SetRect(state.rectTransform, 0.49f, 0.35f, 0.92f, 0.45f);
        unlockCondition = CreateText("UnlockCondition", panelObject.transform, 22, FruitGardenUITheme.Cream);
        SetRect(unlockCondition.rectTransform, 0.49f, 0.27f, 0.92f, 0.36f);

        equipButton = CreateButton("EquipButton", panelObject.transform, out equipLabel, Equip);
        SetRect(equipButton.GetComponent<RectTransform>(), 0.12f, 0.08f, 0.47f, 0.22f);
        closeButton = CreateButton("CloseButton", panelObject.transform, out Text closeLabel, Hide);
        closeLabel.text = "FERMER";
        SetRect(closeButton.GetComponent<RectTransform>(), 0.53f, 0.08f, 0.88f, 0.22f);
        root.SetActive(false);
    }

    private static Button CreateButton(string name, Transform parent, out Text label, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreateImage(name, parent, FruitGardenUITheme.GetButtonSprite(), Color.white);
        Button button = go.AddComponent<Button>();
        button.onClick.AddListener(action);
        label = CreateText("Label", go.transform, 25, FruitGardenUITheme.Cream);
        MainMenuButtonVisualStyle.Apply(button, go.GetComponent<Image>(), label);
        return button;
    }

    private static GameObject CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return go;
    }

    private static Text CreateText(string name, Transform parent, int size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(15, size - 8);
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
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
}
