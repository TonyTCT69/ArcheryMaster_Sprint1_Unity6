using System.Collections;
using UnityEngine;

/// <summary>Dedicated, lightweight flight VFX for effect_rainbow.</summary>
public sealed class RainbowTrail : MonoBehaviour
{
    [SerializeField] private TrailRenderer ribbon;
    [SerializeField] private ParticleSystem stars;
    private const float BaseWidth = 0.105f;

    public void BeginFlight()
    {
        ribbon.Clear();
        ribbon.emitting = true;
        stars.Clear(true);
        stars.Play(true);
    }

    public void SetSpeedPresence(float speed01)
    {
        ribbon.widthMultiplier = BaseWidth * Mathf.Lerp(0.92f, 1.04f, speed01);
    }

    public void StopAndDetach()
    {
        transform.SetParent(null, true);
        ribbon.emitting = false;
        stars.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(Cleanup());
    }

    private IEnumerator Cleanup()
    {
        yield return new WaitForSecondsRealtime(0.48f);
        Destroy(gameObject);
    }
}
