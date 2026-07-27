using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class ArenaTextureImporter : AssetPostprocessor
{
    private const string EnvironmentPath = "Assets/Resources/Textures/Environment/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(EnvironmentPath) ||
            (!Path.GetFileName(assetPath).StartsWith("arena_") &&
             !assetPath.Contains("/Previews/arena_")))
            return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 153.6f;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.alphaIsTransparency = false;
    }

    [MenuItem("Archery Master/Arenas/Generate previews")]
    public static void GeneratePreviews()
    {
        string directory = EnvironmentPath + "Previews";
        Directory.CreateDirectory(directory);
        CreatePreview(EnvironmentPath + "forest_background.png", directory + "/arena_forest_preview.png");
        CreatePreview(EnvironmentPath + "arena_tropical.png", directory + "/arena_tropical_preview.png");
        CreatePreview(EnvironmentPath + "arena_colosseum.png", directory + "/arena_colosseum_preview.png");
        CreatePreview(EnvironmentPath + "arena_knightly.png", directory + "/arena_knightly_preview.png");
        CreatePreview(EnvironmentPath + "arena_halloween.png", directory + "/arena_halloween_preview.png");
        CreatePreview(EnvironmentPath + "arena_christmas.png", directory + "/arena_christmas_preview.png");
        AssetDatabase.Refresh();
    }

    private static void CreatePreview(string sourcePath, string destinationPath)
    {
        Texture2D source = new Texture2D(2, 2, TextureFormat.RGB24, false);
        source.LoadImage(File.ReadAllBytes(sourcePath));
        RenderTexture target = RenderTexture.GetTemporary(418, 235, 0, RenderTextureFormat.ARGB32);
        target.filterMode = FilterMode.Point;
        Graphics.Blit(source, target);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D preview = new Texture2D(418, 235, TextureFormat.RGB24, false);
        preview.ReadPixels(new Rect(0, 0, 418, 235), 0, 0);
        preview.Apply(false, false);
        File.WriteAllBytes(destinationPath, preview.EncodeToPNG());
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(target);
        Object.DestroyImmediate(source);
        Object.DestroyImmediate(preview);
    }
}
