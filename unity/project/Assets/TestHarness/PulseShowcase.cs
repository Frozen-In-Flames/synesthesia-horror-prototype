// PulseShowcase.cs — TEST DRIVER ONLY. Not game code, not one of Aries's files.
// In Play mode it fires a deterministic sequence of sounds through his real
// SoundBus.Emit(...) so the SynesthesiaPulseManager + SoundSurface.shader and
// MonsterHearing can be proven end to end in the editor (a plain camera stands
// in for the XR Origin; there is no headset or mic in this environment).
// Each scripted sound is ALSO synthesized as real audio and played through an
// AudioSource at the same position and moment as its Emit; the exact clips are
// exported to Shots/audio/*.wav so the published video's audio track can be
// post-mixed from the same sounds at the logged timestamps (disclosed as such).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using SynesthesiaVR;

public class PulseShowcase : MonoBehaviour
{
    [Header("Wired by TestSceneBuilder")]
    public Transform monster;
    public Transform playerHead;

    const float SampleRate = 44100f;

    string rootDir, shotsDir, audioDir, logPath, emitsPath, donePath;
    float t0;
    bool started, finished, caught;
    float caughtAt = -1f, finishAt = -1f;
    int stepIndex;
    float nextStepAt;
    float nextTelemetryAt = 2f;
    bool secondImpactDone;

    readonly List<(float at, string file)> shotSchedule = new List<(float, string)>();
    int shotIndex;

    AudioClip rumbleClip, tapClip, shriekClip, thudClip;

    static string F(float v) => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

    void Log(string msg)
    {
        string line = $"[{DateTime.UtcNow:o}] t={F(Time.time - t0)} {msg}";
        try { File.AppendAllText(logPath, line + "\n"); } catch { /* never break the run for logging */ }
        Debug.Log("[Showcase] " + msg);
    }

    void Start()
    {
        rootDir = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        shotsDir = Path.Combine(rootDir, "Shots");
        audioDir = Path.Combine(shotsDir, "audio");
        Directory.CreateDirectory(audioDir);
        logPath = Path.Combine(rootDir, "showcase-log.txt");
        emitsPath = Path.Combine(rootDir, "showcase-emits.txt");
        donePath = Path.Combine(rootDir, "showcase-done.txt");

        t0 = Time.time;
        started = true;

        rumbleClip = MakeRumble();
        tapClip = MakeTap();
        shriekClip = MakeShriek();
        thudClip = MakeThud();
        ExportWav(rumbleClip, Path.Combine(audioDir, "rumble.wav"));
        ExportWav(tapClip, Path.Combine(audioDir, "tap.wav"));
        ExportWav(shriekClip, Path.Combine(audioDir, "shriek.wav"));
        ExportWav(thudClip, Path.Combine(audioDir, "thud.wav"));

        foreach (var s in new[] { 2.7f, 3.4f, 5.7f, 6.9f, 10.5f, 13.7f, 15.5f, 19.0f, 23.0f })
            shotSchedule.Add((s, Path.Combine(shotsDir, $"shot_{s:F1}.png")));

        Log("SHOWCASE START (player frozen at " + playerHead.position + ", monster at " + monster.position + ")");
    }

    // Wired to MonsterHearing.onCaughtPlayer by TestSceneBuilder.
    public void OnCaughtPlayer()
    {
        if (caught) return;
        caught = true;
        caughtAt = Time.time - t0;
        Log("CAUGHT by the monster at t=" + F(caughtAt));
    }

    void Emit(string kind, Vector3 pos, float loudness, float pitchHz, SoundSource src, AudioClip clip)
    {
        SoundBus.Emit(pos, loudness, pitchHz, src);
        if (clip != null) AudioSource.PlayClipAtPoint(clip, pos, loudness);
        string line = $"EMIT t={F(Time.time - t0)} rt={DateTime.UtcNow:o} kind={kind} " +
                      $"pos=({F(pos.x)},{F(pos.y)},{F(pos.z)}) loud={F(loudness)} pitch={F(pitchHz)} src={src}";
        try { File.AppendAllText(emitsPath, line + "\n"); } catch { }
        Log(line);
    }

