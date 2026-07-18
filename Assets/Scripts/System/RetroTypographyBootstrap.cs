using UnityEngine;

[DefaultExecutionOrder(-10000)]
public sealed class RetroTypographyBootstrap :
    MonoBehaviour
{
    private static RetroTypographyBootstrap instance;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null)
            return;

        GameObject root =
            new GameObject(
                "RetroTypographyBootstrap"
            );

        instance =
            root.AddComponent<
                RetroTypographyBootstrap
            >();

        DontDestroyOnLoad(root);
    }

    private void OnGUI()
    {
        RetroGUI.EnsureInitialized();

        Apply(
            GUI.skin.label,
            24
        );

        Apply(
            GUI.skin.button,
            24
        );

        Apply(
            GUI.skin.box,
            22
        );

        Apply(
            GUI.skin.toggle,
            22
        );

        Apply(
            GUI.skin.textField,
            22
        );

        Apply(
            GUI.skin.textArea,
            22
        );
    }

    private static void Apply(
        GUIStyle style,
        int fallbackSize)
    {
        if (style == null)
            return;

        GUIStyle retro =
            RetroGUI.CreateStyle(
                style.fontSize > 0
                    ? style.fontSize
                    : fallbackSize,
                style.alignment,
                style.normal.textColor
            );

        style.font =
            retro.font;

        style.fontSize =
            retro.fontSize;

        style.fontStyle =
            FontStyle.Bold;

        style.normal.textColor =
            retro.normal.textColor;
    }
}
