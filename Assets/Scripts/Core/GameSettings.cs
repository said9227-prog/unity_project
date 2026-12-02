using UnityEngine;

namespace TankCommander
{
    /// <summary>Static facade over persisted settings: volume, sensitivity, graphics preset.</summary>
    public static class GameSettings
    {
        public const int QualityLow = 0;
        public const int QualityMedium = 1;

        public static float MasterVolume { get { return SaveSystem.Data.masterVolume; } }
        public static float SfxVolume { get { return SaveSystem.Data.sfxVolume; } }
        public static float MusicVolume { get { return SaveSystem.Data.musicVolume; } }
        public static float LookSensitivity { get { return SaveSystem.Data.lookSensitivity; } }
        public static int GraphicsQuality { get { return SaveSystem.Data.graphicsQuality; } }

        public static void SetMaster(float v) { SaveSystem.Data.masterVolume = Mathf.Clamp01(v); AudioListener.volume = SaveSystem.Data.masterVolume; }
        public static void SetSfx(float v) { SaveSystem.Data.sfxVolume = Mathf.Clamp01(v); }
        public static void SetMusic(float v) { SaveSystem.Data.musicVolume = Mathf.Clamp01(v); }
        public static void SetSensitivity(float v) { SaveSystem.Data.lookSensitivity = Mathf.Clamp(v, 0.3f, 2.5f); }

        public static void SetQuality(int level)
        {
            SaveSystem.Data.graphicsQuality = Mathf.Clamp(level, 0, 1);
            ApplyGraphics();
        }

        public static void ApplyGraphics()
        {
            int q = Mathf.Clamp(SaveSystem.Data.graphicsQuality, 0, 1);
            if (QualitySettings.names.Length > q) QualitySettings.SetQualityLevel(q, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = q == QualityLow ? 30 : 60;
            QualitySettings.lodBias = q == QualityLow ? 0.7f : 1f;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        public static void ApplyAudio()
        {
            AudioListener.volume = SaveSystem.Data.masterVolume;
        }

        public static void ApplyAll()
        {
            ApplyGraphics();
            ApplyAudio();
        }
    }

    /// <summary>Data-driven tank definition used by the garage and the battle scene.</summary>
    public class TankSpec
    {
        public string id;
        public string displayName;
        public string description;
        public int health;
        public float armor;          // 0..0.8 damage reduction
        public float topSpeedKmh;
        public float damage;
        public float reloadSeconds;
        public int ammo;
        public bool playable;

        public static readonly TankSpec[] All =
        {
            new TankSpec
            {
                id = "tc1_desert_lion", displayName = "TC-1 DESERT LION",
                description = "Balanced main battle tank prototype. Built from Unity primitives.",
                health = 200, armor = 0.15f, topSpeedKmh = 32f, damage = 45f, reloadSeconds = 2.5f, ammo = 40, playable = true
            },
            new TankSpec
            {
                id = "tc2_falcon", displayName = "TC-2 FALCON (LOCKED)",
                description = "Placeholder slot for a future tank. Not implemented in version 0.1.",
                health = 150, armor = 0.05f, topSpeedKmh = 45f, damage = 35f, reloadSeconds = 1.8f, ammo = 50, playable = false
            }
        };

        public static TankSpec Get(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].id == id) return All[i];
            return All[0];
        }
    }
}
