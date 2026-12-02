using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Enemy state machine: Patrol, Chase, Attack, Dead.
    /// Decisions run every decisionInterval seconds; only the cheap steering runs per frame.
    /// </summary>
    public class EnemyTankAI : MonoBehaviour
    {
        enum State { Patrol, Chase, Attack, Dead }

        public float decisionInterval = 0.2f;
        public float stopRange = 30f;
        public float waypointRadius = 5f;

        TankController drive;
        EnemyDetection detection;
        TankHealth health;

        State state = State.Patrol;
        Vector3[] waypoints;
        int waypointIndex;
        Vector3 destination;
        bool hold;
        float speedScale = 0.5f;
        float nextDecision;
        float avoidUntil;
        float avoidTurn = 1f;

        void Awake()
        {
            drive = GetComponent<TankController>();
            detection = GetComponent<EnemyDetection>();
            health = GetComponent<TankHealth>();
            if (health != null) health.Died += OnDied;
        }

        void OnDestroy()
        {
            if (health != null) health.Died -= OnDied;
        }

        public void SetPatrol(Vector3[] points)
        {
            waypoints = points;
            waypointIndex = 0;
        }

        void Start()
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                Vector3 p = transform.position;
                waypoints = new[]
                {
                    p + new Vector3(8f, 0f, 5f), p + new Vector3(8f, 0f, -5f),
                    p + new Vector3(-8f, 0f, -5f), p + new Vector3(-8f, 0f, 5f)
                };
            }
            destination = waypoints[0];
            nextDecision = Time.time + Random.value * decisionInterval;
        }

        void OnDied(TankHealth h)
        {
            state = State.Dead;
            if (drive != null) drive.SetInput(Vector2.zero);
        }

        void Update()
        {
            if (state == State.Dead || drive == null) return;

            if (Time.time >= nextDecision)
            {
                nextDecision = Time.time + decisionInterval;
                Decide();
            }
            Steer();
        }

        void Decide()
        {
            if (detection != null && detection.HasAlert && detection.Target != null)
            {
                if (detection.CanSee && detection.DistanceToTarget <= stopRange)
                {
                    state = State.Attack;
                    hold = true;
                    destination = detection.Target.position;
                }
                else
                {
                    state = State.Chase;
                    hold = false;
                    speedScale = 1f;
                    destination = detection.CanSee ? detection.Target.position : detection.LastKnownPosition;
                }
            }
            else
            {
                state = State.Patrol;
                hold = false;
                speedScale = 0.5f;
                Vector3 flat = waypoints[waypointIndex] - transform.position;
                flat.y = 0f;
                if (flat.magnitude < waypointRadius) waypointIndex = (waypointIndex + 1) % waypoints.Length;
                destination = waypoints[waypointIndex];
            }

            // Obstacle probe (cheap, runs at decision rate only).
            RaycastHit hit;
            Vector3 origin = transform.position + Vector3.up * 0.7f;
            if (!hold && Physics.Raycast(origin, transform.forward, out hit, 7f, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform))
            {
                avoidUntil = Time.time + 1.2f;
                avoidTurn = Random.value < 0.5f ? -1f : 1f;
            }
        }

        void Steer()
        {
            Vector3 to = destination - transform.position;
            to.y = 0f;
            float angle = Vector3.SignedAngle(transform.forward, to, Vector3.up);
            float turn = Mathf.Clamp(angle / 35f, -1f, 1f);
            float forward = hold ? 0f : (Mathf.Abs(angle) < 50f ? 1f : 0.1f) * speedScale;

            if (hold && Mathf.Abs(angle) < 10f) turn = 0f;
            if (Time.time < avoidUntil)
            {
                turn = avoidTurn;
                forward = 0.4f;
            }
            drive.SetInput(new Vector2(turn, forward));
        }
    }
}
