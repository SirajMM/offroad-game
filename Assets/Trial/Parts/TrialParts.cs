using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad.Trial
{
    /// <summary>
    /// Shaders and models of what is on trial, found by the name of their file. They lie in folders called "Loaded" and not in "Resources", because Unity packs all of "Resources" into every
    /// build, and nothing on trial can be chosen in a release. The editor script TrialInBuilds puts one of these, with all of them, into the scene of a development build while it is
    /// built. A release has none, and nothing asks for them there. docs/architecture-decisions.md, 53.
    /// </summary>
    [DefaultExecutionOrder(-31000)] // before anybody asks
    public class TrialParts : MonoBehaviour
    {
        [Serializable]
        public struct Part { public string Name; public Object Thing; }

        private static Part[] _parts;

        /// <summary>For the test: as in a release.</summary>
        public static bool Missing;

        // A release does not know this field. That is what makes Unity pack anew when a release follows a development build: it takes what it packed before when no script and no file changed
        // (measured, 31 December 2026), and "development" alone is no change to it.
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public Part[] parts;

        private void Awake() => _parts = parts;
#endif

        /// <summary>How many there are. None in a release.</summary>
        public static int Count => _parts?.Length ?? 0;

        /// <summary>Null when it is not there: in a release, or misspelled.</summary>
        public static T Find<T>(string name) where T : Object
        {
            if (Missing) return null;
#if UNITY_EDITOR
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/Trial" }))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Loaded/") && System.IO.Path.GetFileNameWithoutExtension(path) == name) return UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
            }
#else
            if (_parts != null) foreach (Part part in _parts) if (part.Name == name) return part.Thing as T;
#endif
            return null;
        }
    }
}
