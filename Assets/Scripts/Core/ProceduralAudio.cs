using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// Generates all sound effects mathematically at runtime (no audio files, no copyright issues).
    /// These are simple synthesized prototype sounds, not recordings of real vehicles.
    /// </summary>
    public static class ProceduralAudio
    {
        const int Rate = 22050;
        static AudioClip engine, track, cannon, reload, explosion, ambient, click;
        static AudioSource uiSource;

        public static AudioClip Engine { get { if (engine == null) engine = MakeEngine(); return engine; } }
        public static AudioClip Track { get { if (track == null) track = MakeTrack(); return track; } }
        public static AudioClip Cannon { get { if (cannon == null) cannon = MakeCannon(); return cannon; } }
        public static AudioClip Reload { get { if (reload == null) reload = MakeReload(); return reload; } }
        public static AudioClip Explosion { get { if (explosion == null) explosion = MakeExplosion(); return explosion; } }
        public static AudioClip Ambient { get { if (ambient == null) ambient = MakeAmbient(); return ambient; } }
        public static AudioClip Click { get { if (click == null) click = MakeClick(); return click; } }

        public static void PlayAt(AudioClip clip, Vector3 position, float volume)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, position, Mathf.Clamp01(volume * GameSettings.SfxVolume));
        }

        public static void Play2D(AudioClip clip, float volume)
        {
            if (clip == null) return;
            if (uiSource == null)
            {
                var go = new GameObject("UIAudio");
                Object.DontDestroyOnLoad(go);
                uiSource = go.AddComponent<AudioSource>();
                uiSource.spatialBlend = 0f;
                uiSource.playOnAwake = false;
            }
            uiSource.PlayOneShot(clip, Mathf.Clamp01(volume * GameSettings.SfxVolume));
        }

        public static void PlayClick() { Play2D(Click, 0.8f); }

        /// <summary>Creates a looping ambient wind source (volume follows the music slider).</summary>
        public static AudioSource CreateAmbientSource(Transform parent)
        {
            var go = new GameObject("AmbientAudio");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = Ambient;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = Mathf.Clamp01(GameSettings.MusicVolume);
            s.Play();
            return s;
        }

        static AudioClip Build(string name, float[] d)
        {
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
            var c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        static float Noise(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }

        static AudioClip MakeEngine()
        {
            int n = Rate; var d = new float[n]; var rng = new System.Random(11); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += (Noise(rng) - lp) * 0.08f;
                float s = 0.45f * Mathf.Sin(2f * Mathf.PI * 30f * t)
                        + 0.30f * Mathf.Sin(2f * Mathf.PI * 60f * t)
                        + 0.18f * Mathf.Sin(2f * Mathf.PI * 90f * t)
                        + 0.10f * (((t * 45f) % 1f) * 2f - 1f);
                s *= 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 10f * t);
                d[i] = (s + lp * 0.35f) * 0.6f;
            }
            return Build("pc_engine", d);
        }

        static AudioClip MakeTrack()
        {
            int n = Rate; var d = new float[n]; var rng = new System.Random(21); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += (Noise(rng) - lp) * 0.15f;
                float frac = (t * 7f) % 1f;
                float clank = Mathf.Pow(1f - frac, 8f) * Noise(rng);
                d[i] = lp * 0.5f + clank * 0.45f;
            }
            return Build("pc_track", d);
        }

        static AudioClip MakeCannon()
        {
            int n = (int)(Rate * 1.4f); var d = new float[n]; var rng = new System.Random(31); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += (Noise(rng) - lp) * 0.25f;
                float env = Mathf.Exp(-t * 6f);
                float thump = Mathf.Sin(2f * Mathf.PI * (85f * t - 20f * t * t));
                float crack = Noise(rng) * Mathf.Exp(-t * 55f);
                d[i] = (lp * 0.9f + thump * 0.9f) * env + crack * 0.8f;
            }
            return Build("pc_cannon", d);
        }

        static AudioClip MakeReload()
        {
            int n = Rate; var d = new float[n]; var rng = new System.Random(41);
            float[] hits = { 0.08f, 0.60f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate; float s = 0f;
                for (int h = 0; h < hits.Length; h++)
                {
                    float dt = t - hits[h];
                    if (dt > 0f) s += (Mathf.Sin(2f * Mathf.PI * 700f * dt) * 0.5f + Noise(rng) * 0.4f) * Mathf.Exp(-dt * 45f);
                }
                d[i] = s * 0.8f;
            }
            return Build("pc_reload", d);
        }

        static AudioClip MakeExplosion()
        {
            int n = (int)(Rate * 2.5f); var d = new float[n]; var rng = new System.Random(51); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += (Noise(rng) - lp) * Mathf.Lerp(0.2f, 0.03f, Mathf.Clamp01(t));
                float env = Mathf.Exp(-t * 1.8f);
                float boom = Mathf.Sin(2f * Mathf.PI * 45f * t) * Mathf.Exp(-t * 2.5f);
                float crack = Noise(rng) * Mathf.Exp(-t * 40f);
                d[i] = (lp * 1.8f + boom * 0.7f) * env + crack * 0.6f;
            }
            return Build("pc_explosion", d);
        }

        static AudioClip MakeAmbient()
        {
            int n = Rate * 4; var d = new float[n]; var rng = new System.Random(61); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += (Noise(rng) - lp) * 0.012f;
                d[i] = lp * 5f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 4f));
            }
            return Build("pc_ambient_wind", d);
        }

        static AudioClip MakeClick()
        {
            int n = (int)(Rate * 0.07f); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                d[i] = Mathf.Sin(2f * Mathf.PI * 1400f * t) * Mathf.Exp(-t * 60f) * 0.7f;
            }
            return Build("pc_click", d);
        }
    }
}
