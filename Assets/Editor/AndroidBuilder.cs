#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace AlAwniLab.Build
{
    /// <summary>
    /// Release Android build entry point used by GitHub Actions (GameCI):
    ///   -executeMethod AlAwniLab.Build.AndroidBuilder.Build
    /// Writes Build/Android/TANK-COMMANDER-3D.apk (or the GameCI -customBuildPath) and a log file
    /// to Build/logs/build-report.txt. Exits with a non-zero code on any failure.
    /// </summary>
    public static class AndroidBuilder
    {
        const string ApkName = "TANK-COMMANDER-3D";

        public static void Build()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string logDir = Path.Combine(projectRoot, "Build", "logs");
            Directory.CreateDirectory(logDir);
            string logFile = Path.Combine(logDir, "build-report.txt");
            var log = new StringBuilder();
            log.AppendLine("TANK COMMANDER 3D - Android build");
            log.AppendLine("Unity " + Application.unityVersion + "  " + DateTime.UtcNow.ToString("u"));

            int exitCode = 1;
            try
            {
                ProjectBootstrap.EnsureConfigured();

                if (!ProjectValidator.Run())
                    throw new Exception("Project validation failed (missing scenes, prefabs or script references). See the Unity log.");

                ConfigurePlayer();

                string name = GetArg("-customBuildName");
                if (string.IsNullOrEmpty(name)) name = ApkName;

                string output = GetArg("-customBuildPath");
                if (string.IsNullOrEmpty(output))
                    output = Path.Combine(projectRoot, "Build", "Android", name + ".apk");
                else if (Directory.Exists(output) || !output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                    output = Path.Combine(output, name + ".apk");

                string outDir = Path.GetDirectoryName(output);
                if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);
                log.AppendLine("Output: " + output);

                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0) throw new Exception("No enabled scenes in EditorBuildSettings.");
                log.AppendLine("Scenes: " + string.Join(", ", scenes));

                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None // release: no Development flag
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                log.AppendLine("Result: " + summary.result);
                log.AppendLine("Size: " + summary.totalSize + " bytes");
                log.AppendLine("Duration: " + summary.totalTime);
                log.AppendLine("Errors: " + summary.totalErrors + "  Warnings: " + summary.totalWarnings);

                foreach (var step in report.steps)
                    foreach (var msg in step.messages)
                        if (msg.type == LogType.Error || msg.type == LogType.Exception)
                            log.AppendLine("[ERROR] " + msg.content);

                if (summary.result == BuildResult.Succeeded && File.Exists(output)) exitCode = 0;
                else log.AppendLine("BUILD FAILED");
            }
            catch (Exception e)
            {
                log.AppendLine("EXCEPTION: " + e);
                Debug.LogError("[AndroidBuilder] " + e);
            }

            File.WriteAllText(logFile, log.ToString());
            Debug.Log(log.ToString());
            EditorApplication.Exit(exitCode);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "AL-AWNI LAB";
            PlayerSettings.productName = "TANK COMMANDER 3D";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.alawnilab.tankcommander3d");
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
#endif
