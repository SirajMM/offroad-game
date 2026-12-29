using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>The rays of <see cref="Bake"/>, compiled with Burst: a picture takes seconds instead of minutes.</summary>
    public static class RayJobs
    {
        private struct Rays
        {
            [ReadOnly] public NativeArray<RayTree.Node> Nodes;
            [ReadOnly] public NativeArray<float> T;
            [ReadOnly] public NativeArray<Vector3> Ways;

            public bool Hit(Vector3 o, Vector3 d, float reach, out float distance, out bool behind)
            {
                distance = reach;
                behind = false;
                bool hit = false;
                float ix = 1f / (Math.Abs(d.x) < 1e-9f ? 1e-9f : d.x), iy = 1f / (Math.Abs(d.y) < 1e-9f ? 1e-9f : d.y), iz = 1f / (Math.Abs(d.z) < 1e-9f ? 1e-9f : d.z);
                Span<int> stack = stackalloc int[64];
                int top = 0;
                stack[top++] = 0;
                while (top > 0)
                {
                    RayTree.Node n = Nodes[stack[--top]];
                    if (Box(n, o, ix, iy, iz) >= distance) continue;
                    if (n.Count == 0)
                    {
                        float a = Box(Nodes[n.Left], o, ix, iy, iz), b = Box(Nodes[n.Left + 1], o, ix, iy, iz);
                        int near = n.Left, far = n.Left + 1;
                        if (b < a) { near = far; far = n.Left; float t = a; a = b; b = t; }
                        if (b < distance) stack[top++] = far;
                        if (a < distance) stack[top++] = near;
                        continue;
                    }
                    for (int k = n.Left * 9; k < (n.Left + n.Count) * 9; k += 9)
                    {
                        float ex = T[k + 3], ey = T[k + 4], ez = T[k + 5], fx = T[k + 6], fy = T[k + 7], fz = T[k + 8];
                        float px = d.y * fz - d.z * fy, py = d.z * fx - d.x * fz, pz = d.x * fy - d.y * fx, det = ex * px + ey * py + ez * pz;
                        if (det > -1e-14f && det < 1e-14f) continue;
                        float inv = 1f / det, sx = o.x - T[k], sy = o.y - T[k + 1], sz = o.z - T[k + 2], u = (sx * px + sy * py + sz * pz) * inv;
                        if (u < 0f || u > 1f) continue;
                        float qx = sy * ez - sz * ey, qy = sz * ex - sx * ez, qz = sx * ey - sy * ex, v = (d.x * qx + d.y * qy + d.z * qz) * inv;
                        if (v < 0f || u + v > 1f) continue;
                        float t = (fx * qx + fy * qy + fz * qz) * inv;
                        if (t <= 1e-5f || t >= distance) continue;
                        distance = t;
                        hit = true;
                        behind = det < 0f;
                    }
                }
                return hit;
            }

            private static float Box(in RayTree.Node n, Vector3 o, float ix, float iy, float iz)
            {
                float a = (n.X0 - o.x) * ix, b = (n.X1 - o.x) * ix, near = Math.Min(a, b), far = Math.Max(a, b);
                a = (n.Y0 - o.y) * iy; b = (n.Y1 - o.y) * iy; near = Math.Max(near, Math.Min(a, b)); far = Math.Min(far, Math.Max(a, b));
                a = (n.Z0 - o.z) * iz; b = (n.Z1 - o.z) * iz; near = Math.Max(near, Math.Min(a, b)); far = Math.Min(far, Math.Max(a, b));
                return far >= Math.Max(near, 0f) ? near : float.MaxValue;
            }

            public void Dispose() { Nodes.Dispose(); T.Dispose(); Ways.Dispose(); }
        }

        private static Rays Make(RayTree tree, Vector3[] ways) => new Rays
        {
            Nodes = new NativeArray<RayTree.Node>(tree.Nodes, Allocator.TempJob),
            T = new NativeArray<float>(tree.Triangles, Allocator.TempJob),
            Ways = new NativeArray<Vector3>(ways, Allocator.TempJob),
        };

        [BurstCompile(CompileSynchronously = true)]
        private struct LookJob : IJobParallelFor
        {
            public Rays Rays;
            [ReadOnly] public NativeArray<Vector3> P, N;
            [ReadOnly] public NativeArray<float> Spin;
            [WriteOnly] public NativeArray<Vector3> Result;

            public void Execute(int i)
            {
                Vector3 p = P[i], n = N[i];
                Bake.Basis(n, out Vector3 u, out Vector3 v);
                float cs = Mathf.Cos(Spin[i]), sn = Mathf.Sin(Spin[i]), dark = 0f, near = 0f, leak = 0f;
                Vector3 o = p + n * 0.0015f;
                int count = Rays.Ways.Length;
                for (int r = 0; r < count; r++)
                {
                    Vector3 w = Rays.Ways[r];
                    float x = w.x * cs - w.y * sn, y = w.x * sn + w.y * cs;
                    if (!Rays.Hit(o, u * x + v * y + n * w.z, 5f, out float far, out bool _)) continue;
                    dark += Bake.Dark(far);
                    near += Bake.Near(far);
                }
                if (Mathf.Abs(n.y) < 0.55f)
                {
                    Vector3 along = (Vector3.up - n * n.y).normalized;
                    if (Rays.Hit(p + n * 0.007f, along, 0.55f, out float above, out bool _)) leak = 1f - above / 0.55f;
                }
                Result[i] = new Vector3(1f - dark / count, near / count, leak);
            }
        }

        /// <summary>For each point: how open it is, how deep in a corner, how much water runs down to it.</summary>
        public static Vector3[] Look(RayTree tree, Vector3[] ways, Vector3[] p, Vector3[] n, float[] spin)
        {
            Rays rays = Make(tree, ways);
            var job = new LookJob { Rays = rays, P = new NativeArray<Vector3>(p, Allocator.TempJob), N = new NativeArray<Vector3>(n, Allocator.TempJob), Spin = new NativeArray<float>(spin, Allocator.TempJob), Result = new NativeArray<Vector3>(p.Length, Allocator.TempJob) };
            job.Schedule(p.Length, 256).Complete();
            Vector3[] result = job.Result.ToArray();
            job.P.Dispose(); job.N.Dispose(); job.Spin.Dispose(); job.Result.Dispose();
            rays.Dispose();
            return result;
        }

        [BurstCompile(CompileSynchronously = true)]
        private struct SeenJob : IJobParallelFor
        {
            public Rays Rays;
            [ReadOnly] public NativeArray<Vector3> Corners;
            public float Room;
            [WriteOnly] public NativeArray<bool> Seen;

            public void Execute(int i)
            {
                Vector3 a = Corners[i * 3], b = Corners[i * 3 + 1], c = Corners[i * 3 + 2], n = Vector3.Cross(b - a, c - a).normalized;
                Bake.Basis(n, out Vector3 u, out Vector3 v);
                int spots = Bake.Spots(a, b, c), count = Rays.Ways.Length;
                for (int k = 0; k < spots; k++)
                {
                    Vector3 p = Bake.Spot(a, b, c, k) + n * 0.0006f;
                    for (int r = 0; r < count; r++)
                    {
                        Vector3 way = Rays.Ways[(r * 17 + k * 5) % count];
                        bool hit = Rays.Hit(p, u * way.x + v * way.y + n * way.z, 40f, out float far, out bool behind);
                        if (hit && (far <= Room || behind)) continue;
                        Seen[i] = true;
                        return;
                    }
                }
                Seen[i] = false;
            }
        }

        /// <summary>Which triangles anybody can see: from some place on them a ray gets further than the room given.</summary>
        public static bool[] Seen(RayTree tree, Vector3[] ways, Vector3[] corners, float room)
        {
            Rays rays = Make(tree, ways);
            var job = new SeenJob { Rays = rays, Corners = new NativeArray<Vector3>(corners, Allocator.TempJob), Room = room, Seen = new NativeArray<bool>(corners.Length / 3, Allocator.TempJob) };
            job.Schedule(corners.Length / 3, 32).Complete();
            bool[] result = job.Seen.ToArray();
            job.Corners.Dispose(); job.Seen.Dispose();
            rays.Dispose();
            return result;
        }
    }
}
