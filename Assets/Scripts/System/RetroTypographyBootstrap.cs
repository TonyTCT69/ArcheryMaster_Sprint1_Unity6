using UnityEngine;
using UnityEngine.UI;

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

    private void OnEnable()
    {
        Canvas.willRenderCanvases += ApplyCinzelToRuntimeText;
    }

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= ApplyCinzelToRuntimeText;
    }

    private static void ApplyCinzelToRuntimeText()
    {
        Text[] texts = Object.FindObjectsByType<Text>(
            FindObjectsInactive.Include
        );
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || !text.gameObject.scene.IsValid())
                continue;

            Font cinzel = CinzelTypography.For(text);
            if (cinzel != null && text.font != cinzel)
                text.font = cinzel;

            if (text.fontStyle != FontStyle.Normal)
                text.fontStyle = FontStyle.Normal;
        }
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

        style.font = CinzelTypography.SemiBold;

        style.fontSize =
            retro.fontSize;

        style.fontStyle = FontStyle.Normal;

        style.normal.textColor =
            retro.normal.textColor;
    }
}
