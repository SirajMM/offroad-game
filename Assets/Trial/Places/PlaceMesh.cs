using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.Trial
{
    /// <summary>
    /// Collects boards, sheets, bars and logs into one mesh for the shader Trial/Place, so that a whole loading place is drawn with one call. Every corner knows its colour, how open to the sky it
    /// is, which picture it wears (<see cref="PlacePictures"/>), how high above the ground it is and how worn.
    /// </summary>
    internal class PlaceMesh
    {
        private readonly List<Vector3> _at = new List<Vector3>(), _normals = new List<Vector3>();
        private readonly List<Vector4> _uv = new List<Vector4>(); // place on the picture, which one, a number of its own
        private readonly List<Color> _colour = new List<Color>(); // colour as it is painted (gamma), open to the sky
        private readonly List<Vector2> _more = new List<Vector2>(); // height above the ground, worn
        private readonly List<int> _triangles = new List<int>();
        private readonly System.Random _random;

        /// <summary>Put before everything that is added from now on.</summary>
        public Matrix4x4 Here = Matrix4x4.identity;
        public Color Tint = Color.white;
        public int Picture;
        public float Wear;
        /// <summary>How open to the sky a place is, for a point and its normal before <see cref="Here"/>.</summary>
        public Func<Vector3, Vector3, float> Open = (p, n) => 1f;

        public int Triangles => _triangles.Count / 3;
        public int Corners => _at.Count;

        public PlaceMesh(int seed) { _random = new System.Random(seed); }

        public float R(float a, float b) => a + (float)_random.NextDouble() * (b - a);

        /// <summary>The colour a little lighter or darker, warmer or colder: no two boards are the same.</summary>
        public Color Near(Color c, float by)
        {
            float light = 1f + R(-by, by), warm = R(-by, by) * 0.25f;
            return new Color(c.r * light * (1f + warm), c.g * light, c.b * light * (1f - warm));
        }

        private int Corner(Vector3 p, Vector3 n, float u, float v, float own, float worn = 0f, float shade = 1f)
        {
            Vector3 at = Here.MultiplyPoint3x4(p);
            _at.Add(at);
            _normals.Add(Here.MultiplyVector(n).normalized);
            _uv.Add(new Vector4(u, v, Picture, own));
            _colour.Add(new Color(Tint.r, Tint.g, Tint.b, Mathf.Clamp01(Open(p, n) * shade)));
            _more.Add(new Vector2(at.y, Mathf.Clamp01(Wear + worn)));
            return _at.Count - 1;
        }

        /// <summary>Turned so that it faces the way its corners do.</summary>
        private void Triangle(int a, int b, int c)
        {
            bool turned = Vector3.Dot(Vector3.Cross(_at[b] - _at[a], _at[c] - _at[a]), _normals[a] + _normals[b] + _normals[c]) < 0f;
            _triangles.Add(a);
            _triangles.Add(turned ? c : b);
            _triangles.Add(turned ? b : c);
        }

        private void Quad(int a, int b, int c, int d) { Triangle(a, b, c); Triangle(a, c, d); }

        /// <summary>Four corners in a row round, with the picture laid on from u0, v0 (first corner) to u1, v1 (third).</summary>
        public void Flat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, float u0, float v0, float u1, float v1, float wornAB = 0f, float wornCD = 0f, float shadeAB = 1f, float shadeCD = 1f)
        {
            float own = R(0f, 1f);
            Quad(Corner(a, facing, u0, v0, own, wornAB, shadeAB), Corner(b, facing, u1, v0, own, wornAB, shadeAB), Corner(c, facing, u1, v1, own, wornCD, shadeCD), Corner(d, facing, u0, v1, own, wornCD, shadeCD));
        }

        /// <summary>A standing board: a and b are its foot, and the picture runs from there up.</summary>
        public void Upright(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, float u, float v0, float v1)
        {
            float own = R(0f, 1f);
            Quad(Corner(a, facing, u, v0, own), Corner(b, facing, u, v1, own), Corner(c, facing, u + (c.y - b.y) * 0.5f, v1, own), Corner(d, facing, u + (d.y - a.y) * 0.5f, v0, own));
        }

        /// <summary>A piece of sawn wood or a bar with four edges. The picture runs along it; each takes another board of it, from another place.</summary>
        /// <param name="along">Which way it is long.</param>
        /// <param name="facing">Which way its wide side looks.</param>
        /// <param name="edge">Its long edges are broken by so much, m; 0: sharp.</param>
        /// <param name="back">False where nobody sees its other wide side.</param>
        public void Plank(Vector3 middle, Vector3 along, Vector3 facing, float length, float width, float thick, float edge = 0f, bool back = true, bool ends = true)
        {
            along.Normalize();
            Vector3 across = Vector3.Cross(facing, along).normalized, up = Vector3.Cross(along, across).normalized;
            if (Vector3.Dot(up, facing) < 0f) up = -up;
            Vector3 l = along * (length * 0.5f);
            float hw = width * 0.5f, ht = thick * 0.5f, own = R(0f, 1f), u = R(0f, 1f), row = Mathf.Floor(R(0f, 3.99f)), u1 = u + length * 0.5f;
            edge = Mathf.Min(edge, Mathf.Min(hw, ht) * 0.8f);
            float V(float t) => (row + 0.03f + 0.94f * t) * 0.25f;
            void Side(Vector3 n, Vector3 a, Vector3 b, float v0, float v1, float worn)
                => Quad(Corner(middle + a - l, n, u, V(v0), own, worn), Corner(middle + a + l, n, u1, V(v0), own, worn), Corner(middle + b + l, n, u1, V(v1), own, worn), Corner(middle + b - l, n, u, V(v1), own, worn));
            foreach (float s in new[] { 1f, -1f })
            {
                if (s > 0f || back) Side(up * s, across * -(hw - edge) + up * (s * ht), across * (hw - edge) + up * (s * ht), 0f, 1f, 0f);
                Side(across * s, up * -(ht - edge) + across * (s * hw), up * (ht - edge) + across * (s * hw), 0.1f, Mathf.Clamp(0.1f + thick / 0.2f, 0.2f, 0.9f), 0f);
                if (edge > 0f)
                    foreach (float t in new[] { 1f, -1f })
                        if (t > 0f || back) Side((across * s + up * t).normalized, across * (s * (hw - edge)) + up * (t * ht), across * (s * hw) + up * (t * (ht - edge)), 0.45f, 0.5f, 0.5f);
                if (!ends) continue;
                Vector3 e = l * s;
                Quad(Corner(middle + e - across * hw - up * ht, along * s, u, V(0.4f), own, 0.25f, 0.8f), Corner(middle + e + across * hw - up * ht, along * s, u + width * 0.1f, V(0.4f), own, 0.25f, 0.8f),
                    Corner(middle + e + across * hw + up * ht, along * s, u + width * 0.1f, V(0.6f), own, 0.25f, 0.8f), Corner(middle + e - across * hw + up * ht, along * s, u, V(0.6f), own, 0.25f, 0.8f));
            }
        }

        /// <summary>A round bar through points. A picture's metre is a metre along it.</summary>
        public void Tube(float radius, int sides, params Vector3[] path)
        {
            int start = _at.Count;
            float own = R(0f, 1f), run = R(0f, 1f);
            Vector3 u = Vector3.zero;
            for (int i = 0; i < path.Length; i++)
            {
                if (i > 0) run += Vector3.Distance(path[i], path[i - 1]);
                Vector3 along = ((i > 0 ? (path[i] - path[i - 1]).normalized : Vector3.zero) + (i < path.Length - 1 ? (path[i + 1] - path[i]).normalized : Vector3.zero)).normalized;
                // Carried on from ring to ring, or the bar would be wrung at a bend.
                u = i == 0 ? Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized : (u - along * Vector3.Dot(u, along)).normalized;
                Vector3 v = Vector3.Cross(along, u);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Vector3 n = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Corner(path[i] + n * radius, n, run * 0.5f, s * radius * 3f / sides, own);
                }
            }
            for (int i = 0; i < path.Length - 1; i++)
                for (int s = 0; s < sides; s++) { int a = start + i * (sides + 1) + s, b = a + sides + 1; Quad(a, a + 1, b + 1, b); }
        }

        /// <summary>Turned round an axis from (radius, height along it) points; bends over 35 degrees stay sharp.</summary>
        /// <param name="dent">What to add to the radius, m, for an angle (radians) and a height.</param>
        /// <param name="worn">How worn it is at each of the points.</param>
        public void Lathe(Vector3 foot, Vector3 axis, Vector2[] outline, int sides, Func<float, float, float> dent = null, float[] worn = null)
        {
            axis.Normalize();
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, w = Vector3.Cross(axis, u);
            float own = R(0f, 1f);
            var normals = new Vector2[outline.Length - 1];
            for (int i = 0; i < normals.Length; i++) { Vector2 d = outline[i + 1] - outline[i]; normals[i] = new Vector2(d.y, -d.x).normalized; }
            for (int i = 0; i < normals.Length; i++)
            {
                Vector2 first = i > 0 && Vector2.Angle(normals[i], normals[i - 1]) < 35f ? (normals[i] + normals[i - 1]).normalized : normals[i], last = i < normals.Length - 1 && Vector2.Angle(normals[i], normals[i + 1]) < 35f ? (normals[i] + normals[i + 1]).normalized : normals[i];
                int start = _at.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s % sides * Mathf.PI * 2f / sides, c = Mathf.Cos(a), t = Mathf.Sin(a);
                    Vector3 way = u * c + w * t;
                    for (int k = 0; k < 2; k++)
                    {
                        Vector2 o = outline[i + k], n = k == 0 ? first : last;
                        float r = o.x + (dent != null && o.x > 0.01f ? dent(a, o.y) : 0f);
                        Corner(foot + axis * o.y + way * r, way * n.x + axis * n.y, s / (float)sides, o.y * 0.5f + o.x * 0.7f, own, worn == null ? 0f : worn[i + k]);
                    }
                }
                for (int s = 0; s < sides; s++)
                {
                    int a = start + s * 2;
                    if (outline[i].x > 1e-4f) Triangle(a, a + 1, a + 2);
                    if (outline[i + 1].x > 1e-4f) Triangle(a + 1, a + 3, a + 2);
                }
            }
        }

        /// <summary>A felled trunk: neither quite round nor quite straight, thicker at one end, both ends sawn a little askew.</summary>
        /// <param name="open">How open it is on the side that an angle looks to, 0: to the right of the way it lies, 90 up; radians.</param>
        public void Trunk(Vector3 from, Vector3 to, float thick, float thin, int sides, int rings, Color bark, Color wood, Func<float, float> open)
        {
            Vector3 along = (to - from).normalized, right = Vector3.Cross(Vector3.up, along).normalized, up = Vector3.Cross(along, right);
            float length = Vector3.Distance(from, to), own = R(0f, 1f), o = R(0f, 90f), sway = R(-0.02f, 0.02f), skewA = R(-0.10f, 0.10f), skewB = R(-0.10f, 0.10f), turn = R(0f, 6.28f), slide = R(0f, 5f);
            Func<Vector3, Vector3, float> before = Open;
            int start = _at.Count;
            (Tint, Picture) = (Near(bark, 0.14f), PlacePictures.Bark);
            var rim = new Vector3[2, sides + 1];
            var opens = new float[sides + 1];
            for (int i = 0; i <= rings; i++)
            {
                float t = i / (float)rings, r = Mathf.Lerp(thick, thin, t);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s % sides * Mathf.PI * 2f / sides, c = Mathf.Cos(a), q = Mathf.Sin(a);
                    float bump = 1f + 0.045f * Core.Land.Noise(o + c * 1.3f, q * 1.3f + t * length * 0.7f) + 0.02f * Core.Land.Noise(o + c * 4f, q * 4f + t * length * 1.9f);
                    Vector3 n = right * c + up * q, p = from + along * (t * length) + right * (sway * Mathf.Sin(t * 3.1f)) + n * (r * bump);
                    if (i == 0) p += along * (skewA * c * r);
                    if (i == rings) p += along * (skewB * c * r);
                    opens[s] = open(a);
                    float how = opens[s];
                    Open = (_, __) => how;
                    Corner(p, n, s * 2f / sides + own, t * length * 0.9f + slide, own, i == 0 || i == rings ? 0.35f : 0f);
                    if (i == 0) rim[0, s] = p;
                    if (i == rings) rim[1, s] = p;
                }
            }
            for (int i = 0; i < rings; i++)
                for (int s = 0; s < sides; s++) { int a = start + i * (sides + 1) + s, b = a + sides + 1; Quad(a, a + 1, b + 1, b); }
            Picture = PlacePictures.CutEnd;
            Open = (_, __) => 0.92f;
            for (int end = 0; end < 2; end++)
            {
                Tint = Near(wood, 0.16f);
                Vector3 n = end == 0 ? -along : along, middle = Vector3.zero;
                for (int s = 0; s < sides; s++) middle += rim[end, s] / sides;
                float mine = R(0f, 1f);
                int centre = Corner(middle, n, 0.5f, 0.5f, mine), first = _at.Count;
                for (int s = 0; s <= sides; s++) { float a = s * Mathf.PI * 2f / sides + turn + end * 2f; Corner(rim[end, s], n, 0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a), mine, 0f, 0.85f); }
                for (int s = 0; s < sides; s++) Triangle(centre, first + s, first + s + 1);
            }
            Open = before;
        }

        /// <summary>Only the sawn end of a log, on a rim that is there already, in order round it.</summary>
        public void SawnEnd(System.Collections.Generic.IReadOnlyList<Vector3> rim, Vector3 facing, Color wood)
        {
            const float high = 1f; // it lies on a truck: nothing splashes up to it from the ground
            (Picture, Tint) = (PlacePictures.CutEnd, Near(wood, 0.16f));
            float own = R(0f, 1f), turn = R(0f, 6.28f);
            Vector3 middle = Vector3.zero;
            foreach (Vector3 p in rim) middle += p / rim.Count;
            int centre = Corner(middle, facing, 0.5f, 0.5f, own, 0f, 0.92f), first = _at.Count;
            for (int s = 0; s <= rim.Count; s++)
            {
                float a = s * Mathf.PI * 2f / rim.Count + turn;
                Corner(rim[s % rim.Count], facing, 0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a), own, 0f, 0.78f);
            }
            for (int s = 0; s < rim.Count; s++) Triangle(centre, first + s, first + s + 1);
            for (int i = centre; i < _more.Count; i++) _more[i] = new Vector2(high, _more[i].y);
        }

        /// <summary>A rough stone that fills a box: its corners are knocked off, none like the other.</summary>
        public void Stone(Vector3 middle, Vector3 size, float rough)
        {
            Picture = PlacePictures.Stone;
            float own = R(0f, 1f);
            var p = new Vector3[2, 2, 2];
            for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) for (int z = 0; z < 2; z++)
                p[x, y, z] = new Vector3((x - 0.5f) * size.x * R(1f - rough, 1f), (y - 0.5f) * size.y * R(1f - rough, 1f), (z - 0.5f) * size.z * R(1f - rough * 0.5f, 1f));
            for (int axis = 0; axis < 3; axis++)
                for (int side = 0; side < 2; side++)
                {
                    Vector3 P(int a, int b) => axis == 0 ? p[side, a, b] : axis == 1 ? p[b, side, a] : p[a, b, side];
                    var n = Vector3.zero;
                    n[axis] = side * 2 - 1;
                    float s = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                    // Normals half way to those of a ball: the light runs over the edges as over worn ones.
                    int C(Vector3 q, float u, float v) => Corner(middle + q, (n + new Vector3(q.x / size.x, q.y / size.y, q.z / size.z) * 0.9f).normalized, u * s, v * s, own, 0.4f);
                    Quad(C(P(0, 0), 0f, 0f), C(P(1, 0), 1f, 0f), C(P(1, 1), 1f, 1f), C(P(0, 1), 0f, 1f));
                }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = _at.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(_at);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colour.ConvertAll(c => (Color32)c));
            mesh.SetUVs(0, _uv);
            mesh.SetUVs(1, _more);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
