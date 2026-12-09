using MineSurvival;
using UnityEngine;

namespace MinePrototype
{
    [RequireComponent(typeof(UnityEngine.UI.Image))]
    public sealed class StaminaUI : MonoBehaviour
    {
        [SerializeField] PlayerStamina stamina; // 이 게이지가 표시할 플레이어의 공용 스태미나입니다.
        UnityEngine.UI.Image fill; // 현재 비율만큼 가로로 채울 이미지입니다.

        void Awake()
        {
            fill = GetComponent<UnityEngine.UI.Image>();
            enabled = stamina != null;
        }

        // Image는 값이 같으면 다시 그리지 않습니다. UI에서 회복이나 소모를 처리하지 않습니다.
        void LateUpdate() => fill.fillAmount = stamina.Normalized;
    }
}
