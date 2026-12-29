using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>One wheel, axis along x, outside towards +x: carcass with ribs, tread of single blocks, rim, studs, hub reduction, brake drum.</summary>
    public static class WheelShape
    {
        private const float R = Plan.WheelRadius, Height = 0.028f;
        private const int Pitches = 16;

        public static void Build(Sculpt s)
        {
            if (s.Level >= 2) { Far(s); s.Note("wheel, far"); return; }
            Carcass(s);
            s.Note("carcass");
            Tread(s);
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
            // A row at this distance from the axis, lifted off the plain side wall, its face tilted towards the axis (below 0) or the tread.
            void Row(float side, float radius, float lift = 0f, float tilt = 0f)
            {
                float t = At(radius);
                Vector2 p = Skin1[t], d = (Skin1[t + 0.002f] - Skin1[t - 0.002f]).Unit(), n = new Vector2(-d.y, d.x);
                p += n * lift;
                n = (n + d * -tilt).Unit();
                line.Add(new Vector2(p.x * side, p.y), new Vector2(n.x * side, n.y));
            }
            // Runs along +x, so that it faces outwards. What looks at the frame is plain; outside there are the rib that guards the rim and a step.
            if (s.Level == 0) foreach (float r in new[] { 0.291f, 0.370f, 0.450f }) Row(-1f, r);
            else foreach (float r in new[] { 0.291f, 0.430f }) Row(-1f, r);
            Row(-1f, 0.509f);
            // The crown under the blocks; without it one looks through between them.
            foreach (float x in s.Level == 0 ? new[] { -0.09f, 0f, 0.09f } : new[] { 0f }) line.Add(Skin1[Mathf.Abs(x) + 0.10f] + new Vector2(x < 0f ? x * 2f : 0f, 0f), new Vector2(x * 0.3f, 1f).Unit());
            Row(1f, 0.509f);
            if (s.Level == 0)
            {
                Row(1f, 0.470f); Row(1f, 0.464f, 0.0050f, 0.7f); Row(1f, 0.448f, 0.0050f, -0.7f); Row(1f, 0.442f);
                Row(1f, 0.395f); Row(1f, 0.345f); Row(1f, 0.339f, 0.0055f, 0.7f); Row(1f, 0.306f, 0.0065f, -0.3f); Row(1f, 0.291f, 0f, -0.8f);
            }
            else { Row(1f, 0.460f, 0.003f); Row(1f, 0.380f); Row(1f, 0.330f, 0.005f); Row(1f, 0.291f, 0f, -0.8f); }
            s.Home().Spin(line, 0f, 360f, s.Level == 0 ? 30 : 18);
            if (s.Level > 0) return;
            // Ribs in four groups give grip in ruts; between two of them stands the size, as on any tyre: width, height in per cent, inches of the rim.
            for (int i = 0; i < 40; i++)
            {
                if (i % 10 > 4) continue;
                Quaternion turn = Quaternion.Euler(i * 9f + 27f, 0f, 0f);
                s.Place(turn * new Vector3(SideAt(0.419f) + 0.0015f, 0.419f, 0f), turn).Box(0.007f, 0.036f, 0.013f, 0f);
            }
            foreach (float at in new[] { 0f, Mathf.PI })
            {
                s.Bend = p => { float r = 0.372f + p.y, a = at + p.x / 0.372f; return new Vector3(SideAt(r) + 0.0024f + p.z, r * Mathf.Cos(a), r * Mathf.Sin(a)); };
                Marks.Text(s, Vector3.zero, "400/70 R21", 0.0165f);
            }
            s.Bend = null;
        }

        /// <summary>Way along the section at which it is this far from the axis.</summary>
        private static float At(float radius)
        {
            float low = 0.10f, high = Skin1.Length;
            for (int i = 0; i < 24; i++) { float middle = (low + high) * 0.5f; if (Skin1[middle].y > radius) low = middle; else high = middle; }
            return low;
        }

        private static float SideAt(float radius) => Skin1[At(radius)].x;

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
            bool fine = s.Level == 0;
            float least = s.Least;
            s.Least = 0f; // small, but there are many, and together they are the tread
            void Lug(float height, Line outline, float[] xs, bool plain = false)
            {
                // The foot of a block is wider than its head.
                Func<Vector3, Vector3> round = Round;
                outline.Bounds(out Vector2 low, out Vector2 high);
                Vector2 middle = (low + high) * 0.5f;
                s.Bend = p =>
                {
                    float foot = Mathf.Clamp01(0.5f - p.z / height) * 0.10f;
                    return round(new Vector3(p.x + (p.x - middle.x) * foot * 0.6f, p.y + (p.y - middle.y) * foot, p.z + height * 0.5f - (fine ? 0.001f : 0.004f)));
                };
                s.Plate(outline, height, fine && !plain ? 0.0045f : 0f, null, xs, null, false);
            }
            for (int i = 0; i < Pitches; i++)
            for (int k = 0; k < 2; k++)
            {
                float m = k == 0 ? 1f : -1f, shift = (i + (k == 0 ? 0f : 0.5f)) * pitch;
                float[] Mirror(params float[] p) { if (m > 0f) return p; var q = (float[])p.Clone(); for (int j = 0; j < q.Length; j += 2) q[j] = -q[j]; return q; }
                float[] Cut(params float[] x) => m > 0f ? x : Array.ConvertAll(x, v => -v);
                if (!fine)
                {
                    // Seen from 17 m on: three blocks of the same outline, without the steps in their sides.
                    Lug(Height, Block(1, shift, Mirror(0.084f, 0.012f, 0.128f, -0.044f, 0.226f, -0.046f, 0.226f, 0.012f, 0.146f, 0.024f)), Cut(0.176f));
                    Lug(Height, Block(1, shift + pitch * 0.5f, Mirror(0.122f, -0.024f, 0.206f, -0.034f, 0.206f, 0.016f, 0.132f, 0.022f)), null);
                    Lug(Height + 0.0008f, Block(1, shift, Mirror(-0.014f, 0.022f, 0.022f, -0.040f, 0.074f, -0.044f, 0.026f, 0.044f)), null);
                    continue;
                }
                // Long arm that runs over the shoulder, its foot stepped.
                Lug(Height, Block(0, shift, Mirror(0.082f, -0.004f, 0.128f, -0.044f, 0.226f, -0.046f, 0.226f, 0.012f, 0.150f, 0.014f, 0.140f, 0.030f, 0.098f, 0.034f)), Cut(0.160f, 0.192f));
                // Short shoulder block in the gap.
                Lug(Height, Block(0, shift + pitch * 0.5f, Mirror(0.120f, -0.024f, 0.206f, -0.034f, 0.206f, 0.016f, 0.132f, 0.022f)), Cut(0.176f), true);
                // Middle: two arrow-shaped blocks that lock into those of the other side.
                Lug(Height + 0.0008f, Block(0, shift, Mirror(-0.018f, 0.030f, 0.006f, -0.028f, 0.066f, -0.062f, 0.078f, -0.026f, 0.066f, 0.004f, 0.020f, 0.052f)), null);
                Lug(Height + 0.0005f, Block(0, shift + pitch * 0.5f, Mirror(0.040f, 0.012f, 0.058f, -0.030f, 0.106f, -0.044f, 0.104f, 0.006f, 0.066f, 0.036f)), null, true);
                // Fine cuts across the heads: they shed water, and up close they tell rubber from stone.
                s.Skin = Skin.Slit;
                s.Bend = p => Round(new Vector3(p.x, p.y, p.z + Height + 0.0005f));
                s.Plate(Block(0, shift, Mirror(0.012f, 0.006f, 0.014f, 0.0035f, 0.063f, -0.0185f, 0.061f, -0.016f)), 0.0004f, 0f, null, null, null, false, false);
                s.Plate(Block(0, shift, Mirror(0.112f, 0.001f, 0.112f, -0.002f, 0.158f, -0.018f, 0.158f, -0.015f)), 0.0004f, 0f, null, null, null, false, false);
                s.Skin = Skin.Tyre;
            }
            s.Bend = null;
            s.Least = least;
        }

        /// <summary>
        /// From 56 m on: one skin whose shoulders go in and out, so that the outline is notched like the real tread, and a dished disc. Loose
        /// teeth on a smooth tyre look like a gear wheel.
        /// </summary>
        private static void Far(Sculpt s)
        {
            int n = s.Level == 2 ? 22 : 12;
            s.Skin = Skin.Tyre;
            Vector3 On(float x, float r, int k) { float a = k * Mathf.PI * 2f / n; return new Vector3(x, r * Mathf.Cos(a), r * Mathf.Sin(a)); }
            // Radius of the tread: high on a block, low in a gap; the two sides are half a block apart.
            float High(float side, int k) => s.Level == 3 ? 0.549f : ((k + (side < 0f ? 1 : 0)) & 1) == 0 ? 0.549f : 0.520f;
            foreach (float side in new[] { 1f, -1f })
            {
                float foot = s.Level == 2 ? 0.292f : 0.300f;
                if (s.Level == 2) s.Home().Net((i, k) => i == 0 ? On(side * 0.152f, foot, k) : i == 1 ? On(side * 0.196f, 0.430f, k) : On(side * 0.176f, High(side, k) - 0.020f, k), 3, n, p => new Vector3(side, p.y * 0.9f * Mathf.Clamp01(p.y * p.y + p.z * p.z), p.z * 0.9f * Mathf.Clamp01(p.y * p.y + p.z * p.z)));
                else s.Home().Net((i, k) => i == 0 ? On(side * 0.170f, foot, k) : On(side * 0.190f, 0.535f, k), 2, n, p => new Vector3(side, p.y * 0.4f, p.z * 0.4f));
            }
            // The tread has corners of its own, so that the shoulder is an edge; its gaps are dark.
            for (int k = 0; k < n; k++)
                foreach (float side in new[] { 1f, -1f })
                {
                    s.Skin = s.Level == 2 && ((k + (side < 0f ? 1 : 0)) & 1) == 0 ? Skin.Slit : Skin.Tyre;
                    float from = side * (s.Level == 2 ? 0.176f : 0.190f);
                    int here = k;
                    if (s.Level == 2) s.Net4(On(from, High(side, here) - 0.020f, here), On(0f, 0.549f, here), On(0f, 0.549f, here + 1), On(from, High(side, here + 1) - 0.020f, here + 1), p => new Vector3(0f, p.y, p.z));
                    else if (side > 0f) s.Net4(On(from, 0.535f, here), On(-from, 0.535f, here), On(-from, 0.535f, here + 1), On(from, 0.535f, here + 1), p => new Vector3(0f, p.y, p.z));
                }
            float least = s.Least;
            s.Least = 0f;
            Vector3 V(float x, float r) => new Vector3(x, r, 0f);
            s.Skin = Skin.Black;
            // Fewer sides than the tyre, so its rim starts a little under the rubber and leaves no gap.
            if (s.Level == 2)
            {
                s.Spin(Line.Of(2, false, V(0.156f, 0.307f), V(0.052f, 0.240f), V(0.046f, 0.160f)), 0f, 360f, 11);
                s.Skin = Skin.Iron;
                s.Spin(Line.Of(2, false, V(0.196f, 0f), V(0.180f, 0.080f), V(0.100f, 0.122f), V(0.046f, 0.172f)).Flipped(), 0f, 360f, 8);
                s.Spin(Line.Of(2, false, V(-0.150f, 0.316f), V(-0.110f, 0.200f), V(-0.120f, 0f)).Flipped(), 0f, 360f, 8);
            }
            else
            {
                s.Spin(Line.Of(3, false, V(0.160f, 0.345f), V(0.060f, 0.190f), V(0.150f, 0f)), 0f, 360f, 6);
                s.Spin(Line.Of(3, false, V(-0.160f, 0.345f), V(-0.110f, 0f)).Flipped(), 0f, 360f, 6);
            }
            s.Least = least;
        }

        private static void Rim(Sculpt s)
        {
            bool fine = s.Level == 0;
            int round = fine ? 24 : 14;
            Vector3 V(float x, float r, float bend = 0f) => new Vector3(x, r, bend);
            s.Skin = Skin.Black;
            // Outer flange, bolted lock ring and the well behind it. Lines run against +x, so that they face the axis.
            if (fine) s.Home().Spin(Line.Of(0, false, V(0.150f, 0.292f), V(0.167f, 0.297f), V(0.172f, 0.285f), V(0.157f, 0.251f), V(0.040f, 0.237f)), 0f, 360f, round);
            else s.Home().Spin(Line.Of(1, false, V(0.150f, 0.293f), V(0.171f, 0.290f), V(0.160f, 0.252f), V(0.040f, 0.237f)), 0f, 360f, round);
            s.Spin(Line.Of(1, false, V(0.030f, 0.236f), V(-0.158f, 0.252f), V(-0.170f, 0.290f), V(-0.150f, 0.292f)), 0f, 360f, fine ? 18 : 10);
            if (fine)
            {
                s.Skin = Skin.Zinc;
                s.Bolts(new Vector3(0.168f, 0f, 0f), Vector3.right, 0.272f, 18, 0.0075f);
                // Valve with its cap, between two holes of the disc.
                s.Bar(new Vector3(0.060f, 0.226f, 0f), new Vector3(0.112f, 0.216f, 0f), 0.0060f, 0f, 5);
                s.Skin = Skin.Black;
            }
            // Disc with eight holes, dished towards the studs.
            var holes = new List<Line>();
            for (int i = 0; i < 8; i++) { float a = (i + 0.5f) * Mathf.PI / 4f; holes.Add(Line.Circle(1, 0.027f, Mathf.Cos(a) * 0.199f, Mathf.Sin(a) * 0.199f, fine ? 8 : 4)); }
            holes.Add(Line.Circle(s.Level, 0.164f, 0f, 0f, round));
            s.Bend = p => new Vector3(0.040f + p.z, p.x, p.y);
            s.Plate(Line.Circle(s.Level, 0.238f, 0f, 0f, round), 0.012f, 0f, holes, null, null, false, fine);
            s.Bend = null;
            s.Home().Spin(Line.Of(s.Level, false, V(0.085f, 0.110f), V(0.085f, 0.138f, 0.02f), V(0.045f, 0.168f)).Flipped(), 0f, 360f, round);
            // Studs with nuts, hub reduction with its cover.
            s.Skin = Skin.Zinc;
            for (int i = 0; i < 10; i++)
            {
                Quaternion turn = Quaternion.Euler(i * 36f, 0f, 0f);
                Vector3 at = turn * new Vector3(0.086f, 0.150f, 0f);
                if (fine) { s.Bolt(at, Vector3.right, 0.0165f); s.Bolt(at + Vector3.right * 0.0150f, Vector3.right, 0.0090f); }
                else s.Place(at + Vector3.right * 0.010f, turn).Box(0.022f, 0.026f, 0.026f, 0f);
            }
            s.Skin = Skin.Iron;
            if (fine) s.Home().Spin(Line.Of(0, false, V(0.080f, 0.122f), V(0.108f, 0.122f), V(0.112f, 0.111f), V(0.166f, 0.103f, 0.010f), V(0.176f, 0.088f), V(0.180f, 0.060f), V(0.194f, 0.050f), V(0.196f, 0f)), 0f, 360f, 18);
            else s.Home().Spin(Line.Of(1, false, V(0.060f, 0.122f), V(0.108f, 0.122f), V(0.164f, 0.103f), V(0.180f, 0.082f), V(0.196f, 0f)), 0f, 360f, 10);
            if (fine)
            {
                for (int i = 0; i < 9; i++) { Quaternion turn = Quaternion.Euler(i * 40f + 15f, 0f, 0f); s.Place(turn * new Vector3(0.136f, 0.111f, 0f), turn).Box(0.046f, 0.016f, 0.011f, 0f); }
                s.Skin = Skin.Zinc;
                s.Bolts(new Vector3(0.176f, 0f, 0f), Vector3.right, 0.076f, 8, 0.0075f);
                s.Bolt(new Vector3(0.194f, 0f, 0f), Vector3.right, 0.014f);
            }
            // Brake drum with a cooling rib, seen from inside and through the holes.
            s.Skin = Skin.Iron;
            if (fine) s.Home().Spin(Line.Of(0, false, V(-0.130f, 0.050f), V(-0.130f, 0.213f), V(-0.112f, 0.213f), V(-0.106f, 0.204f), V(0.010f, 0.200f), V(0.030f, 0.120f)), 0f, 360f, 16);
            else s.Home().Spin(Line.Of(1, false, V(-0.130f, 0.050f), V(-0.130f, 0.212f), V(-0.030f, 0.202f)), 0f, 360f, 10);
        }
    }
}
