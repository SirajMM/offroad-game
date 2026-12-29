using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Small things on the ground, made by code: real shapes without see-through pictures, because pixels are what a phone pays for.
    /// Colours are kept as square roots, so that dark ones stay exact. The second set of texture coordinates holds the way from the middle of a
    /// blade to its edge; the shader widens thin blades far away with it, so that they do not flicker.
    /// </summary>
    public partial class GroundShapes
    {
        private readonly List<Vector3> _points = new List<Vector3>(), _normals = new List<Vector3>(), _sides = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private readonly System.Random _random;

        private GroundShapes(int seed) { _random = new System.Random(seed); }

        private float R(float a, float b) => a + (float)_random.NextDouble() * (b - a);
        private static Color C(float r, float g, float b, float high) => new Color(Mathf.Sqrt(r), Mathf.Sqrt(g), Mathf.Sqrt(b), high);
        private static Color Dim(Color c, float by, float high) { by = Mathf.Sqrt(by); return new Color(c.r * by, c.g * by, c.b * by, high); }

        private int Point(Vector3 p, Vector3 normal, Color color, Vector3 side = default)
        {
            _points.Add(p);
            _normals.Add(normal);
            _colors.Add(color);
            _sides.Add(side);
            return _points.Count - 1;
        }

        private void Tri(int a, int b, int c) { _triangles.Add(a); _triangles.Add(b); _triangles.Add(c); }

        private Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _sides);
            mesh.SetTriangles(_triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>A bent blade that ends in a point.</summary>
        private void Blade(Vector3 root, float turn, float length, float lean, float bend, float half, int parts, Color low, Color high, float top)
        {
            Vector3 out_ = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, out_) * half;
            Vector3 p = root;
            float angle = lean;
            int left = -1, right = -1;
            for (int i = 0; i <= parts; i++)
            {
                float t = i / (float)parts;
                Vector3 up = Vector3.up * Mathf.Cos(angle) + out_ * Mathf.Sin(angle);
                Vector3 normal = (Vector3.Cross(side, up).normalized * 0.45f + Vector3.up * 0.9f).normalized;
                Color c = Color.Lerp(low, high, t);
                c.a = Mathf.Clamp01(p.y / top);
                if (i == parts) { int tip = Point(p, normal, c); Tri(left, tip, right); break; }
                Vector3 wide = side * (1f - 0.35f * t);
                int l = Point(p, normal, c, -wide), r = Point(p, normal, c, wide);
                if (left >= 0) { Tri(left, l, right); Tri(right, l, r); }
                left = l;
                right = r;
                p += up * (length / parts);
                angle += bend / parts;
            }
        }

        public static Mesh Grass(int seed, int blades, int parts, float half, float height)
        {
            var s = new GroundShapes(seed);
            for (int i = 0; i < blades; i++)
            {
                float turn = s.R(0f, 360f), away = s.R(0f, 1f) * s.R(0.05f, 0.21f);
                Vector3 root = Quaternion.Euler(0f, turn + s.R(-60f, 60f), 0f) * Vector3.forward * away + Vector3.down * 0.02f;
                bool dry = s.R(0f, 1f) < 0.16f;
                float tone = s.R(0.75f, 1.25f);
                Color high = dry ? C(0.185f * tone, 0.160f * tone, 0.098f * tone, 1f) : C(0.074f * tone, 0.112f * tone, 0.036f * tone, 1f);
                float length = height * s.R(0.45f, 1.1f);
                s.Blade(root, turn, length, s.R(0.05f, 0.45f), s.R(0.3f, 1.5f), half * s.R(0.8f, 1.3f), parts, Dim(high, 0.22f, 0f), high, height);
            }
            return s.Build("Grass");
        }

        /// <summary>A feather of leaves along a stem that bends down: a fern's frond, or a bough of a young fir.</summary>
        private void Frond(Vector3 root, float turn, float length, float lean, float bend, float wide, int pairs, Color low, Color high, float top, float sweep)
        {
            Vector3 out_ = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, side = Vector3.Cross(Vector3.up, out_);
            Vector3 p = root;
            float angle = lean, step = length / pairs;
            for (int i = 0; i < pairs; i++)
            {
                float t = (i + 0.5f) / pairs;
                Vector3 up = Vector3.up * Mathf.Cos(angle) + out_ * Mathf.Sin(angle), normal = Vector3.Cross(up, side).normalized;
                if (normal.y < 0f) normal = -normal;
                normal = (normal + Vector3.up * 0.6f).normalized;
                Vector3 next = p + up * step;
                // Widest a third of the way out, with a bare stalk at the root.
                float reach = wide * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(t * 0.93f + 0.07f), 0.62f) * Mathf.PI) * R(0.85f, 1.12f);
                Color c = Color.Lerp(low, high, t);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 tip = p + side * (s * reach) + up * (step * sweep) + Vector3.down * (reach * 0.22f);
                    int a = Point(p, normal, Shade(c, 0.6f, p.y / top)), b = Point(next, normal, Shade(c, 0.75f, next.y / top)), d = Point(tip, (normal + side * (s * 0.35f)).normalized, Shade(c, R(0.95f, 1.3f), tip.y / top));
                    Tri(a, d, b);
                }
                p = next;
                angle += bend / pairs;
            }
        }

        private static Color Shade(Color c, float by, float high) => Dim(c, by, Mathf.Clamp01(high));

        public static Mesh Fern(int seed, int fronds, int pairs)
        {
            var s = new GroundShapes(seed);
            float start = s.R(0f, 360f);
            for (int i = 0; i < fronds; i++)
            {
                float tone = s.R(0.8f, 1.25f), length = s.R(0.36f, 0.58f);
                Color high = s.R(0f, 1f) < 0.12f ? C(0.105f * tone, 0.135f * tone, 0.036f * tone, 1f) : C(0.085f * tone, 0.15f * tone, 0.03f * tone, 1f);
                s.Frond(Vector3.zero, start + i * 360f / fronds + s.R(-18f, 18f), length, s.R(0.25f, 0.6f), s.R(1.1f, 1.7f), length * 0.27f, pairs, Dim(high, 0.35f, 0f), high, 0.4f, 1.6f);
            }
            return s.Build("Fern");
        }

        /// <summary>A plant of short stems with small leaves, as bilberries grow.</summary>
        public static Mesh Low(int seed, int stems, int leaves)
        {
            var s = new GroundShapes(seed);
            for (int i = 0; i < stems; i++)
            {
                float turn = s.R(0f, 360f), lean = s.R(0.1f, 0.9f), length = s.R(0.10f, 0.24f);
                Vector3 out_ = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, up = Vector3.up * Mathf.Cos(lean) + out_ * Mathf.Sin(lean);
                Color stem = C(0.10f, 0.06f, 0.035f, 0f);
                s.Blade(Vector3.zero, turn, length, lean, 0.1f, 0.0025f, 1, stem, stem, 0.25f);
                for (int l = 0; l < leaves; l++)
                {
                    float t = (l + 0.6f) / leaves, size = s.R(0.016f, 0.030f), tone = s.R(0.7f, 1.35f);
                    Vector3 at = up * (length * t), away = Quaternion.Euler(s.R(-35f, 20f), s.R(0f, 360f), 0f) * Vector3.forward, flat = Vector3.Cross(Vector3.up, away).normalized;
                    Color c = s.R(0f, 1f) < 0.1f ? C(0.150f * tone, 0.085f * tone, 0.032f * tone, 1f) : C(0.075f * tone, 0.135f * tone, 0.035f * tone, 1f);
                    c = Dim(c, 0.35f + 0.65f * t, t);
                    Vector3 n = (Vector3.Cross(away, flat).normalized * Mathf.Sign(Vector3.Cross(away, flat).y) + Vector3.up * 0.4f).normalized;
                    int a = s.Point(at, n, c), b = s.Point(at + away * size + flat * (size * 0.42f), n, c), d = s.Point(at + away * size - flat * (size * 0.42f), n, c), e = s.Point(at + away * (size * 2f), n, c);
                    s.Tri(a, b, d);
                    s.Tri(b, e, d);
                }
            }
            return s.Build("Low plant");
        }

        /// <summary>A fir of knee height: whorls of feathered boughs round a thin stem.</summary>
        public static Mesh YoungFir(int seed, int whorls, int boughs, int pairs)
        {
            var s = new GroundShapes(seed);
            Color wood = C(0.09f, 0.06f, 0.04f, 0f);
            s.Stick(new[] { Vector3.down * 0.05f, Vector3.up * 0.5f, Vector3.up }, 0.014f, 0.003f, 4, wood, false);
            for (int w = 0; w < whorls; w++)
            {
                float t = w / (whorls - 1f), y = Mathf.Lerp(0.10f, 0.93f, t), reach = Mathf.Lerp(0.42f, 0.09f, Mathf.Pow(t, 0.8f)), start = s.R(0f, 360f);
                for (int b = 0; b < boughs; b++)
                {
                    float tone = s.R(0.8f, 1.2f);
                    Color high = C(0.10f * tone, 0.145f * tone, 0.05f * tone, 1f);
                    float length = reach * s.R(0.8f, 1.15f);
                    s.Frond(new Vector3(0f, y + s.R(-0.03f, 0.03f), 0f), start + b * 360f / boughs + s.R(-12f, 12f), length, Mathf.Lerp(1.45f, 0.6f, t), Mathf.Lerp(0.5f, -0.1f, t), length * 0.30f, pairs, Dim(high, 0.4f, 0.5f), high, 0.6f, 2.2f);
                }
            }
            return s.Build("Young fir");
        }

        /// <summary>A stick with a few sides through some points.</summary>
        private void Stick(Vector3[] path, float thick, float thin, int sides, Color color, bool widens = true)
        {
            int ring = -1;
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.8f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(along, u);
                float r = Mathf.Lerp(thick, thin, i / (path.Length - 1f));
                int first = _points.Count;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    Vector3 n = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Point(path[i], n, Shade(color, 0.7f + 0.5f * Mathf.Clamp01(n.y), color.a), widens ? n * r : Vector3.zero);
                }
                if (ring >= 0) for (int k = 0; k < sides; k++) { int m = (k + 1) % sides; Tri(ring + k, first + k, ring + m); Tri(ring + m, first + k, first + m); }
                ring = first;
            }
        }

        public static Mesh Twig(int seed, int sides, bool needles)
        {
            var s = new GroundShapes(seed);
            Color bark = C(0.135f, 0.10f, 0.07f, 0f);
            var path = new Vector3[4];
            for (int i = 0; i < 4; i++) path[i] = new Vector3((i / 3f - 0.5f), s.R(0.004f, 0.022f), i == 0 ? 0f : s.R(-0.05f, 0.05f));
            s.Stick(path, 0.011f, 0.004f, sides, bark);
            foreach (int from in new[] { 1, 2 })
            {
                float way = from == 1 ? 1f : -1f;
                Vector3 tip = path[from] + new Vector3(s.R(0.16f, 0.30f), s.R(0.01f, 0.06f), way * s.R(0.12f, 0.24f));
                s.Stick(new[] { path[from], (path[from] + tip) * 0.5f + Vector3.up * 0.012f, tip }, 0.006f, 0.002f, 3, bark);
                if (!needles) continue;
                for (int i = 0; i < 16; i++) s.Needle(Vector3.Lerp(path[from], tip, s.R(0.1f, 1f)) + Vector3.up * 0.008f, (tip - path[from]).normalized, 0.05f, false);
            }
            if (needles) for (int i = 0; i < 26; i++) s.Needle(Vector3.Lerp(path[1], path[3], s.R(0f, 1f)) + Vector3.up * 0.01f, Vector3.right, 0.055f, false);
            return s.Build(needles ? "Fir twig" : "Twig");
        }

        private void Needle(Vector3 at, Vector3 along, float length, bool fallen)
        {
            Vector3 way = fallen ? Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward : (along + Vector3.Cross(along, Vector3.up) * (R(0f, 1f) < 0.5f ? 1f : -1f) * R(0.6f, 1.2f) + Vector3.up * R(-0.1f, 0.35f)).normalized;
            float tone = R(0.6f, 1.4f);
            Color c = fallen || R(0f, 1f) < 0.3f ? C(0.23f * tone, 0.115f * tone, 0.045f * tone, 0f) : C(0.085f * tone, 0.12f * tone, 0.035f * tone, 0f);
            Vector3 side = Vector3.Cross(way, Vector3.up).normalized * 0.0016f;
            int a = Point(at, Vector3.up, c, side), b = Point(at, Vector3.up, c, -side), d = Point(at + way * length, Vector3.up, c);
            Tri(a, d, b);
        }

        /// <summary>Fallen needles, most in the middle.</summary>
        public static Mesh Needles(int seed, int count)
        {
            var s = new GroundShapes(seed);
            for (int i = 0; i < count; i++)
            {
                float r = s.R(0f, 1f) * 0.34f, a = s.R(0f, 6.283f);
                s.Needle(new Vector3(Mathf.Cos(a) * r, s.R(0.004f, 0.014f), Mathf.Sin(a) * r), Vector3.right, s.R(0.03f, 0.06f), true);
            }
            return s.Build("Fallen needles");
        }

        /// <summary>
        /// A stone, about 1 across, whose sides are planes, as a block breaks out of rock. Lies deep in the ground: its middle is at height 0.
        /// </summary>
        /// <param name="rough">0 for clean planes, up to 1 for a crumbly clod.</param>
        public static Mesh Stone(int seed, int splits, float flat, float rough)
        {
            var s = new GroundShapes(seed);
            RockShapes.Sphere(splits, out List<Vector3> points, out List<int> triangles);
            var cuts = new Vector4[11];
            for (int i = 0; i < cuts.Length; i++)
            {
                Vector3 d = new Vector3(s.R(-1f, 1f), s.R(-0.6f, 1f), s.R(-1f, 1f)).normalized;
                cuts[i] = new Vector4(d.x, d.y, d.z, s.R(0.34f, 0.46f));
            }
            for (int i = 0; i < points.Count; i++)
            {
                float r = 0.5f;
                foreach (Vector4 cut in cuts) { float facing = Vector3.Dot(points[i], cut); if (facing > 0.05f) r = Mathf.Min(r, cut.w / facing); }
                r *= 1f + rough * s.R(-0.22f, 0.22f);
                points[i] = Vector3.Scale(points[i] * r, new Vector3(1f, flat, 0.8f));
            }
            // Every side has its own corners, so that edges stay edges.
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]], n = Vector3.Cross(b - a, c - a).normalized;
                if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < -0.12f) continue; // never seen
                float tone = s.R(0.92f, 1.08f);
                int first = s._points.Count;
                foreach (Vector3 p in new[] { a, b, c }) s.Point(p, Vector3.Slerp(n, p.normalized, 0.12f + 0.5f * rough), new Color(tone * 0.5f, tone * 0.5f, tone * 0.5f, Mathf.Clamp01(p.y * 3.2f + 0.15f)));
                s.Tri(first, first + 1, first + 2);
            }
            return s.Build("Stone");
        }
    }
}
