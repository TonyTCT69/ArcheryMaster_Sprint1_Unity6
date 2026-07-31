using System.Collections;
using UnityEngine;

/// <summary>Small four-vine impact used only by effect_hunt.</summary>
public sealed class HuntImpactNew : MonoBehaviour
{
    public const float TotalDuration = 0.58f;

    [SerializeField] private Transform[] vines;
    [SerializeField] private SpriteRenderer[] renderers;
    private Vector3[] finalScales;
    private Quaternion[] baseRotations;

    private void OnEnable()
    {
        StopAllCoroutines();
        CacheDefaults();
        StartCoroutine(AnimateAndCleanup());
    }

    private void CacheDefaults()
    {
        finalScales = new Vector3[vines.Length];
        baseRotations = new Quaternion[vines.Length];
        for (int i = 0; i < vines.Length; i++)
        {
            finalScales[i] = vines[i].localScale;
            baseRotations[i] = vines[i].localRotation;
            vines[i].localScale = new Vector3(0.02f, finalScales[i].y, 1f);
            SetAlpha(i, 0f);
        }
    }

    private IEnumerator AnimateAndCleanup()
    {
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < TotalDuration)
        {
            float t = (Time.unscaledTime - start) / TotalDuration;
            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.34f));
            float fade = 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(0.58f, 1f, t));
            for (int i = 0; i < vines.Length; i++)
            {
                float stagger = Mathf.Clamp01(grow * 1.35f - i * 0.08f);
                vines[i].localScale = new Vector3(
                    finalScales[i].x * stagger, finalScales[i].y, 1f);
                vines[i].localRotation = baseRotations[i] *
                    Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI) *
                        (i % 2 == 0 ? 4f : -4f));
                SetAlpha(i, fade * Mathf.Clamp01(stagger * 2f));
            }
            yield return null;
        }
        Destroy(gameObject);
    }

    private void SetAlpha(int index, float alpha)
    {
        Color color = renderers[index].color;
        color.a = alpha;
        renderers[index].color = color;
    }
}
