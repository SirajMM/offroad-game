using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>One wheel, axis along x, outside towards +x: carcass with ribs, tread of single blocks, rim, studs, hub reduction, brake drum.</summary>
    public static class WheelShape
    {
        private const float R = Plan.WheelRadius, Height = 0.028f;
        private const int Pitches = 17;

        public static void Build(Sculpt s)
        {
            Carcass(s);
            s.Note("carcass");
            if (s.Level < 2) Tread(s); else FarTread(s);
            s.Note("tread");
            Rim(s);
            s.Note("rim");
        }

        // Half of the tyre's section, from the middle of the tread to the bead: (x, distance from the axis).
        private static readonly Vector2[] Section =
        {
            new Vector2(-0.10f, 0.5215f), new Vector2(0f, 0.522f), new Vector2(0.09f, 0.5195f), new Vector2(0.155f, 0.510f), new Vector2(0.1845f, 0.486f), new Vector2(0.193f, 0.440f),
            new Vector2(0.189f, 0.375f), new Vector2(0.172f, 0.318f), new Vector2(0.156f, 0.290f),
        };
        private static readonly Soft Skin1 = new Soft(0.034f, Section);

        /// <summary>From the flat pattern (across, along the tread, up) to the round tyre.</summary>
        private static Vector3 Round(Vector3 p)
        {
            float way = Mathf.Abs(p.x), sign = Mathf.Sign(p.x);
            Vector2 at = Skin1[way + 0.10f], ahead = Skin1[way + 0.102f], along = (ahead - at).Unit();
            var up = new Vector2(-along.y, along.x);
            // Blocks grow little sideways: over the shoulder they end where the tyre is as wide as the vehicle says.
            var q = new Vector2(at.x + up.x * p.z * 0.24f, at.y + up.y * p.z);
            float a = p.y / R;
            return new Vector3(q.x * sign, q.y * Mathf.Cos(a), q.y * Mathf.Sin(a));
        }

        private static void Carcass(Sculpt s)
        {
            s.Skin = Skin.Tyre;
            var line = new Line();
            void Add(float x, float r, float nx, float nr) => line.Add(new Vector2(x, r), new Vector2(nx, nr).Unit());
            // Both sides with raised rings; the outline runs along +x so that it faces outwards.
            var half = new List<(Vector2 p, Vector2 n)>();
            int steps = s.Level == 0 ? 8 : s.Level == 1 ? 6 : 3;
            float end = Skin1.Length;
            for (int i = 0; i <= steps; i++)
            {
                float t = Mathf.Lerp(0.10f, end - 0.001f, Mathf.Pow(i / (float)steps, 0.8f));
                Vector2 p = Skin1[t], d = (Skin1[t + 0.002f] - Skin1[t - 0.002f]).Unit();
                half.Add((p, new Vector2(-d.y, d.x)));
            }
            for (int i = half.Count - 1; i > 0; i--) Add(-half[i].p.x, half[i].p.y, -half[i].n.x, half[i].n.y);
            foreach ((Vector2 p, Vector2 n) in half) Add(p.x, p.y, n.x, n.y);
            s.Home().Spin(line, 0f, 360f, s.Level == 0 ? 34 : s.Level == 1 ? 20 : 12);
            if (s.Level > 1) return;
            // Rings on the side wall: rim protector and two lines where size and maker would stand.
            foreach (float side in new[] { 1f, -1f })
            foreach (Vector3 ring in new[] { new Vector3(0.452f, 0.006f, 0.004f), new Vector3(0.326f, 0.010f, 0.006f) })
            {
                if (side < 0f || (ring.z < 0.005f && s.Level > 0)) continue;
                float x = SideAt(ring.x);
                var rib = new Line();
                rib.Add(new Vector2(side * (x - 0.004f), ring.x + ring.y + ring.z), new Vector2(side * 0.5f, 0.85f));
                rib.Add(new Vector2(side * (x + ring.z), ring.x + ring.y), new Vector2(side, 0.3f).Unit());
                rib.Add(new Vector2(side * (x + ring.z), ring.x - ring.y), new Vector2(side, -0.3f).Unit());
                rib.Add(new Vector2(side * (x - 0.004f), ring.x - ring.y - ring.z), new Vector2(side * 0.5f, -0.85f));
                s.Spin(rib, 0f, 360f, s.Level == 0 ? 34 : 20);
            }
            if (s.Level > 0) return;
            // Short ribs between the rings, in groups, as grip for the side wall.
            for (int i = 0; i < 40; i++)
            {
                if (i % 10 > 6) continue;
                Quaternion turn = Quaternion.Euler(i * 9f, 0f, 0f);
                s.Place(turn * new Vector3(SideAt(0.424f) + 0.001f, 0.424f, 0f), turn).Box(0.006f, 0.040f, 0.012f, 0f);
            }
        }

        private static float SideAt(float radius)
        {
            for (float t = 0.30f; t < Skin1.Length; t += 0.002f) if (Skin1[t].y <= radius) return Skin1[t].x;
            return Section[Section.Length - 1].x;
        }

        private static Line Block(int level, float shift, params float[] xy)
        {
            var corners = new Vector3[xy.Length / 2];
            for (int i = 0; i < corners.Length; i++) corners[i] = new Vector3(xy[i * 2], xy[i * 2 + 1] + shift, 0f);
            return Line.Of(2, true, corners);
        }

        private static void Tread(Sculpt s)
        {
            s.Skin = Skin.Tyre;
            s.Bend = Round;
            s.Home();
            float pitch = 2f * Mathf.PI * R / Pitches;
            float[] shoulder = s.Level == 0 ? new[] { 0.160f, 0.192f } : new[] { 0.175f };
            void Lug(float height, Line outline, float[] xs, bool plain = false)
            {
                // The foot of a block is wider than its head.
                Func<Vector3, Vector3> round = Round;
                outline.Bounds(out Vector2 low, out Vector2 high);
                Vector2 middle = (low + high) * 0.5f;
                s.Bend = p =>
                {
                    float foot = Mathf.Clamp01(0.5f - p.z / height) * 0.10f;
                    return round(new Vector3(p.x + (p.x - middle.x) * foot * 0.6f, p.y + (p.y - middle.y) * foot, p.z + height * 0.5f - 0.001f));
                };
                s.Plate(outline, height, s.Level == 0 && !plain ? 0.0045f : 0f, null, xs, null, false);
            }
            for (int i = 0; i < Pitches; i++)
            for (int k = 0; k < 2; k++)
            {
                float m = k == 0 ? 1f : -1f, shift = (i + (k == 0 ? 0f : 0.5f)) * pitch;
                float[] Mirror(float[] p) { if (m > 0f) return p; var q = (float[])p.Clone(); for (int j = 0; j < q.Length; j += 2) q[j] = -q[j]; return q; }
                float[] cut = m > 0f ? shoulder : Array.ConvertAll(shoulder, x => -x);
                // Long arm that runs over the shoulder, its foot stepped.
                Lug(Height, Block(s.Level, shift, Mirror(new[] { 0.082f, -0.004f, 0.128f, -0.044f, 0.226f, -0.046f, 0.226f, 0.012f, 0.150f, 0.014f, 0.140f, 0.030f, 0.098f, 0.034f })), cut);
                // Short shoulder block in the gap.
                Lug(Height, Block(s.Level, shift + pitch * 0.5f, Mirror(new[] { 0.120f, -0.024f, 0.206f, -0.034f, 0.206f, 0.016f, 0.132f, 0.022f })), cut, true);
                // Middle: two arrow-shaped blocks that lock into those of the other side.
                Lug(Height + 0.0008f, Block(s.Level, shift, Mirror(new[] { -0.018f, 0.030f, 0.006f, -0.028f, 0.066f, -0.062f, 0.078f, -0.026f, 0.066f, 0.004f, 0.020f, 0.052f })), null);
                if (s.Level > 0) continue;
                Lug(Height + 0.0005f, Block(s.Level, shift + pitch * 0.5f, Mirror(new[] { 0.040f, 0.012f, 0.058f, -0.030f, 0.106f, -0.044f, 0.104f, 0.006f, 0.066f, 0.036f })), null, true);
                if (s.Level > 0 || m < 0f || i % 2 == 1) continue;
                // Low claw on the side wall below the long arm.
                Lug(0.010f, Block(s.Level, shift, Mirror(new[] { 0.236f, -0.034f, 0.268f, -0.026f, 0.268f, 0.000f, 0.236f, 0.004f })), null);
            }
            s.Bend = null;
        }

        /// <summary>From far away the tread is a row of teeth.</summary>
        private static void FarTread(Sculpt s)
        {
            s.Skin = Skin.Tyre;
            s.Least = 0f;
            for (int i = 0; i < 11; i++)
            foreach (float side in new[] { 1f, -1f })
            {
                Quaternion turn = Quaternion.Euler((i + (side > 0f ? 0f : 0.5f)) * 360f / 11f, 0f, 0f);
                s.Place(turn * new Vector3(side * 0.10f, 0.530f, 0f), turn * Quaternion.Euler(0f, side * 20f, 0f)).Box(0.18f, 0.038f, 0.095f, 0f);
            }
            s.Least = 1f;
        }

        private static void Rim(Sculpt s)
        {
            int round = s.Level == 0 ? 26 : s.Level == 1 ? 16 : 10;
            Vector3 V(float x, float r, float bend = 0f) => new Vector3(x, r, bend);
            s.Skin = Skin.Black;
            // Outer flange, bolted lock ring and the well behind it. Lines run against +x, so that they face the axis.
            s.Home().Spin(Line.Of(s.Level, false, V(0.150f, 0.292f), V(0.166f, 0.296f, 0.004f), V(0.172f, 0.284f, 0.004f), V(0.168f, 0.262f), V(0.158f, 0.252f), V(0.120f, 0.246f, 0.01f), V(0.060f, 0.238f), V(0.030f, 0.236f)), 0f, 360f, round);
            s.Spin(Line.Of(s.Level, false, V(0.030f, 0.236f), V(-0.060f, 0.240f), V(-0.158f, 0.254f, 0.004f), V(-0.170f, 0.284f), V(-0.166f, 0.296f), V(-0.150f, 0.292f)), 0f, 360f, round);
            if (s.Level < 2)
            {
                s.Skin = Skin.Zinc;
                s.Bolts(new Vector3(0.169f, 0f, 0f), Vector3.right, 0.273f, 18, 0.0065f);
                s.Skin = Skin.Black;
            }
            // Disc with eight holes, dished towards the studs.
            var holes = new List<Line>();
            if (s.Level < 2) for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Mathf.PI / 4f; holes.Add(Line.Circle(1, 0.026f, Mathf.Cos(a) * 0.199f, Mathf.Sin(a) * 0.199f, s.Level == 0 ? 8 : 5)); }
            holes.Add(Line.Circle(s.Level, 0.162f, 0f, 0f, round));
            s.Bend = p => new Vector3(0.040f + p.z, p.x, p.y);
            s.Plate(Line.Circle(s.Level, 0.238f, 0f, 0f, round), 0.012f, 0.002f, holes, null, null, false, true);
            s.Bend = null;
            s.Home().Spin(Line.Of(s.Level, false, V(0.085f, 0.110f), V(0.085f, 0.136f, 0.02f), V(0.046f, 0.166f)).Flipped(), 0f, 360f, round);
            // Studs with nuts, hub reduction with its cover.
            s.Skin = Skin.Zinc;
            s.Bolts(new Vector3(0.087f, 0f, 0f), Vector3.right, 0.150f, 10, 0.0135f);
            if (s.Level == 0)
                for (int i = 0; i < 10; i++) { Quaternion turn = Quaternion.Euler(i * 36f, 0f, 0f); Vector3 at = turn * new Vector3(0f, 0.150f, 0f); s.Bolt(at + Vector3.right * 0.098f, Vector3.right, 0.0085f); }
            s.Skin = Skin.Iron;
            s.Home().Spin(Line.Of(s.Level, false, V(0.02f, 0.122f), V(0.105f, 0.122f, 0.006f), V(0.112f, 0.112f), V(0.160f, 0.106f, 0.010f), V(0.168f, 0.090f), V(0.176f, 0.088f), V(0.180f, 0.060f), V(0.192f, 0.052f, 0.006f), V(0.196f, 0f)), 0f, 360f, s.Level == 0 ? 20 : s.Level == 1 ? 12 : 8);
            if (s.Level == 0)
            {
                for (int i = 0; i < 12; i++) { Quaternion turn = Quaternion.Euler(i * 30f + 15f, 0f, 0f); s.Place(turn * new Vector3(0.136f, 0.112f, 0f), turn).Box(0.044f, 0.014f, 0.010f, 0.003f); }
                s.Skin = Skin.Zinc;
                s.Bolts(new Vector3(0.174f, 0f, 0f), Vector3.right, 0.076f, 8, 0.0065f);
                s.Bolt(new Vector3(0.194f, 0f, 0f), Vector3.right, 0.014f);
            }
            // Brake drum with cooling ribs, seen from inside.
            s.Skin = Skin.Iron;
            s.Home().Spin(Line.Of(s.Level, false, V(-0.130f, 0.050f), V(-0.130f, 0.212f), V(-0.112f, 0.214f), V(-0.108f, 0.206f), V(-0.040f, 0.204f), V(0.010f, 0.170f), V(0.030f, 0.110f)), 0f, 360f, s.Level == 0 ? 18 : s.Level == 1 ? 12 : 8);
        }
    }
}
