using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>The cab from outside: walls drawn flat and bent round the plan of the cab, doors, panes, roof, rack, mirrors, steps.</summary>
    public static class Cab
    {
        // Side of the cab as seen from the front: height and half the width. It bulges at the belt and leans in above it.
        private static readonly Soft Side = new Soft(0.12f, new Vector2(0.60f, 1.075f), new Vector2(1.00f, 1.130f), new Vector2(1.46f, 1.140f), new Vector2(2.28f, 1.000f));
        // Front of the cab as seen from the side: height and place along the truck. The screen leans back.
        private static readonly Soft Front = new Soft(0.10f, new Vector2(0.60f, 1.930f), new Vector2(1.50f, 1.950f), new Vector2(2.28f, 1.700f));
        private const float Low = 0.60f, High = 2.26f, Back = 0.43f, FrontRound = 0.095f, BackRound = 0.07f;
        private const float FlatX = 1.140f - FrontRound, FlatBackX = 1.140f - BackRound, FlatZ = 1.950f - FrontRound;

        private static float Up(float v) => Side[v - Low].x;
        private static float Half(float v) => Side[v - Low].y;
        private static float Ahead(float v) => Front[v - Low].y;

        /// <summary>A point of a surface pushed out by p.z.</summary>
        private static Vector3 Out(Func<float, float, Vector3> surface, Vector3 p)
        {
            const float e = 0.002f;
            Vector3 u = surface(p.x + e, p.y) - surface(p.x - e, p.y), v = surface(p.x, p.y + e) - surface(p.x, p.y - e), n = Vector3.Cross(u, v).Unit(), at = surface(p.x, p.y);
            if (Vector3.Dot(n, at - new Vector3(0f, 1.4f, 1.18f)) < 0f) n = -n;
            return at + n * p.z;
        }

        private static Vector3 FrontWall(float x, float v)
        {
            float a = Mathf.Abs(x), s = Mathf.Sign(x), flat = Half(v) - FrontRound, z = Ahead(v);
            if (a <= FlatX) return new Vector3(x * flat / FlatX, Up(v), z);
            float t = (a - FlatX) / FrontRound;
            return new Vector3(s * (flat + FrontRound * Mathf.Sin(t)), Up(v), z - FrontRound * (1f - Mathf.Cos(t)));
        }

        private static Vector3 BackWall(float x, float v)
        {
            float a = Mathf.Abs(x), s = Mathf.Sign(x), flat = Half(v) - BackRound;
            if (a <= FlatBackX) return new Vector3(x * flat / FlatBackX, Up(v), Back);
            float t = (a - FlatBackX) / BackRound;
            return new Vector3(s * (flat + BackRound * Mathf.Sin(t)), Up(v), Back + BackRound * (1f - Mathf.Cos(t)));
        }

        private static Vector3 SideWall(float z, float v)
        {
            float from = Back + BackRound, to = Ahead(v) - FrontRound;
            return new Vector3(Half(v), Up(v), from + (z - from) * (to - from) / (FlatZ - from));
        }

        public static readonly Func<Vector3, Vector3> OnFront = p => Out(FrontWall, p), OnBack = p => Out(BackWall, p), OnSide = p => Out(SideWall, p);

        private static float[] Heights(int level)
        {
            float[] cuts = Plan.Join(Side.Cuts(level), Front.Cuts(level));
            for (int i = 0; i < cuts.Length; i++) cuts[i] += Low;
            return cuts;
        }

        private static float[] Rounds(int level, float flat, float round)
        {
            int n = level == 0 ? 4 : level == 1 ? 2 : 1;
            var cuts = new List<float>();
            for (int i = 0; i < n; i++) { float x = flat + round * Mathf.PI * 0.5f * i / n; cuts.Add(x); cuts.Add(-x); }
            return cuts.ToArray();
        }

        private static Line Door(int level, float grow) => Line.Of(level, true, new Vector3(0.640f, 0.655f, 0.05f), new Vector3(1.735f, 0.655f, 0.05f), new Vector3(1.735f, 2.205f, 0.06f), new Vector3(0.640f, 2.205f, 0.06f)).Grown(grow);
        private static Line DoorWindow(int level, float grow) => Line.Of(level, true, new Vector3(0.735f, 1.500f, 0.05f), new Vector3(1.230f, 1.500f, 0.20f), new Vector3(1.655f, 1.385f, 0.05f), new Vector3(1.655f, 2.120f, 0.06f), new Vector3(0.735f, 2.120f, 0.06f)).Grown(grow);
        private static Line Screen(int level, float side, float grow) => Line.Of(level, true, new Vector3(side * 0.030f, 1.575f, 0.035f), new Vector3(side * 1.000f, 1.575f, 0.05f), new Vector3(side * 1.000f, 2.175f, 0.05f), new Vector3(side * 0.030f, 2.175f, 0.035f)).Grown(grow);
        private static Line RearWindow(int level, float grow) => Line.Rect(level, 1.05f, 0.36f, 0.06f, 0f, 1.95f).Grown(grow);

        public static void Build(Sculpt s)
        {
            Walls(s);
            s.Note("cab walls");
            Doors(s);
            s.Note("doors");
            Roof(s);
            s.Note("roof");
            Rack(s);
            s.Note("rack and lamps");
            s.Kept(2, () => s.Both(side => Mirror(s)));
            s.Note("mirrors");
            s.Both(side => Steps(s));
            s.Note("steps");
            Under(s);
            s.Note("floor");
        }

        /// <summary>From 56 m on there is no cab behind the panes, so they are dark and closed; that also saves a layer one has to look through.</summary>
        private static Skin Glass(Sculpt s) => s.Level < 2 ? Skin.Pane : Skin.Shut;

        private static void Walls(Sculpt s)
        {
            float[] ys = Heights(s.Level);
            float edge = FlatX + FrontRound * Mathf.PI * 0.5f, rear = FlatBackX + BackRound * Mathf.PI * 0.5f;
            s.Home();
            s.Skin = Skin.Paint;
            s.Bend = OnFront;
            s.Plate(Line.Rect(s.Level, edge * 2f, High - Low, 0f, 0f, (High + Low) * 0.5f), 0.03f, 0f, new[] { Screen(s.Level, 1f, 0f), Screen(s.Level, -1f, 0f) }, Rounds(s.Level, FlatX, FrontRound), ys, true, true);
            // Rubber round the panes, the panes, and their steel strip in the middle.
            s.Bend = p => OnFront(p + Vector3.forward * 0.015f);
            foreach (float side in new[] { 1f, -1f })
            {
                s.Skin = Skin.Rubber;
                s.Bead(Screen(s.Level, side, 0.004f), 0.013f);
                s.Bead(Screen(s.Level, side, -0.010f), 0.008f, -0.004f, 5);
                s.Skin = Glass(s);
                s.Plate(Screen(s.Level, side, -0.004f), 0.004f, 0f, null, null, null, false, false);
            }
            s.Skin = Skin.Paint;
            s.Bend = p => OnFront(p + Vector3.forward * 0.018f);
            s.Plate(Line.Rect(s.Level, 0.026f, 0.60f, 0.008f, 0f, 1.875f), 0.012f, 0.004f, null, null, ys, false);

            s.Bend = OnBack;
            s.Plate(Line.Rect(s.Level, rear * 2f, High - Low, 0f, 0f, (High + Low) * 0.5f), 0.03f, 0f, new[] { RearWindow(s.Level, 0f) }, Rounds(s.Level, FlatBackX, BackRound), ys);
            s.Bend = p => OnBack(p + Vector3.forward * 0.015f);
            s.Skin = Skin.Rubber;
            s.Bead(RearWindow(s.Level, 0.003f), 0.012f);
            s.Skin = Glass(s);
            s.Plate(RearWindow(s.Level, -0.004f), 0.004f, 0f, null, null, null, false, false);
            // Pressed panels in the back wall and a guard over the window.
            s.Skin = Skin.Paint;
            s.Bend = p => OnBack(p + Vector3.forward * 0.017f);
            foreach (float x in new[] { -0.72f, -0.24f, 0.24f, 0.72f }) s.Plate(Line.Rect(s.Level, 0.36f, 0.86f, 0.05f, x, 1.20f), 0.014f, 0.006f, null, null, ys, false);
            s.Bend = null;
            s.Skin = Skin.Black;
            if (s.Level < 2)
            {
                foreach (float x in new[] { -0.52f, 0.52f }) s.Bar(new Vector3(x, 1.72f, 0.375f), new Vector3(x, 2.18f, 0.375f), 0.011f);
                for (int i = 0; i < 6; i++) s.Bar(new Vector3(-0.52f, 1.78f + i * 0.068f, 0.375f), new Vector3(0.52f, 1.78f + i * 0.068f, 0.375f), 0.006f, 0f, 6);
            }

            s.Both(side =>
            {
                s.Skin = Skin.Paint;
                s.Bend = OnSide;
                float from = Back + BackRound;
                s.Plate(Line.Of(s.Level, true, new Vector3(from, Low, 0f), new Vector3(FlatZ, Low, 0f), new Vector3(FlatZ, High, 0f), new Vector3(from, High, 0f)), 0.03f, 0.003f, new[] { Door(s.Level, 0.007f) }, null, ys);
                s.Bend = p => OnSide(p + Vector3.back * 0.012f);
                s.Skin = Skin.Rubber;
                s.Bead(Door(s.Level, 0.004f), 0.012f);
                // Belt moulding on the parts beside the door.
                s.Skin = Skin.Paint;
                s.Bend = p => OnSide(p + Vector3.forward * 0.017f);
                s.Plate(Line.Rect(s.Level, 0.095f, 0.050f, 0.012f, 0.567f, 1.335f), 0.018f, 0.007f, null, null, null, false);
                s.Plate(Line.Rect(s.Level, 0.080f, 0.050f, 0.012f, 1.798f, 1.335f), 0.018f, 0.007f, null, null, null, false);
                s.Bend = null;
            });

            // Water rail over screen and doors, all the way round.
            var rail = new List<Sculpt.Frame>();
            foreach (Vector2 p in Contour(s.Level, 0f, 0f)) rail.Add(new Sculpt.Frame(new Vector3(p.x, Up(2.232f), p.y), default, Vector3.up));
            Outwards(rail);
            s.Home().Sweep(Line.Of(s.Level, false, new Vector3(0.026f, 0.030f), new Vector3(0.026f, 0.004f, 0.004f), new Vector3(0.012f, -0.004f, 0.006f), new Vector3(-0.004f, -0.004f)), rail, false, true);
            s.Sweep(Line.Of(s.Level, false, new Vector3(-0.004f, 0.004f), new Vector3(0.014f, 0.004f, 0.003f), new Vector3(0.022f, 0.012f, 0.003f), new Vector3(0.022f, 0.030f, 0.0015f), new Vector3(0.026f, 0.030f)), rail, false, true);

            // Wipers: spindle, arm, blade.
            if (s.Level < 2)
                foreach (float x in new[] { -0.80f, 0.34f })
                {
                    s.Skin = Skin.Black;
                    Vector3 foot = OnFront(new Vector3(x, 1.548f, 0.030f)), tip = OnFront(new Vector3(x + 0.33f, 1.655f, 0.050f));
                    s.Bar(OnFront(new Vector3(x, 1.548f, 0f)), foot + new Vector3(0f, 0f, 0.012f), 0.013f);
                    s.Pipe(0.0065f, 0.03f, foot, OnFront(new Vector3(x + 0.08f, 1.575f, 0.058f)), tip);
                    Vector3 a = OnFront(new Vector3(x + 0.04f, 1.625f, 0.030f)), b = OnFront(new Vector3(x + 0.62f, 1.690f, 0.030f));
                    s.Skin = Skin.Rubber;
                    Quaternion along = Sculpt.Facing(b - a);
                    s.Place((a + b) * 0.5f, along).Box((b - a).magnitude, 0.012f, 0.020f, 0.003f);
                    s.Skin = Skin.Black;
                    s.Place((a + b) * 0.5f + new Vector3(0f, 0.004f, 0.016f), along).Box((b - a).magnitude * 0.55f, 0.008f, 0.012f, 0.002f);
                }
        }

        /// <summary>Points on the plan of the cab at the top of its walls, moved inwards.</summary>
        private static List<Vector2> Contour(int level, float inwards, float round)
        {
            float w = Half(High) - inwards, f = Ahead(High) - inwards, b = Back + inwards;
            int n = level == 0 ? 5 : level == 1 ? 3 : 1;
            var points = new List<Vector2>();
            void Arc(float x, float z, float from, float r) { for (int i = 0; i <= n; i++) { float a = (from + 90f * i / n) * Mathf.Deg2Rad; points.Add(new Vector2(x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r)); } }
            float rf = Mathf.Max(FrontRound - inwards, 0.03f), rb = Mathf.Max(BackRound - inwards, 0.03f);
            Arc(w - rf, f - rf, 0f, rf);
            Arc(-w + rf, f - rf, 90f, rf);
            Arc(-w + rb, b + rb, 180f, rb);
            Arc(w - rb, b + rb, 270f, rb);
            points.Add(points[0]);
            return points;
        }

        private static void Outwards(List<Sculpt.Frame> frames)
        {
            int n = frames.Count - 1; // the last is the first again
            for (int i = 0; i <= n; i++)
            {
                Vector3 before = frames[(i + n - 1) % n].O, after = frames[(i + 1) % n].O, d = (after - before).Unit();
                Vector3 side = Vector3.Cross(Vector3.up, d).Unit();
                if (Vector3.Dot(side, frames[i].O - new Vector3(0f, frames[i].O.y, 1.1f)) < 0f) side = -side;
                frames[i] = new Sculpt.Frame(frames[i].O, side, Vector3.up);
            }
        }

        private static void Roof(Sculpt s)
        {
            float top = Up(High);
            List<Vector2> outer = Contour(s.Level, 0f, 0f), inner = Contour(s.Level, 0.24f, 0f);
            var way = new List<Sculpt.Frame>();
            for (int i = 0; i < outer.Count; i++)
                way.Add(new Sculpt.Frame(new Vector3(outer[i].x, top, outer[i].y), new Vector3(inner[i].x - outer[i].x, 0f, inner[i].y - outer[i].y) / 0.24f, Vector3.up));
            s.Skin = Skin.Paint;
            // From the wall over the round edge to the flat middle; x runs inwards.
            Line edge = Line.Of(s.Level, false, new Vector3(0f, -0.004f), new Vector3(0.004f, 0.066f, 0.055f), new Vector3(0.24f, 0.088f, 0.10f), new Vector3(0.2401f, 0.088f));
            s.Home().Sweep(edge, way, false, true);
            var flat = new Line { Closed = true };
            for (int i = 0; i < inner.Count - 1; i++) flat.Add(inner[i], (inner[i] - outer[i]).Unit());
            s.Lying(top + 0.088f).Plate(flat, 0.004f, 0f, null, null, null, true, false);
            // Pressed ribs.
            foreach (float x in new[] { -0.57f, -0.19f, 0.19f, 0.57f }) s.Lying(top + 0.090f).Plate(Line.Rect(s.Level, 0.10f, 0.78f, 0.05f, x, 1.03f), 0.016f, 0.007f, null, null, null, true);
            // Visor over the screen, on three brackets.
            float z = Ahead(2.20f);
            s.Skin = Skin.Paint;
            s.Place(0f, 0f, 0f, 0f, -90f, 0f);
            Line visor = Line.Sheet(s.Level, 0.004f, new Vector3(z - 0.015f, top + 0.030f), new Vector3(z + 0.165f, top - 0.022f, 0.02f), new Vector3(z + 0.180f, top - 0.050f));
            s.Extrude(visor, 1.86f, 0f);
            s.Skin = Skin.Black;
            foreach (float x in new[] { -0.75f, 0f, 0.75f })
                s.SideOn(x).Plate(Line.Of(s.Level, true, new Vector3(z - 0.03f, top - 0.045f, 0f), new Vector3(z + 0.010f, top - 0.045f, 0.01f), new Vector3(z + 0.150f, top - 0.024f, 0f), new Vector3(z - 0.03f, top + 0.026f, 0f)), 0.006f, 0.001f);
            // Marker lamps on the front edge of the roof.
            foreach (float x in new[] { -0.82f, 0.82f }) MarkerLamp(s, new Vector3(x, top + 0.066f, z - 0.10f), Skin.Amber);
        }

        private static void MarkerLamp(Sculpt s, Vector3 at, Skin colour)
        {
            s.Skin = Skin.Black;
            s.Place(at).Box(0.115f, 0.014f, 0.050f, 0.004f);
            s.Skin = colour;
            s.Place(at + new Vector3(0f, 0.018f, 0f)).Box(0.095f, 0.030f, 0.036f, 0.012f);
        }

        private static Sculpt Place(this Sculpt s, Vector3 at) => s.Place(at, Quaternion.identity);

        /// <summary>A round lamp with housing, reflector, bulb and glass. It looks along +z of the frame it is built in.</summary>
        public static void RoundLamp(Sculpt s, Vector3 at, float r, float deep, bool ring)
        {
            Vector3 V(float x, float y, float b = 0f) => new Vector3(x, y, b);
            int most = s.MostSides, least = s.LeastSides;
            if (s.Level == 0) s.LeastSides = ring ? 14 : 22; // a lamp with corners is seen at once
            s.MostSides = s.Level == 0 ? 22 : 10;
            s.Skin = Skin.Black;
            if (s.Level > 1)
            {
                s.Turned(at, Vector3.forward, V(-deep, r * 0.45f), V(0.004f, r * 1.02f));
                s.Skin = Skin.Far;
                s.Turned(at, Vector3.forward, V(0.004f, r * 1.02f), V(0.004f, 0f));
                s.MostSides = most;
                return;
            }
            s.Turned(at, Vector3.forward, V(-deep, 0f), V(-deep, r * 0.45f), V(-deep * 0.35f, r * 0.98f), V(-0.008f, r * 1.05f), V(0.004f, r * 1.05f));
            // Steel ring that holds the glass, with its three screws.
            s.Skin = Skin.Steel;
            s.Turned(at, Vector3.forward, V(0.002f, r * 1.05f), V(0.013f, r * 1.02f, 0.004f), V(0.014f, r * 0.965f, 0.003f), V(0.002f, r * 0.935f));
            s.Skin = Skin.Zinc;
            foreach (float a in new[] { 90f, 210f, 330f }) s.Bolt(at + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * r * 1.0f, Mathf.Sin(a * Mathf.Deg2Rad) * r * 1.0f, 0.012f), Vector3.forward, 0.0055f);
            s.Skin = Skin.Bowl;
            s.Within(at, Sculpt.Facing(Vector3.forward), () =>
            {
                var bowl = new Line();
                int n = s.Level == 0 ? 5 : 2;
                for (int i = 0; i <= n; i++) { float q = 1f - i / (float)n, y = r * 0.945f * q, d = deep * 0.62f; bowl.Add(new Vector2(-d * (1f - q * q) - 0.002f, y), new Vector2(1f, -2f * d * q / (r * 0.945f)).Unit()); }
                s.Spin(bowl);
            });
            s.Skin = Skin.Bulb;
            // A small glass bulb in a steel collar, with a dark cap in front of it that keeps its light from shining out unbent.
            s.LeastSides = s.Level == 0 ? 8 : 3;
            s.Turned(at + Vector3.back * deep * 0.50f, Vector3.forward, V(0f, r * 0.085f), V(deep * 0.22f, r * 0.10f, 0.004f), V(deep * 0.30f, r * 0.05f));
            s.Skin = Skin.Steel;
            s.Turned(at + Vector3.back * deep * 0.63f, Vector3.forward, V(0f, r * 0.21f), V(deep * 0.09f, r * 0.19f), V(deep * 0.12f, r * 0.08f));
            s.Skin = Skin.Black;
            s.Turned(at + Vector3.back * deep * 0.22f, Vector3.forward, V(0f, r * 0.125f), V(deep * 0.06f, r * 0.115f), V(deep * 0.09f, 0f));
            if (s.Level == 0) s.LeastSides = ring ? 14 : 22;
            s.Skin = Skin.Lens;
            s.Within(at, Sculpt.Facing(Vector3.forward), () =>
            {
                var glass = new Line();
                int n = s.Level == 0 ? 3 : 1;
                for (int i = 0; i <= n; i++) { float q = 1f - i / (float)n; glass.Add(new Vector2(0.004f + 0.020f * (1f - q * q) * r / 0.1f, r * 0.945f * q), new Vector2(1f, 0.4f * q).Unit()); }
                s.Spin(glass);
            });
            s.MostSides = most;
            s.LeastSides = least;
            if (!ring || s.Level > 0) return;
            // Guard of three wires.
            s.Skin = Skin.Black;
            s.Home();
            foreach (float y in new[] { -0.45f, 0f, 0.45f })
            {
                float x = r * Mathf.Sqrt(1f - y * y) * 1.02f;
                s.Pipe(0.004f, 0.03f, at + new Vector3(-x, r * y, 0f), at + new Vector3(-x * 0.86f, r * y, 0.045f), at + new Vector3(x * 0.86f, r * y, 0.045f), at + new Vector3(x, r * y, 0f));
            }
        }

        private static void Rack(Sculpt s)
        {
            float top = Up(High) + 0.088f, rail = top + 0.150f;
            const float x = 0.86f, front = 1.46f, back = 0.50f;
            s.Skin = Skin.Black;
            // Two rails round, legs with feet, slats.
            s.Home();
            foreach (float y in new[] { rail, top + 0.065f })
            {
                float r = y == rail ? 0.0165f : 0.012f;
                s.Kept(2, () =>
                {
                    s.Pipe(r, 0.09f, new Vector3(0f, y, front), new Vector3(x, y, front), new Vector3(x, y, back), new Vector3(0f, y, back));
                    s.Pipe(r, 0.09f, new Vector3(0f, y, front), new Vector3(-x, y, front), new Vector3(-x, y, back), new Vector3(0f, y, back));
                });
            }
            s.Both(side =>
            {
                foreach (float z in new[] { 0.58f, 0.98f, 1.38f })
                {
                    s.Bar(new Vector3(x, top - 0.004f, z), new Vector3(x, rail, z), 0.012f, 0f, 8);
                    s.Place(x, top + 0.002f, z).Box(0.07f, 0.012f, 0.08f, 0.003f);
                    s.Bolt(new Vector3(x + 0.022f, top + 0.008f, z), Vector3.up, 0.008f);
                }
                foreach (float at in new[] { 0.28f, 0.60f }) s.Bar(new Vector3(at, top + 0.065f, front), new Vector3(at, rail, front), 0.009f, 0f, 6);
            });
            for (int i = 0; i < 7; i++) s.Place(0f, top + 0.072f, back + 0.08f + i * 0.135f).Box(x * 2f, 0.012f, 0.045f, 0.003f);

            // Lamps on their own bar in front.
            s.Both(side =>
            {
                s.Pipe(0.0165f, 0.04f, new Vector3(0f, top + 0.070f, front + 0.135f), new Vector3(0.80f, top + 0.070f, front + 0.120f), new Vector3(x, top + 0.075f, front - 0.04f));
                foreach (float at in new[] { 0.235f, 0.640f })
                {
                    s.Skin = Skin.Black;
                    s.Place(at, top + 0.100f, front + 0.130f).Box(0.030f, 0.050f, 0.030f, 0.004f);
                    s.Kept(2, () => RoundLamp(s, new Vector3(at, top + 0.200f, front + 0.165f), 0.088f, 0.095f, true));
                    s.Skin = Skin.Black;
                    foreach (float e in new[] { -0.097f, 0.097f }) s.Place(at + e, top + 0.160f, front + 0.130f).Box(0.006f, 0.100f, 0.030f, 0.002f);
                    s.Place(at, top + 0.112f, front + 0.130f).Box(0.200f, 0.006f, 0.030f, 0.002f);
                }
            });

            // What it carries: a rolled tarpaulin with straps, a tool case, two sand boards.
            s.Skin = Skin.Canvas;
            s.Within(new Vector3(-0.02f, top + 0.200f, 0.68f), Quaternion.identity, () =>
            {
                Func<float, float> bulge = u => 0.118f + 0.012f * Mathf.Sin(u * 21f) * (1f - Mathf.Abs(2f * u - 1f)) - 0.014f * (Mathf.Exp(-Mathf.Pow((u - 0.24f) * 22f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.76f) * 22f, 2f)));
                s.Patch((u, v) =>
                {
                    float a = v * Mathf.PI * 2f, end = Mathf.Min(u, 1f - u), r = bulge(u) * Mathf.Sqrt(Mathf.Clamp01(end * 14f + 0.02f)) * (1f + 0.02f * Mathf.Sin(a * 5f + u * 9f));
                    return new Vector3((u - 0.5f) * 1.42f, Mathf.Sin(a) * r * 0.92f, Mathf.Cos(a) * r);
                }, 20, 10);
                s.Skin = Skin.Rubber;
                foreach (float at in new[] { 0.24f, 0.76f })
                {
                    s.Place((at - 0.5f) * 1.42f, 0f, 0f).Spin(Line.Of(s.Level, false, new Vector3(-0.02f, 0.108f), new Vector3(-0.02f, 0.114f), new Vector3(0.02f, 0.114f), new Vector3(0.02f, 0.108f)), 0f, 360f, s.Level == 0 ? 14 : 8);
                    s.Skin = Skin.Steel;
                    s.Place((at - 0.5f) * 1.42f, 0.05f, 0.108f, -24f, 0f, 0f).Box(0.052f, 0.034f, 0.008f, 0.002f);
                    s.Skin = Skin.Rubber;
                }
            });
            s.Skin = Skin.Paint;
            s.Within(new Vector3(-0.36f, top + 0.170f, 1.13f), Quaternion.identity, () =>
            {
                s.Place(0f, 0f, 0f).Box(0.70f, 0.170f, 0.36f, 0.014f);
                s.Place(0f, 0.098f, 0f).Box(0.715f, 0.034f, 0.375f, 0.012f);
                s.Skin = Skin.Steel;
                foreach (float x1 in new[] { -0.22f, 0.22f }) { s.Place(x1, 0.070f, 0.187f).Box(0.045f, 0.062f, 0.012f, 0.003f); s.Place(x1, 0.040f, 0.192f).Box(0.030f, 0.012f, 0.014f, 0.003f); }
                s.Skin = Skin.Black;
                s.Pipe(0.007f, 0.02f, new Vector3(-0.07f, 0.02f, 0.180f), new Vector3(-0.07f, 0.02f, 0.206f), new Vector3(0.07f, 0.02f, 0.206f), new Vector3(0.07f, 0.02f, 0.180f));
            });
            s.Skin = Skin.Iron;
            foreach (float y in new[] { 0.092f, 0.118f })
            {
                var holes = new List<Line>();
                if (s.Level == 0) for (int i = 0; i < 6; i++) holes.Add(Line.Rect(2, 0.16f, 0.055f, 0.026f, 0.42f, 0.955f + i * 0.082f));
                s.Lying(top + y).Plate(Line.Rect(s.Level, 0.30f, 0.60f, 0.06f, 0.42f, 1.16f), 0.018f, 0.003f, holes);
            }
        }

        private static void Doors(Sculpt s)
        {
            float[] ys = Heights(s.Level);
            s.Both(side =>
            {
                s.Skin = Skin.Paint;
                s.Bend = p => OnSide(p + Vector3.forward * -0.001f);
                s.Plate(Door(s.Level, 0f), 0.034f, 0.005f, new[] { DoorWindow(s.Level, 0f) }, null, ys);
                // Belt moulding and two pressed fields that stiffen the lower half.
                s.Bend = p => OnSide(p + Vector3.forward * 0.018f);
                s.Plate(Line.Rect(s.Level, 1.075f, 0.050f, 0.012f, 1.187f, 1.335f), 0.018f, 0.007f, null, null, null, false);
                s.Plate(Line.Of(s.Level, true, new Vector3(0.715f, 0.730f, 0.04f), new Vector3(1.655f, 0.730f, 0.04f), new Vector3(1.655f, 1.235f, 0.04f), new Vector3(0.715f, 1.235f, 0.04f)), 0.012f, 0.005f, null, null, ys, false);
                // Rubber round the window, its divider and the two panes.
                s.Skin = Skin.Rubber;
                s.Bend = p => OnSide(p + Vector3.forward * 0.016f);
                s.Bead(DoorWindow(s.Level, 0.002f), 0.012f);
                s.Skin = Skin.Black;
                s.Plate(Line.Of(s.Level, true, new Vector3(1.300f, 1.470f, 0f), new Vector3(1.322f, 1.464f, 0f), new Vector3(1.322f, 2.122f, 0f), new Vector3(1.300f, 2.122f, 0f)), 0.018f, 0.005f, null, null, ys);
                s.Skin = Glass(s);
                s.Bend = p => OnSide(p + Vector3.forward * (s.Level < 3 ? 0.004f : 0.024f));
                s.Plate(DoorWindow(s.Level, -0.002f), 0.004f, 0f, null, null, ys, false, false);
                s.Bend = null;

                // Handle in its dish, lock.
                s.Skin = Skin.Black;
                s.Bend = p => OnSide(p + Vector3.forward * 0.018f);
                s.Plate(Line.Rect(s.Level, 0.190f, 0.070f, 0.02f, 0.790f, 1.420f), 0.012f, 0.003f, null, null, null, false);
                s.Bend = null;
                if (s.Level < 2)
                {
                    s.Skin = Skin.Steel;
                    s.Home();
                    s.Pipe(0.009f, 0.018f, OnSide(new Vector3(0.725f, 1.424f, 0.020f)), OnSide(new Vector3(0.728f, 1.424f, 0.052f)), OnSide(new Vector3(0.850f, 1.424f, 0.052f)), OnSide(new Vector3(0.853f, 1.424f, 0.020f)));
                    s.Skin = Skin.Zinc;
                    s.Bar(OnSide(new Vector3(0.79f, 1.362f, 0.018f)), OnSide(new Vector3(0.79f, 1.362f, 0.026f)), 0.012f, 0.002f, 10);
                }
                // Hinges on the front edge.
                foreach (float v in new[] { 0.83f, 1.27f })
                {
                    s.Skin = Skin.Paint;
                    Vector3 a = OnSide(new Vector3(1.742f, v - 0.055f, 0.020f)), b = OnSide(new Vector3(1.742f, v + 0.055f, 0.020f));
                    s.Bar(a, b, 0.014f, 0.003f, 10);
                    s.Bend = p => OnSide(p + Vector3.forward * 0.018f);
                    s.Home().Plate(Line.Rect(s.Level, 0.090f, 0.080f, 0.012f, 1.690f, v), 0.010f, 0.003f, null, null, null, false);
                    s.Plate(Line.Rect(s.Level, 0.060f, 0.080f, 0.012f, 1.785f, v), 0.010f, 0.003f, null, null, null, false);
                    s.Bend = null;
                    s.Skin = Skin.Zinc;
                    foreach (float z in new[] { 1.668f, 1.795f }) foreach (float e in new[] { -0.022f, 0.022f }) s.Bolt(OnSide(new Vector3(z, v + e, 0.022f)), Vector3.right, 0.007f);
                }
                // Grab rail behind the door.
                if (s.Level < 2)
                {
                    s.Skin = Skin.Black;
                    s.Home();
                    s.Pipe(0.013f, 0.04f, OnSide(new Vector3(0.560f, 1.05f, 0.010f)), OnSide(new Vector3(0.560f, 1.06f, 0.075f)), OnSide(new Vector3(0.560f, 1.86f, 0.075f)), OnSide(new Vector3(0.560f, 1.87f, 0.010f)));
                }
            });
        }

        private static void Mirror(Sculpt s)
        {
            s.Skin = Skin.Black;
            Vector3 high = OnSide(new Vector3(1.80f, 2.06f, 0.010f)), low = OnSide(new Vector3(1.80f, 1.46f, 0.010f));
            const float x = 1.375f, z = 1.835f;
            s.Home();
            s.Pipe(0.013f, 0.05f, high, new Vector3(x, 2.115f, z), new Vector3(x, 1.420f, z), low);
            foreach (Vector3 foot in new[] { high, low }) s.Place(foot, Quaternion.identity).Box(0.022f, 0.075f, 0.055f, 0.006f);
            if (s.Level < 2) s.Pipe(0.009f, 0.02f, new Vector3(x, 1.78f, z), OnSide(new Vector3(1.80f, 1.72f, 0.010f)));
            void Head(float y, float w, float h, float deep)
            {
                s.Within(new Vector3(x + 0.012f, y, z + 0.008f), Quaternion.Euler(0f, 172f, 0f), () =>
                {
                    // Shell, deep and rounded, open to the back where the glass sits.
                    s.Skin = Skin.Plastic;
                    s.Place(0f, 0f, -deep * 0.40f).Plate(Line.Rect(s.Level, w, h, 0.045f), deep, 0.022f, null, null, null, true);
                    s.Skin = Skin.Rubber;
                    if (s.Level < 2) s.Place(0f, 0f, deep * 0.10f).Plate(Line.Rect(s.Level, w * 0.95f, h * 0.97f, 0.040f), 0.008f, 0.003f);
                    s.Skin = Skin.Chrome;
                    s.Place(0f, 0f, deep * 0.10f + 0.005f).Plate(Line.Rect(s.Level, w * 0.87f, h * 0.93f, 0.032f), 0.003f, 0f, null, null, null, false, false);
                });
            }
            Head(1.885f, 0.205f, 0.370f, 0.085f);
            Head(1.560f, 0.190f, 0.170f, 0.080f);
        }

        private static void Steps(Sculpt s)
        {
            // Two treads hung from the floor between two plates.
            foreach (float z in new[] { 0.86f, 1.56f })
            {
                s.Skin = Skin.Black;
                s.FrontOn(z).Plate(Line.Of(s.Level, true, new Vector3(0.93f, 0.62f, 0f), new Vector3(1.10f, 0.62f, 0f), new Vector3(1.215f, 0.14f, 0.03f), new Vector3(1.215f, 0.030f, 0.02f), new Vector3(0.97f, 0.030f, 0.03f), new Vector3(0.93f, 0.34f, 0f)), 0.008f, 0.002f);
            }
            foreach (Vector2 at in new[] { new Vector2(1.085f, 0.345f), new Vector2(1.100f, 0.075f) })
            {
                s.Skin = Skin.Black;
                s.Place(0f, at.y, 1.21f).Extrude(Line.Sheet(s.Level, 0.004f, new Vector3(at.x - 0.115f, 0.035f), new Vector3(at.x - 0.115f, 0f, 0.008f), new Vector3(at.x + 0.115f, 0f, 0.010f), new Vector3(at.x + 0.115f, -0.040f, 0.008f), new Vector3(at.x + 0.100f, -0.040f)), 0.70f, 0f, s.Level < 2);
                // Grip: raised bars worn to bright steel.
                s.Skin = Skin.Tread;
                s.Lying(at.y + 0.0045f).Plate(Line.Rect(s.Level, 0.190f, 0.660f, 0.010f, at.x, 1.21f), 0.005f, 0.0015f);
            }
        }

        private static void Under(Sculpt s)
        {
            s.Density = 0.5f;
            s.Skin = Skin.Black;
            s.Lying(0.590f).Plate(Line.Rect(s.Level, 2.10f, 1.42f, 0.05f, 0f, 1.18f), 0.010f, 0f);
            foreach (float x in new[] { -0.82f, -0.62f, 0.62f, 0.82f }) s.Place(x, 0.570f, 1.18f).Box(0.06f, 0.035f, 1.36f, 0.010f);
            // Cab mounts: consoles on the frame with rubber blocks.
            s.Both(side =>
            {
                foreach (float z in new[] { 0.56f, 1.80f })
                {
                    s.Skin = Skin.Black;
                    s.Place(0.52f, 0.36f, z).Box(0.16f, 0.16f, 0.12f, 0.010f);
                    s.Skin = Skin.Rubber;
                    s.Bar(new Vector3(0.55f, 0.44f, z), new Vector3(0.55f, 0.53f, z), 0.050f, 0.010f, 12);
                    s.Skin = Skin.Black;
                    s.Place(0.55f, 0.555f, z).Box(0.15f, 0.050f, 0.13f, 0.006f);
                }
            });
            s.Density = 1f;
        }
    }
}
