using System.Collections;
using System.Reflection;
using MineSurvival;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MinePrototype.Tests
{
    public sealed class RescueTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        Player player; // 프리팹의 실제 플레이어와 UI를 검사합니다.
        RescueController rescue; // E 유지와 암전을 처리할 실제 컴포넌트입니다.
        Keyboard keyboard; // 실제 키보드 입력을 바꾸지 않는 테스트용 입력 장치입니다.
        InputSettings.BackgroundBehavior background; // 테스트 종료 시 복구할 기존 백그라운드 입력 정책입니다.
        InputSettings.EditorInputBehaviorInPlayMode editorInput; // 테스트 종료 시 복구할 기존 게임 뷰 입력 정책입니다.
        static T Read<T>(object source, string field) => (T)source.GetType().GetField(field, Private).GetValue(source);
        GameObject Prompt => Read<GameObject>(rescue, "prompt");
        GameObject Counter => Read<GameObject>(rescue, "counterPanel");

        [UnitySetUp] public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("gate");
            yield return null;
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            player = Player.Instance;
            rescue = player.GetComponent<RescueController>();
            player.Controls.enabled = false;
            typeof(CapsulePlayerInput).GetField("readCursorLocked", Private).SetValue(player.Controls, (System.Func<bool>)(() => true));
            player.Movement.Teleport(Vector3.up * 1000);
            player.transform.rotation = Quaternion.identity;
            keyboard = InputSystem.AddDevice<Keyboard>();
            player.Controls.SetMenuOpen(false);
            Focus();
            Assert.That(Read<float>(rescue, "holdSeconds"), Is.EqualTo(2));
            Assert.That(Counter.activeSelf, Is.False);
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Time.timeScale = 1;
            AudioListener.pause = false;
            yield return SceneManager.LoadSceneAsync("MinePrototype");
        }

        void Focus()
        {
            player.Controls.SendMessage("OnApplicationFocus", true);
            player.CaptureCursor(true);
        }

        void Key(bool down) => InputSystem.QueueStateEvent(keyboard, down ? new KeyboardState(UnityEngine.InputSystem.Key.E) : new KeyboardState());

        Survivor Actor()
        {
            var actor = new GameObject("Test survivor");
            actor.SetActive(false);
            actor.transform.position = player.transform.position + Vector3.forward * 1.3f;
            actor.AddComponent<SphereCollider>().radius = 2.5f;
            actor.AddComponent<Rigidbody>();
            var result = actor.AddComponent<Survivor>();
            actor.SetActive(true);
            Physics.SyncTransforms();
            return result;
        }

        IEnumerator Pump(float seconds, bool menu = false)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                Focus();
                player.Controls.SetMenuOpen(menu);
                player.GetComponent<CharacterController>().Move(Vector3.zero);
                yield return null;
            }
        }

        [UnityTest] public IEnumerator ContinuousHoldFadesRemovesAndCountsOnlyOnce()
        {
            var actor = Actor();
            yield return Pump(.2f);
            Assert.That(Prompt.activeSelf, Is.True, "Actual trigger proximity must register the survivor.");
            Assert.That(Prompt.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("E를 2초간 눌러 구출"));
            Key(true); yield return Pump(1.1f);
            Assert.That(keyboard.eKey.isPressed, Is.True, "The virtual E key must stay pressed.");
            Assert.That(player.Inventory.CanAct, Is.True, "The hold must run with gameplay controls enabled.");
            Assert.That(Read<float>(rescue, "held"), Is.GreaterThan(.8f), "The gameplay timer must accumulate E hold time.");
            Assert.That(rescue.RescuedCount, Is.Zero);
            Key(false); yield return Pump(.1f);
            Key(true); yield return Pump(1.1f);
            Assert.That(rescue.RescuedCount, Is.Zero, "Releasing E must reset the timer.");
            yield return Pump(1.15f);
            Assert.That(rescue.IsRescuing, Is.True);
            Assert.That(player.Controls.ActionInProgress, Is.True);
            Assert.That(player.GetComponentInParent<GateTravel>().CanTravel, Is.False);
            yield return Pump(.12f);
            Assert.That(Read<CanvasGroup>(rescue, "fade").alpha, Is.GreaterThan(.85f));
            yield return Pump(.6f);
            Assert.That(actor == null, Is.True);
            Assert.That(rescue.RescuedCount, Is.EqualTo(1));
            Assert.That(Counter.activeSelf, Is.True);
            Assert.That(Counter.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("구출한 생존자 1/5"));
            Assert.That(Read<CanvasGroup>(rescue, "fade").alpha, Is.Zero);
            Assert.That(player.Controls.ActionInProgress, Is.False);
            yield return Pump(.2f);
            Assert.That(rescue.RescuedCount, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator WallsDistanceAndMenusPreventRescueAndResetHold()
        {
            Actor();
            yield return Pump(.2f);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = player.transform.position + new Vector3(0, 1.1f, .65f);
            wall.transform.localScale = new Vector3(2, 3, .15f);
            Physics.SyncTransforms();
            yield return Pump(.1f);
            Assert.That(Prompt.activeSelf, Is.False, "Rescue must not reach through walls.");
            Object.Destroy(wall); yield return Pump(.1f);
            Key(true); yield return Pump(1.1f);
            player.Controls.SetMenuOpen(true); yield return Pump(.2f, true);
            Assert.That(Prompt.activeSelf, Is.False);
            player.Controls.SetMenuOpen(false); yield return Pump(1.1f);
            Assert.That(rescue.RescuedCount, Is.Zero, "Opening a menu must discard the previous hold.");
            player.Movement.Teleport(Vector3.up * 1000 + Vector3.left * 10);
            yield return Pump(1.2f);
            Assert.That(Prompt.activeSelf, Is.False);
            Assert.That(rescue.RescuedCount, Is.Zero);
        }

        [UnityTest] public IEnumerator CountPersistsWithSamePlayerAcrossGateTravelAndAddsNextRescue()
        {
            Actor(); yield return Pump(.2f);
            Key(true); yield return Pump(2.9f);
            Key(false); yield return null;
            Assert.That(rescue.RescuedCount, Is.EqualTo(1), $"held={Read<float>(rescue, "held")}, E={keyboard.eKey.isPressed}, current={Keyboard.current == keyboard}, canAct={player.Inventory.CanAct}, timeScale={Time.timeScale}");
            var travel = player.GetComponentInParent<GateTravel>();
            var gate = Object.FindFirstObjectByType<SceneGate>();
            Focus();
            Assert.That(travel.Begin(gate), Is.True);
            float deadline = Time.realtimeSinceStartup + 15;
            while (travel.IsTravelling && Time.realtimeSinceStartup < deadline) { Focus(); yield return null; }
            Assert.That(travel.IsTravelling, Is.False);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("map-1"));
            Assert.That(Player.Instance, Is.SameAs(player));
            Assert.That(player.GetComponent<RescueController>(), Is.SameAs(rescue));
            Assert.That(rescue.RescuedCount, Is.EqualTo(1));
            player.Movement.Teleport(Vector3.up * 1000);
            Actor(); yield return Pump(.2f);
            Key(true); yield return Pump(2.9f);
            Assert.That(rescue.RescuedCount, Is.EqualTo(2));
            Assert.That(Counter.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("구출한 생존자 2/5"));
        }
    }
}
