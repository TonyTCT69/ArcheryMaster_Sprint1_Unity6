using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class IceTargetShatterEffect : MonoBehaviour
{
    [Header("Eclats de glace")]
    [SerializeField, Range(5, 18)]
    private int iceShardCount = 10;

    [SerializeField, Min(0.1f)]
    private float iceShardForce = 4.2f;

    [SerializeField, Min(0.1f)]
    private float iceShardLifetime = 0.82f;

    [SerializeField]
    private float iceShardGravity = 0.48f;

    [Header("Son")]
    [SerializeField]
    private AudioClip iceGlassBreakClip;

    private static Sprite[] sharedShardSprites;
    private static Texture2D sharedShardTexture;
    private static bool missingClipWarningLogged;
    private Transform effectsRoot;

    public int IceShardCount => iceShardCount;
    public float IceShardForce => iceShardForce;
    public float IceShardLifetime => iceShardLifetime;
    public float IceShardGravity => iceShardGravity;
    public AudioClip IceGlassBreakClip => iceGlassBreakClip;

    private void Awake()
    {
        if (iceGlassBreakClip == null)
            iceGlassBreakClip =
                Resources.Load<AudioClip>("Audio/ice_glass_break");

        if (iceGlassBreakClip == null && !missingClipWarningLogged)
        {
            missingClipWarningLogged = true;
            Debug.LogWarning(
                "[IceTargetShatterEffect] Son d'eclatement absent. " +
                "Sur le GameObject 'GameController', composant " +
                "'Ice Target Shatter Effect', assignez le clip dans le " +
                "champ Inspector 'Ice Glass Break Clip', ou ajoutez-le a " +
                "'Assets/Resources/Audio/ice_glass_break'.",
                this);
        }
    }

    public void Play(
        SpriteRenderer sourceRenderer,
        Transform sourceTransform,
        Transform effectParent,
        Vector2 impactPoint)
    {
        if (sourceRenderer == null ||
            sourceRenderer.sprite == null ||
            sourceTransform == null)
        {
            return;
        }

        effectsRoot = effectParent;

        Bounds targetBounds = sourceRenderer.bounds;
        Vector2 origin = targetBounds.Contains(impactPoint)
            ? impactPoint
            : (Vector2)targetBounds.center;
        sourceRenderer.enabled = false;
        SpawnShards(targetBounds, origin);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayClip(iceGlassBreakClip);
    }

    private void SpawnShards(
        Bounds targetBounds,
        Vector2 origin)
    {
        EnsureShardSprites();

        Color sourceColor = new Color(0.52f, 0.88f, 1f, 1f);
        float targetSize = Mathf.Max(
            0.18f, Mathf.Min(targetBounds.size.x, targetBounds.size.y));

        for (int i = 0; i < iceShardCount; i++)
        {
            float angle =
                (360f / iceShardCount) * i + Random.Range(-18f, 18f);
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector2.right;
            Vector2 spawnPosition =
                Vector2.Lerp(origin, targetBounds.center, 0.30f) +
                Random.insideUnitCircle * targetSize * 0.16f;

            GameObject shard = new GameObject("IceTargetShard");
            shard.transform.SetParent(effectsRoot, true);
            shard.transform.position = spawnPosition;
            shard.transform.rotation = Quaternion.Euler(
                0f, 0f, angle + Random.Range(-35f, 35f));
            shard.transform.localScale = new Vector3(
                targetSize * Random.Range(0.18f, 0.34f),
                targetSize * Random.Range(0.28f, 0.52f),
                1f);

            SpriteRenderer renderer = shard.AddComponent<SpriteRenderer>();
            renderer.sprite = sharedShardSprites[i % sharedShardSprites.Length];
            renderer.sortingOrder = 34 + (i % 3);
            renderer.color = Color.Lerp(
                sourceColor,
                new Color(0.94f, 0.99f, 1f, 1f),
                Random.Range(0.15f, 0.72f));

            Rigidbody2D body = shard.AddComponent<Rigidbody2D>();
            body.gravityScale = iceShardGravity;
            body.linearVelocity =
                direction * iceShardForce * Random.Range(0.68f, 1.18f) +
                Vector2.up * Random.Range(0.35f, 1.25f);
            body.angularVelocity = Random.Range(-620f, 620f);

            StartCoroutine(FadeAndDestroyShard(
                shard, renderer,
                iceShardLifetime * Random.Range(0.86f, 1.14f)));
        }
    }

    private static void EnsureShardSprites()
    {
        if (sharedShardSprites != null)
            return;

        sharedShardTexture = new Texture2D(
            16, 16, TextureFormat.RGBA32, false);
        sharedShardTexture.name = "IceTargetShardTexture";
        sharedShardTexture.filterMode = FilterMode.Point;
        sharedShardTexture.wrapMode = TextureWrapMode.Clamp;

        Color32 clear = new Color32(0, 0, 0, 0);
        Color32 white = new Color32(255, 255, 255, 255);
        Color32[] pixels = new Color32[16 * 16];
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool inside = x >= y / 3 && x <= 15 - y / 2;
                pixels[y * 16 + x] = inside ? white : clear;
            }
        }
        sharedShardTexture.SetPixels32(pixels);
        sharedShardTexture.Apply(false, true);

        sharedShardSprites = new Sprite[3];
        Vector2[] pivots =
        {
            new Vector2(0.45f, 0.35f),
            new Vector2(0.55f, 0.42f),
            new Vector2(0.50f, 0.28f)
        };
        for (int i = 0; i < sharedShardSprites.Length; i++)
        {
            sharedShardSprites[i] = Sprite.Create(
                sharedShardTexture,
                new Rect(0f, 0f, 16f, 16f),
                pivots[i],
                16f,
                0u,
                SpriteMeshType.Tight);
            sharedShardSprites[i].name = "IceTargetShard_" + i;
        }
    }

    private IEnumerator FadeAndDestroyShard(
        GameObject shard,
        SpriteRenderer renderer,
        float lifetime)
    {
        float start = Time.unscaledTime;
        Color baseColor = renderer.color;

        while (shard != null && Time.unscaledTime - start < lifetime)
        {
            float progress = (Time.unscaledTime - start) / lifetime;
            if (progress >= 0.52f)
            {
                Color color = baseColor;
                color.a = 1f - Mathf.InverseLerp(0.52f, 1f, progress);
                renderer.color = color;
            }
            yield return null;
        }

        if (shard != null)
            Destroy(shard);
    }
}
