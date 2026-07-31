using System.Collections;
using UnityEngine;

/// <summary>Plays and removes a launch or impact prefab without Update work.</summary>
public sealed class RainbowOneShot : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] systems;
    [SerializeField] private float duration = 0.62f;

    private void OnEnable()
    {
        for (int i = 0; i < systems.Length; i++)
            systems[i].Play(true);
        StartCoroutine(Cleanup());
    }

    private IEnumerator Cleanup()
    {
        yield return new WaitForSecondsRealtime(duration);
        Destroy(gameObject);
    }
}
