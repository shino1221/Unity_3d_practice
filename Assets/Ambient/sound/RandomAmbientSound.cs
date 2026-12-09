
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class RandomAmbientSound : MonoBehaviour
{
    // =========================================
    // 1. 재생할 효과음 등록
    // =========================================

    [Header("Sound Clips")]
    public AudioClip[] audioClips;


    // =========================================
    // 2. 효과음 사이의 대기 시간
    // =========================================

    [Header("Sound Interval")]
    public float minInterval = 3f;
    public float maxInterval = 8f;


    // =========================================
    // 3. 최초 재생 전 대기 시간
    // =========================================

    [Header("Start Delay")]
    public float startDelay = 0f;


    // =========================================
    // 4. 음 높낮이 랜덤 설정
    // =========================================

    [Header("Pitch Random")]
    [Range(0.1f, 3f)]
    public float minPitch = 0.9f;

    [Range(0.1f, 3f)]
    public float maxPitch = 1.1f;


    // =========================================
    // 5. 소리 크기 랜덤 설정
    // =========================================

    [Header("Volume Random")]
    [Range(0f, 1f)]
    public float minVolume = 0.7f;

    [Range(0f, 1f)]
    public float maxVolume = 1f;


    // =========================================
    // 6. 추가 설정
    // =========================================

    [Header("Options")]
    public bool avoidSameClip = true;


    // AudioSource 컴포넌트 참조
    private AudioSource audioSource;

    // 직전에 재생한 음원의 번호
    private int previousClipIndex = -1;


    // =========================================
    // 오브젝트가 시작될 때 실행
    // =========================================

    private void Awake()
    {
        // 같은 오브젝트에 있는 AudioSource 가져오기
        audioSource = GetComponent<AudioSource>();

        // 자동 재생 방지
        audioSource.playOnAwake = false;

        // 무한 반복 방지
        audioSource.loop = false;
    }


    private void OnEnable()
    {
        // 등록된 음원이 없으면 실행하지 않음
        if (audioClips == null || audioClips.Length == 0)
        {
            Debug.LogWarning("등록된 환경음이 없습니다.", this);
            return;
        }

        // 랜덤 환경음 재생 시작
        StartCoroutine(PlayAmbientSounds());
    }


    // =========================================
    // 환경음 랜덤 재생
    // =========================================

    private void OnDisable() => StopAllCoroutines();

    private IEnumerator PlayAmbientSounds()
    {
        // 최초 재생 전 대기
        yield return new WaitForSeconds(startDelay);

        // 오브젝트가 활성화되어 있는 동안 반복
        while (true)
        {
            // 재생할 음원 선택
            int clipIndex = GetRandomClipIndex();

            AudioClip clip = audioClips[clipIndex];

            // 음원이 비어 있으면 다음 반복으로 이동
            if (clip == null)
            {
                yield return null;
                continue;
            }

            // 음 높낮이를 랜덤으로 설정
            float pitch = Random.Range(minPitch, maxPitch);

            // 소리 크기를 랜덤으로 설정
            float volume = Random.Range(minVolume, maxVolume);

            // AudioSource에 음 높낮이 적용
            audioSource.pitch = pitch;

            // 선택한 효과음 한 번 재생
            audioSource.PlayOneShot(clip, volume);

            // 방금 재생한 음원 번호 저장
            previousClipIndex = clipIndex;

            // 음 높낮이에 따라 달라진 실제 재생 시간 계산
            float playTime = clip.length / Mathf.Abs(pitch);

            // 효과음이 끝날 때까지 대기
            yield return new WaitForSeconds(playTime);

            // 다음 효과음까지 랜덤 대기
            float interval = Random.Range(minInterval, maxInterval);

            yield return new WaitForSeconds(interval);
        }
    }


    // =========================================
    // 랜덤 음원 선택
    // =========================================

    private int GetRandomClipIndex()
    {
        // 음원이 하나뿐이면 0번 선택
        if (audioClips.Length <= 1)
            return 0;

        // 등록된 음원 중 하나를 랜덤 선택
        int index = Random.Range(0, audioClips.Length);

        // 직전 음원과 같으면 다른 음원 선택
        if (avoidSameClip && index == previousClipIndex)
        {
            index = (index + Random.Range(1, audioClips.Length))
                    % audioClips.Length;
        }

        return index;
    }
}
