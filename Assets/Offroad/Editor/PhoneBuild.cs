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
    /// Builds the Android app. ANDROID_JDK, ANDROID_SDK and ANDROID_NDK in the environment name tools other than the ones Unity
    /// installs. Then only an Android project is written, for Gradle to build with any JDK from 17 on, and an NDK
    /// version Unity does not know is accepted for this build only.
    /// </summary>
    public static class PhoneBuild
    {
        [MenuItem("Offroad/Build Android App (test)")]
        public static void Build()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.productName = "Off-road";
            PlayerSettings.SetApplicationIdentifier(android, "com.offroad.prototype");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.enableFrameTimingStats = true;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            string java = Environment.GetEnvironmentVariable("ANDROID_JDK"), sdk = Environment.GetEnvironmentVariable("ANDROID_SDK"), ndk = Environment.GetEnvironmentVariable("ANDROID_NDK");
            bool own = !string.IsNullOrEmpty(ndk), done = false;
            // These belong to the Unity editor, not to this project, so they are put back afterwards.
            string[] shared = { "NdkDisableSettingValidation", "JdkUseEmbedded", "SdkUseEmbedded", "NdkUseEmbedded" };
            var before = new int[shared.Length];
            for (int i = 0; i < shared.Length; i++) before[i] = EditorPrefs.GetInt(shared[i], i == 0 ? 0 : 1);
            string file = Path.GetFullPath(own ? "Build/android" : "Build/offroad.apk");
            EditorUserBuildSettings.exportAsGoogleAndroidProject = own;
            Directory.CreateDirectory("Build");
            try
            {
                if (!string.IsNullOrEmpty(java)) UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = java;
                if (!string.IsNullOrEmpty(sdk)) UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdk;
                if (own)
                {
                    EditorPrefs.SetBool("NdkDisableSettingValidation", true);
                    UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndk;
                }
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Offroad/Scenes/TestTrack.unity" },
                    locationPathName = file,
                    target = BuildTarget.Android,
                    options = BuildOptions.Development,
                });
                Debug.Log($"PHONEBUILD {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime.TotalSeconds:0} s, {file}");
                done = report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                for (int i = 0; own && i < shared.Length; i++) EditorPrefs.SetInt(shared[i], before[i]);
            }
            if (Application.isBatchMode) EditorApplication.Exit(done ? 0 : 1);
        }
    }
}
