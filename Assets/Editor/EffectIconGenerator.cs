using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Generates deterministic transparent pixel-art icons from the live effect catalogue.</summary>
public static class EffectIconGenerator
{
    public const int IconSize = 96;
    public const float PixelsPerUnit = 100f;
    public const string AssetFolder = "Assets/Resources/Textures/Armory/Effects/Icons";
    public const string ResourceFolder = "Textures/Armory/Effects/Icons/";
    private static readonly Color Clear = new Color(0, 0, 0, 0);
    private static readonly Color Ink = Hex("24162F");
    private static readonly Color Steel = Hex("D8E0E8");
    private static readonly Color SteelDark = Hex("657080");
    private static readonly Color Gold = Hex("FFD45A");
    private static readonly Color White = Hex("FFF9D9");

    [MenuItem("Tools/Archery Master/Generate Effect Icons")]
    public static void GenerateMissingIcons()
    {
        Directory.CreateDirectory(AssetFolder);
        var generated = new List<string>();
        var retained = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        IReadOnlyList<ProjectileEffectSelectionData> effects = ProjectileEffectSelection.Effects;
        foreach (ProjectileEffectSelectionData effect in effects)
        {
            if (effect == null || string.IsNullOrWhiteSpace(effect.effectId) || !ids.Add(effect.effectId))
            {
                Debug.LogWarning("Effect icon generator: invalid or duplicate effect id.");
                continue;
            }
            string fileName = FileNameFor(effect.effectId);
            string assetPath = AssetFolder + "/" + fileName;
            string resourcePath = ResourceFolder + Path.GetFileNameWithoutExtension(fileName);
            Texture2D current = string.IsNullOrWhiteSpace(effect.icon) ? null : Resources.Load<Texture2D>(effect.icon);
            bool dedicated = current != null && string.Equals(effect.icon, resourcePath, StringComparison.Ordinal);
            if (!dedicated || !File.Exists(assetPath))
            {
                Texture2D icon = DrawIcon(effect);
                File.WriteAllBytes(assetPath, icon.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(icon);
                generated.Add(effect.effectId);
            }
            else retained.Add(effect.effectId);
            effect.icon = resourcePath;
        }
        AssetDatabase.Refresh();
        foreach (ProjectileEffectSelectionData effect in effects)
            if (effect != null && !string.IsNullOrWhiteSpace(effect.effectId))
            {
                string path = AssetFolder + "/" + FileNameFor(effect.effectId);
                ConfigureImporter(path);
                Texture2D imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (imported != null) EditorUtility.SetDirty(imported);
            }
        AssetDatabase.SaveAssets();
        Debug.Log("Effect icon generator: detected " + effects.Count + ", generated [" +
            string.Join(", ", generated) + "], retained [" + string.Join(", ", retained) + "].");
    }

    public static string FileNameFor(string effectId)
    {
        string id = string.IsNullOrWhiteSpace(effectId) ? "effect_unknown" : effectId;
        foreach (char invalid in Path.GetInvalidFileNameChars()) id = id.Replace(invalid, '_');
        return id.ToLowerInvariant() + "_icon.png";
    }

    private static void ConfigureImporter(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.SaveAndReimport();
    }

    private static Texture2D DrawIcon(ProjectileEffectSelectionData effect)
    {
        var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
        var pixels = new Color[IconSize * IconSize];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Clear;
        texture.SetPixels(pixels);
        string id = effect.effectId.ToLowerInvariant();
        if (id.Contains("none")) DrawNone(texture);
        else if (id.Contains("hunt")) DrawHunt(texture);
        else if (id.Contains("ice")) DrawIce(texture);
        else if (id.Contains("fire")) DrawFire(texture);
        else if (id.Contains("lightning")) DrawLightning(texture);
        else if (id.Contains("royal")) DrawRoyal(texture);
        else if (id.Contains("dragon")) DrawDragon(texture);
        else if (id.Contains("phoenix")) DrawPhoenix(texture);
        else if (id.Contains("divine")) DrawDivine(texture);
        else DrawFallback(texture, effect);
        texture.Apply(false, false);
        return texture;
    }

    private static void DrawArrow(Texture2D t, Color head, Color shaft, int y = 48)
    {
        Line(t, 22, y, 66, y, 5, Ink); Line(t, 24, y, 66, y, 3, shaft);
        Triangle(t, 68, y, 54, y - 13, 54, y + 13, Ink);
        Triangle(t, 66, y, 57, y - 9, 57, y + 9, head);
        Line(t, 22, y, 14, y - 8, 4, Ink); Line(t, 22, y, 14, y + 8, 4, Ink);
        Line(t, 22, y, 16, y - 6, 2, shaft); Line(t, 22, y, 16, y + 6, 2, shaft);
    }
    private static void DrawNone(Texture2D t) { DrawArrow(t, Steel, SteelDark); Line(t, 31, 60, 61, 60, 3, SteelDark); }
    private static void DrawHunt(Texture2D t)
    {
        DrawArrow(t, Hex("B8D96A"), Hex("8B5A32")); Leaf(t, 32, 61, Hex("3DAA58"));
        Leaf(t, 43, 34, Hex("58C96B")); Line(t, 15, 43, 35, 38, 3, Hex("55B85B")); Dot(t, 12, 40, 2, Hex("A7E36C"));
    }
    private static void DrawIce(Texture2D t)
    {
        DrawArrow(t, Hex("BDF6FF"), Hex("57BFE6")); Crystal(t, 66, 67, 10, Hex("82E8FF"));
        Crystal(t, 42, 28, 8, Hex("C9FAFF")); Dot(t, 23, 67, 3, White); Dot(t, 79, 38, 2, Hex("7FDBFF"));
    }
    private static void DrawFire(Texture2D t)
    {
        Flame(t, 35, 48, 22, Hex("E93B22"), Hex("FFB52E")); Flame(t, 55, 51, 28, Hex("D92D20"), Hex("FFD34D"));
        DrawArrow(t, Hex("FFF0A0"), Hex("B84225")); Dot(t, 22, 72, 2, Hex("FF7A24")); Dot(t, 73, 27, 3, Hex("FFD34D"));
    }
    private static void DrawLightning(Texture2D t)
    {
        DrawArrow(t, White, Hex("39AFFF")); Bolt(t, 42, 74, Hex("FFE85B")); Bolt(t, 66, 64, Hex("61D5FF"));
        Dot(t, 25, 29, 3, Hex("FFF36B")); Dot(t, 77, 39, 2, White);
    }
    private static void DrawRoyal(Texture2D t)
    {
        DrawArrow(t, Gold, Hex("9C55D9")); Crown(t, 46, 68); Dot(t, 72, 68, 3, Gold);
        Dot(t, 29, 31, 2, Hex("D58BFF")); Line(t, 18, 40, 37, 33, 3, Hex("9C55D9"));
    }
    private static void DrawDragon(Texture2D t)
    {
        Wing(t, 45, 56, -1, Hex("8F2238")); Wing(t, 53, 56, 1, Hex("C34232"));
        DrawArrow(t, Hex("E7B45D"), Hex("8A2831")); Triangle(t, 73, 63, 85, 53, 73, 48, Hex("702035"));
        Dot(t, 77, 56, 2, Gold); Flame(t, 83, 43, 12, Hex("9F1F28"), Hex("FF7A2A"));
    }
    private static void DrawPhoenix(Texture2D t)
    {
        Wing(t, 45, 52, -1, Hex("F04A24")); Wing(t, 51, 52, 1, Hex("FF9A2E"));
        Flame(t, 48, 43, 31, Hex("D92D20"), Gold); DrawArrow(t, Gold, Hex("E85B27"));
        Dot(t, 19, 67, 3, Hex("FFBE3D")); Dot(t, 76, 72, 2, Hex("FF6A24"));
    }
    private static void DrawDivine(Texture2D t)
    {
        Wing(t, 43, 48, -1, White); Wing(t, 53, 48, 1, Gold); Ring(t, 49, 68, 17, 4, Gold);
        DrawArrow(t, White, Gold); Dot(t, 22, 70, 3, White); Dot(t, 75, 31, 3, Gold);
    }
    private static void DrawFallback(Texture2D t, ProjectileEffectSelectionData effect)
    {
        int hash = StableHash(effect.effectId ?? effect.displayName ?? "effect");
        Color accent = Color.HSVToRGB(Mathf.Abs(hash % 360) / 360f, .72f, .95f);
        DrawArrow(t, Color.Lerp(accent, White, .35f), accent); Ring(t, 48, 48, 30, 4, accent);
        for (int i = 0; i < 5; i++) Dot(t, 18 + Mathf.Abs((hash >> i) % 61), 18 + Mathf.Abs((hash >> (i + 5)) % 61), 2, accent);
    }

    private static void Leaf(Texture2D t, int x, int y, Color c)
    { Ellipse(t, x, y, 8, 4, Ink); Ellipse(t, x, y, 6, 3, c); Line(t, x - 5, y - 4, x + 4, y + 3, 2, Hex("D7ED82")); }
    private static void Crystal(Texture2D t, int x, int y, int r, Color c)
    { Diamond(t, x, y, r + 2, Ink); Diamond(t, x, y, r, c); Line(t, x, y - r + 2, x, y + r - 2, 2, White); }
    private static void Flame(Texture2D t, int x, int y, int h, Color outer, Color inner)
    {
        Triangle(t, x, y + h / 2, x - h / 3, y - h / 2, x + h / 3, y - h / 2, Ink);
        Triangle(t, x, y + h / 2 - 3, x - h / 3 + 3, y - h / 2 + 2, x + h / 3 - 3, y - h / 2 + 2, outer);
        Triangle(t, x + 2, y + h / 4, x - 3, y - h / 3, x + h / 5, y - h / 3, inner);
    }
    private static void Bolt(Texture2D t, int x, int y, Color c)
    {
        int[] xs = { x, x - 8, x - 2, x - 8, x + 9, x + 2, x + 8 };
        int[] ys = { y, y - 16, y - 16, y - 31, y - 21, y - 21, y };
        Polygon(t, xs, ys, Ink); for (int i = 0; i < xs.Length; i++) xs[i] += i < 3 ? 1 : -1; Polygon(t, xs, ys, c);
    }
    private static void Crown(Texture2D t, int x, int y)
    {
        int[] xs = { x - 14, x - 10, x - 4, x, x + 5, x + 11, x + 14 };
        int[] ys = { y - 10, y + 7, y, y + 10, y, y + 7, y - 10 };
        Polygon(t, xs, ys, Ink); Line(t, x - 11, y - 7, x + 11, y - 7, 6, Gold);
    }
    private static void Wing(Texture2D t, int x, int y, int direction, Color c)
    {
        int[] xs = { x, x + direction * 14, x + direction * 30, x + direction * 24, x + direction * 36, x + direction * 15 };
        int[] ys = { y - 8, y + 16, y + 24, y + 9, y + 4, y - 12 };
        Polygon(t, xs, ys, Ink);
        for (int i = 0; i < xs.Length; i++) xs[i] -= direction * 2;
        for (int i = 0; i < ys.Length; i++) ys[i] += ys[i] > y ? -3 : 2;
        Polygon(t, xs, ys, c);
    }
    private static void Dot(Texture2D t, int x, int y, int r, Color c) { Ellipse(t, x, y, r, r, c); }
    private static void Ring(Texture2D t, int cx, int cy, int radius, int width, Color c)
    {
        for (int y = cy - radius; y <= cy + radius; y++) for (int x = cx - radius; x <= cx + radius; x++)
        { float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); if (d <= radius && d >= radius - width) Set(t, x, y, c); }
    }
    private static void Diamond(Texture2D t, int cx, int cy, int r, Color c)
    { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (Mathf.Abs(x) + Mathf.Abs(y) <= r) Set(t, cx + x, cy + y, c); }
    private static void Ellipse(Texture2D t, int cx, int cy, int rx, int ry, Color c)
    {
        for (int y = -ry; y <= ry; y++) for (int x = -rx; x <= rx; x++)
            if (x * x * ry * ry + y * y * rx * rx <= rx * rx * ry * ry) Set(t, cx + x, cy + y, c);
    }
    private static void Line(Texture2D t, int x0, int y0, int x1, int y1, int width, Color c)
    {
        int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1, dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1, err = dx + dy;
        while (true)
        {
            Ellipse(t, x0, y0, width / 2, width / 2, c); if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err; if (e2 >= dy) { err += dy; x0 += sx; } if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }
    private static void Triangle(Texture2D t, int x1, int y1, int x2, int y2, int x3, int y3, Color c)
    { Polygon(t, new[] { x1, x2, x3 }, new[] { y1, y2, y3 }, c); }
    private static void Polygon(Texture2D t, int[] xs, int[] ys, Color c)
    {
        int minY = Mathf.Max(0, Mathf.Min(ys)), maxY = Mathf.Min(IconSize - 1, Mathf.Max(ys));
        for (int y = minY; y <= maxY; y++)
        {
            var nodes = new List<int>(); int j = xs.Length - 1;
            for (int i = 0; i < xs.Length; i++)
            { if ((ys[i] < y && ys[j] >= y) || (ys[j] < y && ys[i] >= y)) nodes.Add(xs[i] + (y - ys[i]) * (xs[j] - xs[i]) / (ys[j] - ys[i])); j = i; }
            nodes.Sort();
            for (int i = 0; i + 1 < nodes.Count; i += 2) for (int x = nodes[i]; x <= nodes[i + 1]; x++) Set(t, x, y, c);
        }
    }
    private static void Set(Texture2D t, int x, int y, Color c)
    { if (x >= 0 && y >= 0 && x < IconSize && y < IconSize) t.SetPixel(x, y, c); }
    private static Color Hex(string value) { Color c; ColorUtility.TryParseHtmlString("#" + value, out c); return c; }
    private static int StableHash(string value)
    {
        unchecked
        {
            int hash = 17;
            for (int i = 0; i < value.Length; i++) hash = hash * 31 + value[i];
            return hash;
        }
    }
}

/// <summary>Keeps generated icons correctly configured when PNGs are changed outside the menu tool.</summary>
public sealed class EffectIconTextureImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(EffectIconGenerator.AssetFolder + "/", StringComparison.Ordinal))
            return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = EffectIconGenerator.PixelsPerUnit;
    }
}
