using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MinePrototype
{
    [DefaultExecutionOrder(-1000), DisallowMultipleComponent]
    public sealed class GateTravel : MonoBehaviour
    {
        [SerializeField] Player player; // 소지품·카메라·스태미나를 그대로 옮길 플레이어입니다.
        [SerializeField] CanvasGroup fade; // 플레이어와 함께 이동하는 전체 화면 암전 UI입니다.
        [SerializeField, Min(.05f)] float fadeSeconds = .3f; // 어두워지거나 밝아지는 데 걸리는 초입니다.
        readonly Dictionary<string, GameObject[]> hiddenWorlds = new(); // 방문한 맵의 켜져 있던 루트를 보관해 변경 상태를 유지합니다.
        CharacterController body; // 전환 중 낙하·피격을 막기 위해 잠시 끌 플레이어 충돌체입니다.
        bool controlsEnabled, bodyEnabled, cursorCaptured, audioPaused; // 이동 전 조작·충돌·커서·오디오 상태입니다.
        public bool IsTravelling { get; private set; }
        public bool CanTravel => !IsTravelling && !player.Stamina.IsDead && player.Controls.HasFocus &&
            !player.Controls.MenuOpen && !player.Controls.ActionInProgress && !player.Inventory.HoldingBag && !player.Inventory.Dragging;

        void Awake()
        {
            // 새 맵의 기본 플레이어·HUD·EventSystem을 깨어나기 전에 함께 제거합니다.
            if (Player.Instance != null && Player.Instance != player)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        public bool Begin(SceneGate gate)
        {
            if (!CanTravel || !Application.CanStreamedLevelBeLoaded(gate.DestinationScene)) return false;
            IsTravelling = true;
            body = player.GetComponent<CharacterController>();
            controlsEnabled = player.Controls.enabled;
            bodyEnabled = body.enabled;
            cursorCaptured = Cursor.lockState == CursorLockMode.Locked;
            audioPaused = AudioListener.pause;
            player.Controls.SetActionInProgress(true);
            player.Controls.enabled = false;
            player.CaptureCursor(cursorCaptured);
            body.enabled = false;
            AudioListener.pause = true;
            fade.blocksRaycasts = true;
            StartCoroutine(Travel(gate));
            return true;
        }

        IEnumerator Travel(SceneGate source)
        {
            var previous = SceneManager.GetActiveScene();
            SceneGate destination = null;
            bool arrived = false;
            try
            {
                yield return FadeTo(1);
                HideWorld(previous);
                var next = SceneManager.GetSceneByName(source.DestinationScene);
                if (!next.isLoaded)
                {
                    yield return SceneManager.LoadSceneAsync(source.DestinationScene, LoadSceneMode.Additive);
                    next = SceneManager.GetSceneByName(source.DestinationScene);
                }
                ShowWorld(next);
                destination = next.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SceneGate>())
                    .First(gate => gate.IsUp != source.IsUp);
                SceneManager.MoveGameObjectToScene(gameObject, next);
                SceneManager.SetActiveScene(next);
                player.Movement.Teleport(destination.Arrival.position);
                player.transform.rotation = Quaternion.Euler(0, destination.Arrival.eulerAngles.y, 0);
                destination.GuardArrival(player);
                Physics.SyncTransforms();
                arrived = true;
                yield return FadeTo(0);
            }
            finally
            {
                if (!arrived && previous.isLoaded) { ShowWorld(previous); SceneManager.SetActiveScene(previous); }
                Restore();
                Physics.SyncTransforms();
                if (destination != null && body != null) destination.ReleaseIfOutside(player);
            }
        }

        void HideWorld(Scene scene)
        {
            var roots = scene.GetRootGameObjects().Where(root => root != gameObject && root.activeSelf).ToArray();
            hiddenWorlds[scene.name] = roots;
            foreach (var root in roots) root.SetActive(false);
        }

        void ShowWorld(Scene scene)
        {
            if (!hiddenWorlds.TryGetValue(scene.name, out var roots)) return;
            foreach (var root in roots) if (root != null) root.SetActive(true);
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
            if (!IsTravelling) return;
            IsTravelling = false;
            AudioListener.pause = audioPaused;
            if (fade != null) { fade.alpha = 0; fade.blocksRaycasts = false; }
            if (body != null) body.enabled = bodyEnabled;
            if (player == null) return;
            player.Controls.enabled = controlsEnabled;
            player.Controls.SetActionInProgress(false);
            player.CaptureCursor(cursorCaptured);
        }

        void OnDisable() => Restore();
    }
}
