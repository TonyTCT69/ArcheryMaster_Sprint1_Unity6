using UnityEngine;

[DefaultExecutionOrder(-9000)]
public sealed class CosmeticRewardPopupController :
    MonoBehaviour
{
    private static CosmeticRewardPopupController instance;

    private SaveData save;
    private PendingCosmeticReward reward;
    private bool visible;
    private bool pausedByPopup;
    private float previousTimeScale = 1f;
    private float nextRefreshAt;

    private Texture2D panel;
    private Texture2D card;
    private Texture2D button;
    private Texture2D blueButton;
    private Texture2D titleRibbon;
    private Texture2D preview;

    private GUIStyle titleStyle;
    private GUIStyle centerStyle;
    private GUIStyle buttonStyle;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        // Ancien popup cosmétique IMGUI désactivé.
        // Les récompenses sont désormais affichées exclusivement
        // par RewardPopupController sur un Canvas Unity.
    }

    private void Awake()
    {
        // Sécurité pour les scènes/prefabs qui contiendraient encore
        // ce composant historique.
        enabled = false;
        visible = false;

        if (pausedByPopup)
        {
            Time.timeScale = previousTimeScale;
            pausedByPopup = false;
        }

        return;

#pragma warning disable CS0162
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

        Refresh();
#pragma warning restore CS0162
    }

    private void Update()
    {
        if (Time.unscaledTime >=
            nextRefreshAt)
        {
            nextRefreshAt =
                Time.unscaledTime +
                0.20f;

            Refresh();
        }

        if (visible &&
            !pausedByPopup)
        {
            previousTimeScale =
                Time.timeScale;

            Time.timeScale = 0f;
            pausedByPopup = true;
        }
        else if (!visible &&
                 pausedByPopup)
        {
            Time.timeScale =
                previousTimeScale;

            pausedByPopup = false;
        }
    }

    private void Refresh()
    {
        SaveData latest =
            SaveSystem.Load();

        latest.SanitizeForV4();

        bool found =
            CosmeticRewardSystem.TryPeekPending(
                latest,
                out PendingCosmeticReward pending
            );

        if (!found)
        {
            visible = false;
            save = latest;
            preview = null;
            return;
        }

        bool changed =
            !visible ||
            pending.Type != reward.Type ||
            pending.Index != reward.Index;

        save = latest;
        reward = pending;
        visible = true;

        if (changed)
        {
            preview =
                Resources.Load<Texture2D>(
                    CosmeticRewardSystem.GetResourcePath(
                        reward
                    )
                );

            SetPoint(preview);
        }
    }

    private void OnGUI()
    {
        // Ancien rendu IMGUI désactivé.
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.047f
                ),
                TextAnchor.MiddleCenter,
                new Color(
                    1f,
                    0.82f,
                    0.24f
                )
            );

        centerStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.031f
                ),
                TextAnchor.MiddleCenter,
                Color.white
            );

        buttonStyle =
            RetroGUI.CreateStyle(
                Mathf.RoundToInt(
                    Screen.height * 0.032f
                ),
                TextAnchor.MiddleCenter,
                new Color(
                    0.98f,
                    0.96f,
                    0.86f
                )
            );
    }

    private static void DrawTexture(
        Rect rect,
        Texture2D texture)
    {
        GUI.DrawTexture(
            rect,
            texture != null
                ? texture
                : Texture2D.whiteTexture,
            ScaleMode.StretchToFill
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

    private void OnDestroy()
    {
        if (pausedByPopup)
            Time.timeScale =
                previousTimeScale;
    }
}
