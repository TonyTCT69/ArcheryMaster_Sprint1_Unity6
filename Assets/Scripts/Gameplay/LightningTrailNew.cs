using System.Collections;
using UnityEngine;

/// <summary>Short-lived, mobile-friendly electric trail used only by effect_lightning.</summary>
public sealed class LightningTrailNew : MonoBehaviour
{
    [SerializeField] private TrailRenderer core;
    [SerializeField] private TrailRenderer softGlow;
    [SerializeField] private ParticleSystem branches;
    [SerializeField] private ParticleSystem sparks;

    private const float CoreWidth = 0.085f;
    private const float GlowWidth = 0.18f;

    public void BeginFlight()
    {
        StopAllCoroutines();
        ResetTrail(core);
        ResetTrail(softGlow);
        ResetParticles(branches);
        ResetParticles(sparks);
    }

    public void SetSpeedPresence(float speed01)
    {
        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 34f) * 0.09f;
        core.widthMultiplier = CoreWidth * Mathf.Lerp(0.92f, 1.07f, speed01) * pulse;
        softGlow.widthMultiplier = GlowWidth * Mathf.Lerp(0.90f, 1.04f, speed01);
    }

    public void StopAndDetach()
    {
        transform.SetParent(null, true);
        core.emitting = false;
        softGlow.emitting = false;
        branches.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(CleanupAfterFade());
    }

    private static void ResetTrail(TrailRenderer trail)
    {
        trail.Clear();
        trail.emitting = true;
    }

    private static void ResetParticles(ParticleSystem system)
    {
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        system.Clear(true);
        system.Play(true);
    }

    private IEnumerator CleanupAfterFade()
    {
        yield return new WaitForSecondsRealtime(0.32f);
        Destroy(gameObject);
    }
}
