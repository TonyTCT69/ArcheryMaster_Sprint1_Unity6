using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class AchievementMenuController : MonoBehaviour
{
    public bool IsOpen { get; private set; }
    public float LastClosedAt { get; private set; } = -10f;

    private SaveData save;
    private Texture2D panel;
    private Texture2D button;
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle smallStyle;
    private GUIStyle buttonStyle;
    private GUIStyle invisibleButtonStyle;
    private GameObject modalRoot;
    private CanvasGroup modalCanvasGroup;
    private RectTransform modalPanel;
    private Text modalTitle;
    private Text feedbackText;
    private readonly List<Button> categoryButtons = new List<Button>();
    private Vector2 scrollPosition;
    private ScrollRect achievementScroll;
    private RectTransform achievementContent;
    private int renderedCategoryIndex = -1;
    private int categoryIndex;
    private string claimFeedback = "";
    private float claimFeedbackUntil;
    private float claimPulseUntil;
    private string animatedAchievementId = "";
    private float rowAnimationStartedAt;
    private Vector2 lastScreenSize;

    private readonly string[] categoryNames =
    {
        "TOUS", "PROGRESSION", "SCORE", "COMBO",
        "ENDURANCE", "COLLECTION", "SPÉCIAL"
    };

    private void Awake()
    {
        panel = Resources.Load<Texture2D>("Textures/UI/Theme/panel_iron_gold");
        button = Resources.Load<Texture2D>("Textures/UI/Theme/button_iron_gold");
        if (panel != null) panel.filterMode = FilterMode.Point;
        if (button != null) button.filterMode = FilterMode.Point;
        save = GetCurrentSave();
    }

    private void Update()
    {
        if (!IsOpen) return;
        Vector2 screenSize = new Vector2(Screen.width, Screen.height);
        if (screenSize == lastScreenSize) return;
        lastScreenSize = screenSize;
        ConfigurePanelForCurrentAspect();
        Canvas.ForceUpdateCanvases();
        if (achievementContent != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(achievementContent);
    }

    public void Initialize(MainMenuView view)
    {
        modalRoot = new GameObject("AchievementsModalRoot",
            typeof(RectTransform), typeof(CanvasGroup));
        modalRoot.transform.SetParent(view.SafeAreaRect, false);
        RectTransform rootRect = modalRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        modalCanvasGroup = modalRoot.GetComponent<CanvasGroup>();

        GameObject blocker = new GameObject("InputBlocker",
            typeof(RectTransform), typeof(Image));
        blocker.transform.SetParent(modalRoot.transform, false);
        RectTransform blockerRect = blocker.GetComponent<RectTransform>();
        blockerRect.anchorMin = Vector2.zero;
        blockerRect.anchorMax = Vector2.one;
        blockerRect.offsetMin = Vector2.zero;
        blockerRect.offsetMax = Vector2.zero;
        Image blockerImage = blocker.GetComponent<Image>();
        blockerImage.color = new Color(0f, 0f, 0f, 0.82f);
        blockerImage.raycastTarget = true;
        BuildModalVisuals();
        modalRoot.SetActive(false);
    }

    public void Open()
    {
        save = GetCurrentSave();
        categoryIndex = 0;
        StopAllCoroutines();
        if (modalRoot != null)
        {
            modalRoot.transform.SetAsLastSibling();
            modalRoot.SetActive(true);
            modalCanvasGroup.alpha = 1f;
            modalCanvasGroup.interactable = true;
            modalCanvasGroup.blocksRaycasts = true;
        }
        IsOpen = true;
        rowAnimationStartedAt = Time.unscaledTime;
        ConfigurePanelForCurrentAspect();
        RefreshTitle();
        RefreshScrollableList(true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        LastClosedAt = Time.unscaledTime;
        StartCoroutine(ReleaseModalNextFrame());
    }

    private IEnumerator ReleaseModalNextFrame()
    {
        yield return null;
        if (IsOpen || modalRoot == null) yield break;
        modalCanvasGroup.interactable = false;
        modalCanvasGroup.blocksRaycasts = false;
        modalCanvasGroup.alpha = 0f;
        modalRoot.SetActive(false);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.038f), 22, 42)
        };
        titleStyle.normal.textColor = new Color(1f, 0.76f, 0.20f);
        textStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            clipping = TextClipping.Clip,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.018f), 13, 22)
        };
        textStyle.normal.textColor = FruitGardenUITheme.Cream;
        smallStyle = new GUIStyle(textStyle)
        {
            fontStyle = FontStyle.Normal,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.014f), 11, 18)
        };
        buttonStyle = new GUIStyle(textStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.016f), 12, 19)
        };
        invisibleButtonStyle = new GUIStyle(GUIStyle.none);
    }

    private Rect GetPanelRect()
    {
        float width = Mathf.Min(Screen.width * 0.94f, 1240f);
        float height = Screen.height * 0.90f;
        return new Rect((Screen.width - width) * 0.5f,
            Screen.height * 0.045f, width, height);
    }

    private List<int> GetSorted()
    {
        bool all = categoryIndex == 0;
        AchievementCategory category =
            (AchievementCategory)Mathf.Max(0, categoryIndex - 1);
        List<int> result = AchievementSystem.GetFiltered(all, category);
        result.Sort((left, right) =>
        {
            int leftOrder = GetStateOrder(left);
            int rightOrder = GetStateOrder(right);
            int state = leftOrder.CompareTo(rightOrder);
            return state != 0 ? state : left.CompareTo(right);
        });
        return result;
    }

    private int GetStateOrder(int index)
    {
        bool complete = AchievementSystem.IsComplete(save, index);
        bool claimed = AchievementSystem.IsClaimed(save, index);
        if (complete && !claimed) return 0;
        return claimed ? 2 : 1;
    }

    private void DrawTexture(Rect rect, Texture texture, Color tint)
    {
        Color previous = GUI.color;
        GUI.color = tint;
        GUI.DrawTexture(rect, texture != null ? texture : Texture2D.whiteTexture,
            ScaleMode.StretchToFill);
        GUI.color = previous;
    }

    private void DrawButton(Rect rect, string label, bool enabled = true)
    {
        DrawTexture(rect, button, enabled ? Color.white :
            new Color(0.46f, 0.46f, 0.46f, 1f));
        GUIStyle style = new GUIStyle(buttonStyle);
        style.normal.textColor = enabled ? FruitGardenUITheme.Cream :
            new Color(0.72f, 0.72f, 0.72f);
        GUI.Label(rect, label, style);
    }

    private void OnGUI()
    {
        return;
#pragma warning disable CS0162
        if (!IsOpen) return;
        EnsureStyles();
        GUI.depth = -1000;
        DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
            Texture2D.whiteTexture, new Color(0f, 0f, 0f, 0.82f));

        Rect p = GetPanelRect();
        DrawTexture(p, panel, Color.white);
        GUI.Label(new Rect(p.x, p.y + p.height * 0.018f, p.width,
            p.height * 0.085f), "SUCCÈS  " +
            AchievementSystem.CountClaimed(save) + " / " +
            AchievementSystem.Count, titleStyle);

        DrawCategories(p);
        DrawAchievementList(p);

        Rect closeRect = new Rect(p.x + p.width * 0.39f,
            p.y + p.height * 0.916f, p.width * 0.22f, p.height * 0.060f);
        DrawButton(closeRect, "FERMER");
        if (GUI.Button(closeRect, GUIContent.none, invisibleButtonStyle))
            Close();

        if (Time.unscaledTime < claimFeedbackUntil)
            GUI.Label(new Rect(p.x, p.y + p.height * 0.865f, p.width,
                p.height * 0.04f), claimFeedback, buttonStyle);
