using System.Collections;
using UnityEngine;

/// <summary>Self-cleaning electric impact used only by effect_lightning.</summary>
public sealed class LightningImpactNew : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] systems;
    [SerializeField] private float duration = 0.46f;

    private void OnEnable()
    {
        StopAllCoroutines();
        for (int i = 0; i < systems.Length; i++)
        {
            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            systems[i].Clear(true);
            systems[i].Play(true);
        }
        StartCoroutine(Cleanup());
    }

    private IEnumerator Cleanup()
    {
        yield return new WaitForSecondsRealtime(duration);
        for (int i = 0; i < systems.Length; i++)
            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Destroy(gameObject);
    }
}
