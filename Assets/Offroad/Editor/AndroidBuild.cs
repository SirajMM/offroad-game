using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.EditorTools
{
    /// <summary>
    /// Builds the Android app in two ways. Development holds the self-driving tests and can be profiled. The release check has
    /// the settings of a release, but its own app ID and the debug key: it proves that a release would work and is not for
    /// distribution. Project settings are put back afterwards. Uses the JDK, SDK and NDK that Unity Hub installs.
    /// </summary>
    public static class AndroidBuild
    {
        private const string Id = "com.offroad.prototype";
        // Unity notes in these during a build which shader variants it needs.
        internal static readonly string[] ChangedByUnity = { "Assets/Offroad/Settings/Pipeline.asset", "Assets/UniversalRenderPipelineGlobalSettings.asset" };

        [MenuItem("Offroad/Build Android/Development APK")]
        public static void Development() => Finish(Build(false, false));

        [MenuItem("Offroad/Build Android/Release check, AAB and APK (not for distribution)")]
        public static void ReleaseCheck() => Finish(Build(true, true) && Build(true, false));

        private static void Finish(bool done)
        {
            if (Application.isBatchMode) EditorApplication.Exit(done ? 0 : 1);
        }

        private static bool Build(bool release, bool bundle)
        {
            string file = (release ? "Build/offroad-release-check-NOT-FOR-DISTRIBUTION" : "Build/offroad-development") + (bundle ? ".aab" : ".apk");
            Directory.CreateDirectory("Build");

            string before = EditorJsonUtility.ToJson(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            byte[][] filesBefore = Array.ConvertAll(ChangedByUnity, File.ReadAllBytes);
            bool bundleBefore = EditorUserBuildSettings.buildAppBundle, exportBefore = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            try
            {
                Common();
                PlayerSettings.productName = release ? AppIcon.Name + " release check" : AppIcon.Name;
                AppIcon.Use();
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, release ? Id + ".releasecheck" : Id);
                if (release) PlayerSettings.bundleVersion += "-check";
                PlayerSettings.enableFrameTimingStats = !release; // read by the self-driving tests only
                PlayerSettings.Android.useCustomKeystore = false; // debug key; a release key does not exist yet
                EditorUserBuildSettings.buildAppBundle = bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;

                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Offroad/Scenes/TestTrack.unity" },
                    locationPathName = Path.GetFullPath(file),
                    target = BuildTarget.Android,
                    options = release ? BuildOptions.None : BuildOptions.Development,
                });
                Debug.Log($"ANDROIDBUILD {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings, {report.summary.totalTime.TotalSeconds:0} s, {file}");
                return report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundleBefore;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = exportBefore;
                UnityEngine.Object settings = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
                EditorJsonUtility.FromJsonOverwrite(before, settings);
                EditorUtility.SetDirty(settings); // or it would not be saved
                AssetDatabase.SaveAssets();
                for (int i = 0; i < ChangedByUnity.Length; i++) File.WriteAllBytes(ChangedByUnity[i], filesBefore[i]);
                AssetDatabase.Refresh();
            }
        }

        /// <summary>What both builds share.</summary>
        private static void Common()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }
    }
}
