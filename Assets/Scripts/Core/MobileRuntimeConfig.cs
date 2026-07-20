using System.Collections;
using UnityEngine;

/// <summary>
/// Configuration mobile globale compatible avec les installations Unity
/// ne référençant pas directement le module Android JNI.
/// </summary>
public sealed class MobileRuntimeConfig : MonoBehaviour
{
    private static MobileRuntimeConfig instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureBeforeSceneLoad()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.runInBackground = false;
#endif
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.LandscapeLeft;

        ApplyFullscreen();

        if (instance != null)
            return;

        GameObject host = new GameObject("[Mobile Runtime Config]");
        instance = host.AddComponent<MobileRuntimeConfig>();
        DontDestroyOnLoad(host);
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
    }

    private IEnumerator Start()
    {
        yield return null;
        ApplyFullscreen();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            StartCoroutine(ReapplyFullscreen());
    }

    private void OnApplicationPause(bool paused)
    {
        if (!paused)
            StartCoroutine(ReapplyFullscreen());
    }

    private static IEnumerator ReapplyFullscreen()
    {
        yield return null;
        ApplyFullscreen();
    }

    private static void ApplyFullscreen()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        Screen.fullScreen = true;
#endif
    }
}