    void Update()
    {
        if (!started || finished) return;
        float t = Time.time - t0;

        // ---- scripted sequence ----
        if (t >= 2.0f && stepIndex == 0)
        {
            stepIndex++;
            Emit("rumble", new Vector3(-6f, 0.6f, -4f), 1.0f, 60f, SoundSource.Environment, rumbleClip);
        }
        else if (stepIndex >= 1 && stepIndex <= 6 && t >= 5.0f + (stepIndex - 1) * 0.55f)
        {
            int i = stepIndex - 1;
            stepIndex++;
            Vector3 p = Vector3.Lerp(new Vector3(-4f, 0.15f, -3f), new Vector3(2f, 0.15f, 0.5f), i / 5f);
            Emit("footstep" + (i + 1), p, 0.55f, 150f, SoundSource.Footstep, tapClip);
        }
        else if (stepIndex == 7 && t >= 10.0f)
        {
            stepIndex++;
            Vector3 p = monster.position + new Vector3(1.2f, 1.2f, 0f);
            Emit("shriek", p, 0.28f, 2400f, SoundSource.Voice, shriekClip);
        }
        else if (stepIndex == 8 && t >= 13.0f)
        {
            stepIndex++;
            Vector3 p = new Vector3(playerHead.position.x, 0.15f, playerHead.position.z);
            Emit("impact", p, 1.0f, 400f, SoundSource.Impact, thudClip);
        }

        if (!caught && !secondImpactDone && t >= 22.0f)
        {
            secondImpactDone = true;
            Vector3 p = new Vector3(playerHead.position.x, 0.15f, playerHead.position.z);
            Emit("impact2", p, 1.0f, 400f, SoundSource.Impact, thudClip);
        }

        // ---- telemetry ----
        if (t >= nextTelemetryAt)
        {
            nextTelemetryAt += 2f;
            float d = Vector3.Distance(monster.position, playerHead.position);
            Log($"TELEM dist={F(d)} monster=({F(monster.position.x)},{F(monster.position.z)}) caught={caught}");
        }

        // ---- screenshots ----
        if (shotIndex < shotSchedule.Count && t >= shotSchedule[shotIndex].at)
        {
            ScreenCapture.CaptureScreenshot(shotSchedule[shotIndex].file);
            shotIndex++;
        }

        // ---- finish ----
        if (caught && finishAt < 0f) finishAt = t + 2.5f;
        if ((finishAt > 0f && t >= finishAt) || t >= 34.0f)
        {
            finished = true;
            string done = $"DONE caught={caught} caughtAt={(caught ? F(caughtAt) : "-1")} endT={F(t)}";
            Log(done);
            try { File.WriteAllText(donePath, done + "\n"); } catch { }
        }
    }

    // ================= audio synthesis (test sounds, generated in code) =================

    static AudioClip MakeClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, (int)SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float[] Normalize(float[] d, float peak)
    {
        float max = 0f;
        foreach (var v in d) max = Mathf.Max(max, Mathf.Abs(v));
        if (max > 0f) { float s = peak / max; for (int i = 0; i < d.Length; i++) d[i] *= s; }
        return d;
    }

    // 55 Hz sine + lowpassed-noise swell, 1.8 s.
    AudioClip MakeRumble()
    {
        int n = (int)(SampleRate * 1.8f);
        var d = new float[n];
        var rng = new System.Random(1234);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / SampleRate;
            float env = Mathf.Min(1f, t / 0.25f) * Mathf.Exp(-t * 1.6f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += 0.06f * (noise - lp); // one-pole lowpass ~100 Hz
            d[i] = (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.8f + lp * 1.4f) * env;
        }
        return MakeClip("rumble", Normalize(d, 0.9f));
    }

    // 150 Hz tap, 0.14 s.
    AudioClip MakeTap()
    {
        int n = (int)(SampleRate * 0.14f);
        var d = new float[n];
        var rng = new System.Random(77);
        for (int i = 0; i < n; i++)
        {
            float t = i / SampleRate;
            float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 90f) * 0.35f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 150f * t) * Mathf.Exp(-t * 30f) + click;
        }
        return MakeClip("tap", Normalize(d, 0.85f));
    }

    // 1700 -> 2500 Hz sweep, 0.55 s.
    AudioClip MakeShriek()
    {
        int n = (int)(SampleRate * 0.55f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / SampleRate;
            float frac = t / 0.55f;
            float freq = Mathf.Lerp(1700f, 2500f, frac);
            phase += 2f * Mathf.PI * freq / SampleRate;
            float env = Mathf.Min(1f, t / 0.05f) * Mathf.Min(1f, (0.55f - t) / 0.1f);
            d[i] = Mathf.Sin(phase) * env;
        }
        return MakeClip("shriek", Normalize(d, 0.8f));
    }

    // 95 -> 55 Hz thud, 0.45 s.
    AudioClip MakeThud()
    {
        int n = (int)(SampleRate * 0.45f);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / SampleRate;
            float freq = Mathf.Lerp(95f, 55f, Mathf.Min(1f, t / 0.2f));
            phase += 2f * Mathf.PI * freq / SampleRate;
            d[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 9f);
        }
        return MakeClip("thud", Normalize(d, 0.9f));
    }

    static void ExportWav(AudioClip clip, string path)
    {
        var data = new float[clip.samples];
        clip.GetData(data, 0);
        using (var fs = new FileStream(path, FileMode.Create))
        using (var bw = new BinaryWriter(fs))
        {
            int byteRate = (int)SampleRate * 2;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + data.Length * 2);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            bw.Write(16); bw.Write((short)1); bw.Write((short)1);
            bw.Write((int)SampleRate); bw.Write(byteRate);
            bw.Write((short)2); bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(data.Length * 2);
            foreach (var v in data)
                bw.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }
    }
}
