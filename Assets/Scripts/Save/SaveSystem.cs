using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TankCommander
{
    /// <summary>Serializable save container (JSON via JsonUtility).</summary>
    [System.Serializable]
    public class SaveData
    {
        public int version = 1;
        public int highestMissionUnlocked = 1;
        public int missionsCompleted = 0;
        public int bestKillsMission01 = 0;
        public float masterVolume = 1f;
        public float sfxVolume = 1f;
        public float musicVolume = 0.6f;
        public float lookSensitivity = 1f;
        public int graphicsQuality = 1; // 0 = Low, 1 = Medium
        public string selectedTankId = "tc1_desert_lion";
        public List<string> unlockedTanks = new List<string> { "tc1_desert_lion" };
    }

    /// <summary>
    /// Offline local persistence. Writes a JSON file to Application.persistentDataPath
    /// using a temp-file + replace strategy to avoid corrupt saves.
    /// </summary>
    public static class SaveSystem
    {
        static SaveData data;

        static string FilePath
        {
            get { return Path.Combine(Application.persistentDataPath, "tank_commander_save.json"); }
        }

        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = null;
            try
            {
                if (File.Exists(FilePath))
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SaveSystem] Could not read save, using defaults: " + e.Message);
            }

            if (data == null) data = new SaveData();
            if (data.unlockedTanks == null || data.unlockedTanks.Count == 0)
                data.unlockedTanks = new List<string> { "tc1_desert_lion" };
            data.graphicsQuality = Mathf.Clamp(data.graphicsQuality, 0, 1);
        }

        public static void Save()
        {
            if (data == null) return;
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[SaveSystem] Could not write save: " + e.Message);
            }
        }

        public static void CompleteMission(int missionNumber, int kills)
        {
            var d = Data;
            if (missionNumber > d.missionsCompleted) d.missionsCompleted = missionNumber;
            if (d.highestMissionUnlocked < missionNumber + 1) d.highestMissionUnlocked = missionNumber + 1;
            if (missionNumber == 1 && kills > d.bestKillsMission01) d.bestKillsMission01 = kills;
            Save();
        }

        public static bool IsTankUnlocked(string id)
        {
            return Data.unlockedTanks.Contains(id);
        }

        public static void ResetAll()
        {
            data = new SaveData();
            Save();
        }
    }
}
