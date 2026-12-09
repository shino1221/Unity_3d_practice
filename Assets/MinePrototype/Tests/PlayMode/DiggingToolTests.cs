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
    public sealed class DiggingToolTests
    {
        Player player; // 실제 인벤토리와 스태미나를 사용할 플레이어입니다.
        Shovel shovel; // 씬에 저장된 삽 프리팹 인스턴스입니다.
        Pickaxe pickaxe; // 기존 곡괭이 설정이 유지되는지 검사할 인스턴스입니다.
        Camera view; // 실제 타격 레이의 카메라입니다.
        GameObject target; // 다른 맵 지형과 떨어진 위치에 배치할 검사 대상입니다.
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly MethodInfo StartSwing = typeof(MiningTool).GetMethod("StartSwing", Private);
        static readonly MethodInfo StopSwing = typeof(MiningTool).GetMethod("StopSwing", Private);
        static void Press(MiningTool tool) => StartSwing.Invoke(tool, new object[] { default(UnityEngine.InputSystem.InputAction.CallbackContext) });
        static void Release(MiningTool tool) => StopSwing.Invoke(tool, null);

        [UnitySetUp] public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("map-1");
            yield return null;
            player = Player.Instance;
            player.Controls.enabled = false;
            typeof(CapsulePlayerInput).GetField("readCursorLocked", Private).SetValue(player.Controls, (System.Func<bool>)(() => true));
            Focus();
            player.Movement.Teleport(new Vector3(0, 1000, 0));
            player.transform.rotation = Quaternion.identity;
            view = player.GetComponentInChildren<Camera>();
            view.transform.localRotation = Quaternion.identity;
            shovel = Object.FindFirstObjectByType<Shovel>();
            pickaxe = Object.FindFirstObjectByType<Pickaxe>();
            Assert.That(shovel, Is.Not.Null);
            foreach(var tool in new MiningTool[]{shovel,pickaxe})
                typeof(MiningTool).GetField("swingInterval", Private).SetValue(tool, .05f);
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if(player != null) player.Controls.SetMenuOpen(false);
            Time.timeScale = 1;
            yield return null;
        }

        void Focus()
        {
            player.Controls.SendMessage("OnApplicationFocus", true);
            player.Controls.SetMenuOpen(false);
            player.CaptureCursor(true);
        }

        T MakeTarget<T>(float distance=2) where T : BreakableDebris
        {
            target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.transform.position = view.transform.position + view.transform.forward * distance;
            var debris = target.AddComponent<T>();
            Physics.SyncTransforms();
            return debris;
        }

        void Tap(MiningTool tool)
        {
            Focus();
            Physics.SyncTransforms();
            Press(tool);
            Release(tool);
        }

        [UnityTest] public IEnumerator ShovelRemovesSoilOnFourthHitAndAnimates()
        {
            Assert.That(player.Inventory.Add(shovel), Is.True);
            var soil = MakeTarget<BreakableSoil>();
            Assert.That(soil.Health, Is.EqualTo(4));
            for(int i=1;i<=3;i++)
            {
                Tap(shovel);
                Assert.That(soil.Health, Is.EqualTo(4-i));
                Assert.That(shovel.GetComponentInChildren<Animation>().isPlaying, Is.True);
                Assert.That(soil.transform.childCount, Is.Zero, "Soil must not create an X marker.");
                yield return new WaitForSeconds(.06f);
            }
            Tap(shovel);
            yield return null;
            Assert.That(soil == null, Is.True);
            Assert.That(player.Stamina.Current, Is.EqualTo(76));
        }

        [UnityTest] public IEnumerator ToolsRejectWrongMaterialAndRockWeakPointStillWorks()
        {
            player.Inventory.Add(pickaxe);
            player.Inventory.Add(shovel);
            var soil = MakeTarget<BreakableSoil>();
            Tap(pickaxe);
            Assert.That(soil.Health, Is.EqualTo(4));
            Object.Destroy(target);
            yield return new WaitForSeconds(.06f);
            var rock = MakeTarget<BreakableRock>();
            var marker = new GameObject("X").transform;
            marker.SetParent(rock.transform);marker.gameObject.SetActive(false);
            typeof(BreakableRock).GetField("marker", Private).SetValue(rock,marker);
            player.Inventory.Select(1);
            Tap(shovel);
            Assert.That(rock.Health, Is.EqualTo(8));
            Assert.That(marker.gameObject.activeSelf, Is.False);
            player.Inventory.Select(-1);
            Tap(pickaxe);
            Assert.That(rock.Health, Is.EqualTo(7));
            Assert.That(marker.gameObject.activeSelf, Is.True);
            var oldPoint = marker.position;
            view.transform.LookAt(oldPoint);
            yield return new WaitForSeconds(.06f);
            Tap(pickaxe);
            Assert.That(rock.Health, Is.EqualTo(5));
            Assert.That(Vector3.Distance(oldPoint,marker.position), Is.GreaterThan(.17f));
        }

        [UnityTest] public IEnumerator MenuStopsHeldDiggingAndInsufficientStaminaBlocksUse()
        {
            player.Inventory.Add(shovel);
            player.Inventory.Add(pickaxe);
            var soil = MakeTarget<BreakableSoil>();
            Press(shovel);
            Assert.That(soil.Health, Is.EqualTo(3));
            float deadline = Time.time + 1;
            while(soil.Health == 3 && Time.time < deadline) yield return null;
            Assert.That(soil.Health, Is.EqualTo(2), "Holding the input must repeat digging.");
            player.Controls.SetMenuOpen(true);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(soil.Health, Is.EqualTo(2));
            Focus();
            var animation = shovel.GetComponentInChildren<Animation>();
            animation[animation.clip.name].time = .22f;
            animation.Sample();
            Assert.That(animation.transform.localPosition.sqrMagnitude, Is.GreaterThan(.001f));
            player.Inventory.Select(1);
            Assert.That(animation.transform.localPosition, Is.EqualTo(Vector3.zero), "Switching slots must reset an interrupted digging pose.");
            player.Inventory.Select(-1);
            player.Stamina.Consume(player.Stamina.Current-5);
            Press(shovel);
            yield return new WaitForSeconds(.1f);
            Assert.That(soil.Health, Is.EqualTo(2));
            Assert.That(player.Stamina.Current, Is.EqualTo(5));
        }

        [UnityTest] public IEnumerator DiggingCannotReachThroughWallsOrBeyondRange()
        {
            player.Inventory.Add(shovel);
            var soil = MakeTarget<BreakableSoil>(4);
            Tap(shovel);
            Assert.That(soil.Health, Is.EqualTo(4));
            yield return new WaitForSeconds(.06f);
            target.transform.position = view.transform.position + view.transform.forward * 2;
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.localScale = Vector3.one*.4f;
            wall.transform.position = view.transform.position + view.transform.forward;
            Tap(shovel);
            Assert.That(soil.Health, Is.EqualTo(4));
        }
    }
}
