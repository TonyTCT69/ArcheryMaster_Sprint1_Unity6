using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-5050)]
public sealed class CharacterEquipmentMenuController : MonoBehaviour
{
    private enum MainTab { Characters = 0, Arenas = 1, Bows = 2, Arrows = 3, Effects = 4, Targets = 5 }
    private enum TargetTab { Fruits, Vegetables, Mixed }

    public static CharacterEquipmentMenuController Instance { get; private set; }
    public bool IsOpen { get; private set; }

    private readonly List<Button> mainButtons = new List<Button>();
    private readonly List<Image> mainImages = new List<Image>();
    private readonly List<GameObject> mainContents = new List<GameObject>();
    private readonly List<Button> targetButtons = new List<Button>();
    private readonly List<Image> targetImages = new List<Image>();
    private readonly List<GameObject> targetContents = new List<GameObject>();

    private GameObject root;
    private RectTransform safeArea;
    private RectTransform mainPanel;
    private Button closeButton;
    private ItemInformationPopup itemInformationPopup;
    private CharacterSelectionContentView charactersView;
    private ArenaSelectionContentView arenasView;
    private EquipmentCollectionContentView bowsView;
    private EquipmentCollectionContentView arrowsView;
    private EquipmentCollectionContentView effectsView;
    private readonly List<EquipmentCollectionContentView> targetViews = new List<EquipmentCollectionContentView>();
    private GameObject returnSelection;
    private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);
    private MainTab currentMainTab;
    private TargetTab currentTargetTab;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject host = new GameObject("CharacterEquipmentMenuController");
        host.AddComponent<CharacterEquipmentMenuController>();
        DontDestroyOnLoad(host);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Build();
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        UpdateSafeArea();
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (itemInformationPopup != null && itemInformationPopup.IsVisible)
                itemInformationPopup.Hide();
            else
                Close();
        }
    }

    public void Open()
    {
        if (EventSystem.current != null)
            returnSelection = EventSystem.current.currentSelectedGameObject;

        currentMainTab = MainTab.Characters;
        if (CollectionManager.Instance != null)
        {
            CollectionManager.Instance.ReloadSave();
            currentTargetTab = GetTargetTab(
                CollectionManager.Instance.GetTargetSelectionMode());
        }
        else
        {
            currentTargetTab = TargetTab.Mixed;
        }
        if (RewardManager.Instance != null)
        {
            RewardManager.Instance.ReloadSave();
            RewardManager.Instance.RefreshAvailability();
        }
        IsOpen = true;
        root.SetActive(true);
        UpdateSafeArea();
        Refresh();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowCharacterEquipment();

        Select(mainButtons[0]);
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        if (itemInformationPopup != null)
            itemInformationPopup.Hide();
        root.SetActive(false);

        if (UIManager.Instance != null)
            UIManager.Instance.ShowMainMenu();

        PlayClick();
        StartCoroutine(RestoreMainMenuSelection());
    }

    private IEnumerator RestoreMainMenuSelection()
    {
        yield return null;
        yield return new WaitForSecondsRealtime(0.32f);

        if (EventSystem.current != null && returnSelection != null && returnSelection.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(returnSelection);
    }

    private void Build()
    {
        EnsureEventSystem();

        root = new GameObject("CharacterEquipmentMenu");
        root.transform.SetParent(transform, false);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 315;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        GameObject background = CreateImage("Background", root.transform, null, new Color(0f, 0f, 0f, 0.78f));
        Stretch(background.GetComponent<RectTransform>());

        GameObject safe = new GameObject("SafeArea");
        safe.transform.SetParent(root.transform, false);
        safeArea = safe.AddComponent<RectTransform>();
        Stretch(safeArea);

        GameObject panel = CreateImage("MainPanel", safeArea, FruitGardenUITheme.GetPanelSprite(), Color.white);
        mainPanel = panel.GetComponent<RectTransform>();
        mainPanel.anchorMin = new Vector2(0.5f, 0.5f);
        mainPanel.anchorMax = new Vector2(0.5f, 0.5f);
        mainPanel.pivot = new Vector2(0.5f, 0.5f);
        mainPanel.sizeDelta = new Vector2(1720f, 940f);

        CreateHeader();
        CreateMainTabs();
        CreateContents();
        CreateCloseButton();
        itemInformationPopup = gameObject.AddComponent<ItemInformationPopup>();
        itemInformationPopup.Initialize(mainPanel, Refresh);
        CreateEquipmentViews();
        ConfigureNavigation();
        root.SetActive(false);
    }

    private void CreateHeader()
    {
        GameObject header = CreateImage("Header", mainPanel, FruitGardenUITheme.GetPanelSprite(), new Color(0.78f, 0.70f, 0.58f, 1f));
        SetRect(header.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(980f, 112f));
        CreateText("Title", header.transform, "Armurerie", 48, FruitGardenUITheme.RipeGold);
    }

    private void CreateMainTabs()
    {
        GameObject tabs = new GameObject("MainTabs");
        tabs.transform.SetParent(mainPanel, false);
        RectTransform rect = tabs.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -156f);
        rect.sizeDelta = new Vector2(1510f, 92f);

        HorizontalLayoutGroup layout = tabs.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        string[] names = { "CharactersTab", "ArenasTab", "BowsTab", "ArrowsTab", "EffectsTab", "TargetsTab" };
        string[] labels = { "Personnages", "Arènes", "Armes", "Projectiles", "Effets", "Cibles" };
        for (int i = 0; i < labels.Length; i++)
        {
            int index = i;
            Button button = CreateButton(names[i], tabs.transform, labels[i], 28, () => SelectMainTab((MainTab)index));
            if ((MainTab)index == MainTab.Bows ||
                (MainTab)index == MainTab.Arrows ||
                (MainTab)index == MainTab.Effects)
            {
                ConfigureEquipmentTabButton(button);
            }
            else if ((MainTab)index == MainTab.Targets)
            {
                button.transition = Selectable.Transition.None;
                MainMenuPressFeedback feedback =
                    button.GetComponent<MainMenuPressFeedback>();
                if (feedback != null)
                    Destroy(feedback);
            }
            mainButtons.Add(button);
            mainImages.Add(button.GetComponent<Image>());
        }
    }

    public static void ConfigureEquipmentTabButton(Button button)
    {
        if (button == null)
            return;

        button.transition = Selectable.Transition.None;
        MainMenuPressFeedback feedback =
            button.GetComponent<MainMenuPressFeedback>();
        if (feedback != null)
            feedback.enabled = false;
    }

    private void CreateContents()
    {
        GameObject area = new GameObject("ContentArea");
        area.transform.SetParent(mainPanel, false);
        RectTransform areaRect = area.AddComponent<RectTransform>();
        areaRect.anchorMin = new Vector2(0.5f, 0.5f);
        areaRect.anchorMax = new Vector2(0.5f, 0.5f);
        areaRect.pivot = new Vector2(0.5f, 0.5f);
        areaRect.anchoredPosition = new Vector2(0f, -75f);
        areaRect.sizeDelta = new Vector2(1510f, 570f);

        mainContents.Add(CreateEmptyContent("CharactersContent", areaRect));
        mainContents.Add(CreateEmptyContent("ArenaPanel", areaRect));
        mainContents.Add(CreateEmptyContent("BowsContent", areaRect));
        mainContents.Add(CreateEmptyContent("ArrowsContent", areaRect));
        mainContents.Add(CreateEmptyContent("EffectsContent", areaRect));

        GameObject targets = CreateImage("TargetsContent", areaRect, FruitGardenUITheme.GetPanelSprite(), new Color(0.76f, 0.72f, 0.64f, 1f));
        StretchInset(targets.GetComponent<RectTransform>(), 8f);
        mainContents.Add(targets);
        CreateTargetTabs(targets.transform);
    }

    private GameObject CreateEmptyContent(string name, Transform parent)
    {
        GameObject content = CreateImage(name, parent, FruitGardenUITheme.GetPanelSprite(), new Color(0.76f, 0.72f, 0.64f, 1f));
        StretchInset(content.GetComponent<RectTransform>(), 8f);
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(content.transform, false);
        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        StretchInset(viewportRect, 42f);
        viewport.AddComponent<RectMask2D>();
        GameObject container = new GameObject("ContentContainer");
        container.transform.SetParent(viewport.transform, false);
        RectTransform containerRect = container.AddComponent<RectTransform>();
        Stretch(containerRect);
        return content;
    }

    private void CreateEquipmentViews()
    {
        GameObject charactersContent = mainContents[(int)MainTab.Characters];
        Transform charactersPlaceholder = charactersContent.transform.Find("Viewport");
        if (charactersPlaceholder != null)
            Destroy(charactersPlaceholder.gameObject);
        charactersView = charactersContent.AddComponent<CharacterSelectionContentView>();
        charactersView.Initialize(mainButtons[(int)MainTab.Characters], closeButton, itemInformationPopup);

        GameObject arenasContent = mainContents[(int)MainTab.Arenas];
        Transform arenasPlaceholder = arenasContent.transform.Find("Viewport");
        if (arenasPlaceholder != null)
            Destroy(arenasPlaceholder.gameObject);
        arenasView = arenasContent.AddComponent<ArenaSelectionContentView>();
        arenasView.Initialize(mainButtons[(int)MainTab.Arenas], closeButton);

        GameObject bowsContent = mainContents[(int)MainTab.Bows];
        Transform bowsPlaceholder = bowsContent.transform.Find("Viewport");
        if (bowsPlaceholder != null)
            Destroy(bowsPlaceholder.gameObject);
        bowsView = bowsContent.AddComponent<EquipmentCollectionContentView>();
        bowsView.Initialize(CollectionCategory.Bow, mainButtons[(int)MainTab.Bows], closeButton, itemInformationPopup);
        bowsView.SetEvolvingFamily(EvolvingEquipmentFamilies.BowFamilyId);

        GameObject arrowsContent = mainContents[(int)MainTab.Arrows];
        Transform arrowsPlaceholder = arrowsContent.transform.Find("Viewport");
        if (arrowsPlaceholder != null)
            Destroy(arrowsPlaceholder.gameObject);
        arrowsView = arrowsContent.AddComponent<EquipmentCollectionContentView>();
        arrowsView.Initialize(CollectionCategory.Arrow, mainButtons[(int)MainTab.Arrows], closeButton, itemInformationPopup);
        arrowsView.SetEvolvingFamily(EvolvingEquipmentFamilies.ArrowFamilyId);

        GameObject effectsContent = mainContents[(int)MainTab.Effects];
        Transform effectsPlaceholder = effectsContent.transform.Find("Viewport");
        if (effectsPlaceholder != null)
            Destroy(effectsPlaceholder.gameObject);
        effectsView = effectsContent.AddComponent<EquipmentCollectionContentView>();
        effectsView.InitializeEffects(
            mainButtons[(int)MainTab.Effects], closeButton, itemInformationPopup);

        TargetSelectionMode[] modes =
        {
            TargetSelectionMode.Fruits,
            TargetSelectionMode.Vegetables,
            TargetSelectionMode.Mixed
        };
        for (int i = 0; i < targetContents.Count; i++)
        {
            Transform placeholder = targetContents[i].transform.Find("Viewport");
            if (placeholder != null)
                Destroy(placeholder.gameObject);
            EquipmentCollectionContentView view = targetContents[i].AddComponent<EquipmentCollectionContentView>();
            view.InitializeTarget(modes[i], targetButtons[i], closeButton);
            targetViews.Add(view);
        }
    }


    private void CreateTargetTabs(Transform targets)
    {
        GameObject subTabs = new GameObject("TargetSubTabs");
        subTabs.transform.SetParent(targets, false);
        RectTransform tabsRect = subTabs.AddComponent<RectTransform>();
        tabsRect.anchorMin = new Vector2(0.5f, 1f);
        tabsRect.anchorMax = new Vector2(0.5f, 1f);
        tabsRect.pivot = new Vector2(0.5f, 1f);
        tabsRect.anchoredPosition = new Vector2(0f, -30f);
        tabsRect.sizeDelta = new Vector2(1040f, 70f);
        HorizontalLayoutGroup layout = subTabs.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 16f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        string[] names = { "FruitsSubTab", "VegetablesSubTab", "MixedSubTab" };
        string[] labels = { "Fruits", "Légumes", "Mixtes" };
        for (int i = 0; i < labels.Length; i++)
        {
            int index = i;
            Button button = CreateButton(names[i], subTabs.transform, labels[i], 26, () => SelectTargetTab((TargetTab)index));
            button.transition = Selectable.Transition.None;
            targetButtons.Add(button);
            targetImages.Add(button.GetComponent<Image>());
        }

        GameObject targetArea = new GameObject("TargetContentArea");
        targetArea.transform.SetParent(targets, false);
        RectTransform targetAreaRect = targetArea.AddComponent<RectTransform>();
        targetAreaRect.anchorMin = Vector2.zero;
        targetAreaRect.anchorMax = Vector2.one;
        targetAreaRect.offsetMin = new Vector2(36f, 34f);
        targetAreaRect.offsetMax = new Vector2(-36f, -126f);
        targetContents.Add(CreateEmptyContent("FruitsContent", targetAreaRect));
        targetContents.Add(CreateEmptyContent("VegetablesContent", targetAreaRect));
        targetContents.Add(CreateEmptyContent("MixedContent", targetAreaRect));

    }

    private void CreateCloseButton()
    {
        closeButton = CreateButton("CloseButton", mainPanel, "Fermer", 28, Close);
        SetRect(closeButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(330f, 68f));
    }

    private void SelectMainTab(MainTab tab)
    {
        currentMainTab = tab;
        if (tab == MainTab.Targets)
            RestoreSelectedTargetTab();
        Refresh();
        PlayClick();
        if (tab == MainTab.Bows && bowsView != null)
            bowsView.FocusFirstCard();
        else if (tab == MainTab.Characters && charactersView != null)
            charactersView.FocusSelectedCard();
        else if (tab == MainTab.Arenas && arenasView != null)
            arenasView.FocusFirstCard();
        else if (tab == MainTab.Arrows && arrowsView != null)
            arrowsView.FocusFirstCard();
        else if (tab == MainTab.Effects && effectsView != null)
            effectsView.FocusFirstCard();
        else if (tab == MainTab.Targets && (int)currentTargetTab < targetViews.Count)
            targetViews[(int)currentTargetTab].FocusFirstCard();
    }

    private void SelectTargetTab(TargetTab tab)
    {
        currentTargetTab = tab;
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.SetTargetSelectionMode(GetTargetSelectionMode(tab));
        Refresh();
        PlayClick();
        if ((int)tab < targetViews.Count)
            targetViews[(int)tab].FocusFirstCard();
    }

    private void RestoreSelectedTargetTab()
    {
        currentTargetTab = CollectionManager.Instance != null
            ? GetTargetTab(CollectionManager.Instance.GetTargetSelectionMode())
            : TargetTab.Mixed;
    }

    private static TargetSelectionMode GetTargetSelectionMode(TargetTab tab)
    {
        switch (tab)
        {
            case TargetTab.Fruits:
                return TargetSelectionMode.Fruits;
            case TargetTab.Vegetables:
                return TargetSelectionMode.Vegetables;
            default:
                return TargetSelectionMode.Mixed;
        }
    }

    private static TargetTab GetTargetTab(TargetSelectionMode mode)
    {
        switch (mode)
        {
            case TargetSelectionMode.Fruits:
                return TargetTab.Fruits;
            case TargetSelectionMode.Vegetables:
                return TargetTab.Vegetables;
            default:
                return TargetTab.Mixed;
        }
    }

    private void Refresh()
    {
        for (int i = 0; i < mainContents.Count; i++)
            mainContents[i].SetActive(i == (int)currentMainTab);
        for (int i = 0; i < targetContents.Count; i++)
            targetContents[i].SetActive(i == (int)currentTargetTab);
        for (int i = 0; i < mainImages.Count; i++)
            SetTabVisual(mainImages[i], i == (int)currentMainTab);
        for (int i = 0; i < targetImages.Count; i++)
            SetTabVisual(targetImages[i], i == (int)currentTargetTab);
        if (currentMainTab == MainTab.Characters && charactersView != null)
            charactersView.Refresh();
        else if (currentMainTab == MainTab.Arenas && arenasView != null)
            arenasView.Refresh();
        else if (currentMainTab == MainTab.Bows && bowsView != null)
            bowsView.Refresh();
        else if (currentMainTab == MainTab.Arrows && arrowsView != null)
            arrowsView.Refresh();
        else if (currentMainTab == MainTab.Effects && effectsView != null)
            effectsView.Refresh();
        else if (currentMainTab == MainTab.Targets && (int)currentTargetTab < targetViews.Count)
            targetViews[(int)currentTargetTab].Refresh();
    }

    private static void SetTabVisual(Image image, bool active)
    {
        image.color = active ? new Color(1f, 0.82f, 0.42f, 1f) : Color.white;
        Outline outline = image.GetComponent<Outline>();
        if (outline != null)
            outline.effectColor = active ? FruitGardenUITheme.RipeGold : new Color(0.18f, 0.08f, 0.02f, 0.65f);
    }

    private void ConfigureNavigation()
    {
        for (int i = 0; i < mainButtons.Count; i++)
        {
            Navigation nav = mainButtons[i].navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = mainButtons[(i + mainButtons.Count - 1) % mainButtons.Count];
            nav.selectOnRight = mainButtons[(i + 1) % mainButtons.Count];
            nav.selectOnDown = i == (int)MainTab.Targets ? targetButtons[0] : closeButton;
            mainButtons[i].navigation = nav;
        }

        for (int i = 0; i < targetButtons.Count; i++)
        {
            Navigation nav = targetButtons[i].navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = targetButtons[(i + targetButtons.Count - 1) % targetButtons.Count];
            nav.selectOnRight = targetButtons[(i + 1) % targetButtons.Count];
            nav.selectOnUp = mainButtons[(int)MainTab.Targets];
            nav.selectOnDown = closeButton;
            targetButtons[i].navigation = nav;
        }

        Navigation closeNav = closeButton.navigation;
        closeNav.mode = Navigation.Mode.Explicit;
        closeNav.selectOnUp = mainButtons[0];
        closeButton.navigation = closeNav;
    }

    private static Button CreateButton(string name, Transform parent, string label, int fontSize, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreateImage(name, parent, FruitGardenUITheme.GetButtonSprite(), Color.white);
        Image image = go.GetComponent<Image>();
        Button button = go.AddComponent<Button>();
        button.onClick.AddListener(action);
        Text text = CreateText("Label", go.transform, label, fontSize, FruitGardenUITheme.Cream);
        MainMenuButtonVisualStyle.Apply(button, image, text);
        Outline outline = go.GetComponent<Outline>();
        if (outline == null)
            outline = go.AddComponent<Outline>();
        outline.effectDistance = new Vector2(2f, -2f);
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

    private static Text CreateText(string name, Transform parent, string value, int fontSize, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = value;
        text.font = CinzelTypography.Bold;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Normal;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(18, fontSize - 8);
        text.resizeTextMaxSize = fontSize;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        StretchInset(text.rectTransform, 14f);
        MainMenuButtonVisualStyle.ApplyLabel(text);
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void StretchInset(RectTransform rect, float inset)
    {
        Stretch(rect);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private void UpdateSafeArea()
    {
        Rect safe = Screen.safeArea;
        if (safe == lastSafeArea || Screen.width <= 0 || Screen.height <= 0)
            return;
        lastSafeArea = safe;
        safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        safeArea.offsetMin = Vector2.zero;
        safeArea.offsetMax = Vector2.zero;

        Canvas.ForceUpdateCanvases();
        float widthScale = (safeArea.rect.width - 40f) / 1720f;
        float heightScale = (safeArea.rect.height - 40f) / 940f;
        float scale = Mathf.Clamp(Mathf.Min(widthScale, heightScale, 0.94f), 0.45f, 0.94f);
        mainPanel.localScale = new Vector3(scale, scale, 1f);
    }

    private static void Select(Button button)
    {
        if (EventSystem.current != null && button != null && button.gameObject.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    private static void PlayClick()
    {
        UIInteractionAudio.PlayClickOnce();
    }
}
