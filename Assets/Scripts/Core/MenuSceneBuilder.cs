using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Main menu 3D background: a display tank (built from the player prefab, scripts stripped)
    /// drives in a circle on a desert plain while the turret sweeps.
    /// </summary>
    public class MenuSceneBuilder : MonoBehaviour
    {
        public GameObject playerTankPrefab;

        Transform tank, turret, cam;
        float t;

        void Awake()
        {
            GameSettings.ApplyAll();

            Light sun = null;
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.color = new Color(1f, 0.88f, 0.7f);
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(28f, -55f, 0f);
            sun.shadows = GameSettings.GraphicsQuality == GameSettings.QualityLow ? LightShadows.None : LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.6f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.44f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.25f, 0.2f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.82f, 0.72f, 0.58f);
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 220f;

            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            Material sand = new Material(s);
            sand.SetColor("_BaseColor", new Color(0.84f, 0.72f, 0.5f)); sand.color = new Color(0.84f, 0.72f, 0.5f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            Destroy(ground.GetComponent<Collider>());
            ground.GetComponent<Renderer>().sharedMaterial = sand;

            Random.InitState(7);
            for (int i = 0; i < 10; i++)
            {
                var dune = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dune.name = "Dune";
                Destroy(dune.GetComponent<Collider>());
                float a = i / 10f * Mathf.PI * 2f;
                float r = Random.Range(70f, 110f);
                Vector3 sc = new Vector3(Random.Range(40f, 70f), Random.Range(8f, 16f), Random.Range(30f, 50f));
                dune.transform.position = new Vector3(Mathf.Cos(a) * r, -sc.y * 0.25f, Mathf.Sin(a) * r);
                dune.transform.localScale = sc;
                dune.GetComponent<Renderer>().sharedMaterial = sand;
            }

            var go = GarageController.CreateDisplayTank(playerTankPrefab, Vector3.zero);
            tank = go.transform;
            turret = tank.Find("Turret");

            var camObj = Camera.main;
            if (camObj == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                camObj = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            cam = camObj.transform;
            cam.position = new Vector3(-6f, 6f, -34f);
            cam.LookAt(new Vector3(0f, 1.5f, 0f));

            ProceduralAudio.CreateAmbientSource(transform);
            gameObject.AddComponent<MainMenuController>();
        }

        void Update()
        {
            t += Time.deltaTime;
            if (tank == null) return;
            float a = t * 0.22f;
            const float radius = 13f;
            tank.position = new Vector3(Mathf.Sin(a) * radius, 0.05f, Mathf.Cos(a) * radius - 4f);
            Vector3 tangent = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
            tank.rotation = Quaternion.LookRotation(tangent);
            if (turret != null) turret.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.6f) * 55f, 0f);
        }
    }
}
