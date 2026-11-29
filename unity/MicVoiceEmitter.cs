using System.Collections;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace SynesthesiaVR
{
    /// <summary>
    /// Your real voice becomes sound in the game. A whisper is a faint ripple;
    /// a scream lights up the room - and the monster hears it.
    /// Headphones recommended, otherwise the game's own audio can feed back into the mic.
    /// </summary>
    public class MicVoiceEmitter : MonoBehaviour
    {
        [SerializeField] Transform head;
        [SerializeField] float noiseGate = 0.01f;      // RMS below this counts as silence
        [SerializeField] float sensitivity = 12f;      // raise this if your mic is quiet
        [SerializeField] float emitInterval = 0.2f;    // seconds between pulses while you make noise

        const int SampleRate = 16000;
        const int Window = 1024;                       // ~64 ms of audio per reading

        readonly float[] samples = new float[Window];
        AudioClip clip;
        float nextEmit;

        void Awake()
        {
            if (!head && Camera.main) head = Camera.main.transform;
        }

        IEnumerator Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Quest asks the player for permission the first time.
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Permission.RequestUserPermission(Permission.Microphone);
                float waited = 0f;
                while (!Permission.HasUserAuthorizedPermission(Permission.Microphone) && waited < 20f)
                {
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
#endif
            if (Microphone.devices.Length == 0)
            {
                Debug.LogWarning("MicVoiceEmitter: no microphone found.");
                yield break;
            }

            clip = Microphone.Start(null, true, 1, SampleRate);
        }

        void Update()
        {
            if (clip == null || Time.time < nextEmit) return;

            int start = Microphone.GetPosition(null) - Window;
            if (start < 0) return;                     // not enough audio recorded yet
            clip.GetData(samples, start);

            float sumSquares = 0f;
            int crossings = 0;
            for (int i = 0; i < Window; i++)
            {
                sumSquares += samples[i] * samples[i];
                if (i > 0 && (samples[i] >= 0f) != (samples[i - 1] >= 0f)) crossings++;
            }

            float rms = Mathf.Sqrt(sumSquares / Window);
            if (rms < noiseGate) return;

            // Zero-crossing rate: hissy/shrill sounds cross zero more often.
            // A cheap stand-in for pitch (swap in autocorrelation or FFT later if you want accuracy).
            float pitchHz = crossings * 0.5f * SampleRate / Window;
            float loudness = Mathf.Clamp01((rms - noiseGate) * sensitivity);

            Vector3 mouth = head.position + head.forward * 0.1f + Vector3.down * 0.1f;
            SoundBus.Emit(mouth, loudness, pitchHz, SoundSource.Voice);
            nextEmit = Time.time + emitInterval;
        }

        void OnDestroy()
        {
            if (clip != null) Microphone.End(null);
        }
    }
}
