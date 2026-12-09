
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(Collider))]
public class OneTimeLocationSound : MonoBehaviour
{
    // =========================================
    // 1. 재생할 효과음
    // =========================================

    [Header("Sound Clip")]
    public AudioClip soundClip;


    // =========================================
    // 2. 추가 설정
    // =========================================

    [Header("Options")]
    [Range(0f, 1f)]
    public float volume = 1f;

    // 한 번 재생했는지 확인
    private bool hasPlayed = false;

    private AudioSource audioSource;
    private Collider triggerCollider;


    // =========================================
    // 오브젝트 초기 설정
    // =========================================

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        triggerCollider = GetComponent<Collider>();

        // 자동 재생 방지
        audioSource.playOnAwake = false;

        // 반복 재생 방지
        audioSource.loop = false;

        // 충돌 영역을 트리거로 설정
        triggerCollider.isTrigger = true;
    }


    // =========================================
    // 플레이어가 구역에 진입했을 때
    // =========================================
    private void OnTriggerEnter(Collider other)
    {
        if (hasPlayed || other.GetComponentInParent<MinePrototype.Player>() == null)
            return;

        if (soundClip == null)
            return;

        hasPlayed = true;

        audioSource.PlayOneShot(soundClip, volume);

        triggerCollider.enabled = false;
    }

}
