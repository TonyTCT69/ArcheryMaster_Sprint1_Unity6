using UnityEngine;
using UnityEngine.SceneManagement;

public static class ArcheryMasterBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Object.FindFirstObjectByType<FruitGardenUITheme>() == null)
            new GameObject("FruitGardenUITheme").AddComponent<FruitGardenUITheme>();

        if (Object.FindFirstObjectByType<AudioManager>() == null)
            new GameObject("AudioManager").AddComponent<AudioManager>();

        string scene = SceneManager.GetActiveScene().name;

        if (scene == "Menu" && Object.FindFirstObjectByType<MainMenuController>() == null)
            new GameObject("MainMenuController").AddComponent<MainMenuController>();

        if (scene == "Game" && Object.FindFirstObjectByType<GameController>() == null)
            new GameObject("GameController").AddComponent<GameController>();
    }
}
