#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class LightningVfxNewAssetGenerator
{
    // Source-of-truth generator for the dedicated mobile lightning assets.
    private const string Root = "Assets/Resources/VFX/Effects/Lightning/New";

    static LightningVfxNewAssetGenerator()
    {
        if (!File.Exists(Root + "/LightningTrail_New.prefab") ||
            !File.Exists(Root + "/LightningImpact_New.prefab"))
            EditorApplication.delayCall += Generate;
    }

    [MenuItem("Archery Master/VFX/Generate New Lightning Effect")]
    public static void Generate()
    {
        EnsureFolder(Root);
        EnsureFolder("Assets/Resources/Audio");

        Texture2D ribbon = CreateTexture("LightningRibbon_New.asset", 64, 16, DrawRibbon);
        Texture2D bolt = CreateTexture("LightningBolt_New.asset", 64, 16, DrawBolt);
        Texture2D particle = CreateTexture("LightningParticle_New.asset", 32, 32, DrawParticle);
        Texture2D ring = CreateTexture("LightningRing_New.asset", 64, 64, DrawRing);

        Material coreMaterial = CreateMaterial("LightningCore_New.mat", ribbon);
        Material boltMaterial = CreateMaterial("LightningBolt_New.mat", bolt);
        Material particleMaterial = CreateMaterial("LightningParticle_New.mat", particle);
        Material ringMaterial = CreateMaterial("LightningRing_New.mat", ring);

        CreateTrailPrefab(coreMaterial, boltMaterial, particleMaterial);
        CreateImpactPrefab(boltMaterial, particleMaterial, ringMaterial);
        WriteWav("Assets/Resources/Audio/sfx_lightning_launch.wav", 0.16f, false);
        WriteWav("Assets/Resources/Audio/sfx_lightning_impact.wav", 0.13f, true);

        AssetDatabase.Refresh();
        AssetDatabase.SaveAssets();
        Debug.Log("Generated LightningTrail_New and LightningImpact_New from zero.");
    }

    private static void CreateTrailPrefab(Material coreMat, Material boltMat, Material particleMat)
    {
        GameObject root = new GameObject("LightningTrail_New");
        TrailRenderer core = CreateTrail(root, "MainElectricTrail", coreMat, 0.19f, 0.085f, 18);
        core.colorGradient = ElectricGradient(1f);

        GameObject glowObject = new GameObject("SoftGlow");
        glowObject.transform.SetParent(root.transform, false);
        TrailRenderer glow = glowObject.AddComponent<TrailRenderer>();
        ConfigureTrail(glow, coreMat, 0.17f, 0.18f, 17);
        glow.colorGradient = ElectricGradient(0.20f);

        ParticleSystem branches = CreateParticleSystem(root.transform, "BranchParticleSystem",
            boltMat, 4, 0.11f, 0.15f, 20);
        ParticleSystem.MainModule branchMain = branches.main;
        branchMain.startRotation = new ParticleSystem.MinMaxCurve(-0.75f, 0.75f);
        ParticleSystem.EmissionModule branchEmission = branches.emission;
        branchEmission.rateOverDistance = 2.4f;
        ParticleSystem.ShapeModule branchShape = branches.shape;
        branchShape.shapeType = ParticleSystemShapeType.Circle;
        branchShape.radius = 0.035f;

        ParticleSystem sparks = CreateParticleSystem(root.transform, "SparkParticleSystem",
            particleMat, 7, 0.14f, 0.026f, 21);
        ParticleSystem.MainModule sparkMain = sparks.main;
        sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(0.10f, 0.52f);
        ParticleSystem.EmissionModule sparkEmission = sparks.emission;
        sparkEmission.rateOverDistance = 4.2f;
        ParticleSystem.ShapeModule sparkShape = sparks.shape;
        sparkShape.shapeType = ParticleSystemShapeType.Circle;
        sparkShape.radius = 0.055f;

        LightningTrailNew controller = root.AddComponent<LightningTrailNew>();
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("core").objectReferenceValue = core;
        serialized.FindProperty("softGlow").objectReferenceValue = glow;
        serialized.FindProperty("branches").objectReferenceValue = branches;
        serialized.FindProperty("sparks").objectReferenceValue = sparks;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, Root + "/LightningTrail_New.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void CreateImpactPrefab(Material boltMat, Material particleMat, Material ringMat)
    {
        GameObject root = new GameObject("LightningImpact_New");
        ParticleSystem flash = CreateParticleSystem(root.transform, "CoreFlash",
            particleMat, 1, 0.07f, 0.20f, 42);
        ParticleSystem.MainModule flashMain = flash.main;
        flashMain.startColor = new Color(0.88f, 0.96f, 1f, 1f);
        SetBurst(flash, 1);

        ParticleSystem ring = CreateParticleSystem(root.transform, "ElectricRing",
            ringMat, 1, 0.24f, 0.12f, 40);
        ParticleSystem.SizeOverLifetimeModule ringSize = ring.sizeOverLifetime;
        ringSize.enabled = true;
        ringSize.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0.12f), new Keyframe(0.18f, 0.44f),
                new Keyframe(1f, 1.15f)));
        SetBurst(ring, 1);

        ParticleSystem branches = CreateParticleSystem(root.transform, "ImpactBranches",
            boltMat, 5, 0.16f, 0.21f, 43);
        ParticleSystem.MainModule branchMain = branches.main;
        branchMain.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
        ParticleSystem.ShapeModule branchShape = branches.shape;
        branchShape.shapeType = ParticleSystemShapeType.Circle;
        branchShape.radius = 0.015f;
        SetBurst(branches, 5);

        ParticleSystem sparks = CreateParticleSystem(root.transform, "ImpactSparks",
            particleMat, 7, 0.28f, 0.032f, 44);
        ParticleSystem.MainModule sparkMain = sparks.main;
        sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.1f);
        ParticleSystem.ShapeModule sparkShape = sparks.shape;
        sparkShape.shapeType = ParticleSystemShapeType.Circle;
        sparkShape.radius = 0.025f;
        SetBurst(sparks, 7);

        LightningImpactNew controller = root.AddComponent<LightningImpactNew>();
        SerializedObject serialized = new SerializedObject(controller);
        SerializedProperty systems = serialized.FindProperty("systems");
        systems.arraySize = 4;
        systems.GetArrayElementAtIndex(0).objectReferenceValue = flash;
        systems.GetArrayElementAtIndex(1).objectReferenceValue = ring;
        systems.GetArrayElementAtIndex(2).objectReferenceValue = branches;
        systems.GetArrayElementAtIndex(3).objectReferenceValue = sparks;
        serialized.FindProperty("duration").floatValue = 0.46f;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, Root + "/LightningImpact_New.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static TrailRenderer CreateTrail(GameObject root, string name,
        Material material, float time, float width, int order)
    {
        root.name = name;
        TrailRenderer trail = root.AddComponent<TrailRenderer>();
        ConfigureTrail(trail, material, time, width, order);
        root.name = "LightningTrail_New";
        return trail;
    }

    private static void ConfigureTrail(TrailRenderer trail, Material material,
        float time, float width, int order)
    {
        trail.sharedMaterial = material;
        trail.time = time;
        trail.minVertexDistance = 0.018f;
        trail.widthMultiplier = width;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.25f),
            new Keyframe(0.08f, 1f), new Keyframe(0.62f, 0.68f), new Keyframe(1f, 0f));
        trail.textureMode = LineTextureMode.Tile;
        trail.alignment = LineAlignment.View;
        trail.numCornerVertices = 1;
        trail.numCapVertices = 1;
        trail.sortingOrder = order;
        trail.emitting = false;
    }

    private static ParticleSystem CreateParticleSystem(Transform parent, string name,
        Material material, int maxParticles, float lifetime, float size, int order)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        ParticleSystem system = child.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = system.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = maxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.72f, lifetime * 1.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.72f, size * 1.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.66f, 0.96f, 1f, 1f), new Color(0.18f, 0.58f, 1f, 0.9f));
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;
        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        color.color = ElectricGradient(1f);
        ParticleSystem.SizeOverLifetimeModule sizeOverLife = system.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.12f, 1f),
                new Keyframe(1f, 0f)));
        ParticleSystemRenderer renderer = child.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = order;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        return system;
    }

    private static void SetBurst(ParticleSystem system, short count)
    {
        ParticleSystem.MainModule main = system.main;
        main.loop = false;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
    }

    private static Gradient ElectricGradient(float alpha)
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] {
                new GradientColorKey(new Color(0.92f, 0.99f, 1f), 0f),
                new GradientColorKey(new Color(0.22f, 0.91f, 1f), 0.35f),
                new GradientColorKey(new Color(0.08f, 0.34f, 1f), 1f) },
            new[] { new GradientAlphaKey(alpha, 0f),
                new GradientAlphaKey(alpha * 0.78f, 0.55f),
                new GradientAlphaKey(0f, 1f) });
        return gradient;
    }

    private static Texture2D CreateTexture(string file, int width, int height,
        Action<Texture2D> draw)
    {
        string path = Root + "/" + file;
        AssetDatabase.DeleteAsset(path);
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = Path.GetFileNameWithoutExtension(file);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        Clear(texture);
        draw(texture);
        texture.Apply();
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Material CreateMaterial(string file, Texture texture)
    {
        string path = Root + "/" + file;
        AssetDatabase.DeleteAsset(path);
        Material material = new Material(Shader.Find("Sprites/Default"));
        material.name = Path.GetFileNameWithoutExtension(file);
        material.mainTexture = texture;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void DrawRibbon(Texture2D texture)
    {
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            float center = (texture.height - 1) * 0.5f +
                Mathf.Sin(x * 0.47f) * 1.25f + Mathf.Sin(x * 1.31f) * 0.45f;
            float distance = Mathf.Abs(y - center);
            float alpha = Mathf.Clamp01(1f - distance / 3.4f);
            texture.SetPixel(x, y, new Color(0.44f, 0.93f, 1f, alpha * alpha));
        }
    }

    private static void DrawBolt(Texture2D texture)
    {
        for (int x = 1; x < texture.width - 1; x++)
        {
            int y = Mathf.RoundToInt((texture.height - 1) * 0.5f +
                Mathf.Sin(x * 0.62f) * 2.2f + Mathf.Sin(x * 1.77f));
            for (int offset = -1; offset <= 1; offset++)
                texture.SetPixel(x, Mathf.Clamp(y + offset, 0, texture.height - 1),
                    new Color(0.72f, 0.97f, 1f, offset == 0 ? 1f : 0.45f));
        }
    }

    private static void DrawParticle(Texture2D texture)
    {
        float center = (texture.width - 1) * 0.5f;
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
            float alpha = Mathf.Clamp01(1f - distance / center);
            texture.SetPixel(x, y, new Color(0.78f, 0.97f, 1f, alpha * alpha * alpha));
        }
    }

    private static void DrawRing(Texture2D texture)
    {
        float center = (texture.width - 1) * 0.5f;
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            float angle = Mathf.Atan2(y - center, x - center);
            float radius = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
            float target = 23f + Mathf.Sin(angle * 7f) * 1.8f + Mathf.Sin(angle * 13f) * 0.7f;
            float alpha = Mathf.Clamp01(1f - Mathf.Abs(radius - target) / 2.1f);
            texture.SetPixel(x, y, new Color(0.35f, 0.90f, 1f, alpha));
        }
    }

    private static void Clear(Texture2D texture)
    {
        Color[] pixels = new Color[texture.width * texture.height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.clear;
        texture.SetPixels(pixels);
    }

    private static void WriteWav(string path, float seconds, bool impact)
    {
        const int sampleRate = 22050;
        int count = Mathf.CeilToInt(sampleRate * seconds);
        byte[] bytes = new byte[44 + count * 2];
        System.Text.Encoding.ASCII.GetBytes("RIFF").CopyTo(bytes, 0);
        BitConverter.GetBytes(36 + count * 2).CopyTo(bytes, 4);
        System.Text.Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(bytes, 8);
        BitConverter.GetBytes(16).CopyTo(bytes, 16);
        BitConverter.GetBytes((short)1).CopyTo(bytes, 20);
        BitConverter.GetBytes((short)1).CopyTo(bytes, 22);
        BitConverter.GetBytes(sampleRate).CopyTo(bytes, 24);
        BitConverter.GetBytes(sampleRate * 2).CopyTo(bytes, 28);
        BitConverter.GetBytes((short)2).CopyTo(bytes, 32);
        BitConverter.GetBytes((short)16).CopyTo(bytes, 34);
        System.Text.Encoding.ASCII.GetBytes("data").CopyTo(bytes, 36);
        BitConverter.GetBytes(count * 2).CopyTo(bytes, 40);
        System.Random random = new System.Random(impact ? 731 : 313);
        for (int i = 0; i < count; i++)
        {
            float time = i / (float)sampleRate;
            float normalized = i / (float)count;
            float envelope = Mathf.Pow(1f - normalized, impact ? 7f : 3f);
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            float frequency = impact ? 1680f : Mathf.Lerp(920f, 1760f, normalized);
            float sample = (Mathf.Sin(Mathf.PI * 2f * frequency * time) * 0.24f +
                noise * (impact ? 0.22f : 0.11f)) * envelope;
            BitConverter.GetBytes((short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue))
                .CopyTo(bytes, 44 + i * 2);
        }
        File.WriteAllBytes(path, bytes);
    }

    private static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
#endif
