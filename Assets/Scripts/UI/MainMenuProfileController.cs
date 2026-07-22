using UnityEngine;
using UnityEngine.UI;

public sealed class MainMenuProfileController : MonoBehaviour
{
    private MainMenuView view;
    private GameObject popup;
    private Text nameText, rankText;
    private Image xpFill;
    private RawImage avatar;
    private RawImage popupAvatar;
    private Text popupInfo;
    private InputField nameInput;

    public void Initialize(MainMenuView menuView)
    {
        view = menuView;
        GameObject block = Panel("PlayerProfile", view.SafeAreaRect, new Color(0.20f,0.105f,0.035f,0.96f));
        RectTransform rect = block.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f,1f);
        rect.sizeDelta = new Vector2(360f,94f); rect.anchoredPosition = new Vector2(32f,-28f);
        Button button = block.AddComponent<Button>(); button.targetGraphic = block.GetComponent<Image>(); button.onClick.AddListener(Open);
        avatar = Raw("Avatar", block.transform); Place(avatar.rectTransform,10f,10f,78f,78f);
        nameText = Label("Name",block.transform,22,FontStyle.Bold,TextAnchor.UpperLeft); Place(nameText.rectTransform,96f,49f,248f,35f);
        rankText = Label("Rank",block.transform,17,FontStyle.Normal,TextAnchor.MiddleLeft); Place(rankText.rectTransform,96f,25f,248f,24f);
        GameObject bar = Panel("XpBar",block.transform,new Color(0.025f,0.035f,0.045f,1f)); Place(bar.GetComponent<RectTransform>(),96f,10f,248f,13f);
        xpFill = Panel("Fill",bar.transform,FruitGardenUITheme.LeafGreen).GetComponent<Image>(); xpFill.type = Image.Type.Filled; xpFill.fillMethod = Image.FillMethod.Horizontal; Stretch(xpFill.rectTransform,2f);
        BuildPopup(); Refresh();
    }

    private void BuildPopup()
    {
        popup = Panel("ProfilePopup",view.Root.transform,new Color(0f,0f,0f,0.82f)); Stretch(popup.GetComponent<RectTransform>(),0f);
        GameObject card = Panel("ProfilePanel",popup.transform,new Color(0.16f,0.075f,0.025f,1f)); RectTransform r=card.GetComponent<RectTransform>(); r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f); r.sizeDelta=new Vector2(620f,430f);
        Text title=Label("Title",card.transform,34,FontStyle.Bold,TextAnchor.MiddleCenter); title.text="PROFIL"; Place(title.rectTransform,40f,350f,540f,55f);
        popupAvatar=Raw("Avatar",card.transform); Place(popupAvatar.rectTransform,95f,245f,96f,96f);
        popupInfo=Label("Progress",card.transform,21,FontStyle.Normal,TextAnchor.MiddleLeft); Place(popupInfo.rectTransform,215f,245f,310f,96f);
        nameInput=Input(card.transform); Place(nameInput.GetComponent<RectTransform>(),95f,165f,430f,58f);
        Button save=Action("ENREGISTRER",card.transform,SaveName); Place(save.GetComponent<RectTransform>(),95f,70f,200f,62f);
        Button close=Action("FERMER",card.transform,Close); Place(close.GetComponent<RectTransform>(),325f,70f,200f,62f); popup.SetActive(false);
    }

    private void Open(){Refresh();popup.SetActive(true);} private void Close(){popup.SetActive(false);}
    private void SaveName(){string v=(nameInput.text??"").Trim().Replace("\r","").Replace("\n",""); if(v.Length<3)return; if(v.Length>16)v=v.Substring(0,16); if(GameManager.Instance!=null)GameManager.Instance.MutateSave(s=>s.playerDisplayName=v); Refresh();}
    private void Refresh()
    {
        SaveData s=GameManager.Instance!=null?GameManager.Instance.GetSharedSave():SaveSystem.Load(); int rank=Mathf.Max(1,s.playerRank),xp=Mathf.Max(0,s.playerXp); int required=GameServicesV2.IsInitialized?GameServicesV2.Progression.GetRequiredExperience(rank):250+(rank-1)*90;
        nameText.text=s.playerDisplayName; rankText.text="RANG "+rank+"   EXP "+xp+"/"+required; xpFill.fillAmount=required>0?Mathf.Clamp01(xp/(float)required):1f; if(nameInput!=null)nameInput.text=s.playerDisplayName;
        CollectionItemData c=CollectionManager.Instance!=null?CollectionManager.Instance.GetItem(CollectionCategory.Character,s.selectedArcherSkin):null; string p=c!=null&&!string.IsNullOrEmpty(c.PortraitResourcePath)?c.PortraitResourcePath:c!=null?c.ResourcePath:"Textures/Characters/Skins/archer_skin_0_0"; avatar.texture=Resources.Load<Texture2D>(p); if(popupAvatar!=null)popupAvatar.texture=avatar.texture; if(popupInfo!=null)popupInfo.text="RANG "+rank+"\nEXP "+xp+" / "+required+"\n"+(c!=null?c.Name:"ROWAN");
    }
    private static GameObject Panel(string n,Transform p,Color c){GameObject g=new GameObject(n);g.transform.SetParent(p,false);Image i=g.AddComponent<Image>();i.color=c;Outline o=g.AddComponent<Outline>();o.effectColor=FruitGardenUITheme.RipeGold;o.effectDistance=new Vector2(2f,-2f);return g;}
    private static Text Label(string n,Transform p,int z,FontStyle s,TextAnchor a){GameObject g=new GameObject(n);g.transform.SetParent(p,false);Text t=g.AddComponent<Text>();t.font=s==FontStyle.Bold?CinzelTypography.Bold:CinzelTypography.Regular;t.fontSize=z;t.fontStyle=s;t.alignment=a;t.color=FruitGardenUITheme.Cream;t.raycastTarget=false;return t;}
    private static RawImage Raw(string n,Transform p){GameObject g=new GameObject(n);g.transform.SetParent(p,false);RawImage i=g.AddComponent<RawImage>();i.raycastTarget=false;return i;}
    private static InputField Input(Transform p){GameObject g=Panel("NameInput",p,new Color(.06f,.04f,.025f,1f));InputField i=g.AddComponent<InputField>();Text t=Label("Text",g.transform,25,FontStyle.Normal,TextAnchor.MiddleLeft);Stretch(t.rectTransform,12f);i.textComponent=t;i.characterLimit=16;i.lineType=InputField.LineType.SingleLine;return i;}
    private static Button Action(string l,Transform p,UnityEngine.Events.UnityAction a){GameObject g=Panel(l,p,FruitGardenUITheme.OrchardBrown);Button b=g.AddComponent<Button>();b.targetGraphic=g.GetComponent<Image>();b.onClick.AddListener(a);Text t=Label("Label",g.transform,20,FontStyle.Bold,TextAnchor.MiddleCenter);t.text=l;Stretch(t.rectTransform,4f);return b;}
    private static void Place(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
    private static void Stretch(RectTransform r,float i){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*i;r.offsetMax=Vector2.one*-i;}
}
