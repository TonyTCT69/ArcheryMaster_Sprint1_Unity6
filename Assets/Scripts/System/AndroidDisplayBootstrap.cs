using UnityEngine;

public static class AndroidDisplayBootstrap
{
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ConfigureDisplay()
    {
        Application.targetFrameRate = 60;

        Screen.orientation =
            ScreenOrientation.LandscapeLeft;

        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = false;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;

#if UNITY_EDITOR
        // La résolution 1920 x 1080 reste une référence de conception.
        // Elle n'est pas imposée aux appareils Android.
        if (Screen.width < 1280 ||
            Screen.height < 720)
        {
            Screen.SetResolution(
                1920,
                1080,
                false
            );
        }
#endif
    }
}
