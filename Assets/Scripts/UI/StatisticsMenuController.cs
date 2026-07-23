using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public readonly struct StatisticDisplayEntry
{
    public readonly string Label;
    public readonly string FormattedValue;
    public readonly int DisplayOrder;

    public StatisticDisplayEntry(string label, string value, int order)
    {
        Label = label;
        FormattedValue = value;
        DisplayOrder = order;
    }
}

/// <summary>Liste verticale des statistiques persistantes du joueur.</summary>
public sealed class StatisticsMenuController : MonoBehaviour
{
    public bool IsOpen => root != null && root.activeSelf;

    private GameObject root;
    private CanvasGroup group;
    private RectTransform safeAreaRect;
    private RectTransform panelRect;
    private RectTransform listContent;
    private Button closeButton;
    private Vector2 lastScreenSize;
    private bool embedded;
    private GameManager subscribedGameManager;

    public void Initialize(MainMenuView view)
    {
        BuildStandalone();
        Subscribe();
        CloseImmediate();
    }

    public void InitializeEmbedded(Transform parent)
    {
        embedded = true;
        root = new GameObject("StatisticsTabContent");
        root.transform.SetParent(parent, false);
        Stretch(root.AddComponent<RectTransform>());
        Image panel = CreateImage(
            root.transform,
            "Panel",
            new Color(0.10f, 0.052f, 0.022f, 0.96f));
        Stretch(panel.rectTransform);
        BuildScrollableList(
            panel.transform,
            new Vector2(0.045f, 0.04f),
            new Vector2(0.955f, 0.96f));
        Subscribe();
        Refresh();
    }

    public void Open()
    {
        if (root == null)
            BuildStandalone();
        Refresh();
        root.SetActive(true);
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
        UpdateResponsiveLayout(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close() => CloseImmediate();

    private void OnEnable()
    {
        Subscribe();
        if (listContent != null)
            Refresh();
    }

    private void OnDisable()
    {
        if (subscribedGameManager != null)
            subscribedGameManager.SaveChanged -= HandleSaveChanged;
        subscribedGameManager = null;
    }

    private void Subscribe()
    {
        if (subscribedGameManager != null)
            subscribedGameManager.SaveChanged -= HandleSaveChanged;
        subscribedGameManager = GameManager.Instance;
        if (subscribedGameManager != null)
            subscribedGameManager.SaveChanged += HandleSaveChanged;
    }

    private void HandleSaveChanged(SaveData save)
    {
        if (IsOpen)
            Refresh();
    }

    private void Update()
    {
        if (!IsOpen || embedded)
            return;
        if (Input.GetKeyDown(KeyCode.Escape))
            Close();
        else
            UpdateResponsiveLayout(false);
    }

    private void BuildStandalone()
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
        Stretch(root.GetComponent<RectTransform>());

        Image dim = CreateImage(root.transform, "Dim", FruitGardenUITheme.NightPlum);
        Stretch(dim.rectTransform);
        GameObject safeArea = new GameObject("SafeArea");
        safeArea.transform.SetParent(root.transform, false);
        safeAreaRect = safeArea.AddComponent<RectTransform>();
        Stretch(safeAreaRect);

        Image panel = CreateImage(safeArea.transform, "Panel", Color.white);
        panel.sprite = FruitGardenUITheme.GetPanelSprite();
        panel.type = Image.Type.Sliced;
        panelRect = panel.rectTransform;
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot =
            new Vector2(0.5f, 0.5f);
        Outline border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = FruitGardenUITheme.RipeGold;
        border.effectDistance = new Vector2(4f, -4f);

        Text title = CreateText(
            panel.transform,
            "Title",
            "STATISTIQUES",
            46,
            TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.08f, 0.87f), new Vector2(0.92f, 0.97f));
        BuildScrollableList(
            panel.transform,
            new Vector2(0.07f, 0.15f),
            new Vector2(0.93f, 0.86f));

        closeButton = CreateButton(panel.transform, "Close", "RETOUR");
        SetRect(
            closeButton.GetComponent<RectTransform>(),
            new Vector2(0.76f, 0.035f),
            new Vector2(0.93f, 0.12f));
        closeButton.onClick.AddListener(Close);
    }

