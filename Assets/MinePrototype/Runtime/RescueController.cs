using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MinePrototype
{
    [DisallowMultipleComponent, RequireComponent(typeof(Player))]
    public sealed class RescueController : MonoBehaviour
    {
        [SerializeField] GameObject prompt; // 근처 생존자가 있을 때 표시할 E 2초 구출 안내입니다.
        [SerializeField] GameObject counterPanel; // 첫 구출 후 상단에 표시할 구출 인원 패널입니다.
        [SerializeField] CanvasGroup fade; // 게이트 이동과 함께 사용하는 전체 화면 암전 패널입니다.
        [SerializeField, Min(.1f)] float holdSeconds = 2; // E를 연속으로 유지해야 하는 초입니다.
        [SerializeField, Min(.05f)] float fadeSeconds = .25f; // 화면이 어두워지거나 밝아지는 데 걸리는 초입니다.
        readonly List<Survivor> nearby = new(2); // 현재 구출 범위에 들어와 있는 생존자만 보관합니다.
        Player player; // 조작 잠금과 현재 시야를 공유할 플레이어입니다.
        TMP_Text counter; // 인원 변경 시에만 문구를 갱신할 패널 내부 텍스트입니다.
        Survivor target; // 가장 가까우며 벽에 가리지 않은 구출 대상입니다.
        Coroutine rescue; // 암전 중 중복 구출 요청을 막는 실행 참조입니다.
        float held; // 현재 대상에 대해 E를 유지한 시간입니다.
        public int RescuedCount { get; private set; }
        public bool IsRescuing => rescue != null;

        void Awake()
        {
            player = GetComponent<Player>();
            counter = counterPanel.GetComponentInChildren<TMP_Text>(true);
            prompt.SetActive(false);
            counterPanel.SetActive(false);
        }

        internal void Register(Survivor survivor)
        {
            if (!nearby.Contains(survivor)) nearby.Add(survivor);
        }

        internal void Unregister(Survivor survivor)
        {
            nearby.Remove(survivor);
            if (target == survivor) { target = null; held = 0; prompt.SetActive(false); }
        }

        void Update()
        {
            if (IsRescuing) return;
            Survivor next = null;
            float closest = float.PositiveInfinity;
            if (player.Inventory.CanAct)
                foreach (var survivor in nearby)
                {
                    if (survivor == null || !survivor.CanReach(player)) continue;
                    float distance = (survivor.Position - transform.position).sqrMagnitude;
                    if (distance < closest) { closest = distance; next = survivor; }
                }
            if (next != target) { target = next; held = 0; }
            if (prompt.activeSelf != (target != null)) prompt.SetActive(target != null);
            if (target == null || Keyboard.current == null || !Keyboard.current.eKey.isPressed) { held = 0; return; }
            held += Time.deltaTime;
            if (held >= holdSeconds) rescue = StartCoroutine(Rescue(target));
        }

        IEnumerator Rescue(Survivor survivor)
        {
            prompt.SetActive(false);
            player.Controls.SetActionInProgress(true);
            fade.blocksRaycasts = true;
            try
            {
                yield return FadeTo(1);
                if (survivor != null && survivor.Complete())
                {
                    RescuedCount++;
                    counter.SetText("구출한 생존자 {0}/5", RescuedCount);
                    counterPanel.SetActive(true);
                }
                yield return new WaitForSecondsRealtime(.15f);
                yield return FadeTo(0);
            }
            finally { Restore(); }
        }

        IEnumerator FadeTo(float alpha)
        {
            float start = fade.alpha;
            for (float elapsed = 0; elapsed < fadeSeconds; elapsed += Time.unscaledDeltaTime)
            {
                fade.alpha = Mathf.Lerp(start, alpha, elapsed / fadeSeconds);
                yield return null;
            }
            fade.alpha = alpha;
        }

        void Restore()
        {
            fade.alpha = 0;
            fade.blocksRaycasts = false;
            if (player != null && player.Controls != null) player.Controls.SetActionInProgress(false);
            held = 0;
            rescue = null;
        }

        void OnDisable()
        {
            if (rescue != null) { StopCoroutine(rescue); Restore(); }
            if (prompt != null) prompt.SetActive(false);
            nearby.Clear(); target = null; held = 0;
        }
    }
}
