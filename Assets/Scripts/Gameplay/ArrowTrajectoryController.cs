using System.Collections.Generic;
using UnityEngine;

public sealed class ArrowTrajectoryController : MonoBehaviour
{
    [SerializeField] private int pointCount = 16;
    [SerializeField] private float timeStep = 0.08f;
    [SerializeField] private float pointScale = 0.09f;
    [SerializeField] private float windMultiplier = 1f;

    private readonly List<Transform> points =
        new List<Transform>();

    private Transform root;
    private Sprite pointSprite;

    private void Awake()
    {
        BuildPoints();
        Hide();
    }

    public void Show(
        Vector2 startPosition,
        Vector2 initialVelocity,
        float gravityScale)
    {
        EnsurePoints();

        root.gameObject.SetActive(true);

        for (int i = 0;
             i < points.Count;
             i++)
        {
            float time =
                timeStep *
                (i + 1);

            Vector2 position;

            if (WindManager.Instance != null)
            {
                position =
                    WindManager.Instance.PredictPosition(
                        startPosition,
                        initialVelocity,
                        gravityScale,
                        time,
                        windMultiplier
                    );
            }
            else
            {
                position =
                    startPosition +
                    initialVelocity *
                    time +
                    0.5f *
                    Physics2D.gravity *
                    gravityScale *
                    time *
                    time;
            }

            points[i].position =
                position;

            float fade =
                1f -
                i /
                (float)points.Count;

            points[i].localScale =
                Vector3.one *
                pointScale *
                Mathf.Lerp(
                    0.55f,
                    1f,
                    fade
                );

            SpriteRenderer renderer =
                points[i].GetComponent<SpriteRenderer>();

            if (renderer != null)
            {
                Color color =
                    renderer.color;

                color.a =
                    Mathf.Lerp(
                        0.15f,
                        0.80f,
                        fade
                    );

                renderer.color =
                    color;
            }
        }
    }

    public void Hide()
    {
        if (root != null)
            root.gameObject.SetActive(false);
    }

    public void SetPointCount(
        int count)
    {
        pointCount =
            Mathf.Clamp(
                count,
                4,
                40
            );

        RebuildPoints();
    }

    private void EnsurePoints()
    {
        if (root == null ||
            points.Count != pointCount)
        {
            RebuildPoints();
        }
    }

    private void BuildPoints()
    {
        root =
            new GameObject(
                "TrajectoryDots"
            ).transform;

        root.SetParent(
            transform,
            false
        );

        pointSprite =
            CreatePointSprite();

        for (int i = 0;
             i < pointCount;
             i++)
        {
            GameObject point =
                new GameObject(
                    "TrajectoryPoint_" +
                    i
                );

            point.transform.SetParent(
                root,
                false
            );

            SpriteRenderer renderer =
                point.AddComponent<SpriteRenderer>();

            renderer.sprite =
                pointSprite;

            renderer.sortingOrder = 80;

            points.Add(
                point.transform
            );
        }
    }

    private void RebuildPoints()
    {
        if (root != null)
            Destroy(root.gameObject);

        points.Clear();
        BuildPoints();
        Hide();
    }

    private static Sprite CreatePointSprite()
    {
        Texture2D texture =
            new Texture2D(
                8,
                8,
                TextureFormat.RGBA32,
                false
            );

        texture.filterMode =
            FilterMode.Point;

        Color[] pixels =
            new Color[
                texture.width *
                texture.height
            ];

        Vector2 center =
            new Vector2(
                3.5f,
                3.5f
            );

        for (int y = 0;
             y < texture.height;
             y++)
        {
            for (int x = 0;
                 x < texture.width;
                 x++)
            {
                float distance =
                    Vector2.Distance(
                        new Vector2(x,y),
                        center
                    );

                pixels[
                    y *
                    texture.width +
                    x
                ] =
                    distance <= 3.2f
                    ? Color.white
                    : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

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
            100f
        );
    }
}
