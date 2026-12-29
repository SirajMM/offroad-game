using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>The cab from inside: simple, but everything a driver needs is there and in reach.</summary>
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
        public static Vector3 Dial(int i) => Panel + PanelTilt * new Vector3(i == 0 ? 0.092f : -0.092f, 0f, 0.012f);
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

        private static void Shell(Sculpt s)
        {
            // Floor with ribbed rubber, hump over the engine, back wall, roof lining, door cards.
            s.Skin = Skin.Rubber;
            s.Lying(0.640f).Plate(Line.Rect(s.Level, 2.10f, 1.42f, 0.03f, 0f, 1.18f), 0.012f, 0f, null, null, null, false);
            s.Lying(0.640f).Plate(Line.Rect(s.Level, 2.10f, 1.42f, 0.03f, 0f, 1.18f), 0.010f, 0f);
            s.Skin = Skin.Plastic;
            s.FrontOn(1.52f).Plate(Line.Of(s.Level, true, V(-0.250f, 0.640f), V(0.250f, 0.640f), V(0.215f, 0.860f, 0.05f), V(-0.215f, 0.860f, 0.05f)), 0.780f, 0.030f);
            s.Skin = Skin.Cloth;
            s.Place(0f, 1.22f, 0.478f).Box(2.04f, 1.10f, 0.020f, 0.008f);
            s.Lying(2.262f).Plate(Line.Rect(s.Level, 1.86f, 1.12f, 0.08f, 0f, 1.06f), 0.020f, 0.008f, null, null, null, true);
            foreach (float z in new[] { 0.78f, 1.30f }) s.Place(0f, 2.246f, z).Box(1.80f, 0.014f, 0.022f, 0.004f);
            // Console over the screen with switches and a lamp.
            s.Skin = Skin.Plastic;
            s.Place(0f, 2.205f, 1.520f, 14f, 0f, 0f).Box(1.100f, 0.090f, 0.230f, 0.020f);
            for (int i = 0; i < 6; i++) Switch(s, new Vector3(-0.330f + i * 0.055f, 2.160f, 1.475f), Quaternion.Euler(76f, 180f, 0f), i == 2);
            s.Skin = Skin.White;
            s.Place(0.200f, 2.158f, 1.490f, 14f, 0f, 0f).Box(0.130f, 0.012f, 0.070f, 0.004f);
            // Sun blinds.
            s.Skin = Skin.Cloth;
            foreach (float x in new[] { -0.520f, 0.520f }) s.Place(x, 2.140f, 1.640f, -34f, 0f, 0f).Box(0.480f, 0.150f, 0.018f, 0.008f);
            s.Both(side =>
            {
                // Door card with arm rest, pull, winder, pocket. It follows the door.
                s.Skin = Skin.Plastic;
                s.Bend = p => Cab.OnSide(new Vector3(p.x, p.y, -0.045f - p.z));
                s.Home().Plate(Line.Of(s.Level, true, V(0.700f, 0.720f, 0.04f), V(1.680f, 0.720f, 0.04f), V(1.680f, 1.350f, 0.04f), V(1.230f, 1.460f, 0.1f), V(0.700f, 1.460f, 0.04f)), 0.030f, 0.010f, null, null, s.Level == 0 ? new[] { 0.95f, 1.15f } : null, false);
                s.Skin = Skin.Cloth;
                s.Bend = p => Cab.OnSide(new Vector3(p.x, p.y, -0.064f - p.z));
                s.Plate(Line.Rect(s.Level, 0.800f, 0.180f, 0.03f, 1.160f, 1.270f), 0.014f, 0.006f, null, null, null, false);
                s.Bend = null;
                s.Skin = Skin.Plastic;
                s.Place(1.000f, 1.130f, 1.060f).Box(0.090f, 0.060f, 0.440f, 0.018f);
                s.Place(1.020f, 0.830f, 1.200f).Box(0.075f, 0.160f, 0.620f, 0.015f);
                s.Skin = Skin.Black;
                s.Bar(new Vector3(1.055f, 1.250f, 1.470f), new Vector3(1.010f, 1.250f, 1.470f), 0.020f, 0.004f, 12);
                s.Bar(new Vector3(1.015f, 1.250f, 1.470f), new Vector3(1.010f, 1.180f, 1.415f), 0.008f, 0.002f, 8);
                s.Bar(new Vector3(1.015f, 1.180f, 1.415f), new Vector3(0.975f, 1.180f, 1.415f), 0.012f, 0.003f, 10);
                s.Skin = Skin.Steel;
                s.Place(1.045f, 1.400f, 0.870f).Box(0.018f, 0.030f, 0.110f, 0.006f);
                // Grab handle on the pillar.
                s.Skin = Skin.Rubber;
                s.Home();
                s.Pipe(0.014f, 0.03f, new Vector3(0.985f, 1.600f, 1.800f), new Vector3(0.935f, 1.610f, 1.755f), new Vector3(0.905f, 1.960f, 1.650f), new Vector3(0.945f, 1.980f, 1.690f));
            });
        }

        private static void Switch(Sculpt s, Vector3 at, Quaternion turn, bool lit)
        {
            s.Within(at, turn, () =>
            {
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0f).Box(0.040f, 0.056f, 0.008f, 0.003f);
                s.Skin = Skin.Plastic;
                s.Place(0f, 0f, 0.006f, lit ? 9f : -9f, 0f, 0f).Box(0.028f, 0.044f, 0.012f, 0.004f);
                s.Skin = lit ? Skin.Needle : Skin.Mark;
                s.Place(0f, 0.012f, 0.0125f, lit ? 9f : -9f, 0f, 0f).Box(0.010f, 0.004f, 0.001f, 0f);
            });
        }

        private static void Dash(Sculpt s)
        {
            // One long body, drawn from the side: foot, face, ledge, padded top.
            s.Skin = Skin.Plastic;
            s.SideOn(0f).Extrude(Line.Of(s.Level, true, V(1.880f, 0.980f), V(1.760f, 1.000f, 0.04f), V(1.660f, 1.180f, 0.03f), V(1.640f, 1.400f, 0.02f), V(1.560f, 1.440f, 0.025f), V(1.570f, 1.492f, 0.025f), V(1.700f, 1.520f, 0.05f), V(1.900f, 1.535f)), 2.060f, 0.010f);
            // Hood over the dials.
            s.Skin = Skin.Rubber;
            s.Within(Panel, PanelTilt, () =>
            {
                Line hood = Line.Of(s.Level, true, V(-0.235f, -0.095f, 0.03f), V(0.235f, -0.095f, 0.03f), V(0.215f, 0.092f, 0.06f), V(-0.215f, 0.092f, 0.06f));
                s.Place(0f, 0f, 0.030f).Plate(hood, 0.130f, 0.006f, new[] { hood.Grown(-0.020f) });
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0f).Plate(hood.Grown(-0.010f), 0.012f, 0f, null, null, null, false, false);
            });
            for (int i = 0; i < 2; i++) Gauge(s, Dial(i), 0.072f, i == 0 ? 25 : 12, i == 0 ? 5 : 2, i == 0 ? new[] { 0, 5, 10, 15, 20, 25 } : new[] { 0, 20, 40, 60, 80, 100, 120 });
            foreach (float x in new[] { 0f, 0.192f, -0.192f }) foreach (float y in new[] { -0.045f, 0.035f }) SmallGauge(s, Panel + PanelTilt * new Vector3(x, y, 0.012f), x == 0f ? 0.017f : 0.022f, x * 7f + y * 90f);

            // Middle: radio, switches in two rows, vents, warning lamps.
            Quaternion face = Quaternion.Euler(-5f, 180f, 0f);
            s.Skin = Skin.Black;
            s.Place(new Vector3(0.130f, 1.300f, 1.640f), face).Box(0.480f, 0.200f, 0.024f, 0.008f);
            for (int r = 0; r < 2; r++) for (int i = 0; i < 6; i++) Switch(s, new Vector3(-0.030f + i * 0.052f, 1.345f - r * 0.068f, 1.627f + r * 0.006f), face, r == 0 && i == 1 || r == 1 && i == 4);
            s.Within(new Vector3(0.130f, 1.225f, 1.633f), face, () =>
            {
                s.Skin = Skin.Plastic;
                s.Place(0f, 0f, 0.004f).Box(0.190f, 0.052f, 0.022f, 0.004f);
                s.Skin = Skin.Dial;
                s.Place(0f, 0.004f, 0.016f).Box(0.090f, 0.024f, 0.002f, 0f);
                s.Skin = Skin.Black;
                foreach (float x in new[] { -0.075f, 0.075f }) s.Bar(new Vector3(x, 0f, 0.014f), new Vector3(x, 0f, 0.030f), 0.012f, 0.002f, 12);
            });
            foreach (float x in new[] { -0.930f, 0.560f, 0.930f }) Vent(s, new Vector3(x, 1.330f, 1.632f), face);
            // Glove box with catch, rail to hold on to.
            s.Skin = Skin.Plastic;
            s.Place(new Vector3(0.700f, 1.190f, 1.652f), Quaternion.Euler(-9f, 180f, 0f)).Box(0.480f, 0.170f, 0.026f, 0.012f);
            s.Skin = Skin.Steel;
            s.Place(new Vector3(0.700f, 1.245f, 1.626f), face).Box(0.050f, 0.022f, 0.014f, 0.004f);
            s.Skin = Skin.Rubber;
            s.Home();
            s.Pipe(0.014f, 0.03f, new Vector3(0.430f, 1.405f, 1.600f), new Vector3(0.430f, 1.412f, 1.535f), new Vector3(0.940f, 1.412f, 1.535f), new Vector3(0.940f, 1.405f, 1.600f));
            // Two-way radio on a hook, coiled lead.
            s.Skin = Skin.Plastic;
            s.Place(new Vector3(0.400f, 1.270f, 1.622f), face).Box(0.060f, 0.115f, 0.038f, 0.010f);
            s.Skin = Skin.Rubber;
            s.Within(new Vector3(0.400f, 1.060f, 1.650f), Quaternion.identity, () => { s.Place(0f, 0f, 0f); s.Coil(0.011f, 0.0032f, 14f, 0.150f); });
        }

        private static void Vent(Sculpt s, Vector3 at, Quaternion turn)
        {
            s.Within(at, turn, () =>
            {
                s.Skin = Skin.Black;
                s.Place(0f, 0f, 0.006f).Plate(Line.Rect(s.Level, 0.130f, 0.090f, 0.012f), 0.016f, 0.004f, new[] { Line.Rect(s.Level, 0.110f, 0.070f, 0.008f) });
                for (int i = 0; i < 5; i++) s.Place(0f, -0.028f + i * 0.014f, 0.004f, 35f, 0f, 0f).Box(0.110f, 0.002f, 0.014f, 0f);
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
                for (int i = 0; i < figures.Length; i++) Number(s, Turn(i / (float)(figures.Length - 1)) * new Vector3(0f, r * 0.64f, 0.0018f), figures[i].ToString(), r * 0.15f);
            });
        }

        /// <summary>Turn of a needle that points up, for a value from 0 to 1. Seen by the driver it goes clockwise from the lower left.</summary>
        public static Quaternion Turn(float value) => Quaternion.Euler(0f, 0f, Sweep * (value - 0.5f));

        private static void SmallGauge(Sculpt s, Vector3 at, float r, float value)
        {
            s.Within(at, PanelTilt, () =>
            {
                s.Skin = Skin.Dial;
                s.Place(0f, 0f, 0f).Plate(Line.Circle(s.Level, r, 0f, 0f, 16), 0.002f, 0f, null, null, null, false, false);
                s.Skin = Skin.Chrome;
                s.Turned(Vector3.zero, Vector3.forward, V(0.001f, r * 1.12f), V(0.006f, r * 1.06f), V(0.006f, r * 0.96f), V(0.001f, r * 0.95f));
                s.Skin = Skin.Mark;
                if (s.Level > 0) return;
                for (int i = 0; i < 3; i++) { Quaternion q = Quaternion.Euler(0f, 0f, 60f - i * 60f); s.Place(q * new Vector3(0f, r * 0.80f, 0.0016f), q).Plate(Line.Rect(2, 0.0014f, r * 0.22f, 0f), 0.0004f, 0f, null, null, null, false, false); }
            });
        }

        /// <summary>Figures from straight strokes, as on old instruments.</summary>
        private static void Number(Sculpt s, Vector3 at, string text, float size)
        {
            // Strokes: top, upper right, lower right, bottom, lower left, upper left, middle.
            string[] strokes = { "012345", "12", "01643", "01623", "5612", "05623", "056234", "012", "0123456", "012356" };
            float w = size * 0.55f, step = size * 0.85f, t = size * 0.15f;
            for (int i = 0; i < text.Length; i++)
            {
                // The panel is turned round to face the driver, so its x runs to the left.
                float x = at.x - (i - (text.Length - 1) * 0.5f) * step;
                foreach (char c in strokes[text[i] - '0'])
                {
                    int k = c - '0';
                    Vector2 p = k == 0 ? new Vector2(0f, size) : k == 1 ? new Vector2(w, size * 0.5f) : k == 2 ? new Vector2(w, -size * 0.5f) : k == 3 ? new Vector2(0f, -size) : k == 4 ? new Vector2(-w, -size * 0.5f) : k == 5 ? new Vector2(-w, size * 0.5f) : default;
                    bool flat = k == 0 || k == 3 || k == 6;
                    s.Place(x - p.x * 0.5f, at.y + p.y * 0.5f, at.z).Plate(Line.Rect(2, flat ? w + t : t, flat ? t : size * 0.5f, 0f), 0.0004f, 0f, null, null, null, false, false);
                }
            }
        }

        private static void Seats(Sculpt s)
        {
            foreach (float x in new[] { SeatX, 0.470f, 0.830f })
            {
                bool driver = x == SeatX;
                float w = driver ? 0.520f : 0.360f;
                s.Skin = Skin.Cloth;
                s.Within(new Vector3(x, 1.055f, 0.930f), Quaternion.Euler(-6f, 0f, 0f), () => { s.Home(); s.Cushion(w, 0.130f, 0.500f, 0.050f, 0.018f); });
                s.Within(new Vector3(x, 1.430f, 0.650f), Quaternion.Euler(-11f, 0f, 0f), () => { s.Home(); s.Cushion(w * 0.96f, 0.640f, 0.110f, 0.045f, 0.022f); });
                s.Within(new Vector3(x, 1.850f, 0.560f), Quaternion.Euler(-8f, 0f, 0f), () => { s.Home(); s.Cushion(0.270f, 0.170f, 0.085f, 0.036f, 0.010f); });
                s.Skin = Skin.Steel;
                foreach (float e in new[] { -0.060f, 0.060f }) s.Bar(new Vector3(x + e, 1.690f, 0.590f), new Vector3(x + e, 1.800f, 0.568f), 0.007f, 0f, 6);
                s.Skin = Skin.Black;
                s.Place(x, 0.960f, 0.900f).Box(w * 0.92f, 0.045f, 0.440f, 0.010f);
                if (driver)
                {
                    s.Skin = Skin.Rubber;
                    for (int i = 0; i < 5; i++) s.Place(x, 0.720f + i * 0.045f, 0.900f).Box(0.360f - (i % 2) * 0.030f, 0.043f, 0.330f - (i % 2) * 0.030f, 0.012f);
                    s.Skin = Skin.Black;
                    s.Place(x - 0.290f, 1.030f, 0.960f).Box(0.030f, 0.060f, 0.300f, 0.010f);
                }
                else s.Place(x, 0.790f, 0.880f).Box(w * 0.86f, 0.300f, 0.380f, 0.014f);
                // Belt over the back.
                s.Skin = Skin.Rubber;
                s.Place(x + (driver ? -0.200f : 0.130f), 1.440f, 0.712f, -11f, 0f, 0f).Box(0.046f, 0.600f, 0.006f, 0.001f);
            }
        }

        private static void Controls(Sculpt s)
        {
            // Column with two stalks.
            Vector3 away = WheelTilt * Vector3.forward;
            s.Skin = Skin.Plastic;
            s.Bar(WheelAt + away * 0.050f, WheelAt + away * 0.330f, 0.048f, 0.010f, 14);
            s.Skin = Skin.Black;
            foreach (float side in new[] { -1f, 1f }) s.Bar(WheelAt + away * 0.085f, WheelAt + away * 0.075f + WheelTilt * new Vector3(side * 0.175f, 0.030f, 0f), 0.008f, 0.003f, 8);
            // Gear lever, lever of the transfer case, lock switch, brake valve.
            void Lever(Vector3 foot, Vector3 head, float knob, Skin colour)
            {
                s.Skin = Skin.Rubber;
                s.Turned(foot, head - foot, V(-0.010f, 0.058f), V(0.018f, 0.052f, 0.01f), V(0.030f, 0.040f), V(0.040f, 0.044f), V(0.060f, 0.026f), V(0.070f, 0.030f), V(0.095f, 0.013f));
                s.Skin = Skin.Steel;
                s.Bar(foot, head, 0.0085f, 0f, 8);
                s.Skin = colour;
                s.Turned(head - (head - foot).normalized * 0.020f, head - foot, V(0f, 0.012f), V(0.010f, knob * 0.75f, 0.01f), V(0.030f, knob, 0.02f), V(0.052f, knob * 0.70f, 0.02f), V(0.060f, 0f));
            }
            s.Skin = Skin.Black;
            s.Place(-0.110f, 0.868f, 1.380f).Box(0.200f, 0.018f, 0.330f, 0.005f);
            Lever(new Vector3(-0.115f, 0.872f, 1.440f), new Vector3(-0.150f, 1.215f, 1.330f), 0.027f, Skin.Plastic);
            Lever(new Vector3(-0.060f, 0.872f, 1.300f), new Vector3(-0.070f, 1.060f, 1.240f), 0.020f, Skin.Hook);
            Lever(new Vector3(-0.165f, 0.872f, 1.280f), new Vector3(-0.185f, 1.040f, 1.225f), 0.018f, Skin.Damper);
            // Pedals on arms.
            foreach (float x in new[] { SeatX - 0.150f, SeatX, SeatX + 0.150f })
            {
                bool right = x > SeatX + 0.1f;
                s.Skin = Skin.Black;
                s.Bar(new Vector3(x, 1.020f, 1.780f), new Vector3(x, 0.785f, 1.655f), 0.010f, 0f, 8);
                s.Skin = Skin.Rubber;
                s.Place(x, right ? 0.760f : 0.780f, right ? 1.660f : 1.642f, right ? 34f : 28f, 0f, 0f).Box(right ? 0.055f : 0.080f, right ? 0.170f : 0.075f, 0.016f, 0.005f);
                for (int i = 0; i < 4; i++) s.Place(new Vector3(x, right ? 0.760f : 0.780f, right ? 1.660f : 1.642f) + Quaternion.Euler(right ? 34f : 28f, 0f, 0f) * new Vector3(0f, (i - 1.5f) * (right ? 0.036f : 0.017f), -0.010f), Quaternion.Euler(right ? 34f : 28f, 0f, 0f)).Box(right ? 0.046f : 0.068f, 0.006f, 0.006f, 0f);
            }
            // Fire extinguisher beside the seat.
            s.Skin = Skin.Hook;
            s.Turned(new Vector3(-0.900f, 0.660f, 0.620f), Vector3.up, V(0f, 0f), V(0f, 0.052f, 0.01f), V(0.290f, 0.052f, 0.03f), V(0.320f, 0.018f, 0.01f), V(0.345f, 0.018f));
            s.Skin = Skin.Black;
            s.Place(-0.900f, 1.010f, 0.640f).Box(0.024f, 0.030f, 0.090f, 0.004f);
        }

        /// <summary>The steering wheel round its own middle; the driver looks along +z of its frame.</summary>
        public static void SteeringWheel(Sculpt s)
        {
            const float r = 0.225f;
            s.Skin = Skin.Rubber;
            var way = new List<Sculpt.Frame>();
            int n = s.Level == 0 ? 40 : 16;
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); way.Add(new Sculpt.Frame(d * r, d, Vector3.forward)); }
            s.Home().Sweep(Line.Circle(s.Level, 0.0165f, 0f, 0f, s.Level == 0 ? 10 : 6), way, false, true);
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
