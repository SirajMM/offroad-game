using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// The cab from inside: painted sheet below, a padded dark top, a light lining above, and everything a driver needs in reach. On the first
    /// step it is drawn for an eye half a metre away; the second is what one sees through the glass from outside.
    /// </summary>
    public static class Inside
    {
        private static Vector3 V(float x, float y, float r = 0f) => new Vector3(x, y, r);
        public const float SeatX = -0.520f;
        public static readonly Vector3 WheelAt = new Vector3(SeatX, 1.335f, 1.425f), Eye = new Vector3(SeatX, 1.835f, 0.985f);
        /// <summary>The steering column leans; the wheel turns round it.</summary>
        public static readonly Quaternion WheelTilt = Quaternion.Euler(-32f, 0f, 0f);
        // The two dials: engine speed left, speed right. Their needles turn round the axis that comes out of the panel.
        public static readonly Quaternion PanelTilt = Quaternion.Euler(-24f, 180f, 0f);
        public static readonly Vector3 Panel = new Vector3(SeatX, 1.520f, 1.560f);
        public static Vector3 Dial(int i) => Panel + PanelTilt * new Vector3(i == 0 ? 0.092f : -0.092f, 0.010f, 0.012f);
        /// <summary>Two small dials beside them: the brakes on the left, the winch on the right.</summary>
        public static Vector3 SmallDial(int i) => Panel + PanelTilt * new Vector3(i == 0 ? 0.197f : -0.197f, 0.012f, 0.012f);
        public const float LargeRadius = 0.072f, SmallRadius = 0.0245f;
        /// <summary>End of the scale of the winch, kN; it pulls 100.</summary>
        public const int PullEnd = 120;
        /// <summary>The screen on top of the dash, beside the hood and turned to the driver, where the camera of the game sees all of it; what it shows is drawn by CabDisplay.</summary>
        private static readonly Vector3 Pod = new Vector3(-0.112f, 1.580f, 1.628f);
        public static readonly Quaternion ScreenTurn = Quaternion.Euler(-17f, 198f, 0f);
        public static Vector3 ScreenAt => Pod + ScreenTurn * new Vector3(0f, 0.006f, 0.0182f);
        public static readonly Vector2 ScreenHalf = new Vector2(0.086f, 0.047f);
        public const float Sweep = 250f; // degrees from the lowest mark to the highest

        public static void Build(Sculpt s)
        {
            Shell(s);
            s.Note("lining");
            Dash(s);
            s.Note("dash");
            Seats(s);
            s.Note("seats");
            Controls(s);
            s.Note("levers and pedals");
        }

        /// <summary>A point on the sloping face of the dash, this far in front of it.</summary>
        private static Vector3 Face(float x, float y, float before = 0f) => new Vector3(x, y, 1.640f + (1.400f - y) * 0.0909f - before);
        private static readonly Quaternion FaceTurn = Quaternion.Euler(-5.2f, 180f, 0f);

        private static void Shell(Sculpt s)
        {
            bool fine = s.Level == 0;
            // Floor with a ribbed mat, hump over the engine with its padded cover.
            s.Skin = Skin.Rubber;
            s.Lying(0.640f).Plate(Line.Rect(s.Level, 2.10f, 1.42f, 0.03f, 0f, 1.18f), 0.010f, 0f);
            if (fine)
                foreach (float x in new[] { SeatX, 0.650f })
                {
                    s.Lying(0.650f).Plate(Line.Rect(0, 0.560f, 0.500f, 0.05f, x, 1.480f), 0.010f, 0.003f, null, null, null, true, true, false);
                    for (int i = 0; i < 11; i++) s.Place(x - 0.235f + i * 0.047f, 0.657f, 1.480f).Box(0.016f, 0.006f, 0.440f, 0f);
                }
            s.Skin = Skin.Grey;
            s.FrontOn(1.52f).Plate(Line.Of(s.Level, true, V(-0.250f, 0.640f), V(0.250f, 0.640f), V(0.215f, 0.860f, 0.05f), V(-0.215f, 0.860f, 0.05f)), 0.780f, 0.030f);
            if (fine)
            {
                // Seams of the cover and the clips that hold it.
                s.Skin = Skin.Rubber;
                foreach (float z in new[] { 1.175f, 1.575f }) { s.Home(); s.Pipe(0.0045f, 0.03f, new Vector3(-0.247f, 0.665f, z), new Vector3(-0.216f, 0.862f, z), new Vector3(0.216f, 0.862f, z), new Vector3(0.247f, 0.665f, z)); }
                s.Skin = Skin.Steel;
                s.Worn = Sculpt.Touched;
                s.Both(side => { foreach (float z in new[] { 1.240f, 1.760f }) { s.Place(0.250f, 0.700f, z, 0f, 0f, 9f).Box(0.012f, 0.070f, 0.034f, 0.003f); s.Place(0.258f, 0.676f, z, 0f, 0f, 24f).Box(0.010f, 0.044f, 0.022f, 0.002f); } });
                s.Worn = Sculpt.New;
            }
            // Back wall in padded fields, roof lining held by two strips.
            s.Skin = Skin.Lining;
            s.Place(0f, 1.22f, 0.478f).Box(2.04f, 1.10f, 0.020f, 0.008f);
            if (fine) foreach (float x in new[] { -0.765f, -0.255f, 0.255f, 0.765f }) s.FrontOn(0.490f).Plate(Line.Rect(0, 0.485f, 1.030f, 0.045f, x, 1.215f), 0.022f, 0.010f, null, null, null, false);
            s.Lying(2.262f).Plate(Line.Rect(s.Level, 1.86f, 1.12f, 0.08f, 0f, 1.06f), 0.020f, 0.008f, null, null, null, true);
            s.Skin = Skin.Grey;
            foreach (float z in new[] { 0.78f, 1.30f })
            {
                s.Skin = Skin.Grey;
                s.Place(0f, 2.246f, z).Box(1.80f, 0.014f, 0.030f, 0.004f);
                if (!fine) continue;
                s.Skin = Skin.Zinc;
                for (int i = 0; i < 7; i++) s.Bolt(new Vector3(-0.840f + i * 0.280f, 2.239f, z), Vector3.down, 0.0065f);
            }
            Overhead(s);
            // Sun blinds with a stiff edge, on a rod.
            foreach (float x in new[] { -0.520f, 0.520f })
            {
                s.Skin = Skin.Hide;
                s.Place(BlindAt(x, 0f), Blind).Box(0.480f, 0.150f, 0.018f, 0.008f);
                if (!fine) continue;
                s.Skin = Skin.Black;
                s.Bar(new Vector3(x - 0.270f, 2.146f, 1.602f), new Vector3(x + 0.270f, 2.146f, 1.602f), 0.006f, 0f, 6);
                foreach (float e in new[] { -0.262f, 0.262f }) s.Place(x + e, 2.176f, 1.602f).Box(0.020f, 0.080f, 0.022f, 0.004f);
                s.Skin = Skin.Rubber;
                s.Place(BlindAt(x, -0.076f), Blind).Box(0.486f, 0.008f, 0.022f, 0.003f);
            }
            s.Both(side => DoorCard(s));
        }

        // Folded up, so that they do not hang before the road; they turn round their rod.
        private static readonly Quaternion Blind = Quaternion.Euler(84f, 0f, 0f);
        private static Vector3 BlindAt(float x, float down) => new Vector3(x, 2.146f, 1.602f) + Blind * new Vector3(0f, down - 0.078f, 0.012f);

        private static void Overhead(Sculpt s)
        {
            // Console over the screen: switches of the work lamps, a second radio, reading lamps.
            s.Skin = Skin.Grey;
            s.Place(0f, 2.205f, 1.520f, 14f, 0f, 0f).Box(1.100f, 0.090f, 0.230f, 0.020f);
            for (int i = 0; i < 6; i++) Switch(s, new Vector3(-0.330f + i * 0.055f, 2.160f, 1.475f), Quaternion.Euler(76f, 180f, 0f), false);
            s.Skin = Skin.White;
            s.Place(0.430f, 2.156f, 1.490f, 14f, 0f, 0f).Box(0.130f, 0.012f, 0.070f, 0.004f);
            if (s.Level > 0) return;
            s.Place(-0.460f, 2.156f, 1.490f, 14f, 0f, 0f).Box(0.090f, 0.012f, 0.070f, 0.004f);
            s.Within(new Vector3(0.165f, 2.200f, 1.402f), Quaternion.Euler(14f, 180f, 0f), () =>
            {
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0f).Box(0.200f, 0.058f, 0.030f, 0.004f);
                s.Skin = Skin.Slit;
                for (int i = 0; i < 4; i++) s.Place(-0.018f, 0.018f - i * 0.0065f, 0.0154f).Box(0.078f, 0.0030f, 0.001f, 0f);
                foreach (float x in new[] { 0.070f, -0.080f }) Knob(s, new Vector3(x, 0.004f, 0.015f), 0.012f);
                s.Skin = Skin.Grey;
                for (int i = 0; i < 5; i++) s.Place(-0.050f + i * 0.017f, -0.018f, 0.0165f).Box(0.012f, 0.008f, 0.005f, 0.001f);
            });
            s.Skin = Skin.Zinc;
            foreach (float x in new[] { -0.520f, 0.520f }) foreach (float y in new[] { 2.186f, 2.226f }) s.Bolt(new Vector3(x, y, 1.408f), new Vector3(0f, 0.24f, -0.97f), 0.0055f);
        }

        /// <summary>Knob that turns, with a white line. Drawn facing +z.</summary>
        private static void Knob(Sculpt s, Vector3 at, float r)
        {
            s.Skin = Skin.Black;
            s.Turned(at, Vector3.forward, V(0f, r * 1.25f), V(0.003f, r * 1.2f), V(0.004f, r), V(0.017f, r * 0.88f, 0.002f), V(0.018f, 0f));
            if (s.Level > 0) return;
            s.Skin = Skin.Mark;
            s.Place(at.x, at.y + r * 0.45f, at.z + 0.0182f).Box(0.0016f, r * 0.7f, 0.0008f, 0f);
        }

        private static void DoorCard(Sculpt s)
        {
            bool fine = s.Level == 0;
            // Card of dark board with a padded field, arm rest, pull, winder, pocket. It follows the door.
            s.Skin = Skin.Grey;
            s.Bend = p => Cab.OnSide(new Vector3(p.x, p.y, -0.045f - p.z));
            s.Home().Plate(Line.Of(s.Level, true, V(0.700f, 0.720f, 0.04f), V(1.680f, 0.720f, 0.04f), V(1.680f, 1.350f, 0.04f), V(1.230f, 1.460f, 0.1f), V(0.700f, 1.460f, 0.04f)), 0.030f, 0.010f, null, null, fine ? new[] { 0.95f, 1.15f } : null, false);
            s.Skin = Skin.Hide;
            s.Bend = p => Cab.OnSide(new Vector3(p.x, p.y, -0.064f - p.z));
            s.Plate(Line.Rect(s.Level, 0.800f, 0.180f, 0.03f, 1.160f, 1.270f), 0.018f, 0.008f, null, null, null, false);
            if (fine)
            {
                // Speaker behind a punched plate, screws round the card.
                s.Skin = Skin.Black;
                s.Plate(Line.Circle(0, 0.082f, 0.840f, 0.990f, 22), 0.016f, 0.005f, null, null, null, false);
                s.Skin = Skin.Mesh;
                s.Bend = p => Cab.OnSide(new Vector3(p.x, p.y, -0.0745f - p.z));
                s.Plate(Line.Circle(0, 0.068f, 0.840f, 0.990f, 22), 0.002f, 0f, null, null, null, false, false);
                s.Skin = Skin.Black;
                for (int i = 0; i < 5; i++) { float y = -0.044f + i * 0.022f; s.Plate(Line.Rect(2, 2f * Mathf.Sqrt(0.064f * 0.064f - y * y), 0.006f, 0f, 0.840f, 0.990f + y), 0.005f, 0f, null, null, null, false); }
                s.Skin = Skin.Zinc;
                s.Bend = null;
                foreach (Vector2 at in new[] { V(0.730f, 0.760f), V(1.200f, 0.745f), V(1.650f, 0.760f), V(1.650f, 1.310f), V(0.730f, 1.430f), V(0.730f, 1.170f) }) { Vector3 p = Cab.OnSide(new Vector3(at.x, at.y, -0.060f)); s.Bolt(p, Vector3.left, 0.0075f); }
            }
            s.Bend = null;
            s.Skin = Skin.Hide;
            s.Place(1.000f, 1.130f, 1.060f).Box(0.090f, 0.060f, 0.440f, 0.018f);
            s.Skin = Skin.Grey;
            s.Place(1.020f, 0.830f, 1.200f).Box(0.075f, 0.160f, 0.620f, 0.015f);
            s.Skin = Skin.Black;
            s.Worn = Sculpt.Touched;
            s.Bar(new Vector3(1.055f, 1.250f, 1.470f), new Vector3(1.010f, 1.250f, 1.470f), 0.020f, 0.004f, 12);
            s.Bar(new Vector3(1.015f, 1.250f, 1.470f), new Vector3(1.010f, 1.180f, 1.415f), 0.008f, 0.002f, 8);
            s.Bar(new Vector3(1.015f, 1.180f, 1.415f), new Vector3(0.975f, 1.180f, 1.415f), 0.012f, 0.003f, 10);
            if (fine)
            {
                // Pull to shut the door, dish of the opener.
                s.Home();
                s.Pipe(0.011f, 0.025f, new Vector3(1.050f, 1.225f, 1.085f), new Vector3(0.985f, 1.225f, 1.085f), new Vector3(0.985f, 1.225f, 1.270f), new Vector3(1.050f, 1.225f, 1.270f));
                s.Place(1.050f, 1.400f, 0.870f).Box(0.010f, 0.062f, 0.150f, 0.006f);
                s.Place(1.045f, 1.440f, 1.560f).Box(0.030f, 0.030f, 0.016f, 0.004f);
            }
            s.Worn = Sculpt.New;
            s.Skin = Skin.Steel;
            s.Place(1.040f, 1.400f, 0.870f).Box(0.018f, 0.030f, 0.110f, 0.006f);
            // Grab handle on the pillar.
            s.Skin = Skin.Rubber;
            s.Home();
            s.Pipe(0.014f, 0.03f, new Vector3(0.985f, 1.600f, 1.800f), new Vector3(0.935f, 1.610f, 1.755f), new Vector3(0.905f, 1.960f, 1.650f), new Vector3(0.945f, 1.980f, 1.690f));
        }

        private static void Switch(Sculpt s, Vector3 at, Quaternion turn, bool lit)
        {
            s.Within(at, turn, () =>
            {
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0f).Box(0.040f, 0.056f, 0.008f, 0.003f);
                s.Skin = Skin.Grey;
                s.Place(0f, 0f, 0.006f, lit ? 9f : -9f, 0f, 0f).Box(0.028f, 0.044f, 0.012f, 0.004f);
                s.Skin = lit ? Skin.Needle : Skin.Mark;
                s.Place(0f, 0.012f, 0.0125f, lit ? 9f : -9f, 0f, 0f).Box(0.012f, 0.005f, 0.001f, 0f);
            });
        }

        private static void Dash(Sculpt s)
        {
            bool fine = s.Level == 0;
            // Two bodies, drawn from the side: painted sheet for foot and face, and a padded top that hangs over it.
            s.Skin = Skin.Inner;
            s.SideOn(0f).Extrude(Line.Of(s.Level, true, V(1.880f, 0.980f), V(1.760f, 1.000f, 0.04f), V(1.660f, 1.180f, 0.03f), V(1.640f, 1.405f), V(1.880f, 1.405f)), 2.056f, 0.006f);
            s.Skin = Skin.Plastic;
            s.SideOn(0f).Extrude(Line.Of(s.Level, true, V(1.880f, 1.402f), V(1.630f, 1.402f, 0.010f), V(1.560f, 1.440f, 0.025f), V(1.570f, 1.492f, 0.025f), V(1.700f, 1.520f, 0.05f), V(1.900f, 1.535f)), 2.060f, 0.010f);
            if (fine)
            {
                // Seam along the front of the padding, screws in the sheet, slots that keep the screen clear.
                s.Skin = Skin.Hide;
                s.Bar(new Vector3(-1.015f, 1.494f, 1.574f), new Vector3(1.015f, 1.494f, 1.574f), 0.0032f, 0f, 5);
                s.Skin = Skin.Zinc;
                for (int i = 0; i < 9; i++) { float x = -0.980f + i * 0.245f; if (Mathf.Abs(x - 0.160f) > 0.30f) s.Bolt(Face(x, 1.193f), new Vector3(0f, 0.09f, -1f), 0.0065f); }
                foreach (float x in new[] { -0.980f, -0.830f, 0.460f, 0.980f }) s.Bolt(Face(x, 1.388f), new Vector3(0f, 0.09f, -1f), 0.0065f);
                s.Skin = Skin.Slit;
                foreach (float x in new[] { -0.520f, 0.520f }) for (int i = 0; i < 3; i++) s.Place(x, 1.5262f + i * 0.0015f, 1.800f + i * 0.020f).Box(0.620f, 0.004f, 0.009f, 0f);
            }
            // A strip of hide along the face, held by a row of studs, and the sheet with the job under its clip.
            s.Skin = Skin.Hide;
            foreach (float x in new[] { -0.930f, 0.735f }) s.Place(Face(x, 1.392f, 0.003f), FaceTurn).Box(x < 0f ? 0.170f : 0.560f, 0.022f, 0.010f, 0.004f);
            if (fine)
                s.Within(new Vector3(0.560f, 1.5225f, 1.715f), Quaternion.Euler(-9f, 11f, 0f), () =>
                {
                    s.Skin = Skin.Wood;
                    s.Place(0f, 0.002f, 0f).Box(0.225f, 0.005f, 0.170f, 0.002f);
                    s.Skin = Skin.White;
                    s.Place(0f, 0.0052f, -0.004f).Box(0.200f, 0.0012f, 0.148f, 0f);
                    s.Skin = Skin.Slit;
                    for (int i = 0; i < 8; i++) s.Place(i % 3 == 2 ? -0.030f : -0.006f, 0.0061f, 0.040f - i * 0.0125f).Box(i % 3 == 2 ? 0.110f : 0.160f, 0.0004f, 0.0022f, 0f);
                    s.Skin = Skin.Steel;
                    s.Place(0f, 0.010f, 0.072f).Box(0.090f, 0.010f, 0.022f, 0.003f);
                });
            // Hood over the dials.
            s.Skin = Skin.Rubber;
            s.Within(Panel, PanelTilt, () =>
            {
                Line hood = Line.Of(s.Level, true, V(-0.264f, -0.095f, 0.03f), V(0.264f, -0.095f, 0.03f), V(0.250f, 0.107f, 0.05f), V(-0.250f, 0.107f, 0.05f));
                s.Place(0f, 0f, 0.030f).Plate(hood, 0.130f, 0.006f, new[] { hood.Grown(-0.020f) });
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0f).Plate(hood.Grown(-0.010f), 0.012f, 0f, null, null, null, false, false);
                if (!fine) return;
                s.Skin = Skin.Zinc;
                foreach (float x in new[] { -0.222f, 0.222f }) s.Bolt(new Vector3(x, -0.068f, 0.006f), Vector3.forward, 0.0045f);
            });
            for (int i = 0; i < 2; i++) Gauge(s, Dial(i), LargeRadius, i == 0 ? 30 : 12, i == 0 ? 5 : 2, i == 0 ? new[] { 0, 5, 10, 15, 20, 25, 30 } : new[] { 0, 20, 40, 60, 80, 100, 120 });
            // Two small ones, for what the simulation also knows: how much of the brakes is used, and the pull of the winch.
            for (int i = 0; i < 2; i++) Gauge(s, SmallDial(i), SmallRadius, 10, 5, i == 0 ? new[] { 0, 50, 100 } : new[] { 0, PullEnd / 2, PullEnd });
            if (fine)
            {
                s.Skin = Skin.Mark;
                void Says(Vector3 dial, string word, float r, float size) => s.Within(dial, PanelTilt, () => Marks.Word(s, new Vector3(0f, -r * 0.52f, 0.0018f), word, size, true));
                Says(Dial(0), "RPM X100", LargeRadius, 0.0030f);
                Says(Dial(1), "KM/H", LargeRadius, 0.0036f);
                Says(SmallDial(0), "%", SmallRadius, 0.0020f);
                Says(SmallDial(1), "KN", SmallRadius, 0.0024f);
                s.Within(Panel, PanelTilt, () =>
                {
                    Marks.Word(s, new Vector3(0.200f, -0.030f, 0.0078f), "BRAKE", 0.0040f, true);
                    Marks.Word(s, new Vector3(-0.200f, -0.030f, 0.0078f), "WINCH", 0.0040f, true);
                    Marks.Word(s, new Vector3(0f, 0.066f, 0.0078f), "GEAR", 0.0030f, true);
                });
            }

            // Middle, in a dark frame: a screen in a rubber case, two rows of switches, radio, three knobs.
            s.Skin = Skin.Black;
            s.Place(Face(0.160f, 1.295f), FaceTurn).Box(0.580f, 0.196f, 0.024f, 0.008f);
            s.Within(Pod, ScreenTurn, () =>
            {
                s.Skin = Skin.Rubber;
                s.Place(0f, 0f, 0.004f).Plate(Line.Rect(s.Level, 0.215f, 0.132f, 0.016f), 0.024f, 0.005f, null, null, null, false);
                s.Skin = Skin.Shut;
                s.Place(0f, 0.006f, 0.0165f).Plate(Line.Rect(s.Level, 0.176f, 0.098f, 0.006f), 0.002f, 0f, null, null, null, false, false);
                s.Skin = Skin.Grey;
                if (fine) for (int i = 0; i < 6; i++) s.Place(-0.070f + i * 0.028f, -0.055f, 0.0165f).Box(0.018f, 0.009f, 0.005f, 0.0015f);
                // Its foot on the padding, and the lead that goes down behind it.
                s.Skin = Skin.Black;
                s.Place(0f, -0.070f, -0.012f).Box(0.110f, 0.030f, 0.050f, 0.006f);
                if (fine) s.Pipe(0.004f, 0.02f, new Vector3(0.070f, -0.030f, -0.012f), new Vector3(0.078f, -0.060f, -0.040f), new Vector3(0.078f, -0.110f, -0.050f));
            });
            // Below it in the frame an open tray for papers, with a lip that holds them.
            s.Within(Face(0.000f, 1.318f, 0.012f), FaceTurn, () =>
            {
                s.Skin = Skin.Slit;
                s.Place(0f, 0.004f, 0.0005f).Box(0.200f, 0.104f, 0.002f, 0f);
                s.Skin = Skin.Rubber;
                s.Place(0f, -0.036f, 0.010f).Box(0.206f, 0.036f, 0.020f, 0.005f);
                if (!fine) return;
                s.Skin = Skin.White;
                s.Place(-0.020f, 0.004f, 0.006f, 0f, 0f, 3f).Box(0.120f, 0.070f, 0.0015f, 0f);
                s.Skin = Skin.Hide;
                s.Place(0.052f, 0.000f, 0.007f, 0f, 0f, -2f).Box(0.062f, 0.078f, 0.008f, 0.002f);
            });
            for (int r = 0; r < 2; r++) for (int i = 0; i < 5; i++) Switch(s, Face(0.165f + i * 0.056f, 1.355f - r * 0.068f, 0.013f), FaceTurn, false);
            s.Within(Face(0.000f, 1.223f, 0.012f), FaceTurn, () =>
            {
                s.Skin = Skin.Grey;
                s.Place(0f, 0f, 0.004f).Box(0.205f, 0.044f, 0.020f, 0.004f);
                // A speaker, not a second dead screen.
                s.Skin = Skin.Slit;
                for (int i = 0; i < 4; i++) s.Place(0f, 0.012f - i * 0.0055f, 0.0143f).Box(0.090f, 0.0026f, 0.001f, 0f);
                foreach (float x in new[] { -0.082f, 0.082f }) Knob(s, new Vector3(x, 0f, 0.013f), 0.0125f);
                s.Skin = Skin.Black;
                if (fine) for (int i = 0; i < 6; i++) s.Place(-0.0425f + i * 0.017f, -0.016f, 0.0148f).Box(0.013f, 0.007f, 0.004f, 0.001f);
            });
            foreach (float x in new[] { 0.190f, 0.277f, 0.364f }) s.Within(Face(x, 1.225f, 0.012f), FaceTurn, () =>
            {
                Knob(s, Vector3.zero, 0.0165f);
                if (!fine) return;
                s.Skin = Skin.Mark;
                for (int i = 0; i < 7; i++) { Quaternion q = Quaternion.Euler(0f, 0f, i * 40f - 120f); s.Place(q * new Vector3(0f, 0.0245f, 0.0008f), q).Box(0.0013f, 0.004f, 0.0006f, 0f); }
            });
            // Two knobs of the parking brake: pull to hold.
            foreach (Vector2 k in new[] { V(-0.190f, 1.330f), V(-0.190f, 1.250f) }) s.Within(Face(k.x, k.y), FaceTurn, () =>
            {
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0f).Box(0.066f, 0.066f, 0.010f, 0.003f);
                s.Skin = Skin.Steel;
                s.Bar(Vector3.zero, new Vector3(0f, 0f, 0.034f), 0.006f, 0f, 8);
                s.Skin = k.y > 1.30f ? Skin.Damper : Skin.Hook;
                s.LeastSides = fine ? 14 : 3;
                s.Turned(new Vector3(0f, 0f, 0.026f), Vector3.forward, V(0f, 0.012f), V(0.006f, 0.024f, 0.002f), V(0.016f, 0.024f, 0.003f), V(0.018f, 0f));
                s.LeastSides = 3;
            });
            foreach (float x in new[] { -0.930f, 0.560f, 0.930f }) Vent(s, Face(x, 1.330f, 0.004f), FaceTurn);
            // Glove box with a joint round it, hinges and catch; rail to hold on to.
            s.Skin = Skin.Slit;
            s.Place(Face(0.730f, 1.225f), FaceTurn).Box(0.500f, 0.112f, 0.004f, 0f);
            s.Skin = Skin.Inner;
            s.Place(Face(0.730f, 1.225f, 0.004f), FaceTurn).Box(0.490f, 0.102f, 0.012f, 0.005f);
            s.Skin = Skin.Steel;
            s.Worn = Sculpt.Touched;
            s.Place(Face(0.730f, 1.256f, 0.014f), FaceTurn).Box(0.050f, 0.022f, 0.014f, 0.004f);
            s.Worn = Sculpt.New;
            if (fine) { s.Skin = Skin.Black; foreach (float x in new[] { 0.560f, 0.900f }) s.Bar(Face(x - 0.03f, 1.174f, 0.008f), Face(x + 0.03f, 1.174f, 0.008f), 0.006f, 0f, 6); }
            s.Skin = Skin.Rubber;
            s.Home();
            s.Pipe(0.014f, 0.03f, new Vector3(0.480f, 1.405f, 1.600f), new Vector3(0.480f, 1.412f, 1.535f), new Vector3(0.940f, 1.412f, 1.535f), new Vector3(0.940f, 1.405f, 1.600f));
            Handset(s);
        }

        /// <summary>Two-way radio's handset in its clip, with a coiled lead.</summary>
        private static void Handset(Sculpt s)
        {
            bool fine = s.Level == 0;
            const float x = -0.262f;
            s.Within(Face(x, 1.255f, 0.018f), FaceTurn, () =>
            {
                s.Skin = Skin.Plastic;
                s.Place(0f, 0f, 0f).Plate(Line.Of(s.Level, true, V(-0.024f, -0.055f, 0.010f), V(0.024f, -0.055f, 0.010f), V(0.031f, 0.055f, 0.014f), V(-0.031f, 0.055f, 0.014f)), 0.034f, 0.006f, null, null, null, false);
                if (!fine) return;
                s.Skin = Skin.Slit;
                for (int i = 0; i < 5; i++) s.Place(0f, 0.008f + i * 0.008f, 0.0172f).Box(0.034f, 0.003f, 0.0008f, 0f);
                s.Skin = Skin.Grey;
                s.Place(0.031f, 0.005f, 0f).Box(0.008f, 0.040f, 0.018f, 0.003f);
            });
            s.Skin = Skin.Rubber;
            s.Within(new Vector3(x, 1.030f, 1.690f), Quaternion.Euler(4f, 0f, 0f), () => { s.Place(0f, 0f, 0f); s.Coil(0.010f, 0.0030f, 13f, 0.160f); });
        }

        private static void Vent(Sculpt s, Vector3 at, Quaternion turn)
        {
            s.Within(at, turn, () =>
            {
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0.006f).Plate(Line.Rect(s.Level, 0.130f, 0.090f, 0.012f), 0.016f, 0.004f, new[] { Line.Rect(s.Level, 0.110f, 0.070f, 0.008f) });
                s.Skin = Skin.Grey;
                for (int i = 0; i < 5; i++) s.Place(0f, -0.028f + i * 0.014f, 0.004f, 35f, 0f, 0f).Box(0.110f, 0.002f, 0.014f, 0f);
                if (s.Level == 0) s.Place(0f, 0f, 0.013f).Box(0.012f, 0.018f, 0.006f, 0.002f);
            });
        }

        private static void Gauge(Sculpt s, Vector3 at, float r, int marks, int every, int[] figures)
        {
            s.Within(at, PanelTilt, () =>
            {
                s.LeastSides = s.Level == 0 ? 28 : 10;
                s.Skin = Skin.Dial;
                s.Place(0f, 0f, 0f).Plate(Line.Circle(s.Level, r, 0f, 0f, 28), 0.002f, 0f, null, null, null, false, false);
                s.Skin = Skin.Chrome;
                s.Bend = null;
                s.Turned(Vector3.zero, Vector3.forward, V(0.001f, r * 1.07f), V(0.010f, r * 1.05f, 0.002f), V(0.010f, r * 0.99f, 0.002f), V(0.001f, r * 0.97f));
                s.LeastSides = 3;
                if (s.Level > 0) return;
                for (int i = 0; i <= marks; i++)
                {
                    bool major = i % every == 0;
                    Quaternion q = Turn(i / (float)marks);
                    s.Skin = i > marks * 0.88f && marks > 20 ? Skin.Needle : Skin.Mark;
                    s.Place(q * new Vector3(0f, r * (major ? 0.86f : 0.89f), 0.0016f), q).Plate(Line.Rect(2, major ? 0.0028f : 0.0014f, r * (major ? 0.15f : 0.09f), 0f), 0.0004f, 0f, null, null, null, false, false);
                }
                s.Skin = Skin.Mark;
                for (int i = 0; i < figures.Length; i++) Marks.Text(s, Turn(i / (float)(figures.Length - 1)) * new Vector3(0f, r * 0.64f, 0.0018f), figures[i].ToString(), r * 0.080f, true);
            });
        }

        /// <summary>Turn of a needle that points up, for a value from 0 to 1. Seen by the driver it goes clockwise from the lower left.</summary>
        public static Quaternion Turn(float value) => Quaternion.Euler(0f, 0f, Sweep * (value - 0.5f));

        private static void Seats(Sculpt s)
        {
            bool fine = s.Level == 0;
            foreach (float x in new[] { SeatX, 0.470f, 0.830f })
            {
                bool driver = x == SeatX;
                float w = driver ? 0.520f : 0.350f, wing = driver ? 0.095f : 0.060f, mid = fine ? w - wing * 2f + 0.012f : w;
                Quaternion lie = Quaternion.Euler(-6f, 0f, 0f), lean = Quaternion.Euler(-11f, 0f, 0f);
                // Cloth in the middle; the wings that hold one on a slope are covered in something that lasts.
                s.Skin = Skin.Cloth;
                s.Within(new Vector3(x, 1.055f, 0.930f), lie, () => { s.Home(); s.Cushion(mid, 0.130f, 0.500f, 0.040f, 0.016f); });
                s.Within(new Vector3(x, 1.430f, 0.650f), lean, () => { s.Home(); s.Cushion(mid * 0.98f, 0.640f, 0.105f, 0.040f, 0.018f); });
                s.Skin = Skin.Hide;
                if (fine)
                {
                    foreach (float e in new[] { -1f, 1f })
                    {
                        s.Within(new Vector3(x + e * (w - wing) * 0.5f, 1.066f, 0.930f), lie, () => { s.Home(); s.Cushion(wing, 0.155f, 0.505f, 0.036f, 0.006f); });
                        s.Within(new Vector3(x + e * (w - wing) * 0.49f, 1.415f, 0.664f), lean, () => { s.Home(); s.Cushion(wing, 0.600f, 0.140f, 0.036f, 0.006f); });
                    }
                    // Seams across the cloth.
                    s.Skin = Skin.Rubber;
                    // They follow the swell of the cushion: highest in its middle.
                    void Seam(float reach, float high, float puff, float along, float half, bool flat)
                    {
                        var way = new Vector3[7];
                        for (int i = 0; i < 7; i++)
                        {
                            float t = i / 3f - 1f, over = high + puff * (1f - t * t * 0.86f) * (1f - along * along / (half * half)) + 0.0005f;
                            way[i] = flat ? new Vector3(t * reach, over, along) : new Vector3(t * reach, along, over);
                        }
                        s.Home();
                        s.Pipe(0.0032f, 0f, way);
                    }
                    foreach (float z in new[] { -0.110f, 0.050f }) s.Within(new Vector3(x, 1.055f, 0.930f), lie, () => Seam(mid * 0.46f, 0.065f, 0.016f, z, 0.250f, true));
                    foreach (float y in new[] { -0.150f, 0.030f, 0.200f }) s.Within(new Vector3(x, 1.430f, 0.650f), lean, () => Seam(mid * 0.45f, 0.0525f, 0.018f, y, 0.320f, false));
                    s.Skin = Skin.Hide;
                }
                s.Within(new Vector3(x, 1.850f, 0.560f), Quaternion.Euler(-8f, 0f, 0f), () => { s.Home(); s.Cushion(0.270f, 0.170f, 0.085f, 0.036f, 0.010f); });
                s.Skin = Skin.Steel;
                foreach (float e in new[] { -0.060f, 0.060f }) s.Bar(new Vector3(x + e, 1.690f, 0.590f), new Vector3(x + e, 1.800f, 0.568f), 0.007f, 0f, 6);
                s.Skin = Skin.Black;
                s.Place(x, 0.960f, 0.900f).Box(w * 0.92f, 0.045f, 0.440f, 0.010f);
                if (driver)
                {
                    // Air spring in folds, on rails; lever and knob for height and weight.
                    s.Skin = Skin.Rubber;
                    if (fine)
                        for (int i = 0; i < 4; i++) s.Lying(0.750f + i * 0.058f).Plate(Line.Rect(0, 0.360f, 0.330f, 0.07f, x, 0.900f), 0.056f, 0.016f);
                    else s.Place(x, 0.810f, 0.900f).Box(0.360f, 0.230f, 0.330f, 0.012f);
                    s.Skin = Skin.Black;
                    s.Place(x - 0.290f, 1.030f, 0.960f).Box(0.030f, 0.060f, 0.300f, 0.010f);
                    if (fine)
                    {
                        s.Skin = Skin.Steel;
                        foreach (float e in new[] { -0.160f, 0.160f }) s.Place(x + e, 0.668f, 0.930f).Box(0.040f, 0.030f, 0.560f, 0.004f);
                        s.Skin = Skin.Black;
                        s.Worn = Sculpt.Touched;
                        s.Pipe(0.008f, 0.03f, new Vector3(x - 0.140f, 0.930f, 1.120f), new Vector3(x - 0.140f, 0.930f, 1.200f), new Vector3(x + 0.140f, 0.930f, 1.200f), new Vector3(x + 0.140f, 0.930f, 1.120f));
                        s.Worn = Sculpt.New;
                        s.Within(new Vector3(x + 0.268f, 1.020f, 0.960f), Quaternion.Euler(0f, 90f, 0f), () => { Knob(s, Vector3.zero, 0.026f); Knob(s, new Vector3(-0.090f, 0f, 0f), 0.016f); });
                        // Arm rest folded down.
                        s.Skin = Skin.Hide;
                        s.Within(new Vector3(x + 0.300f, 1.285f, 0.830f), Quaternion.identity, () => { s.Home(); s.Cushion(0.062f, 0.058f, 0.330f, 0.022f, 0.003f); });
                        s.Skin = Skin.Black;
                        s.Bar(new Vector3(x + 0.245f, 1.285f, 0.690f), new Vector3(x + 0.310f, 1.285f, 0.690f), 0.018f, 0.003f, 10);
                    }
                }
                else s.Place(x, 0.790f, 0.880f).Box(w * 0.86f, 0.300f, 0.380f, 0.014f);
                Belt(s, x, driver);
            }
        }

        private static void Belt(Sculpt s, float x, bool driver)
        {
            // Belt over the back, its buckle beside the seat.
            float over = x + (driver ? -0.200f : 0.130f), buckle = x + (driver ? 0.222f : -0.140f);
            s.Skin = Skin.Rubber;
            s.Place(over, 1.440f, 0.740f, -11f, 0f, 0f).Box(0.046f, 0.600f, 0.006f, 0.001f);
            if (s.Level > 0) return;
            s.Place(over, 1.120f, 0.880f, 62f, 0f, 0f).Box(0.046f, 0.180f, 0.005f, 0.001f);
            s.Skin = Skin.Steel;
            s.Place(over, 1.200f, 0.802f, -11f, 0f, 0f).Box(0.060f, 0.070f, 0.006f, 0.002f);
            s.Skin = Skin.Black;
            s.Place(buckle, 1.115f, 0.790f, 24f, 0f, 0f).Box(0.030f, 0.140f, 0.018f, 0.004f);
            s.Place(buckle, 1.190f, 0.823f, 24f, 0f, 0f).Box(0.044f, 0.066f, 0.024f, 0.005f);
            s.Skin = Skin.Red;
            s.Place(buckle, 1.225f, 0.838f, 24f, 0f, 0f).Box(0.034f, 0.004f, 0.015f, 0.001f);
        }

        private static void Controls(Sculpt s)
        {
            // Column with two stalks.
            Vector3 away = WheelTilt * Vector3.forward;
            s.Skin = Skin.Plastic;
            s.Bar(WheelAt + away * 0.050f, WheelAt + away * 0.330f, 0.048f, 0.010f, 14);
            s.Skin = Skin.Black;
            if (s.Level == 0)
            {
                // Shroud over the lock with its key, joint of the column at the floor.
                s.Skin = Skin.Grey;
                s.Within(WheelAt, WheelTilt, () => s.Place(0f, -0.006f, 0.135f).Box(0.118f, 0.104f, 0.150f, 0.020f));
                s.Skin = Skin.Steel;
                Vector3 across = WheelTilt * Vector3.right, up = WheelTilt * Vector3.up, key = WheelAt + away * 0.150f + across * 0.058f - up * 0.012f;
                s.Bar(key, key + across * 0.012f, 0.014f, 0.002f, 12);
                s.Place(key + across * 0.026f, WheelTilt).Box(0.030f, 0.004f, 0.012f, 0.001f);
                s.Skin = Skin.Plastic;
                s.Place(key + across * 0.050f, WheelTilt).Box(0.030f, 0.008f, 0.026f, 0.003f);
                s.Skin = Skin.Rubber;
                s.Turned(WheelAt + away * 0.330f, away, V(0f, 0.060f), V(0.020f, 0.050f), V(0.040f, 0.062f), V(0.060f, 0.052f), V(0.080f, 0.066f));
                // Ends of the stalks.
                foreach (float side in new[] { -1f, 1f }) { Vector3 tip = WheelAt + away * 0.075f + WheelTilt * new Vector3(side * 0.175f, 0.030f, 0f), from = WheelAt + away * 0.085f; s.Skin = Skin.Grey; s.Bar(Vector3.Lerp(from, tip, 0.72f), Vector3.Lerp(from, tip, 1.02f), 0.0115f, 0.003f, 8); }
            }
            s.Skin = Skin.Black;
            foreach (float side in new[] { -1f, 1f }) s.Bar(WheelAt + away * 0.085f, WheelAt + away * 0.075f + WheelTilt * new Vector3(side * 0.175f, 0.030f, 0f), 0.008f, 0.003f, 8);
            // Gear lever, lever of the transfer case, lock switch, brake valve.
            void Lever(Vector3 foot, Vector3 head, float knob, Skin colour)
            {
                s.Skin = Skin.Rubber;
                s.Turned(foot, head - foot, V(-0.010f, 0.058f), V(0.018f, 0.052f, 0.01f), V(0.030f, 0.040f), V(0.040f, 0.044f), V(0.060f, 0.026f), V(0.070f, 0.030f), V(0.095f, 0.013f), V(0.096f, 0.008f));
                s.Skin = Skin.Steel;
                s.Bar(foot, head, 0.0085f, 0f, 8);
                s.Skin = colour;
                s.LeastSides = s.Level == 0 ? 14 : 3;
                s.Turned(head - (head - foot).Unit() * 0.020f, head - foot, V(0f, 0.012f), V(0.010f, knob * 0.75f, 0.01f), V(0.030f, knob, 0.02f), V(0.052f, knob * 0.70f, 0.02f), V(0.060f, 0f));
                s.LeastSides = 3;
            }
            s.Skin = Skin.Black;
            s.Place(-0.110f, 0.868f, 1.380f).Box(0.200f, 0.018f, 0.330f, 0.005f);
            Lever(new Vector3(-0.115f, 0.872f, 1.440f), new Vector3(-0.150f, 1.215f, 1.330f), 0.027f, Skin.Plastic);
            Lever(new Vector3(-0.060f, 0.872f, 1.300f), new Vector3(-0.070f, 1.060f, 1.240f), 0.020f, Skin.Hook);
            Lever(new Vector3(-0.165f, 0.872f, 1.280f), new Vector3(-0.185f, 1.040f, 1.225f), 0.018f, Skin.Damper);
            if (s.Level == 0) Console(s);
            // Pedals on arms.
            foreach (float x in new[] { SeatX - 0.150f, SeatX, SeatX + 0.150f })
            {
                bool right = x > SeatX + 0.1f;
                s.Skin = Skin.Black;
                s.Bar(new Vector3(x, 1.020f, 1.780f), new Vector3(x, 0.785f, 1.655f), 0.010f, 0f, 8);
                if (s.Level == 0 && right)
                {
                    // Plate on the bulkhead that the arms hang from.
                    s.Place(SeatX, 1.020f, 1.795f).Box(0.400f, 0.070f, 0.030f, 0.004f);
                    s.Bar(new Vector3(SeatX - 0.190f, 1.020f, 1.776f), new Vector3(SeatX + 0.190f, 1.020f, 1.776f), 0.011f, 0f, 8);
                }
                s.Skin = Skin.Rubber;
                s.Place(x, right ? 0.760f : 0.780f, right ? 1.660f : 1.642f, right ? 34f : 28f, 0f, 0f).Box(right ? 0.055f : 0.080f, right ? 0.170f : 0.075f, 0.016f, 0.005f);
                for (int i = 0; i < 4; i++) s.Place(new Vector3(x, right ? 0.760f : 0.780f, right ? 1.660f : 1.642f) + Quaternion.Euler(right ? 34f : 28f, 0f, 0f) * new Vector3(0f, (i - 1.5f) * (right ? 0.036f : 0.017f), -0.010f), Quaternion.Euler(right ? 34f : 28f, 0f, 0f)).Box(right ? 0.046f : 0.068f, 0.006f, 0.006f, 0f);
            }
            // Fire extinguisher beside the seat.
            s.Skin = Skin.Hook;
            s.Turned(new Vector3(-0.900f, 0.660f, 0.620f), Vector3.up, V(0f, 0f), V(0f, 0.052f, 0.01f), V(0.290f, 0.052f, 0.03f), V(0.320f, 0.018f, 0.01f), V(0.345f, 0.018f));
            s.Skin = Skin.Black;
            s.Place(-0.900f, 1.010f, 0.640f).Box(0.024f, 0.030f, 0.090f, 0.004f);
            if (s.Level > 0) return;
            foreach (float y in new[] { 0.750f, 0.900f }) s.Turned(new Vector3(-0.900f, y, 0.620f), Vector3.up, V(0f, 0.0535f), V(0.018f, 0.0535f));
            s.Home();
            s.Pipe(0.008f, 0.03f, new Vector3(-0.900f, 1.000f, 0.660f), new Vector3(-0.900f, 1.000f, 0.700f), new Vector3(-0.880f, 0.780f, 0.690f));
            s.Skin = Skin.White;
            s.Bend = p => { float a = p.x / 0.053f; return new Vector3(-0.900f + 0.0528f * Mathf.Sin(a), p.y, 0.620f + 0.0528f * Mathf.Cos(a)); };
            s.Home().Plate(Line.Rect(0, 0.090f, 0.080f, 0.004f, 0f, 0.832f), 0.0006f, 0f, null, new[] { -0.02f, 0.02f }, null, false, false);
            s.Bend = null;
        }

        /// <summary>What is bolted on the hump: plate of the levers with the gears on it, guarded switches of the locks, a tray for what one carries.</summary>
        private static void Console(Sculpt s)
        {
            s.Skin = Skin.Zinc;
            foreach (float x in new[] { -0.200f, -0.020f }) foreach (float z in new[] { 1.225f, 1.535f }) s.Bolt(new Vector3(x, 0.877f, z), Vector3.up, 0.0065f);
            // Pattern of the gears beside the lever.
            s.Within(new Vector3(-0.045f, 0.8775f, 1.470f), Quaternion.LookRotation(Vector3.up, Vector3.forward), () =>
            {
                s.Skin = Skin.Mark;
                foreach (float x in new[] { -0.016f, 0f, 0.016f }) s.Place(x, 0f, 0f).Box(0.0012f, 0.030f, 0.0006f, 0f);
                s.Place(0f, 0f, 0f).Box(0.032f, 0.0012f, 0.0006f, 0f);
                string signs = "R13524";
                for (int i = 0; i < 6; i++) Marks.Text(s, new Vector3((1 - i % 3) * 0.016f, i < 3 ? 0.0215f : -0.0215f, 0.0004f), signs[i].ToString(), 0.0042f, true);
            });
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(0.055f, 0.878f, 1.280f + i * 0.062f);
                Switch(s, at, Quaternion.Euler(-90f, 0f, 0f), false);
                // Hoop over the switch, so that a knee does not throw it.
                s.Skin = Skin.Hook;
                s.Home();
                s.Pipe(0.003f, 0.008f, at + new Vector3(-0.026f, 0f, 0f), at + new Vector3(-0.026f, 0.026f, 0f), at + new Vector3(0.026f, 0.026f, 0f), at + new Vector3(0.026f, 0f, 0f));
            }
            // Tray with two rings for cups.
            s.Skin = Skin.Black;
            s.Lying(0.888f).Plate(Line.Rect(0, 0.180f, 0.340f, 0.022f, 0.120f, 1.690f), 0.050f, 0.005f, new[] { Line.Circle(0, 0.041f, 0.120f, 1.600f, 18), Line.Circle(0, 0.041f, 0.120f, 1.700f, 18) });
            s.Skin = Skin.Steel;
            s.Turned(new Vector3(0.120f, 0.866f, 1.600f), Vector3.up, V(0f, 0f), V(0f, 0.034f), V(0.110f, 0.038f, 0.004f), V(0.112f, 0.034f), V(0.104f, 0.033f), V(0.100f, 0f));
            // Foot rest beside the clutch.
            s.Skin = Skin.Black;
            s.Worn = Sculpt.Touched;
            s.Place(SeatX - 0.285f, 0.715f, 1.655f, 38f, 0f, 0f).Box(0.090f, 0.220f, 0.014f, 0.004f);
            s.Worn = Sculpt.New;
        }

        /// <summary>The steering wheel round its own middle; the driver looks along +z of its frame.</summary>
        public static void SteeringWheel(Sculpt s)
        {
            const float r = 0.225f;
            bool fine = s.Level == 0;
            s.Skin = Skin.Rubber;
            var way = new List<Sculpt.Frame>();
            int n = s.Level == 0 ? 40 : 16;
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); way.Add(new Sculpt.Frame(d * r, d, Vector3.forward)); }
            s.Home().Sweep(Line.Circle(s.Level, 0.0175f, 0f, 0f, s.Level == 0 ? 10 : 6), way, false, true);
            // Three spokes, dished towards the middle; pad with the horn.
            foreach (float a in new[] { 0f, 180f, 270f })
            {
                Quaternion q = Quaternion.Euler(0f, 0f, a);
                s.Skin = Skin.Alloy;
                s.Within(Vector3.zero, q, () =>
                {
                    s.Bend = p => new Vector3(p.x, p.y * Mathf.Lerp(1f, 0.62f, (p.x - 0.05f) / 0.17f), p.z + 0.034f * Mathf.Clamp01((r - p.x) / 0.15f));
                    s.Home().Plate(Line.Rect(s.Level, 0.180f, 0.052f, 0.004f, 0.130f, 0f), 0.006f, 0.001f, s.Level == 0 ? new[] { Line.Circle(1, 0.009f, 0.115f, 0f, 10), Line.Circle(1, 0.007f, 0.148f, 0f, 10) } : null, new[] { 0.075f, 0.10f, 0.18f });
                    s.Bend = null;
                });
            }
            s.Skin = Skin.Plastic;
            s.Place(0f, -0.006f, 0.030f).Plate(Line.Of(s.Level, true, V(-0.082f, 0.045f, 0.03f), V(-0.060f, -0.062f, 0.03f), V(0.060f, -0.062f, 0.03f), V(0.082f, 0.045f, 0.03f)), 0.046f, 0.012f);
            s.Bar(new Vector3(0f, 0f, 0.050f), new Vector3(0f, 0f, 0.090f), 0.042f, 0.004f, 14);
            if (!fine) return;
            // Grips where the hands lie, a little thicker, with a seam at each end.
            foreach (float middle in new[] { 25f, 155f, 270f })
            {
                float span = middle == 270f ? 16f : 26f;
                var grip = new List<Sculpt.Frame>();
                for (int i = 0; i <= 8; i++) { float a = (middle + span * (i / 4f - 1f)) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); grip.Add(new Sculpt.Frame(d * r, d, Vector3.forward)); }
                s.Skin = Skin.Hide;
                s.Home().Sweep(Line.Circle(0, 0.0192f, 0f, 0f, 10), grip, true);
            }
            // Horn in the pad, screws, one pod of switches on each arm.
            s.Skin = Skin.Grey;
            s.Turned(new Vector3(0f, -0.006f, 0.008f), Vector3.back, V(0f, 0.036f), V(0.004f, 0.035f, 0.002f), V(0.006f, 0.026f, 0.004f), V(0.0045f, 0f));
            foreach (float side in new[] { -1f, 1f }) s.Place(side * 0.104f, 0f, 0.012f).Box(0.036f, 0.030f, 0.012f, 0.004f);
            s.Skin = Skin.Mark;
            foreach (float side in new[] { -1f, 1f }) foreach (float e in new[] { -0.007f, 0.007f }) s.Place(side * 0.104f, e, 0.0056f).Box(0.010f, 0.0016f, 0.0008f, 0f);
        }

        /// <summary>A needle that points up, round its own middle.</summary>
        public static void Needle(Sculpt s)
        {
            s.Skin = Skin.Needle;
            s.Place(0f, 0.020f, 0.005f).Plate(Line.Of(0, true, V(-0.0020f, -0.034f), V(0.0020f, -0.034f), V(0.0008f, 0.040f), V(-0.0008f, 0.040f)), 0.0012f, 0f, null, null, null, false);
            s.Skin = Skin.Black;
            s.Bar(new Vector3(0f, 0f, 0.002f), new Vector3(0f, 0f, 0.009f), 0.0075f, 0.001f, 12);
        }
    }
}
