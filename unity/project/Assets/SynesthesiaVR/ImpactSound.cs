using UnityEngine;

namespace SynesthesiaVR
{
    /// <summary>
    /// Anything physical that makes noise when it hits something. Put it on a grabbable object
    /// (e.g. with XRGrabInteractable): the player can throw it to pull the monster away.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ImpactSound : MonoBehaviour
    {
        [Tooltip("The object's 'note' - also its color. Cloth ~150, wood ~300, metal ~900, glass ~1800.")]
        [SerializeField] float pitchHz = 400f;
        [SerializeField] float minImpactSpeed = 0.6f;               // softer bumps are silent
        [SerializeField] float loudnessPerMeterPerSecond = 0.15f;   // ~6.5 m/s hits full loudness
        [SerializeField] float cooldown = 0.12f;                    // stops rolling objects from spamming

        float lastEmit = -10f;

        void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < minImpactSpeed || Time.time - lastEmit < cooldown) return;
            lastEmit = Time.time;

            SoundBus.Emit(collision.GetContact(0).point, speed * loudnessPerMeterPerSecond, pitchHz, SoundSource.Impact);
        }
    }
}
