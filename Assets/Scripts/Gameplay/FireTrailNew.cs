using System.Collections;
using UnityEngine;

/// <summary>Independent mobile fire ribbon used only by effect_fire.</summary>
public sealed class FireTrailNew : MonoBehaviour
{
    [SerializeField] private TrailRenderer ribbon;
    [SerializeField] private ParticleSystem flames;
    [SerializeField] private ParticleSystem embers;
    private float baseWidth = 0.23f;

    public void BeginFlight()
    {
        ribbon.Clear();
        ribbon.emitting = true;
        flames.Clear(true); flames.Play(true);
        embers.Clear(true); embers.Play(true);
    }

    public void SetSpeedPresence(float speed01)
    {
        float wave = Mathf.Sin(Time.unscaledTime * 18f) * 0.018f;
        ribbon.widthMultiplier = baseWidth * Mathf.Lerp(0.88f, 1.08f, speed01) + wave;
    }

    public void StopAndDetach()
    {
        transform.SetParent(null, true);
        ribbon.emitting = false;
        flames.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(CleanupAfterFade());
    }

    private IEnumerator CleanupAfterFade()
    {
        yield return new WaitForSecondsRealtime(0.7f);
        Destroy(gameObject);
    }
}
