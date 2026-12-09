using MineSurvival;
using UnityEngine;

namespace MinePrototype
{
    public class Shovel : MiningTool
    {
        protected override float UseCost => PlayerStamina.ShovelCost;
        protected override BreakableDebris FindTarget(Collider collider) => collider.GetComponentInParent<BreakableSoil>();

        protected override void SetHeldPose()
        {
            transform.localRotation = Quaternion.Euler(60f, 0f, -20f);
            transform.localScale = Vector3.one * 1.8f;
        }
    }
}
