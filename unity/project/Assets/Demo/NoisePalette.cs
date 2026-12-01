using UnityEngine;

namespace SynesthesiaDemo
{
    /// <summary>
    /// Pitch-to-color mapping for the demo HUD. This deliberately mirrors the
    /// mapping SynesthesiaPulseManager applies to the world: pitch on a log
    /// scale between 80 Hz and 2500 Hz, colored by the same gradient keys as
    /// SynesthesiaPulseManager.DefaultGradient() in Aries's code, so a sound's
    /// HUD chip has the same color as the wave it paints on the surfaces.
    /// If the pulse manager's serialized gradient is changed in the Inspector,
    /// this HUD mirror does not follow it; the defaults are what the demo ships.
    /// </summary>
    public static class NoisePalette
    {
        public const float LowPitchHz = 80f;
        public const float HighPitchHz = 2500f;

        // Same keys as SynesthesiaPulseManager.DefaultGradient().
        static readonly GradientColorKey[] Keys =
        {
            new GradientColorKey(new Color(0.35f, 0.10f, 0.80f), 0.00f),   // sub-bass: violet
            new GradientColorKey(new Color(0.85f, 0.10f, 0.35f), 0.20f),   // low: crimson
            new GradientColorKey(new Color(1.00f, 0.45f, 0.10f), 0.40f),   // low-mid: orange
            new GradientColorKey(new Color(0.95f, 0.90f, 0.30f), 0.60f),   // mid: yellow
            new GradientColorKey(new Color(0.25f, 0.90f, 0.65f), 0.80f),   // high-mid: aqua-green
            new GradientColorKey(new Color(0.70f, 0.90f, 1.00f), 1.00f),   // shriek: icy white-blue
        };

        static Gradient gradient;

        public static Color ColorForPitch(float pitchHz)
        {
            if (gradient == null)
            {
                gradient = new Gradient();
                gradient.SetKeys(Keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            }

            float t = Mathf.InverseLerp(
                Mathf.Log(LowPitchHz),
                Mathf.Log(HighPitchHz),
                Mathf.Log(Mathf.Max(pitchHz, 1f)));
            return gradient.Evaluate(t);
        }

        public static string LabelForSource(SynesthesiaVR.SoundSource source)
        {
            switch (source)
            {
                case SynesthesiaVR.SoundSource.Footstep: return "FOOTSTEP";
                case SynesthesiaVR.SoundSource.Voice: return "VOICE";
                case SynesthesiaVR.SoundSource.Impact: return "IMPACT";
                case SynesthesiaVR.SoundSource.Monster: return "MONSTER";
                case SynesthesiaVR.SoundSource.Player: return "PLAYER";
                case SynesthesiaVR.SoundSource.Environment: return "WORLD";
                default: return "SOUND";
            }
        }
    }
}
