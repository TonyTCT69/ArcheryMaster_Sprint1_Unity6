using UnityEngine;

[DefaultExecutionOrder(-4950)]
public sealed class PauseMenuController : MonoBehaviour
{
    public static PauseMenuController Instance
    {
        get;
        private set;
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject host =
            new GameObject(
                "PauseMenuController"
            );

        host.AddComponent<
            PauseMenuController
        >();

        DontDestroyOnLoad(
            host
        );
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(
                gameObject
            );

            return;
        }

        Instance = this;
        DontDestroyOnLoad(
            gameObject
        );
    }

    private void OnGUI()
    {
        // Compatibilité uniquement : aucun ancien menu n'est dessiné.
    }
}
