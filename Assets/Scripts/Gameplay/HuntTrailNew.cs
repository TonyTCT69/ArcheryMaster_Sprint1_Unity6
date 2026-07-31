using System.Collections;
using UnityEngine;

/// <summary>Self-cleaning mobile trail used only by effect_hunt.</summary>
public sealed class HuntTrailNew : MonoBehaviour
{
    public const int MaxVisibleLeaves = 7;
    public const int MaxVisiblePollen = 5;

    [SerializeField] private TrailRenderer greenTrail;
    [SerializeField] private ParticleSystem leaves;
    [SerializeField] private ParticleSystem pollen;
    private const float BaseWidth = 0.104f;

    public void BeginFlight()
    {
        StopAll();
        greenTrail.Clear();
        greenTrail.emitting = true;
        leaves.Play(true);
        pollen.Play(true);
    }

    public void SetSpeedPresence(float speed01)
    {
        greenTrail.widthMultiplier = BaseWidth *
            Mathf.Lerp(0.92f, 1.06f, speed01);
    }

    public void StopAndDetach()
    {
        transform.SetParent(null, true);
        greenTrail.emitting = false;
        leaves.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        pollen.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(CleanupAfterFade());
    }

    private void OnDisable()
    {
        StopAll();
    }

    private void StopAll()
    {
        leaves.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        pollen.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private IEnumerator CleanupAfterFade()
    {
        yield return new WaitForSecondsRealtime(0.55f);
        leaves.Clear(true);
        pollen.Clear(true);
        Destroy(gameObject);
    }
}
