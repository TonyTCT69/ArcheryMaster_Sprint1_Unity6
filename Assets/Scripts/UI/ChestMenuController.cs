using UnityEngine;

public sealed class ChestMenuController : MonoBehaviour
{
    public bool IsOpen { get; private set; }
    public float LastClosedAt { get; private set; } = -10f;

    private SaveData save;
    private Texture2D panel;
    private Texture2D button;

    private GUIStyle titleStyle;
    private GUIStyle centerStyle;
    private GUIStyle smallStyle;
    private GUIStyle invisibleStyle;

    private ChestReward reward;
    private ChestRarity rewardRarity;

    private void Awake()
    {
        panel = Resources.Load<Texture2D>("Textures/UI/Theme/panel_iron_gold");
        button = Resources.Load<Texture2D>("Textures/UI/Theme/button_iron_gold");

        if (panel != null)
            panel.filterMode = FilterMode.Point;

        if (button != null)
            button.filterMode = FilterMode.Point;

        save = SaveSystem.Load();
    }

    public void Open()
    {
        save = SaveSystem.Load();
        ChestSystem.EnsureStarterChestAccess(save);
        save = SaveSystem.Load();

        reward = null;
        IsOpen = true;
    }

    public void Close()
    {
        reward = null;
        IsOpen = false;
        LastClosedAt = Time.unscaledTime;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.045f);
        titleStyle.normal.textColor =
            new Color(1f,0.76f,0.20f);

