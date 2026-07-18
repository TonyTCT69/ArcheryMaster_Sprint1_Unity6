using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu de sélection de personnage, reconstruit dans un style médiéval cohérent
/// avec la Collection. Toute l'interface est créée à l'exécution afin de ne pas
/// imposer de prefab supplémentaire et de préserver les sauvegardes existantes.
/// </summary>
public sealed class MainMenuProfileController : MonoBehaviour
{
    public bool IsOpen { get; private set; }

    private MainMenuView view;
    private GameObject root;
    private CanvasGroup group;
    private RectTransform panelRect;

    private Button rowanButton;
    private Button lyraButton;
    private Image rowanFrame;
    private Image lyraFrame;
    private Image rowanActionBackground;
    private Image lyraActionBackground;
    private Text rowanStatus;
    private Text lyraStatus;
    private GameObject rowanBadge;
    private GameObject lyraBadge;
    private Outline rowanGlow;
    private Outline lyraGlow;

    private readonly Color gold = new Color(0.93f, 0.63f, 0.17f, 1f);
    private readonly Color paleGold = new Color(1f, 0.84f, 0.45f, 1f);
    private readonly Color darkWood = new Color(0.18f, 0.085f, 0.035f, 0.99f);
    private readonly Color mediumWood = new Color(0.34f, 0.16f, 0.055f, 1f);
    private readonly Color parchment = new Color(0.78f, 0.66f, 0.46f, 1f);
    private readonly Color parchmentLight = new Color(0.91f, 0.82f, 0.63f, 1f);
    private readonly Color selectedGreen = new Color(0.20f, 0.46f, 0.08f, 1f);

    // Signature conservée pour rester compatible avec MainMenuController.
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
        dimmer.color = new Color(0f, 0f, 0f, 0.64f);
        dimmer.raycastTarget = true;
        Stretch(dimmer.rectTransform);

        group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        // Correctif 30 :
        // Le menu Personnage reprend désormais les proportions, les marges,
        // les teintes et la hiérarchie visuelle du menu Collection.
        // Le menu Collection n'est pas modifié.
        GameObject panel = CreatePanel(
            root.transform,
            "MedievalPanel",
            darkWood,
            Vector2.zero,
            new Vector2(1420f, 900f),
            gold,
            5f);

        panelRect = panel.GetComponent<RectTransform>();

        CreatePanel(
            panel.transform,
            "Header",
            mediumWood,
            new Vector2(0f, 358f),
            new Vector2(790f, 82f),
            gold,
            4f);

        CreateText(
            panel.transform,
            "Title",
            "PERSONNAGES",
            43,
            FontStyle.Bold,
            new Vector2(0f, 362f),
            new Vector2(750f, 56f),
            paleGold);

        // Correctif 32.1 : sous-titre volontairement supprimé.

        // Les deux cartes occupent la même largeur globale que la grille de
        // Collection et sont centrées avec des marges symétriques.
        CreateCharacterCard(
            panel.transform,
            0,
            "ROWAN",
            "Textures/Characters/Skins/archer_skin_0_0",
            "ARBALÉTRIER ÉQUILIBRÉ",
            "★★★★☆",
            "★★★★☆",
            new Vector2(-338f, -26f),
            new Color(0.10f, 0.29f, 0.48f, 1f),
            out rowanButton,
            out rowanFrame,
            out rowanGlow,
            out rowanActionBackground,
            out rowanStatus,
            out rowanBadge);

        CreateCharacterCard(
            panel.transform,
            1,
            "LYRA",
            "Textures/Characters/Skins/archer_skin_1_0",
            "SPÉCIALISTE DE LA RAPIDITÉ",
            "★★★☆☆",
            "★★★★★",
            new Vector2(338f, -26f),
            new Color(0.45f, 0.10f, 0.06f, 1f),
            out lyraButton,
            out lyraFrame,
            out lyraGlow,
            out lyraActionBackground,
            out lyraStatus,
            out lyraBadge);

