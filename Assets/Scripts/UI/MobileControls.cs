using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Touch control layout: movement stick (left), turret stick (right), FIRE, camera switch and zoom.
    /// Keyboard fallbacks exist for testing in the Editor:
    /// WASD/arrows = drive, Q/E = turret, R/F = elevation, Space = fire, C = camera, Z/X or wheel = zoom.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        public static MobileControls Instance { get; private set; }

        public event System.Action CameraSwitchPressed;

        VirtualJoystick moveStick, aimStick;
        HoldButton fireButton, cameraButton, zoomInButton, zoomOutButton;

        static bool Active
        {
            get { return GameManager.Instance == null || GameManager.Instance.State == GameState.Playing; }
        }

        static float Axis(KeyCode positive, KeyCode negative)
        {
            return (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);
        }

        public Vector2 Move
        {
            get
            {
                if (!Active) return Vector2.zero;
                Vector2 v = moveStick != null ? moveStick.Value : Vector2.zero;
                if (v.sqrMagnitude < 0.01f)
                    v = new Vector2(Axis(KeyCode.D, KeyCode.A) + Axis(KeyCode.RightArrow, KeyCode.LeftArrow),
                                    Axis(KeyCode.W, KeyCode.S) + Axis(KeyCode.UpArrow, KeyCode.DownArrow));
                return v;
            }
        }

        public Vector2 Aim
        {
            get
            {
                if (!Active) return Vector2.zero;
                Vector2 v = aimStick != null ? aimStick.Value : Vector2.zero;
                if (v.sqrMagnitude < 0.01f) v = new Vector2(Axis(KeyCode.E, KeyCode.Q), Axis(KeyCode.R, KeyCode.F));
                return v;
            }
        }

        public bool FireHeld
        {
            get { return Active && ((fireButton != null && fireButton.Held) || Input.GetKey(KeyCode.Space)); }
        }

        public float ZoomAxis
        {
            get
            {
                if (!Active) return 0f;
                float z = Axis(KeyCode.X, KeyCode.Z);
                if (zoomInButton != null && zoomInButton.Held) z += 1f;
                if (zoomOutButton != null && zoomOutButton.Held) z -= 1f;
                return Mathf.Clamp(z, -1f, 1f);
            }
        }

        void Awake()
        {
            Instance = this;
            Build();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Build()
        {
            var canvas = UIFactory.CreateCanvas("ControlsCanvas", 10);
            var safe = UIFactory.SafeArea(canvas.transform);

            Vector2 bl = Vector2.zero;
            Vector2 br = new Vector2(1f, 0f);
            Color stick = new Color(1f, 1f, 1f, 0.16f);

            moveStick = VirtualJoystick.Create(safe, "MoveStick", bl, new Vector2(230f, 230f), 330f, stick);
            aimStick = VirtualJoystick.Create(safe, "TurretStick", br, new Vector2(-230f, 230f), 330f, stick);

            fireButton = HoldButton.Create(safe, "FireButton", "FIRE", br, new Vector2(-560f, 190f), 210f,
                new Color(0.75f, 0.18f, 0.12f, 0.75f), new Color(1f, 0.45f, 0.2f, 0.95f), 40, false);

            cameraButton = HoldButton.Create(safe, "CameraButton", "CAM", br, new Vector2(-560f, 390f), 120f,
                new Color(0.2f, 0.3f, 0.2f, 0.75f), new Color(0.55f, 0.75f, 0.35f, 0.95f), 28, true);
            cameraButton.Pressed += () => { if (CameraSwitchPressed != null) CameraSwitchPressed(); };

            zoomInButton = HoldButton.Create(safe, "ZoomIn", "+", br, new Vector2(-760f, 290f), 100f,
                new Color(0.2f, 0.3f, 0.2f, 0.75f), new Color(0.55f, 0.75f, 0.35f, 0.95f), 46, false);
            zoomOutButton = HoldButton.Create(safe, "ZoomOut", "-", br, new Vector2(-760f, 160f), 100f,
                new Color(0.2f, 0.3f, 0.2f, 0.75f), new Color(0.55f, 0.75f, 0.35f, 0.95f), 46, false);

            UIFactory.LabelAt(safe, "DRIVE", 22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.5f), bl, new Vector2(230f, 30f), new Vector2(200f, 30f));
            UIFactory.LabelAt(safe, "TURRET", 22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.5f), br, new Vector2(-230f, 30f), new Vector2(200f, 30f));
        }
    }
}
