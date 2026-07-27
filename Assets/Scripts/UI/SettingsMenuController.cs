using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(-5050)]
public sealed class SettingsMenuController : MonoBehaviour
{
    public static SettingsMenuController Instance
    {
        get;
        private set;
    }

    public bool IsOpen
    {
        get;
        private set;
    }

    private GameObject root;
    private GameObject resetConfirmation;
    private RectTransform safeAreaRect;
    private RectTransform panelRect;

    private Text musicValue;
    private Text soundValue;
    private Text vibrationValue;
    private Text shakeValue;
    private Text qualityValue;

    private Image musicButtonImage;
    private Image soundButtonImage;
    private Image vibrationButtonImage;
    private Image shakeButtonImage;
    private Image qualityButtonImage;

    private Rect lastSafeArea;
    private Vector2 lastScreenSize;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject host =
            new GameObject(
                "SettingsMenuController"
            );

        host.AddComponent<
            SettingsMenuController
        >();

        DontDestroyOnLoad(
            host
        );
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(
                gameObject
            );

            return;
        }

        Instance = this;

        DontDestroyOnLoad(
            gameObject
        );

        Build();
    }

    private void OnEnable()
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.SettingsChanged +=
                RefreshValues;
        }
    }

    private void OnDisable()
    {
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.SettingsChanged -=
                RefreshValues;
        }
    }

    private void Update()
    {
        if (!IsOpen ||
            root == null)
        {
            return;
        }

        UpdateSafeArea();
        UpdateResponsiveLayout();
        RefreshValues();
    }

    public void Open()
    {
        IsOpen = true;

        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.ReloadSave();
            SettingsManager.Instance.ApplyAll();
        }

        if (UIManager.Instance != null)
            UIManager.Instance.ShowSettings();

        if (root != null)
        {
            root.SetActive(
                true
            );
        }

        UpdateSafeArea();
        UpdateResponsiveLayout();
        RefreshValues();
    }

    public void Close()
    {
        IsOpen = false;

        if (root != null)
        {
            root.SetActive(
                false
            );
        }

        if (UIManager.Instance != null)
            UIManager.Instance.ShowMainMenu();

        PlayClick();
    }

    private void Build()
    {
        EnsureEventSystem();

        root =
            new GameObject(
                "SettingsCanvas"
            );

        root.transform.SetParent(
            transform,
            false
        );

        Canvas canvas =
            root.AddComponent<
                Canvas
            >();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder =
            320;

        CanvasScaler scaler =
            root.AddComponent<
                CanvasScaler
            >();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode
                .ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(
                1920f,
                1080f
            );

        scaler.screenMatchMode =
            CanvasScaler.ScreenMatchMode
                .MatchWidthOrHeight;

        scaler.matchWidthOrHeight =
            0.5f;

        root.AddComponent<
            GraphicRaycaster
        >();

        GameObject dimmerObject =
            new GameObject(
                "Dimmer"
            );

        dimmerObject.transform.SetParent(
            root.transform,
            false
        );

        Image dimmer =
            dimmerObject.AddComponent<
                Image
            >();

        dimmer.color =
            new Color(
                0.015f,
                0.025f,
                0.040f,
                0.96f
            );

        dimmer.raycastTarget =
            true;

        Stretch(
            dimmer.rectTransform
        );

        GameObject safe =
            new GameObject(
                "SafeArea"
            );

        safe.transform.SetParent(
            root.transform,
            false
        );

        safeAreaRect =
            safe.AddComponent<
                RectTransform
            >();

        Stretch(
            safeAreaRect
        );

        GameObject panelObject =
            new GameObject(
                "SettingsPanel"
            );

        panelObject.transform.SetParent(
            safeAreaRect,
            false
        );

        Image panel =
            panelObject.AddComponent<
                Image
            >();

        panel.color =
            new Color(
                0.045f,
                0.060f,
                0.085f,
                0.995f
            );

        Outline panelOutline =
            panelObject.AddComponent<
                Outline
            >();

        panelOutline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

        panelOutline.effectDistance =
            new Vector2(
                4f,
                -4f
            );

        panelRect =
            panel.rectTransform;

        panelRect.anchorMin =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.anchorMax =
            new Vector2(
                0.5f,
                0.5f
            );

        panelRect.pivot =
            new Vector2(
                0.5f,
                0.5f
            );

        CreateTitle();
        CreateSettingsRows();
        CreateBottomButtons();
        CreateResetConfirmation();

        lastSafeArea =
            new Rect(
                -1f,
                -1f,
                -1f,
                -1f
            );

        lastScreenSize =
            Vector2.zero;

        root.SetActive(
            false
        );
    }

    private void CreateTitle()
    {
        Text title =
            CreateText(
                panelRect,
                "Title",
                "PARAMÈTRES",
                48,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.28f,
                    1f
                )
            );

        RectTransform titleRect =
            title.rectTransform;

        titleRect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        titleRect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        titleRect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        titleRect.anchoredPosition =
            new Vector2(
                0f,
                -22f
            );

        titleRect.sizeDelta =
            new Vector2(
                760f,
                70f
            );

        Text subtitle =
            CreateText(
                panelRect,
                "Subtitle",
                "AUDIO, RETOURS ET PERFORMANCE",
                22,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(
                    0.65f,
                    0.74f,
                    0.84f,
                    1f
                )
            );

        RectTransform subtitleRect =
            subtitle.rectTransform;

        subtitleRect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        subtitleRect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        subtitleRect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        subtitleRect.anchoredPosition =
            new Vector2(
                0f,
                -78f
            );

        subtitleRect.sizeDelta =
            new Vector2(
                760f,
                36f
            );
    }

    private void CreateSettingsRows()
    {
        CreateToggleRow(
            "MusicRow",
            "MUSIQUE",
            "Active ou coupe la musique.",
            165f,
            HandleMusic,
            out musicValue,
            out musicButtonImage
        );

        CreateToggleRow(
            "SoundRow",
            "SONS",
            "Effets sonores et interface.",
            265f,
            HandleSound,
            out soundValue,
            out soundButtonImage
        );

        CreateToggleRow(
            "VibrationRow",
            "VIBRATIONS",
            "Retour haptique lors des impacts.",
            365f,
            HandleVibration,
            out vibrationValue,
            out vibrationButtonImage
        );

        CreateToggleRow(
            "ShakeRow",
            "SECOUSSES",
            "Mouvements de caméra lors des tirs.",
            465f,
            HandleShake,
            out shakeValue,
            out shakeButtonImage
        );

        CreateToggleRow(
            "QualityRow",
            "QUALITÉ",
            "Touchez pour changer le niveau graphique.",
            565f,
            HandleQuality,
            out qualityValue,
            out qualityButtonImage
        );
    }

    private void CreateToggleRow(
        string name,
        string label,
        string hint,
        float topPosition,
        UnityEngine.Events.UnityAction action,
        out Text valueText,
        out Image buttonImage)
    {
        GameObject rowObject =
            new GameObject(
                name
            );

        rowObject.transform.SetParent(
            panelRect,
            false
        );

        Image row =
            rowObject.AddComponent<
                Image
            >();

        row.color =
            new Color(
                0.075f,
                0.095f,
                0.125f,
                1f
            );

        Outline rowOutline =
            rowObject.AddComponent<
                Outline
            >();

        rowOutline.effectColor =
            new Color(
                1f,
                1f,
                1f,
                0.08f
            );

        rowOutline.effectDistance =
            new Vector2(
                2f,
                -2f
            );

        RectTransform rowRect =
            row.rectTransform;

        rowRect.anchorMin =
            new Vector2(
                0.5f,
                1f
            );

        rowRect.anchorMax =
            new Vector2(
                0.5f,
                1f
            );

        rowRect.pivot =
            new Vector2(
                0.5f,
                1f
            );

        rowRect.anchoredPosition =
            new Vector2(
                0f,
                -topPosition
            );

        rowRect.sizeDelta =
            new Vector2(
                760f,
                88f
            );

        Text labelText =
            CreateText(
                rowRect,
                "Label",
                label,
                22,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                Color.white
            );

        labelText.rectTransform.anchorMin =
            new Vector2(
                0f,
                0.42f
            );

        labelText.rectTransform.anchorMax =
            new Vector2(
                0.56f,
                1f
            );

        labelText.rectTransform.offsetMin =
            new Vector2(
                24f,
                0f
            );

        labelText.rectTransform.offsetMax =
            new Vector2(
                -10f,
                -4f
            );

        Text hintText =
            CreateText(
                rowRect,
                "Hint",
                hint,
                16,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                new Color(
                    0.62f,
                    0.70f,
                    0.80f,
                    1f
                )
            );

        hintText.rectTransform.anchorMin =
            new Vector2(
                0f,
                0f
            );

        hintText.rectTransform.anchorMax =
            new Vector2(
                0.58f,
                0.48f
            );

        hintText.rectTransform.offsetMin =
            new Vector2(
                24f,
                8f
            );

        hintText.rectTransform.offsetMax =
            new Vector2(
                -10f,
                0f
            );

        GameObject buttonObject =
            new GameObject(
                "Action"
            );

        buttonObject.transform.SetParent(
            rowRect,
            false
        );

        buttonImage =
            buttonObject.AddComponent<
                Image
            >();

        RectTransform buttonRect =
            buttonImage.rectTransform;

        buttonRect.anchorMin =
            new Vector2(
                1f,
                0.5f
            );

        buttonRect.anchorMax =
            new Vector2(
                1f,
                0.5f
            );

        buttonRect.pivot =
            new Vector2(
                1f,
                0.5f
            );

        buttonRect.anchoredPosition =
            new Vector2(
                -26f,
                0f
            );

        buttonRect.sizeDelta =
            new Vector2(
                235f,
                60f
            );

        Outline buttonOutline =
            buttonObject.AddComponent<
                Outline
            >();

        buttonOutline.effectColor =
            new Color(
                0.84f,
                0.58f,
                0.18f,
                1f
            );

        buttonOutline.effectDistance =
            new Vector2(
                2f,
                -2f
            );

        Button button =
            buttonObject.AddComponent<
                Button
            >();

        button.targetGraphic =
            buttonImage;

        button.onClick.AddListener(
            action
        );

        valueText =
            CreateText(
                buttonRect,
                "Value",
                "—",
                20,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        Stretch(
            valueText.rectTransform
        );

        MainMenuButtonVisualStyle.Apply(
            button,
            buttonImage,
            valueText
        );
    }

    private void CreateBottomButtons()
    {
        CreateActionButton(
            "ResetButton",
            "RÉGLAGES RECOMMANDÉS",
            new Vector2(
                -285f,
                30f
            ),
            new Vector2(
                280f,
                78f
            ),
            new Color(
                0.20f,
                0.30f,
                0.46f,
                1f
            ),
            HandleReset
        );

        CreateActionButton(
            "ResetProgressButton",
            "TOUT RECOMMENCER",
            new Vector2(0f, 30f),
            new Vector2(260f, 78f),
            new Color(0.58f, 0.16f, 0.08f, 1f),
            OpenResetConfirmation
        );

        CreateActionButton(
            "CloseButton",
            "FERMER",
            new Vector2(
                270f,
                30f
            ),
            new Vector2(
                240f,
                78f
            ),
            new Color(
                0.16f,
                0.48f,
                0.18f,
                1f
            ),
            Close
        );
    }

    private void CreateActionButton(
        string name,
        string label,
        Vector2 position,
        Vector2 size,
        Color color,
        UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject =
            new GameObject(
                name
            );

        buttonObject.transform.SetParent(
            panelRect,
            false
        );

        Image image =
            buttonObject.AddComponent<
                Image
            >();

        image.color =
            color;

        Outline outline =
            buttonObject.AddComponent<
                Outline
            >();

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
                0f
            );

        rect.anchorMax =
            new Vector2(
                0.5f,
                0f
            );

        rect.pivot =
            new Vector2(
                0.5f,
                0f
            );

        rect.anchoredPosition =
            position;

        rect.sizeDelta =
            size;

        Button button =
            buttonObject.AddComponent<
                Button
            >();

        button.targetGraphic =
            image;

        button.onClick.AddListener(
            action
        );

        Text text =
            CreateText(
                rect,
                "Label",
                label,
                24,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                Color.white
            );

        Stretch(
            text.rectTransform
        );

        MainMenuButtonVisualStyle.Apply(
            button,
            image,
            text
        );
    }

    private void CreateResetConfirmation()
    {
        resetConfirmation = new GameObject("ResetProgressConfirmation");
        resetConfirmation.transform.SetParent(root.transform, false);
        Image blocker = resetConfirmation.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0.78f);
        Stretch(blocker.rectTransform);

        GameObject dialogObject = new GameObject("Dialog");
        dialogObject.transform.SetParent(resetConfirmation.transform, false);
        Image dialog = dialogObject.AddComponent<Image>();
        dialog.color = new Color(0.10f, 0.13f, 0.20f, 1f);
        RectTransform rect = dialog.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(700f, 390f);

        Text title = CreateText(rect, "Title", "TOUT RECOMMENCER ?", 38,
            FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.28f));
        title.rectTransform.anchorMin = title.rectTransform.anchorMax =
            new Vector2(0.5f, 0.5f);
        title.rectTransform.sizeDelta = new Vector2(620f, 70f);
        title.rectTransform.anchoredPosition = new Vector2(0f, 110f);

        Text warning = CreateText(rect, "Warning",
            "Toute votre progression sera définitivement effacée.\nCette action est irréversible.",
            25, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
        warning.rectTransform.anchorMin = warning.rectTransform.anchorMax =
            new Vector2(0.5f, 0.5f);
        warning.rectTransform.sizeDelta = new Vector2(620f, 110f);
        warning.rectTransform.anchoredPosition = new Vector2(0f, 15f);

        CreateDialogButton(rect, "Cancel", "ANNULER", new Vector2(-155f, -120f),
            new Color(0.20f, 0.30f, 0.46f, 1f), CancelReset);
        CreateDialogButton(rect, "Confirm", "CONFIRMER", new Vector2(155f, -120f),
            new Color(0.58f, 0.16f, 0.08f, 1f), ConfirmReset);
        resetConfirmation.SetActive(false);
    }

    private void CreateDialogButton(RectTransform parent, string name, string label,
        Vector2 position, Color color, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(name);
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.AddComponent<Image>();
        image.color = color;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(250f, 75f);
        rect.anchoredPosition = position;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text text = CreateText(rect, "Label", label, 24, FontStyle.Bold,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(text.rectTransform);
        MainMenuButtonVisualStyle.Apply(button, image, text);
    }

    private void OpenResetConfirmation()
    {
        PlayClick();
        if (resetConfirmation != null)
            resetConfirmation.SetActive(true);
    }

    private void CancelReset()
    {
        PlayClick();
        if (resetConfirmation != null)
            resetConfirmation.SetActive(false);
    }

    private void ConfirmReset()
    {
        PlayClick();
        SaveData current = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        SaveData fresh = SaveSystem.ResetAllProgress(current);
        if (GameManager.Instance != null)
            GameManager.Instance.ReplaceSharedSave(fresh, false);
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.ReloadSave();
            SettingsManager.Instance.ApplyAll();
        }
        if (RewardManager.Instance != null)
            RewardManager.Instance.ReloadSave();
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ReloadSave();
        resetConfirmation.SetActive(false);
        Close();
        if (UIManager.Instance != null)
            UIManager.Instance.ResetToMainMenu();
    }

    private void RefreshValues()
    {
        if (!IsOpen)
            return;

        SettingsManager settings =
            SettingsManager.Instance;

        if (settings == null)
            return;

        ApplyState(
            musicValue,
            musicButtonImage,
            settings.GetMusicLabel(),
            settings.MusicEnabled
        );

        ApplyState(
            soundValue,
            soundButtonImage,
            settings.GetSoundLabel(),
            settings.SoundEnabled
        );

        ApplyState(
            vibrationValue,
            vibrationButtonImage,
            settings.GetVibrationLabel(),
            settings.VibrationEnabled
        );

        ApplyState(
            shakeValue,
            shakeButtonImage,
            settings.GetScreenShakeLabel(),
            settings.ScreenShakeEnabled
        );

        qualityValue.text =
            settings.QualityName;

        qualityButtonImage.color =
            new Color(
                0.20f,
                0.42f,
                0.68f,
                1f
            );
    }

    private static void ApplyState(
        Text value,
        Image background,
        string label,
        bool enabled)
    {
        value.text =
            label;

        background.color =
            enabled
            ? new Color(
                0.16f,
                0.48f,
                0.18f,
                1f
            )
            : new Color(
                0.58f,
                0.16f,
                0.08f,
                1f
            );
    }

    private void HandleMusic()
    {
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.ToggleMusic();

        PlayClick();
        RefreshValues();
    }

    private void HandleSound()
    {
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.ToggleSound();

        PlayClick();
        RefreshValues();
    }

    private void HandleVibration()
    {
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.ToggleVibration();

        PlayClick();
        RefreshValues();
    }

    private void HandleShake()
    {
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.ToggleScreenShake();

        PlayClick();
        RefreshValues();
    }

    private void HandleQuality()
    {
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.SelectNextQuality();

        PlayClick();
        RefreshValues();
    }

    private void HandleReset()
    {
        if (SettingsManager.Instance != null)
            SettingsManager.Instance.ResetToRecommendedDefaults();

        PlayClick();
        RefreshValues();
    }

    private void UpdateResponsiveLayout()
    {
        Vector2 screen =
            new Vector2(
                Screen.width,
                Screen.height
            );

        if (screen ==
            lastScreenSize)
        {
            return;
        }

        lastScreenSize =
            screen;

        float aspect =
            Screen.height > 0
            ? Screen.width /
                (float)Screen.height
            : 16f / 9f;

        bool veryWide =
            aspect >= 2f;

        float maximumHeight =
            Mathf.Max(
                700f,
                safeAreaRect.rect.height -
                40f
            );

        panelRect.sizeDelta =
            new Vector2(
                veryWide
                ? 940f
                : 900f,
                Mathf.Min(
                    760f,
                    maximumHeight
                )
            );
    }

    private void UpdateSafeArea()
    {
        Rect safe =
            Screen.safeArea;

        if (safe ==
            lastSafeArea)
        {
            return;
        }

        lastSafeArea =
            safe;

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

        safeAreaRect.anchorMin =
            min;

        safeAreaRect.anchorMax =
            max;

        safeAreaRect.offsetMin =
            Vector2.zero;

        safeAreaRect.offsetMax =
            Vector2.zero;

        lastScreenSize =
            Vector2.zero;
    }

    private static Text CreateText(
        Transform parent,
        string name,
        string value,
        int fontSize,
        FontStyle style,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject =
            new GameObject(
                name
            );

        textObject.transform.SetParent(
            parent,
            false
        );

        Text text =
            textObject.AddComponent<
                Text
            >();

        text.text =
            value;

        text.font = style == FontStyle.Normal
            ? CinzelTypography.Regular
            : CinzelTypography.Bold;

        text.fontSize =
            fontSize;

        text.fontStyle = FontStyle.Normal;

        text.alignment =
            alignment;

        text.color =
            color;

        text.raycastTarget =
            false;

        return text;
    }

    private static void Stretch(
        RectTransform rect)
    {
        rect.anchorMin =
            Vector2.zero;

        rect.anchorMax =
            Vector2.one;

        rect.offsetMin =
            Vector2.zero;

        rect.offsetMax =
            Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
            return;

        GameObject eventSystem =
            new GameObject(
                "EventSystem"
            );

        eventSystem.AddComponent<
            EventSystem
        >();

        eventSystem.AddComponent<
            StandaloneInputModule
        >();

        DontDestroyOnLoad(
            eventSystem
        );
    }

    private static void PlayClick()
    {
        UIInteractionAudio.PlayClickOnce();
    }
}
