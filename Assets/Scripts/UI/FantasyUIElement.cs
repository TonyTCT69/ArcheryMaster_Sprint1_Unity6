using UnityEngine;
using UnityEngine.UI;

/// <summary>Inspector-configurable semantic style for reusable UI prefabs.</summary>
[ExecuteAlways, DisallowMultipleComponent]
public sealed class FantasyUIElement : MonoBehaviour
{
    public enum Role
    {
        PrimaryButton, SecondaryButton, DangerButton, Tab,
        ItemCard, Popup, TitleBar, Currency, Progress
    }

    [SerializeField] private Role role;
    [SerializeField] private bool selected;
    [SerializeField] private bool locked;

    public Role ElementRole { get => role; set { role = value; Apply(); } }
    public bool Selected { get => selected; set { selected = value; Apply(); } }
    public bool Locked { get => locked; set { locked = value; Apply(); } }

    private void OnEnable() => Apply();
    private void OnValidate() => Apply();

    public void Apply()
    {
        Image image = GetComponent<Image>();
        Button button = GetComponent<Button>();
        if (image == null) return;

        image.sprite = role == Role.ItemCard || role == Role.Popup ||
            role == Role.TitleBar || role == Role.Currency
            ? FruitGardenUITheme.GetPanelSprite()
            : FruitGardenUITheme.GetButtonSprite();
        image.type = Image.Type.Sliced;
        image.color = BaseColor();

        if (button != null)
        {
            MainMenuButtonVisualStyle.Apply(button, image,
                GetComponentInChildren<Text>(true));
            button.interactable = !locked;
        }
    }

    private Color BaseColor()
    {
        if (locked) return FruitGardenUITheme.Muted;
        if (selected) return FruitGardenUITheme.LeafGreen;
        switch (role)
        {
            case Role.PrimaryButton: return FruitGardenUITheme.RipeGold;
            case Role.SecondaryButton: return FruitGardenUITheme.AvailableBlue;
            case Role.DangerButton: return FruitGardenUITheme.TomatoRed;
            case Role.Tab: return FruitGardenUITheme.Stone;
            case Role.ItemCard:
            case Role.Popup: return FruitGardenUITheme.Parchment;
            case Role.TitleBar: return FruitGardenUITheme.OrchardBrown;
            case Role.Currency: return FruitGardenUITheme.Cream;
            default: return Color.white;
        }
    }
}
