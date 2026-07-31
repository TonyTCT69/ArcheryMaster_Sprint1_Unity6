#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public sealed class ArrowVisualCalibrationWindow : EditorWindow
{
    private const string AssetPath = "Assets/Resources/Configuration/ArrowVisualSettings.asset";
    private ArrowVisualSettings settings;
    private List<EquipmentSkinDefinition> definitions;
    private int selected;
    private Vector2 scroll;

    [MenuItem("Tools/Archery Master/Arrow Visual Calibration")]
    public static void Open() { GetWindow<ArrowVisualCalibrationWindow>("Arrow Calibration"); }

    private void OnEnable() { Reload(); }

    private void Reload()
    {
        settings = ArrowVisualCalibrationEditor.GetOrCreateSettings();
        definitions = EquipmentCustomization.GetSortedSkins(CollectionCategory.Arrow);
        selected = Mathf.Clamp(selected, 0, Mathf.Max(0, definitions.Count - 1));
    }

    private void OnGUI()
    {
        if (settings == null || definitions == null) Reload();
        if (definitions.Count == 0) { EditorGUILayout.HelpBox("Aucune flèche enregistrée.", MessageType.Warning); return; }
        string[] labels = definitions.ConvertAll(d => d.DisplayName + " (" + d.Id + ")").ToArray();
        int next = EditorGUILayout.Popup("Flèche sélectionnée", selected, labels);
        if (next != selected) { selected = next; Preview(); }
        EquipmentSkinDefinition definition = definitions[selected];
        ArrowVisualCalibration entry = settings.Find(definition.Id);
        Sprite sprite = ArrowVisualCalibrationEditor.ResolveGameplaySprite(definition);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.LabelField("Identifiant stable", definition.Id);
        EditorGUILayout.ObjectField("Sprite utilisé", sprite, typeof(Sprite), false);
        if (entry == null)
        {
            EditorGUILayout.HelpBox("Mesure absente. Analysez cette flèche ou toute la collection.", MessageType.Error);
            if (GUILayout.Button("Analyser cette flèche")) { ArrowVisualCalibrationEditor.Analyze(definition, settings, false); SaveAndPreview(); }
        }
        else
        {
            EditorGUILayout.LabelField("Largeur visible mesurée", entry.visibleWidth.ToString("0.####") + " unités");
            EditorGUILayout.LabelField("Hauteur visible mesurée", entry.visibleHeight.ToString("0.####") + " unités");
            EditorGUILayout.LabelField("Facteur actuel", entry.visualScaleMultiplier.ToString("0.#####"));
            EditorGUILayout.LabelField("Taille finale en jeu", (settings.defaultArrowVisualScale * entry.visualScaleMultiplier).ToString("0.#####"));
            EditorGUI.BeginChangeCheck();
            entry.visualScaleMultiplier = EditorGUILayout.Slider("Réglage précis", entry.visualScaleMultiplier, 0.02f, 5f);
            entry.visualPositionOffset = EditorGUILayout.Vector2Field("Décalage visuel", entry.visualPositionOffset);
            if (EditorGUI.EndChangeCheck()) SaveAndPreview();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Réduire fortement")) Adjust(0.8f);
            if (GUILayout.Button("Réduire légèrement")) Adjust(0.95f);
            if (GUILayout.Button("Augmenter légèrement")) Adjust(1.05f);
            if (GUILayout.Button("Augmenter fortement")) Adjust(1.2f);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Réinitialiser")) { ArrowVisualCalibrationEditor.Analyze(definition, settings, false); SaveAndPreview(); }
            if (GUILayout.Button("Copier la taille de référence")) { entry.visualScaleMultiplier = settings.referenceVisibleLength / Mathf.Max(entry.visibleWidth, 0.0001f); SaveAndPreview(); }
            if (GUILayout.Button("Valider cette flèche")) { entry.visuallyValidated = true; if (definition.Id == EquipmentCustomization.ArrowBaseSkinId) { settings.referenceVisibleLength = entry.visibleWidth * entry.visualScaleMultiplier; settings.referenceVisibleHeight = entry.visibleHeight * entry.visualScaleMultiplier; } SaveAndPreview(); }
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.Space();
        if (GUILayout.Button("Analyser et normaliser toutes les flèches")) { ArrowVisualCalibrationEditor.AnalyzeAll(); Reload(); Preview(); }
        if (!EditorApplication.isPlaying)
            EditorGUILayout.HelpBox("Ouvrez la scène Game et passez en mode Play pour prévisualiser sur l’arc.", MessageType.Info);
        EditorGUILayout.EndScrollView();
    }

    private void Adjust(float factor) { ArrowVisualCalibration e = settings.Find(definitions[selected].Id); if (e != null) { e.visualScaleMultiplier *= factor; SaveAndPreview(); } }
    private void SaveAndPreview() { EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); Preview(); Repaint(); }
    private void Preview()
    {
        if (!EditorApplication.isPlaying || definitions == null || definitions.Count == 0) return;
        GameObject visual = GameObject.Find("LoadedArrowVisual");
        if (visual == null) return;
        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        Sprite sprite = ArrowVisualCalibrationEditor.ResolveGameplaySprite(definitions[selected]);
        if (renderer != null && sprite != null) renderer.sprite = sprite;
        ArrowVisualSettings.ApplyArrowVisualSize(visual.transform, definitions[selected].Id);
        SceneView.RepaintAll();
    }
}

