using UnityEngine;

/// <summary>
/// Cosmetic-only presentation for arrow trails. Runtime particle counts are
/// capped and both renderers share materials across every projectile.
/// </summary>
public sealed class ArrowFlightTrailVisual : MonoBehaviour
{
    private struct Profile
    {
        public Color primary, accent;
        public float duration, width, alpha, pulseSpeed, pulseAmount;
        public float particlesPerMeter, particleLifetime, particleSize;
        public float particleSpeed, spread;
        public int maxParticles;
        public bool noisy;
    }

    private static Material sharedTrailMaterial;
    private static Material sharedParticleMaterial;
    private TrailRenderer trail;
    private ParticleSystem particles;
    private Profile profile;
    private string currentEffectId;
    private float speedWidth = 1f;
    private float pulseOffset;

    public static Material SharedTrailMaterial
    {
        get
        {
            if (sharedTrailMaterial == null)
                sharedTrailMaterial = CreateSharedMaterial("Arrow Trail Shared");
            return sharedTrailMaterial;
        }
    }

    private static Material SharedParticleMaterial
    {
        get
        {
            if (sharedParticleMaterial == null)
                sharedParticleMaterial = CreateSharedMaterial("Arrow Particles Shared");
            return sharedParticleMaterial;
        }
    }

    private static Material CreateSharedMaterial(string materialName)
    {
        Material material = new Material(Shader.Find("Sprites/Default"));
        material.name = materialName;
        material.hideFlags = HideFlags.HideAndDontSave;
        return material;
    }

