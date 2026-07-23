#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class FantasyUIPrefabBuilder
{
    private const string Folder = "Assets/Prefabs/UI";

    [MenuItem("Archery Master/UI/Rebuild Fantasy Prefab Library")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        CreateButton("UIButtonPrimary", FantasyUIElement.Role.PrimaryButton, "CONFIRMER");
        CreateButton("UIButtonSecondary", FantasyUIElement.Role.SecondaryButton, "RETOUR");
        CreateButton("UIButtonDanger", FantasyUIElement.Role.DangerButton, "QUITTER");
        CreateButton("UITabButton", FantasyUIElement.Role.Tab, "ONGLET");
        CreatePanel("UIItemCard", FantasyUIElement.Role.ItemCard, new Vector2(300, 360), "Objet");
        CreatePanel("UIPopup", FantasyUIElement.Role.Popup, new Vector2(720, 420), "Titre");
        CreatePanel("UITitleBar", FantasyUIElement.Role.TitleBar, new Vector2(900, 92), "TITRE");
        CreatePanel("UICurrencyDisplay", FantasyUIElement.Role.Currency, new Vector2(240, 72), "0 PIÈCE");
        CreateProgress();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Fantasy UI prefab library rebuilt.");
    }

    private static GameObject Root(string name, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ((RectTransform)go.transform).sizeDelta = size;
        return go;
    }

    private static void CreateButton(string name, FantasyUIElement.Role role, string caption)
    {
        GameObject root = Root(name, new Vector2(320, 84));
        root.AddComponent<Button>();
        AddLabel(root.transform, "Label", caption, 28, Color.white);
        ConfigureAndSave(root, role);
    }

    private static void CreatePanel(string name, FantasyUIElement.Role role, Vector2 size, string caption)
    {
        GameObject root = Root(name, size);
        AddLabel(root.transform, role == FantasyUIElement.Role.Popup ? "Title" : "Label",
            caption, role == FantasyUIElement.Role.TitleBar ? 34 : 26,
            role == FantasyUIElement.Role.TitleBar ? FruitGardenUITheme.RipeGold : FruitGardenUITheme.Ink);
        if (role == FantasyUIElement.Role.Popup)
        {
            AddLabel(root.transform, "Content", "Contenu configurable", 22, FruitGardenUITheme.Ink);
            GameObject actions = new GameObject("ActionArea", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            actions.transform.SetParent(root.transform, false);
        }
        ConfigureAndSave(root, role);
    }

    private static void CreateProgress()
    {
        GameObject root = Root("UIProgressBar", new Vector2(480, 42));
        GameObject fill = Root("Fill", new Vector2(360, 30));
        fill.transform.SetParent(root.transform, false);
        Image image = fill.GetComponent<Image>();
        image.color = FruitGardenUITheme.LeafGreen;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        AddLabel(root.transform, "Value", "0 / 100", 20, FruitGardenUITheme.Ink);
        ConfigureAndSave(root, FantasyUIElement.Role.Progress);
    }

    private static void AddLabel(Transform parent, string name, string value, int size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(16, 8); rect.offsetMax = new Vector2(-16, -8);
        Text text = go.GetComponent<Text>();
        text.text = value; text.fontSize = size; text.color = color;
        text.alignment = TextAnchor.MiddleCenter; text.font = CinzelTypography.SemiBold;
        text.resizeTextForBestFit = true; text.resizeTextMinSize = 16; text.resizeTextMaxSize = size;
    }

    private static void ConfigureAndSave(GameObject root, FantasyUIElement.Role role)
    {
        FantasyUIElement element = root.AddComponent<FantasyUIElement>();
        element.ElementRole = role;
        PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + root.name + ".prefab");
        Object.DestroyImmediate(root);
    }
}
#endif
