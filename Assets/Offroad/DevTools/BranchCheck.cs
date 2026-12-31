#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// A chip works out how fast something changes from the point beside it. In a branch that each point takes for itself, the point beside may hold anything. Whether that shows changes with every
    /// edit of a shader, so pictures do not prove that it is gone: this reads the code Unity makes of our shaders, where the compiler may have moved things into a branch. Part of "glints".
    /// </summary>
    internal static class BranchCheck
    {
        // Looked at one by one: what is asked for in a branch there cannot do harm.
        private static readonly Dictionary<string, string> Known = new Dictionary<string, string>
        {
            ["TrialSky"] = "the branch is the same for the whole picture",
            ["TrialGlass"] = "kept between 0 and 1",
            ["OffroadGround"] = "chooses only the size of the rock's pictures"
        };

        private static readonly string[] Sets = { "", "_MAIN_LIGHT_SHADOWS", "_MAIN_LIGHT_SHADOWS _LAND", "_MAIN_LIGHT_SHADOWS _FINE" };

        public static void Run(DriveCheck check)
        {
            var bad = new List<string>();
            int read = 0;
            foreach (string path in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (Known.ContainsKey(name)) continue;
                ShaderData.Subshader sub = ShaderUtil.GetShaderData(AssetDatabase.LoadAssetAtPath<Shader>(path)).GetSubshader(0);
                for (int p = 0; p < sub.PassCount; p++)
                    foreach (string set in Sets)
                    {
                        ShaderData.Pass pass = sub.GetPass(p);
                        if (!pass.HasShaderStage(ShaderType.Fragment)) continue;
                        // For OpenGL both halves are in one text, which counts as the first of them.
                        ShaderData.VariantCompileInfo made = pass.CompileVariant(ShaderType.Vertex, set.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), ShaderCompilerPlatform.OpenGLCore, BuildTarget.StandaloneLinux64);
                        string code = Encoding.ASCII.GetString(made.ShaderData);
                        int from = code.IndexOf("#ifdef FRAGMENT", StringComparison.Ordinal);
                        if (from < 0) continue;
                        read++;
                        int found = Inside(code.Substring(from));
                        if (found > 0) bad.Add($"{name} [{set}] {found}");
                    }
            }
            check.Report("no shader asks how fast something changes inside a branch", read > 40 && bad.Count == 0, $"{read} read; {string.Join(", ", bad.Take(6))}");
        }

        private static int Inside(string code)
        {
            var open = new Stack<bool>();
            int count = 0;
            foreach (string line in code.Split('\n').Select(l => l.Trim()))
            {
                if (line.StartsWith("}") && open.Count > 0) open.Pop();
                if (open.Contains(true) && (line.Contains("dFdx") || line.Contains("dFdy") || line.Contains("fwidth"))) count++;
                if (line.EndsWith("{")) open.Push(line.StartsWith("if") || line.Contains("else"));
            }
            return count;
        }
    }
}
#endif
