using MineSurvival;
using UnityEngine;

namespace MinePrototype
{
    /// <summary>
    /// Add to an overhead rock with a Collider and Rigidbody. It waits for a player
    /// to approach, gives a warning, then drops and damages the player on impact.
    /// </summary>
    [RequireComponent(typeof(Collider), typeof(Rigidbody))]
    public sealed class RockfallHazard : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float triggerDistance = 4f; // 플레이어 몸 중심에서 발동 기준점까지의 거리(m)입니다.
        [SerializeField, Min(0f)] private float warningSeconds = 1.25f; // 바닥 경고를 표시하고 낙하를 기다리는 초입니다.
        [SerializeField, Min(0.1f)] private float fallSpeed = 9f; // 낙하 시작 시 아래 방향으로 주는 속도(m/s)입니다.
        [SerializeField] private GameObject warningIndicator; // 낙하 지점을 알리는 바닥 표시 오브젝트입니다.
        [SerializeField] private bool destroyAfterImpact = true; // 충돌 후 낙석을 제거할지 정합니다.

        [SerializeField] private Transform triggerOrigin; // 높이가 다른 맵에서 사용할 발동 거리의 기준점입니다. 비워 두면 낙석 위치를 씁니다.

        private Rigidbody body; // 낙석을 떨어뜨릴 물리 컴포넌트입니다.
        private Collider rockCollider; // 지면·플레이어와 충돌할 낙석 충돌체입니다.
        private float warningRemaining; // 경고가 끝나기까지 남은 초입니다.
        private bool falling; // 경고가 끝나 실제로 낙하 중인지 나타냅니다.
        private bool spent; // 한 번 충돌한 낙석의 중복 피해를 막습니다.

        public bool IsFalling => falling;
        public bool HasTriggered => warningRemaining > 0f || falling || spent;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            rockCollider = GetComponent<Collider>();
            if (rockCollider is MeshCollider meshCollider) meshCollider.convex = true;
            body.isKinematic = true;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            if (warningIndicator != null) warningIndicator.SetActive(false);
        }

        private void Update()
        {
            if (spent) return;

            if (!falling && warningRemaining <= 0f && PlayerIsNear())
                BeginWarning();

            if (warningRemaining > 0f)
            {
                warningRemaining -= Time.deltaTime;
                if (warningRemaining <= 0f) Drop();
            }
        }

        private bool PlayerIsNear()
        {
            var player = Player.Instance;
            if (player == null || player.Stamina.IsDead || !player.Controls.HasFocus || player.Controls.MenuOpen)
                return false;
            var origin = triggerOrigin != null ? triggerOrigin.position : transform.position;
            return (player.transform.position - origin).sqrMagnitude <= triggerDistance * triggerDistance;
        }

        private void BeginWarning()
        {
            if (warningSeconds <= 0f)
            {
                Drop();
                return;
            }

            warningRemaining = warningSeconds;
            if (warningIndicator != null) warningIndicator.SetActive(true);
        }

        private void Drop()
        {
            if (falling || spent) return;
            falling = true;
            if (warningIndicator != null) warningIndicator.SetActive(false);
            rockCollider.isTrigger = false;
            body.isKinematic = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.useGravity = true;
            body.linearVelocity = Vector3.down * fallSpeed;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!falling || spent) return;
            spent = true;
            var player = collision.collider.GetComponentInParent<Player>();
            if (player != null)
            {
                player.Stamina.ReduceMaximum(PlayerStamina.RockfallDamage);
                player.GetComponent<DamageFeedback>()?.PlayRockfallHit();
            }

            // A missed rock settles on the ground and is removed without penalizing the player.
            if (destroyAfterImpact) Destroy(gameObject, player != null ? 0.15f : 2f);
            else
            {
                falling = false;
                body.linearVelocity = Vector3.zero;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.isKinematic = true;
                body.useGravity = false;
                rockCollider.isTrigger = true;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(triggerOrigin != null ? triggerOrigin.position : transform.position, triggerDistance);
        }
    }
}
