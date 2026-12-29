#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Writes down the scene as it was built, object by object in their order, so that a change of the code that builds it can be
    /// compared exactly. The files land in the folder of the test: scene-list.txt and scene-parts.txt, which has the parts that hold
    /// the game together and what they are connected to.
    /// </summary>
    internal static class SceneCheck
    {
        private static readonly Dictionary<Mesh, string> Shapes = new Dictionary<Mesh, string>();

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            string first = null, firstParts = null, firstMap = null;
            for (int n = 0; n < 2; n++)
            {
                string list = null, parts = null;
                int objects = 0;
                void Loaded(Scene scene, LoadSceneMode mode) => list = Write(scene, out parts, out objects); // built, but nothing has started or moved
                SceneManager.sceneLoaded += Loaded;
                Time.timeScale = 0f;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                yield return null;
                yield return null;
                Time.timeScale = 1f;
                Texture2D map = Object.FindFirstObjectByType<RouteMap>().Picture;
                string picture = $"{map.width} x {map.height}, {map.format}, {map.mipmapCount} levels, {Sum(map.GetRawTextureData()):x8}";
                if (n == 0)
                {
                    first = list;
                    firstParts = parts;
                    firstMap = picture;
                    File.WriteAllText(Path.Combine(folder, "scene-list.txt"), list);
                    File.WriteAllText(Path.Combine(folder, "scene-parts.txt"), parts);
                    check.Report("the scene is written down", objects > 4000, $"{objects} objects, {Sum(Encoding.UTF8.GetBytes(list)):x8}");
                    check.Report("the map is drawn", map.width > 100, picture);
                }
                else check.Report("built again, everything is the same", list == first && parts == firstParts && picture == firstMap, Difference(first, list));
            }
            Shapes.Clear();
        }

        internal static string Difference(string a, string b)
        {
            string[] was = a.Split('\n'), now = b.Split('\n');
            for (int i = 0; i < was.Length && i < now.Length; i++) if (was[i] != now[i]) return $"{was[i]} became {now[i]}";
            return "";
        }

        /// <param name="without">An object at the root that does not count.</param>
        internal static string Write(Scene scene, out string parts, out int objects, GameObject without = null)
        {
            var text = new StringBuilder();
            var game = new StringBuilder();
            int count = 0;
            void Add(Transform t, string path)
            {
                count++;
                bool holds = t.GetComponent<TestTrack>() != null;
                Vector3 p = t.localPosition, s = t.localScale;
                Quaternion q = t.localRotation;
                text.Append(path).Append(t.gameObject.activeSelf ? "" : " off").Append(" layer ").Append(t.gameObject.layer).Append(' ').Append(t.tag).Append(" at").Append(Bits(p.x, p.y, p.z, q.x, q.y, q.z, q.w, s.x, s.y, s.z)).Append('\n');
                foreach (Component part in t.GetComponents<Component>())
                    if (!(part is Transform)) (holds ? game : text).Append("  ").Append(part.GetType().Name).Append(' ').Append(Describe(part)).Append('\n');
                for (int i = 0; i < t.childCount; i++) Add(t.GetChild(i), $"{path}/{i} {t.GetChild(i).name}");
            }
            GameObject[] roots = scene.GetRootGameObjects();
            if (without != null) roots = roots.Where(r => r != without).ToArray();
            for (int i = 0; i < roots.Length; i++) Add(roots[i].transform, $"{i} {roots[i].name}");
            text.Append("anchors in their order:");
            foreach (WinchAnchor anchor in WinchAnchor.All) { Vector3 p = anchor.transform.position; text.Append(Bits(p.x, p.y, p.z)); }
            parts = game.ToString();
            objects = count;
            return text.Append('\n').ToString();
        }

        private static string Describe(Component part)
        {
            switch (part)
            {
                case MeshFilter f: return Shape(f.sharedMesh);
                case MeshCollider c: return $"{Shape(c.sharedMesh)} convex {c.convex}";
                case BoxCollider c: return $"trigger {c.isTrigger}{Bits(c.center.x, c.center.y, c.center.z, c.size.x, c.size.y, c.size.z)}";
                case CapsuleCollider c: return $"trigger {c.isTrigger} {c.direction}{Bits(c.center.x, c.center.y, c.center.z, c.radius, c.height)}";
                case Renderer r: return $"{string.Join(", ", r.sharedMaterials.Select(m => m == null ? "none" : m.name))} {r.shadowCastingMode} {r.receiveShadows} {r.enabled}";
                case LODGroup g: return string.Join(", ", g.GetLODs().Select(l => $"{l.renderers.Length}{Bits(l.screenRelativeTransitionHeight, l.fadeTransitionWidth)}"));
                case Rigidbody b: return $"{b.interpolation} {b.collisionDetectionMode}{Bits(b.mass, b.linearDamping, b.angularDamping)}";
                case Camera c: return $"{c.cullingMask} {c.allowHDR}{Bits(c.nearClipPlane, c.farClipPlane, c.fieldOfView)}";
                case Light l: return $"{l.type} {l.shadows}{Bits(l.intensity, l.range)}";
                case ReflectionProbe r: return $"{r.mode} {r.refreshMode} {r.cullingMask} {r.resolution}{Bits(r.size.x)}";
            }
            if (!(part is MonoBehaviour own) || own.GetType().Assembly != typeof(TestTrack).Assembly) return "";
            // Its public fields: values, and which object it is connected to.
            return string.Join(", ", own.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name + " " + Value(f.GetValue(own))));
        }

        private static string Value(object value)
        {
            switch (value)
            {
                case null: return "none";
                case Object o when o == null: return "none";
                case Component c: return $"{c.GetType().Name} of {c.name}";
                case Object o: return o.name;
                case float f: return Bits(f).Trim();
                case Vector3 v: return Bits(v.x, v.y, v.z).Trim();
                case string s: return s;
                case Array list: return "[" + string.Join("; ", list.Cast<object>().Select(Value)) + "]";
            }
            Type type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) return value.ToString();
            if (value is Core.Surface || type.Name.EndsWith("Setup", StringComparison.Ordinal)) return "(" + string.Join(" ", type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => Value(f.GetValue(value)))) + ")";
            return type.Name;
        }

        private static string Shape(Mesh mesh)
        {
            if (mesh == null) return "none";
            if (Shapes.TryGetValue(mesh, out string known)) return known;
            string text = $"{mesh.name} {mesh.vertexCount}";
            if (mesh.isReadable)
            {
                uint sum = 2166136261;
                void Mix(float f) => sum = (sum ^ (uint)BitConverter.SingleToInt32Bits(f)) * 16777619;
                foreach (Vector3 v in mesh.vertices) { Mix(v.x); Mix(v.y); Mix(v.z); }
                foreach (Vector3 v in mesh.normals) { Mix(v.x); Mix(v.y); Mix(v.z); }
                foreach (Vector2 v in mesh.uv) { Mix(v.x); Mix(v.y); }
                foreach (Color c in mesh.colors) { Mix(c.r); Mix(c.g); Mix(c.b); Mix(c.a); }
                foreach (int i in mesh.triangles) sum = (sum ^ (uint)i) * 16777619;
                text += $" {sum:x8}";
            }
            else text += Bits(mesh.bounds.size.x, mesh.bounds.size.y, mesh.bounds.size.z);
            return Shapes[mesh] = text;
        }

        private static uint Sum(byte[] bytes)
        {
            uint sum = 2166136261;
            foreach (byte b in bytes) sum = (sum ^ b) * 16777619;
            return sum;
        }

        private static string Bits(params float[] values)
        {
            var text = new StringBuilder();
            foreach (float f in values) text.Append(' ').Append(BitConverter.SingleToInt32Bits(f).ToString("x8"));
            return text.ToString();
        }
    }
}
#endif
