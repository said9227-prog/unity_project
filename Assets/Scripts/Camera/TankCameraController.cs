using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Drives the main camera for the three modes (third person / commander / gunner)
    /// with smoothed transitions, zoom and spherecast collision avoidance in third person.
    /// Camera yaw follows the turret, which the player rotates with the right-hand control.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class TankCameraController : MonoBehaviour
    {
        public float thirdDistanceFar = 11f;
        public float thirdDistanceNear = 5.5f;
        public float pivotHeight = 2.7f;
        public float collisionRadius = 0.35f;

        Camera cam;
        Transform tank;
        TankTurretController turret;
        CameraModeManager modes;

        public void Bind(Transform tankRoot, TankTurretController turretController, CameraModeManager modeManager)
        {
            tank = tankRoot;
            turret = turretController;
            modes = modeManager;
            cam = GetComponent<Camera>();
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            cam.fieldOfView = 60f;
            if (turret != null && turret.Turret != null)
            {
                Vector3 p; Quaternion r; float f;
                Compute(out p, out r, out f);
                transform.SetPositionAndRotation(p, r);
                cam.fieldOfView = f;
            }
        }

        void Compute(out Vector3 pos, out Quaternion rot, out float fov)
        {
            float zoom = modes != null ? modes.Zoom01 : 0f;
            CameraMode mode = modes != null ? modes.Mode : CameraMode.ThirdPerson;
            float yaw = turret.Turret.eulerAngles.y;
            float pitch = turret.Pitch;

            switch (mode)
            {
                case CameraMode.Commander:
                {
                    Transform mount = turret.CameraMount != null ? turret.CameraMount : turret.Turret;
                    pos = mount.position;
                    rot = Quaternion.Euler(-pitch * 0.5f, yaw, 0f);
                    fov = Mathf.Lerp(65f, 35f, zoom);
                    break;
                }
                case CameraMode.Gunner:
                {
                    Transform b = turret.Barrel != null ? turret.Barrel : turret.Turret;
                    pos = b.TransformPoint(new Vector3(0f, 0.3f, 0.5f));
                    rot = b.rotation;
                    fov = Mathf.Lerp(38f, 10f, zoom);
                    break;
                }
                default:
                {
                    rot = Quaternion.Euler(12f - pitch * 0.6f, yaw, 0f);
                    Vector3 pivot = tank.position + Vector3.up * pivotHeight;
                    float dist = Mathf.Lerp(thirdDistanceFar, thirdDistanceNear, zoom);
                    Vector3 back = rot * Vector3.back;
                    pos = pivot + back * dist;
                    RaycastHit hit;
                    if (Physics.SphereCast(pivot, collisionRadius, back, out hit, dist, ~0, QueryTriggerInteraction.Ignore)
                        && !hit.collider.transform.IsChildOf(tank))
                    {
                        pos = pivot + back * Mathf.Max(1.2f, hit.distance - 0.1f);
                    }
                    fov = 60f;
                    break;
                }
            }
        }

        void LateUpdate()
        {
            if (tank == null || turret == null || turret.Turret == null) return;
            Vector3 p; Quaternion r; float f;
            Compute(out p, out r, out f);

            CameraMode mode = modes != null ? modes.Mode : CameraMode.ThirdPerson;
            float posK = mode == CameraMode.ThirdPerson ? 10f : 22f;
            float dt = Time.unscaledDeltaTime;
            float tp = 1f - Mathf.Exp(-posK * dt);
            float tr = 1f - Mathf.Exp(-14f * dt);

            transform.position = Vector3.Lerp(transform.position, p, tp);
            transform.rotation = Quaternion.Slerp(transform.rotation, r, tr);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, f, 1f - Mathf.Exp(-8f * dt));
        }
    }
}
