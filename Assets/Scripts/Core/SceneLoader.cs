using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TankCommander
{
    /// <summary>Loads scenes one at a time (Single mode) so only one level is ever in memory.</summary>
    public class SceneLoader : MonoBehaviour
    {
        public const string MainMenu = "MainMenu";
        public const string Battle = "BattleDesert";
        public const string Garage = "TankGarage";

        static SceneLoader instance;
        static bool loading;

        public static void Load(string sceneName)
        {
            if (loading) return;
            if (instance == null)
            {
                var go = new GameObject("SceneLoader");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SceneLoader>();
            }
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SaveSystem.Save();
            instance.StartCoroutine(instance.Run(sceneName));
        }

        public static void ReloadCurrent()
        {
            Load(SceneManager.GetActiveScene().name);
        }

        IEnumerator Run(string sceneName)
        {
            loading = true;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (op != null && !op.isDone) yield return null;
            loading = false;
        }
    }
}
