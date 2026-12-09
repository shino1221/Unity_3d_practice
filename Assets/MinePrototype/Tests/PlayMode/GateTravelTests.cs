using System.Collections;
using System.Linq;
using System.Reflection;
using MineSurvival;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MinePrototype.Tests
{
    public sealed class GateTravelTests
    {
        Player player; // 검사 중 같은 객체로 이동할 실제 플레이어입니다.
        GateTravel travel; // 플레이어 계층에 붙인 이동 컴포넌트입니다.
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static T Read<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);

        [UnitySetUp] public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("gate");
            yield return null;
            player = Player.Instance;
            Assert.That(player, Is.Not.Null);
            travel = player.GetComponentInParent<GateTravel>();
            player.Controls.enabled = false;
            typeof(CapsulePlayerInput).GetField("readCursorLocked", Private).SetValue(player.Controls, (System.Func<bool>)(() => true));
            Focus();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (player != null) player.Controls.SetMenuOpen(false);
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("MinePrototype");
            AudioListener.pause = false;
        }

        void Focus()
        {
            player.Controls.SendMessage("OnApplicationFocus", true);
            player.Controls.SetMenuOpen(false);
            player.CaptureCursor(true);
        }

        SceneGate Gate(bool up) => Object.FindObjectsByType<SceneGate>(FindObjectsSortMode.None)
            .Single(g => g.gameObject.scene == SceneManager.GetActiveScene() && g.IsUp == up);

        void Touch(SceneGate gate)
        {
            player.transform.position = gate.GetComponent<BoxCollider>().bounds.center - Vector3.up * .32f;
            Physics.SyncTransforms();
        }

        IEnumerator Pump(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                Focus();
                if (!travel.IsTravelling) player.Movement.Move(Vector2.zero, false, false, Time.deltaTime);
                yield return null;
            }
        }

        IEnumerator Complete(string destination)
        {
            float deadline = Time.realtimeSinceStartup + 20;
            bool black = false;
            var fade = Read<CanvasGroup>(travel, "fade");
            while ((travel.IsTravelling || SceneManager.GetActiveScene().name != destination) && Time.realtimeSinceStartup < deadline)
            {
                Focus();
                black |= fade.alpha >= .99f;
                if (!travel.IsTravelling) player.Movement.Move(Vector2.zero, false, false, Time.deltaTime);
                yield return null;
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(destination));
            Assert.That(travel.IsTravelling, Is.False);
            Assert.That(black, Is.True, "Transition never reached full black.");
            Assert.That(fade.alpha, Is.Zero.Within(.001f));
            Assert.That(AudioListener.pause, Is.False);
            Assert.That(Player.Instance, Is.SameAs(player));
            Assert.That(Object.FindObjectsByType<Player>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator WalkingIntoGateStartsTravelImmediately()
        {
            var gate = Gate(false);
            Vector3 approach = gate.GetComponent<BoxCollider>().bounds.center - player.transform.position;
            approach.y = 0;
            float expected = approach.magnitude / player.Movement.EffectiveWalkSpeed + .5f;
            float started = Time.time;
            while (!travel.IsTravelling && Time.time - started < expected + 2)
            {
                Focus();
                Vector3 direction = gate.GetComponent<BoxCollider>().bounds.center - player.transform.position;
                direction.y = 0;
                Vector3 local = player.transform.InverseTransformDirection(direction.normalized);
                player.Movement.Move(new Vector2(local.x, local.z), false, false, Time.deltaTime);
                yield return null;
            }
            Assert.That(travel.IsTravelling, Is.True, "Walking could not reach the gate trigger.");
            Assert.That(Time.time - started, Is.LessThan(expected), "Contact still waits before travelling.");
            yield return Complete("map-1");
        }

        [UnityTest] public IEnumerator InventoryLightStaminaCrouchAndOpenBagSurvive()
        {
            var bag = Object.FindFirstObjectByType<Backpack>();
            var light = Object.FindFirstObjectByType<Flashlight>();
            var pickaxe = Object.FindFirstObjectByType<Pickaxe>();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.localScale = Vector3.one * .2f;
            var item = cube.AddComponent<TestItem>();
            var inventory = player.Inventory;
            Assert.That(inventory.Add(bag), Is.True);
            Assert.That(inventory.Add(item), Is.True);
            Assert.That(inventory.Add(pickaxe), Is.True);
            Assert.That(inventory.Add(light), Is.True);
            Assert.That(inventory.Move(1, 3), Is.True);
            inventory.Select(2);
            if (!light.IsOn) Assert.That(light.TryToggle(), Is.True);
            player.Controls.Look.Look(new Vector2(0, -50));
            float pitch = player.Controls.Look.Pitch;
            player.Movement.SetCrouched(true);
            inventory.ToggleOpen();
            player.Stamina.ReduceMaximum(20);
            player.Stamina.Consume(17);
            Touch(Gate(false));
            yield return Complete("map-1");
            Assert.That(inventory.Selected, Is.EqualTo(2));
            Assert.That(inventory.At(0), Is.SameAs(item));
            Assert.That(inventory.At(2), Is.SameAs(light));
            Assert.That(inventory.Backpack, Is.SameAs(bag));
            Assert.That(bag.Items[0], Is.SameAs(pickaxe));
            Assert.That(light.IsOn, Is.True);
            Assert.That(light.gameObject.activeInHierarchy, Is.True);
            Assert.That(inventory.IsOpen, Is.True);
            Assert.That(player.Stamina.Maximum, Is.EqualTo(80));
            Assert.That(player.Stamina.Current, Is.EqualTo(63));
            Assert.That(player.Movement.IsCrouched, Is.True);
            Assert.That(player.Controls.Look.Pitch, Is.EqualTo(pitch));
        }

        [UnityTest] public IEnumerator AllSixRoutesKeepVisitedWorldsAndDoNotBounce()
        {
            var sentinel = new GameObject("Gate travel state sentinel");
            var destroyedRock = Object.FindFirstObjectByType<BreakableRock>();
            Object.Destroy(destroyedRock.gameObject);
            yield return null;
            MonoBehaviour repair = null;
            foreach (var step in new[] { (false,"map-1"), (false,"map-2"), (false,"map-3"), (true,"map-2"), (true,"map-1"), (true,"gate") })
            {
                Focus();
                Touch(Gate(step.Item1));
                yield return Complete(step.Item2);
                var arrival = Gate(!step.Item1);
                Assert.That(Vector3.Distance(player.transform.position, arrival.Arrival.position), Is.LessThan(.05f));
                yield return Pump(1.2f);
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(step.Item2), "Standing at arrival retriggered travel.");
                if (step.Item2 == "map-1" && repair == null)
                {
                    repair = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x => x.GetType().Name == "BaseRepair");
                    Read<GameObject>(repair, "baseOff").SetActive(false);
                    Read<GameObject>(repair, "baseOn").SetActive(true);
                    repair.GetType().GetField("isRepaired", Private).SetValue(repair, true);
                }
                else if (step.Item2 == "map-1") Assert.That(Read<bool>(repair, "isRepaired"), Is.True);
                if (step.Item2 == "map-2")
                {
                    var environment = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(x => x.GetType().Name == "CameraSporeEnvironment");
                    Assert.That(Read<Camera>(environment, "targetCamera"), Is.SameAs(player.GetComponentInChildren<Camera>()));
                    Assert.That(Read<ParticleSystem>(environment, "sporeSystem").isPlaying, Is.True);
                }
            }
            Assert.That(sentinel != null && sentinel.activeInHierarchy, Is.True);
            Assert.That(destroyedRock == null, Is.True);
            Assert.That(Object.FindFirstObjectByType<BreakableRock>(), Is.Null, "Destroyed rock respawned on return.");
            Assert.That(SceneManager.sceneCount, Is.EqualTo(4));
        }

        [UnityTest] public IEnumerator ArrivalInsideTriggerRequiresExitBeforeReturning()
        {
            Assert.That(travel.Begin(Gate(false)), Is.True);
            yield return Complete("map-1");
            var target = Gate(true);
            var outside = target.Arrival.position;
            Assert.That(travel.Begin(target), Is.True);
            yield return Complete("gate");
            target.Arrival.position = target.GetComponent<BoxCollider>().bounds.center - Vector3.up * .32f;
            Assert.That(travel.Begin(Gate(false)), Is.True);
            yield return Complete("map-1");
            yield return Pump(1.3f);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("map-1"));
            player.transform.position = outside;
            Physics.SyncTransforms();
            yield return Pump(.15f);
            Touch(target);
            yield return Complete("gate");
        }
    }
}
