using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Pooled effect used for explosions, muzzle flashes and impacts.
    /// Particle systems are built in code once and reused (fire, smoke, sparks + a short light flash).
    /// </summary>
    public class ExplosionController : MonoBehaviour
    {
        public enum Kind { Explosion, MuzzleFlash, Impact }

        public float lifetime = 3f;

        static Material particleMaterial;
        static Texture2D softTexture;

        ParticleSystem fire, smoke, sparks;
        Light flash;
        float stopAt;
        float flashPeak;
        bool built;

        public static Material ParticleMaterial
        {
            get
            {
                if (particleMaterial == null)
                {
                    Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (sh == null) sh = Shader.Find("Sprites/Default");
                    particleMaterial = new Material(sh);
                    particleMaterial.SetFloat("_Surface", 1f);
                    particleMaterial.SetFloat("_Blend", 0f);
                    particleMaterial.SetFloat("_SrcBlend", 5f);
                    particleMaterial.SetFloat("_DstBlend", 10f);
                    particleMaterial.SetFloat("_ZWrite", 0f);
                    particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    particleMaterial.renderQueue = 3000;
                    particleMaterial.SetTexture("_BaseMap", SoftTexture());
                    particleMaterial.mainTexture = SoftTexture();
                }
                return particleMaterial;
            }
        }

        static Texture2D SoftTexture()
        {
            if (softTexture != null) return softTexture;
            const int s = 32;
            softTexture = new Texture2D(s, s, TextureFormat.RGBA32, false);
            softTexture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2f - 1f, dy = (y + 0.5f) / s * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a;
                    softTexture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            softTexture.Apply(false, true);
            return softTexture;
        }

        public static ExplosionController Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Kind kind, float scale)
        {
            if (prefab == null) return null;
            var go = ObjectPool.Get(prefab, position, rotation);
            var e = go.GetComponent<ExplosionController>();
            if (e == null) { ObjectPool.Release(go); return null; }
            e.Play(kind, scale);
            return e;
        }

        ParticleSystem MakeSystem(string objName, Color c0, Color c1, float size, float life, float speed, float gravity, bool grow)
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var em = ps.emission;
            em.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            if (grow)
            {
                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.6f));
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        void Build()
        {
            if (built) return;
            built = true;
            fire = MakeSystem("Fire", new Color(1f, 0.85f, 0.3f, 0.9f), new Color(1f, 0.35f, 0.05f, 0.9f), 1.6f, 0.7f, 6f, -0.1f, true);
            smoke = MakeSystem("Smoke", new Color(0.25f, 0.25f, 0.25f, 0.7f), new Color(0.45f, 0.4f, 0.35f, 0.6f), 2.4f, 2.2f, 2.5f, -0.05f, true);
            sparks = MakeSystem("Sparks", new Color(1f, 0.9f, 0.5f, 1f), new Color(1f, 0.6f, 0.2f, 1f), 0.18f, 0.9f, 14f, 1.2f, false);

            var lg = new GameObject("Flash");
            lg.transform.SetParent(transform, false);
            flash = lg.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.7f, 0.35f);
            flash.shadows = LightShadows.None;
            flash.range = 12f;
            flash.intensity = 0f;
        }

        void Awake() { Build(); }

        public void Play(Kind kind, float scale)
        {
            Build();
            transform.localScale = Vector3.one * Mathf.Max(0.1f, scale);
            int nf, ns, nsp; float light; float vol;
            switch (kind)
            {
                case Kind.MuzzleFlash: nf = 8; ns = 10; nsp = 6; light = 3f; vol = 0f; break;
                case Kind.Impact: nf = 10; ns = 12; nsp = 16; light = 2f; vol = 0.6f; break;
                default: nf = 28; ns = 24; nsp = 30; light = 6f; vol = 1f; break;
            }
            Burst(fire, nf); Burst(smoke, ns); Burst(sparks, nsp);
            flashPeak = light;
            flash.intensity = light;
            stopAt = Time.time + lifetime;
            if (vol > 0f) ProceduralAudio.PlayAt(ProceduralAudio.Explosion, transform.position, vol);
        }

        static void Burst(ParticleSystem ps, int count)
        {
            ps.Clear();
            ps.Play();
            ps.Emit(count);
        }

        void Update()
        {
            if (flash != null && flash.intensity > 0f)
                flash.intensity = Mathf.MoveTowards(flash.intensity, 0f, flashPeak * 6f * Time.deltaTime);
            if (Time.time >= stopAt) ObjectPool.Release(gameObject);
        }
    }
}
