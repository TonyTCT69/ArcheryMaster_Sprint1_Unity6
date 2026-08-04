using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class ProfileAvatarSelection
{
    public static event Action<int> AvatarChanged;

    public static CollectionItemData GetAvatar(int avatarId)
    {
        if (IsAchievementAvatarId(avatarId))
            return null;
        CollectionManager manager = CollectionManager.Instance;
        if (manager == null)
            return null;

        CollectionItemData avatar = manager.GetItem(CollectionCategory.Character, avatarId);
        if (avatar != null)
            return avatar;

        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();
        int fallbackId = save != null ? save.selectedArcherSkin : 0;
        avatar = manager.GetItem(CollectionCategory.Character, fallbackId) ??
            manager.GetItem(CollectionCategory.Character, 0);
        if (avatar != null && save != null && save.selectedAvatarId != avatar.Id)
        {
            save.selectedAvatarId = avatar.Id;
            if (GameManager.Instance != null)
                GameManager.Instance.MutateSave(data => data.selectedAvatarId = avatar.Id);
            else
                SaveSystem.Save(save);
        }
        return avatar;
    }

    public static bool IsAchievementAvatarId(int id) => id <= -1001 && id >= -1004;
    public static string GetAchievementRewardId(int id)
    {
        switch(id){case -1001:return "avatar_hawk";case -1002:return "avatar_champion";case -1003:return "avatar_adventurer";case -1004:return "avatar_alchemist";default:return string.Empty;}
    }
    public static string GetAchievementAvatarName(int id)
    {
        switch(id){case -1001:return "Œil de faucon";case -1002:return "Champion";case -1003:return "Aventurier";case -1004:return "Alchimiste";default:return string.Empty;}
    }
    public static Texture2D LoadAchievementPortrait(int id)
    {
        string rewardId=GetAchievementRewardId(id);
        string path=AchievementSystem.GetRewardSpritePath(AchievementRewardType.Avatar,rewardId);
        return string.IsNullOrEmpty(path)?null:Resources.Load<Texture2D>(path);
    }
    public static void SelectAchievement(int id)
    {
        string rewardId=GetAchievementRewardId(id);
        SaveData save=GameManager.Instance!=null?GameManager.Instance.GetSharedSave():SaveSystem.Load();
        if(save==null||save.unlockedAchievementAvatarIds==null||!save.unlockedAchievementAvatarIds.Contains(rewardId))return;
        if(GameManager.Instance!=null)GameManager.Instance.MutateSave(data=>data.selectedAvatarId=id);else{save.selectedAvatarId=id;SaveSystem.Save(save);}
        AvatarChanged?.Invoke(id);
    }

    public static Texture2D LoadPortrait(CollectionItemData avatar)
    {
        string path = avatar != null && !string.IsNullOrEmpty(avatar.ProfileAvatarResourcePath)
            ? avatar.ProfileAvatarResourcePath
            : avatar != null ? avatar.ResourcePath :
                "Textures/Characters/Skins/archer_skin_0_0";
        return Resources.Load<Texture2D>(path);
    }

    public static void Select(int avatarId)
    {
        CollectionItemData avatar = GetAvatar(avatarId);
        if (avatar == null || avatar.Id != avatarId)
            return;

        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();
        if (save != null && save.selectedAvatarId == avatarId)
            return;

        if (GameManager.Instance != null)
            GameManager.Instance.MutateSave(data => data.selectedAvatarId = avatarId);
        else
        {
            save.selectedAvatarId = avatarId;
            SaveSystem.Save(save);
        }
        AvatarChanged?.Invoke(avatarId);
    }
}

public sealed class AvatarSelectionContentView : MonoBehaviour
{
    private readonly List<Button> cards = new List<Button>();
    private RectTransform content;
    private Button tabButton;
    private Button closeButton;

    public void Initialize(Button ownerTab, Button menuCloseButton)
    {
        tabButton = ownerTab;
        closeButton = menuCloseButton;
        Build();
        Refresh();
    }

    private void OnEnable()
    {
        ProfileAvatarSelection.AvatarChanged += HandleAvatarChanged;
        AchievementEvents.AvatarsUnlockedChanged += Refresh;
        if (content != null)
            Refresh();
    }

    private void OnDisable()
    {
        ProfileAvatarSelection.AvatarChanged -= HandleAvatarChanged;
        AchievementEvents.AvatarsUnlockedChanged -= Refresh;
    }

    private void HandleAvatarChanged(int avatarId) { Refresh(); }

