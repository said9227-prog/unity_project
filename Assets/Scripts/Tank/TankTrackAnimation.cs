using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Scrolls a procedural tread texture on the left/right track meshes according to drive speed.
    /// Prototype effect: UV scrolling on primitive cubes, not a real track mesh.
    /// </summary>
    public class TankTrackAnimation : MonoBehaviour
    {
        public float scrollScale = 0.25f;

        static Texture2D treadTexture;

        TankController drive;
        Material leftMat, rightMat;
        float leftOffset, rightOffset;

        void Awake()
        {
            drive = GetComponent<TankController>();
            leftMat = Prepare(transform.Find("TrackL"));
            rightMat = Prepare(transform.Find("TrackR"));
        }

        static Material Prepare(Transform t)
        {
            if (t == null) return null;
            var r = t.GetComponent<Renderer>();
            if (r == null) return null;
            var m = r.material; // instance, so tracks scroll independently
            if (treadTexture == null) treadTexture = MakeTexture();
            m.SetTexture("_BaseMap", treadTexture);
            m.SetTextureScale("_BaseMap", new Vector2(2f, 6f));
            return m;
        }

        static Texture2D MakeTexture()
        {
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    float v = (y % 4 < 2) ? 0.22f : 0.08f;
                    tex.SetPixel(x, y, new Color(v, v, v * 0.9f, 1f));
                }
            tex.Apply(false, true);
            return tex;
        }

        void Update()
        {
            if (drive == null) return;
            float fwd = drive.CurrentSpeed;
            float turn = drive.TurnInput * 3f;
            leftOffset += (fwd + turn) * scrollScale * Time.deltaTime;
            rightOffset += (fwd - turn) * scrollScale * Time.deltaTime;
            if (leftMat != null) leftMat.SetTextureOffset("_BaseMap", new Vector2(leftOffset, leftOffset));
            if (rightMat != null) rightMat.SetTextureOffset("_BaseMap", new Vector2(rightOffset, rightOffset));
        }
    }
}
