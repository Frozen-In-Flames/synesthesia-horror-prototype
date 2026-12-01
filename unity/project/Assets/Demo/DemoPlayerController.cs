using UnityEngine;

namespace SynesthesiaDemo
{
    /// <summary>
    /// Desktop-first player movement for the demo scene, so the prototype can
    /// be played and tested without a headset. Put it on the player rig root;
    /// it moves the rig on the floor plane and aims the head child with the
    /// mouse. It makes no sound itself: PlayerFootsteps watches the head and
    /// turns this motion into SoundBus events, exactly as it would for an XR
    /// rig. Crouching lowers the real head height, which is what
    /// PlayerFootsteps reads to quieten the steps, so the crouch is the game's
    /// own mechanic and not a flag this controller sets.
    ///
    /// On a Quest the XR rig drives the head instead; disable this component
    /// there. Keys: WASD move, mouse look, Shift run, hold Ctrl or C to
    /// crouch, R restarts after the game ends (handled by DemoGame).
    /// </summary>
    public class DemoPlayerController : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] Transform head;

        [Header("Movement")]
        [SerializeField] float walkSpeed = 1.6f;
        [SerializeField] float runSpeed = 3.2f;
        [SerializeField] float crouchSpeed = 0.9f;
        [SerializeField] float mouseSensitivity = 2.0f;

        [Header("Body")]
        [SerializeField] float standingHeight = 1.6f;
        [SerializeField] float crouchHeight = 0.85f;
        [SerializeField] float heightLerpSpeed = 8f;

        [Header("Room bounds (keeps the desktop player inside the demo room)")]
        [SerializeField] Vector2 boundsMin = new Vector2(-7.5f, -5.5f);
        [SerializeField] Vector2 boundsMax = new Vector2(7.5f, 5.5f);

        float pitch;
        bool cursorLocked;

        public Transform Head => head;
        public bool IsCrouched { get; private set; }

        void Awake()
        {
            if (!head && Camera.main) head = Camera.main.transform;
        }

        void Start()
        {
            if (head)
            {
                pitch = head.localEulerAngles.x;
                if (pitch > 180f) pitch -= 360f;
            }
        }

        void Update()
        {
            if (!head) return;

            // Click to capture the mouse for looking; Esc releases it.
            if (Input.GetMouseButtonDown(0) && !cursorLocked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                cursorLocked = true;
            }
            if (Input.GetKeyDown(KeyCode.Escape) && cursorLocked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                cursorLocked = false;
            }

            if (cursorLocked)
            {
                float yaw = Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * mouseSensitivity, -80f, 80f);
                transform.Rotate(0f, yaw, 0f);
                head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            IsCrouched = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);

            float targetHeight = IsCrouched ? crouchHeight : standingHeight;
            Vector3 hp = head.localPosition;
            hp.y = Mathf.Lerp(hp.y, targetHeight, Time.deltaTime * heightLerpSpeed);
            head.localPosition = hp;

            float speed = IsCrouched ? crouchSpeed
                        : (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? runSpeed
                        : walkSpeed;

            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();
            Vector3 move = transform.TransformDirection(input) * speed * Time.deltaTime;

            Vector3 pos = transform.position + move;
            pos.x = Mathf.Clamp(pos.x, boundsMin.x, boundsMax.x);
            pos.z = Mathf.Clamp(pos.z, boundsMin.y, boundsMax.y);
            pos.y = 0f;
            transform.position = pos;
        }
    }
}
