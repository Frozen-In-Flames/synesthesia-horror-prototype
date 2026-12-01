using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SynesthesiaVR;

namespace SynesthesiaDemo.Tests
{
    /// <summary>
    /// EditMode tests for Aries's SoundBus, using only its public API
    /// (Emit / OnSound / the SoundEvent struct) exactly as it stands.
    /// SoundBus is static, so every test unsubscribes in TearDown to keep
    /// listeners from leaking between tests.
    /// </summary>
    public class SoundBusEditModeTests
    {
        readonly List<SoundEvent> received = new List<SoundEvent>();
        System.Action<SoundEvent> listener;

        [SetUp]
        public void SetUp()
        {
            received.Clear();
            listener = e => received.Add(e);
            SoundBus.OnSound += listener;
        }

        [TearDown]
        public void TearDown()
        {
            SoundBus.OnSound -= listener;
        }

        [Test]
        public void Emit_DeliversEventWithFieldsIntact()
        {
            SoundBus.Emit(new Vector3(1f, 2f, 3f), 0.5f, 440f, SoundSource.Impact);

            Assert.AreEqual(1, received.Count);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), received[0].Position);
            Assert.AreEqual(0.5f, received[0].Loudness, 1e-6f);
            Assert.AreEqual(440f, received[0].PitchHz, 1e-6f);
            Assert.AreEqual(SoundSource.Impact, received[0].Source);
        }

        [Test]
        public void Emit_ClampsLoudnessIntoUnitRange()
        {
            SoundBus.Emit(Vector3.zero, 1.7f, 100f, SoundSource.Player);
            SoundBus.Emit(Vector3.zero, -0.5f, 100f, SoundSource.Player);

            Assert.AreEqual(2, received.Count);
            Assert.AreEqual(1f, received[0].Loudness, 1e-6f, "loudness above 1 must clamp to 1");
            Assert.AreEqual(0f, received[1].Loudness, 1e-6f, "loudness below 0 must clamp to 0");
        }

        [Test]
        public void Emit_WithNoSubscribers_DoesNotThrow()
        {
            SoundBus.OnSound -= listener;   // now nobody is listening
            Assert.DoesNotThrow(() => SoundBus.Emit(Vector3.zero, 1f, 60f, SoundSource.Environment));
            SoundBus.OnSound += listener;   // restore for TearDown bookkeeping
        }

        [Test]
        public void UnsubscribedListener_StopsReceiving()
        {
            SoundBus.OnSound -= listener;
            SoundBus.Emit(Vector3.zero, 0.8f, 200f, SoundSource.Footstep);
            Assert.AreEqual(0, received.Count);
            SoundBus.OnSound += listener;   // restore for TearDown bookkeeping
        }

        [Test]
        public void MultipleSubscribers_AllReceive()
        {
            var second = new List<SoundEvent>();
            System.Action<SoundEvent> other = e => second.Add(e);
            SoundBus.OnSound += other;
            try
            {
                SoundBus.Emit(new Vector3(4f, 0f, -2f), 0.3f, 900f, SoundSource.Voice);
                Assert.AreEqual(1, received.Count);
                Assert.AreEqual(1, second.Count);
                Assert.AreEqual(received[0].PitchHz, second[0].PitchHz);
            }
            finally
            {
                SoundBus.OnSound -= other;
            }
        }
    }
}
