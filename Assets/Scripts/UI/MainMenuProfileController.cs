using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu de sélection de personnage. L'interface est construite à l'exécution
/// afin de préserver la scène, les transitions et les sauvegardes existantes.
/// Les statistiques et capacités affichées ici sont uniquement descriptives.
/// </summary>
public sealed class MainMenuProfileController : MonoBehaviour
{
    public bool IsOpen { get; private set; }

    private MainMenuView view;
    private GameObject root;
    private CanvasGroup group;
    private RectTransform panelRect;

    private Image rowanFrame;
    private Image lyraFrame;
    private Image rowanActionBackground;
    private Image lyraActionBackground;
    private Text rowanStatus;
    private Text lyraStatus;
    private Outline rowanGlow;
    private Outline lyraGlow;

    private readonly Color gold = new Color(0.93f, 0.63f, 0.17f, 1f);
    private readonly Color paleGold = new Color(1f, 0.86f, 0.53f, 1f);
    private readonly Color darkWood = new Color(0.12f, 0.055f, 0.022f, 0.99f);
    private readonly Color mediumWood = new Color(0.30f, 0.125f, 0.038f, 1f);
    private readonly Color parchment = new Color(0.80f, 0.68f, 0.48f, 1f);
    private readonly Color parchmentLight = new Color(0.94f, 0.85f, 0.67f, 1f);
    private readonly Color ink = new Color(0.16f, 0.085f, 0.035f, 1f);
    private readonly Color selectedGreen = new Color(0.16f, 0.40f, 0.07f, 1f);

    public void Initialize(MainMenuView menuView, System.Action unusedCollectionAction)
    {
        view = menuView;
        Build();
    }

    public void Open()
    {
        if (root == null || IsOpen)
            return;

        if (CollectionManager.Instance != null)
            CollectionManager.Instance.ReloadSave();

        RefreshSelection();
        IsOpen = true;
        root.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(AnimateOpen());
    }

