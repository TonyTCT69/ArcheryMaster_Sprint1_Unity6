using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class MainMenuAchievementShortcut : MonoBehaviour
{
    public void Initialize(MainMenuView view, UnityAction onClick)
    {
        GameObject go=new GameObject("AchievementsButton"); go.transform.SetParent(view.SafeAreaRect,false);
        Image image=go.AddComponent<Image>(); image.color=new Color(0.20f,0.105f,0.035f,0.96f);
        Outline outline=go.AddComponent<Outline>(); outline.effectColor=FruitGardenUITheme.RipeGold; outline.effectDistance=new Vector2(2f,-2f);
        Button button=go.AddComponent<Button>(); button.targetGraphic=image; button.onClick.AddListener(onClick);
        RectTransform rect=image.rectTransform; rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0f,1f); rect.sizeDelta=new Vector2(220f,70f); rect.anchoredPosition=new Vector2(130f,-164f);
        GameObject labelObject=new GameObject("Label"); labelObject.transform.SetParent(go.transform,false);
        Text label=labelObject.AddComponent<Text>(); label.text="SUCCÈS"; label.font=CinzelTypography.Bold; label.fontSize=24; label.fontStyle=FontStyle.Bold; label.alignment=TextAnchor.MiddleCenter; label.color=FruitGardenUITheme.Cream; label.raycastTarget=false;
        RectTransform lr=label.rectTransform; lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=lr.offsetMax=Vector2.zero;
    }
}
