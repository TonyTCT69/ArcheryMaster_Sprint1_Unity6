using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ArenaSelectionContentView : MonoBehaviour
{
    private readonly List<GameObject> cards = new List<GameObject>();
    private RectTransform content;

    public void Initialize(Button ownerTab, Button ownerClose)
    {
        Build();
        Refresh();
    }

    private void Build()
    {
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(transform, false);
        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        StretchInset(viewportRect, 36f);
        viewport.AddComponent<RectMask2D>();

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewport.transform, false);
        content = contentObject.AddComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);

        HorizontalLayoutGroup layout = contentObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 24f;
        layout.padding = new RectOffset(18, 18, 18, 18);
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        ContentSizeFitter fitter = contentObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewportRect;
        scroll.content = content;
        scroll.horizontal = true;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Elastic;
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
        LayoutElement size = card.AddComponent<LayoutElement>();
        size.preferredWidth = 430f;
        size.preferredHeight = 460f;
        Button button = card.AddComponent<Button>();
        button.targetGraphic = frame;
        button.onClick.AddListener(() => SelectArena(arena));
        MainMenuButtonVisualStyle.Apply(button, frame, null);

        GameObject previewObject = new GameObject("Thumbnail");
        previewObject.transform.SetParent(card.transform, false);
        Image preview = previewObject.AddComponent<Image>();
        Texture2D thumbnail = Resources.Load<Texture2D>(arena.thumbnailResourcePath);
        preview.sprite = thumbnail != null
            ? Sprite.Create(
                thumbnail,
                new Rect(0f, 0f, thumbnail.width, thumbnail.height),
                new Vector2(.5f, .5f),
                100f)
            : null;
        preview.preserveAspect = true;
        preview.raycastTarget = false;
        SetRect(preview.rectTransform, new Vector2(.5f, 1f), new Vector2(.5f, 1f),
            new Vector2(.5f, 1f), new Vector2(0f, -24f), new Vector2(374f, 300f));

        Text name = CreateText(card.transform, "Name", arena.displayName, 30,
            FruitGardenUITheme.Cream);
        SetRect(name.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f),
            new Vector2(.5f, 0f), new Vector2(0f, 82f), new Vector2(380f, 52f));
        bool equipped = selected != null && arena.id == selected.id;
        Text state = CreateText(card.transform, "State",
            equipped ? "Équipé" : "Disponible", 24,
            equipped ? FruitGardenUITheme.RipeGold : FruitGardenUITheme.Cream);
        SetRect(state.rectTransform, new Vector2(.5f, 0f), new Vector2(.5f, 0f),
            new Vector2(.5f, 0f), new Vector2(0f, 28f), new Vector2(380f, 44f));
    }

    private void SelectArena(ArenaDefinition arena)
    {
        if (arena == null || !arena.unlockedByDefault)
            return;
        SaveData save = CurrentSave();
        save.selectedArenaId = arena.id;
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
