using UnityEngine;

namespace TankCommander
{
    /// <summary>Engine and track-movement loops whose pitch/volume follow the tank speed.</summary>
    public class TankAudioController : MonoBehaviour
    {
        public bool isPlayer;

        AudioSource engine, tracks;
        TankController drive;

        void Awake()
        {
            drive = GetComponent<TankController>();
            engine = MakeSource(ProceduralAudio.Engine);
            tracks = MakeSource(ProceduralAudio.Track);
        }

        AudioSource MakeSource(AudioClip clip)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = isPlayer ? 0.3f : 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 6f;
            s.maxDistance = 70f;
            s.volume = 0f;
            s.Play();
            return s;
        }

        void Update()
        {
            if (drive == null) return;
            float n = Mathf.Clamp01(drive.NormalizedSpeed + Mathf.Abs(drive.TurnInput) * 0.4f);
            float sfx = GameSettings.SfxVolume;
            engine.pitch = Mathf.Lerp(0.75f, 1.5f, n);
            engine.volume = Mathf.Lerp(0.25f, 0.5f, n) * sfx * (isPlayer ? 1f : 0.8f);
            tracks.pitch = Mathf.Lerp(0.8f, 1.3f, n);
            tracks.volume = Mathf.Clamp01(n * 1.5f) * 0.35f * sfx;
        }

        void OnDisable()
        {
            if (engine != null) engine.Stop();
            if (tracks != null) tracks.Stop();
        }
    }
}
