#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TankCommander;

namespace AlAwniLab.Build
{
    /// <summary>
    /// Editor-side validation: loads every scene and prefab, checks for missing script references
    /// and verifies the required components exist. Run from the menu or with
    /// -executeMethod AlAwniLab.Build.ProjectValidator.ValidateBatch
    /// </summary>
    public static class ProjectValidator
    {
        static readonly string[] Scenes =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/TankGarage.unity",
            "Assets/Scenes/BattleDesert.unity"
        };

        static readonly string[] Prefabs =
        {
            "Assets/Prefabs/PlayerTank.prefab",
            "Assets/Prefabs/EnemyTank.prefab",
            "Assets/Prefabs/TankProjectile.prefab",
            "Assets/Prefabs/Explosion.prefab"
        };

        [MenuItem("Tank Commander/Validate Project")]
        public static void ValidateMenu()
        {
            Debug.Log(Run() ? "[Validator] Project validation PASSED." : "[Validator] Project validation FAILED (see errors).");
        }

        public static void ValidateBatch()
        {
            ProjectBootstrap.EnsureConfigured();
            EditorApplication.Exit(Run() ? 0 : 1);
        }

        public static bool Run()
        {
            bool ok = true;

            foreach (var p in Prefabs)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go == null) { Debug.LogError("[Validator] Prefab missing or invalid: " + p); ok = false; continue; }
                ok &= NoMissingScripts(go, p);
            }

            ok &= Require<TankController>("Assets/Prefabs/PlayerTank.prefab");
            ok &= Require<TankTurretController>("Assets/Prefabs/PlayerTank.prefab");
            ok &= Require<TankWeaponSystem>("Assets/Prefabs/PlayerTank.prefab");
            ok &= Require<TankHealth>("Assets/Prefabs/PlayerTank.prefab");
            ok &= Require<EnemyTankAI>("Assets/Prefabs/EnemyTank.prefab");
            ok &= Require<EnemyCombat>("Assets/Prefabs/EnemyTank.prefab");
            ok &= Require<EnemyDetection>("Assets/Prefabs/EnemyTank.prefab");
            ok &= Require<ProjectileController>("Assets/Prefabs/TankProjectile.prefab");
            ok &= Require<ExplosionController>("Assets/Prefabs/Explosion.prefab");

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var s in Scenes)
            {
                if (!File.Exists(Path.Combine(projectRoot, s))) { Debug.LogError("[Validator] Scene file missing: " + s); ok = false; continue; }
                var scene = EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
                if (!scene.IsValid() || scene.rootCount == 0)
                {
                    Debug.LogError("[Validator] Scene failed to load or is empty: " + s);
                    ok = false;
                    continue;
                }
                foreach (var root in scene.GetRootGameObjects()) ok &= NoMissingScripts(root, s);
            }
            return ok;
        }

        static bool Require<T>(string prefabPath) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (go == null) return false;
            if (go.GetComponentInChildren<T>(true) != null) return true;
            Debug.LogError("[Validator] " + prefabPath + " is missing component " + typeof(T).Name);
            return false;
        }

        static bool NoMissingScripts(GameObject root, string context)
        {
            bool ok = true;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0)
                {
                    Debug.LogError("[Validator] " + missing + " missing script(s) on '" + t.name + "' in " + context);
                    ok = false;
                }
            }
            return ok;
        }
    }
}
#endif
