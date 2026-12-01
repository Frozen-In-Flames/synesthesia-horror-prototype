using UnityEngine;
using UnityEngine.SceneManagement;
using SynesthesiaVR;

namespace SynesthesiaDemo
{
    public enum DemoGameState { Playing, Caught, Escaped }

    /// <summary>
    /// The demo's game loop, built entirely on Aries's system:
    ///  - LOSE: MonsterHearing catches the player and fires its
    ///    onCaughtPlayer event, which the scene builder wires to
    ///    OnPlayerCaught here.
    ///  - WIN: the quiet exit. Stand in the ExitZone and fill the hold timer
    ///    without making a sound louder than the quiet threshold. Every
    ///    player-caused SoundBus event (anything not sourced from the
    ///    monster) is watched: a loud one resets the timer to zero, which is
    ///    the whole game in one rule, because the monster hunts the same
    ///    sounds the timer fears.
    ///  - RESTART: R reloads the scene, from any state.
    /// It also keeps the run's noise stats (how many sounds you made, and the
    /// loudest) for the end screen and the HUD.
    /// </summary>
    public class DemoGame : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] ExitZone exitZone;
        [SerializeField] Behaviour playerController;   // disabled when the game ends

        [Header("Quiet exit")]
        [Tooltip("Player-caused sounds at or below this loudness do not reset the exit timer.")]
        [SerializeField] float quietThreshold = 0.25f;
        [SerializeField] float exitHoldSeconds = 3f;

        public DemoGameState State { get; private set; } = DemoGameState.Playing;
        public float Elapsed { get; private set; }
        public float ExitProgress01 { get; private set; }
        public float QuietThreshold => quietThreshold;
        public float ExitHoldSeconds => exitHoldSeconds;
        public ExitZone ExitZone => exitZone;

        // Noise stats for the run.
        public int PlayerSoundCount { get; private set; }
        public float LoudestPlayerSound { get; private set; }
        public float LastPlayerLoudness { get; private set; }
        public float LastPlayerSoundAge { get; private set; } = float.MaxValue;
        public SoundEvent LastPlayerEvent { get; private set; }
        public bool HasPlayerEvent { get; private set; }

        float exitTimer;

        void OnEnable() => SoundBus.OnSound += OnSound;
        void OnDisable() => SoundBus.OnSound -= OnSound;

        void OnSound(SoundEvent e)
        {
            if (e.Source == SoundSource.Monster) return;   // the monster's own noise is not the player's
            PlayerSoundCount++;
            LoudestPlayerSound = Mathf.Max(LoudestPlayerSound, e.Loudness);
            LastPlayerLoudness = e.Loudness;
            LastPlayerSoundAge = 0f;
            LastPlayerEvent = e;
            HasPlayerEvent = true;

            if (State == DemoGameState.Playing && e.Loudness > quietThreshold)
                exitTimer = 0f;   // a loud sound slams the exit shut again
        }

        void Update()
        {
            LastPlayerSoundAge += Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.R))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return;
            }

            if (State != DemoGameState.Playing) return;

            Elapsed += Time.deltaTime;

            if (exitZone && exitZone.PlayerInside)
            {
                exitTimer += Time.deltaTime;
                if (exitTimer >= exitHoldSeconds)
                {
                    State = DemoGameState.Escaped;
                    ExitProgress01 = 1f;
                    EndGame();
                    return;
                }
            }
            else
            {
                exitTimer = 0f;
            }
            ExitProgress01 = exitHoldSeconds > 0f ? exitTimer / exitHoldSeconds : 0f;
        }

        /// <summary>Wired to MonsterHearing.onCaughtPlayer by the scene builder.</summary>
        public void OnPlayerCaught()
        {
            if (State != DemoGameState.Playing) return;
            State = DemoGameState.Caught;
            EndGame();
        }

        void EndGame()
        {
            if (playerController) playerController.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
