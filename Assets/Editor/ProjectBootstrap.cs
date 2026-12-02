#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AlAwniLab.Build
{
    /// <summary>
    /// Editor automation: creates the Low/Medium URP pipeline assets, assigns them to the quality levels
    /// and the default pipeline, and makes sure the shaders that are looked up by name at runtime
    /// are included in player builds. Runs on editor load and before every CI build.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        const string SettingsDir = "Assets/Settings";

        static ProjectBootstrap()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) EnsureConfigured();
            };
        }

        [MenuItem("Tank Commander/Configure URP and Shaders")]
        public static void EnsureConfigured()
        {
            try
            {
                var low = EnsureUrpAsset("Low");
                var medium = EnsureUrpAsset("Medium");
                if (low == null || medium == null) return;

                GraphicsSettings.defaultRenderPipeline = medium;
                int previous = QualitySettings.GetQualityLevel();
                for (int i = 0; i < QualitySettings.names.Length; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    QualitySettings.renderPipeline = i == 0 ? low : medium;
                }
                QualitySettings.SetQualityLevel(Mathf.Clamp(previous, 0, QualitySettings.names.Length - 1), false);

                EnsureAlwaysIncludedShaders();
                AssetDatabase.SaveAssets();
            }
            catch (Exception e)
            {
                Debug.LogError("[ProjectBootstrap] URP configuration failed: " + e);
            }
        }

        static UniversalRenderPipelineAsset EnsureUrpAsset(string level)
        {
            string assetPath = SettingsDir + "/TankCommander-URP-" + level + ".asset";
            string rendererPath = SettingsDir + "/TankCommander-URP-" + level + "-Renderer.asset";

            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(SettingsDir)) AssetDatabase.CreateFolder("Assets", "Settings");

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            var asset = UniversalRenderPipelineAsset.Create(rendererData);
            AssetDatabase.CreateAsset(asset, assetPath);

            bool low = level == "Low";
            var so = new SerializedObject(asset);
            SetBool(so, "m_SupportsHDR", false);
            SetInt(so, "m_MSAA", low ? 1 : 2);
            SetFloat(so, "m_RenderScale", low ? 0.85f : 1f);
            SetBool(so, "m_MainLightShadowsSupported", !low);
            SetInt(so, "m_MainLightShadowmapResolution", 1024);
            SetFloat(so, "m_ShadowDistance", low ? 25f : 45f);
            SetInt(so, "m_ShadowCascadeCount", low ? 1 : 2);
            SetInt(so, "m_AdditionalLightsRenderingMode", 0);
            SetBool(so, "m_SupportsCameraDepthTexture", false);
            SetBool(so, "m_SupportsCameraOpaqueTexture", false);
            SetBool(so, "m_SupportsTerrainHoles", false);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        static void SetBool(SerializedObject so, string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; }
        static void SetInt(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; }
        static void SetFloat(SerializedObject so, string name, float v) { var p = so.FindProperty(name); if (p != null) p.floatValue = v; }

        static void EnsureAlwaysIncludedShaders()
        {
            string[] names =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Sprites/Default"
            };

            var gs = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            if (gs == null) { Debug.LogWarning("[ProjectBootstrap] GraphicsSettings asset not found; shaders not pinned."); return; }

            var so = new SerializedObject(gs);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;

            foreach (var n in names)
            {
                var shader = Shader.Find(n);
                if (shader == null) continue;
                bool found = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) { found = true; break; }
                if (found) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            so.ApplyModifiedProperties();
        }
    }
}
#endif
