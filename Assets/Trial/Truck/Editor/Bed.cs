using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>The load bed: planks on cross bearers, on consoles of its own above the frame; pressed drop sides, headboard, tailgate, guards, lamps.</summary>
    public static class Bed
    {
        private const float Front = Plan.BedFront, End = Plan.BedBack, Floor = Plan.BedFloor, Half = 1.200f, Middle = (Front + End) * 0.5f, Length = Front - End, Top = 1.415f;
        private static Vector3 V(float x, float y, float r = 0f) => new Vector3(x, y, r);

        public static void Build(Sculpt s)
        {
            Base(s);
            s.Note("bed base");
            Sides(s);
            s.Note("bed sides");
            Headboard(s);
            s.Note("headboard");
            Guards(s);
            s.Note("rear guards");
            Tail(s);
            s.Note("tail");
        }

        private static void Base(Sculpt s)
        {
            s.Density = 0.7f;
            // Planks with steel strips between them.
            const int planks = 9;
            float wide = (Half * 2f - 0.02f) / planks;
            for (int i = 0; i < planks; i++)
            {
                float x = -Half + 0.01f + wide * (i + 0.5f);
                s.Skin = Skin.Wood;
                s.Place(x, Floor - 0.0225f, Middle).Box(wide - 0.012f, 0.045f, Length - 0.02f, 0.005f);
                if (i == planks - 1) continue;
                s.Skin = Skin.Steel;
                s.Place(x + wide * 0.5f, Floor - 0.004f, Middle).Box(0.030f, 0.006f, Length - 0.02f, 0.0015f);
                s.Skin = Skin.Zinc;
                for (int k = 0; k < 8; k++) s.Bolt(new Vector3(x + wide * 0.5f, Floor - 0.001f, Front - 0.22f - k * 0.48f), Vector3.up, 0.007f);
            }
            s.Density = 0.6f;
            s.Skin = Skin.Black;
            s.Both(side =>
            {
                s.Skin = Skin.Black;
                // Long bearers, consoles on the frame with bolts, wood between.
                s.Place(0f, 0f, Middle).Extrude(Line.Sheet(s.Level, 0.008f, V(0.350f, 0.690f), V(0.455f, 0.690f, 0.012f), V(0.455f, 0.500f, 0.012f), V(0.350f, 0.500f)), Length - 0.04f, 0f, true);
                foreach (float z in new[] { -0.28f, -1.95f, -3.20f })
                {
                    s.SideOn(0.470f).Plate(Line.Of(s.Level, true, V(z - 0.12f, 0.180f, 0.03f), V(z + 0.12f, 0.180f, 0.03f), V(z + 0.16f, 0.660f, 0.03f), V(z - 0.16f, 0.660f, 0.03f)), 0.014f, 0.003f);
                    s.Place(0.420f, 0.425f, z).Box(0.090f, 0.150f, 0.220f, 0.006f);
                    s.Skin = Skin.Zinc;
                    foreach (float y in new[] { 0.225f, 0.300f, 0.540f, 0.620f }) foreach (float e in new[] { -0.075f, 0.075f }) s.Bolt(new Vector3(0.478f, y, z + e), Vector3.right, 0.011f);
                    s.Skin = Skin.Black;
                }
            });
            // Cross bearers: channels whose ends rise to the side rail.
            for (int i = 0; i < 8; i++)
            {
                float z = Front - 0.10f - i * (Length - 0.20f) / 7f;
                s.FrontOn(z).Plate(Line.Of(s.Level, true, V(-Half, 0.792f), V(-Half, 0.735f, 0.01f), V(-0.72f, 0.692f, 0.10f), V(0.72f, 0.692f, 0.10f), V(Half, 0.735f, 0.01f), V(Half, 0.792f)), 0.007f, 0f);
                s.Place(0f, 0.788f, z - 0.027f).Box(Half * 2f - 0.02f, 0.007f, 0.054f, 0f);
                s.Lying(0.694f).Plate(Line.Rect(s.Level, 1.42f, 0.050f, 0f, 0f, z - 0.026f), 0.007f, 0f);
            }
            s.Density = 1f;
        }

        private static void Sides(Sculpt s)
        {
            s.Both(side =>
            {
                // Side rail with a row of lashing hooks and reflectors.
                s.Skin = Skin.Paint;
                s.Place(0f, 0f, Middle).Extrude(Line.Sheet(s.Level, 0.005f, V(Half - 0.030f, Floor + 0.004f), V(Half + 0.046f, Floor + 0.004f, 0.010f), V(Half + 0.046f, 0.722f, 0.010f), V(Half - 0.010f, 0.722f)), Length + 0.03f, 0f);
                if (s.Level < 2)
                    for (int i = 0; i < 8; i++)
                    {
                        s.Skin = Skin.Black;
                        s.Home();
                        float z = Front - 0.30f - i * 0.455f;
                        s.Pipe(0.006f, 0.02f, new Vector3(Half + 0.046f, 0.765f, z - 0.035f), new Vector3(Half + 0.068f, 0.752f, z - 0.035f), new Vector3(Half + 0.068f, 0.752f, z + 0.035f), new Vector3(Half + 0.046f, 0.765f, z + 0.035f));
                    }
                foreach (float z in new[] { -0.70f, -1.95f, -3.25f }) { s.Skin = Skin.Amber; s.Place(Half + 0.050f, 0.810f, z).Box(0.010f, 0.036f, 0.090f, 0.004f); }

                // Posts: front, middle, back.
                foreach (float z in new[] { Front - 0.030f, Middle, End + 0.030f })
                {
                    s.Skin = Skin.Paint;
                    s.Place(Half + 0.014f, (Floor + Top) * 0.5f + 0.012f, z).Box(0.070f, Top - Floor + 0.024f, 0.076f, 0.008f);
                    s.Skin = Skin.Black;
                    s.Place(Half + 0.014f, Top + 0.030f, z).Box(0.078f, 0.012f, 0.084f, 0.004f);
                }
                // Two boards that fold down.
                float each = Middle - (End + 0.030f) - 0.092f;
                foreach (float z in new[] { (Front - 0.030f + Middle) * 0.5f, (End + 0.030f + Middle) * 0.5f }) Board(s, new Vector3(Half + 0.016f, 0f, z), Quaternion.Euler(0f, 90f, 0f), each, 5, Floor + 0.016f, Top);
            });
            // Tailgate between the last posts.
            Board(s, new Vector3(0f, 0f, End - 0.002f), Quaternion.Euler(0f, 180f, 0f), Half * 2f - 0.055f, 6, Floor + 0.016f, Top);
        }

        /// <summary>A pressed steel board with ribs, a hollow edge above and below, hinges and catches. Drawn facing +z.</summary>
        private static void Board(Sculpt s, Vector3 at, Quaternion turn, float wide, int ribs, float low, float top)
        {
            s.Within(at, turn, () =>
            {
                float h = top - low, y = (low + top) * 0.5f;
                s.Skin = Skin.Paint;
                s.Place(0f, y, -0.004f).Plate(Line.Rect(s.Level, wide, h - 0.03f, 0.006f), 0.012f, 0f, null, null, null, true, false);
                // Upper and lower edge: folded over to a box.
                foreach (float e in new[] { top - 0.030f, low + 0.024f })
                    s.Place(0f, e, 0.004f).Box(wide, e > y ? 0.060f : 0.048f, 0.046f, 0.008f);
                foreach (float e in new[] { -1f, 1f }) s.Place(e * (wide * 0.5f - 0.018f), y, 0.004f).Box(0.036f, h - 0.09f, 0.040f, 0.007f);
                // Upright ribs, wide at the foot, and one bead along the middle between them.
                float gap = (wide - 0.036f) / ribs;
                for (int i = 1; i < ribs; i++)
                {
                    float x = -wide * 0.5f + 0.018f + gap * i;
                    s.Place(0f, 0f, 0.013f).Plate(Line.Of(s.Level, true, V(x - 0.044f, low + 0.044f), V(x + 0.044f, low + 0.044f), V(x + 0.030f, top - 0.056f), V(x - 0.030f, top - 0.056f)), 0.030f, 0.013f, null, null, null, false);
                }
                for (int i = 0; i < ribs; i++)
                {
                    float x = -wide * 0.5f + 0.018f + gap * (i + 0.5f);
                    s.Place(x, y - 0.005f, 0.0065f).Plate(Line.Rect(Mathf.Min(2, s.Level + 1), gap - 0.150f, 0.050f, 0.024f), 0.016f, 0.008f, null, null, null, false);
                }
                // Hinges on the lower edge.
                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * wide * 0.40f;
                    s.Skin = Skin.Black;
                    s.Place(x, low + 0.050f, 0.030f).Box(0.050f, 0.130f, 0.010f, 0.003f);
                    s.Bar(new Vector3(x - 0.040f, low - 0.022f, 0.034f), new Vector3(x + 0.040f, low - 0.022f, 0.034f), 0.014f, 0f, 8);
                    s.Skin = Skin.Zinc;
                    foreach (float e in new[] { 0.060f, 0.095f }) s.Bolt(new Vector3(x, low + e, 0.035f), Vector3.forward, 0.008f);
                }
                // Catches at both ends: plate, lever, hook to the post.
                foreach (float e in new[] { -1f, 1f })
                {
                    float x = e * (wide * 0.5f - 0.055f);
                    s.Skin = Skin.Black;
                    s.Place(x, top - 0.115f, 0.030f).Box(0.090f, 0.075f, 0.010f, 0.003f);
                    s.Skin = Skin.Steel;
                    s.Bar(new Vector3(x, top - 0.100f, 0.030f), new Vector3(x, top - 0.100f, 0.054f), 0.016f, 0.003f, 8);
                    s.Place(new Vector3(x - e * 0.012f, top - 0.150f, 0.050f), Quaternion.Euler(0f, 0f, e * 8f)).Box(0.022f, 0.130f, 0.012f, 0.004f);
                    s.Place(x + e * 0.050f, top - 0.100f, 0.046f).Box(0.100f, 0.022f, 0.012f, 0.003f);
                }
            });
        }

        private static void Headboard(Sculpt s)
        {
            // Steel sheet to the height of the sides, a guard of bars above it for the cab and the pipes.
            const float high = 2.060f, z = Front - 0.018f;
            s.Skin = Skin.Paint;
            s.Place(0f, (Floor + Top) * 0.5f, z).Box(Half * 2f - 0.05f, Top - Floor, 0.008f, 0.001f);
            foreach (float y in new[] { Floor + 0.030f, 1.130f, Top }) s.Place(0f, y, z + 0.014f).Box(Half * 2f - 0.05f, 0.050f, 0.032f, 0.008f);
            for (int i = 0; i < 5; i++) s.Place(-0.92f + i * 0.46f, (Floor + Top) * 0.5f, z + 0.016f).Box(0.060f, Top - Floor - 0.06f, 0.026f, 0.008f);
            s.Skin = Skin.Black;
            s.Home();
            s.Pipe(0.026f, 0.10f, new Vector3(-Half + 0.045f, Top, z), new Vector3(-Half + 0.045f, high, z), new Vector3(Half - 0.045f, high, z), new Vector3(Half - 0.045f, Top, z));
            foreach (float x in new[] { -0.69f, -0.23f, 0.23f, 0.69f }) s.Bar(new Vector3(x, Top, z), new Vector3(x, high, z), 0.018f, 0f, 8);
            foreach (float y in new[] { 1.625f, 1.845f }) s.Bar(new Vector3(-Half + 0.045f, y, z), new Vector3(Half - 0.045f, y, z), 0.015f, 0f, 8);
            // Work lamp looking back over the bed.
            s.Within(new Vector3(0.46f, high + 0.030f, z - 0.02f), Quaternion.Euler(12f, 180f, 0f), () => { s.Skin = Skin.Black; s.Place(0f, 0.012f, -0.030f).Box(0.050f, 0.030f, 0.030f, 0.004f); Cab.RoundLamp(s, new Vector3(0f, 0.075f, 0f), 0.062f, 0.070f, false); });
        }

        private static void Guards(Sculpt s)
        {
            s.Both(side =>
            {
                // One guard over both rear wheels: flat on top, folded down in front and behind.
                const float x = 1.035f, w = 0.430f, y = 0.640f;
                float front = Plan.AxleZ[1] + 0.660f, back = Plan.AxleZ[2] - 0.660f;
                s.Skin = Skin.Black;
                s.SideOn(x).Extrude(Line.Sheet(s.Level, 0.005f, V(front + 0.050f, 0.300f), V(front - 0.030f, 0.520f, 0.10f), V(front - 0.200f, y, 0.12f), V(back + 0.200f, y, 0.12f), V(back + 0.030f, 0.520f, 0.10f), V(back - 0.050f, 0.300f)), w, 0f, s.Level < 1);
                s.SideOn(x + w * 0.5f).Extrude(Line.Sheet(s.Level, 0.012f, V(front + 0.050f, 0.300f), V(front - 0.030f, 0.520f, 0.10f), V(front - 0.200f, y, 0.12f), V(back + 0.200f, y, 0.12f), V(back + 0.030f, 0.520f, 0.10f), V(back - 0.050f, 0.300f)), 0.016f, 0.003f, true);
                foreach (float z in new[] { front - 0.32f, -1.95f, back + 0.32f }) s.Bar(new Vector3(0.460f, 0.585f, z), new Vector3(x + 0.10f, 0.585f, z), 0.020f, 0f, 8);
                // Flap on a hinge bar behind the last wheel, short one in front.
                s.Skin = Skin.Rubber;
                s.Bend = p => new Vector3(p.x, p.y, back - 0.062f + p.z - 0.05f * Mathf.Pow(0.32f - p.y, 2f));
                s.Home().Plate(Line.Of(s.Level, true, V(x - w * 0.5f, -0.330f, 0.02f), V(x + w * 0.5f, -0.330f, 0.02f), V(x + w * 0.5f, 0.330f), V(x - w * 0.5f, 0.330f)), 0.010f, 0.002f, null, null, s.Level == 0 ? Plan.Steps(-0.3f, 0.3f, 5) : null);
                s.Bend = null;
                s.FrontOn(front + 0.060f).Plate(Line.Rect(s.Level, w, 0.270f, 0.015f, x, 0.190f), 0.010f, 0.002f);
                s.Skin = Skin.Steel;
                foreach (float z in new[] { back - 0.052f, front + 0.068f }) s.Place(x, 0.315f, z - 0.004f).Box(w, 0.032f, 0.008f, 0.002f);
                s.Skin = Skin.Zinc;
                for (int i = 0; i < 4; i++) s.Bolt(new Vector3(x - 0.165f + i * 0.110f, 0.315f, back - 0.060f), Vector3.back, 0.008f);
            });
        }

        private static void Tail(Sculpt s)
        {
            // Lamp carriers under the bed, three chambers each, behind a guard.
            s.Both(side =>
            {
                s.Skin = Skin.Black;
                s.Place(0.955f, 0.600f, End + 0.035f).Box(0.420f, 0.185f, 0.075f, 0.010f);
                foreach (float x in new[] { 0.80f, 1.10f }) s.Place(x, 0.705f, End + 0.060f).Box(0.050f, 0.060f, 0.060f, 0.004f);
                float at = 1.095f;
                foreach (Skin colour in new[] { Skin.Amber, Skin.Red, Skin.White })
                {
                    float w = colour == Skin.Red ? 0.130f : 0.095f;
                    s.Skin = Skin.Chrome;
                    s.Place(at - (colour == Skin.Red ? 0.018f : 0f), 0.600f, End - 0.006f).Box(w + 0.008f, 0.118f, 0.010f, 0.002f);
                    s.Skin = colour;
                    s.Place(at - (colour == Skin.Red ? 0.018f : 0f), 0.600f, End - 0.020f).Box(w, 0.110f, 0.030f, 0.010f);
                    at -= colour == Skin.Amber ? 0.105f : 0.138f;
                }
                s.Skin = Skin.Black;
                s.Home();
                foreach (float y in new[] { 0.565f, 0.635f }) s.Pipe(0.005f, 0.02f, new Vector3(0.752f, y, End), new Vector3(0.752f, y, End - 0.052f), new Vector3(1.158f, y, End - 0.052f), new Vector3(1.158f, y, End));
                s.Skin = Skin.Red;
                s.Place(1.120f, 0.775f, End - 0.024f).Box(0.110f, 0.046f, 0.010f, 0.003f);
                // Step on the corner of the frame.
                s.Skin = Skin.Black;
                s.Place(0.600f, 0.120f, End + 0.010f).Box(0.260f, 0.020f, 0.100f, 0.004f);
                s.Bar(new Vector3(0.490f, 0.120f, End + 0.03f), new Vector3(0.490f, 0.330f, End + 0.03f), 0.012f, 0f, 6);
                s.Bar(new Vector3(0.710f, 0.120f, End + 0.03f), new Vector3(0.710f, 0.510f, End + 0.03f), 0.012f, 0f, 6);
            });
            // Rear rail of the bed, with number plate left blank and its lamp.
            s.Skin = Skin.Paint;
            s.Place(0f, (Floor + 0.722f) * 0.5f, End - 0.010f).Box(Half * 2f + 0.09f, Floor - 0.722f + 0.010f, 0.030f, 0.006f);
            s.Skin = Skin.Alloy;
            s.Place(-0.300f, 0.600f, End - 0.018f).Box(0.340f, 0.200f, 0.006f, 0.002f);
            s.Skin = Skin.Black;
            s.Place(-0.300f, 0.600f, End - 0.010f).Box(0.360f, 0.220f, 0.010f, 0.003f);
            s.Place(-0.300f, 0.722f, End - 0.036f).Box(0.120f, 0.022f, 0.046f, 0.005f);
            // Air and light couplings for a trailer.
            foreach (float x in new[] { 0.250f, 0.335f, 0.420f })
            {
                s.Skin = x > 0.4f ? Skin.Plastic : Skin.Zinc;
                s.Bar(new Vector3(x, 0.425f, End), new Vector3(x, 0.425f, End - 0.055f), 0.026f, 0.006f, 10);
                s.Skin = x < 0.3f ? Skin.Hook : x < 0.4f ? Skin.Damper : Skin.Black;
                s.Place(x, 0.425f, End - 0.060f).Box(0.050f, 0.058f, 0.016f, 0.006f);
            }
            s.Skin = Skin.Black;
            s.Place(0.335f, 0.425f, End + 0.005f).Box(0.290f, 0.100f, 0.012f, 0.004f);
        }
    }
}
