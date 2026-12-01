using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SynesthesiaVR;

namespace SynesthesiaDemo
{
    /// <summary>
    /// The demo HUD: makes the synesthesia legible to a player who cannot yet
    /// read the waves on the walls. It subscribes to the same SoundBus as
    /// everything else and shows:
    ///  - a feed of the most recent sounds, each chip colored with the same
    ///    pitch-to-color mapping the surfaces use (see NoisePalette), so the
    ///    player learns "crimson means footsteps, violet means the monster";
    ///  - a "your last noise" bar: how loud the last sound you caused was,
    ///    decaying over two seconds;
    ///  - the quiet-exit progress while you stand in the exit zone;
    ///  - the objective, and the caught / escaped banners with run stats.
    /// All of the UI is built in code so the scene builder only has to drop
    /// this component on a Canvas.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class NoiseMeterHUD : MonoBehaviour
    {
        [SerializeField] DemoGame game;

        const int FeedRows = 6;
        const float FeedLifetime = 6f;

        struct FeedEntry
        {
            public SoundEvent Event;
            public float At;
        }

        readonly List<FeedEntry> feed = new List<FeedEntry>();

        Font font;
        Text objectiveText, statusText, noiseLabel, noisePercent, exitLabel, bannerTitle, bannerSub;
        Image noiseFill, exitFill;
        GameObject exitGroup, bannerGroup;
        readonly Image[] rowChips = new Image[FeedRows];
        readonly Text[] rowTexts = new Text[FeedRows];
        CanvasGroup[] rowGroups = new CanvasGroup[FeedRows];

        void OnEnable() => SoundBus.OnSound += OnSound;
        void OnDisable() => SoundBus.OnSound -= OnSound;

        void OnSound(SoundEvent e)
        {
            feed.Insert(0, new FeedEntry { Event = e, At = Time.time });
            if (feed.Count > FeedRows) feed.RemoveAt(feed.Count - 1);
        }

        void Awake()
        {
            if (!game) game = FindFirstObjectByType<DemoGame>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUi();
        }

        void Update()
        {
            if (!game) return;

            // ---- objective / status line ----
            objectiveText.text = "Reach the east door. It only opens for the quiet: stand in the doorway " +
                                 "and make no loud sound. Throw something (F) to pull the monster away.";
            switch (game.State)
            {
                case DemoGameState.Playing:
                    statusText.text = game.ExitZone && game.ExitZone.PlayerInside
                        ? "The door is listening. Stay quiet."
                        : "It hunts what it hears. So do you: watch the colors.";
                    break;
                case DemoGameState.Caught: statusText.text = ""; break;
                case DemoGameState.Escaped: statusText.text = ""; break;
            }

            // ---- feed ----
            for (int i = 0; i < FeedRows; i++)
            {
                if (i < feed.Count)
                {
                    var entry = feed[i];
                    float age = Time.time - entry.At;
                    rowChips[i].gameObject.SetActive(true);
                    Color c = NoisePalette.ColorForPitch(entry.Event.PitchHz);
                    rowChips[i].color = c;
                    rowTexts[i].text = $"{NoisePalette.LabelForSource(entry.Event.Source)}  " +
                                       $"{Mathf.RoundToInt(entry.Event.Loudness * 100f)}%  " +
                                       $"{Mathf.RoundToInt(entry.Event.PitchHz)} Hz";
                    rowGroups[i].alpha = Mathf.Clamp01(1f - Mathf.Max(0f, age - (FeedLifetime - 2f)) / 2f);
                }
                else rowChips[i].gameObject.SetActive(false);
            }

            // ---- your last noise ----
            if (game.HasPlayerEvent)
            {
                float shown = game.LastPlayerLoudness * Mathf.Clamp01(1f - game.LastPlayerSoundAge / 2f);
                noiseFill.fillAmount = shown;
                noiseFill.color = NoisePalette.ColorForPitch(game.LastPlayerEvent.PitchHz);
                noisePercent.text = $"{Mathf.RoundToInt(game.LastPlayerLoudness * 100f)}%";
                noiseLabel.text = game.LastPlayerLoudness > game.QuietThreshold
                    ? "YOUR LAST NOISE (loud enough to slam the exit, and to be hunted)"
                    : "YOUR LAST NOISE (quiet)";
            }
            else
            {
                noiseFill.fillAmount = 0f;
                noisePercent.text = "0%";
                noiseLabel.text = "YOUR LAST NOISE";
            }

            // ---- exit progress ----
            bool inExit = game.State == DemoGameState.Playing && game.ExitZone && game.ExitZone.PlayerInside;
            exitGroup.SetActive(inExit);
            if (inExit)
            {
                exitFill.fillAmount = game.ExitProgress01;
                exitLabel.text = $"EXIT OPENING  {Mathf.RoundToInt(game.ExitProgress01 * 100f)}%";
            }

            // ---- banners ----
            bool over = game.State != DemoGameState.Playing;
            bannerGroup.SetActive(over);
            if (over)
            {
                if (game.State == DemoGameState.Caught)
                {
                    bannerTitle.text = "IT FOUND YOU";
                    bannerTitle.color = new Color(0.85f, 0.15f, 0.3f);
                }
                else
                {
                    bannerTitle.text = "YOU SLIPPED OUT";
                    bannerTitle.color = new Color(0.35f, 0.95f, 0.7f);
                }
                bannerSub.text = $"Time {game.Elapsed:F1}s   Sounds you made {game.PlayerSoundCount}   " +
                                 $"Loudest {Mathf.RoundToInt(game.LoudestPlayerSound * 100f)}%\nPress R to play again";
            }
        }

        // ================= UI construction =================

        Text MakeText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                      Vector2 offsetMin, Vector2 offsetMax, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        Image MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                        Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        void BuildUi()
        {
            var root = transform;

            objectiveText = MakeText("Objective", root,
                new Vector2(0f, 1f), new Vector2(0.55f, 1f), new Vector2(16f, -64f), new Vector2(0f, -12f),
                19, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.95f, 0.95f));

            statusText = MakeText("Status", root,
                new Vector2(0.25f, 1f), new Vector2(0.75f, 1f), new Vector2(0f, -52f), new Vector2(0f, -14f),
                22, TextAnchor.UpperCenter, new Color(1f, 0.95f, 0.8f, 0.95f));

            // Feed rows: left edge, stacked downward from below the objective.
            for (int i = 0; i < FeedRows; i++)
            {
                float top = -84f - i * 40f;
                var chip = MakePanel("FeedRow" + i, root,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, top - 32f), new Vector2(250f, top),
                    Color.white);
                rowChips[i] = chip;
                rowGroups[i] = chip.gameObject.AddComponent<CanvasGroup>();
                rowTexts[i] = MakeText("FeedText" + i, chip.transform,
                    Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-4f, 0f),
                    17, TextAnchor.MiddleLeft, Color.black);
            }

            // Your last noise: bottom center.
            noiseLabel = MakeText("NoiseLabel", root,
                new Vector2(0.35f, 0f), new Vector2(0.65f, 0f), new Vector2(0f, 44f), new Vector2(0f, 66f),
                16, TextAnchor.LowerCenter, new Color(0.85f, 0.85f, 0.9f, 0.9f));
            var noiseBg = MakePanel("NoiseBarBg", root,
                new Vector2(0.35f, 0f), new Vector2(0.65f, 0f), new Vector2(0f, 18f), new Vector2(0f, 40f),
                new Color(0f, 0f, 0f, 0.55f));
            noiseFill = MakePanel("NoiseBarFill", noiseBg.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            noiseFill.type = Image.Type.Filled;
            noiseFill.fillMethod = Image.FillMethod.Horizontal;
            noiseFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            noiseFill.fillAmount = 0f;
            noisePercent = MakeText("NoisePercent", root,
                new Vector2(0.65f, 0f), new Vector2(0.72f, 0f), new Vector2(6f, 16f), new Vector2(0f, 42f),
                18, TextAnchor.MiddleLeft, Color.white);

            // Exit progress: above the noise bar.
            exitGroup = new GameObject("ExitGroup");
            exitGroup.transform.SetParent(root, false);
            var exitRt = exitGroup.AddComponent<RectTransform>();
            exitRt.anchorMin = new Vector2(0.35f, 0f); exitRt.anchorMax = new Vector2(0.65f, 0f);
            exitRt.offsetMin = new Vector2(0f, 76f); exitRt.offsetMax = new Vector2(0f, 118f);
            exitLabel = MakeText("ExitLabel", exitGroup.transform,
                Vector2.zero, Vector2.one, new Vector2(0f, 20f), Vector2.zero,
                18, TextAnchor.LowerCenter, new Color(0.6f, 1f, 0.85f, 0.95f));
            var exitBg = MakePanel("ExitBarBg", exitGroup.transform,
                Vector2.zero, Vector2.one, new Vector2(0f, 0f), new Vector2(0f, 16f),
                new Color(0f, 0f, 0f, 0.55f));
            exitFill = MakePanel("ExitBarFill", exitBg.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.35f, 0.95f, 0.7f));
            exitFill.type = Image.Type.Filled;
            exitFill.fillMethod = Image.FillMethod.Horizontal;
            exitFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            exitFill.fillAmount = 0f;
            exitGroup.SetActive(false);

            // End-of-game banner: center.
            bannerGroup = new GameObject("Banner");
            bannerGroup.transform.SetParent(root, false);
            var bannerRt = bannerGroup.AddComponent<RectTransform>();
            bannerRt.anchorMin = Vector2.zero; bannerRt.anchorMax = Vector2.one;
            bannerRt.offsetMin = Vector2.zero; bannerRt.offsetMax = Vector2.zero;
            bannerTitle = MakeText("BannerTitle", bannerGroup.transform,
                new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.5f), new Vector2(0f, 0f), new Vector2(0f, 90f),
                64, TextAnchor.MiddleCenter, Color.white);
            bannerSub = MakeText("BannerSub", bannerGroup.transform,
                new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.5f), new Vector2(0f, -80f), new Vector2(0f, -6f),
                24, TextAnchor.MiddleCenter, new Color(0.9f, 0.9f, 0.95f, 0.95f));
            bannerGroup.SetActive(false);
        }
    }
}
