using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-5075)]
public sealed class CharacterMenuController : MonoBehaviour
{
    public static CharacterMenuController Instance { get; private set; }
    public bool IsOpen { get; private set; }

    private GameObject root;
    private RectTransform mainPanel;
    private Sprite panelSprite;
    private Vector2 lastScreenSize;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null) return;
        GameObject host = new GameObject("CharacterMenuController");
        host.AddComponent<CharacterMenuController>();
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
        if (IsOpen) UpdateResponsiveLayout(false);
    }

    public void Open()
    {
        IsOpen = true;
        root.SetActive(true);
        UpdateResponsiveLayout(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void Close()
    {
        IsOpen = false;
        root.SetActive(false);
        PlayClick();
    }

    private void Build()
    {
        EnsureEventSystem();

        root = new GameObject("CharacterMenu");
        root.transform.SetParent(transform, false);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 330;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        CreateOverlay();
        CreatePanel();
        root.SetActive(false);
    }

    private void CreateOverlay()
    {
        GameObject go = new GameObject("Overlay");
        go.transform.SetParent(root.transform, false);
        Image image = go.AddComponent<Image>();
        image.color = new Color(0.015f, 0.01f, 0.005f, 0.78f);
        image.raycastTarget = true;
        Stretch(image.rectTransform);
    }

    private void CreatePanel()
    {
        GameObject go = new GameObject("MainPanel");
        go.transform.SetParent(root.transform, false);
        Image panel = go.AddComponent<Image>();
        panelSprite = CreateButtonStylePanelSprite();
        panel.sprite = panelSprite;
        panel.type = Image.Type.Sliced;
        panel.fillCenter = true;
        panel.pixelsPerUnitMultiplier = 1f;
        panel.color = Color.white;
        panel.raycastTarget = true;

        mainPanel = panel.rectTransform;
        mainPanel.anchorMin = mainPanel.anchorMax = new Vector2(0.5f, 0.5f);
        mainPanel.pivot = new Vector2(0.5f, 0.5f);

        Text title = CreateText(mainPanel, "Title", "PERSONNAGES", 48);
        SetTopCentered(title.rectTransform, new Vector2(0f, -62f), new Vector2(720f, 72f));

        CreateIconSlot("IconSlot01", -235f, "Textures/Characters/archer_0");
        CreateIconSlot("IconSlot02", 235f, "Textures/Characters/archer_1");
        CreateCloseButton();
    }

    private static Sprite CreateButtonStylePanelSprite()
    {
        Texture2D texture = Resources.Load<Texture2D>(
            "Textures/Menu/CenterNavigationButton"
        );

        if (texture == null)
            return null;

        // Preserve the complete sculpted corners and the gold frame while the
        // central wood section expands to the dimensions of the main panel.
        float horizontalBorder = Mathf.Min(150f, texture.width * 0.22f);
        float verticalBorder = Mathf.Min(72f, texture.height * 0.24f);
        Vector4 border = new Vector4(
            horizontalBorder,
            verticalBorder,
            horizontalBorder,
            verticalBorder
        );

        return Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            border
        );
    }

    private void CreateIconSlot(string name, float x, string resourcePath)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(mainPanel, false);
        Image background = go.AddComponent<Image>();
        background.color = new Color(0.13f, 0.065f, 0.025f, 0.98f);
        background.raycastTarget = false;

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.95f, 0.68f, 0.22f, 1f);
        outline.effectDistance = new Vector2(4f, -4f);

        RectTransform slot = background.rectTransform;
        slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
        slot.pivot = new Vector2(0.5f, 0.5f);
        slot.anchoredPosition = new Vector2(x, 5f);
        slot.sizeDelta = new Vector2(360f, 360f);

        GameObject iconObject = new GameObject("PlaceholderIcon");
        iconObject.transform.SetParent(slot, false);
        RawImage icon = iconObject.AddComponent<RawImage>();
        icon.texture = Resources.Load<Texture2D>(resourcePath);
        icon.raycastTarget = false;
        Stretch(icon.rectTransform);
        icon.rectTransform.offsetMin = new Vector2(22f, 22f);
        icon.rectTransform.offsetMax = new Vector2(-22f, -22f);
    }

    private void CreateCloseButton()
    {
        GameObject go = new GameObject("CloseButton");
        go.transform.SetParent(mainPanel, false);
        RawImage background = go.AddComponent<RawImage>();
        background.texture = Resources.Load<Texture2D>("Textures/Menu/CenterNavigationButton");

        RectTransform rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 58f);
        rect.sizeDelta = new Vector2(420f, 88f);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = background;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.94f, 0.78f, 1f);
        colors.pressedColor = new Color(0.78f, 0.70f, 0.58f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(Close);

        MainMenuPressFeedback feedback = go.AddComponent<MainMenuPressFeedback>();
        feedback.Target = rect;

        Text label = CreateText(rect, "Label", "FERMER", 32);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(32f, 8f);
        label.rectTransform.offsetMax = new Vector2(-32f, -8f);
    }

    private static Text CreateText(Transform parent, string name, string value, int size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.88f, 0.58f, 1f);
        text.raycastTarget = false;

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2f, -3f);
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(0.16f, 0.07f, 0.015f, 0.9f);
        outline.effectDistance = new Vector2(1f, -1f);
        return text;
    }

    private void UpdateResponsiveLayout(bool force)
    {
        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        if (!force && screenSize == lastScreenSize) return;
        lastScreenSize = screenSize;
        float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
        mainPanel.sizeDelta = aspect < 1.55f ? new Vector2(1020f, 760f) : new Vector2(1120f, 760f);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        GameObject go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
        DontDestroyOnLoad(go);
    }

    private static void SetTopCentered(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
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

    private static void PlayClick()
    {
        if (AudioController.Instance != null) AudioController.Instance.PlayClick();
        else if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
    }
}
