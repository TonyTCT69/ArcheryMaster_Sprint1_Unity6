using System.Collections.Generic;
using System.Collections;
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
    private GUIStyle centerStyle;
    private GUIStyle buttonStyle;
    private GUIStyle invisibleButtonStyle;

    private int page;
    private int categoryIndex;
    private GameObject modalRoot;
    private CanvasGroup modalCanvasGroup;
    private string claimFeedback="";
    private float claimFeedbackUntil;

    private readonly string[] categoryNames =
    {
        "TOUS",
        "PRÉCISION",
        "PROGRESSION",
        "SCORE",
        "COMBO",
        "ENDURANCE",
        "COLLECTION",
        "SPÉCIAL"
    };

    private void Awake()
    {
        panel = Resources.Load<Texture2D>("Textures/UI/Theme/panel_iron_gold");
        button = Resources.Load<Texture2D>("Textures/UI/Theme/button_iron_gold");

        if (panel != null)
            panel.filterMode = FilterMode.Point;

        if (button != null)
            button.filterMode = FilterMode.Point;

        save = GetCurrentSave();
    }

    public void Initialize(MainMenuView view)
    {
        modalRoot = new GameObject("AchievementsModalRoot", typeof(RectTransform),
            typeof(CanvasGroup));
        modalRoot.transform.SetParent(view.Root.transform, false);
        RectTransform rootRect = modalRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        modalCanvasGroup = modalRoot.GetComponent<CanvasGroup>();

        GameObject blocker = new GameObject("InputBlocker", typeof(RectTransform),
            typeof(Image));
        blocker.transform.SetParent(modalRoot.transform, false);
        RectTransform blockerRect = blocker.GetComponent<RectTransform>();
        blockerRect.anchorMin = Vector2.zero;
        blockerRect.anchorMax = Vector2.one;
        blockerRect.offsetMin = Vector2.zero;
        blockerRect.offsetMax = Vector2.zero;
        Image blockerImage = blocker.GetComponent<Image>();
        blockerImage.color = new Color(0f, 0f, 0f, 0.001f);
        blockerImage.raycastTarget = true;
        modalRoot.SetActive(false);
    }

    public void Open()
    {
        save = GetCurrentSave();
        page = 0;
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
    }

    public void Close()
    {
        if (!IsOpen)
            return;
        IsOpen = false;
        LastClosedAt = Time.unscaledTime;
        StartCoroutine(ReleaseModalNextFrame());
    }

    private IEnumerator ReleaseModalNextFrame()
    {
        yield return null;
        if (IsOpen || modalRoot == null)
            yield break;
        modalCanvasGroup.interactable = false;
        modalCanvasGroup.blocksRaycasts = false;
        modalCanvasGroup.alpha = 0f;
        modalRoot.SetActive(false);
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
            Mathf.RoundToInt(Screen.height * 0.021f);
        centerStyle.normal.textColor = Color.white;

        buttonStyle = new GUIStyle(centerStyle);
        buttonStyle.fontSize =
            Mathf.RoundToInt(Screen.height * 0.020f);

        invisibleButtonStyle = new GUIStyle(GUIStyle.none);
    }

    private Rect GetPanelRect()
    {
        float width = Mathf.Min(Screen.width * 0.84f,1240f);
        float height = Screen.height * 0.84f;

        return new Rect(
            (Screen.width - width) * 0.5f,
            Screen.height * 0.07f,
            width,
            height
        );
    }

    private void GetRects(
        out Rect[] categoryRects,
        out Rect[] rowRects,
        out Rect previousRect,
        out Rect nextRect,
        out Rect closeRect)
    {
        Rect p = GetPanelRect();

        categoryRects = new Rect[categoryNames.Length];

        float categoryWidth = p.width * 0.105f;
        float categoryGap = p.width * 0.008f;
        float categoryStartX = p.x + p.width * 0.04f;

        for (int i = 0; i < categoryRects.Length; i++)
        {
            categoryRects[i] = new Rect(
                categoryStartX +
                i * (categoryWidth + categoryGap),
                p.y + p.height * 0.15f,
                categoryWidth,
                p.height * 0.07f
            );
        }

        rowRects = new Rect[5];

        for (int i = 0; i < rowRects.Length; i++)
        {
            rowRects[i] = new Rect(
                p.x + p.width * 0.055f,
                p.y + p.height * (0.255f + i * 0.116f),
                p.width * 0.89f,
                p.height * 0.098f
            );
        }

        previousRect = new Rect(
            p.x + p.width * 0.12f,
            p.y + p.height * 0.875f,
            p.width * 0.17f,
            p.height * 0.07f
        );

        closeRect = new Rect(
            p.x + p.width * 0.39f,
            p.y + p.height * 0.875f,
            p.width * 0.22f,
            p.height * 0.07f
        );

        nextRect = new Rect(
            p.x + p.width * 0.71f,
            p.y + p.height * 0.875f,
            p.width * 0.17f,
            p.height * 0.07f
        );
    }

    private List<int> GetFiltered()
    {
        bool allCategories = categoryIndex == 0;

        AchievementCategory category = (AchievementCategory)Mathf.Max(0,categoryIndex - 1);

        return AchievementSystem.GetFiltered(
            allCategories,
            category
        );
    }

    private int GetPageCount()
    {
        return Mathf.Max(
            1,
            Mathf.CeilToInt(GetFiltered().Count / 5f)
        );
    }

    private void DrawButton(Rect rect, string label)
    {
        if (button != null)
        {
            GUI.DrawTexture(
                rect,
                button,
                ScaleMode.StretchToFill
            );
        }

        RetroGUI.Label(rect,label,buttonStyle);
    }

    private void OnGUI()
    {
        if (!IsOpen)
            return;

        EnsureStyles();
        GUI.depth = -1000;

        GUI.color =
            new Color(
                0f,
                0f,
                0f,
                0.82f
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

        GUI.color = Color.white;

        Rect panelRect =
            GetPanelRect();

        if (panel != null)
        {
            GUI.DrawTexture(
                panelRect,
                panel,
                ScaleMode.StretchToFill
            );
        }

        RetroGUI.Label(
            new Rect(
                panelRect.x,
                panelRect.y +
                panelRect.height * 0.025f,
                panelRect.width,
                panelRect.height * 0.10f
            ),
            "SUCCÈS  " +
            AchievementSystem.CountClaimed(save) +
            " / " +
            AchievementSystem.Count,
            titleStyle
        );

        GetRects(
            out Rect[] categoryRects,
            out Rect[] rowRects,
            out Rect previousRect,
            out Rect nextRect,
            out Rect closeRect
        );

        for (int i = 0;
             i < categoryRects.Length;
             i++)
        {
            DrawButton(
                categoryRects[i],
                categoryNames[i]
            );

            if (GUI.Button(
                    categoryRects[i],
                    GUIContent.none,
                    invisibleButtonStyle))
            {
                categoryIndex = i;
                page = 0;
                AudioManager.Instance.PlayClick();
            }
        }

        List<int> filtered =
            GetFiltered();

        int pageCount =
            GetPageCount();

        page =
            Mathf.Clamp(
                page,
                0,
                pageCount - 1
            );

        for (int row = 0;
             row < rowRects.Length;
             row++)
        {
            int listIndex =
                page * 5 +
                row;

            if (listIndex >=
                filtered.Count)
            {
                continue;
            }

            int achievementIndex =
                filtered[listIndex];

            RuntimeAchievementDefinition achievement =
                AchievementSystem.All[
                    achievementIndex
                ];

            int progress =
                AchievementSystem.GetProgress(
                    save,
                    achievementIndex
                );

            bool complete =
                AchievementSystem.IsComplete(
                    save,
                    achievementIndex
                );

            bool claimed =
                AchievementSystem.IsClaimed(
                    save,
                    achievementIndex
                );
            bool canClaim=complete&&!claimed;

            Rect card =
                rowRects[row];

            if (panel != null)
            {
                GUI.DrawTexture(
                    card,
                    panel,
                    ScaleMode.StretchToFill
                );
            }

            GUIStyle nameStyle =
                new GUIStyle(centerStyle);

            nameStyle.alignment =
                TextAnchor.MiddleLeft;

            nameStyle.fontSize =
                Mathf.RoundToInt(
                    Screen.height * 0.020f
                );

            nameStyle.normal.textColor =
                complete
                ? new Color(
                    1f,
                    0.80f,
                    0.20f
                )
                : Color.white;

            RetroGUI.Label(
                new Rect(
                    card.x +
                    card.width * 0.025f,
                    card.y +
                    card.height * 0.02f,
                    card.width * 0.34f,
                    card.height * 0.40f
                ),
                achievement.Name,
                nameStyle
            );

            GUIStyle smallStyle =
                new GUIStyle(centerStyle);

            smallStyle.alignment =
                TextAnchor.MiddleLeft;

            smallStyle.fontSize =
                Mathf.RoundToInt(
                    Screen.height * 0.015f
                );

            RetroGUI.Label(
                new Rect(
                    card.x +
                    card.width * 0.025f,
                    card.y +
                    card.height * 0.40f,
                    card.width * 0.39f,
                    card.height * 0.34f
                ),
                achievement.Description,
                smallStyle
            );

            string reward = achievement.Rewards.Length > 0
                ? achievement.Rewards[0].displayName
                : "Récompense";

            Sprite preview = achievement.Rewards.Length > 0
                ? achievement.Rewards[0].previewSprite : null;
            if (preview != null)
            {
                Rect previewRect = new Rect(card.x + card.width * 0.385f,
                    card.y + card.height * 0.12f, card.height * 0.72f,
                    card.height * 0.72f);
                GUI.DrawTexture(previewRect, preview.texture, ScaleMode.ScaleToFit, true);
            }

            if (CosmeticRewardSystem.TryGetAchievementReward(
                    achievementIndex,
                    out CosmeticRewardType rewardType,
                    out int rewardIndex))
            {
                PendingCosmeticReward cosmetic =
                    new PendingCosmeticReward(
                        rewardType,
                        rewardIndex
                    );

                reward +=
                    "\n" +
                    CosmeticRewardSystem.GetName(
                        cosmetic
                    );
            }

            GUIStyle rewardStyle =
                new GUIStyle(centerStyle);

            rewardStyle.fontSize =
                Mathf.RoundToInt(
                    Screen.height * 0.015f
                );

            rewardStyle.normal.textColor =
                new Color(
                    0.68f,
                    0.88f,
                    1f
                );

            RetroGUI.Label(
                new Rect(
                    card.x +
                    card.width * 0.49f,
                    card.y +
                    card.height * 0.04f,
                    card.width * 0.24f,
                    card.height * 0.54f
                ),
                reward,
                rewardStyle
            );

            float ratio =
                achievement.Target > 0
                ? Mathf.Clamp01(
                    progress /
                    (float)achievement.Target
                )
                : 0f;

            Rect progressBar =
                new Rect(
                    card.x +
                    card.width * 0.44f,
                    card.y +
                    card.height * 0.66f,
                    card.width * 0.29f,
                    card.height * 0.13f
                );

            GUI.color =
                new Color(
                    0.10f,
                    0.14f,
                    0.16f,
                    1f
                );

            GUI.DrawTexture(
                progressBar,
                Texture2D.whiteTexture
            );

            GUI.color =
                complete
                ? new Color(
                    0.96f,
                    0.72f,
                    0.14f,
                    1f
                )
                : new Color(
                    0.20f,
                    0.72f,
                    0.34f,
                    1f
                );

            GUI.DrawTexture(
                new Rect(
                    progressBar.x,
                    progressBar.y,
                    progressBar.width *
                    ratio,
                    progressBar.height
                ),
                Texture2D.whiteTexture
            );

            GUI.color = Color.white;

            GUIStyle statusStyle =
                new GUIStyle(centerStyle);

            statusStyle.fontSize =
                Mathf.RoundToInt(
                    Screen.height * 0.017f
                );

            statusStyle.normal.textColor =
                complete && !claimed
                ? new Color(
                    1f,
                    0.80f,
                    0.20f
                )
                : Color.white;

            string status = claimed
                ? "RÉCUPÉRÉ"
                : canClaim
                    ? "RÉCOMPENSE DISPONIBLE"
                    : Mathf.Min(
                        progress,
                        achievement.Target
                      ) +
                      " / " +
                      achievement.Target;

            Rect statusRect =
                new Rect(
                    card.x +
                    card.width * 0.75f,
                    card.y,
                    card.width * 0.22f,
                    card.height
                );

            if(canClaim)
            {
                Rect availableRect=new Rect(statusRect.x,statusRect.y,statusRect.width,statusRect.height*0.46f);
                Rect claimRect=new Rect(statusRect.x,statusRect.y+statusRect.height*0.48f,statusRect.width,statusRect.height*0.46f);
                RetroGUI.Label(availableRect,status,statusStyle);
                DrawButton(claimRect,"RÉCUPÉRER");

                if(GUI.Button(claimRect,GUIContent.none,invisibleButtonStyle))
                {
                    ClaimRewardResult result=AchievementSystem.TryClaimReward(save,achievement.Id);
                    if(result==ClaimRewardResult.Success)
                    {
                        save=GetCurrentSave();
                        claimFeedback="RÉCOMPENSE RÉCUPÉRÉE";
                        AudioManager.Instance.PlayClick();
                        AudioManager.Instance.Vibrate();
                    }
                    else
                    {
                        claimFeedback="IMPOSSIBLE DE RÉCUPÉRER LA RÉCOMPENSE. VEUILLEZ RÉESSAYER.";
                        Debug.LogWarning("Échec de récupération du succès "+achievement.Id+" : "+result);
                    }
                    claimFeedbackUntil=Time.unscaledTime+3f;
                }
            }
            else RetroGUI.Label(statusRect,status,statusStyle);
        }

        if(Time.unscaledTime<claimFeedbackUntil&&!string.IsNullOrEmpty(claimFeedback))
            RetroGUI.Label(new Rect(panelRect.x,panelRect.y+panelRect.height*0.81f,panelRect.width,panelRect.height*0.05f),claimFeedback,centerStyle);

        DrawButton(previousRect,"◀");

        DrawButton(
            closeRect,
            "FERMER  " +
            (page + 1) +
            " / " +
            pageCount
        );

        DrawButton(nextRect,"▶");

        if (GUI.Button(
                previousRect,
                GUIContent.none,
                invisibleButtonStyle))
        {
            page =
                Mathf.Max(
                    0,
                    page - 1
                );

            AudioManager.Instance.PlayClick();
        }

        if (GUI.Button(
                nextRect,
                GUIContent.none,
                invisibleButtonStyle))
        {
            page =
                Mathf.Min(
                    pageCount - 1,
                    page + 1
                );

            AudioManager.Instance.PlayClick();
        }

        if (GUI.Button(
                closeRect,
                GUIContent.none,
                invisibleButtonStyle))
        {
            Close();
        }
    }

    private static SaveData GetCurrentSave()
    {
        return GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();
    }
}