    public void Configure(TrailRenderer target, string effectId)
    {
        trail = target;
        currentEffectId = effectId;
        profile = GetProfile(effectId);
        pulseOffset = Random.value * Mathf.PI * 2f;
        trail.enabled = true;
        trail.emitting = false;
        trail.Clear();
        trail.sharedMaterial = SharedTrailMaterial;
        trail.time = profile.duration;
        trail.minVertexDistance = 0.035f;
        trail.numCornerVertices = 2;
        trail.numCapVertices = 2;
        trail.alignment = LineAlignment.View;
        trail.textureMode = LineTextureMode.Stretch;
        trail.sortingOrder = 7;
        trail.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.03f),
            new Keyframe(0.22f, 0.72f),
            new Keyframe(0.58f, 1f),
            new Keyframe(1f, 0.42f));
        trail.widthMultiplier = profile.width;
        ApplyTrailColors(1f);
        ConfigureParticles();
    }

    public void BeginFlight()
    {
        trail.Clear();
        trail.emitting = true;
        if (particles != null)
        {
            particles.Clear(true);
            particles.Play(true);
        }
    }

    public void StopImmediately()
    {
        trail.emitting = false;
        trail.Clear();
        if (particles != null)
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void SetSpeedPresence(float speed01)
    {
        speedWidth = Mathf.Lerp(0.82f, 1.12f, speed01);
    }

    private void Update()
    {
        if (trail == null || !trail.emitting)
            return;
        float wave = 0.5f + 0.5f * Mathf.Sin(
            Time.unscaledTime * profile.pulseSpeed + pulseOffset);
        float pulse = Mathf.Lerp(1f - profile.pulseAmount,
            1f + profile.pulseAmount, wave);
        trail.widthMultiplier = profile.width * speedWidth * pulse;
    }

    private void ApplyTrailColors(float pulse)
    {
        Color middle = Color.Lerp(profile.primary, profile.accent, 0.42f);
        trail.colorGradient = new Gradient
        {
            colorKeys = new[]
            {
                new GradientColorKey(profile.accent, 0f),
                new GradientColorKey(middle, 0.48f),
                new GradientColorKey(profile.primary, 1f)
            },
            alphaKeys = new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(profile.alpha * 0.78f, 0.30f),
                new GradientAlphaKey(
                    Mathf.Clamp01(profile.alpha * pulse), 0.72f),
                new GradientAlphaKey(
                    Mathf.Clamp01(profile.alpha * pulse * 0.82f), 1f)
            }
        };
    }

    private void ConfigureParticles()
    {
        if (profile.maxParticles <= 0)
            return;
        GameObject child = new GameObject("FlightTrailParticles");
        child.transform.SetParent(transform, false);
        child.transform.localPosition = new Vector3(-0.08f, 0f, 0.02f);
        particles = child.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = profile.maxParticles;
        main.startLifetime = new ParticleSystem.MinMaxCurve(
            profile.particleLifetime * 0.78f,
            profile.particleLifetime * 1.18f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(
            profile.particleSpeed * 0.65f,
            profile.particleSpeed * 1.18f);
        ParticleSystem.MinMaxCurve particleSize = new ParticleSystem.MinMaxCurve(
            profile.particleSize * 0.72f,
            profile.particleSize * 1.24f);
        float aspect = GetParticleAspect(currentEffectId);
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(
            profile.particleSize * aspect * 0.72f,
            profile.particleSize * aspect * 1.24f);
        main.startSizeY = particleSize;
        main.startSizeZ = particleSize;
        main.startColor = new ParticleSystem.MinMaxGradient(
            WithAlpha(profile.primary, profile.alpha),
            WithAlpha(profile.accent, profile.alpha * 0.72f));

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = profile.particlesPerMeter * 0.45f;
        emission.rateOverDistance = profile.particlesPerMeter;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = profile.spread;
        shape.radius = profile.width * 0.35f;
        shape.length = 0.02f;
        shape.rotation = new Vector3(0f, -90f, 0f);

        ParticleSystem.ColorOverLifetimeModule colorOverLife =
            particles.colorOverLifetime;
        colorOverLife.enabled = true;
        colorOverLife.color = new Gradient
        {
            colorKeys = new[]
            {
                new GradientColorKey(profile.primary, 0f),
                new GradientColorKey(profile.accent, 1f)
            },
            alphaKeys = new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(profile.alpha, 0.12f),
                new GradientAlphaKey(profile.alpha * 0.58f, 0.62f),
                new GradientAlphaKey(0f, 1f)
            }
        };

        ParticleSystem.SizeOverLifetimeModule sizeOverLife =
            particles.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.22f, 1f),
                new Keyframe(1f, 0.08f)));

        ParticleSystem.RotationOverLifetimeModule rotation =
            particles.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-3.8f, 3.8f);

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = profile.noisy;
        noise.quality = ParticleSystemNoiseQuality.Low;
        noise.strength = profile.noisy ? profile.width * 3.2f : 0f;
        noise.frequency = 1.8f;
        noise.scrollSpeed = 0.55f;

        bool lightning = currentEffectId == "effect_lightning";
        ParticleSystem.TrailModule particleTrails = particles.trails;
        particleTrails.enabled = lightning;
        particleTrails.mode = ParticleSystemTrailMode.PerParticle;
        particleTrails.ratio = lightning ? 0.42f : 0f;
        particleTrails.lifetime = lightning ? 0.16f : 0f;
        particleTrails.dieWithParticles = true;
        particleTrails.sizeAffectsWidth = true;
        particleTrails.inheritParticleColor = true;

        ParticleSystemRenderer renderer =
            child.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = SharedParticleMaterial;
        renderer.trailMaterial = SharedParticleMaterial;
        renderer.sortingOrder = 6;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.maxParticleSize = 0.06f;
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private static float GetParticleAspect(string effectId)
    {
        switch (effectId)
        {
            case "effect_hunt": return 1.7f;
            case "effect_ice": return 1.35f;
            case "effect_lightning": return 3.2f;
            case "effect_dragon": return 1.45f;
            case "effect_phoenix": return 2.1f;
            case "effect_divine": return 1.25f;
            default: return 1f;
        }
    }

    private static Profile GetProfile(string effectId)
    {
        switch (effectId)
        {
            case "effect_1":
            case "effect_hunt":
                return P(C(.38f,.78f,.22f),C(.12f,.34f,.10f),.40f,.080f,
                    .68f,8f,.055f,8f,.30f,.050f,.10f,13f,28,true);
            case "effect_ice":
                return P(C(.68f,.96f,1f),C(.28f,.68f,1f),.49f,.082f,
                    .88f,7f,.065f,13f,.38f,.058f,.08f,8f,42,false);
            case "effect_fire":
                return P(C(1f,.34f,.055f),C(.86f,.08f,.025f),.43f,.090f,
                    .92f,10f,.075f,15f,.34f,.061f,.16f,14f,44,true);
            case "effect_lightning":
                return P(C(.70f,.92f,1f),C(.32f,.60f,1f),.36f,.075f,
                    .96f,19f,.13f,19f,.22f,.043f,.24f,20f,40,true);
            case "effect_2":
            case "effect_royal":
                return P(C(1f,.76f,.20f),C(.58f,.22f,.88f),.42f,.086f,
                    .90f,8f,.075f,14f,.36f,.054f,.12f,12f,42,true);
            case "effect_3":
            case "effect_dragon":
                return P(C(.72f,.10f,.045f),C(.25f,.025f,.02f),.47f,.112f,
                    .88f,7f,.065f,15f,.42f,.070f,.10f,16f,48,true);
            case "effect_4":
            case "effect_phoenix":
                return P(C(1f,.78f,.18f),C(1f,.20f,.035f),.56f,.102f,
                    .95f,11f,.085f,18f,.46f,.068f,.18f,17f,52,true);
            case "effect_5":
            case "effect_divine":
                return P(C(1f,1f,.94f),C(1f,.80f,.28f),.58f,.100f,
                    .94f,13f,.075f,17f,.48f,.059f,.08f,10f,52,false);
            default:
                return P(C(.68f,.70f,.72f),C(.38f,.40f,.42f),.18f,.035f,
                    .20f,5f,.025f,0f,0f,0f,0f,0f,0,false);
        }
    }

    private static Color C(float r, float g, float b)
    {
        return new Color(r, g, b, 1f);
    }

    private static Profile P(
        Color primary, Color accent, float duration, float width, float alpha,
        float pulseSpeed, float pulseAmount, float particlesPerMeter,
        float particleLifetime, float particleSize, float particleSpeed,
        float spread, int maxParticles, bool noisy)
    {
        return new Profile
        {
            primary=primary, accent=accent, duration=duration, width=width,
            alpha=alpha, pulseSpeed=pulseSpeed, pulseAmount=pulseAmount,
            particlesPerMeter=particlesPerMeter,
            particleLifetime=particleLifetime, particleSize=particleSize,
            particleSpeed=particleSpeed, spread=spread,
            maxParticles=maxParticles, noisy=noisy
        };
    }
}
