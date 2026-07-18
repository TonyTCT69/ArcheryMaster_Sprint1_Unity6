#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class MainMenuTextureImporterFix
{
    private const string TexturePath =
        "Assets/Resources/Textures/Menu/MainMenuBackground.png";

    [MenuItem("Archery Master/Optimize Main Menu Texture")]
    public static void Apply()
    {
        TextureImporter importer =
            AssetImporter.GetAtPath(TexturePath)
            as TextureImporter;

        if (importer == null)
        {
            Debug.LogError(
                "Texture introuvable : " +
                TexturePath
            );

            return;
        }

        importer.textureType =
            TextureImporterType.Default;

        importer.sRGBTexture =
            true;

        importer.alphaSource =
            TextureImporterAlphaSource.None;

        importer.mipmapEnabled =
            false;

        importer.npotScale =
            TextureImporterNPOTScale.None;

        importer.filterMode =
            FilterMode.Bilinear;

        importer.wrapMode =
            TextureWrapMode.Clamp;

        importer.textureCompression =
            TextureImporterCompression.Uncompressed;

        importer.maxTextureSize =
            4096;

        TextureImporterPlatformSettings android =
            importer.GetPlatformTextureSettings(
                "Android"
            );

        android.overridden =
            true;

        android.maxTextureSize =
            4096;

        android.format =
            TextureImporterFormat.RGB24;

        android.compressionQuality =
            100;

        importer.SetPlatformTextureSettings(
            android
        );

        importer.SaveAndReimport();

        Debug.Log(
            "Fond du menu optimisé pour Android : " +
            "4096 px, sans mipmaps, sans compression."
        );
    }
}
#endif
