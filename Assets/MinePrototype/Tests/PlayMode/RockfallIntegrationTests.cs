using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MinePrototype.Tests
{
    public sealed class RockfallIntegrationTests
    {
        Player player;
        RockfallHazard rock;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static T Read<T>(object target, string field) => (T)target.GetType().GetField(field, Private).GetValue(target);

        [UnitySetUp] public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("MinePrototype");
            yield return null;
            player = Player.Instance;
            player.Controls.enabled = false;
            player.Controls.SetMenuOpen(false);
            player.Controls.SendMessage("OnApplicationFocus", true);
            rock = Object.FindObjectsByType<RockfallHazard>(FindObjectsSortMode.None).OrderBy(x => x.transform.position.z).First();
            foreach (var other in Object.FindObjectsByType<RockfallHazard>(FindObjectsSortMode.None))
                if (other != rock) other.gameObject.SetActive(false);
            Assert.That(rock.HasTriggered, Is.False);
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            if (player != null) player.Controls.SetMenuOpen(false);
            Time.timeScale = 1;
            yield return null;
        }

        void StandUnderRock()
        {
            var point = rock.transform.position;
            player.Movement.Teleport(new Vector3(point.x, 1.1f, point.z));
            Physics.SyncTransforms();
        }

        IEnumerator WaitForImpact(float seconds = 4)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (rock != null && !Read<bool>(rock, "spent") && Time.realtimeSinceStartup < deadline)
            {
                player.Movement.Move(Vector2.zero, false, false, Time.deltaTime);
                yield return null;
            }
            Assert.That(rock != null && Read<bool>(rock, "spent"), Is.True, "Rock did not collide before the deadline.");
        }

        [UnityTest] public IEnumerator FallingRockHitsCharacterControllerOnceAndPlaysSavedFeedback()
        {
            rock.GetType().GetField("destroyAfterImpact", Private).SetValue(rock, false);
            StandUnderRock();
            yield return WaitForImpact();
            Assert.That(player.Stamina.Maximum, Is.EqualTo(80), "CharacterController must receive the rockfall hit.");
            var feedback = player.GetComponent<DamageFeedback>();
            var image = Read<Image>(feedback, "vignette");
            var audio = Read<AudioSource>(feedback, "impactAudio");
            Assert.That(image.color.a, Is.GreaterThan(0));
            Assert.That(image.raycastTarget, Is.False);
            Assert.That(audio.clip.length, Is.EqualTo(.42f).Within(.001f));
            Assert.That(audio.isPlaying, Is.True);
            Assert.That(rock.GetComponent<Rigidbody>().isKinematic, Is.True);
            Assert.That(rock.GetComponent<Collider>().isTrigger, Is.True);
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(player.Stamina.Maximum, Is.EqualTo(80));
            Assert.That(image.color.a, Is.EqualTo(0).Within(.001f));
            Assert.That(Object.FindObjectsByType<DamageFeedback>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator DodgingTheWarningAvoidsDamage()
        {
            StandUnderRock();
            float deadline = Time.realtimeSinceStartup + 2;
            var warning = Read<GameObject>(rock, "warningIndicator");
            while (!warning.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(warning.activeSelf, Is.True);
            Assert.That(rock.IsFalling, Is.False);
            player.Movement.Teleport(player.transform.position + Vector3.right * 6);
            yield return WaitForImpact();
            Assert.That(player.Stamina.Maximum, Is.EqualTo(100));
            Assert.That(warning.activeSelf, Is.False);
        }

        [UnityTest] public IEnumerator PauseStopsTheWarningAndMenuBlocksNewTriggers()
        {
            StandUnderRock();
            player.Controls.SetMenuOpen(true);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(rock.HasTriggered, Is.False);
            player.Controls.SetMenuOpen(false);
            float deadline = Time.realtimeSinceStartup + 2;
            while (!rock.HasTriggered && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(rock.HasTriggered, Is.True);
            player.Controls.SetMenuOpen(true);
            float remaining = Read<float>(rock, "warningRemaining");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(Read<float>(rock, "warningRemaining"), Is.EqualTo(remaining));
            Assert.That(rock.IsFalling, Is.False);
            player.Controls.SetMenuOpen(false);
            yield return WaitForImpact();
            Assert.That(player.Stamina.Maximum, Is.EqualTo(80));
        }

        [UnityTest] public IEnumerator IntegratedMapsUseTheSameDamageAndSavedHud()
        {
            foreach (var scene in new[] { "map-1", "map-2", "map-3", "gate" })
            {
                yield return SceneManager.LoadSceneAsync(scene);
                yield return null;
                player = Player.Instance;
                player.Controls.enabled = false;
                player.Controls.SetMenuOpen(false);
                player.Controls.SendMessage("OnApplicationFocus", true);
                var hazards = Object.FindObjectsByType<RockfallHazard>(FindObjectsSortMode.None);
                Assert.That(hazards.Length, Is.GreaterThan(0), scene);
                Assert.That(hazards.All(x => !x.HasTriggered), Is.True, scene + " spawn safety");
                Assert.That(player.GetComponents<DamageFeedback>().Length, Is.EqualTo(1), scene);
                rock = hazards[0];
                foreach (var other in hazards) if (other != rock) other.gameObject.SetActive(false);
                var warning = Read<GameObject>(rock, "warningIndicator");
                player.Movement.Teleport(warning.transform.position + Vector3.up * 1.075f);
                Physics.SyncTransforms();
                yield return WaitForImpact();
                Assert.That(player.Stamina.Maximum, Is.EqualTo(80), scene + " physical hit");
                var image = Read<Image>(player.GetComponent<DamageFeedback>(), "vignette");
                Assert.That(image.color.a, Is.GreaterThan(0), scene);
                Assert.That(image.raycastTarget, Is.False, scene);
            }
        }

        [UnityTest] public IEnumerator CeilingGeometryBlocksAHit()
        {
            StandUnderRock();
            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.transform.position = new Vector3(rock.transform.position.x, 2.65f, rock.transform.position.z);
            blocker.transform.localScale = new Vector3(2, .2f, 2);
            Physics.SyncTransforms();
            yield return WaitForImpact();
            Assert.That(player.Stamina.Maximum, Is.EqualTo(100));
            Object.Destroy(blocker);
        }
    }
}
