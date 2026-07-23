using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuProfileController : MonoBehaviour
{
    private MainMenuView view;
    private GameObject popup;
    private GameObject identityContent;
    private GameObject avatarContent;
    private GameObject titlesContent;
    private GameObject statisticsContent;
    private GameObject titlePopup;
    private Transform titleList;
    private Text nameText;
    private Text mainMenuTitle;
    private Text identityName;
    private Text identityRank;
    private Text identityTitle;
    private Text identityCharacter;
    private RawImage avatar;
    private RawImage identityAvatar;
    private InputField nameInput;
    private Button identityTab;
    private Button avatarTab;
    private Button titlesTab;
    private Button statisticsTab;
    private Image identityTabImage;
    private Image avatarTabImage;
    private Image titlesTabImage;
    private Image statisticsTabImage;
    private StatisticsMenuController statisticsView;
    private AvatarSelectionContentView avatarView;
    private GameManager subscribedGameManager;

    public void Initialize(MainMenuView menuView)
    {
        view = menuView;
        GameObject block = Panel("PlayerProfile", view.SafeAreaRect,
            new Color(0.20f, 0.105f, 0.035f, 0.96f));
        RectTransform rect = block.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(360f, 94f);
        rect.anchoredPosition = new Vector2(32f, -28f);
        Button button = block.AddComponent<Button>();
        button.targetGraphic = block.GetComponent<Image>();
        button.onClick.AddListener(Open);
        avatar = Raw("Avatar", block.transform);
        Place(avatar.rectTransform, 10f, 10f, 78f, 78f);
        nameText = Label("Name", block.transform, 22, FontStyle.Bold,
            TextAnchor.MiddleLeft);
        Place(nameText.rectTransform, 96f, 42f, 248f, 38f);
        mainMenuTitle = Label("SelectedProfileTitle", block.transform, 17,
            FontStyle.Normal, TextAnchor.MiddleLeft);
        mainMenuTitle.color = FruitGardenUITheme.RipeGold;
        Place(mainMenuTitle.rectTransform, 96f, 14f, 248f, 28f);
        BuildPopup();
        Subscribe();
        Refresh();
    }

    private void BuildPopup()
    {
        popup = Panel("ProfilePopup", view.Root.transform,
            new Color(0f, 0f, 0f, 0.82f));
        Stretch(popup.GetComponent<RectTransform>(), 0f);

        GameObject card = Panel("ProfilePanel", popup.transform,
            new Color(0.16f, 0.075f, 0.025f, 1f));
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot =
            new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(1540f, 880f);

        Text title = Label("Title", card.transform, 40, FontStyle.Bold,
            TextAnchor.MiddleCenter);
        title.text = "PROFIL";
        PlaceTop(title.rectTransform, 420f, 22f, 700f, 70f);

        identityTab = Action("Fiche d'identité", card.transform,
            () => SelectTab(0));
        PlaceTop(identityTab.GetComponent<RectTransform>(), 80f, 105f, 330f, 72f);
        identityTabImage = identityTab.GetComponent<Image>();
        avatarTab = Action("Avatar", card.transform,
            () => SelectTab(1));
        PlaceTop(avatarTab.GetComponent<RectTransform>(), 430f, 105f, 330f, 72f);
        avatarTabImage = avatarTab.GetComponent<Image>();
        titlesTab = Action("Titres", card.transform, () => SelectTab(2));
        PlaceTop(titlesTab.GetComponent<RectTransform>(), 780f, 105f, 330f, 72f);
        titlesTabImage = titlesTab.GetComponent<Image>();
        statisticsTab = Action("Statistiques", card.transform, () => SelectTab(3));
        PlaceTop(statisticsTab.GetComponent<RectTransform>(), 1130f, 105f, 330f, 72f);
        statisticsTabImage = statisticsTab.GetComponent<Image>();

        identityContent = Panel("IdentityContent", card.transform,
            new Color(0.10f, 0.052f, 0.022f, 0.96f));
        SetRect(identityContent.GetComponent<RectTransform>(), 0.055f, 0.105f,
            0.945f, 0.77f);
        BuildIdentityContent(identityContent.transform);

        avatarContent = Panel("AvatarContent", card.transform,
            new Color(0.10f, 0.052f, 0.022f, 0.96f));
        SetRect(avatarContent.GetComponent<RectTransform>(), 0.055f, 0.105f,
            0.945f, 0.77f);

        titlesContent = Panel("TitlesContent", card.transform,
            new Color(0.10f, 0.052f, 0.022f, 0.96f));
        SetRect(titlesContent.GetComponent<RectTransform>(), 0.055f, 0.105f, 0.945f, 0.77f);
        Button manageTitles = Action("CHOISIR UN TITRE", titlesContent.transform, OpenTitlePopup);
        SetRect(manageTitles.GetComponent<RectTransform>(), 0.30f, 0.42f, 0.70f, 0.58f);

        statisticsContent = new GameObject("StatisticsContent");
        statisticsContent.transform.SetParent(card.transform, false);
        SetRect(statisticsContent.AddComponent<RectTransform>(), 0.055f, 0.105f, 0.945f, 0.77f);
        statisticsView = statisticsContent.AddComponent<StatisticsMenuController>();
        statisticsView.InitializeEmbedded(statisticsContent.transform);

        Button close = Action("FERMER", card.transform, Close);
        Place(close.GetComponent<RectTransform>(), 610f, 22f, 320f, 58f);

        avatarView = avatarContent.AddComponent<AvatarSelectionContentView>();
        avatarView.Initialize(avatarTab, close);

        BuildTitlePopup();

        popup.SetActive(false);
    }

    private void BuildIdentityContent(Transform parent)
    {
        Text heading = Label("IdentityHeading", parent, 31, FontStyle.Bold,
            TextAnchor.MiddleCenter);
        heading.text = "FICHE D'IDENTITÉ";
        SetRect(heading.rectTransform, 0.08f, 0.82f, 0.92f, 0.96f);

        GameObject portraitFrame = Panel("AvatarFrame", parent,
            new Color(0.06f, 0.04f, 0.025f, 1f));
        SetRect(portraitFrame.GetComponent<RectTransform>(), 0.08f, 0.25f,
            0.34f, 0.78f);
        identityAvatar = Raw("ProfileAvatar", portraitFrame.transform);
        Stretch(identityAvatar.rectTransform, 22f);

        identityName = Label("PlayerName", parent, 29, FontStyle.Bold,
            TextAnchor.MiddleLeft);
        SetRect(identityName.rectTransform, 0.40f, 0.70f, 0.88f, 0.80f);
        identityTitle = Label("ProfileTitle", parent, 23, FontStyle.Normal,
            TextAnchor.MiddleLeft);
        identityTitle.color = FruitGardenUITheme.RipeGold;
        SetRect(identityTitle.rectTransform, 0.40f, 0.60f, 0.88f, 0.70f);
        identityRank = Label("PlayerRank", parent, 27, FontStyle.Bold,
            TextAnchor.MiddleLeft);
        identityRank.color = FruitGardenUITheme.RipeGold;
        SetRect(identityRank.rectTransform, 0.40f, 0.53f, 0.88f, 0.65f);
        identityCharacter = Label("EquippedCharacter", parent, 23,
            FontStyle.Normal, TextAnchor.MiddleLeft);
        SetRect(identityCharacter.rectTransform, 0.40f, 0.40f, 0.88f, 0.52f);

        Button titleSelector = Action("CHANGER DE TITRE", parent, OpenTitlePopup);
        SetRect(titleSelector.GetComponent<RectTransform>(), 0.67f, 0.34f, 0.91f, 0.43f);

        nameInput = Input(parent);
        SetRect(nameInput.GetComponent<RectTransform>(), 0.40f, 0.22f,
            0.72f, 0.34f);
        Button save = Action("ENREGISTRER", parent, SaveName);
        SetRect(save.GetComponent<RectTransform>(), 0.74f, 0.22f, 0.91f, 0.34f);
    }

    private void Open()
    {
        Refresh();
        SelectTab(0);
        popup.SetActive(true);
    }

    private void Close()
    {
        if (titlePopup != null)
            titlePopup.SetActive(false);
        popup.SetActive(false);
    }

    private void BuildTitlePopup()
    {
        titlePopup = Panel("ProfileTitleSelection", popup.transform,
            new Color(0f, 0f, 0f, 0.88f));
        Stretch(titlePopup.GetComponent<RectTransform>(), 0f);
        GameObject card = Panel("TitleSelectionPanel", titlePopup.transform,
            new Color(0.16f, 0.075f, 0.025f, 1f));
        RectTransform rect = card.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(900f, 760f);
        Text heading = Label("Heading", card.transform, 34, FontStyle.Bold,
            TextAnchor.MiddleCenter);
        heading.text = "TITRES";
        PlaceTop(heading.rectTransform, 150f, 28f, 600f, 64f);
        GameObject list = new GameObject("TitleList", typeof(RectTransform));
        list.transform.SetParent(card.transform, false);
        titleList = list.transform;
        SetRect(list.GetComponent<RectTransform>(), 0.09f, 0.16f, 0.91f, 0.84f);
        Button close = Action("FERMER", card.transform, CloseTitlePopup);
        Place(close.GetComponent<RectTransform>(), 300f, 28f, 300f, 60f);
        titlePopup.SetActive(false);
    }

    private void OpenTitlePopup()
    {
        RefreshTitleList();
        titlePopup.SetActive(true);
    }

    private void CloseTitlePopup()
    {
        titlePopup.SetActive(false);
    }

    private void SelectTab(int tab)
    {
        identityContent.SetActive(tab == 0);
        avatarContent.SetActive(tab == 1);
        titlesContent.SetActive(tab == 2);
        statisticsContent.SetActive(tab == 3);
        Image[] images = { identityTabImage, avatarTabImage, titlesTabImage, statisticsTabImage };
        for (int i = 0; i < images.Length; i++)
            images[i].color = i == tab ? FruitGardenUITheme.LeafGreen : FruitGardenUITheme.OrchardBrown;
        if (tab == 1 && avatarView != null)
        {
            avatarView.Refresh();
            avatarView.FocusSelectedAvatar();
        }
        if (tab == 3 && statisticsView != null)
            statisticsView.Refresh();
        UIInteractionAudio.PlayClickOnce();
    }

    private void OnEnable()
    {
        Subscribe();
        ProfileAvatarSelection.AvatarChanged += HandleAvatarChanged;
        if (nameText != null)
            Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
        ProfileAvatarSelection.AvatarChanged -= HandleAvatarChanged;
    }

    private void Subscribe()
    {
        Unsubscribe();
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.CollectionChanged += Refresh;
        subscribedGameManager = GameManager.Instance;
        if (subscribedGameManager != null)
        {
            subscribedGameManager.SaveChanged += HandleSaveChanged;
            subscribedGameManager.ProfileTitleChanged += HandleProfileTitleChanged;
        }
        AchievementEvents.RewardClaimed += HandleRewardClaimed;
    }

    private void Unsubscribe()
    {
        if (CollectionManager.Instance != null)
            CollectionManager.Instance.CollectionChanged -= Refresh;
        if (subscribedGameManager != null)
        {
            subscribedGameManager.SaveChanged -= HandleSaveChanged;
            subscribedGameManager.ProfileTitleChanged -= HandleProfileTitleChanged;
        }
        AchievementEvents.RewardClaimed -= HandleRewardClaimed;
        subscribedGameManager = null;
    }

    private void HandleSaveChanged(SaveData save)
    {
        Refresh();
    }

    private void HandleProfileTitleChanged(string titleId)
    {
        Refresh();
        if (titlePopup != null && titlePopup.activeInHierarchy)
            RefreshTitleList();
    }

    private void HandleAvatarChanged(int avatarId)
    {
        Refresh();
    }

    private void HandleRewardClaimed(RuntimeAchievementDefinition achievement)
    {
        Refresh();
        if (avatarView != null && avatarView.isActiveAndEnabled)
            avatarView.Refresh();
        if (titlePopup != null && titlePopup.activeInHierarchy)
            RefreshTitleList();
    }

    private void SaveName()
    {
        string value = (nameInput.text ?? string.Empty).Trim()
            .Replace("\r", string.Empty).Replace("\n", string.Empty);
        if (value.Length < 3)
            return;
        if (value.Length > 16)
            value = value.Substring(0, 16);
        if (GameManager.Instance != null)
            GameManager.Instance.MutateSave(save => save.playerDisplayName = value);
        Refresh();
    }

    private void SelectTitle(string titleId)
    {
        SaveData save = GameManager.Instance != null ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        if (save == null) return;
        if (GameManager.Instance != null)
        {
            if (!GameManager.Instance.TrySelectProfileTitle(titleId)) return;
            return;
        }
        if (!AchievementSystem.SelectTitle(save, titleId)) return;
        SaveSystem.Save(save);
        Refresh();
        RefreshTitleList();
    }

    private void RefreshTitleList()
    {
        if (titleList == null) return;
        for (int i = titleList.childCount - 1; i >= 0; i--)
            Destroy(titleList.GetChild(i).gameObject);
        SaveData save = GameManager.Instance != null ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
        if (save == null) return;
        AddTitleOption("", "Aucun titre", save.selectedProfileTitleId);
        if (save.unlockedProfileTitleIds == null) return;
        for (int i = 0; i < save.unlockedProfileTitleIds.Count; i++)
        {
            string id = save.unlockedProfileTitleIds[i];
            if (!AchievementSystem.IsKnownTitle(id)) continue;
            AddTitleOption(id, AchievementSystem.GetTitleDisplayName(id), save.selectedProfileTitleId);
        }
    }

    private void AddTitleOption(string id, string displayName, string selectedId)
    {
        int index = titleList.childCount;
        bool selected = string.Equals(id, selectedId, System.StringComparison.Ordinal);
        string label = displayName;
        Button option = Action(label, titleList, () => SelectTitle(id));
        RectTransform rect = option.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(0f, 0f);
        rect.offsetMax = new Vector2(0f, 0f);
        rect.sizeDelta = new Vector2(0f, 68f);
        rect.anchoredPosition = new Vector2(0f, -index * 78f);
        LayoutElement fixedLayout = option.gameObject.AddComponent<LayoutElement>();
        fixedLayout.minHeight = fixedLayout.preferredHeight = 68f;
        Text badge = Label("SelectedBadge", option.transform, 15, FontStyle.Bold, TextAnchor.MiddleRight);
        badge.text = "SELECTIONNE";
        badge.gameObject.SetActive(selected);
        SetRect(badge.rectTransform, 0.72f, 0f, 0.96f, 1f);
        option.GetComponent<Image>().color = selected ? FruitGardenUITheme.LeafGreen : FruitGardenUITheme.OrchardBrown;
    }

    private void Refresh()
    {
        SaveData save = GameManager.Instance != null
            ? GameManager.Instance.GetSharedSave()
            : SaveSystem.Load();
        if (save == null)
            save = new SaveData();

        CollectionItemData character = CollectionManager.Instance != null
            ? CollectionManager.Instance.GetItem(CollectionCategory.Character,
                save.selectedArcherSkin)
            : null;
        CollectionItemData selectedAvatar =
            ProfileAvatarSelection.GetAvatar(save.selectedAvatarId);
        Texture2D portrait = ProfileAvatarSelection.LoadPortrait(selectedAvatar);
        if (ProfileAvatarSelection.IsAchievementAvatarId(save.selectedAvatarId))
            portrait = ProfileAvatarSelection.LoadAchievementPortrait(save.selectedAvatarId);

        nameText.text = save.playerDisplayName;
        avatar.texture = portrait;
        RefreshMainMenuTitle(save);
        if (identityName != null)
            identityName.text = save.playerDisplayName;
        if (identityRank != null)
            identityRank.text = "Rang " + Mathf.Max(1, save.playerRank);
        if (identityTitle != null)
        {
            if (!AchievementSystem.ValidateSelectedTitle(save))
            {
                if (GameManager.Instance != null) GameManager.Instance.SaveGame(); else SaveSystem.Save(save);
            }
            bool hasTitle = !string.IsNullOrEmpty(save.selectedProfileTitleId);
            identityTitle.gameObject.SetActive(hasTitle);
            if (hasTitle)
                identityTitle.text = AchievementSystem.GetTitleDisplayName(save.selectedProfileTitleId);
        }
        if (identityCharacter != null)
            identityCharacter.text = "Personnage : " +
                (character != null ? character.Name : "ROWAN");
        if (identityAvatar != null)
            identityAvatar.texture = portrait;
        if (nameInput != null && !nameInput.isFocused)
            nameInput.text = save.playerDisplayName;
        if (avatarView != null && avatarContent.activeInHierarchy)
            avatarView.Refresh();
    }

    private void RefreshMainMenuTitle(SaveData save)
    {
        if (mainMenuTitle == null)
            return;

        string titleId = save != null ? save.selectedProfileTitleId : "";
        bool hasValidTitle =
            !string.IsNullOrEmpty(titleId) &&
            AchievementSystem.IsKnownTitle(titleId) &&
            save.unlockedProfileTitleIds != null &&
            save.unlockedProfileTitleIds.Contains(titleId);

        mainMenuTitle.gameObject.SetActive(hasValidTitle);
        if (hasValidTitle)
            mainMenuTitle.text = AchievementSystem.GetTitleDisplayName(titleId);
        else if (!string.IsNullOrEmpty(titleId))
            Debug.LogWarning("Titre de profil introuvable pour le menu principal : " + titleId);
    }

    private static GameObject Panel(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = FruitGardenUITheme.GetPanelSprite();
        image.type = image.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = FruitGardenUITheme.RipeGold;
        outline.effectDistance = new Vector2(2f, -2f);
        return go;
    }

    private static Text Label(string name, Transform parent, int size,
        FontStyle style, TextAnchor alignment)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = style == FontStyle.Bold ? CinzelTypography.Bold :
            CinzelTypography.Regular;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = FruitGardenUITheme.Cream;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(15, size - 8);
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        return text;
    }

    private static RawImage Raw(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RawImage image = go.AddComponent<RawImage>();
        image.raycastTarget = false;
        return image;
    }

    private static InputField Input(Transform parent)
    {
        GameObject go = Panel("NameInput", parent,
            new Color(0.06f, 0.04f, 0.025f, 1f));
        InputField input = go.AddComponent<InputField>();
        Text text = Label("Text", go.transform, 24, FontStyle.Normal,
            TextAnchor.MiddleLeft);
        Stretch(text.rectTransform, 12f);
        input.textComponent = text;
        input.characterLimit = 16;
        input.lineType = InputField.LineType.SingleLine;
        return input;
    }

    private static Button Action(string label, Transform parent,
        UnityEngine.Events.UnityAction action)
    {
        GameObject go = Panel(label, parent, FruitGardenUITheme.OrchardBrown);
        Button button = go.AddComponent<Button>();
        button.targetGraphic = go.GetComponent<Image>();
        button.onClick.AddListener(action);
        Text text = Label("Label", go.transform, 20, FontStyle.Bold,
            TextAnchor.MiddleCenter);
        text.text = label;
        Stretch(text.rectTransform, 4f);
        return button;
    }

    private static void Place(RectTransform rect, float x, float y,
        float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void PlaceTop(RectTransform rect, float x, float y,
        float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void SetRect(RectTransform rect, float minX, float minY,
        float maxX, float maxY)
    {
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = Vector2.one * -inset;
    }
}
