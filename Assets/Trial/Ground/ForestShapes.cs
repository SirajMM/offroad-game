using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// What makes a forest floor: patches that cover the ground, dead wood, roots, moss and litter. Wood, moss and stones carry the place in
    /// their picture (metres) in the second coordinates, plants the way from the middle of a blade to its edge.
    /// </summary>
    public partial class GroundShapes
    {
        private static Vector3 Out(float turn) => new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));

        /// <summary>One leaf: a kite of two triangles, or a single one far away.</summary>
        private void Leaf(Vector3 at, Vector3 away, float size, float wide, Color c, bool plain)
        {
            Vector3 flat = Vector3.Cross(Vector3.up, away).normalized, n = Vector3.Cross(away, flat).normalized;
            if (n.y < 0f) n = -n;
            n = (n + Vector3.up * 0.5f).normalized;
            if (plain) { Tri(Point(at - flat * (size * wide), n, c), Point(at + away * (size * 2f), n, c), Point(at + flat * (size * wide), n, c)); return; }
            int a = Point(at, n, Dim(c, 0.75f, c.a)), b = Point(at + away * size + flat * (size * wide), n, c), d = Point(at + away * size - flat * (size * wide), n, c), e = Point(at + away * (size * 2f), n, c);
            Tri(a, b, d);
            Tri(b, e, d);
        }

        /// <summary>Bilberries and short shoots, about 1.2 m across and highest in the middle: the green of a forest floor.</summary>
        public static Mesh Carpet(int seed, int leaves, int blades, float larger, bool plain)
        {
            var s = new GroundShapes(seed);
            const float top = 0.20f;
            var shrubs = new Vector3[8]; // they stand in small shrubs, not evenly
            for (int i = 0; i < shrubs.Length; i++) shrubs[i] = Out(i * 2.4f + s.R(-0.5f, 0.5f)) * (0.17f * Mathf.Sqrt(i)) + Vector3.up * s.R(0.55f, 1f);
            for (int i = 0; i < leaves; i++)
            {
                float turn = s.R(0f, 6.283f), r = Mathf.Sqrt(s.R(0f, 1f)) * 0.19f, dome = 1f - r * r * 17f, y = top * dome * Mathf.Sqrt(s.R(0.05f, 1f)) * shrubs[i % 8].y, tone = s.R(0.65f, 1.35f), pick = s.R(0f, 1f);
                Color c = pick < 0.05f ? C(0.120f * tone, 0.056f * tone, 0.024f * tone, 1f) : pick < 0.16f ? C(0.120f * tone, 0.105f * tone, 0.035f * tone, 1f) : C(0.052f * tone, 0.092f * tone, 0.026f * tone, 1f);
                float high = Mathf.Clamp01(y / top);
                Vector3 away = Quaternion.Euler(s.R(-30f, 25f), s.R(0f, 360f), 0f) * Vector3.forward;
                s.Leaf(Out(turn) * r + new Vector3(shrubs[i % 8].x, y, shrubs[i % 8].z), away, s.R(0.022f, 0.038f) * larger, 0.55f, Dim(c, 0.35f + 0.65f * high, high), plain);
            }
            for (int i = 0; i < blades; i++)
            {
                float turn = s.R(0f, 6.283f), r = Mathf.Sqrt(s.R(0f, 1f)) * 0.66f, tone = s.R(0.7f, 1.3f);
                Color high = s.R(0f, 1f) < 0.25f ? C(0.140f * tone, 0.118f * tone, 0.066f * tone, 1f) : C(0.062f * tone, 0.100f * tone, 0.030f * tone, 1f);
                s.Blade(Out(turn) * r + Vector3.down * 0.02f, s.R(0f, 360f), s.R(0.10f, 0.24f), s.R(0.1f, 0.7f), s.R(0.2f, 1.2f), 0.0045f * larger, plain ? 1 : 2, Dim(high, 0.25f, 0f), high, top);
            }
            return s.Build("Carpet");
        }

        /// <summary>Rough grass in the open, about 1.2 m across, with last year's stalks between the green.</summary>
        public static Mesh Meadow(int seed, int blades, int parts, float half)
        {
            var s = new GroundShapes(seed);
            for (int i = 0; i < blades; i++)
            {
                float turn = s.R(0f, 6.283f), r = Mathf.Sqrt(s.R(0f, 1f)) * 0.17f, tone = s.R(0.7f, 1.3f);
                Vector3 tuft = Out(i % 5 * 2.4f + 0.7f) * (0.21f * Mathf.Sqrt(i % 5));
                bool dry = s.R(0f, 1f) < 0.24f; // whole patches are drier than others; that is up to the place, not to the shape
                Color high = dry ? C(0.165f * tone, 0.140f * tone, 0.086f * tone, 1f) : C(0.062f * tone, 0.094f * tone, 0.031f * tone, 1f);
                s.Blade(tuft + Out(turn) * r + Vector3.down * 0.02f, turn * 57.3f + s.R(-70f, 70f), s.R(0.12f, 0.34f) * (1.1f - r * 1.6f), s.R(0.05f, 0.6f), s.R(0.3f, 1.4f), half * s.R(0.8f, 1.3f), parts, Dim(high, 0.25f, 0f), high, 0.26f);
            }
            return s.Build("Meadow");
        }

        /// <summary>A fern with long narrow fronds that arch outwards; every leaflet is a shape of its own.</summary>
        public static Mesh TallFern(int seed, int fronds, int pairs, bool plain)
        {
            var s = new GroundShapes(seed);
            // Every fern has this one shape: a brown frond in it would be seen in each, at the same place. A few are only paler.
            float start = s.R(0f, 6.283f);
            for (int i = 0; i < fronds; i++)
            {
                float tone = s.R(0.75f, 1.2f), length = s.R(0.55f, 0.85f), turn = start + (i + s.R(-0.3f, 0.3f)) * 6.283f / fronds, angle = s.R(0.12f, 0.45f), bend = s.R(1.0f, 1.7f) / pairs, step = length / pairs;
                Color high = s.R(0f, 1f) < 0.10f ? C(0.080f * tone, 0.112f * tone, 0.030f * tone, 1f) : C(0.060f * tone, 0.108f * tone, 0.026f * tone, 1f);
                Vector3 out_ = Out(turn), side = Vector3.Cross(Vector3.up, out_), p = Vector3.zero;
                for (int k = 0; k < pairs; k++)
                {
                    float t = (k + 0.5f) / pairs, reach = 0.155f * Mathf.Pow(Mathf.Clamp01(t * 3.2f), 0.7f) * Mathf.Pow(1f - t, 0.75f) * 1.35f;
                    Vector3 up = Vector3.up * Mathf.Cos(angle) + out_ * Mathf.Sin(angle), n = Vector3.Cross(up, side).normalized;
                    if (n.y < 0f) n = -n;
                    n = (n + Vector3.up * 0.5f).normalized;
                    float tall = Mathf.Clamp01(p.y / 0.5f);
                    Color c = Color.Lerp(Dim(high, 0.4f, 0f), high, Mathf.Clamp01(t * 1.6f));
                    for (int e = -1; e <= 1; e += 2)
                    {
                        float r = reach * s.R(0.85f, 1.12f);
                        Vector3 tip = p + side * (e * r) + up * (step * 0.9f) + Vector3.down * (r * 0.20f);
                        int a = s.Point(p, n, Dim(c, 0.6f, tall)), b = s.Point(p + up * (step * (plain ? 1f : 0.85f)), n, Dim(c, 0.8f, tall)), d = s.Point(tip, n, Dim(c, s.R(0.9f, 1.25f), tall));
                        if (plain) { s.Tri(a, d, b); continue; }
                        int m = s.Point(Vector3.Lerp(p, tip, 0.62f) + up * (step * 0.62f), n, Dim(c, s.R(0.95f, 1.2f), tall));
                        s.Tri(a, d, m);
                        s.Tri(a, m, b);
                    }
                    p += up * step;
                    angle += bend;
                }
            }
            return s.Build("Tall fern");
        }

        /// <summary>A bush up to a man's hip: thin stems with broad leaves in tiers.</summary>
        public static Mesh Bush(int seed, int stems, int leaves, float larger, bool plain)
        {
            var s = new GroundShapes(seed);
            const float top = 0.8f;
            for (int i = 0; i < stems; i++)
            {
                float turn = s.R(0f, 6.283f), lean = s.R(0.05f, 0.75f), length = s.R(0.45f, 0.85f);
                Vector3 way = Vector3.up * Mathf.Cos(lean) + Out(turn) * Mathf.Sin(lean), root = Out(turn) * s.R(0f, 0.12f);
                Color bark = C(0.075f, 0.050f, 0.034f, 0f);
                if (!plain) s.Stick(new[] { root + Vector3.down * 0.03f, root + way * length * 0.92f }, 0.0045f, 0.0015f, 3, bark);
                for (int l = 0; l < leaves; l++)
                {
                    float t = Mathf.Lerp(0.18f, 1f, (l + s.R(0f, 1f)) / leaves), tone = s.R(0.7f, 1.3f);
                    Color c = s.R(0f, 1f) < 0.08f ? C(0.135f * tone, 0.112f * tone, 0.034f * tone, 1f) : C(0.060f * tone, 0.105f * tone, 0.030f * tone, 1f);
                    Vector3 at = root + way * (length * t), away = Quaternion.Euler(s.R(-10f, 35f), s.R(0f, 360f), 0f) * Vector3.forward;
                    s.Leaf(at + away * s.R(0.01f, 0.07f), away, s.R(0.038f, 0.062f) * larger, 0.62f, Dim(c, 0.4f + 0.6f * t, Mathf.Clamp01(at.y / top)), plain);
                }
            }
            return s.Build("Bush");
        }

        /// <summary>A tube through points with its own picture places; colour a: how dry (0 where it touches the ground).</summary>
        private void Tube(Vector3[] path, float[] radius, int sides, float light, float rough, bool capped)
        {
            int ring = -1;
            float run = 0f;
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.8f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(along, u);
                if (i > 0) run += Vector3.Distance(path[i], path[i - 1]);
                int first = _points.Count;
                float start = R(0.92f, 1.08f);
                for (int k = 0; k <= sides; k++)
                {
                    // The last point lies on the first, with the picture gone once round.
                    float a = k * Mathf.PI * 2f / sides, r = radius[i] * (k == sides ? start : k == 0 ? start : 1f + R(-rough, rough));
                    Vector3 n = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    float tone = light * (k == sides ? 1f : R(0.88f, 1.12f)) * 0.5f;
                    Point(path[i] + n * r, n, new Color(tone, tone, tone, Mathf.Clamp01(0.45f + 0.6f * n.y)), new Vector3(k / (float)sides * radius[0] * 6.283f, run, 0f));
                }
                if (ring >= 0) for (int k = 0; k < sides; k++) { Tri(ring + k, first + k, ring + k + 1); Tri(ring + k + 1, first + k, first + k + 1); }
                ring = first;
            }
            if (!capped) return;
            foreach (int end in new[] { 0, path.Length - 1 })
            {
                // Broken wood is lighter inside, and splintered.
                Vector3 n = (end == 0 ? path[0] - path[1] : path[end] - path[end - 1]).normalized;
                int middle = Point(path[end] - n * (radius[end] * 0.35f), n, new Color(0.62f, 0.58f, 0.50f, 0.6f), new Vector3(0.1f, 0.1f, 0f)), from = end == 0 ? _points.Count - 1 - path.Length * (sides + 1) : ring;
                for (int k = 0; k < sides; k++) Tri(middle, from + k, from + k + 1);
            }
        }

        /// <summary>A fallen trunk 3.6 m long that has begun to rot: thinner to one end, bent, broken off at both.</summary>
        public static Mesh DeadLog(int seed, int parts, int sides)
        {
            var s = new GroundShapes(seed);
            var path = new Vector3[parts + 1];
            var radius = new float[parts + 1];
            float bow = s.R(-0.10f, 0.10f);
            for (int i = 0; i <= parts; i++)
            {
                float t = i / (float)parts;
                path[i] = new Vector3((t - 0.5f) * 3.6f, 0f, bow * Mathf.Sin(t * Mathf.PI) + s.R(-0.012f, 0.012f));
                radius[i] = Mathf.Lerp(LogRadius, LogRadius * 0.68f, t) * s.R(0.95f, 1.05f);
            }
            s.Tube(path, radius, sides, 1f, 0.07f, true);
            return s.Build("Dead log");
        }

        public const float LogRadius = 0.17f, StumpHeight = 0.42f;

        /// <summary>What is left of a tree that broke or was cut long ago: roots at the foot, an uneven top, light wood inside.</summary>
        public static Mesh Stump(int seed, int sides)
        {
            var s = new GroundShapes(seed);
            float[] height = { -0.25f, 0f, 0.07f, 0.20f, StumpHeight }, wide = { 0.34f, 0.30f, 0.225f, 0.185f, 0.175f };
            float turn = s.R(0f, 6f);
            int ring = -1;
            for (int i = 0; i < height.Length; i++)
            {
                int first = s._points.Count;
                for (int k = 0; k <= sides; k++)
                {
                    float a = k % sides * 6.2832f / sides, lobes = Mathf.Max(0f, Mathf.Sin(a * 4f + turn) * 0.6f + Mathf.Sin(a * 3f + turn * 2f) * 0.4f);
                    float r = wide[i] * (1f + lobes * (i < 2 ? 0.55f : i == 2 ? 0.28f : 0.06f)), y = height[i] + (i == 4 ? 0.055f * Mathf.Sin(a + turn) + 0.03f * Mathf.Sin(a * 5f + turn) : 0f), tone = 0.5f * (0.85f + 0.3f * lobes);
                    Vector3 o = Out(a);
                    s.Point(o * r + Vector3.up * y, (o + Vector3.up * (i < 3 ? 0.5f : 0f)).normalized, new Color(tone, tone, tone, Mathf.Clamp01(0.15f + y * 2.4f)), new Vector3(k / (float)sides * 1.1f, y, 0f));
                }
                if (ring >= 0) for (int k = 0; k < sides; k++) { s.Tri(ring + k, first + k, ring + k + 1); s.Tri(ring + k + 1, first + k, first + k + 1); }
                ring = first;
            }
            int middle = s.Point(Vector3.up * (StumpHeight - 0.05f), Vector3.up, new Color(0.60f, 0.54f, 0.44f, 0.7f));
            int rim = s._points.Count;
            for (int k = 0; k <= sides; k++) s.Point(s._points[ring + k], Vector3.up, new Color(0.72f, 0.64f, 0.52f, 0.9f), new Vector3(s._points[ring + k].x, s._points[ring + k].z, 0f));
            for (int k = 0; k < sides; k++) s.Tri(middle, rim + k, rim + k + 1);
            return s.Build("Stump");
        }

        public const float RootHeight = 0.050f;

        /// <summary>Roots that run out from the foot of a trunk and dive into the ground. No more than 5 cm high.</summary>
        public static Mesh Roots(int seed, int roots, int parts)
        {
            var s = new GroundShapes(seed);
            float start = s.R(0f, 6f);
            for (int i = 0; i < roots; i++)
            {
                float turn = start + (i + s.R(-0.3f, 0.3f)) * 6.283f / roots, length = s.R(0.7f, 1.7f), bend = s.R(-0.9f, 0.9f), thick = s.R(0.045f, 0.085f);
                s.Root(Out(turn) * 0.15f, turn, length, bend, thick, RootHeight, parts);
                if (parts > 2 && s.R(0f, 1f) < 0.6f) s.Root(Out(turn + bend * 0.12f) * (0.15f + length * 0.35f), turn + (bend > 0f ? -0.6f : 0.6f), length * 0.5f, -bend, thick * 0.5f, RootHeight * 0.5f, parts - 1);
            }
            return s.Build("Roots");
        }

        /// <summary>Thin roots that come out below the turf of a cut bank and hang down it, towards +z. No more than 3.5 cm high.</summary>
        public static Mesh BankRoots(int seed, int roots, int parts)
        {
            var s = new GroundShapes(seed);
            for (int i = 0; i < roots; i++)
            {
                float thick = s.R(0.010f, 0.030f), length = s.R(0.7f, 1.7f), bend = s.R(-0.7f, 0.7f), turn = s.R(-0.45f, 0.45f);
                var from = new Vector3((i + s.R(0.1f, 0.9f)) / roots * 1.3f - 0.65f, 0f, s.R(-0.75f, -0.45f));
                s.Root(from, turn, length, bend, thick, 0.014f + thick * 0.7f, parts);
                if (parts > 2) s.Root(from + Out(turn) * (length * 0.35f), turn + (bend > 0f ? -0.7f : 0.7f), length * 0.45f, -bend, thick * 0.55f, 0.012f, 2);
            }
            return s.Build("Bank roots");
        }

        private void Root(Vector3 from, float turn, float length, float bend, float half, float high, int parts)
        {
            Vector3 p = from;
            int row = -1;
            for (int i = 0; i <= parts; i++)
            {
                float t = i / (float)parts, w = half * Mathf.Lerp(1f, 0.25f, t), y = Mathf.Lerp(high, -0.012f, t * t) * (i == 0 || i == parts ? 1f : R(0.75f, 1f));
                Vector3 o = Out(turn), side = Vector3.Cross(Vector3.up, o);
                int first = _points.Count;
                float run = t * length;
                Color low = new Color(0.36f, 0.36f, 0.36f, 0.1f), top = new Color(0.52f, 0.52f, 0.52f, 0.75f);
                Point(p - side * w * 1.35f + Vector3.down * 0.03f, (-side + Vector3.up * 0.3f).normalized, low, new Vector3(0f, run, 0f));
                Point(p - side * w * 0.5f + Vector3.up * y, (Vector3.up - side * 0.6f).normalized, top, new Vector3(0.07f, run, 0f));
                Point(p + side * w * 0.5f + Vector3.up * y, (Vector3.up + side * 0.6f).normalized, top, new Vector3(0.13f, run, 0f));
                Point(p + side * w * 1.35f + Vector3.down * 0.03f, (side + Vector3.up * 0.3f).normalized, low, new Vector3(0.20f, run, 0f));
                if (row >= 0) for (int k = 0; k < 3; k++) { Tri(row + k, first + k, row + k + 1); Tri(row + k + 1, first + k, first + k + 1); }
                row = first;
                p += o * (length / parts);
                turn += bend / parts + R(-0.18f, 0.18f);
            }
        }

        public const float BranchHeight = 0.034f;

        /// <summary>A dead branch, 1 long, flat on the ground. Nothing on it is higher than 3.4 cm, so at twice the size it stays below 8.</summary>
        public static Mesh Branch(int seed, bool plain)
        {
            var s = new GroundShapes(seed);
            Color bark = C(0.105f, 0.082f, 0.062f, 0f);
            int parts = plain ? 2 : 5;
            var path = new Vector3[parts + 1];
            for (int i = 0; i <= parts; i++) path[i] = new Vector3(i / (float)parts - 0.5f, s.R(0.008f, 0.020f), s.R(-0.045f, 0.045f));
            s.Stick(path, 0.013f, 0.003f, plain ? 3 : 5, bark);
            int twigs = plain ? 4 : 9;
            for (int i = 0; i < twigs; i++)
            {
                float t = (i + s.R(0.2f, 1f)) / (twigs + 1f), way = i % 2 == 0 ? 1f : -1f, length = s.R(0.16f, 0.34f) * (1.15f - t);
                int at = Mathf.Min(parts - 1, (int)(t * parts));
                Vector3 from = Vector3.Lerp(path[at], path[at + 1], t * parts - at), tip = from + new Vector3(length * 0.75f, 0f, way * length);
                tip.y = s.R(0.004f, 0.028f);
                s.Stick(plain ? new[] { from, tip } : new[] { from, (from + tip) * 0.5f + new Vector3(0.012f, 0f, -way * 0.012f), tip }, 0.0055f, 0.0015f, 3, bark);
            }
            return s.Build("Branch");
        }

        /// <summary>A cushion of moss, 1 across, that ends below the ground.</summary>
        public static Mesh Moss(int seed, int rings, int sides)
        {
            var s = new GroundShapes(seed);
            float turn = s.R(0f, 6f);
            int middle = s.Point(Vector3.up * MossHeight, Vector3.up, new Color(0.56f, 0.56f, 0.56f, 1f)), before = -1;
            for (int i = 1; i <= rings; i++)
            {
                float t = i / (float)rings;
                int first = s._points.Count;
                for (int k = 0; k <= sides; k++)
                {
                    float a = k % sides * 6.2832f / sides, r = 0.5f * t * (1f + 0.20f * Mathf.Sin(a * 2f + turn) + 0.12f * Mathf.Sin(a * 5f + turn * 3f)), lump = i == rings || k == sides ? 0f : s.R(-0.28f, 0.22f);
                    float y = MossHeight * (1f - t * t * 1.5f + lump * (1f - t)), tone = k == sides ? 0.5f : s.R(0.42f, 0.58f);
                    Vector3 o = Out(a);
                    s.Point(new Vector3(o.x * r, y, o.z * r), (Vector3.up + o * (t * 0.8f)).normalized, new Color(tone, tone, tone, Mathf.Clamp01(1f - t * t * 0.4f)), new Vector3(o.x * r, o.z * r, 0f));
                    if (k == 0) continue;
                    int p = first + k;
                    if (i == 1) { s.Tri(middle, p - 1, p); continue; }
                    int q = before + k;
                    s.Tri(q - 1, p - 1, q);
                    s.Tri(q, p - 1, p);
                }
                before = first;
            }
            return s.Build("Moss");
        }

        public const float MossHeight = 0.085f;

        /// <summary>What falls from firs: needles, bark, old leaves and a cone or two, 1 m across.</summary>
        public static Mesh Litter(int seed, int needles, int flakes, int cones)
        {
            var s = new GroundShapes(seed);
            for (int i = 0; i < needles; i++) s.Needle(Out(s.R(0f, 6.283f)) * (Mathf.Sqrt(s.R(0f, 1f)) * 0.5f) + Vector3.up * s.R(0.003f, 0.012f), Vector3.right, s.R(0.03f, 0.07f), true);
            for (int i = 0; i < flakes; i++)
            {
                float tone = s.R(0.5f, 1.4f);
                Color c = s.R(0f, 1f) < 0.35f ? C(0.17f * tone, 0.115f * tone, 0.055f * tone, 0.5f) : C(0.085f * tone, 0.055f * tone, 0.036f * tone, 0.5f);
                s.Leaf(Out(s.R(0f, 6.283f)) * (Mathf.Sqrt(s.R(0f, 1f)) * 0.5f) + Vector3.up * s.R(0.004f, 0.012f), Quaternion.Euler(s.R(-14f, 4f), s.R(0f, 360f), 0f) * Vector3.forward, s.R(0.010f, 0.024f), s.R(0.4f, 0.9f), c, false);
            }
            for (int i = 0; i < cones; i++)
            {
                Vector3 at = Out(s.R(0f, 6.283f)) * s.R(0.1f, 0.45f) + Vector3.up * 0.014f, way = Out(s.R(0f, 6.283f));
                Color c = C(0.12f, 0.070f, 0.040f, 0.4f);
                s.Stick(new[] { at - way * 0.05f, at - way * 0.02f, at + way * 0.05f }, 0.012f, 0.004f, 5, c);
                s.Stick(new[] { at - way * 0.035f, at + way * 0.012f }, 0.016f, 0.012f, 6, Dim(c, 0.8f, 0.4f));
            }
            return s.Build("Litter");
        }

        /// <summary>A handful of loose stones, about 0.7 m across, each pressed into the ground. None is higher than 3 cm.</summary>
        public static Mesh Pebbles(int seed, int count, int sides, float largest)
        {
            var s = new GroundShapes(seed);
            for (int i = 0; i < count; i++)
            {
                float half = Mathf.Lerp(0.007f, largest, Mathf.Pow(s.R(0f, 1f), 3f)), turn = s.R(0f, 6.283f), high = Mathf.Min(0.030f, half * s.R(0.45f, 0.95f)), light = s.R(0.36f, 0.68f);
                Vector3 at = Out(s.R(0f, 6.283f)) * (Mathf.Sqrt(s.R(0f, 1f)) * 0.36f), tilt = Out(turn) * s.R(0f, 0.25f);
                var foot = new Vector3[sides];
                var crown = new Vector3[sides];
                for (int k = 0; k < sides; k++)
                {
                    Vector3 o = Out(turn + (k + s.R(-0.3f, 0.3f)) * 6.283f / sides) * (half * s.R(0.8f, 1.15f));
                    o.x *= 0.75f;
                    foot[k] = at + o + Vector3.down * 0.006f;
                    crown[k] = at + o * s.R(0.5f, 0.75f) + Vector3.up * Mathf.Min(0.030f, high * (1f + Vector3.Dot(tilt, o / half)));
                }
                void Side(Vector3 a, Vector3 b, Vector3 c, Vector3 out_)
                {
                    Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                    if (Vector3.Dot(n, out_) < 0f) n = -n;
                    float tone = light * s.R(0.92f, 1.08f);
                    int first = s._points.Count;
                    foreach (Vector3 p in new[] { a, b, c }) s.Point(p, n, new Color(tone, tone, tone, Mathf.Clamp01(p.y * 40f + 0.2f)), new Vector3(p.x, p.z + p.y, 0f));
                    s.Tri(first, first + 1, first + 2);
                }
                for (int k = 0; k < sides; k++)
                {
                    int m = (k + 1) % sides;
                    Vector3 out_ = foot[k] + foot[m] - at * 2f + Vector3.up * 0.01f;
                    Side(foot[k], foot[m], crown[m], out_);
                    Side(foot[k], crown[m], crown[k], out_);
                    if (k > 1) Side(crown[0], crown[k - 1], crown[k], Vector3.up);
                }
            }
            return s.Build("Pebbles");
        }

        /// <summary>A flat round, 1 across: how dark it is below a thing stands in the colour (a), 1 in the middle.</summary>
        public static Mesh Shadow()
        {
            var s = new GroundShapes(1);
            int middle = s.Point(Vector3.zero, Vector3.up, new Color(0f, 0f, 0f, 1f));
            for (int k = 0; k < 10; k++) s.Point(Out(k * 0.62832f) * 0.5f, Vector3.up, new Color(0f, 0f, 0f, 0f));
            for (int k = 0; k < 10; k++) s.Tri(middle, middle + 1 + k, middle + 1 + (k + 1) % 10);
            return s.Build("Contact shade");
        }
    }
}
