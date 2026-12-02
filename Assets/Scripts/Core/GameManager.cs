using UnityEngine;

namespace TankCommander
{
    public enum GameState { Playing, Paused, Victory, Defeat }

    /// <summary>Owns the high-level state of a battle scene (play / pause / victory / defeat).</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; }
        public Transform PlayerTank { get; set; }
        public event System.Action<GameState> StateChanged;

        void Awake()
        {
            Instance = this;
            State = GameState.Playing;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSettings.ApplyAll();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        }

        void SetState(GameState s)
        {
            State = s;
            if (StateChanged != null) StateChanged(s);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            SetState(GameState.Paused);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SetState(GameState.Playing);
        }

        public void Victory()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Victory);
        }

        public void Defeat()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Defeat);
        }

        public void Restart() { SceneLoader.ReloadCurrent(); }
        public void QuitToMenu() { SceneLoader.Load(SceneLoader.MainMenu); }
    }
}
