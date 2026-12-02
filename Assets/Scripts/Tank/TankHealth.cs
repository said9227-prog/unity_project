using UnityEngine;

namespace TankCommander
{
    /// <summary>Health, armor and destruction state shared by player and enemy tanks.</summary>
    public class TankHealth : MonoBehaviour
    {
        public bool isPlayer;
        public float maxHealth = 200f;
        [Range(0f, 0.8f)] public float armor = 0.15f;
        public GameObject explosionPrefab;

        public float Current { get; private set; }
        public bool IsDead { get { return Current <= 0f; } }

        public event System.Action<float, float> Changed;   // current, max
        public event System.Action<TankHealth> Died;

        void Awake()
        {
            Current = maxHealth;
        }

        public void SetMax(float max, float armorValue)
        {
            maxHealth = max;
            armor = armorValue;
            Current = max;
            if (Changed != null) Changed(Current, maxHealth);
        }

        public void TakeDamage(float rawDamage)
        {
            if (IsDead || rawDamage <= 0f) return;
            Current = Mathf.Max(0f, Current - rawDamage * (1f - armor));
            if (Changed != null) Changed(Current, maxHealth);
            if (IsDead) Die();
        }

        void Die()
        {
            var drive = GetComponent<TankController>();
            if (drive != null) drive.SetInput(Vector2.zero);

            foreach (var mb in GetComponentsInChildren<MonoBehaviour>())
                if (mb != this) mb.enabled = false;

            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.constraints = RigidbodyConstraints.FreezeAll;
            }

            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", new Color(0.07f, 0.07f, 0.07f, 1f));
                block.SetColor("_Color", new Color(0.07f, 0.07f, 0.07f, 1f));
                r.SetPropertyBlock(block);
            }

            var turret = transform.Find("Turret");
            if (turret != null)
            {
                turret.localPosition += new Vector3(0.25f, 0.12f, 0f);
                turret.localRotation *= Quaternion.Euler(4f, 0f, 7f);
            }

            ExplosionController.Spawn(explosionPrefab, transform.position + Vector3.up * 1.2f, Quaternion.identity,
                ExplosionController.Kind.Explosion, 2.5f);

            if (Died != null) Died(this);
        }
    }
}
