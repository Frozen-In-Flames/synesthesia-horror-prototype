using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace SynesthesiaVR
{
    /// <summary>
    /// A blind predator. It reacts ONLY to SoundBus events - the same ones the player sees as color.
    /// Stand still and it loses you; panic and it finds you.
    /// Needs a NavMeshAgent on the same object and a baked NavMesh (AI Navigation package).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class MonsterHearing : MonoBehaviour
    {
        enum State { Wander, Investigate, Listen }

        [Header("Hearing")]
        [SerializeField] float hearingRange = 16f;     // how far a loudness-1 sound carries
        [SerializeField] float hearThreshold = 0.1f;   // sounds that arrive quieter than this are ignored
        [SerializeField] float listenTime = 3.5f;      // stands perfectly still after reaching a noise

        [Header("Movement")]
        [SerializeField] float wanderSpeed = 1.2f;
        [SerializeField] float investigateSpeed = 3.2f;
        [SerializeField] float wanderRadius = 12f;

        [Header("Its own noise (this is how you see it coming)")]
        [SerializeField] float strideLength = 1.4f;
        [SerializeField] float stepLoudness = 0.5f;
        [SerializeField] float stepPitchHz = 70f;
        [SerializeField] float growlLoudness = 0.8f;
        [SerializeField] float growlPitchHz = 55f;
        [SerializeField] Vector2 growlInterval = new Vector2(8f, 16f);

        [Header("Catching the player")]
        [SerializeField] Transform player;             // the head (Main Camera)
        [SerializeField] float catchDistance = 1f;     // horizontal meters
        public UnityEvent onCaughtPlayer;              // hook your fade-out / scene reload up here

        NavMeshAgent agent;
        State state;
        float heardScore, listenTimer, travelled, nextGrowl;
        Vector3 lastPos;
        bool caught;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (!player && Camera.main) player = Camera.main.transform;
        }

        void OnEnable() => SoundBus.OnSound += OnHeard;
        void OnDisable() => SoundBus.OnSound -= OnHeard;

        void Start()
        {
            if (!agent.isOnNavMesh)
            {
                Debug.LogError("MonsterHearing: the monster must start on a baked NavMesh.", this);
                enabled = false;
                return;
            }

            lastPos = transform.position;
            nextGrowl = Time.time + Random.Range(growlInterval.x, growlInterval.y);
            Wander();
        }

        void OnHeard(SoundEvent e)
        {
            if (caught || e.Source == SoundSource.Monster || !agent.isOnNavMesh) return;

            float heard = e.Loudness * (1f - Vector3.Distance(transform.position, e.Position) / hearingRange);
            if (heard < hearThreshold) return;

            // Don't let a faint tap pull it away from something much louder.
            if (state == State.Investigate && heard < heardScore * 0.5f) return;

            if (NavMesh.SamplePosition(e.Position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                heardScore = heard;
                state = State.Investigate;
                agent.isStopped = false;
                agent.speed = investigateSpeed;
                agent.SetDestination(hit.position);
            }
        }

        void Update()
        {
            if (caught) return;

            switch (state)
            {
                case State.Wander:
                    if (Arrived()) Wander();
                    break;

                case State.Investigate:
                    if (Arrived())
                    {
                        state = State.Listen;
                        listenTimer = listenTime;
                        heardScore = 0f;
                        agent.isStopped = true;     // dead silent: no footsteps while it listens
                    }
                    break;

                case State.Listen:
                    listenTimer -= Time.deltaTime;
                    if (listenTimer <= 0f) Wander();
                    break;
            }

            MakeNoise();
            CheckForPlayer();
        }

        bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f;

        void Wander()
        {
            state = State.Wander;
            agent.isStopped = false;
            agent.speed = wanderSpeed;

            Vector3 candidate = transform.position + Random.insideUnitSphere * wanderRadius;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
                agent.SetDestination(hit.position);
        }

        void MakeNoise()
        {
            travelled += Vector3.Distance(transform.position, lastPos);
            lastPos = transform.position;

            if (travelled >= strideLength)
            {
                travelled = 0f;
                float pace = Mathf.InverseLerp(wanderSpeed * 0.5f, investigateSpeed, agent.velocity.magnitude);
                SoundBus.Emit(transform.position, stepLoudness * Mathf.Lerp(0.5f, 1f, pace), stepPitchHz, SoundSource.Monster);
            }

            if (Time.time >= nextGrowl)
            {
                nextGrowl = Time.time + Random.Range(growlInterval.x, growlInterval.y);
                SoundBus.Emit(transform.position + Vector3.up * 1.5f, growlLoudness, growlPitchHz, SoundSource.Monster);
            }
        }

        void CheckForPlayer()
        {
            if (!player) return;

            Vector3 offset = player.position - transform.position;
            offset.y = 0f;                              // head height shouldn't count as distance
            if (offset.sqrMagnitude > catchDistance * catchDistance) return;

            caught = true;
            agent.isStopped = true;
            onCaughtPlayer?.Invoke();
        }
    }
}
