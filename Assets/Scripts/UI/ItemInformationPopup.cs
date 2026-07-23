using System;
using System.Collections.Generic;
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
    private bool customizationMode;
    private int skinIndex;
    private bool awaitingConfirmation;
    private bool transactionBusy;
    private Button previousButton;
    private Button nextButton;
    private List<EquipmentSkinDefinition> displayedSkins =
        new List<EquipmentSkinDefinition>();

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

        customizationMode = false;
        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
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

    public void ShowFamily(CollectionCategory selectedCategory, Button source)
    {
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(selectedCategory);
        if (root == null || family == null) return;
        category = selectedCategory;
        returnButton = source;
        customizationMode = true;
        awaitingConfirmation = false;
        displayedSkins = EquipmentCustomization.GetSortedSkins(category);
        if (displayedSkins.Count == 0)
            return;
        string selected = EquipmentCustomization.GetSelectedSkinId(CurrentSave(), category);
        skinIndex = 0;
        for (int i = 0; i < displayedSkins.Count; i++)
            if (displayedSkins[i].Id == selected) skinIndex = i;
        previousButton.gameObject.SetActive(true);
        nextButton.gameObject.SetActive(true);
        RefreshCustomization();
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Select(equipButton);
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
        if (customizationMode)
        {
            ActOnSkin();
            return;
        }
        if (CollectionManager.Instance == null ||
            !CollectionManager.Instance.IsUnlocked(category, itemId) ||
            !CollectionManager.Instance.Equip(category, itemId))
            return;

        root.SetActive(false);
        refreshMenu?.Invoke();
        Select(returnButton);
    }

    private void ChangeSkin(int direction)
    {
        displayedSkins = EquipmentCustomization.GetSortedSkins(category);
        if (displayedSkins.Count == 0) return;
        skinIndex = (skinIndex + direction + displayedSkins.Count) % displayedSkins.Count;
        awaitingConfirmation = false;
        RefreshCustomization();
    }

    private void ActOnSkin()
    {
        if (transactionBusy) return;
        SaveData save = CurrentSave();
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(category);
        if (save == null || family == null || displayedSkins.Count == 0) return;
        EquipmentSkinDefinition skin =
            displayedSkins[Mathf.Clamp(skinIndex,0,displayedSkins.Count-1)];
        SkinActionState actionState = EquipmentCustomization.GetState(save, category, skin);
        if (actionState == SkinActionState.Available)
            EquipmentCustomization.Select(save, category, skin.Id);
        else if (actionState == SkinActionState.Unlockable)
        {
            if (!awaitingConfirmation)
            {
                awaitingConfirmation = true;
                equipLabel.text = "CONFIRMER LE DEBLOCAGE";
                description.text = "Debloquer " + skin.DisplayName + " pour " + skin.CoinCost + " pieces ?";
                return;
            }
            transactionBusy = true;
            EquipmentCustomization.TryUnlock(save, category, skin.Id);
            transactionBusy = false;
            awaitingConfirmation = false;
        }
        RefreshCustomization();
        refreshMenu?.Invoke();
    }

    private void RefreshCustomization()
    {
        SaveData save = CurrentSave();
        EquipmentFamilyDefinition family = EquipmentCustomization.GetFamily(category);
        if (save == null || family == null) return;
        displayedSkins = EquipmentCustomization.GetSortedSkins(category);
        if (displayedSkins.Count == 0) return;
        skinIndex=Mathf.Clamp(skinIndex,0,displayedSkins.Count-1);
        EquipmentSkinDefinition skin = displayedSkins[skinIndex];
        SkinActionState actionState = EquipmentCustomization.GetState(save, category, skin);
        itemName.text = family.DisplayName + " - " + skin.DisplayName;
        icon.texture = Resources.Load<Texture2D>(skin.ResourcePath);
        rarity.text = "★ " + CollectionManager.GetRarityLabel(skin.Rarity);
        rarity.color = CollectionManager.GetRarityColor(skin.Rarity);
        int requiredMastery = EquipmentCustomization.GetRequiredMasteryLevel(skin.Rarity);
        int currentMastery = EquipmentCustomization.GetMasteryLevel(save, family.Id);
        description.text = "Maitrise " + family.DisplayName + " : niveau " + currentMastery + " / " + requiredMastery +
            "\n" + SkinObjectiveEvaluator.Describe(save, skin.UnlockObjective) + "\nCout : " + skin.CoinCost + " pieces";
        state.text = actionState == SkinActionState.Selected ? "SELECTIONNE" : actionState == SkinActionState.Available ? "DISPONIBLE" : "A DEBLOQUER";
        unlockCondition.text = (currentMastery >= requiredMastery ? "OK " : "X ") + "Maitrise requise : " + requiredMastery;
        equipLabel.text = actionState == SkinActionState.Selected ? "SELECTIONNE" :
            actionState == SkinActionState.Available ? "SELECTIONNER" :
            actionState == SkinActionState.MasteryInsufficient ? "MAITRISE INSUFFISANTE" :
            actionState == SkinActionState.ObjectiveIncomplete ? "OBJECTIF INCOMPLET" :
            actionState == SkinActionState.CoinsInsufficient ? "PIECES INSUFFISANTES" : "DEBLOQUER";
        equipButton.interactable = actionState == SkinActionState.Available || actionState == SkinActionState.Unlockable;
    }

    private static SaveData CurrentSave()
    {
        return GameManager.Instance != null ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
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
        previousButton = CreateButton("PreviousSkin", panelObject.transform, out Text previousLabel, () => ChangeSkin(-1));
        previousLabel.text = "< PRECEDENT";
        SetRect(previousButton.GetComponent<RectTransform>(), 0.08f, 0.25f, 0.29f, 0.34f);
        nextButton = CreateButton("NextSkin", panelObject.transform, out Text nextLabel, () => ChangeSkin(1));
        nextLabel.text = "SUIVANT >";
        SetRect(nextButton.GetComponent<RectTransform>(), 0.71f, 0.25f, 0.92f, 0.34f);
        previousButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(false);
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
        text.font = CinzelTypography.Bold;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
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
