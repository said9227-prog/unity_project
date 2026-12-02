using UnityEngine;

namespace TankCommander
{
    /// <summary>Turret aiming and firing logic for the enemy tank.</summary>
    public class EnemyCombat : MonoBehaviour
    {
        public float fireRange = 55f;
        public float aimToleranceDegrees = 3f;
        public float spreadDegrees = 2f;
        public float minFireDelay = 1.8f;
        public float maxFireDelay = 3.6f;

        TankTurretController turret;
        TankWeaponSystem weapon;
        EnemyDetection detection;
        float nextFire;

        void Awake()
        {
            turret = GetComponent<TankTurretController>();
            weapon = GetComponent<TankWeaponSystem>();
            detection = GetComponent<EnemyDetection>();
        }

        void Update()
        {
            if (turret == null || weapon == null || detection == null || detection.Target == null) return;
            float dt = Time.deltaTime;

            if (!detection.HasAlert)
            {
                turret.ReturnToCenter(dt);
                return;
            }

            Vector3 aimPoint = detection.CanSee
                ? detection.Target.position + Vector3.up * 0.8f
                : detection.LastKnownPosition + Vector3.up * 0.8f;

            float error = turret.AimAt(aimPoint, dt, weapon.muzzleSpeed);

            if (detection.CanSee && detection.DistanceToTarget <= fireRange && error <= aimToleranceDegrees
                && Time.time >= nextFire && weapon.Ready)
            {
                weapon.spreadDegrees = spreadDegrees;
                if (weapon.TryFire()) nextFire = Time.time + Random.Range(minFireDelay, maxFireDelay);
            }
        }
    }
}
