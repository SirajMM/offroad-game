#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Shares out what the world holds in memory among the kinds of docs/plans/map-cells.md. Textures and meshes are asked from Unity and told apart by their names;
    /// lists and arrays of our own are counted by going through them. What has no kind counts as "nobody knows", which has a limit of its own, so that nothing new can fill
    /// the memory unseen.
    /// </summary>
    internal class MemoryKinds
    {
        public const float Mb = 1048576f;
        public const string Squares = "squares of ground", Heights = "heights, roads, picture of the map", Ground = "textures of the ground", Plants = "trees, rocks, plants", Places = "places",
            Ruts = "ruts and mud", Far = "far picture", Unknown = "nobody knows";

        /// <summary>Not of the world: the picture on the screen, the truck, the pages. They have budgets elsewhere and are only named.</summary>
        public const string Screen = "-pictures being drawn", Truck = "-truck and load", Pages = "-pages and letters", Sky = "-sky and light", Editor = "-Unity's own";

        public readonly Dictionary<string, float> Sums = new Dictionary<string, float>();
        public readonly List<(string Kind, string Name, float Mb)> Things = new List<(string, string, float)>();

        public float World => Sums.Where(s => !s.Key.StartsWith("-")).Sum(s => s.Value);

        public static MemoryKinds Now(WorldStream stream, Land land)
        {
            var all = new MemoryKinds();
            var far = new HashSet<Mesh>();
            if (stream != null)
                foreach (MeshFilter piece in stream.GetComponentsInChildren<MeshFilter>(true))
                    if (piece.sharedMesh != null && !(piece.TryGetComponent(out MeshCollider ground) && ground.sharedMesh != null)) far.Add(piece.sharedMesh);
            HashSet<Object> carried = Carried();
            foreach (Texture t in Resources.FindObjectsOfTypeAll<Texture>()) all.Add(Of(t, carried), $"{(t.name == "" ? $"picture without a name {t.width}x{t.height} {t.graphicsFormat}" : t.name)}, {t.width}x{t.height} {t.GetType().Name}", Profiler.GetRuntimeMemorySizeLong(t));
            foreach (Mesh m in Resources.FindObjectsOfTypeAll<Mesh>()) all.Add(far.Contains(m) ? Far : Of(m, carried), $"{(m.name == "" ? "shape without a name" : m.name)}, {m.vertexCount} points", Profiler.GetRuntimeMemorySizeLong(m));
            // One list of what was counted for all of them: the land is known to many and counts once.
            var seen = new HashSet<object>(ByReference.One);
            all.Add(Heights, "heights and index of roads", Held(land, seen));
            foreach (MonoBehaviour part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                switch (part)
                {
                    case WorldStream _: all.Add(Squares, "numbers of the squares", Held(part, seen)); break;
                    case WorldForest _: all.Add(Plants, "numbers of the forest", Held(part, seen)); break;
                    case RouteRuts r: all.Add(Ruts, "numbers of the ruts", Held(r.Store, seen)); break;
                    case MudField f: all.Add(Ruts, "numbers of the mud", Held(f, seen)); break;
                    case Trial.GroundLook look:
                        foreach (FieldInfo field in AllFields(typeof(Trial.GroundLook)))
                        {
                            string kind = field.Name switch { "_places" => Places, "_muds" => Ruts, "_map" => Ground, "_cover" or "_floor" or "_grove" or "_rocks" or "_stands" or "_trees" or "_boulders" or "_clods" => Plants, _ => Unknown };
                            if (!Plain(field.FieldType) && !typeof(Object).IsAssignableFrom(field.FieldType)) all.Add(kind, "numbers of GroundLook." + field.Name, Held(field.GetValue(look), seen));
                        }
                        break;
                }
            return all;
        }

        /// <summary>Shapes and pictures on the truck, on what it carries and on the trailer.</summary>
        private static HashSet<Object> Carried()
        {
            var all = new HashSet<Object>();
            foreach (Rigidbody body in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.TryGetComponent(out MeshFilter shape)) all.Add(shape.sharedMesh);
                    foreach (Material look in r.sharedMaterials)
                        if (look != null) foreach (int name in look.GetTexturePropertyNameIDs()) all.Add(look.GetTexture(name));
                }
            all.Remove(null);
            return all;
        }

        private void Add(string kind, string name, long bytes)
        {
            float mb = bytes / Mb;
            Sums[kind] = Sums.TryGetValue(kind, out float sum) ? sum + mb : mb;
            Things.Add((kind, name, mb));
        }

        /// <summary>Things with the same name count as one: a hundred squares are what fills the memory, not one of them.</summary>
        public string Largest(string kind, int count = 3) => string.Join("; ", Things.Where(t => t.Kind == kind).GroupBy(t => t.Name.Split(',')[0]).Select(g => (g.Key, Mb: g.Sum(t => t.Mb), Count: g.Count()))
            .OrderByDescending(g => g.Mb).Take(count).Select(g => $"{g.Key} {g.Mb:0.0} MB{(g.Count > 1 ? $" in {g.Count}" : "")}"));

        /// <summary>What is over its share, with its largest things; empty when all is well.</summary>
        public static string Judge(MemoryKinds now, IReadOnlyDictionary<string, float> limits)
        {
            var over = new List<string>();
            foreach (KeyValuePair<string, float> sum in now.Sums)
                if (!sum.Key.StartsWith("-") && sum.Value > (limits.TryGetValue(sum.Key, out float limit) ? limit : 0f)) over.Add($"{sum.Key} {sum.Value:0.0} MB of {limit:0.0}: {now.Largest(sum.Key)}");
            return string.Join(" | ", over);
        }

        // By the names our code and our files give them. A name that ends in "*" stands for all that begin so. The first kind that knows a name has it.
        private static readonly (string Kind, string[] Names)[] Names =
        {
            (Heights, new[] { "Map" }),
            (Squares, new[] { "Land", "Land, *", "Water" }),
            (Ground, new[] { "forest_ground*", "rocky_trail*", "brown_mud*", "rock_boulder*", "Ground map", "Water and shade", "Where roads begin", "Ripples", "Small waves" }),
            (Plants, new[] { "bark_*", "fir_*", "Spruce bough", "Trees from their sides", "Rock", "Rock hull", "Rock, *", "Needles", "Needles, *", "Trunk", "Trunk, *", "Far tree", "Young fir", "Bank roots", "Branch", "Bush", "Carpet", "Contact shade", "Dead log",
                "Fallen needles", "Fern", "Grass", "Litter", "Low plant", "Meadow", "Moss", "Pebbles", "Roots", "Stone", "Stump", "Tall fern", "Twig", "Fir twig" }),
            (Truck, new[] { "Gear *", "Winch *" }),
            (Ruts, new[] { "Mud", "Fine mud", "Mud *", "Print", "Ruts", "Rut piece", "clod", "puff" }),
            (Places, new[] { "Places", "Light on the ground" }),
            (Sky, new[] { "kloofendal*", "Sky*", "Rain", "Default-Skybox*" }),
        };

        // Built from boxes and pipes by Props, RouteBuilder and FieldBuilder, and the new places, whose names end in the step of detail.
        private static readonly string[] Built = { "Log", "Ends", "Log ends", "Drum", "Bands", "Band", "Crate", "Boards", "Board", "Planks", "Post", "Case", "Edges", "Stone block", "Walls", "Roof", "Door", "Window", "Base", "Mound", "Lattice", "Dish", "Lights", "Cap", "Beams", "Wood", "Paint", "Sides", "Frame" };

        private static bool Is(string name, string known) => known.EndsWith("*") ? name.StartsWith(known.Substring(0, known.Length - 1), StringComparison.Ordinal) : name == known;

        private static string Of(Object thing, HashSet<Object> carried)
        {
#if UNITY_EDITOR
            string file = UnityEditor.AssetDatabase.GetAssetPath(thing);
            if (file != "" && !file.StartsWith("Assets/") && !file.StartsWith("Packages/")) return Editor;
            if (file.StartsWith("Packages/")) return Screen;
            if (file == "" && (thing.hideFlags & HideFlags.DontSaveInBuild) != 0 && !(thing is RenderTexture)) return Editor;
#endif
            foreach ((string kind, string[] names) in Names)
                foreach (string known in names)
                    if (Is(thing.name, known)) return kind;
            if (carried.Contains(thing)) return Truck;
            if (thing is Mesh)
            {
                string n = thing.name;
                if (Array.IndexOf(Built, n) >= 0 || (n.Length > 2 && n[n.Length - 2] == ' ' && n[n.Length - 1] >= '0' && n[n.Length - 1] <= '2')) return Places;
            }
            if (thing is RenderTexture) return Screen;
            if (thing.name.Contains("Atlas") || thing.name.Contains("SDF")) return Pages;
            return Unknown;
        }

        private static readonly Dictionary<Type, FieldInfo[]> Fields = new Dictionary<Type, FieldInfo[]>();

        /// <summary>Bytes in arrays and lists that something holds, and what those hold. Stops at things of Unity's, which are counted by themselves, and at what other parts of the game hold.</summary>
        public static long Held(object root, HashSet<object> seen = null)
        {
            if (root == null) return 0;
            seen ??= new HashSet<object>(ByReference.One);
            var open = new Stack<object>();
            open.Push(root);
            long sum = 0;
            while (open.Count > 0)
            {
                object now = open.Pop();
                if (now == null || !seen.Add(now)) continue;
                Type type = now.GetType();
                if (now is Object && now != root || now is Delegate || now is MemberInfo || type == typeof(string)) continue;
                if (now is Array array)
                {
                    Type of = type.GetElementType();
                    sum += 32 + (long)array.Length * Size(of);
                    if (Plain(of)) continue;
                    foreach (object one in array) if (one != null) open.Push(one);
                    continue;
                }
                if (type.Namespace != null && !type.Namespace.StartsWith("Offroad") && !type.Namespace.StartsWith("System.Collections")) continue;
                if (!type.IsValueType) sum += 16;
                foreach (FieldInfo field in AllFields(type))
                {
                    if (!type.IsValueType) sum += Size(field.FieldType);
                    if (!Plain(field.FieldType)) open.Push(field.GetValue(now));
                }
            }
            return sum;
        }

        private class ByReference : IEqualityComparer<object>
        {
            public static readonly ByReference One = new ByReference();
            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);
            int IEqualityComparer<object>.GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }

        private static FieldInfo[] AllFields(Type type)
        {
            if (Fields.TryGetValue(type, out FieldInfo[] known)) return known;
            var list = new List<FieldInfo>();
            for (Type t = type; t != null && t != typeof(MonoBehaviour) && t != typeof(object); t = t.BaseType) list.AddRange(t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
            return Fields[type] = list.ToArray();
        }

        /// <summary>Has nothing in it that points to something else.</summary>
        private static bool Plain(Type type) => type.IsPrimitive || type.IsEnum || type.IsPointer || (type.IsValueType && AllFields(type).All(f => f.FieldType == type || Plain(f.FieldType)));

        private static int Size(Type type)
        {
            if (!type.IsValueType) return IntPtr.Size;
            if (type == typeof(bool)) return 1;
            if (type == typeof(char)) return 2;
            if (type.IsEnum) return Size(Enum.GetUnderlyingType(type));
            if (type.IsPrimitive) return Marshal.SizeOf(type);
            return Math.Max(1, AllFields(type).Sum(f => Size(f.FieldType)));
        }
    }
}
#endif
