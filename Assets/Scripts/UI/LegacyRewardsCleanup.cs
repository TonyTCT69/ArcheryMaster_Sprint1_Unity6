using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Nettoyage de compatibilité après la fusion Récompenses / Collection.
/// RewardManager reste un service interne pour calculer les conditions de
/// déblocage, mais aucun ancien écran Récompenses ne doit rester visible.
/// </summary>
[DefaultExecutionOrder(-4800)]
public sealed class LegacyRewardsCleanup : MonoBehaviour
{
    private static readonly string[] LegacyRootNames =
    {
        "RewardCanvas",
        "RewardsCanvas",
        "RewardMenuCanvas",
        "RewardsMenuCanvas",
        "RewardPanel",
        "RewardsPanel",
        "RewardMenu",
        "RewardsMenu"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        GameObject host = new GameObject("LegacyRewardsCleanup");
        host.AddComponent<LegacyRewardsCleanup>();
        DontDestroyOnLoad(host);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        Cleanup();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Cleanup();
    }

    private static void Cleanup()
    {
        for (int i = 0; i < LegacyRootNames.Length; i++)
        {
            GameObject legacy = GameObject.Find(LegacyRootNames[i]);
            if (legacy == null)
                continue;

            // Ne jamais supprimer le nouvel écran Collection.
            if (legacy.name == "CollectionCanvas")
                continue;

            Object.Destroy(legacy);
        }
    }
}