#pragma warning restore CS0162
    }

    private void DrawCategories(Rect p)
    {
        float gap = Mathf.Max(3f, p.width * 0.005f);
        float width = (p.width * 0.91f - gap * (categoryNames.Length - 1)) /
            categoryNames.Length;
        float x = p.x + p.width * 0.045f;
        Rect rect = new Rect(x, p.y + p.height * 0.105f,
            width, p.height * 0.055f);
        for (int i = 0; i < categoryNames.Length; i++)
        {
            rect.x = x + i * (width + gap);
            DrawButton(rect, categoryNames[i], i == categoryIndex);
            if (GUI.Button(rect, GUIContent.none, invisibleButtonStyle))
            {
                categoryIndex = i;
                AudioManager.Instance.PlayClick();
            }
        }
    }

    private void DrawAchievementList(Rect p)
    {
        if (achievementScroll == null)
            BuildScrollableList();
        if (renderedCategoryIndex != categoryIndex)
            RefreshScrollableList(true);
        return;
#pragma warning disable CS0162
        List<int> sorted = GetSorted();
        Rect viewport = new Rect(p.x + p.width * 0.045f,
            p.y + p.height * 0.176f, p.width * 0.91f, p.height * 0.68f);
        float rowHeight = Mathf.Clamp(p.height * 0.145f, 104f, 154f);
        float gap = Mathf.Clamp(p.height * 0.012f, 7f, 14f);
        float contentHeight = Mathf.Max(viewport.height,
            sorted.Count * (rowHeight + gap));
        Rect content = new Rect(0f, 0f, viewport.width - 18f, contentHeight);
        scrollPosition = GUI.BeginScrollView(viewport, scrollPosition, content,
            false, true);
        for (int row = 0; row < sorted.Count; row++)
        {
            Rect rect = new Rect(2f, row * (rowHeight + gap),
                content.width - 4f, rowHeight);
            DrawAchievementRow(rect, sorted[row], row);
        }
        GUI.EndScrollView();
#pragma warning restore CS0162
    }

    private void DrawAchievementRow(Rect rect, int index, int row)
    {
        RuntimeAchievementDefinition achievement = AchievementSystem.All[index];
        int progress = AchievementSystem.GetProgress(save, index);
        bool complete = AchievementSystem.IsComplete(save, index);
        bool claimed = AchievementSystem.IsClaimed(save, index);
        bool canClaim = complete && !claimed;

        float intro = Mathf.Clamp01((Time.unscaledTime -
            rowAnimationStartedAt - row * 0.025f) / 0.14f);
        if (animatedAchievementId == achievement.Id)
            intro = Mathf.Clamp01((Time.unscaledTime -
                rowAnimationStartedAt) / 0.14f);
        Rect animatedRect = rect;
        animatedRect.x += (1f - intro) * 18f;
        Color rowTint = complete
            ? new Color(1f, 0.94f, 0.76f, intro)
            : new Color(0.84f, 0.74f, 0.60f, intro);
        DrawTexture(animatedRect, panel, rowTint);

        float iconSize = rect.height * 0.62f;
        Rect iconRect = new Rect(animatedRect.x + rect.width * 0.025f,
            animatedRect.y + (rect.height - iconSize) * 0.5f,
            iconSize, iconSize);
        Sprite icon = achievement.Rewards.Length > 0
            ? achievement.Rewards[0].previewSprite : null;
        if (icon != null)
            GUI.DrawTexture(iconRect, icon.texture, ScaleMode.ScaleToFit, true);

        float centerX = animatedRect.x + rect.width * 0.15f;
        float centerWidth = rect.width * 0.58f;
        GUI.Label(new Rect(centerX, rect.y + rect.height * 0.05f,
            centerWidth, rect.height * 0.22f), achievement.Name, textStyle);
        GUI.Label(new Rect(centerX, rect.y + rect.height * 0.25f,
            centerWidth, rect.height * 0.27f), achievement.Description, smallStyle);

        string rewards = FormatRewards(achievement);
        GUIStyle rewardStyle = new GUIStyle(smallStyle);
        rewardStyle.normal.textColor = new Color(1f, 0.80f, 0.30f);
        GUI.Label(new Rect(centerX, rect.y + rect.height * 0.50f,
            centerWidth, rect.height * 0.20f), rewards, rewardStyle);

        float ratio = achievement.Target > 0
            ? Mathf.Clamp01(progress / (float)achievement.Target) : 0f;
        Rect bar = new Rect(centerX, rect.y + rect.height * 0.75f,
            centerWidth * 0.72f, rect.height * 0.11f);
        DrawTexture(bar, Texture2D.whiteTexture,
            new Color(0.10f, 0.08f, 0.06f, 1f));
        Rect fill = bar;
        fill.width *= ratio;
        DrawTexture(fill, Texture2D.whiteTexture, complete
            ? new Color(0.96f, 0.72f, 0.14f)
            : new Color(0.32f, 0.68f, 0.28f));
        GUI.Label(new Rect(bar.x, bar.y - rect.height * 0.02f,
            bar.width, rect.height * 0.15f),
            Mathf.Min(progress, achievement.Target) + " / " +
            achievement.Target, buttonStyle);

        Rect action = new Rect(animatedRect.x + rect.width * 0.77f,
            rect.y + rect.height * 0.27f, rect.width * 0.20f,
            rect.height * 0.46f);
        string status = claimed ? "RÉCLAMÉ" : canClaim ? "RÉCLAMER" : "EN COURS";
        if (canClaim && Time.unscaledTime < claimPulseUntil)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 32f) * 0.035f;
            action = ScaleRect(action, pulse);
        }
        DrawButton(action, status, canClaim);
        if (canClaim && GUI.Button(action, GUIContent.none, invisibleButtonStyle))
            Claim(achievement);
    }

    private static Rect ScaleRect(Rect rect, float scale)
    {
        Vector2 center = rect.center;
        rect.width *= scale;
        rect.height *= scale;
        rect.center = center;
        return rect;
    }

    private static string FormatRewards(RuntimeAchievementDefinition achievement)
    {
        if (achievement.Rewards.Length == 0) return "Récompense";
        AchievementRewardDefinition reward = achievement.Rewards[0];
        List<string> parts = new List<string>();
        if (reward.goldAmount > 0) parts.Add("PIÈCES " + reward.goldAmount.ToString("N0"));
        if (reward.fragmentAmount > 0)
        {
            string fragmentLabel = AchievementSystem.GetFragmentRewardLabel(
                achievement.Id, reward.fragmentType);
            if (reward.fragmentAmount == 1 &&
                fragmentLabel.StartsWith("Fragments "))
                fragmentLabel = "Fragment " + fragmentLabel.Substring(10);
            parts.Add("+" + reward.fragmentAmount + " " + fragmentLabel);
        }
        if (!string.IsNullOrEmpty(reward.titleId)) parts.Add("TITRE");
        if (!string.IsNullOrEmpty(reward.avatarId)) parts.Add("AVATAR");
        if (reward.hasFeature) parts.Add(reward.displayName);
        return string.Join("   •   ", parts);
    }

    private void Claim(RuntimeAchievementDefinition achievement)
    {
        ClaimRewardResult result =
            AchievementSystem.TryClaimReward(save, achievement.Id);
        if (result == ClaimRewardResult.Success)
        {
            save = GetCurrentSave();
            claimFeedback = "RÉCOMPENSE RÉCLAMÉE";
            claimPulseUntil = Time.unscaledTime + 0.18f;
            animatedAchievementId = achievement.Id;
            rowAnimationStartedAt = Time.unscaledTime;
            RefreshScrollableList(false);
            RefreshTitle();
            AudioManager.Instance.PlayClick();
            AudioManager.Instance.Vibrate();
        }
        else
        {
            claimFeedback = "RÉCOMPENSE INDISPONIBLE";
            Debug.LogWarning("Échec de récupération du succès " +
                achievement.Id + " : " + result);
        }
        claimFeedbackUntil = Time.unscaledTime + 2f;
        if (feedbackText != null)
        {
            feedbackText.text = claimFeedback;
            feedbackText.gameObject.SetActive(true);
            CancelInvoke(nameof(HideFeedback));
            Invoke(nameof(HideFeedback), 2f);
        }
    }

    private static SaveData GetCurrentSave()
    {
        return GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();
    }

    private void BuildModalVisuals()
    {
        GameObject panelObject = new GameObject("AchievementsPanel",
            typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(modalRoot.transform, false);
        modalPanel = panelObject.GetComponent<RectTransform>();
        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.sprite = FruitGardenUITheme.GetPanelSprite();
        panelImage.type = Image.Type.Sliced;
        panelImage.color = Color.white;
        panelImage.raycastTarget = true;

        modalTitle = CreateText(modalPanel, "HeaderTitle", "", 38,
            TextAnchor.MiddleCenter);
        modalTitle.font = CinzelTypography.Bold;
        modalTitle.fontStyle = FontStyle.Bold;
        modalTitle.color = new Color(1f, 0.76f, 0.20f);
        modalTitle.raycastTarget = false;
        SetRect(modalTitle.rectTransform, new Vector2(0.04f, 0.89f),
            new Vector2(0.96f, 0.985f));

        GameObject categoryBar = new GameObject("CategoryBar",
            typeof(RectTransform), typeof(HorizontalLayoutGroup));
        categoryBar.transform.SetParent(modalPanel, false);
        RectTransform categoryRect = categoryBar.GetComponent<RectTransform>();
        SetRect(categoryRect, new Vector2(0.045f, 0.825f),
            new Vector2(0.955f, 0.89f));
        HorizontalLayoutGroup categoryLayout =
            categoryBar.GetComponent<HorizontalLayoutGroup>();
        categoryLayout.spacing = 6f;
        categoryLayout.childAlignment = TextAnchor.MiddleCenter;
        categoryLayout.childControlWidth = true;
        categoryLayout.childControlHeight = true;
        categoryLayout.childForceExpandWidth = true;
        categoryLayout.childForceExpandHeight = true;

        for (int i = 0; i < categoryNames.Length; i++)
        {
            int selectedIndex = i;
            Button category = CreateUiButton(categoryBar.transform,
                "Category_" + categoryNames[i], categoryNames[i]);
            category.GetComponentInChildren<Text>().fontSize = 17;
            category.onClick.AddListener(() => SelectCategory(selectedIndex));
            categoryButtons.Add(category);
        }

        feedbackText = CreateText(modalPanel, "Feedback", "", 20,
            TextAnchor.MiddleCenter);
        feedbackText.font = CinzelTypography.Bold;
        feedbackText.color = new Color(1f, 0.80f, 0.30f);
        feedbackText.raycastTarget = false;
        SetRect(feedbackText.rectTransform, new Vector2(0.08f, 0.095f),
            new Vector2(0.92f, 0.155f));
        feedbackText.gameObject.SetActive(false);

        Button close = CreateUiButton(modalPanel, "CloseButton", "FERMER");
        SetRect(close.GetComponent<RectTransform>(),
            new Vector2(0.39f, 0.025f), new Vector2(0.61f, 0.09f));
        close.onClick.AddListener(Close);

        BuildScrollableList();
        UpdateCategoryButtons();
    }

    private void ConfigurePanelForCurrentAspect()
    {
        if (modalPanel == null) return;
        float aspect = Screen.height > 0
            ? Screen.width / (float)Screen.height : 16f / 9f;
        float horizontalMargin = aspect >= 1.65f ? 0.18f : 0.035f;
        SetRect(modalPanel, new Vector2(horizontalMargin, 0.05f),
            new Vector2(1f - horizontalMargin, 0.95f));
    }

    private void RefreshTitle()
    {
        if (modalTitle != null)
            modalTitle.text = "SUCCÈS  " +
                AchievementSystem.CountClaimed(save) + " / " +
                AchievementSystem.Count;
    }

    private void SelectCategory(int index)
    {
        if (index == categoryIndex) return;
        categoryIndex = index;
        UpdateCategoryButtons();
        RefreshScrollableList(true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClick();
    }

    private void UpdateCategoryButtons()
    {
        for (int i = 0; i < categoryButtons.Count; i++)
            categoryButtons[i].interactable = i != categoryIndex;
    }

    private void HideFeedback()
    {
        if (feedbackText != null)
            feedbackText.gameObject.SetActive(false);
    }

    private void BuildScrollableList()
    {
        GameObject viewportObject = new GameObject("AchievementViewport",
            typeof(RectTransform), typeof(Image), typeof(RectMask2D),
            typeof(ScrollRect));
        viewportObject.transform.SetParent(modalPanel, false);
        RectTransform viewport = viewportObject.GetComponent<RectTransform>();
        SetRect(viewport, new Vector2(0.045f, 0.17f),
            new Vector2(0.955f, 0.82f));
        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.001f);
        viewportImage.raycastTarget = true;

        GameObject contentObject = new GameObject("Content",
            typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewportObject.transform, false);
        achievementContent = contentObject.GetComponent<RectTransform>();
        achievementContent.anchorMin = new Vector2(0f, 1f);
        achievementContent.anchorMax = new Vector2(1f, 1f);
        achievementContent.pivot = new Vector2(0.5f, 1f);
        achievementContent.anchoredPosition = Vector2.zero;
        achievementContent.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout =
            contentObject.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(4, 14, 4, 4);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        ContentSizeFitter fitter =
            contentObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        achievementScroll = viewportObject.GetComponent<ScrollRect>();
        achievementScroll.viewport = viewport;
        achievementScroll.content = achievementContent;
        achievementScroll.horizontal = false;
        achievementScroll.vertical = true;
        achievementScroll.inertia = true;
        achievementScroll.decelerationRate = 0.135f;
        achievementScroll.movementType = ScrollRect.MovementType.Elastic;
        achievementScroll.elasticity = 0.08f;
        achievementScroll.scrollSensitivity = 32f;
        RefreshScrollableList(true);
    }

    private void RefreshScrollableList(bool resetPosition)
    {
        if (achievementContent == null) return;
        for (int child = achievementContent.childCount - 1;
            child >= 0; child--)
            Destroy(achievementContent.GetChild(child).gameObject);
        List<int> sorted = GetSorted();
        for (int row = 0; row < sorted.Count; row++)
            CreateScrollableRow(sorted[row]);
        renderedCategoryIndex = categoryIndex;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(achievementContent);
        if (resetPosition && achievementScroll != null)
        {
            achievementScroll.StopMovement();
            achievementScroll.verticalNormalizedPosition = 1f;
        }
    }

    private void CreateScrollableRow(int index)
    {
        RuntimeAchievementDefinition achievement = AchievementSystem.All[index];
        int progress = AchievementSystem.GetProgress(save, index);
        bool complete = AchievementSystem.IsComplete(save, index);
        bool claimed = AchievementSystem.IsClaimed(save, index);
        bool canClaim = complete && !claimed;
        GameObject row = new GameObject("Achievement_" + achievement.Id,
            typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        row.transform.SetParent(achievementContent, false);
        Image background = row.GetComponent<Image>();
        background.sprite = FruitGardenUITheme.GetPanelSprite();
        background.type = Image.Type.Sliced;
        background.color = complete
            ? new Color(1f, 0.94f, 0.76f)
            : new Color(0.84f, 0.74f, 0.60f);
        background.raycastTarget = true;
        LayoutElement rowLayout = row.GetComponent<LayoutElement>();
        rowLayout.preferredHeight = 148f;
        rowLayout.minHeight = 116f;

        Text details = CreateText(row.transform, "Details",
            achievement.Name + "\n" + achievement.Description + "\n" +
            FormatRewards(achievement) + "\n" +
            Mathf.Min(progress, achievement.Target) + " / " +
            achievement.Target, 20, TextAnchor.MiddleLeft);
        SetRect(details.rectTransform, new Vector2(0.035f, 0.08f),
            new Vector2(0.75f, 0.92f));
        details.color = new Color(0.20f, 0.10f, 0.035f);
        details.raycastTarget = false;

        Button action = CreateUiButton(row.transform, "Claim",
            claimed ? "RÉCLAMÉ" : canClaim ? "RÉCLAMER" : "EN COURS");
        SetRect(action.GetComponent<RectTransform>(),
            new Vector2(0.77f, 0.25f), new Vector2(0.97f, 0.75f));
        action.interactable = canClaim;
        if (canClaim)
            action.onClick.AddListener(() => Claim(achievement));
    }

    private static Text CreateText(Transform parent, string name, string value,
        int fontSize, TextAnchor alignment)
    {
        GameObject element = new GameObject(name,
            typeof(RectTransform), typeof(Text));
        element.transform.SetParent(parent, false);
        Text text = element.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = fontSize;
        return text;
    }

    private static Button CreateUiButton(Transform parent, string name,
        string label)
    {
        GameObject element = new GameObject(name,
            typeof(RectTransform), typeof(Image), typeof(Button));
        element.transform.SetParent(parent, false);
        Image image = element.GetComponent<Image>();
        image.sprite = FruitGardenUITheme.GetButtonSprite();
        image.type = Image.Type.Sliced;
        Button result = element.GetComponent<Button>();
        Text text = CreateText(element.transform, "Label", label, 20,
            TextAnchor.MiddleCenter);
        SetRect(text.rectTransform, Vector2.zero, Vector2.one);
        text.color = FruitGardenUITheme.Cream;
        text.raycastTarget = false;
        return result;
    }

    private static void SetRect(RectTransform rect, Vector2 minimum,
        Vector2 maximum)
    {
        rect.anchorMin = minimum;
        rect.anchorMax = maximum;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
