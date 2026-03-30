/*
 * -----------------------------------------------------------------------------
 * Project: VR Navigator - CITIC/ECCI
 * Author: Alexander Barquero Elizondo, Ph.D.
 * Laboratory: AURAxLab
 * Institution: CITIC/ECCI, Universidad de Costa Rica
 * License: MIT
 * -----------------------------------------------------------------------------
 */

using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VRNavigator.Editor
{
    /// <summary>
    /// Build automation for Unity batch mode.
    /// Called by build.ps1 via -executeMethod.
    /// </summary>
    public static class BuildAutomation
    {
        /// <summary>
        /// Build for Meta Quest 3 (Android).
        /// Can be called from command line: -executeMethod VRNavigator.Editor.BuildAutomation.BuildQuest3
        /// </summary>
        public static void BuildQuest3()
        {
            string outputPath = GetCommandLineArg("-buildOutput") ?? "Builds/VRNavigator.apk";
            bool isDevelopment = HasCommandLineArg("-developmentBuild");

            Debug.Log($"[BuildAutomation] Starting Quest 3 build → {outputPath}");

            // Ensure output directory exists
            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            // Configure player settings for Quest 3
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ucr.vrnavigator");
            PlayerSettings.productName = "VR Navigator - Historia UCR";
            PlayerSettings.companyName = "Universidad de Costa Rica";
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29; // Quest 3 minimum
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Collect scenes to build
            var scenes = new string[]
            {
                "Assets/Scenes/Gallery_Main.unity"
            };

            // Build options
            var options = BuildOptions.None;
            if (isDevelopment)
            {
                options |= BuildOptions.Development;
                options |= BuildOptions.AllowDebugging;
            }

            // Execute build  
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = options
            });

            // Report results
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BuildAutomation] ✅ Build succeeded: {report.summary.totalSize / (1024 * 1024)} MB");
                Debug.Log($"[BuildAutomation] Time: {report.summary.totalTime.TotalSeconds:F1}s");
            }
            else
            {
                Debug.LogError($"[BuildAutomation] ❌ Build failed: {report.summary.result}");
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages)
                    {
                        if (message.type == LogType.Error || message.type == LogType.Warning)
                            Debug.LogError($"  {message.content}");
                    }
                }
                EditorApplication.Exit(1);
            }
        }

        private static string GetCommandLineArg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                    return args[i + 1];
            }
            return null;
        }

        private static bool HasCommandLineArg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            foreach (var arg in args)
            {
                if (arg == name)
                    return true;
            }
            return false;
        }
    }
}
