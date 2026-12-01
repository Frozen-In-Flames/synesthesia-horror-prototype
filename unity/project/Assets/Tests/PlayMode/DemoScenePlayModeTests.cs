using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using SynesthesiaVR;

namespace SynesthesiaDemo.Tests
{
    /// <summary>
    /// PlayMode tests against the shipped DemoScene (built by
    /// Assets/Editor/DemoSceneBuilder.cs and listed in Build Settings).
    /// They prove the demo loop end to end, through Aries's real components:
    /// the quiet exit wins without a single loud sound, and a loud impact at
    /// the player's feet gets the player caught, with DemoGame recording
    /// both outcomes.
    /// </summary>
    public class DemoScenePlayModeTests
    {
        IEnumerator LoadDemo()
        {
            var op = SceneManager.LoadSceneAsync("DemoScene");
            while (!op.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuietExit_TeleportInAndStaySilent_Escapes()
        {
            yield return LoadDemo();

            var game = Object.FindFirstObjectByType<DemoGame>();
            Assert.IsNotNull(game, "DemoGame not found in DemoScene");
            var hearing = Object.FindFirstObjectByType<MonsterHearing>();
            Assert.IsNotNull(hearing, "MonsterHearing not found in DemoScene");

            // Park the monster in the far corner so its wander cannot reach
            // the exit during the 3 s hold. This is test setup, done through
            // the NavMeshAgent's public Warp.
            var agent = hearing.GetComponent<NavMeshAgent>();
            float waited = 0f;
            while (!agent.isOnNavMesh && waited < 5f)
            {
                yield return null;
                waited += Time.deltaTime;
            }
            Assert.IsTrue(agent.isOnNavMesh, "demo monster never landed on the NavMesh");
            agent.Warp(new Vector3(-7f, 1f, -5f));

            // Teleport the player into the exit zone. PlayerFootsteps treats
            // a jump of more than 0.5 m in a frame as a teleport and stays
            // silent, so this move makes no sound in his system either.
            // (7, 0, 0) is the exit pad position DemoSceneBuilder builds at;
            // it is repeated here because a PlayMode test assembly cannot
            // reference the editor-only builder class.
            var rig = GameObject.Find("Player");
            Assert.IsNotNull(rig, "Player rig not found in DemoScene");
            rig.transform.position = new Vector3(7.0f, 0f, 0f);

            float elapsed = 0f;
            while (game.State == DemoGameState.Playing && elapsed < 12f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.AreEqual(DemoGameState.Escaped, game.State,
                $"quiet exit did not complete within 12 s (state {game.State}, loudest player sound {game.LoudestPlayerSound:F2})");
            Assert.LessOrEqual(game.LoudestPlayerSound, game.QuietThreshold,
                "the player escaped despite making a loud sound; the quiet rule is not being enforced");
        }

        [UnityTest]
        public IEnumerator LoudImpactAtFeet_InDemoScene_GetsPlayerCaught()
        {
            yield return LoadDemo();

            var game = Object.FindFirstObjectByType<DemoGame>();
            Assert.IsNotNull(game, "DemoGame not found in DemoScene");
            var rig = GameObject.Find("Player");
            Assert.IsNotNull(rig, "Player rig not found in DemoScene");
            Vector3 feet = new Vector3(rig.transform.position.x, 0f, rig.transform.position.z);

            // Player start (-6.5, 4.5) to monster start (2, -3) is about
            // 11.3 m, so a loudness-1 impact arrives at about 0.29, over the
            // monster's 0.1 threshold. Repeated so the hunt stays fresh.
            float elapsed = 0f;
            float nextEmit = 0f;
            while (game.State == DemoGameState.Playing && elapsed < 45f)
            {
                if (elapsed >= nextEmit)
                {
                    SoundBus.Emit(feet, 1f, 400f, SoundSource.Impact);
                    nextEmit = elapsed + 1.5f;
                }
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.AreEqual(DemoGameState.Caught, game.State,
                $"demo loop did not end in a catch within 45 s (state {game.State})");
        }
    }
}
