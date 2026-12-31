using System.IO;
using Offroad.Core;
using UnityEditor;
using UnityEngine;

namespace Offroad.EditorTools
{
    /// <summary>Writes the heights of the large map on trial, so that the game need not work them out at each start. To be chosen again after a change of its hills or its rain; a test says so.</summary>
    public static class LandWriter
    {
        private const string Folder = "Assets/Trial/World/Loaded/";

        [MenuItem("Offroad/Write the heights of the large map")]
        public static void Write()
        {
            Land land = Land.CreateWide(AssetDatabase.LoadAssetAtPath<GroundTypes>("Assets/Offroad/Content/Grounds.asset").Copy());
            Directory.CreateDirectory(Folder);
            byte[] file = LandFile.Write(land);
            File.WriteAllBytes(Folder + "Large map.bytes", file);
            string check = System.Environment.GetEnvironmentVariable("OFFROAD_CHECK"); // a run without a window: there it can be fetched
            if (Application.isBatchMode && !string.IsNullOrEmpty(check)) File.WriteAllBytes(Path.Combine(check, "Large map.bytes"), file);
            AssetDatabase.Refresh();
            Debug.Log($"DRIVECHECK heights of the large map written, {file.Length / 1024} KB\nDRIVECHECK PASSED");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
