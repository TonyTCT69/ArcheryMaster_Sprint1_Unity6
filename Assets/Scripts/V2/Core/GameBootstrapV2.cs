using UnityEngine;

[DefaultExecutionOrder(-10000)]
public sealed class GameBootstrapV2 : MonoBehaviour
{
    private static GameBootstrapV2 instance;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateAutomatically()
    {
        if (instance != null)
            return;

        GameObject bootstrapObject =
            new GameObject("ArcheryMaster_V2_Bootstrap");

        instance =
            bootstrapObject.AddComponent<GameBootstrapV2>();

        DontDestroyOnLoad(bootstrapObject);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        GameServicesV2.Initialize();
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        instance = null;
        GameServicesV2.Shutdown();
    }
}
