using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>Finds what a ray meets among many triangles. Used to work out shade in corners while the model is made.</summary>
    public sealed class RayTree
    {
        public struct Node { public float X0, Y0, Z0, X1, Y1, Z1; public int Left, Count; }

        /// <summary>The tree itself, for the compiled jobs.</summary>
        public Node[] Nodes => _nodes;
        public float[] Triangles => _t;
        public int[] Ids => _id;

        private readonly float[] _t; // nine numbers for each triangle: a corner and two edges
        private readonly int[] _id;
        private Node[] _nodes;
        private int _used;

        public RayTree(IList<Vector3> corners)
        {
            int n = corners.Count / 3;
            _id = new int[n];
            var centre = new Vector3[n];
            var low = new Vector3[n];
            var high = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = corners[i * 3], b = corners[i * 3 + 1], c = corners[i * 3 + 2];
                _id[i] = i;
                low[i] = Vector3.Min(a, Vector3.Min(b, c));
                high[i] = Vector3.Max(a, Vector3.Max(b, c));
                centre[i] = (low[i] + high[i]) * 0.5f;
            }
            _nodes = new Node[Mathf.Max(2, n * 2)];
            _used = 1;
            Divide(0, 0, n, low, high, centre);
            _t = new float[n * 9];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = corners[_id[i] * 3], e = corners[_id[i] * 3 + 1] - a, f = corners[_id[i] * 3 + 2] - a;
                int k = i * 9;
                _t[k] = a.x; _t[k + 1] = a.y; _t[k + 2] = a.z; _t[k + 3] = e.x; _t[k + 4] = e.y; _t[k + 5] = e.z; _t[k + 6] = f.x; _t[k + 7] = f.y; _t[k + 8] = f.z;
            }
        }

        private void Divide(int at, int from, int count, Vector3[] low, Vector3[] high, Vector3[] centre)
        {
            Vector3 a = Vector3.one * float.MaxValue, b = -a, ca = a, cb = b;
            for (int i = from; i < from + count; i++)
            {
                a = Vector3.Min(a, low[_id[i]]); b = Vector3.Max(b, high[_id[i]]);
                ca = Vector3.Min(ca, centre[_id[i]]); cb = Vector3.Max(cb, centre[_id[i]]);
            }
            var node = new Node { X0 = a.x, Y0 = a.y, Z0 = a.z, X1 = b.x, Y1 = b.y, Z1 = b.z, Left = from, Count = count };
            Vector3 size = cb - ca;
            int axis = size.x > size.y && size.x > size.z ? 0 : size.y > size.z ? 1 : 2;
            float width = axis == 0 ? size.x : axis == 1 ? size.y : size.z, start = axis == 0 ? ca.x : axis == 1 ? ca.y : ca.z;
            if (count <= 4 || width < 1e-6f) { _nodes[at] = node; return; }
            // Tries twelve places to divide and takes the one with the least surface.
            const int bins = 12;
            var amount = new int[bins];
            var bl = new Vector3[bins];
            var bh = new Vector3[bins];
            for (int i = 0; i < bins; i++) { bl[i] = Vector3.one * float.MaxValue; bh[i] = -bl[i]; }
            int Bin(int id) { Vector3 c = centre[id]; return Mathf.Min(bins - 1, (int)(((axis == 0 ? c.x : axis == 1 ? c.y : c.z) - start) / width * bins)); }
            for (int i = from; i < from + count; i++) { int k = Bin(_id[i]); amount[k]++; bl[k] = Vector3.Min(bl[k], low[_id[i]]); bh[k] = Vector3.Max(bh[k], high[_id[i]]); }
            float best = float.MaxValue;
            int cut = -1;
            for (int s = 1; s < bins; s++)
            {
                Vector3 l0 = Vector3.one * float.MaxValue, h0 = -l0, l1 = l0, h1 = h0;
                int n0 = 0, n1 = 0;
                for (int i = 0; i < s; i++) if (amount[i] > 0) { l0 = Vector3.Min(l0, bl[i]); h0 = Vector3.Max(h0, bh[i]); n0 += amount[i]; }
                for (int i = s; i < bins; i++) if (amount[i] > 0) { l1 = Vector3.Min(l1, bl[i]); h1 = Vector3.Max(h1, bh[i]); n1 += amount[i]; }
                if (n0 == 0 || n1 == 0) continue;
                float cost = Area(h0 - l0) * n0 + Area(h1 - l1) * n1;
                if (cost < best) { best = cost; cut = s; }
            }
            if (cut < 0) { _nodes[at] = node; return; }
            int left = from, right = from + count - 1;
            while (left <= right) { if (Bin(_id[left]) < cut) left++; else { int t = _id[left]; _id[left] = _id[right]; _id[right--] = t; } }
            int child = _used;
            _used += 2;
            node.Left = child;
            node.Count = 0;
            _nodes[at] = node;
            Divide(child, from, left - from, low, high, centre);
            Divide(child + 1, left, from + count - left, low, high, centre);
        }

        private static float Area(Vector3 d) => d.x * d.y + d.y * d.z + d.z * d.x;

        /// <summary>The nearest hit.</summary>
        /// <param name="behind">Whether it met the back of a triangle, that is, came from inside.</param>
        /// <returns>The triangle, or -1.</returns>
        public int Hit(Vector3 o, Vector3 d, float reach, out float distance, out bool behind)
        {
            distance = reach;
            behind = false;
            int hit = -1;
            float ix = 1f / (Math.Abs(d.x) < 1e-9f ? 1e-9f : d.x), iy = 1f / (Math.Abs(d.y) < 1e-9f ? 1e-9f : d.y), iz = 1f / (Math.Abs(d.z) < 1e-9f ? 1e-9f : d.z);
            Span<int> stack = stackalloc int[64];
            int top = 0;
            stack[top++] = 0;
            while (top > 0)
            {
                ref Node n = ref _nodes[stack[--top]];
                if (Box(ref n, o, ix, iy, iz) >= distance) continue;
                if (n.Count == 0)
                {
                    float a = Box(ref _nodes[n.Left], o, ix, iy, iz), b = Box(ref _nodes[n.Left + 1], o, ix, iy, iz);
                    int near = n.Left, far = n.Left + 1;
                    if (b < a) { near = far; far = n.Left; float t = a; a = b; b = t; }
                    if (b < distance) stack[top++] = far;
                    if (a < distance) stack[top++] = near;
                    continue;
                }
                for (int i = n.Left; i < n.Left + n.Count; i++)
                {
                    int k = i * 9;
                    float ex = _t[k + 3], ey = _t[k + 4], ez = _t[k + 5], fx = _t[k + 6], fy = _t[k + 7], fz = _t[k + 8];
                    float px = d.y * fz - d.z * fy, py = d.z * fx - d.x * fz, pz = d.x * fy - d.y * fx, det = ex * px + ey * py + ez * pz;
                    if (det > -1e-14f && det < 1e-14f) continue;
                    float inv = 1f / det, sx = o.x - _t[k], sy = o.y - _t[k + 1], sz = o.z - _t[k + 2], u = (sx * px + sy * py + sz * pz) * inv;
                    if (u < 0f || u > 1f) continue;
                    float qx = sy * ez - sz * ey, qy = sz * ex - sx * ez, qz = sx * ey - sy * ex, v = (d.x * qx + d.y * qy + d.z * qz) * inv;
                    if (v < 0f || u + v > 1f) continue;
                    float t = (fx * qx + fy * qy + fz * qz) * inv;
                    if (t <= 1e-5f || t >= distance) continue;
                    distance = t;
                    hit = _id[i];
                    // Triangles are wound so that cross(b - a, c - a) faces outwards.
                    behind = det < 0f;
                }
            }
            return hit;
        }

        private static float Box(ref Node n, Vector3 o, float ix, float iy, float iz)
        {
            float a = (n.X0 - o.x) * ix, b = (n.X1 - o.x) * ix, near = Math.Min(a, b), far = Math.Max(a, b);
            a = (n.Y0 - o.y) * iy; b = (n.Y1 - o.y) * iy; near = Math.Max(near, Math.Min(a, b)); far = Math.Min(far, Math.Max(a, b));
            a = (n.Z0 - o.z) * iz; b = (n.Z1 - o.z) * iz; near = Math.Max(near, Math.Min(a, b)); far = Math.Min(far, Math.Max(a, b));
            return far >= Math.Max(near, 0f) ? near : float.MaxValue;
        }
    }
}
