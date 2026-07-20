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

}
