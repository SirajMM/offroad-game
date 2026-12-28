using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad
{
    /// <summary>Collects shapes into one mesh. Every shape is placed with <see cref="At"/>.</summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>Applied to everything added from now on.</summary>
        public Matrix4x4 At = Matrix4x4.identity;

        public MeshBuilder Place(Vector3 position, Quaternion rotation) { At = Matrix4x4.TRS(position, rotation, Vector3.one); return this; }
        public MeshBuilder Place(float x, float y, float z) => Place(new Vector3(x, y, z), Quaternion.identity);
        public MeshBuilder Place(float x, float y, float z, float ax, float ay, float az) => Place(new Vector3(x, y, z), Quaternion.Euler(ax, ay, az));

        public int Vertex(Vector3 position, Vector3 normal, Vector2 uv = default)
        {
            _vertices.Add(At.MultiplyPoint3x4(position));
            _normals.Add(At.MultiplyVector(normal).normalized);
            _uvs.Add(uv);
            return _vertices.Count - 1;
        }

        /// <summary>Adds a triangle, turned so that it faces the way its corner normals point.</summary>
        public void Triangle(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]);
            bool turned = Vector3.Dot(face, _normals[a] + _normals[b] + _normals[c]) < 0f;
            _triangles.Add(a);
            _triangles.Add(turned ? c : b);
            _triangles.Add(turned ? b : c);
        }

        public void Quad(int a, int b, int c, int d) { Triangle(a, b, c); Triangle(a, c, d); }

        /// <summary>A box with softly rounded edges, centred on the current place.</summary>
        public MeshBuilder Box(float sx, float sy, float sz, float bevel = 0.015f)
        {
            var half = new Vector3(sx, sy, sz) * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.9f);
            // Four corners per face, pulled in by the bevel; shared normals make the edges look round.
            var index = new int[3, 2, 2, 2];
            for (int axis = 0; axis < 3; axis++)
            for (int side = 0; side < 2; side++)
            for (int u = 0; u < 2; u++)
            for (int v = 0; v < 2; v++)
            {
                int au = (axis + 1) % 3, av = (axis + 2) % 3;
                Vector3 p = Vector3.zero, n = Vector3.zero;
                n[axis] = side * 2 - 1;
                p[axis] = half[axis] * (side * 2 - 1);
                p[au] = (half[au] - bevel) * (u * 2 - 1);
                p[av] = (half[av] - bevel) * (v * 2 - 1);
                index[axis, side, u, v] = Vertex(p, n, new Vector2(p[au], p[av]));
            }
            for (int axis = 0; axis < 3; axis++)
            for (int side = 0; side < 2; side++)
            {
                Quad(index[axis, side, 0, 0], index[axis, side, 1, 0], index[axis, side, 1, 1], index[axis, side, 0, 1]);
                // Edge between this face and the next axis' face.
                int next = (axis + 1) % 3;
                for (int s = 0; s < 2; s++)
                    Quad(index[axis, side, s, 0], index[axis, side, s, 1], index[next, s, 1, side], index[next, s, 0, side]);
            }
            for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
            for (int z = 0; z < 2; z++) Triangle(index[0, x, y, z], index[1, y, z, x], index[2, z, x, y]);
            return this;
        }

        /// <summary>
        /// A solid from a convex side outline of (z, y) points, as wide as <paramref name="low"/> at the bottom
        /// and <paramref name="high"/> at the top.
        /// </summary>
        public MeshBuilder Side(Vector2[] outline, float low, float high, float bevel = 0.03f)
        {
            int n = outline.Length;
            float bottom = float.MaxValue, top = float.MinValue;
            Vector2 middle = Vector2.zero;
            foreach (Vector2 p in outline) { bottom = Mathf.Min(bottom, p.y); top = Mathf.Max(top, p.y); middle += p / n; }
            float Half(float y) => Mathf.Lerp(low, high, Mathf.InverseLerp(bottom, top, y)) * 0.5f;
            float lean = Mathf.Atan2((low - high) * 0.5f, top - bottom);

            foreach (float side in new[] { -1f, 1f })
            {
                var flat = new Vector3(side * Mathf.Cos(lean), Mathf.Sin(lean), 0f);
                var cap = new int[n];
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = Vector2.MoveTowards(outline[i], middle, bevel * 1.4f);
                    cap[i] = Vertex(new Vector3(side * Half(p.y), p.y, p.x), flat, p);
                }
                for (int i = 1; i < n - 1; i++) Triangle(cap[0], cap[i], cap[i + 1]);
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 edge = EdgeNormal(outline[i], outline[j], middle);
                    int a = Vertex(new Vector3(side * (Half(outline[i].y) - bevel), outline[i].y, outline[i].x), edge, outline[i]);
                    int b = Vertex(new Vector3(side * (Half(outline[j].y) - bevel), outline[j].y, outline[j].x), edge, outline[j]);
                    Quad(cap[i], cap[j], b, a);
                }
            }
            for (int i = 0; i < n; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % n];
                Vector3 edge = EdgeNormal(p, q, middle);
                float hp = Half(p.y) - bevel, hq = Half(q.y) - bevel;
                Quad(Vertex(new Vector3(-hp, p.y, p.x), edge, new Vector2(-hp, 0f)), Vertex(new Vector3(hp, p.y, p.x), edge, new Vector2(hp, 0f)),
                     Vertex(new Vector3(hq, q.y, q.x), edge, new Vector2(hq, 1f)), Vertex(new Vector3(-hq, q.y, q.x), edge, new Vector2(-hq, 1f)));
            }
            return this;
        }

        private static Vector3 EdgeNormal(Vector2 a, Vector2 b, Vector2 middle)
        {
            var normal = new Vector2(b.y - a.y, a.x - b.x).normalized;
            if (Vector2.Dot(normal, (a + b) * 0.5f - middle) < 0f) normal = -normal;
            return new Vector3(0f, normal.y, normal.x);
        }

        /// <summary>
        /// Turns an outline of (radius, x) points round the x axis. Corners sharper than 40 degrees stay crisp.
        /// </summary>
        public MeshBuilder Lathe(Vector2[] outline, int segments, float uvScale = 1f)
        {
            int n = outline.Length;
            var normals = new Vector2[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 d = outline[i + 1] - outline[i];
                normals[i] = new Vector2(d.y, -d.x).normalized; // left of the direction of travel
            }
            for (int i = 0; i < n - 1; i++)
            {
                if ((outline[i + 1] - outline[i]).sqrMagnitude < 1e-8f) continue;
                Vector2 first = i > 0 && Vector2.Angle(normals[i], normals[i - 1]) < 40f ? (normals[i] + normals[i - 1]).normalized : normals[i];
                Vector2 last = i < n - 2 && Vector2.Angle(normals[i], normals[i + 1]) < 40f ? (normals[i] + normals[i + 1]).normalized : normals[i];
                int start = _vertices.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float angle = s * Mathf.PI * 2f / segments;
                    float c = Mathf.Cos(angle), t = Mathf.Sin(angle);
                    Vertex(new Vector3(outline[i].y, outline[i].x * c, outline[i].x * t), new Vector3(first.y, first.x * c, first.x * t), new Vector2(s * uvScale / segments, outline[i].y));
                    Vertex(new Vector3(outline[i + 1].y, outline[i + 1].x * c, outline[i + 1].x * t), new Vector3(last.y, last.x * c, last.x * t), new Vector2(s * uvScale / segments, outline[i + 1].y));
                }
                for (int s = 0; s < segments; s++) Quad(start + s * 2, start + s * 2 + 1, start + s * 2 + 3, start + s * 2 + 2);
            }
            return this;
        }

        /// <summary>A closed cylinder along the x axis, centred on the current place.</summary>
        public MeshBuilder Cylinder(float radius, float length, int segments = 20, float bevel = 0.01f)
        {
            float h = length * 0.5f;
            return Lathe(new[] { new Vector2(0f, -h), new Vector2(radius - bevel, -h), new Vector2(radius, -h + bevel), new Vector2(radius, h - bevel), new Vector2(radius - bevel, h), new Vector2(0f, h) }, segments);
        }

        /// <summary>A round bar through points, in the current place.</summary>
        public MeshBuilder Tube(float radius, params Vector3[] path)
        {
            const int sides = 10;
            int start = _vertices.Count;
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 along = ((i > 0 ? (path[i] - path[i - 1]).normalized : Vector3.zero) + (i < path.Length - 1 ? (path[i + 1] - path[i]).normalized : Vector3.zero)).normalized;
                Vector3 u = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(along, u);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Vector3 n = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    Vertex(path[i] + n * radius, n, new Vector2(s / (float)sides, i));
                }
            }
            for (int i = 0; i < path.Length - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = start + i * (sides + 1) + s, b = a + sides + 1;
                Quad(a, a + 1, b + 1, b);
            }
            foreach (int end in new[] { 0, path.Length - 1 })
            {
                Vector3 n = end == 0 ? (path[0] - path[1]).normalized : (path[end] - path[end - 1]).normalized;
                int centre = Vertex(path[end], n), ring = _vertices.Count;
                for (int s = 0; s <= sides; s++) _vertices.Add(_vertices[start + end * (sides + 1) + s]);
                for (int s = 0; s <= sides; s++) { _normals.Add(At.MultiplyVector(n)); _uvs.Add(Vector2.zero); }
                for (int s = 0; s < sides; s++) Triangle(centre, ring + s, ring + s + 1);
            }
            return this;
        }

        /// <summary>A curved mudguard over a wheel: an arc round the x axis, from one angle to another (0 is forward, 90 up).</summary>
        public MeshBuilder Arch(float radius, float thickness, float width, float from, float to, int steps = 12)
        {
            float h = width * 0.5f;
            Vector3 Point(float angle, float r, float x) => new Vector3(x, Mathf.Sin(angle * Mathf.Deg2Rad) * r, Mathf.Cos(angle * Mathf.Deg2Rad) * r);
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps), b = Mathf.Lerp(from, to, (i + 1f) / steps);
                foreach (float r in new[] { radius, radius + thickness })
                {
                    float way = r > radius ? 1f : -1f;
                    Quad(Vertex(Point(a, r, -h), Point(a, way, 0f)), Vertex(Point(a, r, h), Point(a, way, 0f)), Vertex(Point(b, r, h), Point(b, way, 0f)), Vertex(Point(b, r, -h), Point(b, way, 0f)));
                }
                foreach (float x in new[] { -h, h })
                {
                    Vector3 n = Vector3.right * Mathf.Sign(x);
                    Quad(Vertex(Point(a, radius, x), n), Vertex(Point(a, radius + thickness, x), n), Vertex(Point(b, radius + thickness, x), n), Vertex(Point(b, radius, x), n));
                }
            }
            foreach (float end in new[] { from, to })
            {
                Vector3 n = Point(end + (end == from ? Mathf.Sign(from - to) : Mathf.Sign(to - from)) * 90f, 1f, 0f);
                Quad(Vertex(Point(end, radius, -h), n), Vertex(Point(end, radius, h), n), Vertex(Point(end, radius + thickness, h), n), Vertex(Point(end, radius + thickness, -h), n));
            }
            return this;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = _vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateTangents(); // normal maps need them
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Makes a visible object from what was collected.</summary>
        public Transform Show(string name, Transform parent, Material material)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.GetComponent<MeshFilter>().sharedMesh = Build(name);
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }
    }
}
