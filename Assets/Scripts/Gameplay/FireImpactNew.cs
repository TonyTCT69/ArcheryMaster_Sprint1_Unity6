using System.Collections;
using UnityEngine;

/// <summary>Self-cleaning, one-shot fire impact prefab.</summary>
public sealed class FireImpactNew : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] systems;

    private void OnEnable()
    {
        for (int i = 0; i < systems.Length; i++)
            systems[i].Play(true);
        StartCoroutine(Cleanup());
    }

    private IEnumerator Cleanup()
    {
        yield return new WaitForSecondsRealtime(0.72f);
        Destroy(gameObject);
    }
}
