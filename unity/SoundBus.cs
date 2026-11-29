using System;
using UnityEngine;

namespace SynesthesiaVR
{
    public enum SoundSource { Player, Voice, Footstep, Impact, Monster, Environment }

    /// <summary>
    /// One thing that made noise. The SAME event drives what the player SEES
    /// (SynesthesiaPulseManager) and what the monster HEARS (MonsterHearing).
    /// </summary>
    public readonly struct SoundEvent
    {
        public readonly Vector3 Position;
        public readonly float Loudness;      // 0..1
        public readonly float PitchHz;       // rough dominant frequency: decides color and pattern
        public readonly SoundSource Source;

        public SoundEvent(Vector3 position, float loudness, float pitchHz, SoundSource source)
        {
            Position = position;
            Loudness = Mathf.Clamp01(loudness);
            PitchHz = pitchHz;
            Source = source;
        }
    }

    /// <summary>
    /// Anything that makes noise calls SoundBus.Emit(...).
    /// Anything that cares about noise subscribes to SoundBus.OnSound.
    /// </summary>
    public static class SoundBus
    {
        public static event Action<SoundEvent> OnSound;

        public static void Emit(Vector3 position, float loudness, float pitchHz, SoundSource source)
        {
            OnSound?.Invoke(new SoundEvent(position, loudness, pitchHz, source));
        }

        // Clears stale listeners when "Reload Domain" is disabled in Enter Play Mode settings.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => OnSound = null;
    }
}
