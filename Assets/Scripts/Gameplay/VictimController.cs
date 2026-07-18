using UnityEngine;

[DefaultExecutionOrder(-4550)]
public sealed class VictimController : MonoBehaviour
{
    public static VictimController Instance
    {
        get;
        private set;
    }

    public Transform Root
    {
        get;
        private set;
    }

    public Transform HeadAnchor
    {
        get;
        private set;
    }

    public SpriteRenderer Renderer
    {
        get;
        private set;
    }

    public bool IsInitialized
    {
        get;
        private set;
    }

    private Sprite[] frames;
    private float reactionUntil;
    private float phase;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "VictimController"
            );

        root.AddComponent<
            VictimController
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

        LoadFrames();
    }

    private void Update()
    {
        if (!IsInitialized ||
            Root == null ||
            Renderer == null)
        {
            return;
        }

        Animate();
    }

    public void Initialize(
        Transform root,
        SpriteRenderer renderer,
        Transform headAnchor)
    {
        Root = root;
        Renderer = renderer;
        HeadAnchor = headAnchor;

        phase =
            Random.Range(
                0f,
                Mathf.PI * 2f
            );

        IsInitialized =
            Root != null &&
            Renderer != null &&
            HeadAnchor != null;

        if (!IsInitialized)
        {
            Debug.LogError(
                "VictimController : références incomplètes."
            );

            return;
        }

        Renderer.sprite =
            frames != null &&
            frames.Length > 0
            ? frames[0]
            : Renderer.sprite;

        Root.localRotation =
            Quaternion.identity;
    }

    public void SetHeadAnchor(
        Transform headAnchor)
    {
        HeadAnchor =
            headAnchor;
    }

    public void TriggerHitReaction(
        float duration = 0.32f)
    {
        reactionUntil =
            Time.unscaledTime +
            Mathf.Max(
                0.05f,
                duration
            );
    }

    public void ResetPose()
    {
        reactionUntil = 0f;

        if (Root != null)
            Root.localRotation =
                Quaternion.identity;

        if (Renderer != null &&
            frames != null &&
            frames.Length > 0)
        {
            Renderer.sprite =
                frames[0];
        }
    }

    public bool IsVictimCollider(
        Collider2D collider)
    {
        if (collider == null ||
            Root == null)
        {
            return false;
        }

        Transform current =
            collider.transform;

        while (current != null)
        {
            if (current == Root)
                return true;

            current =
                current.parent;
        }

        return false;
    }

    public Transform GetVictimRoot(
        Collider2D collider)
    {
        if (!IsVictimCollider(collider))
            return null;

        return Root;
    }

    public Vector2 GetHeadWorldPosition()
    {
        if (HeadAnchor != null)
            return HeadAnchor.position;

        if (Root != null)
            return Root.position;

        return Vector2.zero;
    }

    public void ApplyMovement(
        float baseY,
        float time)
    {
        if (Root == null)
            return;

        // Correctif 24 : la victime reste fixe.
        Vector3 position = Root.position;
        position.y = baseY;
        Root.position = position;
    }

    private void Animate()
    {
        if (frames == null ||
            frames.Length == 0 ||
            Renderer == null ||
            Root == null)
        {
            return;
        }

        // La réaction visuelle à un impact est conservée, mais sans secousse
        // ni rotation du corps.
        if (Time.unscaledTime < reactionUntil)
        {
            float remaining =
                reactionUntil -
                Time.unscaledTime;

            int reactionFrame =
                remaining > 0.16f
                ? 3
                : 4;

            Renderer.sprite =
                frames[
                    Mathf.Clamp(
                        reactionFrame,
                        0,
                        frames.Length - 1
                    )
                ];
        }
        else
        {
            Renderer.sprite = frames[0];
        }

        Root.localRotation = Quaternion.identity;
    }

    private void LoadFrames()
    {
        frames =
            new Sprite[5];

        for (int i = 0;
             i < frames.Length;
             i++)
        {
            frames[i] =
                LoadSprite(
                    "Characters/Victims/victim_16bit_" +
                    i,
                    360f
                );
        }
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
                "VictimController : texture introuvable : " +
                path
            );

            return null;
        }

        texture.filterMode =
            FilterMode.Point;

        texture.wrapMode =
            TextureWrapMode.Clamp;

        texture.anisoLevel = 0;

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
