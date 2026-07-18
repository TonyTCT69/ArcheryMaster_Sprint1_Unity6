using UnityEngine;

[DefaultExecutionOrder(-10050)]
public sealed class MobileRenderSharpness : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        // Force le rendu à pleine résolution.
        ScalableBufferManager.ResizeBuffers(
            1f,
            1f
        );

        // API Unity 6 actuelle :
        // 0 = textures à leur résolution maximale.
        QualitySettings.globalTextureMipmapLimit =
            0;

        QualitySettings.anisotropicFiltering =
            AnisotropicFiltering.Disable;
    }
}