    private void Build()
    {
        GameObject viewport = CreateImage("Viewport", transform,
            FruitGardenUITheme.GetPanelSprite(), new Color(0.24f, 0.12f, 0.045f, 0.72f));
        Stretch(viewport.GetComponent<RectTransform>(), 24f);
        viewport.AddComponent<RectMask2D>();

        GameObject container = new GameObject("AvatarGrid");
        container.transform.SetParent(viewport.transform, false);
        content = container.AddComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        GridLayoutGroup grid = container.AddComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(21, 21, 19, 19);
        grid.spacing = new Vector2(16f, 16f);
        grid.cellSize = new Vector2(264f, 310f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.UpperCenter;
        container.AddComponent<ContentSizeFitter>().verticalFit =
            ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll = viewport.AddComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }

    public void Refresh()
    {
        if (CollectionManager.Instance == null || content == null)
            return;
        foreach (Button card in cards)
            if (card != null) Destroy(card.gameObject);
        cards.Clear();

        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        int selectedId = save != null ? save.selectedAvatarId : 0;
        IReadOnlyList<CollectionItemData> avatars =
            CollectionManager.Instance.GetDisplayItems(CollectionCategory.Character);
        for (int i = 0; i < avatars.Count; i++)
            CreateCard(avatars[i], selectedId);
        if(save!=null&&save.unlockedAchievementAvatarIds!=null)
            for(int id=-1001;id>=-1004;id--)
                if(save.unlockedAchievementAvatarIds.Contains(ProfileAvatarSelection.GetAchievementRewardId(id)))
                    CreateAchievementCard(id,selectedId);
        ConfigureNavigation();
    }

    private void CreateAchievementCard(int id,int selectedId)
    {
        bool selected=id==selectedId;
        GameObject card=CreateImage("Avatar_"+id,content,FruitGardenUITheme.GetPanelSprite(),new Color(0.72f,0.57f,0.34f,1f));
        Outline outline=card.AddComponent<Outline>();outline.effectColor=selected?new Color(0.28f,0.70f,0.16f,1f):new Color(0.31f,0.14f,0.04f,1f);outline.effectDistance=selected?new Vector2(5f,-5f):new Vector2(3f,-3f);
        Text name=CreateText("Name",card.transform,ProfileAvatarSelection.GetAchievementAvatarName(id).ToUpperInvariant(),21);SetRect(name.rectTransform,0.06f,0.84f,0.94f,0.97f);
        GameObject portraitObject=new GameObject("Portrait");portraitObject.transform.SetParent(card.transform,false);RawImage portrait=portraitObject.AddComponent<RawImage>();portrait.texture=ProfileAvatarSelection.LoadAchievementPortrait(id);portrait.raycastTarget=false;SetRect(portrait.rectTransform,0.12f,0.22f,0.88f,0.80f);
        AspectRatioFitter fitter=portraitObject.AddComponent<AspectRatioFitter>();fitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fitter.aspectRatio=1f;
        Text status=CreateText("Status",card.transform,selected?"SÉLECTIONNÉ":"CHOISIR",19);status.color=selected?new Color(0.55f,1f,0.35f,1f):FruitGardenUITheme.Cream;SetRect(status.rectTransform,0.10f,0.035f,0.90f,0.17f);
        Button button=card.AddComponent<Button>();button.targetGraphic=card.GetComponent<Image>();FruitGardenUITheme.ConfigureArmoryItemButton(button);button.onClick.AddListener(()=>ProfileAvatarSelection.SelectAchievement(id));cards.Add(button);
    }

    public void FocusSelectedAvatar()
    {
        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        int id = save != null ? save.selectedAvatarId : 0;
        Button card = cards.Find(value => value != null && value.name == "Avatar_" + id);
        if (card != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(card.gameObject);
    }

    private void CreateCard(CollectionItemData item, int selectedId)
    {
        bool selected = item.Id == selectedId;
        GameObject card = CreateImage("Avatar_" + item.Id, content,
            FruitGardenUITheme.GetPanelSprite(), new Color(0.72f, 0.57f, 0.34f, 1f));
        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = selected ? new Color(0.28f, 0.70f, 0.16f, 1f) :
            new Color(0.31f, 0.14f, 0.04f, 1f);
        outline.effectDistance = selected ? new Vector2(5f, -5f) : new Vector2(3f, -3f);

        Text name = CreateText("Name", card.transform, item.Name.ToUpperInvariant(), 21);
        SetRect(name.rectTransform, 0.06f, 0.84f, 0.94f, 0.97f);
        GameObject portraitObject = new GameObject("Portrait");
        portraitObject.transform.SetParent(card.transform, false);
        RawImage portrait = portraitObject.AddComponent<RawImage>();
        portrait.texture = ProfileAvatarSelection.LoadPortrait(item);
        portrait.raycastTarget = false;
        SetRect(portrait.rectTransform, 0.12f, 0.22f, 0.88f, 0.80f);
        AspectRatioFitter fitter = portraitObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        if (portrait.texture != null)
            fitter.aspectRatio = portrait.texture.width / (float)portrait.texture.height;

        Text status = CreateText("Status", card.transform,
            selected ? "SÉLECTIONNÉ" : "CHOISIR", 19);
        status.color = selected ? new Color(0.55f, 1f, 0.35f, 1f) : FruitGardenUITheme.Cream;
        SetRect(status.rectTransform, 0.10f, 0.035f, 0.90f, 0.17f);

        Button button = card.AddComponent<Button>();
        button.targetGraphic = card.GetComponent<Image>();
        FruitGardenUITheme.ConfigureArmoryItemButton(button);
        int id = item.Id;
        button.onClick.AddListener(() => ProfileAvatarSelection.Select(id));
        cards.Add(button);
    }

    private void ConfigureNavigation()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            Navigation nav = cards[i].navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = cards[(i + cards.Count - 1) % cards.Count];
            nav.selectOnRight = cards[(i + 1) % cards.Count];
            nav.selectOnUp = tabButton;
            nav.selectOnDown = closeButton;
            cards[i].navigation = nav;
        }
    }

    private static GameObject CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        return go;
    }

    private static Text CreateText(string name, Transform parent, string value, int size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = value;
        text.font = CinzelTypography.Bold;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = FruitGardenUITheme.Cream;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, float minX, float minY, float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = Vector2.one * -inset;
    }
}
