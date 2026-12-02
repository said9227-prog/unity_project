using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Rigidbody-based tank drive. Velocity is set directly (arcade handling) and rotation is frozen
    /// on X/Z, which keeps movement stable and cheap on mobile.
    /// Player input comes from MobileControls; the AI feeds SetInput().
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TankController : MonoBehaviour
    {
        public bool isPlayer;
        public float maxForwardSpeed = 8.9f;   // m/s (~32 km/h)
        public float maxReverseSpeed = 4.5f;
        public float acceleration = 6f;
        public float brakeDeceleration = 12f;
        public float turnSpeedDegrees = 70f;

        Rigidbody rb;
        Vector2 input;
        float speed;

        public float CurrentSpeed { get { return speed; } }
        public float TurnInput { get { return input.x; } }
        public float NormalizedSpeed { get { return Mathf.Clamp01(Mathf.Abs(speed) / maxForwardSpeed); } }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.centerOfMass = new Vector3(0f, 0.3f, 0f);
        }

        public void SetInput(Vector2 v)
        {
            input = Vector2.ClampMagnitude(v, 1f);
        }

        void Update()
        {
            if (!isPlayer) return;
            var mc = MobileControls.Instance;
            input = mc != null ? Vector2.ClampMagnitude(mc.Move, 1f) : Vector2.zero;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            // If we are blocked by an obstacle, do not keep accumulating speed.
            float actual = Vector3.Dot(rb.velocity, transform.forward);
            if (Mathf.Abs(actual) < Mathf.Abs(speed) - 2f) speed = actual;

            float target = input.y >= 0f ? input.y * maxForwardSpeed : input.y * maxReverseSpeed;
            bool accelerating = Mathf.Abs(target) > Mathf.Abs(speed) && (Mathf.Approximately(speed, 0f) || Mathf.Sign(target) == Mathf.Sign(speed));
            speed = Mathf.MoveTowards(speed, target, (accelerating ? acceleration : brakeDeceleration) * dt);

            Vector3 v = transform.forward * speed;
            v.y = rb.velocity.y;
            rb.velocity = v;

            float turnScale = Mathf.Lerp(1f, 0.6f, NormalizedSpeed);
            float yawRate = input.x * turnSpeedDegrees * turnScale * Mathf.Deg2Rad;
            rb.angularVelocity = new Vector3(0f, yawRate, 0f);
        }
    }
}