public static class ArrowVisualCalibrationEditor
{
    private const string AssetPath = "Assets/Resources/Configuration/ArrowVisualSettings.asset";
    internal static bool IsAnalyzing { get; private set; }

    public static ArrowVisualSettings GetOrCreateSettings()
    {
        ArrowVisualSettings result = AssetDatabase.LoadAssetAtPath<ArrowVisualSettings>(AssetPath);
        if (result != null) return result;
        Directory.CreateDirectory("Assets/Resources/Configuration");
        result = ScriptableObject.CreateInstance<ArrowVisualSettings>();
        AssetDatabase.CreateAsset(result, AssetPath);
        AssetDatabase.SaveAssets();
        return result;
    }

    public static Sprite ResolveGameplaySprite(EquipmentSkinDefinition definition)
    {
        if (definition == null) return null;
        string path = definition.GameplayResourcePath;
        if (string.IsNullOrWhiteSpace(path)) path = "Textures/Equipment/Arrows/" + definition.Id;
        Sprite sprite = Resources.Load<Sprite>(path.Replace("Textures/", "Textures/"));
        if (sprite != null) return sprite;
        int legacy = definition.LegacyId;
        int index = legacy >= 4 ? legacy + 1 : legacy;
        return legacy >= 0 ? Resources.Load<Sprite>("Textures/Gameplay/Arrows/arrow_" + index) : null;
    }

    [MenuItem("Tools/Archery Master/Analyze And Normalize All Arrows")]
    public static void AnalyzeAll()
    {
        if (IsAnalyzing) return;
        IsAnalyzing = true;
        try
        {
        ArrowVisualSettings settings = GetOrCreateSettings();
        List<EquipmentSkinDefinition> definitions = EquipmentCustomization.GetSortedSkins(CollectionCategory.Arrow);
        EquipmentSkinDefinition reference = definitions.Find(d => d.Id == EquipmentCustomization.ArrowBaseSkinId);
        if (reference != null) Analyze(reference, settings, true);
        ArrowVisualCalibration referenceEntry = settings.Find(EquipmentCustomization.ArrowBaseSkinId);
        if (referenceEntry != null)
        {
            settings.referenceVisibleLength = referenceEntry.visibleWidth;
            settings.referenceVisibleHeight = referenceEntry.visibleHeight;
        }
        foreach (EquipmentSkinDefinition definition in definitions)
            Analyze(definition, settings, definition == reference);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log("Arrow calibration: " + definitions.Count + " définitions analysées. Validation visuelle en Play recommandée.");
        }
        finally { IsAnalyzing = false; }
    }

    public static void EnsureNewDefinitions()
    {
        if (IsAnalyzing) return;
        ArrowVisualSettings settings = GetOrCreateSettings();
        List<EquipmentSkinDefinition> definitions = EquipmentCustomization.GetSortedSkins(CollectionCategory.Arrow);
        bool changed = false;
        foreach (EquipmentSkinDefinition definition in definitions)
        {
            if (ResolveGameplaySprite(definition) == null)
            {
                Debug.LogWarning("Arrow calibration: définition sans sprite : " + definition.Id);
                continue;
            }
            ArrowVisualCalibration entry = settings.Find(definition.Id);
            if (entry == null || !ArrowVisualSettings.IsValidMultiplier(entry.visualScaleMultiplier))
            {
                Analyze(definition, settings, definition.Id == EquipmentCustomization.ArrowBaseSkinId);
                changed = true;
                Debug.LogWarning("Arrow calibration: facteur initial créé pour " + definition.Id + ". Validation visuelle en Play recommandée.");
            }
            else if (entry.visibleWidth <= 0f || entry.visibleHeight <= 0f)
                Debug.LogWarning("Arrow calibration: mesure visuelle invalide pour " + definition.Id);
            else
            {
                float normalizedLength = entry.visibleWidth * entry.visualScaleMultiplier;
                if (settings.referenceVisibleLength > 0f && Mathf.Abs(normalizedLength / settings.referenceVisibleLength - 1f) > 0.25f)
                    Debug.LogWarning("Arrow calibration: taille fortement écartée de la référence pour " + definition.Id);
            }
        }
        if (changed) { EditorUtility.SetDirty(settings); AssetDatabase.SaveAssets(); }
    }

