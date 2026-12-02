using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Pooled arcade shell. Moves kinematically with gravity and sweeps a ray every frame
    /// (no tunnelling at high speed, cheap on mobile).
    /// </summary>
    public class ProjectileController : MonoBehaviour
    {
        public GameObject explosionPrefab;
        public float splashRadius = 4f;
        public float maxLifetime = 6f;
        public float gravityScale = 1f;

        static readonly RaycastHit[] hits = new RaycastHit[8];

        Vector3 velocity;
        float damage;
        bool fromPlayer;
        Transform owner;
        float dieAt;
        TrailRenderer trail;

        void Awake()
        {
            trail = gameObject.GetComponent<TrailRenderer>();
            if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.startWidth = 0.22f;
            trail.endWidth = 0f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.sharedMaterial = ExplosionController.ParticleMaterial;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.9f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
        }

        public void Launch(Vector3 position, Vector3 direction, float speed, float damageAmount, Transform ownerRoot, bool isPlayerShot)
        {
            transform.position = position;
            transform.rotation = Quaternion.LookRotation(direction);
            velocity = direction.normalized * speed;
            damage = damageAmount;
            owner = ownerRoot;
            fromPlayer = isPlayerShot;
            dieAt = Time.time + maxLifetime;
            if (trail != null) trail.Clear();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            velocity += Physics.gravity * gravityScale * dt;
            Vector3 step = velocity * dt;
            float dist = step.magnitude;
            if (dist < 0.0001f) return;
            Vector3 dir = step / dist;

            int n = Physics.RaycastNonAlloc(transform.position, dir, hits, dist + 0.15f, ~0, QueryTriggerInteraction.Ignore);
            int best = -1; float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (owner != null && hits[i].collider.transform.IsChildOf(owner)) continue;
                if (hits[i].distance < bestDist) { bestDist = hits[i].distance; best = i; }
            }

            if (best >= 0)
            {
                Impact(hits[best]);
                return;
            }

            transform.position += step;
            transform.rotation = Quaternion.LookRotation(velocity);
            if (Time.time >= dieAt) ObjectPool.Release(gameObject);
        }

        void Impact(RaycastHit hit)
        {
            transform.position = hit.point;
            TankHealth direct = DamageSystem.ApplyDirect(hit.collider, damage, fromPlayer);
            DamageSystem.ApplyRadial(hit.point, splashRadius, damage * 0.6f, fromPlayer, direct);
            var kind = direct != null ? ExplosionController.Kind.Explosion : ExplosionController.Kind.Impact;
            float scale = direct != null ? 1.4f : 1f;
            ExplosionController.Spawn(explosionPrefab, hit.point + hit.normal * 0.15f, Quaternion.LookRotation(hit.normal), kind, scale);
            ObjectPool.Release(gameObject);
        }
    }
}
