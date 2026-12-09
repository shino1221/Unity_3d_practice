using UnityEngine;

namespace MinePrototype
{
    public class BreakableSoil : BreakableDebris
    {
        [SerializeField, Min(1)] int maxHealth = 4; // 피해 1의 삽으로 제거하는 데 필요한 타격 횟수입니다.
        protected override int MaxHealth => maxHealth;
    }
}
