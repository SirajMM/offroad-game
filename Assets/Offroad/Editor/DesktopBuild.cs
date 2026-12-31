using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Offroad.EditorTools
{
    /// <summary>
    /// Builds for this computer, to look at what a build holds and to run the tests in a real one. Not versions of the game. Pictures are packed another way than on a phone, so sizes
    /// tell what is in a build and not how large the app will be. No setting of the project is changed; the files Unity notes shader variants in are put back.
    /// </summary>
    public static class DesktopBuild
    {
        private const string Folder = "Build/desktop/";

        [MenuItem("Offroad/Build for this computer/Development, with the tests")]
        public static void Development() => Finish(Build("development", BuildOptions.Development));

        [MenuItem("Offroad/Build for this computer/Release")]
        public static void Release() => Finish(Build("release", BuildOptions.None));

        /// <summary>A release in all but this: the self-driving tests are compiled into it. Shows that a release drives without what is on trial.</summary>
        [MenuItem("Offroad/Build for this computer/Release with the tests in it")]
        public static void ReleaseWithTests() => Finish(Build("release-tests", WithTests, "DEVELOPMENT_BUILD"));

        // To Unity its scripts look like those of a development build, whose scene it must not take.
        private const BuildOptions WithTests = BuildOptions.CleanBuildCache;

        /// <summary>One after the other in one project, as at work: a release must hold nothing that the development build before it left in Unity's store.</summary>
        public static void All() => Finish(Build("development", BuildOptions.Development) && Build("release", BuildOptions.None) && Build("release-tests", WithTests, "DEVELOPMENT_BUILD") && Build("development", BuildOptions.Development));

        private static void Finish(bool done)
        {
            Debug.Log("DRIVECHECK " + (done ? "PASSED" : "FAILED"));
            if (Application.isBatchMode) EditorApplication.Exit(done ? 0 : 1);
        }

        private static bool Build(string name, BuildOptions options, params string[] defines)
        {
            string file = Path.GetFullPath(Folder + name + "/offroad");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            byte[][] before = Array.ConvertAll(AndroidBuild.ChangedByUnity, File.ReadAllBytes);
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Offroad/Scenes/TestTrack.unity" },
                    locationPathName = file,
                    target = BuildTarget.StandaloneLinux64,
                    options = options,
                    extraScriptingDefines = defines,
                });
            }
            finally
            {
                for (int i = 0; i < before.Length; i++) File.WriteAllBytes(AndroidBuild.ChangedByUnity[i], before[i]);
                AssetDatabase.Refresh();
            }
            var all = new Dictionary<string, ulong>();
            foreach (PackedAssets pack in report.packedAssets)
                foreach (PackedAssetInfo part in pack.contents)
                {
                    string from = string.IsNullOrEmpty(part.sourceAssetPath) ? "(no file)" : part.sourceAssetPath;
                    all[from] = (all.TryGetValue(from, out ulong sum) ? sum : 0) + part.packedSize;
                }
            string Sizes(IEnumerable<IGrouping<string, KeyValuePair<string, ulong>>> groups, int count) => string.Join("; ", groups.Select(g => (g.Key, Sum: g.Aggregate(0UL, (s, x) => s + x.Value))).OrderByDescending(g => g.Sum).Take(count).Select(g => $"{g.Key} {g.Sum / 1048576.0:0.00}"));
            string Place(string path)
            {
                string[] p = path.Split('/');
                return string.Join("/", p.Take(p[0] == "Assets" ? Math.Min(3, p.Length - 1) : Math.Min(2, p.Length)));
            }
            Debug.Log($"DRIVECHECK build {name}: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalTime.TotalSeconds:0} s, {report.summary.totalSize / 1048576.0:0.0} MB on disk, {all.Values.Aggregate(0UL, (s, x) => s + x) / 1048576.0:0.0} MB of things in {all.Count} files");
            Debug.Log($"DRIVECHECK build {name}, MB by place: {Sizes(all.GroupBy(x => Place(x.Key)), 24)}");
            Debug.Log($"DRIVECHECK build {name}, on trial: {Sizes(all.Where(x => x.Key.StartsWith("Assets/Trial")).GroupBy(x => x.Key), 60)}");
            Debug.Log($"DRIVECHECK build {name}, largest: {Sizes(all.GroupBy(x => x.Key), 30)}");
            // Unity says nothing about what it took from the build before, so the files themselves are asked.
            string data = file + "_Data";
            long size = 0;
            string holds = "";
            foreach (string path in Directory.GetFiles(data).Where(p => !p.EndsWith(".json")))
            {
                byte[] bytes = File.ReadAllBytes(path);
                size += bytes.Length;
                string text = System.Text.Encoding.GetEncoding(28591).GetString(bytes);
                foreach (string word in new[] { "Truck prototype", "Trial/Place", "Trial/Land", "Large map" }) if (text.Contains(word)) holds += $" '{word}' in {Path.GetFileName(path)}";
            }
            bool right = (holds != "") == ((options & BuildOptions.Development) != 0);
            Debug.Log($"DRIVECHECK {(right ? "PASS" : "FAIL")} build {name} {(holds == "" ? "holds nothing on trial" : "holds what is on trial")}: {size / 1048576.0:0.0} MB of data{holds}");
            return report.summary.result == BuildResult.Succeeded && right;
        }
    }
}
