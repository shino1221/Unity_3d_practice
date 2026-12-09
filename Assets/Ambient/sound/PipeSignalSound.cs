
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PipeSignalSound : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] private AudioClip pipeClip;

    [Header("Distance")]
    [SerializeField] private float maxDistance = 30f;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)] private float minVolume = 0.1f;
    [SerializeField, Range(0f, 1f)] private float maxVolume = 1f;

    [Header("Pitch")]
    [SerializeField] private float minPitch = 0.8f;
    [SerializeField] private float maxPitch = 1.2f;

    [Header("Repeat Interval")]
    [SerializeField] private float minInterval = 2f;
    [SerializeField] private float maxInterval = 4f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = maxDistance;
        audioSource.playOnAwake = false;
    }

    private void OnEnable()
    {
        InvokeRepeating(nameof(PlaySound), 0f, Random.Range(minInterval, maxInterval));
    }

    private void OnDisable() => CancelInvoke();

    private void PlaySound()
    {
        if (pipeClip == null)
            return;

        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(
            pipeClip,
            Random.Range(minVolume, maxVolume)
        );
    }
}
