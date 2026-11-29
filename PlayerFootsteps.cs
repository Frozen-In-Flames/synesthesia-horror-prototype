using UnityEngine;

namespace SynesthesiaVR
{
    /// <summary>
    /// Makes the player audible. Each stride emits a sound: faster = louder,
    /// physically crouching = quieter. Works with any VR rig - it only needs the head transform.
    /// </summary>
    public class PlayerFootsteps : MonoBehaviour
    {
        [SerializeField] Transform head;               // the Main Camera inside your XR rig
        [SerializeField] Transform floorReference;     // XR Origin / rig root (its Y = floor). Optional
        [SerializeField] float standingHeight = 1.6f;  // head height above the floor when upright (meters)

        [Header("Stride")]
        [SerializeField] float strideLength = 0.75f;   // meters travelled per step
        [SerializeField] float minSpeed = 0.3f;        // slower than this = head sway, stay silent
        [SerializeField] float runSpeed = 3f;          // speed that counts as full-tilt

        [Header("Sound")]
        [Tooltip("X = slow creep, Y = running")]
        [SerializeField] Vector2 loudnessRange = new Vector2(0.15f, 0.8f);
        [SerializeField, Range(0.1f, 1f)] float crouchMultiplier = 0.35f;   // loudness when fully crouched
        [SerializeField] float pitchHz = 150f;

        Vector3 lastFlatPos;
        float travelled;

        void Awake()
        {
            if (!head && Camera.main) head = Camera.main.transform;
        }

        void Start() => lastFlatPos = Flat(head.position);

        void Update()
        {
            Vector3 flat = Flat(head.position);
            float moved = Vector3.Distance(flat, lastFlatPos);
            lastFlatPos = flat;

            if (moved > 0.5f) return;                       // teleport or rig snap: stay silent
            float speed = moved / Mathf.Max(Time.deltaTime, 0.0001f);
            if (speed < minSpeed) return;

            travelled += moved;
            if (travelled < strideLength) return;
            travelled = 0f;

            float floorY = floorReference ? floorReference.position.y : 0f;
            float upright = Mathf.InverseLerp(standingHeight * 0.55f, standingHeight, head.position.y - floorY);

            float loudness = Mathf.Lerp(loudnessRange.x, loudnessRange.y, Mathf.InverseLerp(minSpeed, runSpeed, speed))
                           * Mathf.Lerp(crouchMultiplier, 1f, upright);

            Vector3 feet = new Vector3(head.position.x, floorY, head.position.z);
            SoundBus.Emit(feet, loudness, pitchHz * Random.Range(0.9f, 1.15f), SoundSource.Footstep);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
