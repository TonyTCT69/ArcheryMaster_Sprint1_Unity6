using UnityEngine;

[DefaultExecutionOrder(-9700)]
public sealed class V4GameplayCompatibility : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (FindFirstObjectByType<
                V4GameplayCompatibility
            >() != null)
        {
            return;
        }

        GameObject root =
            new GameObject(
                "V4GameplayCompatibility"
            );

        root.AddComponent<
            V4GameplayCompatibility
        >();

        DontDestroyOnLoad(
            root
        );
    }

    private void Update()
    {
        // Couche volontairement passive.
        // Elle ne doit jamais appeler HideAll(), ShowHUD()
        // ou ShowMainMenu(). La navigation est pilotée uniquement
        // par GameManager, GameController et MainMenuController.
    }
}
