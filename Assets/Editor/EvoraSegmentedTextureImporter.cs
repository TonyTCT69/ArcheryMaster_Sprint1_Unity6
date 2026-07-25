using UnityEditor;

/// <summary>Preserves the source pixel art settings for generated Evora parts.</summary>
public sealed class EvoraSegmentedTextureImporter : AssetPostprocessor
{
    private const string Folder =
        "Assets/Resources/Textures/Characters/Roster/Gameplay/EvoraSegmented/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder, System.StringComparison.Ordinal))
            return;

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.filterMode = UnityEngine.FilterMode.Point;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 512;
    }
}
