using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad.EditorTools
{
    public static class OffroadMenu
    {
        private const string SceneFolder = "Assets/Offroad/Scenes";
        private const string VehiclePath = "Assets/Offroad/Vehicles/Heavy6x6.asset";
        private const string ContentFolder = "Assets/Offroad/Content";
        internal const string ScenePath = SceneFolder + "/TestTrack.unity";

        [MenuItem("Offroad/Create Test Scene")]
        public static void CreateTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            TrackLook look = OffroadLook.Prepare();
            Directory.CreateDirectory(SceneFolder);
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var track = new GameObject("Test track").AddComponent<TestTrack>();
            track.look = look;
            track.vehicle = AssetDatabase.LoadAssetAtPath<Vehicle>(VehiclePath);
            track.cargo = AssetDatabase.LoadAssetAtPath<CargoTypes>(ContentFolder + "/Cargo.asset");
            track.work = AssetDatabase.LoadAssetAtPath<Work>(ContentFolder + "/Work.asset");
            track.largeWork = AssetDatabase.LoadAssetAtPath<Work>(ContentFolder + "/WorkLarge.asset");
            track.grounds = AssetDatabase.LoadAssetAtPath<GroundTypes>(ContentFolder + "/Grounds.asset");
            track.parts = AssetDatabase.LoadAssetAtPath<TruckParts>(ContentFolder + "/Parts.asset");
            OffroadLook.LightScene();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Test scene saved to " + ScenePath + ". Press Play.");
        }

        /// <summary>For the command line: opens the test scene and presses Play.</summary>
        public static void PlayTestScene()
        {
            CreateTestScene();
            EditorApplication.delayCall += EditorApplication.EnterPlaymode;
        }
    }
}
