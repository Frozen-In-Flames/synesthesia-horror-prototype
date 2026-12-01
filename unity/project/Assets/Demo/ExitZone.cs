using UnityEngine;

namespace SynesthesiaDemo
{
    /// <summary>
    /// The quiet-exit volume. Put it on a GameObject with a trigger collider
    /// (and a kinematic Rigidbody so trigger events fire against a plain
    /// collider on the player). It reports whether the player rig is inside;
    /// DemoGame turns standing in here, quietly, into the win.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ExitZone : MonoBehaviour
    {
        [SerializeField] Transform playerRoot;

        public bool PlayerInside { get; private set; }
        public Transform PlayerRoot { get => playerRoot; set => playerRoot = value; }

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        bool IsPlayer(Collider other)
        {
            if (!playerRoot) return other.CompareTag("Player");
            return other.transform == playerRoot || other.transform.IsChildOf(playerRoot);
        }

        void OnTriggerEnter(Collider other)
        {
            if (IsPlayer(other)) PlayerInside = true;
        }

        void OnTriggerExit(Collider other)
        {
            if (IsPlayer(other)) PlayerInside = false;
        }
    }
}
