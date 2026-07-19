using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Écran autonome des statistiques globales. Il lit toujours la sauvegarde
/// au moment de l'ouverture afin d'éviter tout affichage périmé.
/// </summary>
public sealed class StatisticsMenuController : MonoBehaviour
{
    public bool IsOpen => root != null && root.activeSelf;

    private MainMenuView mainMenuView;
    private GameObject root;
    private CanvasGroup group;
    private Text bestScoreValue;
    private Text highestLevelValue;
    private Text bestComboValue;
    private Text gamesValue;
    private Text shotsValue;
    private Text hitsValue;
    private Text rankValue;

    public void Initialize(MainMenuView view)
    {
        mainMenuView = view;
        Build();
        CloseImmediate();
    }

    public void Open()
    {
        if (root == null)
            Build();

        Refresh();
        root.SetActive(true);
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
    }

    public void Close()
    {
        CloseImmediate();
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    private void Build()
    {
        if (root != null)
            return;

        root = new GameObject("StatisticsMenu");
        root.transform.SetParent(transform, false);

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 180;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        group = root.AddComponent<CanvasGroup>();

        RectTransform full = root.GetComponent<RectTransform>();
        full.anchorMin = Vector2.zero;
        full.anchorMax = Vector2.one;
        full.offsetMin = Vector2.zero;
        full.offsetMax = Vector2.zero;

        Image dim = CreateImage(root.transform, "Dim", FruitGardenUITheme.NightPlum);
        Stretch(dim.rectTransform);

        Image panel = CreateImage(root.transform, "Panel", Color.white);
        panel.sprite = FruitGardenUITheme.GetPanelSprite();
        panel.type = Image.Type.Sliced;
        RectTransform panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(1160f, 850f);

        Outline border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = FruitGardenUITheme.RipeGold;
        border.effectDistance = new Vector2(4f, -4f);

        Text title = CreateText(panel.transform, "Title", "STATISTIQUES", 54, TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.08f, 0.82f), new Vector2(0.92f, 0.97f));

        CreateStat(panel.transform, "MEILLEUR SCORE", 0.69f, out bestScoreValue);
        CreateStat(panel.transform, "MEILLEUR NIVEAU", 0.56f, out highestLevelValue);
        CreateStat(panel.transform, "MEILLEUR COMBO", 0.43f, out bestComboValue);
        CreateStat(panel.transform, "PARTIES JOUÉES", 0.30f, out gamesValue);

        CreateSmallStat(panel.transform, "CARREAUX TIRÉS", 0.11f, 0.34f, out shotsValue);
        CreateSmallStat(panel.transform, "TOUCHES", 0.34f, 0.57f, out hitsValue);
        CreateSmallStat(panel.transform, "RANG ACTUEL", 0.57f, 0.80f, out rankValue);

        Button close = CreateButton(panel.transform, "Close", "RETOUR");
        RectTransform closeRect = close.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(0.80f, 0.025f);
        closeRect.anchorMax = new Vector2(0.96f, 0.105f);
        closeRect.offsetMin = Vector2.zero;
        closeRect.offsetMax = Vector2.zero;
        close.onClick.AddListener(Close);
    }

    private void Refresh()
    {
        SaveData save = SaveSystem.Load() ?? new SaveData();
        bestScoreValue.text = Mathf.Max(0, save.bestScore).ToString("N0");
        highestLevelValue.text = Mathf.Max(1, save.highestLevel).ToString();
        bestComboValue.text = Mathf.Max(0, save.bestCombo).ToString();
        gamesValue.text = Mathf.Max(0, save.totalGames).ToString();
        shotsValue.text = Mathf.Max(0, save.totalShots).ToString();
        hitsValue.text = Mathf.Max(0, save.totalHits).ToString();
        rankValue.text = Mathf.Max(1, save.playerRank).ToString();
    }

    private void CloseImmediate()
    {
        if (root == null)
            return;
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        root.SetActive(false);
    }

    private static void CreateStat(Transform parent, string label, float y, out Text value)
    {
        Image card = CreateImage(parent, label.Replace(" ", "") + "Card", new Color(0.18f, 0.095f, 0.055f, 1f));
        RectTransform rect = card.rectTransform;
        rect.anchorMin = new Vector2(0.10f, y);
        rect.anchorMax = new Vector2(0.90f, y + 0.105f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text name = CreateText(card.transform, "Label", label, 29, TextAnchor.MiddleLeft);
        SetRect(name.rectTransform, new Vector2(0.04f, 0f), new Vector2(0.62f, 1f));
        value = CreateText(card.transform, "Value", "0", 39, TextAnchor.MiddleRight);
        value.color = FruitGardenUITheme.LeafGreen;
        SetRect(value.rectTransform, new Vector2(0.60f, 0f), new Vector2(0.95f, 1f));
    }

    private static void CreateSmallStat(Transform parent, string label, float x1, float x2, out Text value)
    {
        Text name = CreateText(parent, label + "Label", label, 22, TextAnchor.MiddleCenter);
        SetRect(name.rectTransform, new Vector2(x1, 0.14f), new Vector2(x2, 0.20f));
        value = CreateText(parent, label + "Value", "0", 34, TextAnchor.MiddleCenter);
        value.color = FruitGardenUITheme.LeafGreen;
        SetRect(value.rectTransform, new Vector2(x1, 0.08f), new Vector2(x2, 0.15f));
    }

    private static Button CreateButton(Transform parent, string name, string label)
    {
        Image image = CreateImage(parent, name, FruitGardenUITheme.OrchardBrown);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText(image.transform, "Text", label, 24, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        MainMenuButtonVisualStyle.Apply(button, image, text);
        return button;
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        return image;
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

    private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect)
    {
        SetRect(rect, Vector2.zero, Vector2.one);
    }
}
