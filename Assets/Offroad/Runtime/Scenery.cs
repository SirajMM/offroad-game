using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Hills, firs, rocks and logs, built from code with the same result every time.</summary>
    public static class Scenery
    {
        /// <param name="lone">Extra trees at these places (x, z), whatever the rules for the forest say.</param>
        /// <param name="count">How many trees the forest gets besides.</param>
        public static void Forest(Transform parent, Land land, TrackLook look, Vector2[] lone, int count = 850)
        {
            var random = new System.Random(11);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Firs(random, out Mesh[] trunks, out Mesh[] needles, out Mesh[] plain);

            void Plant(float x, float y, float z)
            {
                int kind = random.Next(4);
                float scale = R(0.75f, 1.45f);
                var tree = new GameObject("Fir");
                tree.transform.SetParent(parent, false);
                tree.transform.SetPositionAndRotation(new Vector3(x, y - 0.15f, z), Quaternion.Euler(R(-3f, 3f), R(0f, 360f), R(-3f, 3f)));
                tree.transform.localScale = Vector3.one * scale;
                Renderer trunkPart = Part(tree.transform, trunks[kind], look.trunk), near = Part(tree.transform, needles[kind], look.bough), away = Part(tree.transform, plain[kind], look.bough);
                // On a phone the plain tree starts at about 50 m, on a computer at twice that.
                var levels = tree.AddComponent<LODGroup>();
                levels.SetLODs(new[] { new LOD(0.18f, new[] { trunkPart, near }), new LOD(0.07f, new[] { trunkPart, away }), new LOD(0f, new[] { away }) });
                levels.RecalculateBounds();
                var trunk = tree.AddComponent<CapsuleCollider>();
                trunk.radius = 0.22f;
                trunk.height = 8f;
                trunk.center = Vector3.up * 3.5f;
                var anchor = tree.AddComponent<WinchAnchor>();
                anchor.solid = trunk;
                anchor.height = 1f;
                anchor.radius = 0.225f * scale;
            }

            foreach (Vector2 at in lone) Plant(at.x, 0f, at.y);
            for (int placed = 0, tries = 0; placed < count && tries < 12000; tries++)
            {
                float x = R(land.MinX + 20f, land.MaxX - 20f), z = R(land.MinZ + 20f, land.MaxZ - 20f);
                if (x > land.FlatMinX - 8f && x < land.FlatMaxX + 8f && z > land.FlatMinZ - 8f && z < land.FlatMaxZ + 8f) continue;
                if (Mathf.PerlinNoise(x * 0.02f + 70f, z * 0.02f + 40f) < R(0.30f, 0.52f)) continue; // clearings
                if (land.FromRoad(x, z) < 3f) continue;
                float y = land.Height(x, z), slope = Mathf.Max(Mathf.Abs(land.Height(x + 1.5f, z) - y), Mathf.Abs(land.Height(x, z + 1.5f) - y)) / 1.5f;
                if (slope > R(0.5f, 0.9f) || Land.Snow(x, y, z) > R(0.1f, 1f)) continue; // few on rock and in the snow
                Plant(x, y - slope * 0.2f, z);
                placed++;
            }
        }

        /// <summary>The four firs of the game.</summary>
        /// <param name="plain">Needles for trees far away.</param>
        internal static void Firs(System.Random random, out Mesh[] trunks, out Mesh[] needles, out Mesh[] plain)
        {
            (trunks, needles, plain) = (new Mesh[4], new Mesh[4], new Mesh[4]);
            for (int i = 0; i < 4; i++) Fir(random, false, out trunks[i], out needles[i]);
            for (int i = 0; i < 4; i++) Fir(new System.Random(40 + i), true, out _, out plain[i]);
        }

        private static Renderer Part(Transform parent, Mesh mesh, Material material)
        {
            var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var shown = part.GetComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            return shown;
        }

        /// <summary>About 10 m tall: a tapered trunk with whorls of drooping boughs, each a bent picture.</summary>
        private static void Fir(System.Random random, bool plain, out Mesh trunk, out Mesh needles)
        {
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            const float height = 10f;
            var wood = new MeshBuilder();
            wood.Place(Vector3.zero, Quaternion.Euler(0f, 0f, 90f)).Lathe(new[] { new Vector2(0.24f, 0f), new Vector2(0.16f, height * 0.3f), new Vector2(0.09f, height * 0.7f), new Vector2(0.01f, height) }, 7, 2f);
            trunk = wood.Build("Trunk");

            var green = new MeshBuilder();
            int whorls = plain ? 12 : 17, steps = plain ? 1 : 2;
            for (int w = 0; w < whorls; w++)
            {
                float t = w / (whorls - 1f), y = Mathf.Lerp(2.3f, height - 0.7f, Mathf.Pow(t, 0.9f));
                float reach = Mathf.Lerp(3.0f, 0.55f, Mathf.Pow(t, 0.85f)) * R(0.85f, 1.1f);
                int boughs = plain ? 6 : t > 0.8f ? 6 : 8;
                float start = R(0f, 360f);
                for (int b = 0; b < boughs; b++)
                {
                    Quaternion turn = Quaternion.Euler(0f, start + b * 360f / boughs + R(-14f, 14f), 0f);
                    float length = reach * R(0.8f, 1.15f), half = length * (plain ? 0.62f : 0.40f), droop = Mathf.Lerp(0.42f, -0.35f, t) * R(0.7f, 1.3f);
                    var root = new Vector3(0f, y + R(-0.12f, 0.12f), 0f);
                    int row = -1;
                    for (int s = 0; s <= steps; s++)
                    {
                        float along = s / (float)steps;
                        Vector3 centre = root + turn * new Vector3(0f, -droop * length * along * along + 0.05f * along, length * along);
                        // Normals lean outwards and up, so the whole tree is lit as one soft shape.
                        Vector3 normal = (turn * Vector3.forward * 0.55f + Vector3.up * 0.85f).normalized;
                        Vector3 sideways = turn * Vector3.right * half, sag = Vector3.down * half * 0.35f;
                        int l = green.Vertex(centre - sideways + sag, normal, new Vector2(0f, along));
                        green.Vertex(centre, normal, new Vector2(0.5f, along));
                        green.Vertex(centre + sideways + sag, normal, new Vector2(1f, along));
                        if (row >= 0)
                        {
                            green.Quad(row, row + 1, l + 1, l);
                            green.Quad(row + 1, row + 2, l + 2, l + 1);
                        }
                        row = l;
                    }
                }
            }
            for (int i = 0; i < 3; i++) // the tip
            {
                Quaternion turn = Quaternion.Euler(0f, i * 60f, 0f);
                Vector3 side = turn * Vector3.right * 0.38f, up = Vector3.up * 1.5f, at = Vector3.up * (height - 1.1f);
                Vector3 n = (turn * Vector3.forward + Vector3.up).normalized;
                green.Quad(green.Vertex(at - side, n, Vector2.zero), green.Vertex(at + side, n, Vector2.right), green.Vertex(at + side + up, n, Vector2.one), green.Vertex(at - side + up, n, Vector2.up));
            }
            needles = green.Build(plain ? "Needles, plain" : "Needles");
        }

        /// <summary>On trial: a fir far away, eight skirts of the same boughs instead of 72 single ones, a quarter of the triangles. Same height and width.</summary>
        internal static Mesh FarFir(int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            const int skirts = 8, sides = 4;
            var green = new MeshBuilder();
            for (int w = 0; w < skirts; w++)
            {
                float t = w / (skirts - 0.7f), y = Mathf.Lerp(2.9f, 9.3f, Mathf.Pow(t, 0.9f)), reach = Mathf.Lerp(3.0f, 0.55f, Mathf.Pow(t, 0.85f)) * R(0.86f, 1.12f), start = R(0f, 360f);
                float fall = Mathf.Lerp(1.3f, 0.8f, t); // over the skirt below, so that no sky shows between them
                for (int b = 0; b < sides; b++)
                {
                    Quaternion turn = Quaternion.Euler(0f, start + b * 360f / sides, 0f);
                    float length = reach * R(0.85f, 1.12f);
                    Vector3 normal = (turn * Vector3.forward * 0.55f + Vector3.up * 0.85f).normalized, side = turn * Vector3.right;
                    Vector3 inner = Vector3.up * (y + 0.25f) + turn * Vector3.forward * 0.1f, outer = Vector3.up * (y - fall) + turn * Vector3.forward * length;
                    int first = green.Vertex(inner - side * length * 0.3f, normal, new Vector2(0f, 0.1f));
                    green.Vertex(inner + side * length * 0.3f, normal, new Vector2(1f, 0.1f));
                    green.Vertex(outer + side * length * 0.85f, normal, new Vector2(1f, 1f));
                    green.Vertex(outer - side * length * 0.85f, normal, new Vector2(0f, 1f));
                    green.Quad(first, first + 1, first + 2, first + 3);
                }
            }
            for (int i = 0; i < 2; i++) // the tip
            {
                Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
                Vector3 side = turn * Vector3.right * 0.38f, up = Vector3.up * 1.5f, at = Vector3.up * 8.9f, n = (turn * Vector3.forward + Vector3.up).normalized;
                green.Quad(green.Vertex(at - side, n, Vector2.zero), green.Vertex(at + side, n, Vector2.right), green.Vertex(at + side + up, n, Vector2.one), green.Vertex(at - side + up, n, Vector2.up));
            }
            return green.Build("Needles, far");
        }

        /// <summary>A lumpy boulder; its shape is also its collider.</summary>
        public static void Rock(Transform parent, Vector3 at, float size, int seed, Material material, Surface surface, bool solid = true)
        {
            var random = new System.Random(seed);
            Mesh mesh = RockShape(random, size, solid ? 3 : 1, out System.Func<Vector3, Vector3> outside);
            var rock = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
            rock.transform.SetParent(parent, false);
            rock.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
            rock.GetComponent<MeshRenderer>().sharedMaterial = material;
            // The collider comes first: added later, it would take the detailed picture mesh by itself.
            MeshCollider collider = solid ? rock.AddComponent<MeshCollider>() : null;
            rock.GetComponent<MeshFilter>().sharedMesh = mesh;
            if (!solid) return;
            collider.sharedMesh = Hull(outside);
            collider.convex = true;
            rock.AddComponent<SurfaceZone>().surface = surface;
            if (size < 1.2f) return;
            var anchor = rock.AddComponent<WinchAnchor>();
            anchor.solid = collider;
            anchor.height = size * 0.25f;
        }

        /// <param name="splits">3 for one that is looked at closely, 1 for one far away.</param>
        /// <param name="outside">Where its surface is in a direction, also for <see cref="Hull"/>.</param>
        internal static Mesh RockShape(System.Random random, float size, int splits, out System.Func<Vector3, Vector3> outside)
        {
            float ox = (float)random.NextDouble() * 50f, oy = (float)random.NextDouble() * 50f;
            Icosphere(splits, out List<Vector3> points, out List<int> triangles);
            var cuts = new Vector4[6]; // flat faces, as if split
            for (int i = 0; i < cuts.Length; i++)
            {
                Vector3 d = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.35f, (float)random.NextDouble() - 0.5f).normalized;
                cuts[i] = new Vector4(d.x, d.y, d.z, 0.34f + (float)random.NextDouble() * 0.10f);
            }
            Vector3 Outside(Vector3 d)
            {
                float r = 0.5f * (0.85f + 0.35f * Noise(d * 1.4f, ox, oy) + 0.10f * Noise(d * 4.5f, oy, ox));
                foreach (Vector4 cut in cuts)
                {
                    float facing = d.x * cut.x + d.y * cut.y + d.z * cut.z;
                    if (facing * r > cut.w) r = Mathf.Lerp(r, cut.w / facing, 0.85f);
                }
                return Vector3.Scale(d * r, new Vector3(1f, 0.8f, 1f)) * size;
            }
            for (int i = 0; i < points.Count; i++) points[i] = Outside(points[i]);
            var mesh = new Mesh { name = "Rock" };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            outside = Outside;
            return mesh;
        }

        /// <summary>120 points spread evenly over a shape. The physics engine allows a convex shape 255 faces.</summary>
        internal static Mesh Hull(System.Func<Vector3, Vector3> surface)
        {
            const int count = 120;
            var points = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / count, ring = Mathf.Sqrt(1f - y * y), turn = i * 2.39996f;
                points[i] = surface(new Vector3(Mathf.Cos(turn) * ring, y, Mathf.Sin(turn) * ring));
            }
            var triangles = new int[count];
            for (int i = 0; i < count; i++) triangles[i] = i;
            return new Mesh { name = "Rock hull", vertices = points, triangles = triangles };
        }

        private static float Noise(Vector3 p, float ox, float oy)
            => (Mathf.PerlinNoise(p.x + ox + 10f, p.y + oy + 10f) + Mathf.PerlinNoise(p.y + oy + 30f, p.z + ox + 30f) + Mathf.PerlinNoise(p.z + ox + 50f, p.x + oy + 50f)) / 1.5f - 1f;

        private static void Icosphere(int splits, out List<Vector3> points, out List<int> triangles)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            points = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0), new Vector3(0, -1, t), new Vector3(0, 1, t),
                new Vector3(0, -1, -t), new Vector3(0, 1, -t), new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < points.Count; i++) points[i] = points[i].normalized;
            triangles = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int s = 0; s < splits; s++)
            {
                var middle = new Dictionary<long, int>();
                var next = new List<int>(triangles.Count * 4);
                List<Vector3> all = points;
                int Mid(int a, int b)
                {
                    long key = ((long)Mathf.Min(a, b) << 32) + Mathf.Max(a, b);
                    if (middle.TryGetValue(key, out int m)) return m;
                    all.Add((all[a] + all[b]).normalized);
                    return middle[key] = all.Count - 1;
                }
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                triangles = next;
            }
        }

        /// <summary>A log along the x axis with bark and sawn ends. Looks only.</summary>
        public static Transform Log(Transform parent, Vector3 at, Quaternion rotation, float radius, float length, int seed, TrackLook look)
        {
            var random = new System.Random(seed);
            var outline = new Vector2[7];
            for (int i = 0; i < 7; i++) outline[i] = new Vector2(radius * (0.95f + (float)random.NextDouble() * 0.08f), (i / 6f - 0.5f) * length);
            Transform log = new MeshBuilder().Lathe(outline, 18, 2f).Show("Log", parent, look.bark);
            log.localPosition = at;
            log.localRotation = rotation;
            var ends = new MeshBuilder();
            ends.Lathe(new[] { new Vector2(0f, -length * 0.5f), new Vector2(outline[0].x, -length * 0.5f) }, 18);
            ends.Lathe(new[] { new Vector2(outline[6].x, length * 0.5f), new Vector2(0f, length * 0.5f) }, 18);
            ends.Show("Ends", log, look.cutWood);
            return log;
        }
    }
}
