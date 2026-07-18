using UnityEngine;

// Le menu de palier a été supprimé de la boucle de jeu.
// Cette classe reste présente uniquement pour éviter de casser
// d'anciennes références dans le projet.
[DefaultExecutionOrder(-4850)]
public sealed class CheckpointController : MonoBehaviour
{
    public static CheckpointController Instance
    {
        get;
        private set;
    }

    public bool IsOpen => false;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "CheckpointController"
            );

        root.AddComponent<
            CheckpointController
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
    }

    // Compatibilité : l'appel ne fait plus apparaître de fenêtre.
    public void Open()
    {
        if (BowController.Instance != null)
            BowController.Instance.SuppressInputUntilRelease();
    }

    public void Close()
    {
        if (BowController.Instance != null)
            BowController.Instance.SuppressInputUntilRelease();
    }

    public bool TryRestoreHeart()
    {
        return false;
    }
}
