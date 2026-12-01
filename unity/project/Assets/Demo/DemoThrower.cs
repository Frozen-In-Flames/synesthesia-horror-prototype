using UnityEngine;

namespace SynesthesiaDemo
{
    /// <summary>
    /// Desktop grab-and-throw for the demo's throwable objects, the desktop
    /// stand-in for XRGrabInteractable. Press F (or click, once the mouse is
    /// captured for looking use F) to pick up the nearest object that carries
    /// Aries's ImpactSound within reach, and F again to throw it. The throw
    /// itself is silent; the noise, and therefore the distraction, happens
    /// when the object lands and ImpactSound fires on the collision.
    /// </summary>
    public class DemoThrower : MonoBehaviour
    {
        [Header("Wiring")]
        [SerializeField] Transform head;
        [SerializeField] Transform holdPoint;   // optional; created in front of the head if empty

        [Header("Throwing")]
        [SerializeField] float reach = 3.2f;
        [SerializeField] float throwSpeed = 9f;
        [SerializeField] float throwUpBias = 1.6f;

        Rigidbody held;
        Transform heldOriginalParent;

        public bool IsHolding => held != null;
        public Rigidbody Held => held;

        void Awake()
        {
            if (!head && Camera.main) head = Camera.main.transform;
            if (!holdPoint && head)
            {
                var go = new GameObject("HoldPoint");
                go.transform.SetParent(head, false);
                go.transform.localPosition = new Vector3(0.35f, -0.35f, 0.9f);
                holdPoint = go.transform;
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F))
            {
                if (held) ThrowHeld();
                else PickupNearest();
            }
        }

        /// <summary>Picks up the nearest ImpactSound rigidbody within reach. Returns what was picked up, or null.</summary>
        public Rigidbody PickupNearest()
        {
            if (held || !head) return held;

            var hits = Physics.OverlapSphere(head.position + head.forward * 1.2f, reach);
            Rigidbody best = null;
            float bestDist = float.MaxValue;
            foreach (var hit in hits)
            {
                var rb = hit.attachedRigidbody;
                if (!rb || !rb.GetComponent<SynesthesiaVR.ImpactSound>()) continue;
                float d = Vector3.Distance(head.position, rb.position);
                if (d < bestDist) { bestDist = d; best = rb; }
            }
            if (!best) return null;

            held = best;
            heldOriginalParent = held.transform.parent;
            held.isKinematic = true;
            held.transform.SetParent(holdPoint, false);
            held.transform.localPosition = Vector3.zero;
            held.transform.localRotation = Quaternion.identity;
            return held;
        }

        /// <summary>Throws what is held, in the direction the head faces. Returns the thrown body, or null.</summary>
        public Rigidbody ThrowHeld()
        {
            if (!held) return null;

            var thrown = held;
            held = null;
            thrown.transform.SetParent(heldOriginalParent, true);
            thrown.isKinematic = false;
            thrown.linearVelocity = head.forward * throwSpeed + Vector3.up * throwUpBias;
            thrown.angularVelocity = Random.insideUnitSphere * 4f;
            return thrown;
        }
    }
}
