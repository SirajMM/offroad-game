using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad
{
    /// <summary>Every material the test track uses. Made by the Offroad menu, so builds include them.</summary>
    public class TrackLook : ScriptableObject
    {
        public Material ground, land, mud, rock, bark, cutWood, trunk, bough;
        public Material paint, darkMetal, brightMetal, glass, planks, rubber, tyre, rim, headlight, tailLight, indicator;
        public Material clods, dust, cable, strap;
        [Tooltip("One colour per route, the same as on the map.")]
        public Material[] signs;
        public VolumeProfile grading;

        /// <summary>The names of everything that is not set, or whose shader is gone. A new field is checked by itself.</summary>
        public List<string> Missing(int routes)
        {
            var missing = new List<string>();
            foreach (FieldInfo field in typeof(TrackLook).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                if (field.FieldType != typeof(Material[])) { Check(field.GetValue(this) as Object, field.Name, missing); continue; }
                int count = signs == null ? 0 : signs.Length; // the only list, one for each route
                for (int i = 0; i < Mathf.Max(count, routes); i++) Check(i < count ? signs[i] : null, $"{field.Name}[{i}]", missing);
            }
            return missing;
        }

        private static void Check(Object part, string name, List<string> missing)
        {
            if (part == null) missing.Add(name);
            else if (part is Material material && (material.shader == null || material.shader.name == "Hidden/InternalErrorShader")) missing.Add(name + " (its shader)");
        }

        /// <summary>What is wrong with a look and how to mend it, or null when it is complete.</summary>
        public static string Problem(TrackLook look, int routes)
        {
            const string mend = "In Unity, choose Offroad > Create Test Scene, which makes it again.";
            if (look == null) return "The scene has no TrackLook, the list of materials (TestTrack.look, normally Assets/Offroad/Settings/TrackLook.asset). " + mend;
            List<string> missing = look.Missing(routes);
            return missing.Count == 0 ? null : $"{look.name} (TrackLook) is not complete. Missing: {string.Join(", ", missing)}. {mend}";
        }
    }
}
