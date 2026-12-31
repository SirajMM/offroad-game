using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>What a shape looks like after shade, wear and dirt were worked out: a picture for the large faces, numbers in the corners for the small ones.</summary>
    public sealed class Baked
    {
        public int Size;
        /// <summary>Red: open to the sky. Green: edge that wears. Blue: where dirt gathers. Alpha: water runs down here.</summary>
        public Color32[] Picture;
        public Vector2[] Atlas;
        public float[] Open, Wear, Dirt;
        public int Hidden;
    }

    public static class Bake
    {
        private const int Rays = 40, Threads = 6;
        private static readonly Vector3[] Ways = MakeWays(Rays);

        // Even points on a half ball, more of them near the middle, as light counts there.
        private static Vector3[] MakeWays(int n)
        {
            var ways = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, r = Mathf.Sqrt(u), a = i * 2.39996323f;
                ways[i] = new Vector3(r * Mathf.Cos(a), r * Mathf.Sin(a), Mathf.Sqrt(1f - u));
            }
            return ways;
        }

        /// <summary>All that throws shade, without the panes.</summary>
        public static RayTree Tree(params (Sculpt shape, Matrix4x4 at)[] parts)
        {
            var corners = new List<Vector3>();
            foreach ((Sculpt shape, Matrix4x4 at) in parts)
            {
                if (shape == null) continue;
                for (int i = 0; i < shape.T.Count; i++)
                    if (!SkinValues.SeeThrough(shape.Skins[shape.T[i - i % 3]])) corners.Add(at.MultiplyPoint3x4(shape.P[shape.T[i]]));
            }
            return new RayTree(corners);
        }

        /// <summary>Takes out triangles nobody can see: ends of bars inside other parts, faces against each other.</summary>
        public static int Cull(Sculpt s, RayTree tree, float room)
        {
            int count = s.T.Count / 3;
            var corners = new Vector3[s.T.Count];
            for (int i = 0; i < corners.Length; i++) corners[i] = s.P[s.T[i]];
            bool[] keep = RayJobs.Seen(tree, Ways, corners, room);
            var left = new List<int>(s.T.Count);
            for (int i = 0; i < count; i++) if (keep[i]) { left.Add(s.T[i * 3]); left.Add(s.T[i * 3 + 1]); left.Add(s.T[i * 3 + 2]); }
            s.T.Clear();
            s.T.AddRange(left);
            return count - left.Count / 3;
        }

        /// <summary>The same for parts that move against each other: only what is hidden by its own part goes.</summary>
        public static int CullByPart(Sculpt s)
        {
            var parts = new Dictionary<int, List<int>>();
            for (int i = 0; i < s.T.Count; i += 3)
            {
                int part = s.Blend[s.T[i]] > 0f || s.Blend[s.T[i + 1]] > 0f ? -1 : s.BoneA[s.T[i]];
                if (!parts.TryGetValue(part, out List<int> list)) parts[part] = list = new List<int>();
                list.Add(s.T[i]); list.Add(s.T[i + 1]); list.Add(s.T[i + 2]);
            }
            int gone = 0;
            var left = new List<int>();
            foreach (KeyValuePair<int, List<int>> part in parts)
            {
                s.T.Clear();
                s.T.AddRange(part.Value);
                if (part.Key >= 0) gone += Cull(s, Tree((s, Matrix4x4.identity)), 0.12f);
                left.AddRange(s.T);
            }
            s.T.Clear();
            s.T.AddRange(left);
            return gone;
        }

        internal static void Basis(Vector3 n, out Vector3 u, out Vector3 v)
        {
            u = Vector3.Cross(Mathf.Abs(n.y) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 1f, 0f), n).Unit();
            v = Vector3.Cross(n, u);
        }

        // Shade of something at this distance, and how much it makes a corner.
        internal static float Dark(float far) => Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(far / 2.2f));
        internal static float Near(float far) => Mathf.Clamp01(1f - far / 0.09f);

        /// <summary>On how many places a triangle is looked at. Large ones have more, as a small part of them may show.</summary>
        internal static int Spots(Vector3 a, Vector3 b, Vector3 c)
        {
            float longest = Mathf.Max((b - a).magnitude, Mathf.Max((c - b).magnitude, (a - c).magnitude));
            return longest > 0.8f ? 40 : longest > 0.25f ? 20 : 7;
        }

        /// <summary>The middle, near the corners, near the middles of the edges, then scattered.</summary>
        internal static Vector3 Spot(Vector3 a, Vector3 b, Vector3 c, int k)
        {
            Vector3 m = (a + b + c) / 3f;
            switch (k)
            {
                case 0: return m;
                case 1: return Vector3.Lerp(a, m, 0.12f);
                case 2: return Vector3.Lerp(b, m, 0.12f);
                case 3: return Vector3.Lerp(c, m, 0.12f);
                case 4: return Vector3.Lerp((a + b) * 0.5f, m, 0.1f);
                case 5: return Vector3.Lerp((b + c) * 0.5f, m, 0.1f);
                case 6: return Vector3.Lerp((c + a) * 0.5f, m, 0.1f);
            }
            float q = Mathf.Sqrt(Mathf.Repeat(k * 0.754877666f, 1f)), w = Mathf.Repeat(k * 0.569840296f, 1f);
            return a * (1f - q) + b * (q * (1f - w)) + c * (q * w);
        }

        /// <summary>Places dirt is thrown to by the wheels, from where the truck's parts are.</summary>
        private static float Spray(Vector3 p, Vector3 n)
        {
            float most = 0f;
            foreach (float z in Plan.AxleZ)
            {
                float dz = p.z - z, dy = p.y - Plan.Rest, d = Mathf.Sqrt(dz * dz + dy * dy), beside = Mathf.Abs(Mathf.Abs(p.x) - 1.05f);
                most = Mathf.Max(most, Mathf.Clamp01(1.5f - d / 0.95f) * Mathf.Clamp01(1.35f - beside * 1.6f));
                // Behind each wheel it flies up along the side.
                if (dz < 0f) most = Mathf.Max(most, 0.85f * Mathf.Clamp01(1f + dz / 1.9f) * Mathf.Clamp01(1.05f - (p.y + 0.3f) / (0.55f - dz * 0.55f)));
            }
            if (p.z < -3.6f) most = Mathf.Max(most, Mathf.Clamp01(1.25f - p.y * 0.75f));
            return Mathf.Clamp01(most + (n.y < -0.5f && p.y < 0.9f ? 0.2f : 0f));
        }

        private static float Dirty(Vector3 p, Vector3 n, float corner) =>
            Mathf.Clamp01(corner * 1.5f + Spray(p, n) * 0.55f + Mathf.Clamp01(n.y) * 0.16f);

        private static float Hash(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; }
        private static float Noise(float x, int row) { int i = Mathf.FloorToInt(x); float f = x - i; f = f * f * (3f - 2f * f); return Mathf.Lerp(Hash(i, row), Hash(i + 1, row), f); }

        /// <summary>Rust that runs down from the head of a bolt: a thin thread, each of its own length.</summary>
        private static float Runs(Sculpt s, List<int>[] bins, Vector3 p, Vector3 n)
        {
            float most = 0f;
            foreach (int i in bins[Bin(p.z)])
            {
                Vector3 d = p - s.Heads[i], look = s.HeadsLook[i];
                if (d.y > 0.004f || d.y < -0.26f || Vector3.Dot(n, look) < 0.8f || Mathf.Abs(Vector3.Dot(d, look)) > 0.030f) continue;
                float own = Hash(i, 7), length = 0.05f + 0.20f * own * own, across = Mathf.Abs(d.x * look.z - d.z * look.x);
                float down = -d.y / length, wide = 0.0095f + 0.004f * Hash(i, 9) - 0.004f * down;
                if (Hash(i, 11) < 0.25f || down > 1f) continue; // some hold tight and stay clean
                most = Mathf.Max(most, Mathf.Clamp01(1.6f - across / wide) * Mathf.Clamp01(1.3f - 1.3f * down));
            }
            return most > 0.02f ? 0.68f + 0.32f * most : 0f;
        }

        private static int Bin(float z) => Mathf.Clamp(Mathf.FloorToInt((z + 5f) * 8f), 0, 79);

        /// <summary>Faces that look into the cab. Daylight goes there from wall to wall, which the rays do not know.</summary>
        private static bool Indoors(Vector3 p, Vector3 n) =>
            Mathf.Abs(p.x) < 1.16f && p.y > 0.60f && p.y < 2.36f && p.z > 0.42f && p.z < 1.96f && Vector3.Dot(n, new Vector3(0f, 1.45f, 1.15f) - p) > 0.08f;

        /// <summary>Openness as it is inside the cab, where the dark is lifted by light from the other walls.</summary>
        public static float Lifted(float open) => Mathf.Lerp(0.48f, 1f, Mathf.Pow(Mathf.Clamp01(open), 0.6f));

        /// <param name="size">Width of the picture; 0 keeps everything in the corners.</param>
        public static Baked Run(Sculpt s, RayTree tree, int size, bool lift = false)
        {
            var bins = new List<int>[80];
            for (int i = 0; i < bins.Length; i++) bins[i] = new List<int>();
            for (int i = 0; i < s.Heads.Count; i++) if (Mathf.Abs(s.HeadsLook[i].y) < 0.5f) for (int b = Bin(s.Heads[i].z - 0.03f); b <= Bin(s.Heads[i].z + 0.03f); b++) bins[b].Add(i);
            var baked = new Baked { Size = size, Atlas = new Vector2[s.P.Count], Open = new float[s.P.Count], Wear = new float[s.P.Count], Dirt = new float[s.P.Count] };
            var used = new bool[s.Atlas.Count];
            var needed = new bool[s.P.Count];
            var inside = new Vector3[s.P.Count];
            var share = new int[s.P.Count];
            for (int i = 0; i < s.T.Count; i += 3)
            {
                Vector3 m = (s.P[s.T[i]] + s.P[s.T[i + 1]] + s.P[s.T[i + 2]]) / 3f;
                for (int k = 0; k < 3; k++) { int c = s.T[i + k]; needed[c] = true; inside[c] += m; share[c]++; }
                if (s.Charts[s.T[i]] >= 0) used[s.Charts[s.T[i]]] = true;
            }
            var options = new ParallelOptions { MaxDegreeOfParallelism = Threads };
            var asked = new List<int>();
            for (int i = 0; i < s.P.Count; i++) if (needed[i] && (size == 0 || s.Charts[i] < 0)) asked.Add(i);
            var at = new Vector3[asked.Count];
            var way = new Vector3[asked.Count];
            var spin = new float[asked.Count];
            // A corner is looked at from a little inside its triangles, so that it does not start within a neighbour.
            for (int i = 0; i < at.Length; i++) { int c = asked[i]; at[i] = Vector3.Lerp(s.P[c], inside[c] / share[c], 0.12f); way[i] = s.N[c]; spin[i] = c * 1.7f; }
            Vector3[] seen = RayJobs.Look(tree, Ways, at, way, spin);
            for (int i = 0; i < at.Length; i++)
            {
                int c = asked[i];
                baked.Open[c] = lift && Indoors(at[i], way[i]) ? Lifted(seen[i].x) : seen[i].x;
                baked.Dirt[c] = Dirty(at[i], way[i], seen[i].y);
                baked.Wear[c] = s.Edge[c];
            }
            if (size == 0) { for (int i = 0; i < s.P.Count; i++) s.Charts[i] = -1; return baked; }

            // The first corner of the picture is white: small parts look there and take their own numbers.
            float scale = Pack(s, used, size);
            Vector2 Laid(int corner)
            {
                Sculpt.Chart c = s.Atlas[s.Charts[corner]];
                Vector2 q = s.Bake[corner] * (scale * c.Density);
                return new Vector2(c.X + (c.Turned ? q.y : q.x), c.Y + (c.Turned ? q.x : q.y));
            }
            for (int i = 0; i < s.P.Count; i++) baked.Atlas[i] = s.Charts[i] >= 0 && needed[i] ? Laid(i) / size : new Vector2(2f, 2f) / size;

            var chart = new int[size * size];
            var place = new Vector3[size * size];
            var face = new Vector3[size * size];
            for (int t = 0; t < s.T.Count; t += 3)
            {
                int ia = s.T[t], ib = s.T[t + 1], ic = s.T[t + 2], id = s.Charts[ia];
                if (id < 0) continue;
                Vector2 a = Laid(ia), b = Laid(ib), c = Laid(ic);
                float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (Mathf.Abs(area) < 1e-6f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 0.5f)), x1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 0.5f));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 0.5f)), y1 = Mathf.Min(size - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 0.5f));
                float slack = 0.35f * ((b - a).magnitude + (c - b).magnitude + (a - c).magnitude) / Mathf.Abs(area) / 3f;
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float u = ((b.x - q.x) * (c.y - q.y) - (b.y - q.y) * (c.x - q.x)) / area, v = ((c.x - q.x) * (a.y - q.y) - (c.y - q.y) * (a.x - q.x)) / area, w = 1f - u - v;
                    float least = Mathf.Min(u, Mathf.Min(v, w));
                    if (least < -slack) continue;
                    int k = y * size + x;
                    if (chart[k] != 0 && least < 0f) continue;
                    u = Mathf.Clamp01(u); v = Mathf.Clamp01(v); w = Mathf.Clamp01(w);
                    float sum = u + v + w;
                    chart[k] = id + 1;
                    place[k] = (s.P[ia] * u + s.P[ib] * v + s.P[ic] * w) / sum;
                    face[k] = (s.N[ia] * u + s.N[ib] * v + s.N[ic] * w).Unit();
                }
            }

            // All rays in one go.
            asked.Clear();
            for (int k = 0; k < chart.Length; k++) if (chart[k] != 0) asked.Add(k);
            at = new Vector3[asked.Count];
            way = new Vector3[asked.Count];
            spin = new float[asked.Count];
            for (int i = 0; i < at.Length; i++) { int k = asked[i]; at[i] = place[k]; way[i] = face[k]; spin[i] = Hash(k % size, k / size) * 6.283f; }
            seen = RayJobs.Look(tree, Ways, at, way, spin);
            var light = new Vector3[size * size];
            for (int i = 0; i < at.Length; i++) light[asked[i]] = seen[i];

            var value = new Vector4[size * size];
            float metre = scale;
            Parallel.For(0, size, options, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    int k = y * size + x;
                    if (chart[k] == 0) continue;
                    Vector3 p = place[k], n = face[k];
                    float open = light[k].x, corner = light[k].y, leak = light[k].z;
                    if (lift && Indoors(p, n)) open = Lifted(open);
                    // Way to the edge of the piece: that is where paint goes first.
                    float edge = 0f;
                    Sculpt.Chart c = s.Atlas[chart[k] - 1];
                    if (c.Edged)
                    {
                        float reach = Mathf.Max(2.6f, 0.020f * metre * c.Density);
                        int cells = Mathf.CeilToInt(reach);
                        float near = reach;
                        for (int dy = -cells; dy <= cells; dy++)
                        for (int dx = -cells; dx <= cells; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx >= 0 && ny >= 0 && nx < size && ny < size && chart[ny * size + nx] == chart[k]) continue;
                            near = Mathf.Min(near, Mathf.Sqrt(dx * dx + dy * dy) - 0.5f);
                        }
                        edge = Mathf.Clamp01(1f - (near - 0.5f) / reach);
                    }
                    if (leak > 0f)
                    {
                        // Threads of water: thin lines that end at different heights.
                        float across = Mathf.Abs(n.x) > Mathf.Abs(n.z) ? p.z : p.x;
                        float thread = Noise(across * 130f, 1) * 0.65f + Noise(across * 43f, 2) * 0.35f;
                        leak = Mathf.Clamp01((thread - 0.42f) * 2.6f) * Mathf.Clamp01(leak * 1.5f - 0.5f * Noise(across * 90f, 3)) * 0.68f; // above this it is rust from a bolt
                    }
                    if (Mathf.Abs(n.y) < 0.5f) leak = Mathf.Max(leak, Runs(s, bins, p, n));
                    value[k] = new Vector4(open, edge, Dirty(p, n, corner), leak);
                }
            });
            // Smooths the grain of the rays, within each piece only.
            for (int pass = 0; pass < 2; pass++)
            {
                var from = value;
                var to = new Vector4[size * size];
                Parallel.For(0, size, options, y =>
                {
                    for (int x = 0; x < size; x++)
                    {
                        int k = y * size + x;
                        if (chart[k] == 0) continue;
                        float sum = 0f, bright = 0f, dirt = 0f;
                        for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
                            int j = ny * size + nx;
                            if (chart[j] != chart[k]) continue;
                            float w = dx == 0 && dy == 0 ? 2f : dx == 0 || dy == 0 ? 1f : 0.6f;
                            sum += w; bright += from[j].x * w; dirt += from[j].z * w;
                        }
                        to[k] = new Vector4(bright / sum, from[k].y, dirt / sum, from[k].w);
                    }
                });
                value = to;
            }
            // Runs the edges out, so that smaller copies of the picture do not mix with the empty ground.
            for (int pass = 0; pass < 5; pass++)
            {
                var next = (int[])chart.Clone();
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int k = y * size + x;
                    if (chart[k] != 0) continue;
                    Vector4 sum = Vector4.zero;
                    int count = 0, id = 0;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= size || ny >= size || chart[ny * size + nx] == 0) continue;
                        sum += value[ny * size + nx]; count++; id = chart[ny * size + nx];
                    }
                    if (count == 0) continue;
                    value[k] = sum / count;
                    next[k] = id;
                }
                chart = next;
            }
            baked.Picture = new Color32[size * size];
            byte Byte(float f) => (byte)Mathf.RoundToInt(Mathf.Clamp01(f) * 255f);
            for (int k = 0; k < value.Length; k++) baked.Picture[k] = chart[k] == 0 ? new Color32(190, 0, 60, 0) : new Color32(Byte(value[k].x), Byte(value[k].y), Byte(value[k].z), Byte(value[k].w));
            for (int y = 0; y < 6; y++) for (int x = 0; x < 6; x++) baked.Picture[y * size + x] = new Color32(255, 0, 0, 0);
            return baked;
        }

        /// <summary>Lays all pieces side by side, as large as they fit.</summary>
        private static float Pack(Sculpt s, bool[] used, int size)
        {
            var order = new List<int>();
            float area = 0f;
            for (int i = 0; i < used.Length; i++) if (used[i]) { order.Add(i); Sculpt.Chart c = s.Atlas[i]; area += c.W * c.H * c.Density * c.Density; }
            float scale = Mathf.Sqrt(size * (float)size * 0.95f / Mathf.Max(area, 1e-4f));
            const int gap = 5;
            for (; ; scale *= 0.975f)
            {
                float k = scale;
                Vector2Int Box(int i) { Sculpt.Chart c = s.Atlas[i]; int w = Mathf.CeilToInt(c.W * k * c.Density) + gap, h = Mathf.CeilToInt(c.H * k * c.Density) + gap; return new Vector2Int(Mathf.Max(w, h), Mathf.Min(w, h)); }
                order.Sort((a, b) => { Vector2Int p = Box(a), q = Box(b); return p.y != q.y ? q.y.CompareTo(p.y) : q.x != p.x ? q.x.CompareTo(p.x) : a.CompareTo(b); });
                // Height of what lies there already, column by column.
                var sky = new List<Vector2Int> { new Vector2Int(0, 8) };
                bool fits = true;
                foreach (int i in order)
                {
                    Vector2Int box = Box(i);
                    int bestY = int.MaxValue, bestX = 0;
                    for (int n = 0; n < sky.Count; n++)
                    {
                        int x = sky[n].x;
                        if (x + box.x > size) break;
                        int y = 0;
                        for (int m = n; m < sky.Count && sky[m].x < x + box.x; m++) y = Mathf.Max(y, sky[m].y);
                        if (y < bestY) { bestY = y; bestX = x; }
                    }
                    if (bestY == int.MaxValue || bestY + box.y > size) { fits = false; break; }
                    Sculpt.Chart c = s.Atlas[i];
                    c.X = bestX + 2;
                    c.Y = bestY + 2;
                    c.Turned = c.H * k * c.Density > c.W * k * c.Density;
                    // The new top edge.
                    int end = bestX + box.x, after = 0;
                    var next = new List<Vector2Int>();
                    for (int n = 0; n < sky.Count; n++)
                    {
                        int to = n + 1 < sky.Count ? sky[n + 1].x : size;
                        if (sky[n].x < bestX) next.Add(sky[n]);
                        if (sky[n].x <= end && to > end) after = sky[n].y;
                    }
                    next.Add(new Vector2Int(bestX, bestY + box.y));
                    if (end < size) next.Add(new Vector2Int(end, after));
                    foreach (Vector2Int q in sky) if (q.x > end) next.Add(q);
                    sky = next;
                }
                if (fits) return scale;
            }
        }
    }
}
