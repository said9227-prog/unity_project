using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Independent turret yaw and cannon elevation.
    /// Expects the hierarchy: Turret / Barrel / Muzzle and Turret / CameraMount.
    /// </summary>
    public class TankTurretController : MonoBehaviour
    {
        public bool isPlayer;
        public float yawSpeed = 55f;
        public float pitchSpeed = 25f;
        public float minPitch = -8f;
        public float maxPitch = 18f;

        public Transform Turret { get; private set; }
        public Transform Barrel { get; private set; }
        public Transform Muzzle { get; private set; }
        public Transform CameraMount { get; private set; }

        float yaw, pitch;

        public float Pitch { get { return pitch; } }
        public Vector3 AimDirection { get { return Barrel != null ? Barrel.forward : transform.forward; } }

        void Awake()
        {
            Turret = transform.Find("Turret");
            if (Turret != null)
            {
                CameraMount = Turret.Find("CameraMount");
                Barrel = Turret.Find("Barrel");
                if (Barrel != null) Muzzle = Barrel.Find("Muzzle");
            }
        }

        void Update()
        {
            if (!isPlayer || Turret == null) return;
            var mc = MobileControls.Instance;
            if (mc == null) return;
            Vector2 a = mc.Aim;
            if (a.sqrMagnitude < 0.0001f) return;
            float s = GameSettings.LookSensitivity * Time.deltaTime;
            Rotate(a.x * yawSpeed * s, a.y * pitchSpeed * s);
        }

        public void Rotate(float deltaYaw, float deltaPitch)
        {
            SetPose(yaw + deltaYaw, pitch + deltaPitch);
        }

        void SetPose(float newYaw, float newPitch)
        {
            if (Turret == null) return;
            yaw = newYaw;
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
            Turret.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (Barrel != null) Barrel.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
        }

        /// <summary>Rotates toward a world point (AI use). Returns the remaining aim error in degrees.</summary>
        public float AimAt(Vector3 worldPoint, float dt, float projectileSpeed)
        {
            if (Turret == null) return 0f;
            Vector3 local = transform.InverseTransformDirection(worldPoint - Turret.position);
            float desiredYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float horizontal = new Vector2(local.x, local.z).magnitude;
            float desiredPitch = Mathf.Atan2(local.y, horizontal) * Mathf.Rad2Deg;

            // Ballistic compensation for the projectile drop.
            float g = Mathf.Abs(Physics.gravity.y);
            float ratio = Mathf.Clamp01(g * horizontal / (projectileSpeed * projectileSpeed));
            desiredPitch += 0.5f * Mathf.Asin(ratio) * Mathf.Rad2Deg;
            desiredPitch = Mathf.Clamp(desiredPitch, minPitch, maxPitch);

            float dy = Mathf.DeltaAngle(yaw, desiredYaw);
            float stepY = yawSpeed * dt;
            float appliedY = Mathf.Clamp(dy, -stepY, stepY);

            float dp = desiredPitch - pitch;
            float stepP = pitchSpeed * dt;
            float appliedP = Mathf.Clamp(dp, -stepP, stepP);

            SetPose(yaw + appliedY, pitch + appliedP);
            return Mathf.Abs(dy - appliedY) + Mathf.Abs(dp - appliedP);
        }

        public void ReturnToCenter(float dt)
        {
            if (Turret == null) return;
            float stepY = yawSpeed * 0.5f * dt;
            float stepP = pitchSpeed * 0.5f * dt;
            SetPose(yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, 0f), -stepY, stepY), pitch + Mathf.Clamp(-pitch, -stepP, stepP));
        }
    }
}
