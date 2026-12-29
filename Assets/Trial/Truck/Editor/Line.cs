using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>How finely round things are divided on each step of detail.</summary>
    public static class Fineness
    {
        private static readonly float[] Error = { 0.0018f, 0.0050f, 0.015f }, Least = { 17f, 30f, 60f }, Most = { 50f, 92f, 92f };

        /// <summary>Pieces for an arc of this radius and angle, so that no edge is further from the true curve than the step allows.</summary>
        public static int Arc(float radius, float degrees, int level)
        {
            float step = 2f * Mathf.Acos(Mathf.Clamp(1f - Error[level] / Mathf.Max(radius, 1e-4f), -1f, 1f)) * Mathf.Rad2Deg;
            return Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(degrees) / Mathf.Clamp(step, Least[level], Most[level]) - 0.05f));
        }

        /// <summary>Sides of a full circle.</summary>
        public static int Circle(float radius, int level) => Mathf.Max(level == 0 ? 6 : level == 1 ? 5 : 4, Arc(radius, 360f, level));
    }

    /// <summary>
    /// A line in a plane that knows which way each of its points faces. Round corners are already divided; a sharp corner has two points in
    /// one place, one for each side. Closed lines run anticlockwise and face outwards; open ones face to the left of the way they run.
    /// </summary>
    public sealed class Line
    {
        public readonly List<Vector2> P = new List<Vector2>(), N = new List<Vector2>();
        public bool Closed;

        /// <param name="corners">x, y and the radius of the corner.</param>
        public static Line Of(int level, bool closed, params Vector3[] corners)
        {
            var c = new List<Vector3>(corners);
            if (closed)
            {
                float area = 0f;
                for (int i = 0; i < c.Count; i++) { Vector3 a = c[i], b = c[(i + 1) % c.Count]; area += a.x * b.y - b.x * a.y; }
                if (area < 0f) c.Reverse();
            }
            var line = new Line { Closed = closed };
            float face = closed ? -1f : 1f;
            Vector2 Left(Vector2 d) => new Vector2(-d.y, d.x) * face;
            for (int i = 0; i < c.Count; i++)
            {
                Vector2 at = c[i];
                bool first = !closed && i == 0, last = !closed && i == c.Count - 1;
                Vector2 before = first ? default : (at - (Vector2)c[(i + c.Count - 1) % c.Count]), after = last ? default : ((Vector2)c[(i + 1) % c.Count] - at);
                if (first) { line.Add(at, Left(after.normalized)); continue; }
                if (last) { line.Add(at, Left(before.normalized)); continue; }
                Vector2 d0 = before.normalized, d1 = after.normalized;
                float turn = Mathf.Atan2(d0.x * d1.y - d0.y * d1.x, Vector2.Dot(d0, d1));
                if (Mathf.Abs(turn) < 0.02f) { line.Add(at, Left((d0 + d1).normalized)); continue; }
                float half = Mathf.Tan(Mathf.Abs(turn) * 0.5f), reach = Mathf.Min(c[i].z * half, 0.499f * Mathf.Min(before.magnitude, after.magnitude)), radius = reach / half;
                if (radius < 1e-4f) { line.Add(at, Left(d0)); line.Add(at, Left(d1)); continue; }
                int steps = Fineness.Arc(radius, turn * Mathf.Rad2Deg, level);
                float way = Mathf.Sign(turn);
                var side = new Vector2(-d0.y, d0.x);
                Vector2 centre = at - d0 * reach + side * (way * radius);
                for (int s = 0; s <= steps; s++)
                {
                    float a = turn * s / steps, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                    var turned = new Vector2(side.x * cos - side.y * sin, side.x * sin + side.y * cos);
                    line.Add(centre - turned * (way * radius), turned * face);
                }
            }
            return line;
        }

        public void Add(Vector2 p, Vector2 n) { P.Add(p); N.Add(n); }

        public static Line Rect(int level, float w, float h, float radius, float x = 0f, float y = 0f)
            => Of(level, true, new Vector3(x - w * 0.5f, y - h * 0.5f, radius), new Vector3(x + w * 0.5f, y - h * 0.5f, radius), new Vector3(x + w * 0.5f, y + h * 0.5f, radius), new Vector3(x - w * 0.5f, y + h * 0.5f, radius));

        public static Line Circle(int level, float radius, float x = 0f, float y = 0f, int sides = 0)
        {
            var line = new Line { Closed = true };
            int n = sides > 0 ? sides : Fineness.Circle(radius, level);
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); line.Add(new Vector2(x, y) + d * radius, d); }
            return line;
        }

        /// <summary>A bent sheet as a closed outline: the middle line of the metal, with rounded bends.</summary>
        public static Line Sheet(int level, float thickness, params Vector3[] middle)
        {
            Line m = Of(level, false, middle);
            var line = new Line { Closed = true };
            float h = thickness * 0.5f;
            for (int i = 0; i < m.P.Count; i++) line.Add(m.Offset(i, -h), -m.N[i]);
            for (int i = m.P.Count - 1; i >= 0; i--) line.Add(m.Offset(i, h), m.N[i]);
            // The two ends are flat: their corners need points that face along the sheet.
            Vector2 end = (m.P[m.P.Count - 1] - m.P[m.P.Count - 2]).normalized, start = (m.P[0] - m.P[1]).normalized;
            int n = m.P.Count;
            line.P.Insert(n, line.P[n]); line.N.Insert(n, end);
            line.P.Insert(n, line.P[n - 1]); line.N.Insert(n, end);
            line.Add(line.P[line.P.Count - 1], start);
            line.Add(line.P[0], start);
            return line;
        }

        /// <summary>The point moved along the way it faces; at a sharp corner to where both sides meet.</summary>
        public Vector2 Offset(int i, float by)
        {
            int n = P.Count;
            for (int k = -1; k <= 1; k += 2)
            {
                int j = i + k;
                if (Closed) j = (j + n) % n;
                if (j < 0 || j >= n || j == i || (P[j] - P[i]).sqrMagnitude > 1e-10f) continue;
                Vector2 sum = N[i] + N[j];
                return P[i] + sum * (by / Mathf.Max(0.35f, 1f + Vector2.Dot(N[i], N[j])));
            }
            return P[i] + N[i] * by;
        }

        /// <summary>The same outline, larger or smaller by a distance.</summary>
        public Line Grown(float by)
        {
            var line = new Line { Closed = Closed };
            for (int i = 0; i < P.Count; i++) line.Add(Offset(i, by), N[i]);
            return line;
        }

        /// <summary>The same line facing the other side.</summary>
        public Line Flipped()
        {
            var line = new Line { Closed = Closed };
            for (int i = P.Count - 1; i >= 0; i--) line.Add(P[i], -N[i]);
            return line;
        }

        /// <summary>Extra points where the line crosses these values, so that a face can be bent there without a crack.</summary>
        public Line Cut(float[] xs, float[] ys)
        {
            if (xs == null && ys == null) return this;
            var line = new Line { Closed = Closed };
            int n = P.Count;
            for (int i = 0; i < n; i++)
            {
                line.Add(P[i], N[i]);
                if (!Closed && i == n - 1) break;
                Vector2 a = P[i], b = P[(i + 1) % n], na = N[i], nb = N[(i + 1) % n];
                if ((b - a).sqrMagnitude < 1e-10f) continue;
                var at = new List<float>();
                if (xs != null) foreach (float x in xs) if ((a.x - x) * (b.x - x) < -1e-10f) at.Add((x - a.x) / (b.x - a.x));
                if (ys != null) foreach (float y in ys) if ((a.y - y) * (b.y - y) < -1e-10f) at.Add((y - a.y) / (b.y - a.y));
                at.Sort();
                float last = 0f;
                foreach (float t in at)
                {
                    if (t - last < 1e-3f || t > 0.999f) continue;
                    line.Add(a + (b - a) * t, (na + (nb - na) * t).normalized);
                    last = t;
                }
            }
            return line;
        }

        public void Bounds(out Vector2 low, out Vector2 high)
        {
            low = new Vector2(float.MaxValue, float.MaxValue);
            high = -low;
            foreach (Vector2 p in P) { low = new Vector2(Mathf.Min(low.x, p.x), Mathf.Min(low.y, p.y)); high = new Vector2(Mathf.Max(high.x, p.x), Mathf.Max(high.y, p.y)); }
        }

        public bool Holds(Vector2 q)
        {
            bool inside = false;
            for (int i = 0, j = P.Count - 1; i < P.Count; j = i++)
                if ((P[i].y > q.y) != (P[j].y > q.y) && q.x < (P[j].x - P[i].x) * (q.y - P[i].y) / (P[j].y - P[i].y) + P[i].x) inside = !inside;
            return inside;
        }
    }

    /// <summary>A line of straight pieces whose corners are smoothed over a width, as a function of the way along it.</summary>
    public sealed class Soft
    {
        private readonly float[] _t;
        private readonly Vector2[] _p;
        private readonly float _r;

        /// <summary>Along the line itself: the value is the distance from its start.</summary>
        public Soft(float width, params Vector2[] points)
        {
            _r = width * 0.5f;
            _p = points;
            _t = new float[points.Length];
            for (int i = 1; i < points.Length; i++) _t[i] = _t[i - 1] + (points[i] - points[i - 1]).magnitude;
        }

        public float Length => _t[_t.Length - 1];
        public float At(int corner) => _t[corner];

        public Vector2 this[float t]
        {
            get
            {
                float w = Mathf.Max(1e-4f, _r);
                return (Sum(t + w) - Sum(t - w)) * (0.5f / w);
            }
        }

        private Vector2 Sum(float t)
        {
            // Area under the straight pieces from the start to t; the first and last piece run on.
            Vector2 sum = default;
            int last = _t.Length - 2;
            if (t <= 0f) { Vector2 v = _p[0] + (_p[1] - _p[0]) * (t / _t[1]); return (_p[0] + v) * (0.5f * t); }
            for (int i = 0; i <= last; i++)
            {
                float a = _t[i], b = i == last ? t : Mathf.Min(_t[i + 1], t);
                if (b <= a) break;
                Vector2 v = _p[i] + (_p[i + 1] - _p[i]) * ((b - a) / (_t[i + 1] - _t[i]));
                sum += (_p[i] + v) * (0.5f * (b - a));
            }
            return sum;
        }

        /// <summary>Where a surface bent along this line has to be divided.</summary>
        public float[] Cuts(int level)
        {
            var cuts = new List<float>();
            for (int i = 1; i < _t.Length - 1; i++)
            {
                Vector2 a = (_p[i] - _p[i - 1]).normalized, b = (_p[i + 1] - _p[i]).normalized;
                float turn = Mathf.Acos(Mathf.Clamp(Vector2.Dot(a, b), -1f, 1f)) * Mathf.Rad2Deg;
                if (turn < 0.5f) continue;
                int n = level == 0 ? Mathf.Clamp(Mathf.CeilToInt(turn / 22f), 1, 4) : level == 1 ? Mathf.Clamp(Mathf.CeilToInt(turn / 50f), 1, 2) : 0;
                if (n == 0) { if (turn > 12f) cuts.Add(_t[i]); continue; }
                for (int k = 0; k <= n; k++) cuts.Add(_t[i] - _r + 2f * _r * k / n);
            }
            return cuts.ToArray();
        }
    }

    /// <summary>Divides flat shapes with holes into triangles.</summary>
    public static class Fill
    {
        /// <param name="outer">Anticlockwise.</param>
        /// <param name="holes">Clockwise.</param>
        /// <returns>Corners into <paramref name="points"/>, anticlockwise.</returns>
        public static List<int> Triangles(List<Vector2> points, List<int> outer, List<List<int>> holes)
        {
            var ring = new List<int>(outer);
            holes = new List<List<int>>(holes);
            holes.Sort((a, b) => Most(points, b).CompareTo(Most(points, a)));
            foreach (List<int> hole in holes) Bridge(points, ring, hole);
            var result = new List<int>();
            int guard = ring.Count * 2;
            while (ring.Count > 3 && guard-- > 0)
            {
                int best = -1;
                float score = -1f;
                for (int i = 0; i < ring.Count; i++)
                {
                    int ia = ring[(i + ring.Count - 1) % ring.Count], ib = ring[i], ic = ring[(i + 1) % ring.Count];
                    Vector2 a = points[ia], b = points[ib], c = points[ic];
                    double area = Area(a, b, c);
                    if (area < -1e-10) continue;
                    if (area < 1e-10) { best = i; score = 10f; break; } // nothing in it: take the point away
                    float shape = (float)area / ((b - a).sqrMagnitude + (c - b).sqrMagnitude + (a - c).sqrMagnitude);
                    if (shape <= score) continue;
                    bool free = true;
                    for (int k = 0; k < ring.Count && free; k++)
                    {
                        int q = ring[k];
                        if (q == ia || q == ib || q == ic) continue;
                        Vector2 p = points[q];
                        if (Same(p, a) || Same(p, b) || Same(p, c)) continue;
                        free = !(Area(a, b, p) >= -1e-11 && Area(b, c, p) >= -1e-11 && Area(c, a, p) >= -1e-11);
                    }
                    if (free) { best = i; score = shape; }
                }
                if (best < 0)
                {
                    // Rounding left no clean corner: take the one that sticks out most.
                    double most = 0;
                    for (int i = 0; i < ring.Count; i++)
                    {
                        double area = Area(points[ring[(i + ring.Count - 1) % ring.Count]], points[ring[i]], points[ring[(i + 1) % ring.Count]]);
                        if (area > most) { most = area; best = i; }
                    }
                    if (best < 0) break;
                }
                if (score < 9f) { result.Add(ring[(best + ring.Count - 1) % ring.Count]); result.Add(ring[best]); result.Add(ring[(best + 1) % ring.Count]); }
                ring.RemoveAt(best);
            }
            if (ring.Count == 3) result.AddRange(ring);
            return result;
        }

        private static bool Same(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-12f;
        private static float Most(List<Vector2> points, List<int> ring) { float x = float.MinValue; foreach (int i in ring) x = Mathf.Max(x, points[i].x); return x; }
        private static double Cross(Vector2 a, Vector2 b) => (double)a.x * b.y - (double)a.y * b.x;

        /// <summary>Twice the area of a triangle, reckoned from its points so that nothing is lost by rounding.</summary>
        private static double Area(Vector2 a, Vector2 b, Vector2 c) => ((double)b.x - a.x) * ((double)c.y - a.y) - ((double)b.y - a.y) * ((double)c.x - a.x);

        /// <summary>Joins a hole to the ring around it by a cut that crosses nothing.</summary>
        private static void Bridge(List<Vector2> points, List<int> ring, List<int> hole)
        {
            int from = 0;
            for (int i = 1; i < hole.Count; i++) if (points[hole[i]].x > points[hole[from]].x) from = i;
            Vector2 p = points[hole[from]];
            int to = -1;
            float near = float.MaxValue;
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 q = points[ring[i]];
                float d = (q - p).sqrMagnitude;
                if (d >= near || q.x < p.x - 1e-6f) continue;
                // The cut has to leave the ring point into the inside.
                Vector2 before = points[ring[(i + ring.Count - 1) % ring.Count]], after = points[ring[(i + 1) % ring.Count]];
                bool hollow = Cross(q - before, after - q) < 0f, l = Cross(q - before, p - q) > 0f, r = Cross(after - q, p - q) > 0f;
                if (!(hollow ? l || r : l && r)) continue;
                bool free = true;
                for (int k = 0; k < ring.Count && free; k++) free = !Crosses(p, q, points[ring[k]], points[ring[(k + 1) % ring.Count]]);
                for (int k = 0; k < hole.Count && free; k++) free = !Crosses(p, q, points[hole[k]], points[hole[(k + 1) % hole.Count]]);
                if (free) { near = d; to = i; }
            }
            if (to < 0) return;
            var insert = new List<int>();
            for (int i = 0; i <= hole.Count; i++) insert.Add(hole[(from + i) % hole.Count]);
            insert.Add(ring[to]);
            ring.InsertRange(to + 1, insert);
        }

        private static bool Crosses(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            if (Same(a, c) || Same(a, d) || Same(b, c) || Same(b, d)) return false;
            double s = Area(a, b, c), t = Area(a, b, d), u = Area(c, d, a), v = Area(c, d, b);
            return ((s >= 0 && t <= 0) || (s <= 0 && t >= 0)) && ((u >= 0 && v <= 0) || (u <= 0 && v >= 0));
        }

        /// <summary>Divides triangles along straight lines, so that a flat sheet can be bent there.</summary>
        public static List<int> Cut(List<Vector2> points, List<int> triangles, float[] at, bool x)
        {
            if (at == null) return triangles;
            var made = new Dictionary<long, int>();
            foreach (float value in at)
            {
                made.Clear();
                var next = new List<int>(triangles.Count);
                float Side(int i) { float d = (x ? points[i].x : points[i].y) - value; return Mathf.Abs(d) < 1e-5f ? 0f : d; }
                int Between(int a, int b, float da, float db)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (made.TryGetValue(key, out int i)) return i;
                    points.Add(points[a] + (points[b] - points[a]) * (da / (da - db)));
                    return made[key] = points.Count - 1;
                }
                for (int t = 0; t < triangles.Count; t += 3)
                {
                    int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                    float da = Side(a), db = Side(b), dc = Side(c);
                    if ((da >= 0f && db >= 0f && dc >= 0f) || (da <= 0f && db <= 0f && dc <= 0f)) { next.Add(a); next.Add(b); next.Add(c); continue; }
                    // Turn it until a is alone on its side, or lies on the line with the others apart.
                    for (int k = 0; k < 2 && !((da > 0f && db <= 0f && dc <= 0f) || (da < 0f && db >= 0f && dc >= 0f) || (da == 0f && db * dc < 0f)); k++)
                    { int i = a; a = b; b = c; c = i; float d = da; da = db; db = dc; dc = d; }
                    if (da == 0f)
                    {
                        int m = Between(b, c, db, dc);
                        next.Add(a); next.Add(b); next.Add(m); next.Add(a); next.Add(m); next.Add(c);
                        continue;
                    }
                    int ab = db == 0f ? b : Between(a, b, da, db), ac = dc == 0f ? c : Between(a, c, da, dc);
                    next.Add(a); next.Add(ab); next.Add(ac);
                    if (ab != b) { next.Add(ab); next.Add(b); next.Add(ac); }
                    if (ac != c) { next.Add(b); next.Add(c); next.Add(ac); }
                }
                triangles = next;
            }
            return triangles;
        }
    }
}
