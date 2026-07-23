using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Vue synthétique des statistiques persistantes du joueur.</summary>
public sealed class StatisticsMenuController : MonoBehaviour
{
    public bool IsOpen => root != null && root.activeSelf;

    private GameObject root;
    private CanvasGroup group;
    private RectTransform safeAreaRect;
    private RectTransform panelRect;
    private GridLayoutGroup grid;
    private Button closeButton;
    private Vector2 lastScreenSize;
    private StatisticCardView bestScore;
    private StatisticCardView highestLevel;
    private StatisticCardView playTime;
    private StatisticCardView games;
    private StatisticCardView earnedExperience;
    private StatisticCardView bestCombo;
    private StatisticCardView shots;
    private StatisticCardView hits;
    private StatisticCardView rank;
    private StatisticCardView fruits;
    private StatisticCardView vegetables;
    private StatisticCardView victims;
    private StatisticCardView goldTargets;
    private StatisticCardView goldFruits;
    private StatisticCardView goldHealingVials;
    private bool embedded;

    public void Initialize(MainMenuView view)
    {
        Build();
        CloseImmediate();
    }

    public void InitializeEmbedded(Transform parent)
    {
        embedded = true;
        root = new GameObject("StatisticsTabContent");
        root.transform.SetParent(parent, false);
        Stretch(root.AddComponent<RectTransform>());
        Image panel = CreateImage(root.transform, "Panel", new Color(0.10f, 0.052f, 0.022f, 0.96f));
        Stretch(panel.rectTransform);
        GameObject viewport = new GameObject("StatisticsViewport");
        viewport.transform.SetParent(panel.transform, false);
        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        SetRect(viewportRect, new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f));
        viewport.AddComponent<RectMask2D>();
        GameObject gridObject = new GameObject("StatisticsGrid");
        gridObject.transform.SetParent(viewport.transform, false);
        RectTransform gridRect = gridObject.AddComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0f, 1f);
        gridRect.anchorMax = new Vector2(1f, 1f);
        gridRect.pivot = new Vector2(0.5f, 1f);
        gridRect.offsetMin = Vector2.zero;
        gridRect.offsetMax = Vector2.zero;
        grid = gridObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        grid.spacing = new Vector2(14f, 12f);
        grid.cellSize = new Vector2(390f, 104f);
        grid.padding = new RectOffset(10, 10, 10, 10);
        ContentSizeFitter fitter = gridObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll = viewport.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = gridRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        bestScore=CreateCard(gridObject.transform,"MEILLEUR SCORE");
        highestLevel=CreateCard(gridObject.transform,"MEILLEUR NIVEAU");
        playTime=CreateCard(gridObject.transform,"TEMPS DE JEU");
        games=CreateCard(gridObject.transform,"PARTIES JOUEES");
        earnedExperience=CreateCard(gridObject.transform,"EXPERIENCE TOTALE");
        bestCombo=CreateCard(gridObject.transform,"MEILLEUR COMBO");
        shots=CreateCard(gridObject.transform,"CARREAUX TIRES");
        hits=CreateCard(gridObject.transform,"CIBLES TOUCHEES");
        fruits=CreateCard(gridObject.transform,"FRUITS TOUCHES");
        vegetables=CreateCard(gridObject.transform,"LEGUMES TOUCHES");
        victims=CreateCard(gridObject.transform,"VICTIMES TOUCHEES");
        goldTargets=CreateCard(gridObject.transform,"CIBLES GOLD");
        goldFruits=CreateCard(gridObject.transform,"FRUITS GOLD TOUCHES");
        goldHealingVials=CreateCard(gridObject.transform,"FIOLES GOLD TOUCHEES");
        rank=CreateCard(gridObject.transform,"RANG ACTUEL");
        Refresh();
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
        UpdateResponsiveLayout(true);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close() => CloseImmediate();

    private void Update()
    {
        if (!IsOpen || embedded)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
            Close();
        else
            UpdateResponsiveLayout(false);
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
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);
        Outline border = panel.gameObject.AddComponent<Outline>();
        border.effectColor = FruitGardenUITheme.RipeGold;
        border.effectDistance = new Vector2(4f, -4f);

        Text title = CreateText(panel.transform, "Title", "STATISTIQUES", 52, TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0.08f, 0.84f), new Vector2(0.92f, 0.97f));

        GameObject gridObject = new GameObject("StatisticsGrid");
        gridObject.transform.SetParent(panel.transform, false);
        RectTransform gridRect = gridObject.AddComponent<RectTransform>();
        SetRect(gridRect, new Vector2(0.065f, 0.15f), new Vector2(0.935f, 0.83f));
        grid = gridObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.childAlignment = TextAnchor.MiddleCenter;

        bestScore = CreateCard(gridObject.transform, "MEILLEUR SCORE");
        highestLevel = CreateCard(gridObject.transform, "MEILLEUR NIVEAU");
        playTime = CreateCard(gridObject.transform, "TEMPS DE JEU");
        games = CreateCard(gridObject.transform, "PARTIES JOUÉES");
        earnedExperience = CreateCard(
            gridObject.transform,
            "EXPÉRIENCE REMPORTÉE");
        bestCombo = CreateCard(gridObject.transform, "MEILLEUR COMBO");
        shots = CreateCard(gridObject.transform, "CARREAUX TIRÉS");
        hits = CreateCard(gridObject.transform, "TOUCHES");
        rank = CreateCard(gridObject.transform, "RANG ACTUEL");

        closeButton = CreateButton(panel.transform, "Close", "RETOUR");
        RectTransform closeRect = closeButton.GetComponent<RectTransform>();
        SetRect(closeRect, new Vector2(0.79f, 0.035f), new Vector2(0.94f, 0.12f));
        closeButton.onClick.AddListener(Close);
    }

    public void Refresh()
    {
        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();
        if (save == null)
            save = new SaveData();

        bestScore.SetValue(Mathf.Max(0, save.bestScore).ToString("N0"));
        highestLevel.SetValue(Mathf.Max(1, save.highestLevel).ToString("N0"));
        playTime.SetValue(PlayTimeFormatter.Format(save.totalPlayTimeSeconds));
        games.SetValue(Mathf.Max(0, save.totalGames).ToString("N0"));
        GameServicesV2.Initialize();
        long totalRankExperience =
            GameServicesV2.Progression.GetTotalAccumulatedExperience(save);
        earnedExperience.SetValue(
            FormatExperience(totalRankExperience));
        bestCombo.SetValue(Mathf.Max(0, save.bestCombo).ToString("N0"));
        shots.SetValue(Mathf.Max(0, save.totalShots).ToString("N0"));
        hits.SetValue(Mathf.Max(0, save.totalHits).ToString("N0"));
        rank.SetValue(Mathf.Max(1, save.playerRank).ToString("N0"));
        if(fruits!=null)fruits.SetValue(Mathf.Max(0L,save.totalFruitsHit).ToString("N0"));
        if(vegetables!=null)vegetables.SetValue(Mathf.Max(0L,save.totalVegetablesHit).ToString("N0"));
        if(victims!=null)victims.SetValue(Mathf.Max(0L,save.totalVictimHits).ToString("N0"));
        if(goldTargets!=null)goldTargets.SetValue(Mathf.Max(0L,save.goldTargetsHit).ToString("N0"));
        if(goldFruits!=null)goldFruits.SetValue(SumCounts(save.goldFruitHitCountsById).ToString("N0"));
        if(goldHealingVials!=null)goldHealingVials.SetValue(Mathf.Max(0L,save.goldHealingVialsCollected).ToString("N0"));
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

        float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
        bool narrow = aspect < 1.55f;
        int columns = narrow ? 2 : 3;
        int rows = Mathf.CeilToInt(9f / columns);
        panelRect.sizeDelta = narrow ? new Vector2(1120f, 940f) : new Vector2(1360f, 850f);
        grid.constraintCount = columns;
        grid.spacing = narrow ? new Vector2(20f, 16f) : new Vector2(22f, 18f);
        float availableWidth = panelRect.sizeDelta.x * 0.87f;
        float availableHeight = panelRect.sizeDelta.y * 0.68f;
        grid.cellSize = new Vector2(
            (availableWidth - grid.spacing.x * (columns - 1)) / columns,
            (availableHeight - grid.spacing.y * (rows - 1)) / rows);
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

    private static string FormatExperience(long experience)
    {
        long safeExperience = experience < 0L ? 0L : experience;
        string formatted = safeExperience.ToString(
            "N0",
            CultureInfo.GetCultureInfo("fr-FR"));
        return formatted
                   .Replace('\u00A0', ' ')
                   .Replace('\u202F', ' ') +
               " XP";
    }

    private static long SumCounts(System.Collections.Generic.List<TargetHitCountData> counts)
    {
        long total = 0L;
        if (counts == null) return total;
        for (int index = 0; index < counts.Count; index++)
            if (counts[index] != null)
                total += Mathf.Max(0, counts[index].count);
        return total;
    }

    private static StatisticCardView CreateCard(Transform parent, string label)
    {
        Image card = CreateImage(parent, label.Replace(" ", "") + "Card", new Color(0.18f, 0.095f, 0.055f, 1f));
        card.sprite = FruitGardenUITheme.GetPanelSprite();
        card.type = Image.Type.Sliced;
        card.raycastTarget = false;
        Outline outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(FruitGardenUITheme.RipeGold.r, FruitGardenUITheme.RipeGold.g, FruitGardenUITheme.RipeGold.b, 0.65f);
        outline.effectDistance = new Vector2(2f, -2f);

        Text name = CreateText(card.transform, "Label", label, 23, TextAnchor.LowerCenter);
        name.color = new Color(1f, 0.86f, 0.62f, 1f);
        name.horizontalOverflow = HorizontalWrapMode.Wrap;
        name.verticalOverflow = VerticalWrapMode.Truncate;
        name.resizeTextForBestFit = true;
        name.resizeTextMinSize = 16;
        name.resizeTextMaxSize = 23;
        SetRect(name.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.94f));
        Text value = CreateText(card.transform, "Value", "0", 38, TextAnchor.UpperCenter);
        value.color = FruitGardenUITheme.LeafGreen;
        value.horizontalOverflow = HorizontalWrapMode.Wrap;
        value.verticalOverflow = VerticalWrapMode.Truncate;
        value.resizeTextForBestFit = true;
        value.resizeTextMinSize = 20;
        value.resizeTextMaxSize = 38;
        SetRect(value.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.50f));

        StatisticCardView view = card.gameObject.AddComponent<StatisticCardView>();
        view.Initialize(name, value);
        return view;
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
        text.font = CinzelTypography.Bold;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyle.Normal;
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

    private static void Stretch(RectTransform rect) => SetRect(rect, Vector2.zero, Vector2.one);
}
