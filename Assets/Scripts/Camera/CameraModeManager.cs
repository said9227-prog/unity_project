using UnityEngine;

namespace TankCommander
{
    public enum CameraMode { ThirdPerson, Commander, Gunner }

    /// <summary>Holds the current camera mode, zoom level and look sensitivity.</summary>
    public class CameraModeManager : MonoBehaviour
    {
        public CameraMode Mode { get; private set; }
        /// <summary>0 = widest, 1 = fully zoomed.</summary>
        public float Zoom01 { get; private set; }
        public float Sensitivity { get { return GameSettings.LookSensitivity; } }
        public event System.Action<CameraMode> ModeChanged;

        MobileControls controls;

        public string ModeLabel
        {
            get
            {
                switch (Mode)
                {
                    case CameraMode.Commander: return "COMMANDER";
                    case CameraMode.Gunner: return "GUNNER";
                    default: return "THIRD PERSON";
                }
            }
        }

        void Start()
        {
            controls = MobileControls.Instance;
            if (controls != null) controls.CameraSwitchPressed += Next;
        }

        void OnDestroy()
        {
            if (controls != null) controls.CameraSwitchPressed -= Next;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.C)) Next();

            float z = 0f;
            if (controls != null) z += controls.ZoomAxis;
            z += Input.mouseScrollDelta.y * 2f;
            if (Mathf.Abs(z) > 0.001f)
                Zoom01 = Mathf.Clamp01(Zoom01 + z * Time.unscaledDeltaTime * 0.6f);
        }

        public void Next()
        {
            if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;
            Mode = (CameraMode)(((int)Mode + 1) % 3);
            if (ModeChanged != null) ModeChanged(Mode);
        }
    }
}
