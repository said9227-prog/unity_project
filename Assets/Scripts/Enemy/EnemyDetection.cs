using UnityEngine;

namespace TankCommander
{
    /// <summary>Throttled player detection (range + line of sight), evaluated a few times per second.</summary>
    public class EnemyDetection : MonoBehaviour
    {
        public float visionRange = 75f;
        public float hearingRange = 25f;
        public float memorySeconds = 6f;
        public float interval = 0.25f;

        public Transform Target { get; set; }
        public bool CanSee { get; private set; }
        public bool HasAlert { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public float DistanceToTarget { get; private set; }

        float nextCheck;
        float lastSeen = -999f;
        Transform eye;
        TankHealth targetHealth;

        void Start()
        {
            eye = transform.Find("Turret");
            if (eye == null) eye = transform;
            nextCheck = Time.time + Random.value * interval;
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + interval;
            Evaluate();
        }

        void Evaluate()
        {
            if (Target == null && GameManager.Instance != null) Target = GameManager.Instance.PlayerTank;
            if (Target == null) { CanSee = false; HasAlert = false; return; }
            if (targetHealth == null) targetHealth = Target.GetComponent<TankHealth>();
            if (targetHealth != null && targetHealth.IsDead) { CanSee = false; HasAlert = false; return; }

            Vector3 from = eye.position + Vector3.up * 0.8f;
            Vector3 to = Target.position + Vector3.up * 1.0f;
            float d = Vector3.Distance(from, to);
            DistanceToTarget = d;

            bool visible = false;
            if (d <= visionRange)
            {
                RaycastHit hit;
                if (!Physics.Linecast(from, to, out hit, ~0, QueryTriggerInteraction.Ignore)
                    || hit.collider.transform.IsChildOf(Target))
                    visible = true;
            }

            CanSee = visible;
            if (visible || d <= hearingRange)
            {
                lastSeen = Time.time;
                LastKnownPosition = Target.position;
            }
            HasAlert = (Time.time - lastSeen) <= memorySeconds;
        }
    }
}
