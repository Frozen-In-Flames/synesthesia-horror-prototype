using UnityEngine;

namespace SynesthesiaVR
{
    /// <summary>
    /// The chromesthesia engine. Turns every SoundBus event into an expanding wave of color that
    /// SoundSurface.shader paints onto the world. Everything not touched by a wave stays dark.
    /// Put ONE of these in the scene.
    ///
    /// Pitch -> look:  low rumble = thick, slow, violet/crimson bands
    ///                 high shriek = thin, fine, icy filigree
    /// Loudness -> how far the wave travels and how bright it is.
    /// </summary>
    [DisallowMultipleComponent]
    public class SynesthesiaPulseManager : MonoBehaviour
    {
        public const int MaxPulses = 12;   // keep in sync with MAX_PULSES in SoundSurface.shader

        [Header("Wave")]
        [SerializeField] float waveSpeed = 7f;            // m/s. Slower than real sound so you can watch it travel
        [SerializeField] float metersPerLoudness = 14f;   // how far a loudness-1 sound reaches
        [SerializeField] float minRadius = 1.5f;          // even a whisper reveals a little

        [Header("Pitch -> look")]
        [SerializeField] Gradient pitchToColor;           // left = low pitch, right = high pitch (log scale)
        [SerializeField] float lowPitchHz = 80f;
        [SerializeField] float highPitchHz = 2500f;
        [Tooltip("X = lowest pitch, Y = highest pitch. Rumbles are thick, shrieks are thin.")]
        [SerializeField] Vector2 ringWidth = new Vector2(0.45f, 0.08f);
        [Tooltip("X = lowest pitch, Y = highest pitch. Broad slow ripples vs. fine filigree.")]
        [SerializeField] Vector2 rippleFrequency = new Vector2(2f, 30f);
        [Tooltip("X = quietest sound, Y = loudest sound.")]
        [SerializeField] Vector2 intensityRange = new Vector2(0.5f, 1.4f);

        struct Pulse
        {
            public bool alive;
            public Vector3 origin;
            public float age, life, maxRadius, width, ripples, intensity;
            public Color color;
        }

        static readonly int OriginsId = Shader.PropertyToID("_SynOrigins");
        static readonly int ShapesId = Shader.PropertyToID("_SynShape");
        static readonly int ColorsId = Shader.PropertyToID("_SynColors");

        readonly Pulse[] pulses = new Pulse[MaxPulses];
        readonly Vector4[] origins = new Vector4[MaxPulses];   // xyz = origin, w = current radius
        readonly Vector4[] shapes = new Vector4[MaxPulses];    // x = ring width, y = ripple freq, z = fade, w = max radius
        readonly Vector4[] colors = new Vector4[MaxPulses];    // rgb = color, a = intensity (0 = slot unused)

        void Reset() => pitchToColor = DefaultGradient();

        void OnEnable()
        {
            SoundBus.OnSound += Spawn;
            Upload();
        }

        void OnDisable()
        {
            SoundBus.OnSound -= Spawn;
            for (int i = 0; i < MaxPulses; i++)
            {
                pulses[i].alive = false;
                colors[i] = Vector4.zero;
            }
            Upload();
        }

        void Spawn(SoundEvent e)
        {
            // Use a free slot if there is one, otherwise steal the pulse that is closest to dying.
            int slot = 0;
            float furthestAlong = -1f;
            for (int i = 0; i < MaxPulses; i++)
            {
                if (!pulses[i].alive) { slot = i; break; }

                float progress = pulses[i].age / pulses[i].life;
                if (progress > furthestAlong) { furthestAlong = progress; slot = i; }
            }

            // Pitch on a log scale (that's how we hear it): 0 = lowest, 1 = highest.
            float t = Mathf.InverseLerp(
                Mathf.Log(lowPitchHz),
                Mathf.Log(highPitchHz),
                Mathf.Log(Mathf.Max(e.PitchHz, 1f)));

            float radius = Mathf.Max(minRadius, e.Loudness * metersPerLoudness);

            Color c = pitchToColor.Evaluate(t);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.linear;

            pulses[slot] = new Pulse
            {
                alive = true,
                origin = e.Position,
                age = 0f,
                life = radius / waveSpeed,
                maxRadius = radius,
                width = Mathf.Lerp(ringWidth.x, ringWidth.y, t),
                ripples = Mathf.Lerp(rippleFrequency.x, rippleFrequency.y, t),
                intensity = Mathf.Lerp(intensityRange.x, intensityRange.y, e.Loudness),
                color = c
            };
        }

        void Update()
        {
            float dt = Time.deltaTime;

            for (int i = 0; i < MaxPulses; i++)
            {
                ref Pulse p = ref pulses[i];

                if (p.alive)
                {
                    p.age += dt;
                    if (p.age >= p.life) p.alive = false;
                }

                if (p.alive)
                {
                    float fade = 1f - p.age / p.life;
                    origins[i] = new Vector4(p.origin.x, p.origin.y, p.origin.z, p.age * waveSpeed);
                    shapes[i] = new Vector4(p.width, p.ripples, fade * fade, p.maxRadius);
                    colors[i] = new Vector4(p.color.r, p.color.g, p.color.b, p.intensity);
                }
                else
                {
                    colors[i] = Vector4.zero;   // intensity 0 = the shader skips this slot
                }
            }

            Upload();
        }

        void Upload()
        {
            Shader.SetGlobalVectorArray(OriginsId, origins);
            Shader.SetGlobalVectorArray(ShapesId, shapes);
            Shader.SetGlobalVectorArray(ColorsId, colors);
        }

        static Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.35f, 0.10f, 0.80f), 0.00f),   // sub-bass: violet (the monster lives here)
                    new GradientColorKey(new Color(0.85f, 0.10f, 0.35f), 0.20f),   // low: crimson
                    new GradientColorKey(new Color(1.00f, 0.45f, 0.10f), 0.40f),   // low-mid: orange
                    new GradientColorKey(new Color(0.95f, 0.90f, 0.30f), 0.60f),   // mid: yellow
                    new GradientColorKey(new Color(0.25f, 0.90f, 0.65f), 0.80f),   // high-mid: aqua-green
                    new GradientColorKey(new Color(0.70f, 0.90f, 1.00f), 1.00f),   // shriek: icy white-blue
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
