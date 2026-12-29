using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Gives the rocks of the scene broken faces. The new shape keeps close to the one that wheels touch, so what is seen is still what is
    /// driven over; <see cref="Told"/> says how close.
    /// </summary>
    public class RockShapes
    {
        private class Rock { public MeshFilter Filter; public MeshRenderer Renderer; public Mesh Today, New; }

        private readonly List<Rock> _rocks = new List<Rock>();
        private readonly Material _today, _new;
        private readonly Dictionary<Vector2Int, List<Piece>> _debris = new Dictionary<Vector2Int, List<Piece>>();
        public readonly Scatter Debris;
        public string Told { get; private set; }

        public RockShapes(Land land, Material today, Material rock, Material stone)
        {
            _today = today;
            _new = rock;
            float furthest = 0f, sum = 0f, before = 0f, beforeSum = 0f;
            int measured = 0;
            long triangles = 0;
            var loose = new[] { Loose(11), Loose(12), Loose(13), Loose(14) };
            foreach (MeshRenderer shown in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.InstanceID))
            {
                if (shown.name != "Rock" || shown.sharedMaterial != today) continue;
                var one = new Rock { Filter = shown.GetComponent<MeshFilter>(), Renderer = shown };
                one.Today = one.Filter.sharedMesh;
                Vector3 at = shown.transform.position;
                int seed = Mathf.RoundToInt(at.x * 131f) ^ Mathf.RoundToInt(at.z * 977f);
                var solid = shown.GetComponent<MeshCollider>();
                one.New = Break(one.Today, shown.transform, land, seed, solid == null);
                _rocks.Add(one);
                triangles += one.New.GetIndexCount(0) / 3;
                if (solid == null) continue;
                Scree(land, at, solid.bounds.extents.x, seed);
                if (!Application.isEditor) continue;
                // How far the picture is from what a wheel touches, over the part above the ground.
                (float most, float mean) = Off(one.New, solid);
                (float mostToday, float meanToday) = Off(one.Today, solid);
                furthest = Mathf.Max(furthest, most / solid.bounds.size.x);
                before = Mathf.Max(before, mostToday / solid.bounds.size.x);
                sum += mean;
                beforeSum += meanToday;
                measured++;
            }
            Told = $"{_rocks.Count} rocks, {triangles} triangles; above the shape that wheels touch by {sum / Mathf.Max(1, measured) * 100f:0.0} cm on average (today {beforeSum / Mathf.Max(1, measured) * 100f:0.0}), at most {furthest * 100f:0.0} % of a rock's width (today {before * 100f:0.0})";
            var kinds = new[]
            {
                new Scatter.Kind { Near = loose[0], Far = GroundShapes.Stone(21, 0, 0.7f, 0f), Swap = 14f, End = 55f, Material = stone },
                new Scatter.Kind { Near = loose[1], Far = GroundShapes.Stone(22, 0, 0.5f, 0f), Swap = 14f, End = 55f, Material = stone },
            };
            Debris = new Scatter(kinds, (x, z, found) =>
            {
                if (!_debris.TryGetValue(new Vector2Int(Mathf.RoundToInt(x / Scatter.Side), Mathf.RoundToInt(z / Scatter.Side)), out List<Piece> here)) return;
                foreach (Piece p in here) found.Add((p.Look % 1f < 0.5f ? 0 : 1, p));
            });
        }

        private static Mesh Loose(int seed) => GroundShapes.Stone(seed, 1, seed % 2 == 0 ? 0.5f : 0.7f, 0f);

        /// <summary>Stones that broke off lie round the foot, most of them half buried. None stands up more than 6 cm: wheels pass through them.</summary>
        private void Scree(Land land, Vector3 rock, float half, int seed)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int count = Mathf.RoundToInt(3f + half * 6f);
            for (int i = 0; i < count; i++)
            {
                float turn = R(0f, 6.283f), away = half * R(0.85f, 1.15f) + R(0f, 1f) * R(0f, 1f) * half * 1.4f, size = R(0.06f, 0.15f) + half * R(0f, 0.16f) * R(0f, 1f);
                float x = rock.x + Mathf.Cos(turn) * away, z = rock.z + Mathf.Sin(turn) * away, flat = i % 2 == 0 ? 0.7f : 0.5f;
                bool field = x > land.FlatMinX && x < land.FlatMaxX && z > land.FlatMinZ && z < land.FlatMaxZ;
                float up = Mathf.Min(0.06f, size * flat * 0.5f * R(0.3f, 0.9f));
                var piece = new Piece { At = new Vector3(x, (field ? 0f : land.Height(x, z)) + up - size * flat * 0.5f, z), Size = size, Turn = R(0f, 6.283f), LeanX = R(-0.25f, 0.25f), LeanZ = R(-0.25f, 0.25f), Look = Mathf.Floor(R(0f, 15.9f)) + (i % 2 == 0 ? 0f : 0.5f) + R(0f, 0.48f) };
                var square = new Vector2Int(Mathf.FloorToInt(x / Scatter.Side), Mathf.FloorToInt(z / Scatter.Side));
                if (!_debris.TryGetValue(square, out List<Piece> here)) _debris[square] = here = new List<Piece>();
                here.Add(piece);
            }
        }

        private static (float Most, float Mean) Off(Mesh mesh, MeshCollider solid)
        {
            float most = 0f, sum = 0f;
            int count = 0;
            Vector3[] points = mesh.vertices;
            for (int i = 0; i < points.Length; i += 3)
            {
                Vector3 p = solid.transform.TransformPoint(points[i]);
                float d = Vector3.Distance(p, solid.ClosestPoint(p));
                most = Mathf.Max(most, d);
                sum += d;
                count++;
            }
            return (most, sum / Mathf.Max(1, count));
        }

        public void Show(bool on)
        {
            foreach (Rock r in _rocks)
            {
                r.Filter.sharedMesh = on ? r.New : r.Today;
                r.Renderer.sharedMaterial = on ? _new : _today;
            }
        }

        /// <summary>Planes cut a little off the round shape, and between them it may stand out a little. Both are kept to a few centimetres.</summary>
        private static Mesh Break(Mesh round, Transform place, Land land, int seed, bool small)
        {
            var random = new System.Random(seed);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Vector3[] old = round.vertices;
            int[] sides = round.triangles;
            float size = 0f;
            foreach (Vector3 p in old) size = Mathf.Max(size, p.magnitude);
            float inside = small ? size * 0.25f : 0.028f + 0.045f * Mathf.Max(0f, size - 0.6f), outside = inside * 1.25f;
            int count = small ? 9 : 24;
            var planes = new Vector4[count];
            for (int k = 0; k < count; k++)
            {
                float y = 1f - 2f * (k + 0.5f) / count, ring = Mathf.Sqrt(1f - y * y), turn = k * 2.39996f + seed;
                Vector3 d = (new Vector3(Mathf.Cos(turn) * ring, y, Mathf.Sin(turn) * ring) + new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)) * 0.34f).normalized;
                float reach = 0f;
                foreach (Vector3 p in old) reach = Mathf.Max(reach, Vector3.Dot(p, d));
                planes[k] = new Vector4(d.x, d.y, d.z, reach - Mathf.Min(inside, reach * 0.35f) * R(0.25f, 1f));
            }
            var on = new int[old.Length];
            var points = new Vector3[old.Length];
            for (int i = 0; i < old.Length; i++)
            {
                float best = 1f + outside / Mathf.Max(0.01f, old[i].magnitude);
                on[i] = -1;
                for (int k = 0; k < count; k++)
                {
                    float facing = Vector3.Dot(old[i], planes[k]);
                    if (facing <= 0.01f * size) continue;
                    if (planes[k].w / facing < best) { best = planes[k].w / facing; on[i] = k; }
                }
                points[i] = old[i] * best;
            }
            float low = Mathf.Max(1f, 0.45f / size); // on a small stone the damp foot is low as well
            var corner = new List<Vector3>();
            var normal = new List<Vector3>();
            var color = new List<Color32>();
            var triangle = new List<int>();
            var known = new Dictionary<long, int>();
            for (int t = 0; t < sides.Length; t += 3)
            {
                int a = sides[t], b = sides[t + 1], c = sides[t + 2];
                bool whole = on[a] >= 0 && on[a] == on[b] && on[b] == on[c];
                Vector3 face = whole ? (Vector3)planes[on[a]] : Vector3.Cross(points[b] - points[a], points[c] - points[a]).normalized;
                foreach (int i in new[] { a, b, c })
                {
                    long key = whole ? i * 64L + on[a] : -1L - corner.Count;
                    if (!known.TryGetValue(key, out int at))
                    {
                        known[key] = at = corner.Count;
                        corner.Add(points[i]);
                        normal.Add(face);
                        Vector3 world = place.TransformPoint(points[i]);
                        bool field = world.x > land.FlatMinX && world.x < land.FlatMaxX && world.z > land.FlatMinZ && world.z < land.FlatMaxZ;
                        float high = world.y - (field ? 0f : land.Height(world.x, world.z)), up = place.TransformDirection(face).y;
                        float tone = whole ? Mathf.Repeat(on[a] * 0.618f, 1f) : 0.7f;
                        color.Add(new Color(Mathf.Clamp01(high * low), whole ? 0f : 1f, tone, Mathf.Clamp01(0.62f + 0.38f * up)));
                    }
                    triangle.Add(at);
                }
            }
            var mesh = new Mesh { name = "Rock, broken" };
            mesh.SetVertices(corner);
            mesh.SetNormals(normal);
            mesh.SetColors(color);
            mesh.SetTriangles(triangle, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A ball of even triangles; its points are directions.</summary>
        public static void Sphere(int splits, out List<Vector3> points, out List<int> triangles)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var all = new List<Vector3>();
            foreach (float a in new[] { 1f, -1f }) foreach (float b in new[] { -1f, 1f }) all.Add(new Vector3(b, a * t, 0f).normalized);
            foreach (float a in new[] { 1f, -1f }) foreach (float b in new[] { -1f, 1f }) all.Add(new Vector3(0f, b, a * t).normalized);
            foreach (float a in new[] { 1f, -1f }) foreach (float b in new[] { -1f, 1f }) all.Add(new Vector3(a * t, 0f, b).normalized);
            var faces = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int s = 0; s < splits; s++)
            {
                var middle = new Dictionary<long, int>();
                var next = new List<int>(faces.Count * 4);
                int Mid(int a, int b)
                {
                    long key = ((long)Mathf.Min(a, b) << 32) + Mathf.Max(a, b);
                    if (middle.TryGetValue(key, out int m)) return m;
                    all.Add((all[a] + all[b]).normalized);
                    return middle[key] = all.Count - 1;
                }
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                faces = next;
            }
            points = all;
            triangles = faces;
        }
    }
}
