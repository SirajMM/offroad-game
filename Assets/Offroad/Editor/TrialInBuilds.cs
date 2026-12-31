using System;
using System.IO;
using System.Linq;
using Offroad.Trial;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad.EditorTools
{
    /// <summary>
    /// What is on trial goes into development builds only. Unity hands over a copy of the scene while it builds: in a development build that copy gets a <see cref="TrialParts"/> which points to all of
    /// it, in a release nothing points to it, and Unity packs only what something points to. No file and no setting of the project is changed, so a build that breaks off leaves nothing behind.
    /// Raise the version when this changes, or Unity may take an older scene from its store. How it is kept from giving the scene of a development build to a release: <see cref="TrialParts"/>.
    /// </summary>
    [BuildCallbackVersion(1)]
    internal class TrialInBuilds : IProcessSceneWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!BuildPipeline.isBuildingPlayer || report == null || !Holds(report)) return; // in the editor they are found as files
            var holder = new GameObject("Trial parts").AddComponent<TrialParts>();
            SceneManager.MoveGameObjectToScene(holder.gameObject, scene);
            holder.parts = Files().Select(path => new TrialParts.Part { Name = Path.GetFileNameWithoutExtension(path), Thing = AssetDatabase.LoadMainAssetAtPath(path) }).ToArray();
        }

        private static bool Holds(BuildReport report) => (report.summary.options & BuildOptions.Development) != 0;

        /// <summary>All files in folders called "Loaded" below Assets/Trial, always in the same order.</summary>
        public static string[] Files() => AssetDatabase.FindAssets("", new[] { "Assets/Trial" }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
            .Where(p => p.Contains("/Loaded/") && !AssetDatabase.IsValidFolder(p)).OrderBy(p => p, StringComparer.Ordinal).ToArray();

        /// <summary>Says so when something on trial got into a release after all, by whatever way. The list is empty when Unity took all from the build before; it was looked at then.</summary>
        public void OnPostprocessBuild(BuildReport report)
        {
            if (Holds(report)) return;
            string[] trial = report.packedAssets.SelectMany(p => p.contents).Select(c => c.sourceAssetPath).Where(p => p.StartsWith("Assets/Trial/") && !p.EndsWith(".cs")).Distinct().ToArray();
            if (trial.Length > 0) Debug.LogError($"This release holds {trial.Length} files that are on trial: {string.Join(", ", trial.Take(5))}. docs/architecture-decisions.md, 53");
        }
    }
}