    public static void Analyze(EquipmentSkinDefinition definition, ArrowVisualSettings settings, bool isReference)
    {
        Sprite sprite = ResolveGameplaySprite(definition);
        if (sprite == null) { Debug.LogWarning("Arrow calibration: sprite absent pour " + definition.Id); return; }
        VisiblePixelBounds bounds = Measure(sprite, settings.alphaThreshold);
        ArrowVisualCalibration entry = settings.Find(definition.Id);
        if (entry == null) { entry = new ArrowVisualCalibration { arrowId = definition.Id }; settings.arrows.Add(entry); }
        entry.gameplayResourcePath = AssetDatabase.GetAssetPath(sprite);
        entry.firstVisibleX = bounds.minX; entry.lastVisibleX = bounds.maxX;
        entry.firstVisibleY = bounds.minY; entry.lastVisibleY = bounds.maxY;
        const float RuntimePixelsPerUnit = 100f;
        entry.visibleWidth = bounds.width / RuntimePixelsPerUnit;
        entry.visibleHeight = bounds.height / RuntimePixelsPerUnit;
        float lengthFactor = isReference ? 1f : settings.referenceVisibleLength / Mathf.Max(entry.visibleWidth, 0.0001f);
        float heightLimit = isReference ? 1f : settings.referenceVisibleHeight * 1.5f / Mathf.Max(entry.visibleHeight, 0.0001f);
        entry.visualScaleMultiplier = Mathf.Min(lengthFactor, heightLimit);
        ArrowVisualCalibration reference = settings.Find(EquipmentCustomization.ArrowBaseSkinId);
        if (reference != null && definition.Id != EquipmentCustomization.ArrowBaseSkinId)
        {
            Sprite referenceSprite = ResolveGameplaySprite(EquipmentCustomization.GetSkin(CollectionCategory.Arrow, EquipmentCustomization.ArrowBaseSkinId));
            if (referenceSprite != null)
            {
                float referenceTip = (reference.lastVisibleX - referenceSprite.texture.width * 0.5f) / RuntimePixelsPerUnit;
                float currentTip = (entry.lastVisibleX - sprite.texture.width * 0.5f) / RuntimePixelsPerUnit;
                entry.visualPositionOffset.x = settings.defaultArrowVisualScale * (referenceTip - entry.visualScaleMultiplier * currentTip);
            }
        }
        else entry.visualPositionOffset.x = 0f;
        entry.visuallyValidated = false;
        EditorUtility.SetDirty(settings);
    }

    private static VisiblePixelBounds Measure(Sprite sprite, float alphaThreshold)
    {
        string assetPath = AssetDatabase.GetAssetPath(sprite.texture);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        bool originalReadable = importer != null && importer.isReadable;
        if (importer != null && !originalReadable) { importer.isReadable = true; importer.SaveAndReimport(); sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath); }
        try
        {
            Rect rect = sprite.textureRect;
            Color32[] pixels = sprite.texture.GetPixels32();
            int texWidth = sprite.texture.width, minX = (int)rect.width, minY = (int)rect.height, maxX = -1, maxY = -1;
            byte threshold = (byte)Mathf.RoundToInt(alphaThreshold * 255f);
            for (int y = 0; y < (int)rect.height; y++) for (int x = 0; x < (int)rect.width; x++)
            {
                int px = (int)rect.x + x, py = (int)rect.y + y;
                if (pixels[py * texWidth + px].a <= threshold) continue;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            if (maxX < minX) return new VisiblePixelBounds(0, (int)rect.width - 1, 0, (int)rect.height - 1);
            return new VisiblePixelBounds(minX, maxX, minY, maxY);
        }
        finally { if (importer != null && !originalReadable) { importer.isReadable = false; importer.SaveAndReimport(); } }
    }

    private readonly struct VisiblePixelBounds
    {
        public readonly int minX, maxX, minY, maxY, width, height;
        public VisiblePixelBounds(int x0, int x1, int y0, int y1) { minX=x0; maxX=x1; minY=y0; maxY=y1; width=x1-x0+1; height=y1-y0+1; }
    }
}

public sealed class ArrowVisualAssetPostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (ArrowVisualCalibrationEditor.IsAnalyzing) return;
        foreach (string path in imported)
            if (path.IndexOf("/Arrows/", StringComparison.OrdinalIgnoreCase) >= 0 && path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            { EditorApplication.delayCall += ArrowVisualCalibrationEditor.EnsureNewDefinitions; break; }
    }
}

[InitializeOnLoad]
public static class ArrowVisualDefinitionValidator
{
    static ArrowVisualDefinitionValidator()
    {
        EditorApplication.delayCall += ArrowVisualCalibrationEditor.EnsureNewDefinitions;
    }
}
#endif
