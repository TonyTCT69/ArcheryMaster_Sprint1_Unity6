#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class HuntVfxNewAssetGenerator
{
    private const string Root = "Assets/Resources/VFX/Effects/Hunt/New";

    [InitializeOnLoadMethod]
    private static void GenerateOnceAfterImport()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(
                Root + "/HuntTrail_New.prefab") == null)
            EditorApplication.delayCall += Generate;
    }

    [MenuItem("Archery Master/VFX/Generate New Hunt Effect")]
    public static void Generate()
    {
        EnsureFolders();
        Material ribbon = CreateMaterial("HuntRibbon_New.mat", CreateRibbon());
        Material leaves = CreateMaterial("HuntLeaves_New.mat", CreateLeaves());
        Material pollen = CreateMaterial("HuntPollen_New.mat", CreatePollen());
        Sprite vine = CreateVineSprite();
        CreateTrailPrefab(ribbon, leaves, pollen);
        CreateImpactPrefab(vine);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated independent HuntTrail_New and HuntImpact_New assets.");
    }

    private static void EnsureFolders()
    {
        string current = "Assets";
        string[] parts = { "Resources", "VFX", "Effects", "Hunt", "New" };
        for (int i = 0; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static Texture2D CreateRibbon()
    {
        Texture2D texture = NewTexture("HuntRibbon_New", 64, 16, true);
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            float edge = 1f - Mathf.Abs((y + .5f) / 8f - 1f);
            float dapple = .80f + Mathf.PerlinNoise(x * .11f, y * .27f) * .20f;
            Color color = Color.Lerp(new Color(.10f,.29f,.07f),
                new Color(.45f,.70f,.22f), x / 63f);
            color.a = Mathf.SmoothStep(0f, 1f, edge) * dapple * .72f;
            texture.SetPixel(x, y, color);
        }
        return SaveTexture(texture);
    }

    private static Texture2D CreateLeaves()
    {
        Texture2D texture = NewTexture("HuntLeaves_New", 96, 32, false);
        Color[] colors = {
            new Color(.12f,.34f,.08f,1f), new Color(.28f,.58f,.13f,1f),
            new Color(.55f,.68f,.18f,1f) };
        for (int frame = 0; frame < 3; frame++)
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            float px = ((x + .5f) / 16f - 1f) * (frame == 1 ? 1.15f : .95f);
            float py = (y + .5f) / 16f - 1f;
            float curve = py - (frame - 1) * .10f * px;
            float body = 1f - (px * px * 1.8f + curve * curve * .72f);
            float tip = Mathf.Clamp01((1f - Mathf.Abs(py)) * 5f);
            float alpha = Mathf.Clamp01(body * 5f) * tip;
            Color c = colors[frame]; c.a = alpha;
            texture.SetPixel(frame * 32 + x, y, c);
        }
        return SaveTexture(texture);
    }

    private static Texture2D CreatePollen()
    {
        Texture2D texture = NewTexture("HuntPollen_New", 32, 32, false);
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            Vector2 p = new Vector2((x + .5f) / 16f - 1f, (y + .5f) / 16f - 1f);
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - p.magnitude), 2.4f);
            texture.SetPixel(x, y, new Color(1f,.78f,.22f,alpha));
        }
        return SaveTexture(texture);
    }

    private static Sprite CreateVineSprite()
    {
        string path = Root + "/HuntVine_New.asset";
        AssetDatabase.DeleteAsset(path);
        Texture2D texture = NewTexture("HuntVine_New", 96, 32, false);
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 96; x++)
        {
            float center = 16f + Mathf.Sin(x * .11f) * 7f;
            float stem = Mathf.Clamp01(1f - Mathf.Abs(y - center) / 2.2f);
            float leafA = Blob(x, y, 35f, center + 6f, 7f, 4f);
            float leafB = Blob(x, y, 69f, center - 6f, 6f, 3.5f);
            float alpha = Mathf.Max(stem, Mathf.Max(leafA, leafB));
            Color color = Color.Lerp(new Color(.10f,.28f,.07f),
                new Color(.40f,.62f,.16f), x / 95f); color.a = alpha;
            texture.SetPixel(x, y, color);
        }
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        Sprite sprite = Sprite.Create(texture, new Rect(0,0,96,32),
            new Vector2(0f,.5f), 96f, 0, SpriteMeshType.FullRect);
        sprite.name = "HuntVine_New_Sprite";
        AssetDatabase.AddObjectToAsset(sprite, texture);
        return sprite;
    }

    private static float Blob(float x, float y, float cx, float cy, float rx, float ry)
    {
        float dx = (x-cx)/rx, dy = (y-cy)/ry;
        return Mathf.Clamp01((1f - dx*dx - dy*dy) * 4f);
    }

    private static Texture2D NewTexture(string name, int width, int height, bool repeat)
    {
        Texture2D t = new Texture2D(width, height, TextureFormat.RGBA32, false);
        t.name = name; t.filterMode = FilterMode.Bilinear;
        t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        return t;
    }

    private static Texture2D SaveTexture(Texture2D texture)
    {
        texture.Apply();
        string path = Root + "/" + texture.name + ".asset";
        AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Material CreateMaterial(string file, Texture texture)
    {
        string path = Root + "/" + file; AssetDatabase.DeleteAsset(path);
        Material material = new Material(Shader.Find("Sprites/Default"));
        material.name = System.IO.Path.GetFileNameWithoutExtension(file);
        material.mainTexture = texture; AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void CreateTrailPrefab(Material ribbonMat, Material leafMat, Material pollenMat)
    {
        GameObject root = new GameObject("HuntTrail_New");
        TrailRenderer ribbon = root.AddComponent<TrailRenderer>();
        ribbon.sharedMaterial = ribbonMat; ribbon.time = .36f;
        ribbon.minVertexDistance = .035f; ribbon.widthMultiplier = .104f;
        ribbon.widthCurve = new AnimationCurve(new Keyframe(0,.08f),
            new Keyframe(.18f,1f), new Keyframe(.72f,.68f), new Keyframe(1,0));
        ribbon.colorGradient = GreenGradient(); ribbon.textureMode = LineTextureMode.Tile;
        ribbon.alignment = LineAlignment.View; ribbon.numCornerVertices = 2;
        ribbon.numCapVertices = 2; ribbon.sortingOrder = 7; ribbon.emitting = false;

        ParticleSystem leaves = CreateFlightSystem(root.transform, "LeafParticleSystem",
            leafMat, HuntTrailNew.MaxVisibleLeaves, .34f, .055f, 4.2f);
        ParticleSystem.TextureSheetAnimationModule sheet = leaves.textureSheetAnimation;
        sheet.enabled = true; sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = 3; sheet.numTilesY = 1;
        sheet.animation = ParticleSystemAnimationType.SingleRow;
        sheet.rowMode = ParticleSystemAnimationRowMode.Random;
        ParticleSystem.RotationOverLifetimeModule rotation = leaves.rotationOverLifetime;
        rotation.enabled = true; rotation.z = new ParticleSystem.MinMaxCurve(-2.2f, 2.2f);

        ParticleSystem pollen = CreateFlightSystem(root.transform, "PollenParticleSystem",
            pollenMat, HuntTrailNew.MaxVisiblePollen, .27f, .018f, 2.2f);
        ParticleSystem.MainModule pollenMain = pollen.main;
        pollenMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f,.70f,.16f,.55f), new Color(1f,.90f,.42f,.82f));

        HuntTrailNew controller = root.AddComponent<HuntTrailNew>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("greenTrail").objectReferenceValue = ribbon;
        so.FindProperty("leaves").objectReferenceValue = leaves;
        so.FindProperty("pollen").objectReferenceValue = pollen;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/HuntTrail_New.prefab");
        Object.DestroyImmediate(root);
    }

    private static ParticleSystem CreateFlightSystem(Transform parent, string name,
        Material material, int max, float lifetime, float size, float perMeter)
    {
        GameObject go = new GameObject(name); go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(-.08f,0,.02f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main; main.loop = true;
        main.playOnAwake = false; main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime*.82f,lifetime*1.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(size*.72f,size*1.22f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.025f,.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(.12f,.32f,.07f,.86f), new Color(.55f,.67f,.18f,.78f));
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0; emission.rateOverDistance = perMeter;
        ParticleSystem.ShapeModule shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 16f; shape.radius = .035f; shape.rotation = new Vector3(0,-90,0);
        ParticleSystem.NoiseModule noise = ps.noise; noise.enabled = true;
        noise.quality = ParticleSystemNoiseQuality.Low; noise.strength = .08f;
        noise.frequency = 1.1f; noise.scrollSpeed = .35f;
        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true; color.color = FadeGradient();
        ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
        sizeOverLife.enabled = true; sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0,.25f),new Keyframe(.18f,1f),new Keyframe(1,.12f)));
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material; renderer.sortingOrder = 8;
        renderer.renderMode = ParticleSystemRenderMode.Billboard; renderer.maxParticleSize = .04f;
        return ps;
    }

    private static void CreateImpactPrefab(Sprite sprite)
    {
        GameObject root = new GameObject("HuntImpact_New");
        Transform[] vines = new Transform[4]; SpriteRenderer[] renderers = new SpriteRenderer[4];
        float[] angles = { 12f, 104f, 194f, 282f };
        float[] scales = { .58f, .48f, .53f, .44f };
        for (int i = 0; i < vines.Length; i++)
        {
            GameObject vine = new GameObject("Vine_" + (i + 1));
            vine.transform.SetParent(root.transform, false);
            vine.transform.localRotation = Quaternion.Euler(0,0,angles[i]);
            vine.transform.localScale = new Vector3(scales[i], scales[i], 1f);
            SpriteRenderer sr = vine.AddComponent<SpriteRenderer>(); sr.sprite = sprite;
            sr.color = i % 2 == 0 ? new Color(.20f,.48f,.10f,1f) : new Color(.43f,.61f,.15f,1f);
            sr.sortingOrder = 42; vines[i] = vine.transform; renderers[i] = sr;
        }
        HuntImpactNew controller = root.AddComponent<HuntImpactNew>();
        SerializedObject so = new SerializedObject(controller);
        SetArray(so.FindProperty("vines"), vines); SetArray(so.FindProperty("renderers"), renderers);
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/HuntImpact_New.prefab");
        Object.DestroyImmediate(root);
    }

    private static void SetArray(SerializedProperty property, Object[] values)
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static Gradient GreenGradient()
    {
        Gradient g = new Gradient(); g.SetKeys(new[] {
            new GradientColorKey(new Color(.46f,.70f,.22f),0),
            new GradientColorKey(new Color(.22f,.50f,.12f),.56f),
            new GradientColorKey(new Color(.08f,.27f,.06f),1) }, new[] {
            new GradientAlphaKey(0,0), new GradientAlphaKey(.50f,.28f),
            new GradientAlphaKey(.72f,.82f), new GradientAlphaKey(.62f,1) }); return g;
    }

    private static Gradient FadeGradient()
    {
        Gradient g = new Gradient(); g.SetKeys(new[] {
            new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
            new[] { new GradientAlphaKey(0,0), new GradientAlphaKey(1,.12f),
                new GradientAlphaKey(.62f,.62f), new GradientAlphaKey(0,1) }); return g;
    }
}
#endif
