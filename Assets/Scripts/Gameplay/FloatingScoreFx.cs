using System.Collections;
using UnityEngine;

/// <summary>
/// Effet léger et autonome affichant les points gagnés au point d'impact.
/// Utilise uniquement les composants Unity intégrés.
/// </summary>
public sealed class FloatingScoreFx : MonoBehaviour
{
    private TextMesh textMesh;
    private TextMesh shadowMesh;
    private Vector3 startPosition;
    private Vector3 startScale;
    private Color startColor;
    private float duration;
    private float horizontalDrift;
    private bool perfect;
    private int combo;
    private float rotationDirection;
    private float impactPulse;

    public static void Spawn(
        Vector2 worldPosition,
        bool isPerfect,
        int currentCombo,
        Transform parent)
    {
        GameObject root =
            new GameObject(
                "FloatingScoreFx"
            );

        if (parent != null)
        {
            root.transform.SetParent(
                parent,
                false
            );
        }

        root.transform.position =
            new Vector3(
                worldPosition.x,
                worldPosition.y + 0.18f,
                -0.35f
            );

        FloatingScoreFx effect =
            root.AddComponent<
                FloatingScoreFx
            >();

        effect.Build(
            isPerfect,
            currentCombo
        );
    }

    private void Build(
        bool isPerfect,
        int currentCombo)
    {
        perfect = isPerfect;
        combo = Mathf.Max(1, currentCombo);

        textMesh =
            gameObject.AddComponent<
                TextMesh
            >();

        textMesh.text = BuildLabel(perfect, combo);

        textMesh.anchor =
            TextAnchor.MiddleCenter;

        textMesh.alignment =
            TextAlignment.Center;

        textMesh.characterSize =
            perfect ? 0.132f : 0.103f;

        textMesh.fontSize =
            perfect ? 82 : 70;

        textMesh.fontStyle =
            perfect
                ? FontStyle.Bold
                : FontStyle.Normal;

        textMesh.color =
            perfect
                ? new Color(
                    1f,
                    0.88f,
                    0.26f,
                    1f
                )
                : ComboColor(combo);

        CreateShadow();

        MeshRenderer renderer =
            GetComponent<
                MeshRenderer
            >();

        if (renderer != null)
        {
            renderer.sortingOrder = 60;
        }

        startPosition =
            transform.position;

        float scale =
            perfect
                ? 0.90f
                : 0.74f;

        startScale =
            Vector3.one *
            scale;

        transform.localScale =
            startScale *
            0.58f;

        startColor =
            textMesh.color;

        duration =
            perfect
                ? 1.08f
                : 0.84f;

        horizontalDrift =
            Random.Range(
                -0.16f,
                0.16f
            );

        rotationDirection =
            Random.value < 0.5f
                ? -1f
                : 1f;

        impactPulse =
            perfect
                ? 0.24f
                : Mathf.Lerp(
                    0.10f,
                    0.18f,
                    Mathf.InverseLerp(
                        1f,
                        10f,
                        combo
                    )
                );

        transform.position += new Vector3(
            Random.Range(-0.08f,0.08f),
            Random.Range(-0.025f,0.07f),
            0f
        );
        startPosition = transform.position;

        StartCoroutine(
            Animate()
        );
    }

    private IEnumerator Animate()
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float t =
                Mathf.Clamp01(
                    elapsed /
                    duration
                );

            float entrance =
                Mathf.Clamp01(
                    t / 0.24f
                );

            float entranceEase =
                1f -
                Mathf.Pow(
                    1f - entrance,
                    3f
                );

            float overshoot =
                entranceEase +
                Mathf.Sin(
                    entranceEase *
                    Mathf.PI
                ) *
                (perfect ? 0.18f : 0.11f) *
                (1f - entranceEase);

            float rise =
                perfect
                    ? 1.34f
                    : 0.98f;

            transform.position =
                startPosition +
                new Vector3(
                    horizontalDrift *
                    t,
                    rise *
                    (
                        t -
                        0.16f *
                        t *
                        t
                    ),
                    0f
                );

            float rotationEnvelope =
                1f - t;

            transform.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Sin(
                        t * Mathf.PI * 2.2f
                    ) *
                    rotationDirection *
                    (perfect ? 5.5f : 3.2f) *
                    rotationEnvelope
                );

            float pulse =
                1f +
                Mathf.Sin(
                    t *
                    Mathf.PI *
                    3f
                ) *
                impactPulse *
                (1f - t);

            transform.localScale =
                startScale *
                Mathf.Max(
                    0.01f,
                    overshoot *
                    pulse
                );

            Color color =
                startColor;

            if (t > 0.54f)
            {
                float fade =
                    Mathf.InverseLerp(
                        1f,
                        0.54f,
                        t
                    );

                color.a = fade;
            }

            textMesh.color = color;
            if (shadowMesh != null)
            {
                Color shadowColor = shadowMesh.color;
                shadowColor.a = color.a * 0.62f;
                shadowMesh.color = shadowColor;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private static string BuildLabel(
        bool isPerfect,
        int currentCombo)
    {
        int safeCombo = Mathf.Max(1, currentCombo);

        if (isPerfect)
        {
            return safeCombo >= 2
                ? "PARFAIT\nCOMBO x" + safeCombo
                : "PARFAIT";
        }

        if (safeCombo >= 10)
            return "LÉGENDAIRE x" + safeCombo;

        if (safeCombo >= 7)
            return "INCROYABLE x" + safeCombo;

        if (safeCombo >= 2)
            return "COMBO x" + safeCombo;

        // Premier impact : aucun score au centre.
        // Un petit message confirme uniquement le tir réussi.
        return "TOUCHÉ";
    }

    private void CreateShadow()
    {
        GameObject shadow = new GameObject("Shadow");
        shadow.transform.SetParent(transform,false);
        shadow.transform.localPosition = new Vector3(0.018f,-0.018f,0.015f);
        shadow.transform.localScale = Vector3.one;

        shadowMesh = shadow.AddComponent<TextMesh>();
        shadowMesh.text = textMesh.text;
        shadowMesh.anchor = textMesh.anchor;
        shadowMesh.alignment = textMesh.alignment;
        shadowMesh.characterSize = textMesh.characterSize;
        shadowMesh.fontSize = textMesh.fontSize;
        shadowMesh.fontStyle = textMesh.fontStyle;
        shadowMesh.color = new Color(0f,0f,0f,0.62f);

        MeshRenderer shadowRenderer = shadow.GetComponent<MeshRenderer>();
        if (shadowRenderer != null)
            shadowRenderer.sortingOrder = 59;
    }

    private static Color ComboColor(
        int value)
    {
        if (value >= 10)
        {
            return new Color(
                1f,
                0.38f,
                0.72f,
                1f
            );
        }

        if (value >= 7)
        {
            return new Color(
                0.78f,
                0.46f,
                1f,
                1f
            );
        }

        if (value >= 5)
        {
            return new Color(
                0.28f,
                0.92f,
                1f,
                1f
            );
        }

        if (value >= 3)
        {
            return new Color(
                0.42f,
                1f,
                0.54f,
                1f
            );
        }

        return Color.white;
    }
}
