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
        [SerializeField, Min(0.1f)] private float triggerDistance = 4f;
        [SerializeField, Min(0f)] private float warningSeconds = 1.25f;
        [SerializeField, Min(0.1f)] private float fallSpeed = 9f;
        [SerializeField] private GameObject warningIndicator;
        [SerializeField] private bool destroyAfterImpact = true;

        private Rigidbody body;
        private Collider rockCollider;
        private float warningRemaining;
        private bool falling;
        private bool spent;

        public bool IsFalling => falling;
        public bool HasTriggered => warningRemaining > 0f || falling || spent;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            rockCollider = GetComponent<Collider>();
            if (rockCollider is MeshCollider meshCollider) meshCollider.convex = true;
            body.isKinematic = true;
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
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
            return (player.transform.position - transform.position).sqrMagnitude <= triggerDistance * triggerDistance;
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
                body.isKinematic = true;
                body.useGravity = false;
                body.linearVelocity = Vector3.zero;
                rockCollider.isTrigger = true;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, triggerDistance);
        }
    }
}