        centerStyle = new GUIStyle(GUI.skin.label);
        centerStyle.alignment = TextAnchor.MiddleCenter;
        centerStyle.fontStyle = FontStyle.Bold;
        centerStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.023f);
        centerStyle.normal.textColor = Color.white;

        smallStyle = new GUIStyle(centerStyle);
        smallStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.018f);

        invisibleStyle = new GUIStyle(GUIStyle.none);
    }

    private Rect GetPanelRect()
    {
        float width = Mathf.Min(Screen.width * 0.82f,1200f);
        float height = Screen.height * 0.78f;

        return new Rect(
            (Screen.width - width) * 0.5f,
            Screen.height * 0.10f,
            width,
            height
        );
    }

    private void GetRects(
        out Rect[] chestRects,
        out Rect closeRect)
    {
        Rect panelRect = GetPanelRect();

        chestRects = new Rect[4];

        float gap = panelRect.width * 0.025f;
        float cardWidth =
            (panelRect.width * 0.88f - gap * 3f) / 4f;
        float startX =
            panelRect.x + panelRect.width * 0.06f;

        for (int i = 0; i < chestRects.Length; i++)
        {
            chestRects[i] = new Rect(
                startX + i * (cardWidth + gap),
                panelRect.y + panelRect.height * 0.24f,
                cardWidth,
                panelRect.height * 0.50f
            );
        }

        closeRect = new Rect(
            panelRect.x + panelRect.width * 0.38f,
            panelRect.y + panelRect.height * 0.84f,
            panelRect.width * 0.24f,
            panelRect.height * 0.08f
        );
    }

    private void DrawButton(Rect rect, string text)
    {
        if (button != null)
        {
            GUI.DrawTexture(
                rect,
                button,
                ScaleMode.StretchToFill
            );
        }

        GUI.Label(rect,text,centerStyle);
    }

    private void OnGUI()
    {
        if (!IsOpen)
            return;

        EnsureStyles();

        // Always draw above the main menu and other panels.
        GUI.depth = -1200;

        GUI.color = new Color(0f,0f,0f,0.82f);
        GUI.DrawTexture(
            new Rect(0f,0f,Screen.width,Screen.height),
            Texture2D.whiteTexture
        );
        GUI.color = Color.white;

        if (reward != null)
        {
            DrawRewardPopup();
            return;
        }

        Rect panelRect = GetPanelRect();

        if (panel != null)
        {
            GUI.DrawTexture(
                panelRect,
                panel,
                ScaleMode.StretchToFill
            );
        }

        GUI.Label(
            new Rect(
                panelRect.x,
                panelRect.y + panelRect.height * 0.04f,
                panelRect.width,
                panelRect.height * 0.12f
            ),
            "COFFRES",
            titleStyle
        );

        GUI.Label(
            new Rect(
                panelRect.x + panelRect.width * 0.08f,
                panelRect.y + panelRect.height * 0.14f,
                panelRect.width * 0.84f,
                panelRect.height * 0.07f
            ),
            "OBTENEZ DES COFFRES ET DES CLÉS VIA LES MISSIONS, LES PALIERS ET LES BOSS",
            smallStyle
        );

        GetRects(
            out Rect[] chestRects,
            out Rect closeRect
        );

        for (int i = 0; i < chestRects.Length; i++)
        {
            ChestRarity rarity = (ChestRarity)i;
            Rect card = chestRects[i];

            if (panel != null)
            {
                GUI.DrawTexture(
                    card,
                    panel,
                    ScaleMode.StretchToFill
                );
            }

            Color rarityColor =
                i == 0 ? new Color(0.80f,0.47f,0.22f) :
                i == 1 ? new Color(0.78f,0.82f,0.88f) :
                i == 2 ? new Color(1f,0.78f,0.18f) :
                         new Color(0.75f,0.38f,1f);

            GUIStyle rarityStyle =
                new GUIStyle(centerStyle);

            rarityStyle.normal.textColor = rarityColor;

            GUI.Label(
                new Rect(
                    card.x,
                    card.y + card.height * 0.06f,
                    card.width,
                    card.height * 0.15f
                ),
                ChestSystem.Names[i],
                rarityStyle
            );

            GUI.Label(
                new Rect(
                    card.x,
                    card.y + card.height * 0.27f,
                    card.width,
                    card.height * 0.23f
                ),
                "COFFRES : " +
                ChestSystem.GetChestCount(save,rarity) +
                "\nCLÉS : " +
                ChestSystem.GetKeyCount(save,rarity),
                smallStyle
            );

            bool canOpen =
                ChestSystem.CanOpen(save,rarity);

            Rect openRect = new Rect(
                card.x + card.width * 0.10f,
                card.y + card.height * 0.70f,
                card.width * 0.80f,
                card.height * 0.14f
            );

            string actionLabel;

            bool starterBronzeChest =
                rarity == ChestRarity.Bronze &&
                save.totalChestsOpenedV2 == 0 &&
                ChestSystem.GetChestCount(save,rarity) > 0;

            if (starterBronzeChest)
            {
                actionLabel = "OUVRIR GRATUITEMENT";
            }
            else if (canOpen)
            {
                actionLabel = "OUVRIR";
            }
            else if (ChestSystem.GetChestCount(save,rarity) <= 0)
            {
                actionLabel = "COFFRE MANQUANT";
            }
            else
            {
                actionLabel = "CLÉ MANQUANTE";
            }

            DrawButton(
                openRect,
                actionLabel
            );

            if (canOpen &&
                GUI.Button(
                    openRect,
                    GUIContent.none,
                    invisibleStyle))
            {
                ChestReward openedReward =
                    ChestSystem.Open(save,rarity);

                if (openedReward != null)
                {
                    reward = openedReward;
                    rewardRarity = rarity;
                    save = SaveSystem.Load();

                    AudioManager.Instance.PlayClick();
                    AudioManager.Instance.Vibrate();
                }
            }
        }

        DrawButton(closeRect,"FERMER");

        if (GUI.Button(
                closeRect,
                GUIContent.none,
                invisibleStyle))
        {
            Close();
            AudioManager.Instance.PlayClick();
        }
    }

    private void DrawRewardPopup()
    {
        Rect popupRect = new Rect(
            Screen.width * 0.30f,
            Screen.height * 0.25f,
            Screen.width * 0.40f,
            Screen.height * 0.45f
        );

        GUI.color = new Color(0f,0f,0f,0.88f);
        GUI.DrawTexture(
            new Rect(0f,0f,Screen.width,Screen.height),
            Texture2D.whiteTexture
        );
        GUI.color = Color.white;

        if (panel != null)
        {
            GUI.DrawTexture(
                popupRect,
                panel,
                ScaleMode.StretchToFill
            );
        }

        GUI.Label(
            new Rect(
                popupRect.x,
                popupRect.y + popupRect.height * 0.07f,
                popupRect.width,
                popupRect.height * 0.17f
            ),
            ChestSystem.Names[(int)rewardRarity],
            titleStyle
        );

        string rewardText =
            "+" + reward.Coins + " PIÈCES\n" +
            "+" + reward.Xp + " XP";

        if (!string.IsNullOrEmpty(reward.BonusText))
        {
            rewardText +=
                "\n\n" + reward.BonusText;
        }

        GUI.Label(
            new Rect(
                popupRect.x + popupRect.width * 0.08f,
                popupRect.y + popupRect.height * 0.30f,
                popupRect.width * 0.84f,
                popupRect.height * 0.34f
            ),
            rewardText,
            centerStyle
        );

        Rect okRect = new Rect(
            popupRect.x + popupRect.width * 0.27f,
            popupRect.y + popupRect.height * 0.72f,
            popupRect.width * 0.46f,
            popupRect.height * 0.14f
        );

        DrawButton(okRect,"OK");

        if (GUI.Button(
                okRect,
                GUIContent.none,
                invisibleStyle))
        {
            reward = null;
            AudioManager.Instance.PlayClick();
        }
    }
}
