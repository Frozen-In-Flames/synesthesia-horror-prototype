using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;
using SynesthesiaVR;

namespace SynesthesiaDemo.Tests
{
    /// <summary>
    /// PlayMode tests for Aries's MonsterHearing, driven through his public
    /// surface only: SoundBus.Emit to make sounds, and the onCaughtPlayer
    /// UnityEvent plus object positions to observe results. His serialized
    /// hearing defaults are the ones under test (hearingRange 16,
    /// hearThreshold 0.1, catchDistance 1): a sound's effective loudness at
    /// the monster is loudness * (1 - distance / 16), and anything under 0.1
    /// must be ignored.
    ///
    /// The arena is built at runtime: a floor, a NavMesh baked by a
    /// NavMeshSurface, a capsule monster and a bare head transform. The
    /// catch test is the Nov 29, 2026 editor proof encoded as a test: a
    /// loud impact at the frozen player's feet, repeated, ends in a catch.
    /// </summary>
    public class MonsterHearingPlayModeTests
    {
        static readonly Vector3 MonsterPos = new Vector3(-6f, 1f, 0f);
        static readonly Vector3 PlayerPos = new Vector3(5f, 1.6f, 0f);
        static readonly Vector3 PlayerFeet = new Vector3(5f, 0f, 0f);

        GameObject monster;
        NavMeshAgent agent;
        MonsterHearing hearing;
        Transform head;
        bool caught;

        IEnumerator BuildArena()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "ArenaFloor";
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(26f, 0.2f, 26f);

            var navGo = new GameObject("ArenaNav");
            var surface = navGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.layerMask = ~0;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            yield return null;
            yield return null;

            var headGo = new GameObject("PlayerHead");
            headGo.transform.position = PlayerPos;
            head = headGo.transform;

            monster = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            monster.name = "Monster";
            monster.transform.position = MonsterPos;
            agent = monster.AddComponent<NavMeshAgent>();
            agent.radius = 0.5f;
            agent.height = 2f;
            agent.stoppingDistance = 0.3f;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;

            hearing = monster.AddComponent<MonsterHearing>();
            // His 'player' field is serialized and private; the scene
            // builders wire it through SerializedObject, the tests use
            // reflection on the same field. His file is not modified.
            typeof(MonsterHearing)
                .GetField("player", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(hearing, head);
            caught = false;
            hearing.onCaughtPlayer.AddListener(() => caught = true);

            yield return null;

            // The monster must be live on the NavMesh before any sound is made,
            // or MonsterHearing disables itself in Start (by design).
            float waited = 0f;
            while (!agent.isOnNavMesh && waited < 5f)
            {
                agent.Warp(MonsterPos);
                yield return null;
                waited += Time.deltaTime;
            }
            Assert.IsTrue(agent.isOnNavMesh, "monster never landed on the NavMesh");
            Assert.IsTrue(hearing.enabled, "MonsterHearing disabled itself; arena setup is wrong");
        }

        float MonsterToPlayerDistance()
        {
            Vector3 a = monster.transform.position; a.y = 0f;
            Vector3 b = PlayerFeet;
            return Vector3.Distance(a, b);
        }

        [UnityTest]
        public IEnumerator CatchLoop_LoudImpactAtPlayerFeet_MonsterCatchesPlayer()
        {
            yield return BuildArena();

            // A loudness-1 impact at the player's feet arrives at the monster
            // (11 m away) at 1 * (1 - 11/16) = 0.31, well over the 0.1
            // threshold. Repeated, so the investigation never goes stale:
            // this is the Nov 29 manual proof, encoded.
            float elapsed = 0f;
            float nextEmit = 0f;
            while (!caught && elapsed < 45f)
            {
                if (elapsed >= nextEmit)
                {
                    SoundBus.Emit(PlayerFeet, 1f, 400f, SoundSource.Impact);
                    nextEmit = elapsed + 1.5f;
                }
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.IsTrue(caught,
                $"monster did not catch the player within 45 s (final distance {MonsterToPlayerDistance():F2} m)");
        }

        [UnityTest]
        public IEnumerator QuietSound_BelowHearingThreshold_IsIgnored()
        {
            yield return BuildArena();

            // Loudness 0.2 at 11 m arrives at 0.2 * (1 - 11/16) = 0.0625,
            // below the 0.1 threshold: the monster must not investigate.
            SoundBus.Emit(PlayerFeet, 0.2f, 400f, SoundSource.Impact);

            float elapsed = 0f;
            while (elapsed < 6f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.IsFalse(caught, "monster caught the player after a sound it should not have heard");
            Assert.Greater(MonsterToPlayerDistance(), 5f,
                "monster closed on a sound below its hearing threshold");
        }

        [UnityTest]
        public IEnumerator MonsterSourceSound_IsIgnored_EvenAtFullLoudness()
        {
            yield return BuildArena();

            // MonsterHearing ignores its own species: a loudness-1 event
            // tagged Monster at the player's feet must not draw it in.
            SoundBus.Emit(PlayerFeet, 1f, 70f, SoundSource.Monster);

            float elapsed = 0f;
            while (elapsed < 5f)
            {
                yield return null;
                elapsed += Time.deltaTime;
            }

            Assert.IsFalse(caught, "monster reacted to a Monster-source sound");
            Assert.Greater(MonsterToPlayerDistance(), 5f,
                "monster closed on a Monster-source sound it should ignore");
        }

        [UnityTest]
        public IEnumerator SoundBus_InPlayMode_EmitReachesSubscriber()
        {
            int count = 0;
            System.Action<SoundEvent> listener = e => count++;
            SoundBus.OnSound += listener;
            try
            {
                yield return null;
                SoundBus.Emit(Vector3.zero, 0.5f, 300f, SoundSource.Footstep);
                Assert.AreEqual(1, count);
            }
            finally
            {
                SoundBus.OnSound -= listener;
            }
        }
    }
}
