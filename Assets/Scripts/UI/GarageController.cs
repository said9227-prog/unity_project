using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TankCommander
{
    /// <summary>Tank garage: 3D preview with drag-rotate, zoom, specs and a tank-selection foundation.</summary>
    public class GarageController : MonoBehaviour
    {
        public GameObject playerTankPrefab;

        int index;
        GameObject tankObject;
        float yaw = 30f;
        float zoom = 0.4f;
        float lastPinch;
        Transform camT;
        Text nameText, specText, descText, selectLabel;
        Button selectButton;

        /// <summary>
        /// Instantiates a gameplay prefab as a static display model: scripts, rigidbody and colliders are removed.
        /// The copy is created under an inactive parent so no gameplay Awake() code runs.
        /// </summary>
        public static GameObject CreateDisplayTank(GameObject prefab, Vector3 position)
        {
            var holder = new GameObject("_displayHolder");
            holder.SetActive(false);
            var t = Instantiate(prefab, holder.transform);
            foreach (var mb in t.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
            var rb = t.GetComponent<Rigidbody>();
            if (rb != null) DestroyImmediate(rb);
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            t.name = "DisplayTank";
            t.transform.SetParent(null);
            t.transform.SetPositionAndRotation(position, Quaternion.identity);
            Destroy(holder);
            return t;
        }

        void Awake()
        {
            GameSettings.ApplyAll();
            SetupScene();

            var spec = TankSpec.Get(SaveSystem.Data.selectedTankId);
            for (int i = 0; i < TankSpec.All.Length; i++)
                if (TankSpec.All[i] == spec) index = i;

            BuildUI();
            ShowTank();
        }

        void SetupScene()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            camT = cam.transform;
            cam.farClipPlane = 300f;

            Light sun = null;
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            sun.shadows = GameSettings.GraphicsQuality == GameSettings.QualityLow ? LightShadows.None : LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.42f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.18f);

            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            floor.name = "GarageFloor";
            floor.transform.localScale = new Vector3(60f, 0.1f, 60f);
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            Destroy(floor.GetComponent<Collider>());
            var fm = new Material(s); fm.SetColor("_BaseColor", new Color(0.35f, 0.34f, 0.31f)); fm.color = new Color(0.35f, 0.34f, 0.31f);
            floor.GetComponent<Renderer>().sharedMaterial = fm;

            var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = "Turntable";
            pad.transform.localScale = new Vector3(9f, 0.08f, 9f);
            pad.transform.position = new Vector3(0f, 0.04f, 0f);
            Destroy(pad.GetComponent<Collider>());
            var pm = new Material(s); pm.SetColor("_BaseColor", new Color(0.2f, 0.22f, 0.2f)); pm.color = new Color(0.2f, 0.22f, 0.2f);
            pad.GetComponent<Renderer>().sharedMaterial = pm;
        }

        void ShowTank()
        {
            if (tankObject == null) tankObject = CreateDisplayTank(playerTankPrefab, new Vector3(0f, 0.1f, 0f));

            var spec = TankSpec.All[index];
            var block = new MaterialPropertyBlock();
            foreach (var r in tankObject.GetComponentsInChildren<Renderer>())
            {
                if (spec.playable) { r.SetPropertyBlock(null); }
                else
                {
                    r.GetPropertyBlock(block);
                    block.SetColor("_BaseColor", new Color(0.15f, 0.15f, 0.17f));
                    r.SetPropertyBlock(block);
                }
            }

            nameText.text = spec.displayName;
            descText.text = spec.description;
            specText.text =
                "HEALTH        " + spec.health + "\n" +
                "ARMOR         " + Mathf.RoundToInt(spec.armor * 100f) + " %\n" +
                "TOP SPEED     " + spec.topSpeedKmh.ToString("0") + " km/h\n" +
                "SHELL DAMAGE  " + spec.damage.ToString("0") + "\n" +
                "RELOAD        " + spec.reloadSeconds.ToString("0.0") + " s\n" +
                "AMMUNITION    " + spec.ammo;

            bool selected = SaveSystem.Data.selectedTankId == spec.id;
            selectButton.interactable = spec.playable && SaveSystem.IsTankUnlocked(spec.id) && !selected;
            selectLabel.text = !spec.playable ? "LOCKED" : (selected ? "SELECTED" : "SELECT");
        }

        void BuildUI()
        {
            var canvas = UIFactory.CreateCanvas("GarageCanvas", 1);

            // Full-screen drag surface (created first so everything else sits on top).
            var dragImg = UIFactory.Fill(canvas.transform, "DragArea", new Color(0f, 0f, 0f, 0.001f));
            dragImg.gameObject.AddComponent<GarageDragArea>().Dragged = d => yaw += d.x * 0.35f;

            var safe = UIFactory.SafeArea(canvas.transform);
            Vector2 tl = new Vector2(0f, 1f), bl = Vector2.zero, br = new Vector2(1f, 0f), tc = new Vector2(0.5f, 1f);

            UIFactory.Box(safe, "SpecPanel", tl, new Vector2(330f, -290f), new Vector2(620f, 480f), UIFactory.Panel);
            UIFactory.LabelAt(safe, "TANK GARAGE", 54, TextAnchor.MiddleCenter, UIFactory.Sand, tc, new Vector2(0f, -50f), new Vector2(700f, 80f));
            nameText = UIFactory.LabelAt(safe, "", 38, TextAnchor.MiddleLeft, Color.white, tl, new Vector2(340f, -90f), new Vector2(560f, 50f));
            specText = UIFactory.LabelAt(safe, "", 28, TextAnchor.UpperLeft, UIFactory.Sand, tl, new Vector2(340f, -250f), new Vector2(560f, 230f));
            descText = UIFactory.LabelAt(safe, "", 24, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.8f), tl, new Vector2(340f, -430f), new Vector2(560f, 100f));

            UIFactory.MakeButton(safe, "<", tl, new Vector2(90f, -580f), new Vector2(110f, 80f), UIFactory.Olive, () => Step(-1), 40);
            UIFactory.MakeButton(safe, ">", tl, new Vector2(570f, -580f), new Vector2(110f, 80f), UIFactory.Olive, () => Step(1), 40);
            selectButton = UIFactory.MakeButton(safe, "SELECT", tl, new Vector2(330f, -580f), new Vector2(300f, 80f), UIFactory.Olive, OnSelect, 34);
            selectLabel = selectButton.GetComponentInChildren<Text>();

            UIFactory.MakeButton(safe, "BACK", bl, new Vector2(150f, 70f), new Vector2(240f, 80f), UIFactory.Danger,
                () => SceneLoader.Load(SceneLoader.MainMenu), 34);
            UIFactory.MakeButton(safe, "+", br, new Vector2(-80f, 200f), new Vector2(100f, 100f), UIFactory.Olive, () => zoom = Mathf.Clamp01(zoom + 0.15f), 46);
            UIFactory.MakeButton(safe, "-", br, new Vector2(-80f, 80f), new Vector2(100f, 100f), UIFactory.Olive, () => zoom = Mathf.Clamp01(zoom - 0.15f), 46);
            UIFactory.LabelAt(safe, "Drag to rotate  |  Pinch or +/- to zoom", 24, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f),
                new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(800f, 40f));
        }

        void Step(int dir)
        {
            index = (index + dir + TankSpec.All.Length) % TankSpec.All.Length;
            ShowTank();
        }

        void OnSelect()
        {
            var spec = TankSpec.All[index];
            if (!spec.playable) return;
            SaveSystem.Data.selectedTankId = spec.id;
            SaveSystem.Save();
            ShowTank();
        }

        void Update()
        {
            if (Input.touchCount == 2)
            {
                float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
                if (Input.GetTouch(1).phase == TouchPhase.Began) lastPinch = d;
                zoom = Mathf.Clamp01(zoom + (d - lastPinch) * 0.002f);
                lastPinch = d;
            }
            zoom = Mathf.Clamp01(zoom + Input.mouseScrollDelta.y * 0.05f);

            if (camT == null) return;
            float radius = Mathf.Lerp(18f, 8f, zoom);
            Vector3 target = new Vector3(0f, 1.3f, 0f);
            Quaternion rot = Quaternion.Euler(16f, yaw, 0f);
            camT.position = target + rot * Vector3.back * radius;
            camT.LookAt(target);
        }
    }

    /// <summary>Forwards drag deltas of a UI surface.</summary>
    public class GarageDragArea : MonoBehaviour, IDragHandler
    {
        public System.Action<Vector2> Dragged;

        public void OnDrag(PointerEventData e)
        {
            if (Dragged != null) Dragged(e.delta);
        }
    }
}
