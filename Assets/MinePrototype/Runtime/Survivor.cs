using UnityEngine;

namespace MinePrototype
{
    [RequireComponent(typeof(SphereCollider), typeof(Rigidbody))]
    public sealed class Survivor : MonoBehaviour
    {
        [SerializeField] Vector3 sightOffset = Vector3.up; // 바닥에 누운 몸 대신 시야 차폐를 확인할 몸 위쪽 지점입니다.
        SphereCollider area; // 플레이어 접근을 감지하는 구출 범위입니다.
        RescueController owner; // 범위 안에 들어온 플레이어의 구출 담당입니다.
        bool rescued; // 같은 생존자를 두 번 구출 처리하지 않는 잠금입니다.
        public Vector3 Position => transform.position;

        void Awake()
        {
            area = GetComponent<SphereCollider>();
            area.isTrigger = true;
            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<Player>();
            if (player == null || rescued) return;
            owner = player.GetComponent<RescueController>();
            owner?.Register(this);
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<Player>() != null) Leave();
        }

        void Leave()
        {
            if (owner != null) owner.Unregister(this);
            owner = null;
        }

        void OnDisable() => Leave();

        internal bool CanReach(Player player)
        {
            if (rescued || !isActiveAndEnabled || (player.transform.position - Position).sqrMagnitude > area.radius * area.radius) return false;
            return !Physics.Linecast(player.ViewCamera.transform.position, transform.TransformPoint(sightOffset),
                out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider.GetComponentInParent<Survivor>() == this;
        }

        internal bool Complete()
        {
            if (rescued) return false;
            rescued = true;
            gameObject.SetActive(false);
            Destroy(gameObject);
            return true;
        }
    }
}
