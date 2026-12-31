using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    public enum Ground { Earth, Gravel, Rock, Sand, WetEarth }

    /// <summary>A soft patch on a route, as a distance along it.</summary>
    public struct MudHole
    {
        public float At, Length;
        public bool Deep;
        public MudHole(float at, float length, bool deep) { At = at; Length = length; Deep = deep; }
    }

    /// <summary>A level, wider part of a road where a truck can stop. Side is 1 for the right, -1 for the left.</summary>
    public struct LayBy
    {
        public const float Wider = 5.5f, Taper = 9f; // m
        public float At, Length;
        public int Side;
        public LayBy(float at, float length, int side) { At = at; Length = length; Side = side; }
    }

    /// <summary>A driving route: a smooth line over the land, with its own height so the ground can be cut to it.</summary>
    public class Route
    {
        public const float Step = 2f; // m between points

        /// <summary>Written in saved games and never shown. Do not change it.</summary>
        public string Id;
        public string Name, Note;
        /// <summary>Width of the level part, m. The truck is 2.5 m wide.</summary>
        public float Width = 4f;
        public const float SnowGrade = 0.09f;
        public float MaxGrade = 0.16f;
        /// <summary>Steepness of the bank above and below the road, rise over run.</summary>
        public float CutSlope = 1.3f, FillSlope = 0.8f;
        /// <summary>Height of bumps on the road, m.</summary>
        public float Roughness = 0.04f;
        public Ground Ground = Ground.Earth;
        /// <summary>Its ends lie on the land as it is, instead of on the flat field at height 0. No road of the game has it.</summary>
        public bool FreeEnds;
        /// <summary>The truck pulls a loaded trailer up here. An empty one it pulls up everywhere. Measured by driving, see docs/plans/trailer-delivery.md.</summary>
        public bool UpWithTrailer = true;
        public MudHole[] Mud = Array.Empty<MudHole>();
        public LayBy[] Stops = Array.Empty<LayBy>();

        /// <summary>From the middle to the edge of the level part, on the side of <paramref name="offset"/>.</summary>
        public float Half(float along, float offset)
        {
            float half = Width * 0.5f;
            foreach (LayBy stop in Stops)
            {
                if (offset * stop.Side <= 0f) continue;
                float t = Mathx.Clamp01((stop.Length * 0.5f + LayBy.Taper - MathF.Abs(along - stop.At)) / LayBy.Taper);
                half += LayBy.Wider * t * t * (3f - 2f * t);
            }
            return half;
        }

        public float[] X, Z, Y;
        public int Count => X.Length;
        public float Length => (Count - 1) * Step;

        /// <param name="corners">x, z pairs the line passes through.</param>
        public Route(string name, string note, float[] corners)
        {
            Name = name;
            Note = note;
            Trace(corners);
        }

        /// <summary>A smooth curve through the corners, then points at even distances.</summary>
        private void Trace(float[] c)
        {
            int n = c.Length / 2;
            var fine = new List<(float x, float z)>();
            for (int i = 0; i < n - 1; i++)
            {
                int a = Math.Max(0, i - 1), d = Math.Min(n - 1, i + 2);
                for (int s = 0; s < 40; s++)
                {
                    float t = s / 40f;
                    fine.Add((Curve(c[a * 2], c[i * 2], c[i * 2 + 2], c[d * 2], t), Curve(c[a * 2 + 1], c[i * 2 + 1], c[i * 2 + 3], c[d * 2 + 1], t)));
                }
            }
            fine.Add((c[n * 2 - 2], c[n * 2 - 1]));

            var x = new List<float> { fine[0].x };
            var z = new List<float> { fine[0].z };
            float left = Step;
            for (int i = 1; i < fine.Count; i++)
            {
                float px = fine[i - 1].x, pz = fine[i - 1].z, dx = fine[i].x - px, dz = fine[i].z - pz;
                float part = MathF.Sqrt(dx * dx + dz * dz), done = 0f;
                while (part - done >= left)
                {
                    done += left;
                    x.Add(px + dx * done / part);
                    z.Add(pz + dz * done / part);
                    left = Step;
                }
                left -= part - done;
            }
            X = x.ToArray();
            Z = z.ToArray();
            Y = new float[X.Length];
        }

        private static float Curve(float a, float b, float c, float d, float t)
            => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        /// <summary>Point and direction at a distance along the route.</summary>
        public void Sample(float along, out float x, out float y, out float z, out float dx, out float dz)
        {
            float f = Mathx.Clamp(along / Step, 0f, Count - 1.001f);
            int i = (int)f;
            float t = f - i;
            x = X[i] + (X[i + 1] - X[i]) * t;
            y = Y[i] + (Y[i + 1] - Y[i]) * t;
            z = Z[i] + (Z[i + 1] - Z[i]) * t;
            dx = (X[i + 1] - X[i]) / Step;
            dz = (Z[i + 1] - Z[i]) / Step;
        }

        /// <summary>Radius of the sharpest bend, m.</summary>
        public float SharpestBend()
        {
            float sharpest = float.MaxValue;
            for (int i = 2; i < Count - 2; i++)
            {
                float ax = X[i] - X[i - 2], az = Z[i] - Z[i - 2], bx = X[i + 2] - X[i], bz = Z[i + 2] - Z[i];
                float turn = MathF.Abs(MathF.Atan2(ax * bz - az * bx, ax * bx + az * bz));
                if (turn > 1e-4f) sharpest = MathF.Min(sharpest, 2f * Step / turn);
            }
            return sharpest;
        }

        public float SteepestGrade()
        {
            float steepest = 0f;
            for (int i = 1; i < Count; i++) steepest = MathF.Max(steepest, MathF.Abs(Y[i] - Y[i - 1]) / Step);
            return steepest;
        }

        public float HighestPoint()
        {
            float top = 0f;
            foreach (float y in Y) top = MathF.Max(top, y);
            return top;
        }

        /// <summary>
        /// Height of the road: follows the land, evened out, level across mud, never steeper than allowed.
        /// Both ends are at height 0, unless they are free. Where snow lies the road is laid out gentler, because packed snow (grip 0.20)
        /// cannot hold a truck without chains on more than about 12 %.
        /// </summary>
        public void Grade(Func<float, float, float> land, Func<float, float, float, float> snow)
        {
            int n = Count;
            var raw = new float[n];
            for (int i = 0; i < n; i++) raw[i] = land(X[i], Z[i]);
            int start = 0, end = n - 1; // on the flat field or just outside it
            while (start < n - 1 && raw[start + 1] < 0.3f) start++;
            while (end > 0 && raw[end - 1] < 0.3f) end--;
            for (int pass = 0; pass < 3; pass++) raw = Even(raw, 5);
            for (int pass = 0; pass < 40; pass++)
            {
                foreach (MudHole hole in Mud) Flatten(hole.At, hole.Length);
                foreach (LayBy stop in Stops) Flatten(stop.At, stop.Length);
                void Flatten(float at, float length)
                {
                    int from = Math.Max(1, (int)((at - length * 0.5f) / Step) - 2), to = Math.Min(n - 2, (int)((at + length * 0.5f) / Step) + 3);
                    float sum = 0f;
                    for (int i = from; i <= to; i++) sum += raw[i];
                    for (int i = from; i <= to; i++) raw[i] = sum / (to - from + 1);
                }
                // Judged at the neighbour, whose height is already settled in this pass.
                float Most(int from) => (snow(X[from], raw[from], Z[from]) > 0f ? MathF.Min(MaxGrade, SnowGrade) : MaxGrade) * 0.9f * Step;
                Level();
                for (int i = 1; i < n; i++) { float most = Most(i - 1); raw[i] = Mathx.Clamp(raw[i], raw[i - 1] - most, raw[i - 1] + most); }
                Level();
                for (int i = n - 2; i >= 0; i--) { float most = Most(i + 1); raw[i] = Mathx.Clamp(raw[i], raw[i + 1] - most, raw[i + 1] + most); }
                Level();
            }
            Y = raw;

            void Level()
            {
                if (FreeEnds) return;
                for (int i = 0; i <= start; i++) raw[i] = 0f;
                for (int i = end; i < n; i++) raw[i] = 0f;
            }
        }

        private static float[] Even(float[] v, int reach)
        {
            var result = new float[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float sum = 0f;
                int count = 0;
                for (int j = Math.Max(0, i - reach); j <= Math.Min(v.Length - 1, i + reach); j++, count++) sum += v[j];
                result[i] = sum / count;
            }
            return result;
        }
    }
}
