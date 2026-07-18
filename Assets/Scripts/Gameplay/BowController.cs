using UnityEngine;

// Compatibilité V5 après retour au gameplay V4.
// Le tir est entièrement géré par GameController V4.
// Cette classe reste seulement pour satisfaire les anciens appels UI.
[DefaultExecutionOrder(-4500)]
public sealed class BowController : MonoBehaviour
{
    public static BowController Instance
    {
        get;
        private set;
    }

    public bool CanShoot
    {
        get;
        private set;
    } = true;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "BowControllerCompatibility"
            );

        root.AddComponent<
            BowController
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

    public void SetCanShoot(
        bool value)
    {
        CanShoot = value;
    }

    public void SuppressInputUntilRelease()
    {
        // Le GameController V4 possède déjà son propre blocage d'entrée
        // avec blockGameplayInputUntil.
    }

    public void CancelCharge()
    {
        // Géré par GameController V4.
    }

    public void PrepareArrow()
    {
        // Géré par GameController V4.
    }

    public void RefreshEquippedCosmetics()
    {
        // Géré par GameController V4 au chargement des ressources.
    }
}
