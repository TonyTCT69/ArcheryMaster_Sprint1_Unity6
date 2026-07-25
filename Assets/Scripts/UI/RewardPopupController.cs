using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-4800)]
public sealed class RewardPopupController : MonoBehaviour
{
    public static RewardPopupController Instance
    {
        get;
        private set;
    }

    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;

    public bool IsOpen
    {
        get;
        private set;
    }

    private float uiScale = 1f;
    private Vector2 uiOffset = Vector2.zero;
    private bool pointerWasDown;
    private float nextQueueCheck;

    private Texture2D panel;
    private Texture2D card;
    private Texture2D button;
    private Texture2D blueButton;
    private Texture2D titleRibbon;
    private Texture2D preview;

    private GUIStyle titleStyle;
    private GUIStyle nameStyle;
    private GUIStyle rarityStyle;
    private GUIStyle buttonStyle;

    private CollectionCategory rewardCategory;
    private int rewardItemId;
    private CollectionItemData rewardItem;
    private UIManager.Screen previousScreen =
        UIManager.Screen.MainMenu;

    private float previousTimeScale = 1f;


    private GameObject canvasRoot;
    private CanvasGroup canvasGroup;
    private Image canvasDimmer;
    private RectTransform safeAreaRect;
    private RectTransform canvasPanelRect;
    private Coroutine openAnimation;
    private RawImage canvasPreview;
    private Text canvasNameText;
    private Text canvasRarityText;
    private Rect lastSafeArea;
    private Vector2 lastScreenSize;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "RewardPopupController"
            );

        root.AddComponent<
            RewardPopupController
        >();

        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadAssets();
        UpdateUiTransform();
        BuildCanvas();
    }

    private void Update()
    {
        if (!IsOpen &&
            Time.unscaledTime >=
            nextQueueCheck)
        {
            nextQueueCheck =
                Time.unscaledTime +
                0.20f;

            TryOpenNextReward();
        }

        if (!IsOpen)
            return;

        UpdateCanvasSafeArea();
        UpdateCanvasLayout();
    }

    public bool TryOpenNextReward()
    {
        SaveData save =
            GetSave();

        if (save == null ||
            string.IsNullOrEmpty(
                save.pendingCosmeticRewards))
        {
            return false;
        }

        if (!TryReadFirstEntry(
                save.pendingCosmeticRewards,
                out CollectionCategory category,
                out int itemId))
        {
            RemoveFirstQueueEntry(save);
            SaveCurrentData(save);
            return false;
        }

        CollectionManager collection =
            CollectionManager.Instance;

        if (collection == null)
            return false;

        CollectionItemData item =
            collection.GetItem(
                category,
                itemId
            );

        if (item == null)
        {
            RemoveFirstQueueEntry(save);
            SaveCurrentData(save);
            return false;
        }

        rewardCategory =
            category;

        rewardItemId =
            itemId;

        rewardItem =
            item;

        preview =
            collection.LoadPreview(
                category,
                itemId
            );

        Open();
        return true;
    }

    public void Open()
    {
        if (IsOpen)
            return;

        previousScreen =
            UIManager.Instance != null
            ? UIManager.Instance.CurrentScreen
            : UIManager.Screen.MainMenu;

        previousTimeScale =
            Time.timeScale;

        Time.timeScale = 0f;
        IsOpen = true;
        pointerWasDown = false;

        if (UIManager.Instance != null)
            UIManager.Instance.ShowRewardPopup();

        RefreshCanvasContent();

        if (canvasRoot != null)
            canvasRoot.SetActive(true);

        UpdateCanvasSafeArea();
        UpdateCanvasLayout();

        if (openAnimation != null)
            StopCoroutine(openAnimation);

        openAnimation =
            StartCoroutine(
                PlayOpenAnimation()
            );
    }

    public void ContinueWithoutEquipping()
    {
        SaveData save =
            GetSave();

        if (save != null)
        {
            RemoveFirstQueueEntry(save);
            SaveCurrentData(save);
        }

        CloseAndContinueQueue();
    }

    public void EquipAndContinue()
    {
        CollectionManager collection =
            CollectionManager.Instance;

        if (collection != null)
        {
            collection.Equip(
                rewardCategory,
                rewardItemId
            );
        }

        SaveData save =
            GetSave();

        if (save != null)
        {
            RemoveFirstQueueEntry(save);
            SaveCurrentData(save);
        }

        CloseAndContinueQueue();
    }

    private void CloseAndContinueQueue()
    {
        IsOpen = false;
        pointerWasDown = false;

        if (openAnimation != null)
        {
            StopCoroutine(openAnimation);
            openAnimation = null;
        }

        if (canvasRoot != null)
            canvasRoot.SetActive(false);

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        if (canvasPanelRect != null)
        {
            canvasPanelRect.localScale =
                Vector3.one;

            canvasPanelRect.anchoredPosition =
                Vector2.zero;
        }

        preview = null;
        rewardItem = null;

        Time.timeScale =
            previousTimeScale;

        SaveData save =
            GetSave();

        if (save != null &&
            !string.IsNullOrEmpty(
                save.pendingCosmeticRewards))
        {
            nextQueueCheck =
                Time.unscaledTime +
                0.08f;

            return;
        }

        RestorePreviousScreen();
    }

    private void RestorePreviousScreen()
    {
        if (UIManager.Instance == null)
            return;

        switch (previousScreen)
        {
            case UIManager.Screen.Collection:
                UIManager.Instance.ShowCollection();
                break;

            case UIManager.Screen.Settings:
                UIManager.Instance.ShowSettings();
                break;

            case UIManager.Screen.HUD:
                UIManager.Instance.ShowHUD();
                break;

            case UIManager.Screen.Pause:
                UIManager.Instance.ShowPause();
                break;

            case UIManager.Screen.GameOver:
                UIManager.Instance.ShowGameOver();
                break;

            default:
                UIManager.Instance.ShowMainMenu();
                break;
        }
    }

    private void OnGUI()
    {
        // L'ancien rendu IMGUI est remplacé par le Canvas Unity.
    }

    private void BuildCanvas()
    {
        EnsureCanvasEventSystem();

        canvasRoot =
            new GameObject(
                "RewardPopupCanvas"
            );

        canvasRoot.transform.SetParent(
            transform,
            false
        );

        canvasGroup =
            canvasRoot.AddComponent<
                CanvasGroup
            >();

        Canvas canvas =
            canvasRoot.AddComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = 400;

        CanvasScaler scaler =
            canvasRoot.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(
                1920f,
                1080f
            );

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

        scaler.matchWidthOrHeight = 0.5f;

        canvasRoot.AddComponent<GraphicRaycaster>();

        GameObject dimmerObject =
            new GameObject(
                "Dimmer"
            );

        dimmerObject.transform.SetParent(
            canvasRoot.transform,
            false
        );

        Image dimmer =
            dimmerObject.AddComponent<Image>();

        canvasDimmer = dimmer;

        dimmer.color =
            new Color(
                0f,
                0f,
                0f,
                0.84f
            );

        dimmer.raycastTarget = true;
        CanvasStretch(dimmer.rectTransform);

        GameObject safeObject =
            new GameObject(
                "SafeArea"
            );

        safeObject.transform.SetParent(
            canvasRoot.transform,
            false
        );

        safeAreaRect =
            safeObject.AddComponent<RectTransform>();

        CanvasStretch(safeAreaRect);

        GameObject panelObject =
            new GameObject(
                "RewardPanel"
            );

        panelObject.transform.SetParent(
            safeAreaRect,
            false
        );

        Image panelImage =
            panelObject.AddComponent<Image>();

        panelImage.color =
            new Color(
                0.050f,
                0.070f,
                0.100f,
                0.995f
            );

        Outline outline =
            panelObject.AddComponent<Outline>();

        outline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

        outline.effectDistance =
            new Vector2(
                4f,
                -4f
            );

        canvasPanelRect =
            panelImage.rectTransform;

        canvasPanelRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        canvasPanelRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        canvasPanelRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        Text title =
            CreateCanvasText(
                canvasPanelRect,
                "Title",
                "NOUVEAU DÉBLOCAGE",
                42,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.28f,
                    1f
                )
            );

        SetCanvasRect(
            title.rectTransform,
            0.08f,
            0.82f,
            0.92f,
            0.96f
        );

        GameObject cardObject =
            new GameObject(
                "RewardCard"
            );

        cardObject.transform.SetParent(
            canvasPanelRect,
            false
        );

        Image cardImage =
            cardObject.AddComponent<Image>();

        cardImage.color =
            new Color(
                0.075f,
                0.095f,
                0.125f,
                1f
            );

        Outline cardOutline =
            cardObject.AddComponent<Outline>();

        cardOutline.effectColor =
            new Color(
                1f,
                1f,
                1f,
                0.10f
            );

        cardOutline.effectDistance =
            new Vector2(
                2f,
                -2f
            );

        RectTransform cardRect =
            cardImage.rectTransform;

        SetCanvasRect(
            cardRect,
            0.18f,
            0.28f,
            0.82f,
            0.80f
        );

        GameObject previewObject =
            new GameObject(
                "Preview"
            );

        previewObject.transform.SetParent(
            cardRect,
            false
        );

        canvasPreview =
            previewObject.AddComponent<RawImage>();

        canvasPreview.raycastTarget = false;

        SetCanvasRect(
            canvasPreview.rectTransform,
            0.18f,
            0.35f,
            0.82f,
            0.92f
        );

        canvasRarityText =
            CreateCanvasText(
                cardRect,
                "Rarity",
                "",
                21,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        SetCanvasRect(
            canvasRarityText.rectTransform,
            0.06f,
            0.17f,
            0.94f,
            0.34f
        );

        canvasNameText =
            CreateCanvasText(
                cardRect,
                "Name",
                "",
                30,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        SetCanvasRect(
            canvasNameText.rectTransform,
            0.05f,
            0.01f,
            0.95f,
            0.19f
        );

        CreateCanvasButton(
            canvasPanelRect,
            "EquipButton",
            "ÉQUIPER",
            new Vector2(
                -210f,
                -330f
            ),
            new Color(
                0.16f,
                0.48f,
                0.18f,
                1f
            ),
            EquipAndContinue
        );

        CreateCanvasButton(
            canvasPanelRect,
            "ContinueButton",
            "CONTINUER",
            new Vector2(
                210f,
                -330f
            ),
            new Color(
                0.20f,
                0.30f,
                0.46f,
                1f
            ),
            ContinueWithoutEquipping
        );

        lastSafeArea =
            new Rect(
                -1f,
                -1f,
                -1f,
                -1f
            );

        lastScreenSize =
            Vector2.zero;

        canvasRoot.SetActive(false);
    }

    private void RefreshCanvasContent()
    {
        if (rewardItem == null)
            return;

        canvasPreview.texture =
            preview;

        canvasNameText.text =
            rewardItem.Name;

        canvasRarityText.text =
            CollectionManager.GetRarityLabel(
                rewardItem.Rarity
            );

        canvasRarityText.color =
            CollectionManager.GetRarityColor(
                rewardItem.Rarity
            );
    }

    private void UpdateCanvasSafeArea()
    {
        if (safeAreaRect == null)
            return;

        Rect safe =
            Screen.safeArea;

        if (safe == lastSafeArea)
            return;

        lastSafeArea = safe;

        float width =
            Mathf.Max(
                1f,
                Screen.width
            );

        float height =
            Mathf.Max(
                1f,
                Screen.height
            );

        Vector2 min =
            safe.position;

        Vector2 max =
            safe.position +
            safe.size;

        min.x /= width;
        min.y /= height;
        max.x /= width;
        max.y /= height;

        safeAreaRect.anchorMin = min;
        safeAreaRect.anchorMax = max;
        safeAreaRect.offsetMin = Vector2.zero;
        safeAreaRect.offsetMax = Vector2.zero;

        lastScreenSize = Vector2.zero;
    }

    private System.Collections.IEnumerator PlayOpenAnimation()
    {
        if (canvasGroup == null ||
            canvasPanelRect == null)
        {
            yield break;
        }

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        canvasPanelRect.localScale =
            Vector3.one *
            0.78f;

        canvasPanelRect.anchoredPosition =
            new Vector2(
                0f,
                -54f
            );

        if (canvasDimmer != null)
        {
            Color dimmerColor =
                canvasDimmer.color;

            dimmerColor.a = 0f;
            canvasDimmer.color =
                dimmerColor;
        }

        float duration = 0.32f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed / duration
                );

            float easeOut =
                1f -
                Mathf.Pow(
                    1f - t,
                    3f
                );

            float bounce =
                easeOut +
                Mathf.Sin(
                    easeOut *
                    Mathf.PI
                ) *
                0.09f *
                (1f - easeOut);

            canvasGroup.alpha =
                Mathf.Clamp01(
                    t / 0.70f
                );

            canvasPanelRect.localScale =
                Vector3.one *
                Mathf.Lerp(
                    0.78f,
                    1f,
                    bounce
                );

            canvasPanelRect.anchoredPosition =
                Vector2.Lerp(
                    new Vector2(
                        0f,
                        -54f
                    ),
                    Vector2.zero,
                    easeOut
                );

            if (canvasDimmer != null)
            {
                Color dimmerColor =
                    canvasDimmer.color;

                dimmerColor.a =
                    Mathf.Lerp(
                        0f,
                        0.84f,
                        easeOut
                    );

                canvasDimmer.color =
                    dimmerColor;
            }

            yield return null;
        }

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        canvasPanelRect.localScale =
            Vector3.one;

        canvasPanelRect.anchoredPosition =
            Vector2.zero;

        openAnimation = null;
    }

    private void UpdateCanvasLayout()
    {
        Vector2 current =
            new Vector2(
                Screen.width,
                Screen.height
            );

        if (current == lastScreenSize)
            return;

        lastScreenSize = current;

        float maxHeight =
            Mathf.Max(
                700f,
                safeAreaRect.rect.height -
                36f
            );

        canvasPanelRect.sizeDelta =
            new Vector2(
                980f,
                Mathf.Min(
                    860f,
                    maxHeight
                )
            );
    }

    private static Text CreateCanvasText(
        Transform parent,
        string name,
        string value,
        int fontSize,
        FontStyle fontStyle,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject =
            new GameObject(name);

        textObject.transform.SetParent(
            parent,
            false
        );

        Text text =
            textObject.AddComponent<Text>();

        text.text = value;
        text.font = fontStyle == FontStyle.Normal
            ? CinzelTypography.Regular
            : CinzelTypography.Bold;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Normal;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;

        return text;
    }

    private static Button CreateCanvasButton(
        RectTransform parent,
        string name,
        string label,
        Vector2 position,
        Color color,
        UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject =
            new GameObject(name);

        buttonObject.transform.SetParent(
            parent,
            false
        );

        Image image =
            buttonObject.AddComponent<Image>();

        image.color = color;

        Outline outline =
            buttonObject.AddComponent<Outline>();

        outline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

        outline.effectDistance =
            new Vector2(
                3f,
                -3f
            );

        RectTransform rect =
            image.rectTransform;

        rect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        rect.anchoredPosition = position;

        rect.sizeDelta =
            new Vector2(
                380f,
                96f
            );

        Button button =
            buttonObject.AddComponent<Button>();

        button.targetGraphic = image;
        button.onClick.AddListener(action);

        Text text =
            CreateCanvasText(
                rect,
                "Label",
                label,
                25,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 21;
        text.resizeTextMaxSize = 25;
        CanvasStretchInset(text.rectTransform, 18f);

        MainMenuButtonVisualStyle.Apply(button, image, text);

        return button;
    }

    private static void SetCanvasRect(
        RectTransform rect,
        float minX,
        float minY,
        float maxX,
        float maxY)
    {
        rect.anchorMin =
            new Vector2(
                minX,
                minY
            );

        rect.anchorMax =
            new Vector2(
                maxX,
                maxY
            );

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void CanvasStretch(
        RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void CanvasStretchInset(
        RectTransform rect,
        float horizontalInset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(horizontalInset, 0f);
        rect.offsetMax = new Vector2(-horizontalInset, 0f);
    }

    private static void EnsureCanvasEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject eventSystem =
            new GameObject(
                "EventSystem"
            );

        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
        DontDestroyOnLoad(eventSystem);
    }

    private void GetLayout(
        out Rect equipRect,
        out Rect continueRect)
    {
        equipRect =
            new Rect(
                575f,
                825f,
                360f,
                95f
            );

        continueRect =
            new Rect(
                985f,
                825f,
                360f,
                95f
            );
    }

    private GUIStyle GetCurrentRarityStyle()
    {
        GUIStyle style =
            new GUIStyle(rarityStyle);

        style.normal.textColor =
            CollectionManager.GetRarityColor(
                rewardItem.Rarity
            );

        return style;
    }

    private SaveData GetSave()
    {
        if (GameManager.Instance != null)
            return GameManager.Instance.GetSharedSave();

        SaveData loaded = SaveSystem.Load();

        if (loaded == null)
            loaded = new SaveData();

        loaded.SanitizeForV4();
        return loaded;
    }

    private static bool TryReadFirstEntry(
        string queue,
        out CollectionCategory category,
        out int itemId)
    {
        category =
            CollectionCategory.Character;

        itemId = 0;

        if (string.IsNullOrEmpty(queue))
            return false;

        int separator =
            queue.IndexOf('|');

        string first =
            separator >= 0
            ? queue.Substring(0,separator)
            : queue;

        string[] parts =
            first.Split(',');

        if (parts.Length != 2 ||
            !int.TryParse(
                parts[0],
                out int categoryValue) ||
            !int.TryParse(
                parts[1],
                out itemId))
        {
            return false;
        }

        category =
            (CollectionCategory)
            Mathf.Clamp(
                categoryValue,
                0,
                3
            );

        itemId =
            Mathf.Max(
                0,
                itemId
            );

        return true;
    }

    private static void RemoveFirstQueueEntry(
        SaveData save)
    {
        if (save == null ||
            string.IsNullOrEmpty(
                save.pendingCosmeticRewards))
        {
            return;
        }

        int separator =
            save.pendingCosmeticRewards.IndexOf('|');

        save.pendingCosmeticRewards =
            separator >= 0
            ? save.pendingCosmeticRewards.Substring(
                separator + 1
            )
            : "";
    }

    private static void SaveCurrentData(
        SaveData save)
    {
        if (save == null)
            return;

        save.SanitizeForV4();

        if (GameManager.Instance != null)
        {
            if (!object.ReferenceEquals(
                    GameManager.Instance.Save,
                    save))
            {
                GameManager.Instance.ReplaceSharedSave(
                    save,
                    false
                );
            }

            GameManager.Instance.SaveGame();
        }
        else
        {
            SaveSystem.Save(save);
        }
    }

    private void LoadAssets()
    {
        panel =
            Resources.Load<Texture2D>(
                "Textures/UI/Theme/panel_iron_gold"
            );

        card =
            Resources.Load<Texture2D>(
                "Textures/UI/Theme/panel_iron_gold"
            );

        button =
            Resources.Load<Texture2D>(
                "Textures/UI/Theme/button_iron_gold"
            );

        blueButton =
            Resources.Load<Texture2D>(
                "Textures/UI/Theme/button_iron_gold"
            );

        titleRibbon =
            Resources.Load<Texture2D>(
                "Textures/UI/Theme/button_iron_gold"
            );

        SetPoint(panel);
        SetPoint(card);
        SetPoint(button);
        SetPoint(blueButton);
        SetPoint(titleRibbon);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle =
            RetroGUI.CreateStyle(
                45,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.20f
                )
            );

        nameStyle =
            RetroGUI.CreateStyle(
                34,
                TextAnchor.MiddleCenter,
                Color.white
            );

        rarityStyle =
            RetroGUI.CreateStyle(
                24,
                TextAnchor.MiddleCenter,
                Color.white
            );

        buttonStyle =
            RetroGUI.CreateStyle(
                28,
                TextAnchor.MiddleCenter,
                Color.white
            );
    }

    private void UpdateUiTransform()
    {
        Rect safe =
            Screen.safeArea;

        if (safe.width <= 1f ||
            safe.height <= 1f)
        {
            safe =
                new Rect(
                    0f,
                    0f,
                    Screen.width,
                    Screen.height
                );
        }

        float safeTop =
            Screen.height -
            safe.yMax;

        uiScale =
            Mathf.Min(
                safe.width /
                ReferenceWidth,
                safe.height /
                ReferenceHeight
            );

        uiScale =
            Mathf.Max(
                0.0001f,
                uiScale
            );

        uiOffset =
            new Vector2(
                safe.x +
                (
                    safe.width -
                    ReferenceWidth *
                    uiScale
                ) *
                0.5f,
                safeTop +
                (
                    safe.height -
                    ReferenceHeight *
                    uiScale
                ) *
                0.5f
            );
    }

    private Matrix4x4 GetUiMatrix()
    {
        return Matrix4x4.TRS(
            new Vector3(
                uiOffset.x,
                uiOffset.y,
                0f
            ),
            Quaternion.identity,
            new Vector3(
                uiScale,
                uiScale,
                1f
            )
        );
    }

    private static void SetPoint(
        Texture2D texture)
    {
        if (texture == null)
            return;

        texture.filterMode =
            FilterMode.Point;

        texture.wrapMode =
            TextureWrapMode.Clamp;

        texture.anisoLevel = 0;
    }

    private static void PlayClick()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClick();
    }
}
