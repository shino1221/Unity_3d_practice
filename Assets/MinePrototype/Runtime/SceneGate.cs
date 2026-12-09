using UnityEngine;

namespace MinePrototype
{
    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class SceneGate : MonoBehaviour
    {
        [SerializeField] bool upGate; // Up이면 이전 맵, Down이면 다음 맵으로 연결합니다.
        [SerializeField] string destinationScene; // 이동할 씬의 파일 이름입니다.
        [SerializeField] Transform arrival; // 이 게이트로 도착한 플레이어를 놓을 위치와 방향입니다.
        BoxCollider area; // 도착 위치가 감지 구역 밖인지 확인할 트리거입니다.
        Player blockedArrival; // 도착 구역을 나가야 이 게이트를 다시 이용할 플레이어입니다.
        public bool IsUp => upGate;
        public string DestinationScene => destinationScene;
        public Transform Arrival => arrival;

        void Awake()
        {
            area = GetComponent<BoxCollider>();
            area.isTrigger = true;
            var body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        void OnTriggerEnter(Collider other) => TryTravel(other);
        // 메뉴·행동 잠금이 풀렸을 때 이미 접촉 중이어도 이동할 수 있습니다.
        void OnTriggerStay(Collider other) => TryTravel(other);

        void TryTravel(Collider other)
        {
            var player = other.GetComponentInParent<Player>();
            if (player == null || player == blockedArrival || string.IsNullOrEmpty(destinationScene)) return;
            player.GetComponentInParent<GateTravel>()?.Begin(this);
        }

        void OnTriggerExit(Collider other)
        {
            var player = other.GetComponentInParent<Player>();
            if (player == blockedArrival) blockedArrival = null;
        }

        public void GuardArrival(Player player) => blockedArrival = player;
        public void ReleaseIfOutside(Player player)
        {
            var body = player.GetComponent<CharacterController>();
            Vector3 center = player.transform.TransformPoint(body.center);
            Vector3 half = Vector3.up * (body.height * .5f - body.radius);
            // 회전한 게이트의 큰 AABB 대신 실제 캡슐 겹침으로 재진입 잠금을 해제합니다.
            var overlaps = Physics.OverlapCapsule(center - half, center + half, body.radius,
                1 << gameObject.layer, QueryTriggerInteraction.Collide);
            if (System.Array.IndexOf(overlaps, area) < 0) blockedArrival = null;
        }

        void OnDisable() => blockedArrival = null;
    }
}