    public void Close()
    {
        if (root == null || !IsOpen)
            return;

        PlayClick();
        StopAllCoroutines();
        StartCoroutine(AnimateClose());
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    private void Build()
    {
        if (view == null || view.Root == null)
            return;

        root = new GameObject("CharacterSelectionMenu");
        root.transform.SetParent(view.Root.transform, false);

        Image dimmer = root.AddComponent<Image>();
        dimmer.color = new Color(0f, 0f, 0f, 0.42f);
        // Les commandes Personnage, Collection et Paramètres restent accessibles.
        dimmer.raycastTarget = false;
        Stretch(dimmer.rectTransform);

        group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        GameObject panel = CreatePanel(
            root.transform, "SculptedWoodPanel", darkWood, Vector2.zero,
            new Vector2(1420f, 920f), gold, 5f);
        panelRect = panel.GetComponent<RectTransform>();

        CreatePanel(panel.transform, "InnerWoodBorder",
            new Color(0.20f, 0.085f, 0.025f, 0.72f), new Vector2(0f, -3f),
            new Vector2(1368f, 856f), new Color(0.50f, 0.29f, 0.08f, 1f), 2f);

        CreatePanel(panel.transform, "TitleBanner", mediumWood,
            new Vector2(0f, 392f), new Vector2(790f, 94f), gold, 5f);
        CreatePanel(panel.transform, "TitleInset", new Color(0.21f, 0.08f, 0.018f, 1f),
            new Vector2(0f, 392f), new Vector2(738f, 68f), paleGold, 2f);
        CreateText(panel.transform, "Title", "PERSONNAGES", 45, FontStyle.Bold,
            new Vector2(0f, 395f), new Vector2(700f, 58f), paleGold);
        CreateText(panel.transform, "Subtitle",
            "Choisissez votre héros et équipez-le pour la bataille", 22,
            FontStyle.Normal, new Vector2(0f, 333f), new Vector2(880f, 38f),
            new Color(1f, 0.91f, 0.70f, 1f));

        CreateCharacterCard(panel.transform, 0, "ROWAN",
            "Textures/Characters/Skins/archer_skin_0_0",
            "ARBALÉTRIER ÉQUILIBRÉ", new Vector2(-320f, -30f),
            new Color(0.045f, 0.24f, 0.43f, 1f),
            new[] { 4, 3, 4 }, "TIR STABLE",
            "Réduit légèrement le temps de visée après un combo.",
            out rowanFrame, out rowanGlow, out rowanActionBackground, out rowanStatus);

        CreateCharacterCard(panel.transform, 1, "LYRA",
            "Textures/Characters/Skins/archer_skin_1_0",
            "SPÉCIALISTE DE LA RAPIDITÉ", new Vector2(320f, -30f),
            new Color(0.48f, 0.055f, 0.025f, 1f),
            new[] { 3, 5, 4 }, "TIR RAPIDE",
            "Augmente la vitesse de rechargement après chaque tir réussi.",
            out lyraFrame, out lyraGlow, out lyraActionBackground, out lyraStatus);

        CreateButton(panel.transform, "CloseButton", "RETOUR",
            new Vector2(0f, -425f), new Vector2(330f, 58f), mediumWood, Close);

        root.SetActive(false);
    }

    private void CreateCharacterCard(
        Transform parent, int characterId, string characterName, string resourcePath,
        string role, Vector2 position, Color accent, int[] stats,
        string abilityName, string abilityDescription,
        out Image frame, out Outline glow, out Image actionBackground, out Text status)
    {
        GameObject card = CreatePanel(parent, characterName + "Card", parchment,
            position, new Vector2(590f, 675f), accent, 5f);
        frame = card.GetComponent<Image>();
        glow = card.GetComponent<Outline>();

        Button cardButton = card.AddComponent<Button>();
        cardButton.targetGraphic = frame;
        int capturedId = characterId;
        cardButton.onClick.AddListener(() => SelectCharacter(capturedId));
        ColorBlock cardColors = cardButton.colors;
        cardColors.normalColor = Color.white;
        cardColors.highlightedColor = new Color(1.06f, 1.03f, 0.96f, 1f);
        cardColors.pressedColor = new Color(0.90f, 0.84f, 0.70f, 1f);
        cardColors.selectedColor = Color.white;
        cardColors.colorMultiplier = 1f;
        cardButton.colors = cardColors;

        CreatePanel(card.transform, "InnerParchment", parchmentLight, Vector2.zero,
            new Vector2(554f, 639f), new Color(0.48f, 0.29f, 0.08f, 0.85f), 2f);

        CreatePanel(card.transform, "NameRibbon", accent, new Vector2(0f, 309f),
            new Vector2(520f, 76f), gold, 4f);
        CreateText(card.transform, "Name", characterName, 35, FontStyle.Bold,
            new Vector2(0f, 312f), new Vector2(470f, 57f), paleGold);

        GameObject roleScroll = CreatePanel(card.transform, "RoleScroll",
            new Color(0.84f, 0.70f, 0.48f, 1f), new Vector2(0f, 257f),
            new Vector2(344f, 42f), new Color(0.54f, 0.32f, 0.10f, 1f), 2f);
        CreateText(roleScroll.transform, "Role", role, 15, FontStyle.Bold,
            Vector2.zero, new Vector2(326f, 34f), ink);

        GameObject portraitFrame = CreatePanel(card.transform, "PortraitFrame",
            new Color(0.24f, 0.12f, 0.045f, 0.20f), new Vector2(-138f, 56f),
            new Vector2(260f, 338f), new Color(0.52f, 0.30f, 0.09f, 0.90f), 2f);
        CreatePortrait(portraitFrame.transform, resourcePath);

        GameObject statsPanel = CreatePanel(card.transform, "Statistics",
            new Color(0.76f, 0.62f, 0.41f, 0.30f), new Vector2(142f, 82f),
            new Vector2(246f, 282f), new Color(0.55f, 0.34f, 0.12f, 0.45f), 1f);
        string[] labels = { "PRÉCISION", "VITESSE", "STABILITÉ" };
        string[] icons = { "◎", "➤", "◆" };
        for (int i = 0; i < labels.Length; i++)
            CreateStat(statsPanel.transform, labels[i], icons[i], stats[i], 86f - i * 78f, accent);

        GameObject ability = CreatePanel(card.transform, "SpecialAbility",
            new Color(0.86f, 0.74f, 0.54f, 0.68f), new Vector2(142f, -139f),
            new Vector2(246f, 142f), new Color(0.52f, 0.31f, 0.10f, 0.85f), 2f);
        CreateText(ability.transform, "Heading", "CAPACITÉ SPÉCIALE", 14,
            FontStyle.Bold, new Vector2(0f, 53f), new Vector2(220f, 26f), ink);
        CreatePanel(ability.transform, "AbilityIcon", accent, new Vector2(-86f, -7f),
            new Vector2(50f, 50f), gold, 2f);
        CreateText(ability.transform, "AbilityGlyph", characterId == 0 ? "◎" : "➤", 26,
            FontStyle.Bold, new Vector2(-86f, -6f), new Vector2(42f, 42f), Color.white);
        Text abilityTitle = CreateText(ability.transform, "AbilityTitle", abilityName, 15,
            FontStyle.Bold, new Vector2(34f, 17f), new Vector2(160f, 25f), ink);
        abilityTitle.alignment = TextAnchor.MiddleLeft;
        Text description = CreateText(ability.transform, "Description", abilityDescription, 12,
            FontStyle.Normal, new Vector2(34f, -25f), new Vector2(160f, 61f), ink);
        description.alignment = TextAnchor.UpperLeft;
        description.horizontalOverflow = HorizontalWrapMode.Wrap;

        GameObject action = CreatePanel(card.transform, "ActionButton", mediumWood,
            new Vector2(0f, -286f), new Vector2(472f, 64f), gold, 3f);
        actionBackground = action.GetComponent<Image>();
        status = CreateText(action.transform, "Status", "ÉQUIPER", 24, FontStyle.Bold,
            Vector2.zero, new Vector2(440f, 52f), paleGold);
    }

    private void CreatePortrait(Transform parent, string resourcePath)
    {
        GameObject portraitObject = new GameObject("Portrait");
        portraitObject.transform.SetParent(parent, false);
        RawImage portrait = portraitObject.AddComponent<RawImage>();
        portrait.texture = Resources.Load<Texture2D>(resourcePath);
        portrait.raycastTarget = false;

        RectTransform rect = portrait.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(242f, 318f);
        rect.anchoredPosition = new Vector2(0f, -3f);

        AspectRatioFitter fitter = portraitObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (portrait.texture != null)
            fitter.aspectRatio = portrait.texture.width / (float)portrait.texture.height;
    }

    private void CreateStat(Transform parent, string label, string icon, int value,
        float y, Color accent)
    {
        CreatePanel(parent, label + "Icon", new Color(0.28f, 0.13f, 0.035f, 1f),
            new Vector2(-91f, y + 5f), new Vector2(34f, 34f), gold, 1f);
        CreateText(parent, label + "Glyph", icon, 17, FontStyle.Bold,
            new Vector2(-91f, y + 5f), new Vector2(28f, 28f), paleGold);
        Text statLabel = CreateText(parent, label + "Label", label, 12, FontStyle.Bold,
            new Vector2(15f, y + 15f), new Vector2(158f, 20f), ink);
        statLabel.alignment = TextAnchor.MiddleLeft;

        const float segmentWidth = 24f;
        for (int i = 0; i < 5; i++)
        {
            CreatePanel(parent, label + "Bar" + i,
                i < value ? accent : new Color(0.34f, 0.25f, 0.15f, 0.52f),
                new Vector2(-42f + i * 31f, y - 12f),
                new Vector2(segmentWidth, 12f), ink, 1f);
        }
    }

    private void SelectCharacter(int characterId)
    {
        if (CollectionManager.Instance == null)
            return;

        if (!CollectionManager.Instance.Equip(CollectionCategory.Character, characterId))
            return;

        PlayClick();
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        int selectedId = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetSelectedId(CollectionCategory.Character) : 0;
        ApplySelection(rowanFrame, rowanGlow, rowanActionBackground, rowanStatus, selectedId == 0);
        ApplySelection(lyraFrame, lyraGlow, lyraActionBackground, lyraStatus, selectedId == 1);
    }

    private void ApplySelection(Image frame, Outline glow, Image actionBackground,
        Text status, bool selected)
    {
        if (frame != null)
            frame.color = selected ? new Color(0.95f, 0.80f, 0.52f, 1f) : parchment;
        if (glow != null)
        {
            glow.effectColor = selected ? new Color(1f, 0.68f, 0.12f, 0.98f) : ink;
            glow.effectDistance = selected ? new Vector2(7f, -7f) : new Vector2(5f, -5f);
        }
        if (actionBackground != null)
            actionBackground.color = selected ? selectedGreen : mediumWood;
        if (status != null)
        {
            status.text = selected ? "ÉQUIPÉ" : "ÉQUIPER";
            status.color = paleGold;
        }
    }

    private IEnumerator AnimateOpen()
    {
        group.interactable = false;
        group.blocksRaycasts = true;
        float elapsed = 0f;
        while (elapsed < 0.20f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.20f);
            group.alpha = t;
            panelRect.localScale = Vector3.Lerp(new Vector3(0.90f, 0.90f, 1f),
                Vector3.one, 1f - Mathf.Pow(1f - t, 3f));
            yield return null;
        }
        group.alpha = 1f;
        panelRect.localScale = Vector3.one;
        group.interactable = true;
    }

