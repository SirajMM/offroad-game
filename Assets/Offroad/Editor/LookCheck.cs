using System.IO;
using Offroad.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad.EditorTools
{
    /// <summary>Stops every build, from any menu or script, whose scene lacks something the game needs to start.</summary>
    public class LookCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            string problem = Problem();
            if (problem != null) throw new BuildFailedException("LOOKCHECK " + problem);
        }

        [MenuItem("Offroad/Check Setup")]
        private static void Check()
        {
            string problem = Problem();
            if (problem == null) Debug.Log("LOOKCHECK The scene has everything it needs.");
            else Debug.LogError("LOOKCHECK " + problem);
        }

        /// <summary>What is missing in the saved scene, or null.</summary>
        public static string Problem()
        {
            if (!File.Exists(OffroadMenu.ScenePath)) return $"{OffroadMenu.ScenePath} is missing. Choose Offroad > Create Test Scene.";
            Scene scene = EditorSceneManager.OpenPreviewScene(OffroadMenu.ScenePath);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    var track = root.GetComponentInChildren<TestTrack>(true);
                    if (track != null) return TrackLook.Problem(track.look, Land.Create().Routes.Length) ?? Vehicle.Problem(track.vehicle);
                }
                return $"{OffroadMenu.ScenePath} has no TestTrack. Choose Offroad > Create Test Scene.";
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