        CreateButton(
            panel.transform,
            "CloseButton",
            "RETOUR",
            new Vector2(0f, -394f),
            new Vector2(320f, 56f),
            mediumWood,
            Close);

        root.SetActive(false);
    }



    private void CreateCharacterCard(
        Transform parent,
        int characterId,
        string characterName,
        string resourcePath,
        string role,
        string precisionStars,
        string speedStars,
        Vector2 position,
        Color ribbonColor,
        out Button button,
        out Image frame,
        out Outline glow,
        out Image actionBackground,
        out Text status,
        out GameObject badge)
    {
        GameObject card = CreatePanel(
            parent,
            characterName + "Card",
            parchment,
            position,
            new Vector2(560f, 560f),
            new Color(0.28f, 0.12f, 0.035f, 1f),
            4f);

        frame = card.GetComponent<Image>();
        glow = card.GetComponent<Outline>();

        button = card.AddComponent<Button>();
        button.targetGraphic = frame;

        int capturedId = characterId;
        button.onClick.AddListener(
            () => SelectCharacter(capturedId));

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor =
            new Color(1.06f, 1.03f, 0.96f, 1f);
        colors.pressedColor =
            new Color(0.90f, 0.84f, 0.70f, 1f);
        colors.selectedColor = Color.white;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        // Même double cadre parchemin que dans les cartes de Collection.
        CreatePanel(
            card.transform,
            "InnerParchment",
            parchmentLight,
            Vector2.zero,
            new Vector2(520f, 520f),
            new Color(0.55f, 0.35f, 0.12f, 0.75f),
            2f);

        // Ruban supérieur au même emplacement et avec les mêmes proportions.
        CreatePanel(
            card.transform,
            "NameRibbon",
            ribbonColor,
            new Vector2(0f, 232f),
            new Vector2(440f, 64f),
            gold,
            3f);

        CreateText(
            card.transform,
            "Name",
            characterName,
            31,
            FontStyle.Bold,
            new Vector2(0f, 233f),
            new Vector2(410f, 52f),
            new Color(1f, 0.92f, 0.73f, 1f));

        // Cadre carré pour le portrait, en cohérence avec l'aperçu carré
        // des arbalètes dans le menu Collection.
        GameObject portraitFrame = CreatePanel(
            card.transform,
            "PortraitFrame",
            new Color(0.18f, 0.085f, 0.035f, 0.96f),
            new Vector2(0f, 48f),
            new Vector2(270f, 270f),
            new Color(0.55f, 0.35f, 0.12f, 0.90f),
            2f);

        GameObject portraitObject =
            new GameObject("Portrait");

        portraitObject.transform.SetParent(
            portraitFrame.transform,
            false);

        RawImage portrait =
            portraitObject.AddComponent<RawImage>();

        portrait.texture =
            Resources.Load<Texture2D>(resourcePath);

        portrait.raycastTarget = false;
        portrait.uvRect =
            new Rect(0f, 0f, 1f, 1f);

        RectTransform portraitRect =
            portrait.rectTransform;

        portraitRect.anchorMin =
            portraitRect.anchorMax =
                new Vector2(0.5f, 0.5f);

        portraitRect.pivot =
            new Vector2(0.5f, 0.5f);

        portraitRect.sizeDelta =
            new Vector2(240f, 240f);

        portraitRect.anchoredPosition =
            Vector2.zero;

        AspectRatioFitter fitter =
            portraitObject.AddComponent<AspectRatioFitter>();

        fitter.aspectMode =
            AspectRatioFitter.AspectMode.FitInParent;

        if (portrait.texture != null)
        {
            fitter.aspectRatio =
                portrait.texture.width /
                (float)portrait.texture.height;
        }

        // Badge de rôle construit comme un badge de rareté.
        GameObject roleBadge = CreatePanel(
            card.transform,
            "RoleBadge",
            new Color(0.24f, 0.10f, 0.035f, 0.96f),
            new Vector2(0f, -153f),
            new Vector2(390f, 52f),
            ribbonColor,
            2f);

        CreateText(
            roleBadge.transform,
            "Role",
            role,
            17,
            FontStyle.Bold,
            Vector2.zero,
            new Vector2(370f, 42f),
            new Color(1f, 0.91f, 0.69f, 1f));

        // Bouton d'action identique au langage visuel de Collection.
        GameObject action = CreatePanel(
            card.transform,
            "ActionButton",
            mediumWood,
            new Vector2(0f, -230f),
            new Vector2(420f, 66f),
            gold,
            3f);

        actionBackground =
            action.GetComponent<Image>();

        status = CreateText(
            action.transform,
            "Status",
            "SÉLECTIONNER",
            22,
            FontStyle.Bold,
            Vector2.zero,
            new Vector2(390f, 54f),
            new Color(1f, 0.91f, 0.69f, 1f));

        // Correctif 32.1 : aucun badge ÉQUIPÉ n'est créé près du nom.
        // Le bouton inférieur conserve seul l'état ÉQUIPER / ÉQUIPÉ.
        badge = null;
    }


    private void SelectCharacter(int characterId)
    {
        if (CollectionManager.Instance == null)
            return;

        bool equipped = CollectionManager.Instance.Equip(CollectionCategory.Character, characterId);
        if (!equipped)
            return;

        PlayClick();
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        int selectedId = 0;
        if (CollectionManager.Instance != null)
            selectedId = CollectionManager.Instance.GetSelectedId(CollectionCategory.Character);

        ApplySelection(rowanFrame, rowanGlow, rowanActionBackground, rowanStatus, rowanBadge, selectedId == 0);
        ApplySelection(lyraFrame, lyraGlow, lyraActionBackground, lyraStatus, lyraBadge, selectedId == 1);
    }

    private void ApplySelection(Image frame, Outline glow, Image actionBackground,
        Text status, GameObject badge, bool selected)
    {
        if (frame != null)
            frame.color = selected ? new Color(0.93f, 0.78f, 0.49f, 1f) : parchment;

        if (glow != null)
        {
            glow.effectColor = selected ? new Color(1f, 0.68f, 0.12f, 0.98f) : new Color(0.28f, 0.12f, 0.035f, 1f);
            glow.effectDistance = selected ? new Vector2(7f, -7f) : new Vector2(4f, -4f);
        }

        if (actionBackground != null)
            actionBackground.color = selected ? selectedGreen : mediumWood;

        if (status != null)
        {
            status.text = selected ? "ÉQUIPÉ" : "ÉQUIPER";
            status.color = selected ? paleGold : new Color(1f, 0.91f, 0.69f, 1f);
        }

        if (badge != null)
            badge.SetActive(selected);
    }

    private IEnumerator AnimateOpen()
    {
        group.interactable = false;
        group.blocksRaycasts = true;
        float duration = 0.20f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            group.alpha = t;
            panelRect.localScale = Vector3.Lerp(new Vector3(0.90f, 0.90f, 1f), Vector3.one, eased);
            yield return null;
        }

        group.alpha = 1f;
        panelRect.localScale = Vector3.one;
        group.interactable = true;
    }

    private IEnumerator AnimateClose()
    {
        group.interactable = false;
        float duration = 0.14f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            group.alpha = 1f - t;
            panelRect.localScale = Vector3.Lerp(Vector3.one, new Vector3(0.96f, 0.96f, 1f), t);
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
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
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
        text.verticalOverflow = VerticalWrapMode.Overflow;

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        shadow.effectDistance = new Vector2(2f, -2f);

        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = position;
        return text;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 position,
        Vector2 size, Color color, UnityEngine.Events.UnityAction action)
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

        CreateText(go.transform, "Label", label, 27, FontStyle.Bold,
            Vector2.zero, size, new Color(1f, 0.91f, 0.69f, 1f));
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