    private IEnumerator AnimateClose()
    {
        group.interactable = false;
        float elapsed = 0f;
        while (elapsed < 0.14f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.14f);
            group.alpha = 1f - t;
            panelRect.localScale = Vector3.Lerp(Vector3.one,
                new Vector3(0.96f, 0.96f, 1f), t);
            yield return null;
        }
        group.blocksRaycasts = false;
        group.alpha = 0f;
        panelRect.localScale = Vector3.one;
        root.SetActive(false);
        IsOpen = false;
    }

    private GameObject CreatePanel(Transform parent, string name, Color color,
        Vector2 position, Vector2 size, Color outlineColor, float outlineSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = new Vector2(outlineSize, -outlineSize);
        outline.useGraphicAlpha = true;
        return go;
    }

    private Text CreateText(Transform parent, string name, string value, int size,
        FontStyle style, Vector2 position, Vector2 dimensions, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(9, size - 5);
        text.resizeTextMaxSize = size;
        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.48f);
        shadow.effectDistance = new Vector2(1.5f, -1.5f);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = position;
        return text;
    }

    private Button CreateButton(Transform parent, string name, string label,
        Vector2 position, Vector2 size, Color color, UnityEngine.Events.UnityAction action)
    {
        GameObject go = CreatePanel(parent, name, color, position, size, gold, 3f);
        Image image = go.GetComponent<Image>();
        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.08f, 0.92f, 1f);
        colors.pressedColor = new Color(0.80f, 0.72f, 0.58f, 1f);
        button.colors = colors;
        CreateText(go.transform, "Label", label, 25, FontStyle.Bold,
            Vector2.zero, size, paleGold);
        return button;
    }

    private void PlayClick()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClick();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
