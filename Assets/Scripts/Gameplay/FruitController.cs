using UnityEngine;

[DefaultExecutionOrder(-4600)]
public sealed class FruitController : MonoBehaviour
{
    public static FruitController Instance
    {
        get;
        private set;
    }

    [Header("Placement sur la victime")]
    [SerializeField]
    private float baseScale = 0.60f;

    [SerializeField]
    private float horizontalOffset = 0f;

    [SerializeField]
    private float contactOffset = -0.006f;

    [SerializeField]
    private float swayAmplitude = 3.2f;

    [SerializeField]
    private float swaySpeed = 1.65f;

    [Header("Collider")]
    [SerializeField]
    [Range(0.80f,1f)]
    private float colliderCoverage = 0.98f;

    public Transform FruitTransform
    {
        get;
        private set;
    }

    public SpriteRenderer Renderer
    {
        get;
        private set;
    }

    public CircleCollider2D Collider
    {
        get;
        private set;
    }

    public int CurrentFruitIndex
    {
        get;
        private set;
    }

    public bool IsActive =>
        FruitTransform != null &&
        FruitTransform.gameObject.activeSelf;

    private Transform headAnchor;
    private SpriteRenderer victimRenderer;
    private Sprite[] fruitSprites;

    private float currentScale;
    private float phase;
    private bool initialized;
    private int previousFruitIndex = -1;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "FruitController"
            );

        root.AddComponent<
            FruitController
        >();

        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadSprites();
    }

    private void LateUpdate()
    {
        if (!initialized ||
            FruitTransform == null ||
            !FruitTransform.gameObject.activeSelf)
        {
            return;
        }

        AnimateFruit();
        SnapToVictim();
    }

    public void Initialize(
        Transform fruitTransform,
        SpriteRenderer renderer,
        CircleCollider2D collider,
        Transform victimHeadAnchor)
    {
        FruitTransform =
            fruitTransform;

        Renderer =
            renderer;

        Collider =
            collider;

        headAnchor =
            victimHeadAnchor;

        victimRenderer =
            VictimController.Instance != null
            ? VictimController.Instance.Renderer
            : null;

        phase =
            Random.Range(
                0f,
                Mathf.PI * 2f
            );

        currentScale =
            GetDifficultyAdjustedScale();

        initialized =
            FruitTransform != null &&
            Renderer != null &&
            Collider != null;

        if (!initialized)
        {
            Debug.LogError(
                "FruitController : références incomplètes."
            );

            return;
        }

        FruitTransform.localScale =
            Vector3.one *
            currentScale;

        FruitTransform.localRotation =
            Quaternion.identity;

        RefreshCollider();
        SnapToVictim();
    }

    public void SetHeadAnchor(
        Transform anchor)
    {
        headAnchor =
            anchor;

        SnapToVictim();
    }

    public void SetVictimRenderer(
        SpriteRenderer renderer)
    {
        victimRenderer =
            renderer;

        SnapToVictim();
    }

    public void SetPlacementOffsets(
        float xOffset,
        float verticalContactOffset)
    {
        horizontalOffset =
            xOffset;

        contactOffset =
            verticalContactOffset;

        SnapToVictim();
    }

    public void SpawnRandomUnlockedFruit()
    {
        SpawnRandomFruit();
    }

    public void SpawnRandomFruit()
    {
        int index =
            GetRandomFruitIndex();

        SetFruit(
            index,
            true
        );
    }

    public void SetFruit(
        int index,
        bool activate)
    {
        if (fruitSprites == null ||
            fruitSprites.Length == 0)
        {
            LoadSprites();
        }

        if (fruitSprites == null ||
            fruitSprites.Length == 0)
        {
            return;
        }

        CurrentFruitIndex =
            Mathf.Clamp(
                index,
                0,
                fruitSprites.Length - 1
            );

        previousFruitIndex =
            CurrentFruitIndex;

        if (Renderer != null)
        {
            Renderer.sprite =
                fruitSprites[
                    CurrentFruitIndex
                ];

            Renderer.enabled =
                true;
        }

        currentScale =
            GetDifficultyAdjustedScale();

        if (FruitTransform != null)
        {
            FruitTransform.localScale =
                Vector3.one *
                currentScale;

            FruitTransform.localRotation =
                Quaternion.identity;

            FruitTransform.gameObject.SetActive(
                activate
            );
        }

        if (Collider != null)
            Collider.enabled = activate;

        RefreshCollider();
        SnapToVictim();
    }

    public void Hide()
    {
        if (FruitTransform != null)
            FruitTransform.gameObject.SetActive(false);
    }

    public void Show()
    {
        if (FruitTransform == null)
            return;

        FruitTransform.gameObject.SetActive(true);

        if (Renderer != null)
            Renderer.enabled = true;

        if (Collider != null)
            Collider.enabled = true;

        SnapToVictim();
    }

    public void RefreshForCurrentDifficulty()
    {
        currentScale =
            GetDifficultyAdjustedScale();

        if (FruitTransform != null)
        {
            FruitTransform.localScale =
                Vector3.one *
                currentScale;
        }

        RefreshCollider();
        SnapToVictim();
    }

    public void SnapToVictim()
    {
        if (FruitTransform == null)
            return;

        Vector3 contactPoint =
            GetVictimContactPoint();

        float bottomDistance =
            GetFruitBottomDistanceWorld();

        FruitTransform.position =
            new Vector3(
                contactPoint.x +
                horizontalOffset,
                contactPoint.y +
                bottomDistance +
                contactOffset,
                FruitTransform.position.z
            );
    }

    public void RefreshCollider()
    {
        if (Collider == null ||
            Renderer == null ||
            Renderer.sprite == null)
        {
            return;
        }

        Bounds bounds =
            Renderer.sprite.bounds;

        Collider.offset =
            bounds.center;

        Collider.radius =
            Mathf.Max(
                0.10f,
                Mathf.Min(
                    bounds.extents.x,
                    bounds.extents.y
                ) *
                colliderCoverage
            );
    }

    public bool IsFruitCollider(
        Collider2D candidate)
    {
        return
            candidate != null &&
            Collider != null &&
            candidate == Collider;
    }

    public Vector2 GetCenterWorld()
    {
        if (Collider != null)
            return Collider.bounds.center;

        if (FruitTransform != null)
            return FruitTransform.position;

        return Vector2.zero;
    }

    public float GetNormalizedImpactDistance(
        Vector2 impactPoint)
    {
        if (Collider == null)
            return 1f;

        float maximumDistance =
            Mathf.Max(
                0.01f,
                Collider.bounds.extents.magnitude
            );

        return Mathf.Clamp01(
            Vector2.Distance(
                impactPoint,
                Collider.bounds.center
            ) /
            maximumDistance
        );
    }

    public bool IsPerfectImpact(
        Vector2 impactPoint)
    {
        float threshold =
            DifficultyManager.Instance != null
            ? 0.28f *
              DifficultyManager.Instance
                  .GetPerfectShotRadiusMultiplier()
            : 0.28f;

        return
            GetNormalizedImpactDistance(
                impactPoint
            ) <=
            threshold;
    }

    private Vector3 GetVictimContactPoint()
    {
        if (headAnchor != null)
            return headAnchor.position;

        if (VictimController.Instance != null &&
            VictimController.Instance.HeadAnchor != null)
        {
            headAnchor =
                VictimController.Instance.HeadAnchor;

            return headAnchor.position;
        }

        if (victimRenderer == null &&
            VictimController.Instance != null)
        {
            victimRenderer =
                VictimController.Instance.Renderer;
        }

        if (victimRenderer != null)
        {
            Bounds victimBounds =
                victimRenderer.bounds;

            return new Vector3(
                victimBounds.center.x,
                victimBounds.max.y,
                victimRenderer.transform.position.z
            );
        }

        if (VictimController.Instance != null &&
            VictimController.Instance.Root != null)
        {
            return
                VictimController.Instance.Root.position +
                Vector3.up *
                0.80f;
        }

        return FruitTransform.position;
    }

    private float GetFruitBottomDistanceWorld()
    {
        if (Renderer == null ||
            Renderer.sprite == null ||
            FruitTransform == null)
        {
            return 0f;
        }

        Bounds localBounds =
            Renderer.sprite.bounds;

        float localDistance =
            -localBounds.min.y;

        return
            localDistance *
            Mathf.Abs(
                FruitTransform.lossyScale.y
            );
    }

    private void AnimateFruit()
    {
        float sway =
            Mathf.Sin(
                Time.unscaledTime *
                swaySpeed +
                phase
            ) *
            swayAmplitude;

        FruitTransform.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                sway
            );

        float pulse =
            1f +
            Mathf.Max(
                0f,
                Mathf.Sin(
                    Time.unscaledTime *
                    2.4f
                )
            ) *
            0.018f;

        FruitTransform.localScale =
            Vector3.one *
            currentScale *
            pulse;
    }

    private float GetDifficultyAdjustedScale()
    {
        if (DifficultyManager.Instance == null)
            return baseScale;

        return
            DifficultyManager.Instance.GetFruitScale(
                baseScale
            );
    }

    private int GetRandomFruitIndex()
    {
        int fruitCount =
            fruitSprites != null
            ? fruitSprites.Length
            : 0;

        if (fruitCount <= 1)
            return 0;

        int index =
            Random.Range(
                0,
                fruitCount
            );

        if (index == previousFruitIndex)
        {
            index =
                (
                    index +
                    Random.Range(
                        1,
                        fruitCount
                    )
                ) %
                fruitCount;
        }

        return index;
    }

    private void LoadSprites()
    {
        fruitSprites =
            new Sprite[6];

        fruitSprites[0] =
            LoadSprite(
                "Gameplay/fruit_apple",
                288f
            );

        fruitSprites[1] =
            LoadSprite(
                "Gameplay/fruit_orange",
                288f
            );

        fruitSprites[2] =
            LoadSprite(
                "Gameplay/fruit_pear",
                288f
            );

        fruitSprites[3] =
            LoadSprite(
                "Gameplay/fruit_plum",
                288f
            );

        fruitSprites[4] =
            LoadSprite(
                "Gameplay/fruit_kiwi",
                288f
            );

        fruitSprites[5] =
            LoadSprite(
                "Gameplay/fruit_watermelon",
                288f
            );
    }

    private static Sprite LoadSprite(
        string path,
        float pixelsPerUnit)
    {
        Texture2D texture =
            Resources.Load<Texture2D>(
                "Textures/" +
                path
            );

        if (texture == null)
        {
            Debug.LogError(
                "FruitController : texture introuvable : " +
                path
            );

            return null;
        }

        texture.filterMode =
            FilterMode.Point;

        texture.wrapMode =
            TextureWrapMode.Clamp;

        texture.anisoLevel =
            0;

        return Sprite.Create(
            texture,
            new Rect(
                0f,
                0f,
                texture.width,
                texture.height
            ),
            new Vector2(
                0.5f,
                0.5f
            ),
            pixelsPerUnit
        );
    }
}
