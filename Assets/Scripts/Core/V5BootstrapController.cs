using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-10000)]
public sealed class V5BootstrapController : MonoBehaviour
{
    public static V5BootstrapController Instance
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

        GameObject root =
            new GameObject(
                "V5BootstrapController"
            );

        root.AddComponent<
            V5BootstrapController
        >();

        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;

        // Force la création des services indispensables.
        _ = UIManager.Instance;
        _ = GameManager.Instance;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded +=
            HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -=
            HandleSceneLoaded;
    }

    private void Start()
    {
        ApplySceneState(
            SceneManager.GetActiveScene()
        );
    }

    private void HandleSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        ApplySceneState(scene);
    }

    private static void ApplySceneState(
        Scene scene)
    {
        string sceneName =
            scene.name.ToLowerInvariant();

        bool gameScene =
            sceneName.Contains("game") &&
            !sceneName.Contains("menu");

        if (gameScene)
        {
            UIManager.Instance.ShowHUD();
        }
        else
        {
            UIManager.Instance.ShowMainMenu();
        }
    }
}
