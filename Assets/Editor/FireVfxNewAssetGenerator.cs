#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class FireVfxNewAssetGenerator
{
    private const string Root = "Assets/Resources/VFX/Effects/Fire/New";

    [MenuItem("Archery Master/VFX/Generate New Fire Effect")]
    public static void Generate()
    {
        EnsureFolders();
        Texture2D ribbonTexture = CreateRibbonTexture();
        Texture2D particleTexture = CreateParticleTexture();
        Material ribbonMaterial = CreateMaterial("FireRibbon_New.mat", ribbonTexture);
        Material particleMaterial = CreateMaterial("FireParticles_New.mat", particleTexture);
        CreateTrailPrefab(ribbonMaterial, particleMaterial);
        CreateImpactPrefab(particleMaterial);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated independent FireTrail_New and FireImpact_New assets.");
    }

    private static void EnsureFolders()
    {
        string current = "Assets";
        string[] parts = { "Resources", "VFX", "Effects", "Fire", "New" };
        for (int i = 0; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static Texture2D CreateRibbonTexture()
    {
        Texture2D texture = new Texture2D(64, 16, TextureFormat.RGBA32, false);
        texture.name = "FireRibbon_New";
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            float edge = 1f - Mathf.Abs((y + .5f) / texture.height * 2f - 1f);
            float tongues = Mathf.PerlinNoise(x * .16f, y * .31f) * .32f;
            float alpha = Mathf.SmoothStep(0f, 1f, edge) * (.62f + tongues);
            Color color = Color.Lerp(new Color(.72f,.035f,.005f),
                new Color(1f,.92f,.20f), Mathf.Pow(edge, 1.6f));
            color.a = Mathf.Clamp01(alpha);
            texture.SetPixel(x, y, color);
        }
        texture.Apply();
        string path = Root + "/FireRibbon_New.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Texture2D CreateParticleTexture()
    {
        Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        texture.name = "FireParticle_New";
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            Vector2 p = new Vector2((x + .5f) / 16f - 1f, (y + .5f) / 16f - 1f);
            float alpha = Mathf.Clamp01(1f - p.magnitude);
            texture.SetPixel(x, y, new Color(1f, .55f, .08f, alpha * alpha));
        }
        texture.Apply();
        string path = Root + "/FireParticle_New.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Material CreateMaterial(string file, Texture texture)
    {
        string path = Root + "/" + file;
        AssetDatabase.DeleteAsset(path);
        Material material = new Material(Shader.Find("Sprites/Default"));
        material.name = System.IO.Path.GetFileNameWithoutExtension(file);
        material.mainTexture = texture;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void CreateTrailPrefab(Material ribbonMat, Material particleMat)
    {
        GameObject root = new GameObject("FireTrail_New");
        TrailRenderer ribbon = root.AddComponent<TrailRenderer>();
        ribbon.sharedMaterial = ribbonMat;
        ribbon.time = .28f;
        ribbon.minVertexDistance = .025f;
        ribbon.widthMultiplier = .23f;
        ribbon.widthCurve = new AnimationCurve(new Keyframe(0,.05f),
            new Keyframe(.12f,1f), new Keyframe(.72f,.72f), new Keyframe(1,0));
        ribbon.colorGradient = FireGradient(.96f);
        ribbon.textureMode = LineTextureMode.Tile;
        ribbon.alignment = LineAlignment.View;
        ribbon.numCornerVertices = 2;
        ribbon.numCapVertices = 2;
        ribbon.sortingOrder = 7;
        ribbon.emitting = false;

        ParticleSystem flames = CreateSystem(root.transform, "SecondaryFlames",
            particleMat, 28, .24f, .075f, 10, .15f, 6);
        ParticleSystem.EmissionModule flameEmission = flames.emission;
        flameEmission.rateOverTime = 0;
        flameEmission.rateOverDistance = 12;
        ParticleSystem.NoiseModule noise = flames.noise;
        noise.enabled = true; noise.quality = ParticleSystemNoiseQuality.Low;
        noise.strength = .22f; noise.frequency = 1.7f; noise.scrollSpeed = .7f;

        ParticleSystem embers = CreateSystem(root.transform, "FlightEmbers",
            particleMat, 14, .34f, .025f, 4, .32f, 6);
        ParticleSystem.EmissionModule emberEmission = embers.emission;
        emberEmission.rateOverTime = 0;
        emberEmission.rateOverDistance = 3.5f;
        ParticleSystem.MainModule emberMain = embers.main;
        emberMain.gravityModifier = .08f;

        FireTrailNew controller = root.AddComponent<FireTrailNew>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("ribbon").objectReferenceValue = ribbon;
        so.FindProperty("flames").objectReferenceValue = flames;
        so.FindProperty("embers").objectReferenceValue = embers;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/FireTrail_New.prefab");
        Object.DestroyImmediate(root);
    }

    private static void CreateImpactPrefab(Material particleMat)
    {
        GameObject root = new GameObject("FireImpact_New");
        ParticleSystem flash = CreateSystem(root.transform, "CoreFlash", particleMat,
            2, .11f, .20f, 41, 0f, 0);
        SetBurst(flash, 1);
        ParticleSystem explosion = CreateSystem(root.transform, "FireBurst", particleMat,
            12, .46f, .16f, 40, 2.0f, 26);
        SetBurst(explosion, 8);
        ParticleSystem embers = CreateSystem(root.transform, "ImpactEmbers", particleMat,
            12, .58f, .035f, 42, 3.2f, 60);
        ParticleSystem.MainModule emberMain = embers.main;
        emberMain.gravityModifier = .22f;
        SetBurst(embers, 8);
        FireImpactNew controller = root.AddComponent<FireImpactNew>();
        SerializedObject so = new SerializedObject(controller);
        SerializedProperty systems = so.FindProperty("systems");
        systems.arraySize = 3;
        systems.GetArrayElementAtIndex(0).objectReferenceValue = flash;
        systems.GetArrayElementAtIndex(1).objectReferenceValue = explosion;
        systems.GetArrayElementAtIndex(2).objectReferenceValue = embers;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/FireImpact_New.prefab");
        Object.DestroyImmediate(root);
    }

    private static ParticleSystem CreateSystem(Transform parent, string name,
        Material material, int max, float lifetime, float size, int order,
        float speed, float spread)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false; main.loop = true; main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime*.8f,lifetime*1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(size*.72f,size*1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed*.65f,speed*1.15f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f,.92f,.24f,1f), new Color(.92f,.08f,.01f,.8f));
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = spread; shape.radius = .04f;
        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true; color.color = FireGradient(1f);
        ParticleSystem.SizeOverLifetimeModule sol = ps.sizeOverLifetime;
        sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1,
            new AnimationCurve(new Keyframe(0,.35f),new Keyframe(.18f,1),new Keyframe(1,0)));
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material; renderer.sortingOrder = order;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    private static void SetBurst(ParticleSystem ps, short count)
    {
        ParticleSystem.MainModule main = ps.main; main.loop = false;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
    }

    private static Gradient FireGradient(float alpha)
    {
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f,.96f,.28f),0),
            new GradientColorKey(new Color(1f,.32f,.025f),.48f),
            new GradientColorKey(new Color(.62f,.025f,.008f),1) },
            new[] { new GradientAlphaKey(alpha,0), new GradientAlphaKey(alpha*.82f,.55f),
                new GradientAlphaKey(0,1) });
        return g;
    }
}
#endif