    private void BuildScrollableList(
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax)
    {
        Image viewport = CreateImage(
            parent,
            "StatisticsViewport",
            new Color(0.06f, 0.04f, 0.025f, 0.72f));
        SetRect(viewport.rectTransform, anchorMin, anchorMax);
        viewport.gameObject.AddComponent<RectMask2D>();

        GameObject content = new GameObject("StatisticsList");
        content.transform.SetParent(viewport.transform, false);
        listContent = content.AddComponent<RectTransform>();
        listContent.anchorMin = new Vector2(0f, 1f);
        listContent.anchorMax = new Vector2(1f, 1f);
        listContent.pivot = new Vector2(0.5f, 1f);
        listContent.offsetMin = Vector2.zero;
        listContent.offsetMax = Vector2.zero;

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 14, 14);
        layout.spacing = 8f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport.rectTransform;
        scroll.content = listContent;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
    }

    public void Refresh()
    {
        if (listContent == null)
            return;
        for (int index = listContent.childCount - 1; index >= 0; index--)
        {
            Transform stale = listContent.GetChild(index);
            stale.SetParent(null, false);
            Destroy(stale.gameObject);
        }

        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();
        if (save == null)
            return;

        GameServicesV2.Initialize();
        long totalExperience =
            GameServicesV2.Progression.GetTotalAccumulatedExperience(save);
        List<StatisticDisplayEntry> entries =
            BuildDisplayEntries(save, totalExperience);
        entries.Sort((left, right) =>
            left.DisplayOrder.CompareTo(right.DisplayOrder));
        for (int index = 0; index < entries.Count; index++)
            CreateRow(entries[index]);
        Canvas.ForceUpdateCanvases();
    }

    public static List<StatisticDisplayEntry> BuildDisplayEntries(
        SaveData save,
        long totalExperience)
    {
        var entries = new List<StatisticDisplayEntry>();
        if (save == null)
            return entries;
        entries.Add(new StatisticDisplayEntry(
            "TEMPS DE JEU",
            PlayTimeFormatter.Format(save.totalPlayTimeSeconds),
            0));
        entries.Add(new StatisticDisplayEntry(
            "EXP TOTALE",
            FormatExperience(totalExperience),
            10));
        entries.Add(new StatisticDisplayEntry(
            "PARTIES JOUÉES",
            FormatNumber(save.totalGames),
            20));
        entries.Add(new StatisticDisplayEntry(
            "MEILLEUR SCORE",
            FormatNumber(save.bestScore),
            30));
        entries.Add(new StatisticDisplayEntry(
            "MEILLEUR COMBO",
            FormatNumber(save.bestCombo),
            40));
        entries.Add(new StatisticDisplayEntry(
            "PLUS HAUT NIVEAU ATTEINT",
            FormatNumber(Mathf.Max(1, save.highestLevel)),
            50));
        entries.Add(new StatisticDisplayEntry(
            "CIBLES TOUCHÉES",
            FormatNumber(save.totalHits),
            60));
        entries.Add(new StatisticDisplayEntry(
            "FRUITS TOUCHÉS",
            FormatNumber(save.totalFruitsHit),
            70));
        entries.Add(new StatisticDisplayEntry(
            "LÉGUMES TOUCHÉS",
            FormatNumber(save.totalVegetablesHit),
            80));
        entries.Add(new StatisticDisplayEntry(
            "VICTIMES TOUCHÉES",
            FormatNumber(save.totalVictimHits),
            90));
        entries.Add(new StatisticDisplayEntry(
            "CIBLES GOLD TOUCHÉES",
            FormatNumber(save.goldTargetsHit),
            100));
        entries.Add(new StatisticDisplayEntry(
            "FRUITS GOLD TOUCHÉS",
            FormatNumber(SumCounts(save.goldFruitHitCountsById)),
            110));
        entries.Add(new StatisticDisplayEntry(
            "FIOLES GOLD TOUCHÉES",
            FormatNumber(save.goldHealingVialsCollected),
            120));
        return entries;
    }

    public static string FormatNumber(long value)
    {
        return (value < 0L ? 0L : value).ToString(
                "N0",
                CultureInfo.GetCultureInfo("fr-FR"))
            .Replace('\u00A0', ' ')
            .Replace('\u202F', ' ');
    }

    private static string FormatExperience(long experience)
    {
        return FormatNumber(experience) + " EXP";
    }

    private void CreateRow(StatisticDisplayEntry entry)
    {
        Image row = CreateImage(
            listContent,
            "StatisticRow_" + entry.DisplayOrder,
            new Color(0.18f, 0.095f, 0.055f, 1f));
        row.sprite = FruitGardenUITheme.GetPanelSprite();
        row.type = Image.Type.Sliced;
        row.raycastTarget = false;
        LayoutElement rowSize = row.gameObject.AddComponent<LayoutElement>();
        rowSize.minHeight = 76f;
        rowSize.preferredHeight = 76f;
        rowSize.flexibleHeight = 0f;

        HorizontalLayoutGroup columns =
            row.gameObject.AddComponent<HorizontalLayoutGroup>();
        columns.padding = new RectOffset(22, 22, 8, 8);
        columns.spacing = 18f;
        columns.childAlignment = TextAnchor.MiddleCenter;
        columns.childControlHeight = true;
        columns.childControlWidth = true;
        columns.childForceExpandHeight = true;
        columns.childForceExpandWidth = false;

        Text label = CreateText(
            row.transform,
            "Label",
            entry.Label,
            23,
            TextAnchor.MiddleLeft);
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 17;
        label.resizeTextMaxSize = 23;
        LayoutElement labelLayout = label.gameObject.AddComponent<LayoutElement>();
        labelLayout.minWidth = 240f;
        labelLayout.flexibleWidth = 1f;

        Text value = CreateText(
            row.transform,
            "Value",
            entry.FormattedValue,
            27,
            TextAnchor.MiddleRight);
        value.color = FruitGardenUITheme.LeafGreen;
        value.horizontalOverflow = HorizontalWrapMode.Wrap;
        value.verticalOverflow = VerticalWrapMode.Truncate;
        value.resizeTextForBestFit = true;
        value.resizeTextMinSize = 18;
        value.resizeTextMaxSize = 27;
        LayoutElement valueLayout = value.gameObject.AddComponent<LayoutElement>();
        valueLayout.minWidth = 250f;
        valueLayout.preferredWidth = 320f;
        valueLayout.flexibleWidth = 0f;

        StatisticCardView view =
            row.gameObject.AddComponent<StatisticCardView>();
        view.Initialize(label, value);
    }

    private void UpdateResponsiveLayout(bool force)
    {
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        if (!force && screen == lastScreenSize)
            return;
        lastScreenSize = screen;
        Rect safe = Screen.safeArea;
        if (Screen.width > 0 && Screen.height > 0)
        {
            safeAreaRect.anchorMin = new Vector2(
                safe.xMin / Screen.width,
                safe.yMin / Screen.height);
            safeAreaRect.anchorMax = new Vector2(
                safe.xMax / Screen.width,
                safe.yMax / Screen.height);
            safeAreaRect.offsetMin = Vector2.zero;
            safeAreaRect.offsetMax = Vector2.zero;
        }
        float aspect = Screen.height > 0
            ? Screen.width / (float)Screen.height
            : 16f / 9f;
        panelRect.sizeDelta = aspect < 1.55f
            ? new Vector2(1080f, 920f)
            : new Vector2(1280f, 850f);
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

    private static long SumCounts(List<TargetHitCountData> counts)
    {
        long total = 0L;
        if (counts == null)
            return total;
        for (int index = 0; index < counts.Count; index++)
            if (counts[index] != null)
                total += counts[index].count < 0 ? 0 : counts[index].count;
        return total;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label)
    {
        Image image = CreateImage(parent, name, FruitGardenUITheme.OrchardBrown);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText(
            image.transform,
            "Text",
            label,
            24,
            TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        MainMenuButtonVisualStyle.Apply(button, image, text);
        return button;
    }

    private static Image CreateImage(
        Transform parent,
        string name,
        Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static Text CreateText(
        Transform parent,
        string name,
        string value,
        int size,
        TextAnchor alignment)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = CinzelTypography.Bold;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(
        RectTransform rect,
        Vector2 min,
        Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect) =>
        SetRect(rect, Vector2.zero, Vector2.one);
}
