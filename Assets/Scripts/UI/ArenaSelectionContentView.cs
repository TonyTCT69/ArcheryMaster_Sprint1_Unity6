using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ArenaSelectionContentView : MonoBehaviour
{
    private readonly List<GameObject> cards = new List<GameObject>();
    private RectTransform content;
    private RectTransform viewport;
    private GridLayoutGroup grid;

    private const int ColumnCount = 3;
    private const float HorizontalPadding = 18f;
    private const float HorizontalSpacing = 14f;
    private const float VerticalSpacing = 18f;
    private const float CardAspect = 0.82f;

    public void Initialize(Button ownerTab, Button ownerClose)
    {
        Build();
        Refresh();
    }

    private void Build()
    {
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(transform, false);
        this.viewport = viewport.AddComponent<RectTransform>();
        StretchInset(this.viewport, 36f);
        viewport.AddComponent<RectMask2D>();

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewport.transform, false);
        content = contentObject.AddComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);

        grid = contentObject.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = ColumnCount;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.spacing = new Vector2(HorizontalSpacing, VerticalSpacing);
        grid.padding = new RectOffset(
            (int)HorizontalPadding, (int)HorizontalPadding, 18, 18);
        ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = gameObject.AddComponent<ScrollRect>();
        scroll.viewport = this.viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.inertia = true;
        scroll.elasticity = 0.08f;
        scroll.decelerationRate = 0.135f;
        scroll.scrollSensitivity = 24f;
        UpdateCellSize();
    }

    private void OnRectTransformDimensionsChange()
    {
        UpdateCellSize();
    }

    private void UpdateCellSize()
    {
        if (viewport == null || grid == null)
            return;
        float availableWidth = viewport.rect.width -
            HorizontalPadding * 2f - HorizontalSpacing * (ColumnCount - 1);
        if (availableWidth <= 0f)
            return;
        float width = Mathf.Floor(availableWidth / ColumnCount);
        grid.cellSize = new Vector2(width, Mathf.Floor(width / CardAspect));
    }

    public void Refresh()
    {
        for (int i = 0; i < cards.Count; i++)
            Destroy(cards[i]);
        cards.Clear();
        SaveData save = CurrentSave();
        ArenaDefinition selected = ArenaCatalog.ResolveAndRepair(save);
        IReadOnlyList<ArenaDefinition> definitions = ArenaCatalog.GetOrderedDefinitions();
        for (int i = 0; i < definitions.Count; i++)
            CreateCard(definitions[i], selected);
    }

    public void FocusFirstCard()
    {
        if (cards.Count > 0 && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(cards[0]);
    }

    private void CreateCard(ArenaDefinition arena, ArenaDefinition selected)
    {
        GameObject card = new GameObject("ArenaCard_" + arena.id);
        card.transform.SetParent(content, false);
        cards.Add(card);
        Image frame = card.AddComponent<Image>();
        frame.sprite = FruitGardenUITheme.GetButtonSprite();
        frame.type = frame.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        frame.color = arena == selected ? new Color(1f, .82f, .42f, 1f) : Color.white;
        Button button = card.AddComponent<Button>();
        button.targetGraphic = frame;
        button.onClick.AddListener(() => SelectArena(arena));
        MainMenuButtonVisualStyle.Apply(button, frame, null, false);
        FruitGardenUITheme.ConfigureArmoryItemButton(button);

        GameObject previewObject = new GameObject("Thumbnail");
        previewObject.transform.SetParent(card.transform, false);
        Image preview = previewObject.AddComponent<Image>();
        preview.sprite = Resources.Load<Sprite>(arena.thumbnailResourcePath);
        preview.preserveAspect = true;
        preview.raycastTarget = false;
        SetRect(preview.rectTransform, new Vector2(.08f, .36f), new Vector2(.92f, .94f),
            new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);

        Text name = CreateText(card.transform, "Name", arena.displayName, 21,
            FruitGardenUITheme.Cream);
        SetRect(name.rectTransform, new Vector2(.04f, .17f), new Vector2(.96f, .36f),
            new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        bool equipped = selected != null && arena.id == selected.id;
        Text state = CreateText(card.transform, "State",
            equipped ? "Équipée" : "Équiper", 17,
            equipped ? FruitGardenUITheme.RipeGold : FruitGardenUITheme.Cream);
        SetRect(state.rectTransform, new Vector2(.04f, .03f), new Vector2(.96f, .18f),
            new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
    }

    private void SelectArena(ArenaDefinition arena)
    {
        if (arena == null || !arena.unlockedByDefault)
            return;
        SaveData save = CurrentSave();
        if (!ArenaCatalog.EquipArena(save, arena.id, false))
            return;
        if (GameManager.Instance != null && GameManager.Instance.GetSharedSave() == save)
            GameManager.Instance.SaveGame();
        else
            SaveSystem.Save(save);
        UIInteractionAudio.PlayClickOnce();
        Refresh();
    }

    private static SaveData CurrentSave()
    {
        return GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
    }

    private static Text CreateText(Transform parent, string name,
        string value, int size, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = value;
        text.font = CinzelTypography.SemiBold;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static void StretchInset(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
