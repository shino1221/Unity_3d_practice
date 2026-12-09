using MineSurvival;
using UnityEngine;

namespace MinePrototype
{
    public class Pickaxe : MiningTool
    {
        protected override float UseCost => PlayerStamina.PickaxeCost;
        protected override BreakableDebris FindTarget(Collider collider) => collider.GetComponentInParent<BreakableRock>();

        protected override void SetHeldPose()
        {
            transform.localRotation = Quaternion.Euler(0f, 80f, 24f);
            transform.localScale = Vector3.one * 1.5f;
        }
    }
}
