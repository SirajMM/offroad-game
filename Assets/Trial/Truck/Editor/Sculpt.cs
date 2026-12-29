using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// Builds hard-surface shapes: sheet, bent profiles, turned and swept parts with soft edges. Every shape knows how to make itself with
    /// fewer triangles on a further step of detail, and leaves itself out when it would be too small to see.
    /// </summary>
    public sealed class Sculpt
    {
        /// <summary>A piece of surface laid flat for the picture with shade, wear and dirt. Metres until it is packed.</summary>
        public sealed class Chart { public float W, H, Density = 1f; public float X, Y; public bool Turned, Edged; }

        // One entry for each corner.
        public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Vector2> Uv = new List<Vector2>(), Bake = new List<Vector2>();
        public readonly List<int> Charts = new List<int>();
        public readonly List<Skin> Skins = new List<Skin>();
        public readonly List<int> BoneA = new List<int>(), BoneB = new List<int>();
        public readonly List<float> Blend = new List<float>();
        /// <summary>How much a corner is exposed to knocks.</summary>
        public readonly List<float> Edge = new List<float>();
        public readonly List<int> T = new List<int>();
        public readonly List<Chart> Atlas = new List<Chart>();

        /// <summary>Heads of bolts and which way they look: rust runs down from them.</summary>
        public readonly List<Vector3> Heads = new List<Vector3>(), HeadsLook = new List<Vector3>();

        public readonly int Level;
        public Skin Skin = Skin.Paint;
        /// <summary>Bends flat shapes before they are placed.</summary>
        public Func<Vector3, Vector3> Bend;
        /// <summary>The moving part that carries what is added now, and a second one with its share, for springs and telescopes.</summary>
        public int Bone, OtherBone;
        public Func<Vector3, float> Share;
        /// <summary>How much of the picture this gets. Less for what is seldom seen.</summary>
        public float Density = 1f;
        /// <summary>Shapes smaller than this are left out; set by the step of detail.</summary>
        public float Least = 1f;
        /// <summary>No round part gets more sides than this.</summary>
        public int MostSides = 26, LeastSides = 3;
        /// <summary>Soft edges narrower than this stay sharp. Outside nobody comes nearer than some metres; in the cab the eye is half a metre away.</summary>
        public float LeastEdge;

        private Matrix4x4 _root = Matrix4x4.identity, _at = Matrix4x4.identity;
        private int _chart = -1;
        /// <summary>How soon the coat of what follows wears off: more where hands and boots touch it.</summary>
        public float Worn { get => _plain; set => _edge = _plain = value; }
        public const float New = 0.22f, Touched = 0.62f;
        private float _edge = New, _plain = New;
        private Vector2 _chartFrom;

        /// <summary>Triangles by part, to see where they go.</summary>
        public readonly List<KeyValuePair<string, int>> Notes = new List<KeyValuePair<string, int>>();
        private int _noted;

        public Sculpt(int level) { Level = level; }

        public void Note(string part) { Notes.Add(new KeyValuePair<string, int>(part, T.Count / 3 - _noted)); _noted = T.Count / 3; }

        // ---- Where things go

        /// <summary>Everything from now on is put into this frame first; for the two sides of the truck and for parts on parts.</summary>
        public Matrix4x4 Root { get => _root; set { _root = value; _at = value; } }

        public Sculpt Place(Vector3 at, Quaternion turn) { _at = _root * Matrix4x4.TRS(at, turn, Vector3.one); return this; }
        public Sculpt Place(float x, float y, float z) => Place(new Vector3(x, y, z), Quaternion.identity);
        public Sculpt Place(float x, float y, float z, float ax, float ay, float az) => Place(new Vector3(x, y, z), Quaternion.Euler(ax, ay, az));
        public Sculpt Home() { _at = _root; return this; }

        /// <summary>Builds something on the right side, then its mirror image on the left.</summary>
        public void Both(Action<float> build)
        {
            Matrix4x4 was = _root;
            foreach (float side in new[] { 1f, -1f })
            {
                Root = was * Matrix4x4.Scale(new Vector3(side, 1f, 1f));
                build(side);
            }
            Root = was;
        }

        /// <summary>Builds something in a frame of its own.</summary>
        public void Within(Vector3 at, Quaternion turn, Action build)
        {
            Matrix4x4 was = _root;
            Root = was * Matrix4x4.TRS(at, turn, Vector3.one);
            build();
            Root = was;
        }

        /// <summary>Takes over another shape as it is; its shade is kept in its corners.</summary>
        public void Add(Sculpt other, Matrix4x4 at)
        {
            int from = P.Count;
            for (int i = 0; i < other.P.Count; i++)
            {
                P.Add(at.MultiplyPoint3x4(other.P[i]));
                N.Add(at.MultiplyVector(other.N[i]).Unit());
                Uv.Add(other.Uv[i]);
                Bake.Add(default);
                Charts.Add(-1);
                Skins.Add(other.Skins[i]);
                Edge.Add(other.Edge[i]);
                BoneA.Add(Bone);
                BoneB.Add(Bone);
                Blend.Add(0f);
            }
            foreach (int i in other.T) T.Add(from + i);
        }

        // ---- Corners and triangles

        // What is shorter or narrower than this is left out. A step is first seen from 17, 56 and 145 m; there a point of a picture 1,080 high
        // is 18, 60 and 155 mm wide.
        private static readonly float[] Longest = { 0f, 0.096f, 0.36f, 0.70f }, Widest = { 0f, 0.0212f, 0.060f, 0.150f };

        /// <summary>Called before each shape; tells the preview what every line of code costs.</summary>
        public static Action<Sculpt> Began;

        private bool Skip(float a, float b, float c)
        {
            Began?.Invoke(this);
            if (Level == 0) return false;
            float most = Mathf.Max(a, Mathf.Max(b, c)), least = Mathf.Min(a, Mathf.Min(b, c)), middle = a + b + c - most - least;
            // A coloured lamp is seen from farther away than a dark bracket of its size.
            float share = Skin == Skin.Amber || Skin == Skin.Red || Skin == Skin.White ? Least * 0.45f : Least;
            return most < Longest[Level] * share || middle < Widest[Level] * share;
        }

        private void Open(float w, float h, Vector2 from, bool edged = false)
        {
            _chart = -1;
            if (w * h < (Level == 0 ? 0.012f : 0.03f) || Mathf.Min(w, h) < 0.03f || w > 8f || h > 8f) return;
            _chart = Atlas.Count;
            _chartFrom = from;
            Atlas.Add(new Chart { W = w, H = h, Density = Density, Edged = edged });
        }

        private int Corner(Vector3 p, Vector3 n, Vector2 uv, Vector2 bake)
        {
            if (Bend != null)
            {
                const float e = 0.0005f;
                Vector3 x = Bend(p + new Vector3(e, 0f, 0f)) - Bend(p - new Vector3(e, 0f, 0f)), y = Bend(p + new Vector3(0f, e, 0f)) - Bend(p - new Vector3(0f, e, 0f)), z = Bend(p + new Vector3(0f, 0f, e)) - Bend(p - new Vector3(0f, 0f, e));
                Vector3 turned = Vector3.Cross(y, z) * n.x + Vector3.Cross(z, x) * n.y + Vector3.Cross(x, y) * n.z;
                if (Vector3.Dot(Vector3.Cross(x, y), z) < 0f) turned = -turned;
                n = turned;
                p = Bend(p);
            }
            Vector3 at = _at.MultiplyPoint3x4(p);
            P.Add(at);
            N.Add(_at.MultiplyVector(n).Unit());
            Uv.Add(uv);
            Bake.Add(_chart >= 0 ? bake - _chartFrom : default);
            Charts.Add(_chart);
            Skins.Add(Skin);
            Edge.Add(_edge);
            BoneA.Add(Bone);
            BoneB.Add(Share != null ? OtherBone : Bone);
            Blend.Add(Share != null ? Mathf.Clamp01(Share(at)) : 0f);
            return P.Count - 1;
        }

        /// <summary>A triangle that faces the way its corners do, whichever way round they are given.</summary>
        private void Tri(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(P[b] - P[a], P[c] - P[a]);
            if (face.sqrMagnitude < 1e-16f) return;
            bool turned = Vector3.Dot(face, N[a] + N[b] + N[c]) < 0f;
            T.Add(a); T.Add(turned ? c : b); T.Add(turned ? b : c);
        }

        private void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Draws something thin whole on this step although its size says no: it stands out against the sky or is what one knows the truck by.</summary>
        public Sculpt Kept(int level, Action draw)
        {
            float least = Least;
            if (Level == level) Least = 0f;
            draw();
            Least = least;
            return this;
        }

        // ---- Shapes

        /// <summary>
        /// A flat outline, as thick as given along z, with soft edges and holes. The front looks along +z. Lines across x and y say where it may bend.
        /// </summary>
        public Sculpt Plate(Line outer, float thick, float edge = 0.002f, IList<Line> holes = null, float[] xs = null, float[] ys = null, bool back = true, bool walls = true, bool front = true)
        {
            outer.Bounds(out Vector2 low, out Vector2 high);
            float w = high.x - low.x, h = high.y - low.y;
            if (Skip(w, h, thick)) return this;
            if (edge < LeastEdge || (Level > 0 && (thick < 0.03f || Level > 1))) edge = 0f;
            if (Level >= 2 && holes != null)
            {
                var large = new List<Line>();
                foreach (Line hole in holes) { hole.Bounds(out Vector2 a, out Vector2 b); if ((b.x - a.x) * (b.y - a.y) > 0.05f && Level < 3) large.Add(hole); }
                holes = large;
            }
            if (Density < 0.9f && thick < 0.016f) edge = 0f; // seldom seen, and thin
            edge = Mathf.Min(edge, thick * 0.45f);
            var loops = new List<Line> { outer.Cut(xs, ys) };
            if (holes != null) foreach (Line hole in holes) loops.Add(Hole(hole).Cut(xs, ys));

            var flat = new List<Vector2>();
            var rings = new List<List<int>>();
            var index = new List<int[]>(); // for each loop, its points in the face
            foreach (Line loop in loops)
            {
                var ring = new List<int>();
                var own = new int[loop.P.Count];
                Vector2[] inset = Inset(loop, edge);
                for (int i = 0; i < loop.P.Count; i++)
                {
                    Vector2 p = inset[i];
                    if (ring.Count > 0 && (flat[ring[ring.Count - 1]] - p).sqrMagnitude < 1e-11f) { own[i] = ring[ring.Count - 1]; continue; }
                    if (ring.Count > 2 && (flat[ring[0]] - p).sqrMagnitude < 1e-11f) { own[i] = ring[0]; continue; }
                    own[i] = flat.Count;
                    ring.Add(flat.Count);
                    flat.Add(p);
                }
                rings.Add(ring);
                index.Add(own);
            }
            var inner = rings.GetRange(1, rings.Count - 1);
            List<int> faces = Fill.Triangles(flat, rings[0], inner);
            faces = Fill.Divide(flat, faces, xs, ys);

            float half = thick * 0.5f;
            foreach (float side in new[] { 1f, -1f })
            {
                if (side > 0f ? !front : !back) continue;
                Open(w, h, low, true);
                var n = new Vector3(0f, 0f, side);
                var corner = new int[flat.Count];
                for (int i = 0; i < flat.Count; i++) corner[i] = Corner(new Vector3(flat[i].x, flat[i].y, half * side), n, flat[i], flat[i]);
                for (int i = 0; i < faces.Count; i += 3) Tri(corner[faces[i]], corner[faces[i + 1]], corner[faces[i + 2]]);
                if (edge <= 0f) continue;
                _edge = 0.85f;
                for (int l = 0; l < loops.Count; l++)
                {
                    Line loop = loops[l];
                    int count = loop.P.Count;
                    var rim = new int[count];
                    for (int i = 0; i < count; i++) rim[i] = Corner(new Vector3(loop.P[i].x, loop.P[i].y, (half - edge) * side), loop.N[i], loop.P[i], loop.P[i]);
                    for (int i = 0; i < count; i++)
                    {
                        int j = (i + 1) % count;
                        if ((loop.P[i] - loop.P[j]).sqrMagnitude < 1e-11f && index[l][i] == index[l][j]) continue;
                        Quad(corner[index[l][i]], corner[index[l][j]], rim[j], rim[i]);
                    }
                }
                _edge = _plain;
            }
            if (walls && !(Level >= 2 && thick < (Level == 2 ? 0.03f : 0.08f)))
                foreach (Line loop in loops)
                {
                    float round = 0f;
                    int count = loop.P.Count;
                    for (int i = 0; i < count; i++) round += (loop.P[(i + 1) % count] - loop.P[i]).magnitude;
                    Open(round, thick, default, true);
                    float along = 0f, top = half - edge;
                    int a = -1, b = -1;
                    for (int i = 0; i <= count; i++)
                    {
                        int k = i % count;
                        if (i > 0) along += (loop.P[k] - loop.P[i - 1]).magnitude;
                        int c = Corner(new Vector3(loop.P[k].x, loop.P[k].y, top), loop.N[k], new Vector2(along, half + top), new Vector2(along, half + top));
                        int d = Corner(new Vector3(loop.P[k].x, loop.P[k].y, -top), loop.N[k], new Vector2(along, half - top), new Vector2(along, half - top));
                        if (a >= 0 && (loop.P[k] - loop.P[i - 1]).sqrMagnitude > 1e-11f) Quad(a, c, d, b);
                        a = c;
                        b = d;
                    }
                }
            _chart = -1;
            return this;
        }

        /// <summary>The outline of the flat face inside a soft edge. Corners rounder than the edge is wide shrink to a point.</summary>
        private static Vector2[] Inset(Line loop, float edge)
        {
            int n = loop.P.Count;
            var at = new Vector2[n];
            for (int i = 0; i < n; i++) at[i] = edge > 0f ? loop.Offset(i, -edge) : loop.P[i];
            if (edge <= 0f) return at;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 was = loop.P[j] - loop.P[i];
                if (was.sqrMagnitude > 1e-10f && Vector2.Dot(was, at[j] - at[i]) <= 0f) at[i] = at[j] = (at[i] + at[j]) * 0.5f;
            }
            return at;
        }

        private static Line Hole(Line line)
        {
            var hole = new Line { Closed = true };
            for (int i = line.P.Count - 1; i >= 0; i--) hole.Add(line.P[i], -line.N[i]);
            return hole;
        }

        /// <summary>A bent sheet or any other profile in x and y, drawn out along z.</summary>
        public Sculpt Extrude(Line profile, float length, float edge = 0f, bool caps = true, float[] xs = null) => Plate(profile, length, edge, null, xs, null, caps, true, caps);

        /// <summary>A block with soft edges.</summary>
        public Sculpt Box(float sx, float sy, float sz, float edge = 0.006f)
        {
            if (Skip(sx, sy, sz)) return this;
            float most = Mathf.Max(sx, Mathf.Max(sy, sz)), least = Mathf.Min(sx, Mathf.Min(sy, sz)), middle = sx + sy + sz - most - least;
            edge = Mathf.Min(edge, least * 0.42f);
            if (Level > 1 || (Level == 1 && edge < 0.012f) || middle < 0.042f) edge = 0f; // too small for its bevel to be seen
            if (most * middle > (Level == 0 ? 0.03f : 0.09f) || Bend != null || edge <= 0f) return Block(new Vector3(sx, sy, sz), edge);
            Vector3 half = new Vector3(sx, sy, sz) * 0.5f;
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
                p[au] = (half[au] - edge) * (u * 2 - 1);
                p[av] = (half[av] - edge) * (v * 2 - 1);
                // The grain runs along the longest side.
                Vector2 uv = half[au] >= half[av] ? new Vector2(p[au], p[av]) : new Vector2(p[av], p[au]);
                index[axis, side, u, v] = Corner(p, n, uv, default);
            }
            for (int axis = 0; axis < 3; axis++)
            for (int side = 0; side < 2; side++)
            {
                Quad(index[axis, side, 0, 0], index[axis, side, 1, 0], index[axis, side, 1, 1], index[axis, side, 0, 1]);
                int next = (axis + 1) % 3;
                for (int s = 0; s < 2; s++) Quad(index[axis, side, s, 0], index[axis, side, s, 1], index[next, s, 1, side], index[next, s, 0, side]);
            }
            for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
            for (int z = 0; z < 2; z++) Tri(index[0, x, y, z], index[1, y, z, x], index[2, z, x, y]);
            return this;
        }

        /// <summary>A large block: every side has its own place in the picture.</summary>
        private Sculpt Block(Vector3 size, float edge)
        {
            Vector3 half = size * 0.5f;
            var rim = new int[3, 2, 2, 2];
            for (int axis = 0; axis < 3; axis++)
            for (int side = 0; side < 2; side++)
            {
                int au = (axis + 1) % 3, av = (axis + 2) % 3;
                Open(size[au], size[av], new Vector2(-half[au], -half[av]), true);
                var ring = new int[2, 2];
                for (int u = 0; u < 2; u++)
                for (int v = 0; v < 2; v++)
                {
                    Vector3 p = Vector3.zero, n = Vector3.zero;
                    n[axis] = side * 2 - 1;
                    p[axis] = half[axis] * (side * 2 - 1);
                    p[au] = (half[au] - edge) * (u * 2 - 1);
                    p[av] = (half[av] - edge) * (v * 2 - 1);
                    Vector2 uv = half[au] >= half[av] ? new Vector2(p[au], p[av]) : new Vector2(p[av], p[au]);
                    rim[axis, side, u, v] = ring[u, v] = Corner(p, n, uv, new Vector2(p[au], p[av]));
                }
                Quad(ring[0, 0], ring[1, 0], ring[1, 1], ring[0, 1]);
            }
            _chart = -1;
            if (edge <= 0f) return this;
            // The soft edges are strips of their own that take the shade from the vertices.
            int Copy(int i) { P.Add(P[i]); N.Add(N[i]); Uv.Add(Uv[i]); Bake.Add(Bake[i]); Charts.Add(Charts[i]); Skins.Add(Skins[i]); Edge.Add(0.85f); BoneA.Add(BoneA[i]); BoneB.Add(BoneB[i]); Blend.Add(Blend[i]); return P.Count - 1; }
            for (int axis = 0; axis < 3; axis++)
            for (int side = 0; side < 2; side++)
            {
                int next = (axis + 1) % 3;
                for (int s = 0; s < 2; s++)
                {
                    // Take the place in the picture from the first side for all four corners.
                    int a = rim[axis, side, s, 0], b = rim[axis, side, s, 1], c = Copy(rim[next, s, 1, side]), d = Copy(rim[next, s, 0, side]);
                    Bake[c] = Bake[b]; Charts[c] = Charts[b]; Bake[d] = Bake[a]; Charts[d] = Charts[a];
                    Quad(a, b, c, d);
                }
            }
            for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
            for (int z = 0; z < 2; z++)
            {
                int a = rim[0, x, y, z], b = Copy(rim[1, y, z, x]), c = Copy(rim[2, z, x, y]);
                Bake[b] = Bake[c] = Bake[a]; Charts[b] = Charts[c] = Charts[a];
                Tri(a, b, c);
            }
            return this;
        }

        /// <summary>Turns a line of (way along the axis, distance from it) round the x axis, from one angle to another.</summary>
        public Sculpt Spin(Line line, float from = 0f, float to = 360f, int sides = 0)
        {
            line.Bounds(out Vector2 low, out Vector2 high);
            float most = high.y;
            if (Skip(high.x - low.x, most * 2f, most * 2f)) return this;
            float length = 0f;
            int rows = line.P.Count, n = sides > 0 ? sides : Mathf.Max(LeastSides, Mathf.Min(Level == 0 ? MostSides : Level == 1 ? 12 : Level == 2 ? 8 : 5, Fineness.Arc(most, to - from, Level)));
            for (int i = 1; i < rows; i++) length += (line.P[i] - line.P[i - 1]).magnitude;
            float round = (to - from) * Mathf.Deg2Rad * most;
            Open(round, length, default);
            float along = 0f;
            int[] last = null;
            for (int r = 0; r < rows; r++)
            {
                if (r > 0) along += (line.P[r] - line.P[r - 1]).magnitude;
                var row = new int[n + 1];
                for (int s = 0; s <= n; s++)
                {
                    float a = Mathf.Lerp(from, to, s / (float)n) * Mathf.Deg2Rad, c = Mathf.Cos(a), t = Mathf.Sin(a);
                    var at = new Vector2(round * s / n, along);
                    row[s] = Corner(new Vector3(line.P[r].x, line.P[r].y * c, line.P[r].y * t), new Vector3(line.N[r].x, line.N[r].y * c, line.N[r].y * t), at, at);
                }
                if (last != null && (line.P[r] - line.P[r - 1]).sqrMagnitude > 1e-11f)
                    for (int s = 0; s < n; s++) Quad(last[s], last[s + 1], row[s + 1], row[s]);
                last = row;
            }
            _chart = -1;
            return this;
        }

        /// <summary>A closed ring of cells: a point for each row and each place round it; the last cell meets the first.</summary>
        /// <param name="facing">Which way a corner looks, roughly; from its place.</param>
        public Sculpt Net(Func<int, int, Vector3> at, int rows, int round, Func<Vector3, Vector3> facing)
        {
            var corner = new int[rows, round + 1];
            for (int i = 0; i < rows; i++)
            for (int k = 0; k <= round; k++) { Vector3 p = at(i, k % round); corner[i, k] = Corner(p, facing(p).Unit(), new Vector2(p.x, (float)k / round), default); }
            for (int i = 0; i + 1 < rows; i++) for (int k = 0; k < round; k++) Quad(corner[i, k], corner[i + 1, k], corner[i + 1, k + 1], corner[i, k + 1]);
            return this;
        }

        /// <summary>A strip between two lines of points; each line has its own way to face.</summary>
        public Sculpt Strip(IList<Vector3> a, IList<Vector3> b, Vector3 facingA, Vector3 facingB)
        {
            int la = -1, lb = -1;
            float along = 0f;
            for (int i = 0; i < a.Count; i++)
            {
                if (i > 0) along += (a[i] - a[i - 1]).magnitude;
                int ca = Corner(a[i], facingA.Unit(), new Vector2(along, 0f), default), cb = Corner(b[i], facingB.Unit(), new Vector2(along, (b[i] - a[i]).magnitude), default);
                if (i > 0) Quad(la, lb, cb, ca);
                la = ca;
                lb = cb;
            }
            return this;
        }

        /// <summary>One cell with corners of its own.</summary>
        public Sculpt Net4(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Func<Vector3, Vector3> facing)
        {
            int Put(Vector3 p, float u, float v) => Corner(p, facing(p).Unit(), new Vector2(u, v), default);
            float w = (b - a).magnitude, h = (d - a).magnitude;
            Quad(Put(a, 0f, 0f), Put(b, w, 0f), Put(c, w, h), Put(d, 0f, h));
            return this;
        }

        /// <summary>A round bar between two points, with soft ends.</summary>
        public Sculpt Bar(Vector3 a, Vector3 b, float radius, float edge = 0.003f, int sides = 0)
        {
            float length = (b - a).magnitude;
            edge = Level > 0 || Density < 0.9f ? 0f : Mathf.Min(edge, Mathf.Min(radius, length) * 0.4f);
            Within(a, Facing(b - a), () => Spin(Line.Of(Level, false, new Vector3(0f, 0f), new Vector3(0f, radius, edge), new Vector3(length, radius, edge), new Vector3(length, 0f)), 0f, 360f, sides));
            return this;
        }

        /// <summary>A turned part standing at a point along a direction; the line is (way, radius).</summary>
        public Sculpt Turned(Vector3 at, Vector3 along, params Vector3[] line)
        {
            Within(at, Facing(along), () => Spin(Line.Of(Level, false, line)));
            return this;
        }

        /// <summary>Turns the x axis to a direction.</summary>
        public static Quaternion Facing(Vector3 along)
        {
            along = along.Unit();
            Vector3 up = Mathf.Abs(along.y) > 0.95f ? Vector3.forward : Vector3.up;
            Vector3 z = Vector3.Cross(along, up).Unit();
            return Quaternion.LookRotation(z, Vector3.Cross(z, along));
        }

        public struct Frame { public Vector3 O, X, Y; public Frame(Vector3 o, Vector3 x, Vector3 y) { O = o; X = x; Y = y; } }

        /// <summary>Draws a profile along frames.</summary>
        public Sculpt Sweep(Line profile, IList<Frame> way, bool caps = true, bool loop = false)
        {
            profile.Bounds(out Vector2 low, out Vector2 high);
            float length = 0f, round = 0f;
            for (int i = 1; i < way.Count; i++) length += (way[i].O - way[i - 1].O).magnitude;
            if (Skip(high.x - low.x, high.y - low.y, length)) return this;
            int n = profile.P.Count, m = profile.Closed ? n + 1 : n;
            for (int i = 1; i < m; i++) round += (profile.P[i % n] - profile.P[i - 1]).magnitude;
            Open(length, round, default);
            int[] last = null, first = null;
            float along = 0f;
            for (int k = 0; k < way.Count; k++)
            {
                if (k > 0) along += (way[k].O - way[k - 1].O).magnitude;
                var row = new int[m];
                float across = 0f;
                for (int i = 0; i < m; i++)
                {
                    int j = i % n;
                    if (i > 0) across += (profile.P[j] - profile.P[i - 1]).magnitude;
                    Vector2 p = profile.P[j], q = profile.N[j];
                    row[i] = Corner(way[k].O + way[k].X * p.x + way[k].Y * p.y, way[k].X * q.x + way[k].Y * q.y, new Vector2(along, across), new Vector2(along, across));
                }
                if (last != null) for (int i = 0; i < m - 1; i++) if ((profile.P[i] - profile.P[(i + 1) % n]).sqrMagnitude > 1e-11f) Quad(last[i], last[i + 1], row[i + 1], row[i]);
                last = row;
                if (first == null) first = row;
            }
            _chart = -1;
            if (caps && !loop && profile.Closed && Level < 2)
                foreach (int end in new[] { 0, way.Count - 1 })
                {
                    Frame f = way[end];
                    Vector3 n0 = Vector3.Cross(f.X, f.Y).Unit();
                    Vector3 way0 = end == 0 ? way[0].O - way[1].O : way[end].O - way[end - 1].O;
                    if (Vector3.Dot(n0, way0) < 0f) n0 = -n0;
                    var flat = new List<Vector2>();
                    var ring = new List<int>();
                    for (int i = 0; i < n; i++) if (i == 0 || (profile.P[i] - profile.P[i - 1]).sqrMagnitude > 1e-11f) { ring.Add(flat.Count); flat.Add(profile.P[i]); }
                    if (ring.Count > 3 && (flat[0] - flat[flat.Count - 1]).sqrMagnitude < 1e-11f) ring.RemoveAt(ring.Count - 1);
                    List<int> faces = Fill.Triangles(flat, ring, new List<List<int>>());
                    var corner = new int[flat.Count];
                    for (int i = 0; i < flat.Count; i++) corner[i] = Corner(f.O + f.X * flat[i].x + f.Y * flat[i].y, n0, flat[i], default);
                    for (int i = 0; i < faces.Count; i += 3) Tri(corner[faces[i]], corner[faces[i + 1]], corner[faces[i + 2]]);
                }
            return this;
        }

        /// <summary>A path through points with rounded corners, with frames that do not twist.</summary>
        public List<Frame> Path(float bend, params Vector3[] points)
        {
            var at = new List<Vector3> { points[0] };
            for (int i = 1; i < points.Length - 1; i++)
            {
                Vector3 a = points[i] - points[i - 1], b = points[i + 1] - points[i], d0 = a.Unit(), d1 = b.Unit();
                float turn = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d0, d1), -1f, 1f));
                if (turn < 0.03f) { at.Add(points[i]); continue; }
                float half = Mathf.Tan(turn * 0.5f), reach = Mathf.Min(bend * half, 0.49f * Mathf.Min(a.magnitude, b.magnitude)), radius = reach / half;
                int steps = Mathf.Max(1, Fineness.Arc(radius, turn * Mathf.Rad2Deg, Level) / (Level == 0 && radius < 0.06f ? 2 : 1));
                Vector3 axis = Vector3.Cross(d0, d1).Unit(), start = points[i] - d0 * reach, side = Vector3.Cross(axis, d0), centre = start + side * radius;
                for (int s = 0; s <= steps; s++) at.Add(centre + Quaternion.AngleAxis(turn * Mathf.Rad2Deg * s / steps, axis) * (-side * radius));
            }
            at.Add(points[points.Length - 1]);
            var frames = new List<Frame>();
            Vector3 x = Vector3.zero;
            for (int i = 0; i < at.Count; i++)
            {
                Vector3 z = ((i > 0 ? (at[i] - at[i - 1]).Unit() : Vector3.zero) + (i < at.Count - 1 ? (at[i + 1] - at[i]).Unit() : Vector3.zero)).Unit();
                if (i == 0) x = Vector3.Cross(Mathf.Abs(z.y) > 0.9f ? Vector3.forward : Vector3.up, z).Unit();
                x = (x - z * Vector3.Dot(x, z)).Unit();
                frames.Add(new Frame(at[i], x, Vector3.Cross(z, x)));
            }
            return frames;
        }

        /// <summary>A tube or hose through points.</summary>
        public Sculpt Pipe(float radius, float bend, params Vector3[] points)
        {
            Home();
            int sides = Level == 0 ? Mathf.Clamp(Fineness.Circle(radius, 0), 6, 14) : Level == 1 ? (radius < 0.02f ? 4 : radius < 0.04f ? 5 : 6) : Level == 2 ? 4 : 3;
            return Sweep(Line.Circle(Level, radius, 0f, 0f, sides), Path(bend, points));
        }

        /// <summary>A round section along a closed outline, such as a rubber seal round a pane.</summary>
        public Sculpt Bead(Line outline, float radius, float height = 0f, int sides = 6)
        {
            outline.Bounds(out Vector2 low, out Vector2 high);
            if (Skip(high.x - low.x, high.y - low.y, 1f) || (Level == 1 && radius < 0.006f) || Level >= 2) return this;
            if (Level == 1) sides = 4;
            int n = outline.P.Count;
            int[] last = null;
            float along = 0f;
            for (int i = 0; i <= n; i++)
            {
                int k = i % n;
                if (i > 0) { float step = (outline.P[k] - outline.P[i - 1]).magnitude; if (step < 1e-5f) continue; along += step; }
                Vector2 o = outline.P[k], d = Direction(outline, k);
                var row = new int[sides + 1];
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides, c = Mathf.Cos(a), t = Mathf.Sin(a);
                    row[s] = Corner(new Vector3(o.x + d.x * c * radius, o.y + d.y * c * radius, height + t * radius), new Vector3(d.x * c, d.y * c, t), new Vector2(along, s * radius), default);
                }
                if (last != null) for (int s = 0; s < sides; s++) Quad(last[s], last[s + 1], row[s + 1], row[s]);
                last = row;
            }
            return this;
        }

        private static Vector2 Direction(Line line, int i)
        {
            int n = line.P.Count;
            for (int k = -1; k <= 1; k += 2) { int j = (i + k + n) % n; if ((line.P[j] - line.P[i]).sqrMagnitude < 1e-10f) return line.N[i] + line.N[j]; }
            return line.N[i];
        }

        /// <summary>A coil spring along +y, from 0 to its height.</summary>
        public Sculpt Coil(float radius, float wire, float turns, float height)
        {
            if (Level >= 2) return Bar(Vector3.zero, new Vector3(0f, height, 0f), radius * 0.92f, 0f, 6);
            int steps = Mathf.CeilToInt(turns * (Level == 0 ? 10 : 7)), sides = Level == 0 ? 5 : 3;
            var way = new List<Frame>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, a = t * turns * Mathf.PI * 2f, flat = Mathf.Clamp01((t * turns - 0.6f) / (turns - 1.2f));
                Vector3 out1 = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                way.Add(new Frame(out1 * radius + Vector3.up * (wire + (height - 2f * wire) * flat), out1, Vector3.up));
            }
            return Sweep(Line.Circle(Level, wire, 0f, 0f, sides), way);
        }

        /// <summary>Head of a hexagon bolt with its washer.</summary>
        public Sculpt Bolt(Vector3 at, Vector3 along, float radius)
        {
            Heads.Add(_root.MultiplyPoint3x4(at));
            HeadsLook.Add(_root.MultiplyVector(along).Unit());
            if (Level > 0) return this;
            Within(at, Facing(along) * Quaternion.AngleAxis((at.x + at.z) * 400f, Vector3.right), () =>
            {
                var line = new Line();
                if (radius < 0.0095f)
                {
                    // Thumbnail small: a rounded head is all one can tell, and it takes a third of the triangles.
                    line.Add(new Vector2(0f, radius * 1.12f), new Vector2(0.45f, 0.89f));
                    line.Add(new Vector2(radius * 0.80f, 0f), new Vector2(1f, 0f));
                    Spin(line, 0f, 360f, 6);
                    return;
                }
                line.Add(new Vector2(0f, radius * 1.15f), new Vector2(0f, 1f));
                line.Add(new Vector2(radius * 0.85f, radius), new Vector2(0.6f, 0.8f));
                line.Add(new Vector2(radius, 0f), new Vector2(1f, 0f));
                Spin(line, 0f, 360f, 6);
            });
            return this;
        }

        /// <summary>Bolts in a circle round an axis.</summary>
        public Sculpt Bolts(Vector3 centre, Vector3 along, float circle, int count, float radius, float from = 0f)
        {
            Quaternion facing = Facing(along);
            for (int i = 0; i < count; i++) { float a = (from + i * 360f / count) * Mathf.Deg2Rad; Bolt(centre + facing * new Vector3(0f, Mathf.Cos(a) * circle, Mathf.Sin(a) * circle), along, radius); }
            return this;
        }

        /// <summary>Any curved surface, given as places over u and v from 0 to 1.</summary>
        public Sculpt Patch(Func<float, float, Vector3> f, int nu, int nv, bool both = false)
        {
            if (Level > 0) { nu = Mathf.Max(1, nu / (Level * 2)); nv = Mathf.Max(1, nv / (Level * 2)); }
            float w = 0f, h = 0f;
            for (int i = 0; i < 8; i++) { w += (f((i + 1) / 8f, 0.5f) - f(i / 8f, 0.5f)).magnitude; h += (f(0.5f, (i + 1) / 8f) - f(0.5f, i / 8f)).magnitude; }
            if (Skip(w, h, 1f)) return this;
            foreach (float side in both ? new[] { 1f, -1f } : new[] { 1f })
            {
                Open(w, h, default);
                var grid = new int[nu + 1, nv + 1];
                for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    const float e = 0.004f;
                    Vector3 du = f(Mathf.Min(1f, u + e), v) - f(Mathf.Max(0f, u - e), v), dv = f(u, Mathf.Min(1f, v + e)) - f(u, Mathf.Max(0f, v - e));
                    grid[i, j] = Corner(f(u, v), Vector3.Cross(du, dv).Unit() * side, new Vector2(u * w, v * h), new Vector2(u * w, v * h));
                }
                for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) Quad(grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]);
            }
            _chart = -1;
            return this;
        }

        /// <summary>A stuffed cushion: a block with large round edges and full faces.</summary>
        public Sculpt Cushion(float sx, float sy, float sz, float radius, float puff)
        {
            Vector3 half = new Vector3(sx, sy, sz) * 0.5f;
            const int n = 8;
            for (int axis = 0; axis < 3; axis++)
            foreach (float side in new[] { 1f, -1f })
            {
                int a = axis, au = (axis + 1) % 3, av = (axis + 2) % 3;
                Patch((u, v) =>
                {
                    Vector3 p = Vector3.zero;
                    p[a] = side * half[a];
                    p[au] = Mathf.Lerp(-half[au], half[au], u) * side;
                    p[av] = Mathf.Lerp(-half[av], half[av], v);
                    var core = new Vector3(Mathf.Clamp(p.x, -half.x + radius, half.x - radius), Mathf.Clamp(p.y, -half.y + radius, half.y - radius), Mathf.Clamp(p.z, -half.z + radius, half.z - radius));
                    Vector3 round = core + (p - core).Unit() * radius;
                    float full = (1f - Mathf.Pow(2f * u - 1f, 2f)) * (1f - Mathf.Pow(2f * v - 1f, 2f));
                    round[a] += side * puff * full;
                    return round;
                }, n, n);
            }
            return this;
        }
    }
}
