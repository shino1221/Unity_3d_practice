using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MinePrototype
{
    [DisallowMultipleComponent]
    public sealed class DamageFeedback : MonoBehaviour
    {
        [SerializeField] Image vignette; // HUD의 붉은 화면 가장자리 이미지입니다. 클릭을 가로채지 않습니다.
        [SerializeField] AudioSource impactAudio; // 미리 저장한 충격음을 재생하는 2D 오디오입니다.
        [SerializeField, Range(0, 1)] float vignetteStrength = .78f; // 피격 직후 이미지의 최대 불투명도입니다.
        [SerializeField, Min(.1f)] float vignetteDuration = .9f; // 붉은 효과가 사라지는 데 걸리는 초입니다.
        Coroutine fadeRoutine; // 연속 피격 시 이전 페이드를 중단할 실행 참조입니다.

        public void PlayRockfallHit()
        {
            if (vignette != null)
            {
                if (fadeRoutine != null) StopCoroutine(fadeRoutine);
                SetAlpha(vignetteStrength);
                fadeRoutine = StartCoroutine(FadeVignette());
            }
            if (impactAudio != null && impactAudio.clip != null) impactAudio.PlayOneShot(impactAudio.clip);
        }

        IEnumerator FadeVignette()
        {
            float elapsed = 0;
            while (elapsed < vignetteDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(vignetteStrength * (1 - Mathf.Clamp01(elapsed / vignetteDuration)));
                yield return null;
            }
            fadeRoutine = null;
        }

        void SetAlpha(float alpha)
        {
            var color = vignette.color;
            color.a = alpha;
            vignette.color = color;
        }

        void OnDisable()
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = null;
            if (vignette != null) SetAlpha(0);
        }
    }
}
