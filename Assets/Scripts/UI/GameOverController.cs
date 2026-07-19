using UnityEngine;

[DefaultExecutionOrder(-4900)]
public sealed class GameOverController : MonoBehaviour
{
    public static GameOverController Instance
    {
        get;
        private set;
    }

    private const float ReferenceWidth = 1920f;
    private const float ReferenceHeight = 1080f;

    private float uiScale = 1f;
    private Vector2 uiOffset = Vector2.zero;
    private bool pointerWasDown;

    private Texture2D panel;
    private Texture2D card;
    private Texture2D button;
    private Texture2D blueButton;
    private Texture2D redButton;
    private Texture2D titleRibbon;
    private Texture2D iconReplay;
    private Texture2D iconMenu;

    private GUIStyle titleStyle;
    private GUIStyle valueStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle recordStyle;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "GameOverController"
            );

        root.AddComponent<
            GameOverController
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
    }

    private void Update()
    {
        UpdateUiTransform();

        if (!ShouldDraw())
            return;

        bool pointerDown =
            Input.GetMouseButton(0) ||
            Input.touchCount > 0;

        bool pointerReleased =
            pointerWasDown &&
            !pointerDown;

        pointerWasDown =
            pointerDown;

        if (!pointerReleased)
            return;

        HandlePointer(
            GetPointerPositionGUI()
        );
    }

    private bool ShouldDraw()
    {
        // Ancien écran IMGUI désactivé.
        // Le Game Over est désormais exclusivement affiché
        // par le Canvas créé dans HUDController.
        return false;
    }

    private void HandlePointer(
        Vector2 pointer)
    {
        GetLayout(
            out Rect replayRect,
            out Rect menuRect
        );

        if (replayRect.Contains(pointer))
        {
            Replay();
            return;
        }

        if (menuRect.Contains(pointer))
        {
            ReturnToMenu();
        }
    }

    private void Replay()
    {
        PlayClick();

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.CancelRunWithoutReward();

        if (GameManager.Instance != null)
            GameManager.Instance.RestartRun();
    }

    private void ReturnToMenu()
    {
        PlayClick();

        if (ProgressionManager.Instance != null)
            ProgressionManager.Instance.CancelRunWithoutReward();

        if (GameManager.Instance != null)
            GameManager.Instance.ReturnToMenu();
    }

    private void OnGUI()
    {
        if (!ShouldDraw())
            return;

        ProgressionManager progression =
            ProgressionManager.Instance;

        if (progression == null)
            return;

        UpdateUiTransform();
        EnsureStyles();

        Matrix4x4 previous =
            GUI.matrix;

        GUI.matrix =
            Matrix4x4.identity;

        DrawBackground();

        GUI.matrix =
            GetUiMatrix();

        Rect panelRect =
            new Rect(
                470f,
                80f,
                980f,
                920f
            );

        DrawPanel(
            panelRect
        );

        Rect titleRect =
            new Rect(
                680f,
                115f,
                560f,
                130f
            );

        GUI.DrawTexture(
            titleRect,
            titleRibbon != null
                ? titleRibbon
                : panel,
            ScaleMode.StretchToFill
        );

        RetroGUI.Label(
            titleRect,
            "FIN DE PARTIE",
            titleStyle
        );

        DrawSummaryCards(
            panelRect,
            progression
        );

        DrawRecordMessage(
            panelRect,
            progression
        );

        GetLayout(
            out Rect replayRect,
            out Rect menuRect
        );

        DrawActionButton(
            replayRect,
            "REJOUER",
            iconReplay,
            blueButton
        );

        DrawActionButton(
            menuRect,
            "MENU PRINCIPAL",
            iconMenu,
            redButton != null
                ? redButton
                : button
        );

        GUI.matrix =
            previous;
    }

    private void DrawSummaryCards(
        Rect panelRect,
        ProgressionManager progression)
    {
        Rect scoreCard =
            new Rect(
                panelRect.x + 75f,
                panelRect.y + 215f,
                390f,
                215f
            );

        Rect levelCard =
            new Rect(
                panelRect.x + 515f,
                panelRect.y + 215f,
                390f,
                215f
            );

        Rect coinsCard =
            new Rect(
                panelRect.x + 295f,
                panelRect.y + 465f,
                390f,
                215f
            );

        DrawValueCard(
            scoreCard,
            "SCORE",
            progression.Score.ToString(),
            new Color(
                1f,
                0.82f,
                0.20f
            )
        );

        DrawValueCard(
            levelCard,
            "NIVEAU ATTEINT",
            progression.Level.ToString(),
            new Color(
                0.58f,
                0.88f,
                1f
            )
        );

        DrawValueCard(
            coinsCard,
            "PIÈCES GAGNÉES",
            "+" +
            progression.FinalRunCoins,
            new Color(
                1f,
                0.72f,
                0.16f
            )
        );
    }

    private void DrawValueCard(
        Rect rect,
        string label,
        string value,
        Color accent)
    {
        GUI.DrawTexture(
            rect,
            card != null
                ? card
                : panel,
            ScaleMode.StretchToFill
        );

        GUIStyle currentLabel =
            new GUIStyle(labelStyle);

        currentLabel.normal.textColor =
            accent;

        RetroGUI.Label(
            new Rect(
                rect.x,
                rect.y + 20f,
                rect.width,
                55f
            ),
            label,
            currentLabel
        );

        GUIStyle currentValue =
            new GUIStyle(valueStyle);

        currentValue.normal.textColor =
            accent;

        RetroGUI.Label(
            new Rect(
                rect.x,
                rect.y + 80f,
                rect.width,
                100f
            ),
            value,
            currentValue
        );
    }

    private void DrawRecordMessage(
        Rect panelRect,
        ProgressionManager progression)
    {
        string message = "";

        if (progression.IsNewScoreRecord &&
            progression.IsNewLevelRecord)
        {
            message =
                "NOUVEAU RECORD DE SCORE ET DE NIVEAU !";
        }
        else if (progression.IsNewScoreRecord)
        {
            message =
                "NOUVEAU RECORD DE SCORE !";
        }
        else if (progression.IsNewLevelRecord)
        {
            message =
                "NOUVEAU RECORD DE NIVEAU !";
        }
        else
        {
            message =
                "RECORD : " +
                (
                    GameManager.Instance != null &&
                    GameManager.Instance.Save != null
                    ? GameManager.Instance.Save.bestScore
                    : progression.Score
                ) +
                "   •   NIVEAU MAX : " +
                (
                    GameManager.Instance != null &&
                    GameManager.Instance.Save != null
                    ? GameManager.Instance.Save.highestLevel
                    : progression.Level
                );
        }

        RetroGUI.Label(
            new Rect(
                panelRect.x + 100f,
                panelRect.y + 705f,
                panelRect.width - 200f,
                80f
            ),
            message,
            recordStyle
        );
    }

    private void GetLayout(
        out Rect replayRect,
        out Rect menuRect)
    {
        replayRect =
            new Rect(
                560f,
                855f,
                360f,
                105f
            );

        menuRect =
            new Rect(
                1000f,
                855f,
                360f,
                105f
            );
    }

    private void DrawActionButton(
        Rect rect,
        string label,
        Texture2D icon,
        Texture2D backgroundTexture)
    {
        GUI.DrawTexture(
            rect,
            backgroundTexture != null
                ? backgroundTexture
                : button,
            ScaleMode.StretchToFill
        );

        if (icon != null)
        {
            float iconSize =
                rect.height * 0.56f;

            GUI.DrawTexture(
                new Rect(
                    rect.x +
                    rect.width * 0.08f,
                    rect.y +
                    (rect.height - iconSize) * 0.5f,
                    iconSize,
                    iconSize
                ),
                icon,
                ScaleMode.ScaleToFit,
                true
            );
        }

        RetroGUI.Label(
            new Rect(
                rect.x +
                rect.width * 0.18f,
                rect.y,
                rect.width * 0.76f,
                rect.height
            ),
            label,
            buttonStyle
        );
    }

    private void DrawBackground()
    {
        GUI.color =
            new Color(
                0f,
                0f,
                0f,
                0.78f
            );

        GUI.DrawTexture(
            new Rect(
                0f,
                0f,
                Screen.width,
                Screen.height
            ),
            Texture2D.whiteTexture
        );

        GUI.color =
            Color.white;
    }

    private void DrawPanel(
        Rect rect)
    {
        GUI.DrawTexture(
            rect,
            panel != null
                ? panel
                : Texture2D.whiteTexture,
            ScaleMode.StretchToFill
        );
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

        redButton =
            Resources.Load<Texture2D>(
                "Textures/UI/Theme/button_iron_gold"
            );

        titleRibbon =
            Resources.Load<Texture2D>(
                "Textures/UI/Theme/button_iron_gold"
            );

        iconReplay =
            Resources.Load<Texture2D>(
                "Textures/UI/Icons/icon_restart"
            );

        iconMenu =
            Resources.Load<Texture2D>(
                "Textures/UI/Icons/icon_home"
            );

        SetPoint(panel);
        SetPoint(card);
        SetPoint(button);
        SetPoint(blueButton);
        SetPoint(redButton);
        SetPoint(titleRibbon);
        SetPoint(iconReplay);
        SetPoint(iconMenu);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle =
            RetroGUI.CreateStyle(
                50,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.20f
                )
            );

        valueStyle =
            RetroGUI.CreateStyle(
                56,
                TextAnchor.MiddleCenter,
                Color.white
            );

        labelStyle =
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

        recordStyle =
            RetroGUI.CreateStyle(
                25,
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.20f
                )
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

    private Vector2 GetPointerPositionGUI()
    {
        Vector2 physical =
            Input.touchCount > 0
            ? Input.GetTouch(0).position
            : (Vector2)Input.mousePosition;

        physical.y =
            Screen.height -
            physical.y;

        return
            (
                physical -
                uiOffset
            ) /
            Mathf.Max(
                0.0001f,
                uiScale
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
