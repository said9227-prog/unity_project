using System.Collections.Generic;
using UnityEngine;

namespace TankCommander
{
    /// <summary>
    /// MISSION 01 - DESERT OUTPOST.
    /// Objective 1: destroy all enemy tanks. Objective 2: reach the extraction marker.
    /// Triggers victory/defeat on the GameManager and records progress in the save file.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public const int MissionNumber = 1;
        public const string MissionTitle = "MISSION 01 - DESERT OUTPOST";

        public static MissionManager Instance { get; private set; }

        public MissionObjective DestroyObjective { get; private set; }
        public MissionObjective ReachObjective { get; private set; }
        public string ObjectiveText { get; private set; }
        public int Kills { get; private set; }
        public float markerRadius = 9f;

        TankHealth player;
        MissionMarker marker;
        float nextCheck;

        void Awake()
        {
            Instance = this;
            ObjectiveText = "";
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Setup(TankHealth playerHealth, List<TankHealth> enemies, MissionMarker objectiveMarker)
        {
            player = playerHealth;
            marker = objectiveMarker;
            DestroyObjective = new MissionObjective("destroy", "Destroy all enemy tanks", enemies.Count);
            ReachObjective = new MissionObjective("reach", "Reach the extraction marker", 1);

            for (int i = 0; i < enemies.Count; i++) enemies[i].Died += OnEnemyDied;
            if (player != null) player.Died += OnPlayerDied;
            if (marker != null) marker.SetActive(false);
            Refresh();
        }

        void OnEnemyDied(TankHealth h)
        {
            Kills++;
            DestroyObjective.Advance();
            if (DestroyObjective.Complete && marker != null) marker.SetActive(true);
            Refresh();
        }

        void OnPlayerDied(TankHealth h)
        {
            if (GameManager.Instance != null) GameManager.Instance.Defeat();
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            if (DestroyObjective == null || !DestroyObjective.Complete || ReachObjective.Complete) return;
            if (player == null || player.IsDead || marker == null) return;

            Vector3 d = player.transform.position - marker.transform.position;
            d.y = 0f;
            if (d.magnitude <= markerRadius)
            {
                ReachObjective.Advance();
                Refresh();
                SaveSystem.CompleteMission(MissionNumber, Kills);
                if (GameManager.Instance != null) GameManager.Instance.Victory();
            }
        }

        void Refresh()
        {
            if (DestroyObjective == null) return;
            if (!DestroyObjective.Complete) ObjectiveText = "OBJECTIVE: " + DestroyObjective.Label;
            else if (!ReachObjective.Complete) ObjectiveText = "OBJECTIVE: " + ReachObjective.description;
            else ObjectiveText = "MISSION COMPLETE";
        }
    }
}
