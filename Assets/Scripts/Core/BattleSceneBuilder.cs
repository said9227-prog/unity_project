using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TankCommander
{
    /// <summary>
    /// Builds MISSION 01 - DESERT OUTPOST at scene start and wires all gameplay systems.
    /// The battlefield is a functional PROTOTYPE made from Unity primitives (no 3D art assets are
    /// bundled). Roads, buildings, towers, barriers, dunes and rocks are placeholder geometry.
    /// Prefab references are serialized in BattleDesert.unity.
    /// </summary>
    public class BattleSceneBuilder : MonoBehaviour
    {
        public GameObject playerTankPrefab;
        public GameObject enemyTankPrefab;
        public GameObject projectilePrefab;
        public GameObject explosionPrefab;

        static readonly Vector3 PlayerSpawn = new Vector3(0f, 0.05f, -80f);
        static readonly Vector3 MarkerPosition = new Vector3(0f, 0f, 168f);
        static readonly Vector3[] EnemySpawns =
        {
            new Vector3(-14f, 0.05f, 92f), new Vector3(16f, 0.05f, 96f), new Vector3(-28f, 0.05f, 114f),
            new Vector3(32f, 0.05f, 120f), new Vector3(0f, 0.05f, 140f)
        };

        static readonly Color SandColor = new Color(0.84f, 0.72f, 0.50f);
        static readonly Color DuneColor = new Color(0.88f, 0.76f, 0.52f);
        static readonly Color RoadColor = new Color(0.20f, 0.20f, 0.22f);
        static readonly Color LineColor = new Color(0.85f, 0.80f, 0.55f);
        static readonly Color ConcreteColor = new Color(0.55f, 0.54f, 0.50f);
        static readonly Color BuildingColor = new Color(0.60f, 0.55f, 0.45f);
        static readonly Color DarkColor = new Color(0.12f, 0.12f, 0.12f);
        static readonly Color SteelColor = new Color(0.35f, 0.37f, 0.35f);
        static readonly Color HescoColor = new Color(0.65f, 0.60f, 0.46f);
        static readonly Color RockColor = new Color(0.47f, 0.42f, 0.35f);

        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        Transform envRoot, staticRoot, towerRoot;

        void Awake()
        {
            Random.InitState(1337);
            GameSettings.ApplyAll();
            SetupLighting();
            BuildEnvironment();
            BuildGameplay();
        }

        // ---------------------------------------------------------------- lighting

        void SetupLighting()
        {
            Light sun = null;
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                var g = new GameObject("Sun");
                sun = g.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.color = new Color(1f, 0.95f, 0.82f);
            sun.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            sun.shadows = GameSettings.GraphicsQuality == GameSettings.QualityLow ? LightShadows.None : LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.45f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.25f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.82f, 0.74f, 0.60f);
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 380f;
        }

        // ---------------------------------------------------------------- environment helpers

        Material Mat(Color c, float smoothness = 0.08f)
        {
            Material m;
            if (materials.TryGetValue(c, out m)) return m;
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            m = new Material(s);
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            m.SetFloat("_Smoothness", smoothness);
            materials[c] = m;
            return m;
        }

        GameObject Prim(PrimitiveType type, string objName, Transform parent, Vector3 pos, Vector3 scale, Color color,
            bool collider = true, float yaw = 0f, bool castShadow = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = objName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat(color);
            if (!castShadow) r.shadowCastingMode = ShadowCastingMode.Off;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
            go.isStatic = true;
            return go;
        }

        Texture2D MakeSandTexture()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color a = new Color(0.78f, 0.66f, 0.45f), b = new Color(0.92f, 0.80f, 0.58f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float u = (float)x / s * Mathf.PI * 2f, v = (float)y / s * Mathf.PI * 2f;
                    float n = 0.5f + 0.25f * Mathf.Sin(u * 3f + 1.3f) * Mathf.Sin(v * 2f + 0.7f)
                                   + 0.15f * Mathf.Sin(u * 7f) * Mathf.Sin(v * 5f + 2f)
                                   + (Random.value - 0.5f) * 0.12f;
                    tex.SetPixel(x, y, Color.Lerp(a, b, Mathf.Clamp01(n)));
                }
            tex.Apply(true, false);
            return tex;
        }

        // ---------------------------------------------------------------- environment

        void BuildEnvironment()
        {
            envRoot = new GameObject("Environment").transform;
            staticRoot = new GameObject("StaticGeometry").transform;
            staticRoot.SetParent(envRoot, false);
            towerRoot = new GameObject("Watchtowers").transform;
            towerRoot.SetParent(envRoot, false);

            // Ground (top surface at y = 0) with a tiling procedural sand texture.
            var ground = Prim(PrimitiveType.Cube, "Ground", staticRoot, new Vector3(0f, -0.5f, 0f), new Vector3(500f, 1f, 500f), SandColor, true, 0f, false);
            var gm = new Material(Mat(SandColor));
            gm.SetTexture("_BaseMap", MakeSandTexture());
            gm.SetTextureScale("_BaseMap", new Vector2(70f, 70f));
            gm.SetColor("_BaseColor", Color.white);
            ground.GetComponent<Renderer>().sharedMaterial = gm;

            // Military roads: main north-south road, east-west crossroad and a concrete apron.
            Prim(PrimitiveType.Cube, "MainRoad", staticRoot, new Vector3(0f, 0.03f, 0f), new Vector3(10f, 0.06f, 360f), RoadColor, false, 0f, false);
            Prim(PrimitiveType.Cube, "CrossRoad", staticRoot, new Vector3(0f, 0.035f, 30f), new Vector3(180f, 0.06f, 9f), RoadColor, false, 0f, false);
            Prim(PrimitiveType.Cube, "OutpostApron", staticRoot, new Vector3(0f, 0.04f, 107f), new Vector3(70f, 0.08f, 100f), ConcreteColor, false, 0f, false);
            for (float z = -170f; z <= 170f; z += 10f)
            {
                if (z > 55f && z < 160f) continue;
                Prim(PrimitiveType.Cube, "RoadLine", staticRoot, new Vector3(0f, 0.065f, z), new Vector3(0.3f, 0.02f, 3.5f), LineColor, false, 0f, false);
            }

            // Dunes (visual only, no colliders so the tank never snags).
            for (int i = 0; i < 26; i++)
            {
                float side = Random.value < 0.5f ? -1f : 1f;
                float x = side * Random.Range(40f, 175f);
                float z = Random.Range(-175f, 175f);
                Vector3 sc = new Vector3(Random.Range(30f, 70f), Random.Range(5f, 12f), Random.Range(25f, 55f));
                Prim(PrimitiveType.Sphere, "Dune", staticRoot, new Vector3(x, -sc.y * 0.25f, z), sc, DuneColor, false, Random.Range(0f, 180f), false);
            }

            BuildOutpost();
            BuildRocks();

            // Invisible boundary walls.
            Wall(new Vector3(0f, 10f, 195f), new Vector3(400f, 30f, 4f));
            Wall(new Vector3(0f, 10f, -195f), new Vector3(400f, 30f, 4f));
            Wall(new Vector3(195f, 10f, 0f), new Vector3(4f, 30f, 400f));
            Wall(new Vector3(-195f, 10f, 0f), new Vector3(4f, 30f, 400f));

            StaticBatchingUtility.Combine(staticRoot.gameObject);
        }

        void Wall(Vector3 pos, Vector3 size)
        {
            var g = new GameObject("BoundaryWall");
            g.transform.SetParent(envRoot, false);
            g.transform.position = pos;
            g.AddComponent<BoxCollider>().size = size;
        }

        void BuildOutpost()
        {
            Building("Headquarters", new Vector3(-24f, 0f, 128f), new Vector3(14f, 6f, 10f));
            Building("Barracks", new Vector3(24f, 0f, 106f), new Vector3(12f, 4.5f, 8f));
            Building("Depot", new Vector3(24f, 0f, 136f), new Vector3(10f, 5f, 10f));

            Tower(new Vector3(-40f, 0f, 62f));
            Tower(new Vector3(40f, 0f, 62f));
            Tower(new Vector3(-40f, 0f, 152f));
            Tower(new Vector3(40f, 0f, 152f));

            // Defensive barrier lines with a gap for the road.
            for (float x = -38f; x <= 38f; x += 3.4f)
            {
                if (Mathf.Abs(x) < 9f) continue;
                Barrier(new Vector3(x, 0f, 60f), 0f);
                Barrier(new Vector3(x, 0f, 154f), 0f);
            }
            for (float z = 63f; z <= 152f; z += 3.4f)
            {
                Barrier(new Vector3(-38f, 0f, z), 90f);
                Barrier(new Vector3(38f, 0f, z), 90f);
            }

            // Anti-tank obstacles near the road.
            Prim(PrimitiveType.Cube, "TankTrap", staticRoot, new Vector3(-7f, 0.6f, 48f), new Vector3(0.8f, 1.2f, 3.2f), SteelColor, true, 45f);
            Prim(PrimitiveType.Cube, "TankTrap", staticRoot, new Vector3(-7f, 0.6f, 48f), new Vector3(0.8f, 1.2f, 3.2f), SteelColor, true, -45f);
            Prim(PrimitiveType.Cube, "TankTrap", staticRoot, new Vector3(7f, 0.6f, 48f), new Vector3(0.8f, 1.2f, 3.2f), SteelColor, true, 45f);
            Prim(PrimitiveType.Cube, "TankTrap", staticRoot, new Vector3(7f, 0.6f, 48f), new Vector3(0.8f, 1.2f, 3.2f), SteelColor, true, -45f);
        }

        void Building(string objName, Vector3 pos, Vector3 size)
        {
            Prim(PrimitiveType.Cube, objName, staticRoot, new Vector3(pos.x, size.y * 0.5f, pos.z), size, BuildingColor);
            Prim(PrimitiveType.Cube, objName + "_Roof", staticRoot, new Vector3(pos.x, size.y + 0.2f, pos.z), new Vector3(size.x + 0.6f, 0.4f, size.z + 0.6f), ConcreteColor);
            Prim(PrimitiveType.Cube, objName + "_Door", staticRoot, new Vector3(pos.x, 1.2f, pos.z - size.z * 0.5f - 0.05f), new Vector3(2.2f, 2.4f, 0.1f), DarkColor, false);
        }

        void Barrier(Vector3 pos, float yaw)
        {
            Prim(PrimitiveType.Cube, "Barrier", staticRoot, new Vector3(pos.x, 0.75f, pos.z), new Vector3(3.2f, 1.5f, 1f), HescoColor, true, yaw);
        }

        void Tower(Vector3 pos)
        {
            var root = new GameObject("Watchtower").transform;
            root.SetParent(towerRoot, false);
            root.position = pos;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Prim(PrimitiveType.Cube, "Leg", root, new Vector3(sx * 1.4f, 4.5f, sz * 1.4f), new Vector3(0.4f, 9f, 0.4f), SteelColor);
            Prim(PrimitiveType.Cube, "Cabin", root, new Vector3(0f, 10f, 0f), new Vector3(4.2f, 2.4f, 4.2f), BuildingColor);
            Prim(PrimitiveType.Cube, "Roof", root, new Vector3(0f, 11.4f, 0f), new Vector3(5f, 0.3f, 5f), ConcreteColor);

            // LOD: cull the whole tower when it is a tiny speck on screen.
            var renderers = root.GetComponentsInChildren<Renderer>();
            var lod = root.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(0.02f, renderers) });
            lod.RecalculateBounds();
        }

        void BuildRocks()
        {
            int placed = 0, guard = 0;
            while (placed < 45 && guard++ < 400)
            {
                float x = Random.Range(-130f, 130f), z = Random.Range(-150f, 160f);
                if (Mathf.Abs(x) < 12f) continue;
                Vector3 p = new Vector3(x, 0f, z);
                if (Vector3.Distance(p, PlayerSpawn) < 18f) continue;
                bool blocked = false;
                for (int i = 0; i < EnemySpawns.Length; i++)
                    if (Vector3.Distance(p, EnemySpawns[i]) < 14f) { blocked = true; break; }
                if (blocked) continue;
                if (z > 55f && z < 160f && Mathf.Abs(x) < 46f) continue; // keep the outpost clear

                float s = Random.Range(1.4f, 3.8f);
                Prim(PrimitiveType.Sphere, "Rock", staticRoot, new Vector3(x, s * 0.2f, z), new Vector3(s, s * 0.7f, s * Random.Range(0.8f, 1.2f)), RockColor, true, Random.Range(0f, 180f));
                placed++;
            }
        }

        // ---------------------------------------------------------------- gameplay

        void BuildGameplay()
        {
            var sys = new GameObject("Systems");
            var gm = sys.AddComponent<GameManager>();
            var mission = sys.AddComponent<MissionManager>();
            sys.AddComponent<MobileControls>();
            var hud = sys.AddComponent<HUDController>();
            ProceduralAudio.CreateAmbientSource(sys.transform);

            // Player
            var player = Instantiate(playerTankPrefab, PlayerSpawn, Quaternion.identity);
            player.name = "PlayerTank";
            gm.PlayerTank = player.transform;
            var health = player.GetComponent<TankHealth>();
            var weapon = player.GetComponent<TankWeaponSystem>();
            var drive = player.GetComponent<TankController>();
            var turret = player.GetComponent<TankTurretController>();

            var spec = TankSpec.Get(SaveSystem.Data.selectedTankId);
            if (!spec.playable) spec = TankSpec.All[0];
            health.SetMax(spec.health, spec.armor);
            weapon.Configure(spec.ammo, spec.reloadSeconds, spec.damage);
            drive.maxForwardSpeed = spec.topSpeedKmh / 3.6f;

            // Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                cam = cg.AddComponent<Camera>();
                cg.AddComponent<AudioListener>();
            }
            var modes = cam.gameObject.AddComponent<CameraModeManager>();
            var camCtrl = cam.gameObject.AddComponent<TankCameraController>();
            camCtrl.Bind(player.transform, turret, modes);

            // Enemies
            var enemies = new List<TankHealth>();
            for (int i = 0; i < EnemySpawns.Length; i++)
            {
                Vector3 sp = EnemySpawns[i];
                Vector3 toPlayer = PlayerSpawn - sp; toPlayer.y = 0f;
                var e = Instantiate(enemyTankPrefab, sp, Quaternion.LookRotation(toPlayer));
                e.name = "EnemyTank_" + (i + 1);
                var ai = e.GetComponent<EnemyTankAI>();
                if (ai != null)
                    ai.SetPatrol(new[]
                    {
                        sp + new Vector3(8f, 0f, 5f), sp + new Vector3(8f, 0f, -5f),
                        sp + new Vector3(-8f, 0f, -5f), sp + new Vector3(-8f, 0f, 5f)
                    });
                enemies.Add(e.GetComponent<TankHealth>());
            }

            var marker = MissionMarker.Create(MarkerPosition, mission.markerRadius);
            mission.Setup(health, enemies, marker);
            hud.Bind(health, weapon, mission, modes);
        }
    }
}
