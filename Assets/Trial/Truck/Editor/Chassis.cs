using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>What carries everything and does not move: frame, engine from below, gearboxes, tank, batteries, air, exhaust, spare wheel's carrier.</summary>
    public static class Chassis
    {
        private static Vector3 V(float x, float y, float r = 0f) => new Vector3(x, y, r);

        public static void Build(Sculpt s)
        {
            s.Density = 0.6f;
            s.MostSides = 20;
            Frame(s);
            s.Note("frame");
            Drive(s);
            s.Note("engine and gearboxes");
            s.Both(side => { for (int a = 0; a < 3; a++) SpringSeat(s, Plan.AxleZ[a], a); });
            s.Note("spring seats");
            s.Density = 1f;
            Tank(s);
            Batteries(s);
            Air(s);
            s.Note("tank, batteries, air");
            Intake(s);
            Exhaust(s);
            s.Note("intake and exhaust");
            Carrier(s);
            s.Note("spare carrier");
            s.MostSides = 32;
        }

        private static void Frame(Sculpt s)
        {
            const float top = Plan.RailTop, low = Plan.RailLow, web = 0.455f, front = 3.80f, back = -3.84f;
            s.Both(side =>
            {
                s.Skin = Skin.Black;
                // Channel, open to the inside.
                s.Place(0f, 0f, (front + back) * 0.5f).Extrude(Line.Sheet(s.Level, 0.009f, V(web - 0.080f, top), V(web, top, 0.014f), V(web, low, 0.014f), V(web - 0.080f, low)), front - back, 0f, s.Level < 2);
                // Doubling plate over the rear axles, with rivets.
                s.SideOn(web + 0.009f).Plate(Line.Of(s.Level, true, V(-0.25f, low + 0.03f, 0.02f), V(-0.10f, top - 0.03f, 0.02f), V(-3.30f, top - 0.03f, 0.02f), V(-3.42f, low + 0.03f, 0.02f)), 0.010f, 0.002f);
                s.Skin = Skin.Zinc;
                for (int i = 0; i < 12; i++) { float z = -0.42f - i * 0.245f; s.Bolt(new Vector3(web + 0.014f, top - 0.060f, z), Vector3.right, 0.0085f); s.Bolt(new Vector3(web + 0.014f, low + 0.060f, z), Vector3.right, 0.0085f); }
                foreach (float z in new[] { 0.30f, 0.55f, 1.05f, 1.35f, 2.05f, 3.05f, 3.30f }) { s.Bolt(new Vector3(web + 0.005f, top - 0.050f, z), Vector3.right, 0.0085f); s.Bolt(new Vector3(web + 0.005f, low + 0.050f, z), Vector3.right, 0.0085f); }
                // Pipes and cable along the inside, held by clips.
                if (s.Level < 2)
                {
                    s.Skin = Skin.Rubber;
                    s.Pipe(0.010f, 0.05f, new Vector3(web - 0.022f, 0.265f, 3.3f), new Vector3(web - 0.022f, 0.265f, 1.0f), new Vector3(web - 0.022f, 0.245f, 0.8f), new Vector3(web - 0.022f, 0.245f, -3.6f));
                    s.Skin = Skin.Steel;
                    s.Pipe(0.006f, 0.05f, new Vector3(web - 0.018f, 0.225f, 3.2f), new Vector3(web - 0.018f, 0.225f, -3.4f));
                    s.Skin = Skin.Black;
                    if (s.Level == 0) for (int i = 0; i < 9; i++) s.Place(web - 0.018f, 0.245f, 2.9f - i * 0.75f).Box(0.026f, 0.065f, 0.022f, 0f);
                }
            });
            // Cross members: pressed channels between the rails; round tubes where an axle needs room.
            s.Skin = Skin.Black;
            foreach (float z in new[] { 3.46f, 1.08f, -0.52f, -1.95f, -3.40f })
            {
                s.Place(0f, 0f, 0f, 0f, -90f, 0f).Extrude(Line.Sheet(s.Level, 0.008f, V(z - 0.060f, 0.315f), V(z, 0.315f, 0.012f), V(z, 0.125f, 0.012f), V(z - 0.060f, 0.125f)), 0.880f, 0f, false);
                s.Both(side => { s.Skin = Skin.Black; s.Lying(0.320f).Plate(Line.Of(s.Level, true, V(0.445f, z + 0.12f), V(0.445f, z - 0.14f), V(0.24f, z - 0.045f, 0.02f), V(0.24f, z + 0.03f, 0.02f)), 0.007f, 0.001f); });
                s.Skin = Skin.Black;
            }
            foreach (float z in new[] { 2.10f, 0.02f }) s.Bar(new Vector3(-0.45f, 0.20f, z), new Vector3(0.45f, 0.20f, z), 0.048f, 0f, 12);
            // Rear beam with the coupling jaw.
            s.Place(0f, 0.220f, -3.835f).Box(0.960f, 0.270f, 0.030f, 0.006f);
            s.Skin = Skin.Iron;
            s.Within(new Vector3(0f, 0.215f, -3.850f), Quaternion.Euler(0f, 180f, 0f), () =>
            {
                s.Place(0f, 0f, 0.010f).Box(0.200f, 0.180f, 0.022f, 0.006f);
                s.SideOn(0f).Plate(Line.Of(s.Level, true, V(0.015f, -0.060f, 0.01f), V(0.130f, -0.075f, 0.03f), V(0.150f, -0.030f, 0.02f), V(0.075f, -0.020f, 0.02f), V(0.075f, 0.020f, 0.02f), V(0.150f, 0.030f, 0.02f), V(0.130f, 0.070f, 0.03f), V(0.015f, 0.060f, 0.01f)), 0.090f, 0.008f);
                s.Bar(new Vector3(0f, -0.085f, 0.115f), new Vector3(0f, 0.125f, 0.115f), 0.019f, 0.004f, 10);
                s.Skin = Skin.Zinc;
                foreach (float x in new[] { -0.075f, 0.075f }) foreach (float y in new[] { -0.065f, 0.065f }) s.Bolt(new Vector3(x, y, 0.021f), Vector3.forward, 0.011f);
            });
            s.Both(side => Nose.Shackle(s, new Vector3(0.420f, 0.190f, -3.850f), Vector3.back, Skin.Hook));
        }

        private static void Drive(Sculpt s)
        {
            // Engine as far as it is seen from below and past the wheels.
            s.Skin = Skin.Iron;
            s.Place(0f, 0.640f, 2.800f).Box(0.480f, 0.460f, 1.060f, 0.030f);
            s.Place(0f, 0.345f, 2.860f).Box(0.360f, 0.160f, 0.980f, 0.030f);
            s.Place(-0.03f, 0.235f, 2.300f).Box(0.330f, 0.340f, 0.330f, 0.040f);
            s.Skin = Skin.Zinc;
            for (int i = 0; i < 7; i++) foreach (float side in new[] { 1f, -1f }) s.Bolt(new Vector3(side * 0.200f, 0.430f, 2.44f + i * 0.14f), Vector3.down, 0.008f);
            s.Skin = Skin.Rubber;
            s.Pipe(0.028f, 0.09f, new Vector3(0.28f, 0.52f, 3.30f), new Vector3(0.34f, 0.50f, 3.42f), new Vector3(0.34f, 0.70f, 3.50f));
            s.Skin = Skin.Iron;
            s.Bar(new Vector3(-0.300f, 0.530f, 2.55f), new Vector3(-0.300f, 0.530f, 3.05f), 0.055f, 0.01f, 10);
            // Steering box, left; its arm turns and is part of the running gear.
            s.Place(-0.525f, 0.250f, 3.29f).Box(0.130f, 0.190f, 0.190f, 0.020f);

            // Gearbox: bell, ribbed case, output.
            s.Turned(new Vector3(0f, 0.215f, 2.130f), Vector3.back, V(0f, 0.205f), V(0.020f, 0.205f, 0.005f), V(0.030f, 0.190f), V(0.200f, 0.150f, 0.02f), V(0.215f, 0.150f), V(0.220f, 0.165f), V(0.240f, 0.165f), V(0.245f, 0.140f), V(0.700f, 0.125f, 0.02f), V(0.720f, 0.070f, 0.01f), V(0.790f, 0.055f), V(0.790f, 0f));
            for (int i = 0; i < 4; i++) s.Place(0f, 0.215f, 1.79f - i * 0.10f).Box(0.300f, 0.225f, 0.016f, 0.004f);
            s.Place(0f, 0.090f, 1.640f).Box(0.220f, 0.050f, 0.420f, 0.012f);
            s.Skin = Skin.Zinc;
            s.Bolts(new Vector3(0f, 0.215f, 2.125f), Vector3.back, 0.193f, 12, 0.0085f);
            // Short shaft to the transfer case.
            s.Skin = Skin.Steel;
            s.Bar(new Vector3(0f, 0.210f, 1.345f), new Vector3(0f, 0.170f, 0.785f), 0.034f, 0.002f, 10);
            s.Skin = Skin.Iron;
            s.Turned(new Vector3(0f, 0.208f, 1.320f), new Vector3(0f, -0.07f, -1f), V(0f, 0.058f), V(0.02f, 0.058f), V(0.03f, 0.046f), V(0.09f, 0.044f), V(0.10f, 0.034f));
            s.Turned(new Vector3(0f, 0.172f, 0.810f), new Vector3(0f, 0.07f, 1f), V(0f, 0.058f), V(0.02f, 0.058f), V(0.03f, 0.046f), V(0.09f, 0.044f), V(0.10f, 0.034f));
            // Transfer case: two covers bolted together, input high, outputs low.
            Line shape = Line.Of(s.Level, true, V(-0.150f, 0.290f, 0.06f), V(0.110f, 0.300f, 0.06f), V(0.170f, 0.110f, 0.06f), V(0.320f, 0.030f, 0.07f), V(0.310f, -0.120f, 0.07f), V(0.150f, -0.160f, 0.05f), V(-0.120f, -0.155f, 0.08f), V(-0.180f, 0.040f, 0.10f));
            s.FrontOn(0.52f).Plate(shape, 0.300f, 0.035f);
            s.FrontOn(0.52f).Plate(shape.Grown(0.016f), 0.030f, 0.004f);
            s.Skin = Skin.Zinc;
            for (int i = 0; i < shape.P.Count; i += 2) { Vector2 p = shape.Offset(i, 0.006f); s.Bolt(new Vector3(p.x, p.y, 0.535f), Vector3.forward, 0.007f); }
            s.Skin = Skin.Iron;
            foreach (Vector3 at in new[] { new Vector3(0.20f, -0.03f, 0.66f), new Vector3(0f, 0.170f, 0.66f) }) s.Turned(at, Vector3.forward, V(0f, 0.090f), V(0.030f, 0.085f, 0.006f), V(0.040f, 0.060f), V(0.090f, 0.055f), V(0.090f, 0.030f));
            s.Turned(new Vector3(0f, -0.03f, 0.38f), Vector3.back, V(0f, 0.090f), V(0.030f, 0.085f, 0.006f), V(0.040f, 0.060f), V(0.090f, 0.055f), V(0.090f, 0.030f));
            // Its arms to the frame, in rubber.
            foreach (float x in new[] { -0.32f, 0.36f }) { s.Skin = Skin.Black; s.Place(x, 0.160f, 0.52f).Box(0.200f, 0.050f, 0.120f, 0.008f); s.Skin = Skin.Rubber; s.Place(x > 0f ? 0.41f : -0.41f, 0.120f, 0.52f).Box(0.060f, 0.040f, 0.100f, 0.010f); }
        }

        private static void SpringSeat(Sculpt s, float z, int axle)
        {
            if (axle == 0) { LeafHangers(s, z); return; }
            // Tower on the frame: upper seat of the spring, eye of the damper, stop of rubber.
            s.Skin = Skin.Black;
            s.Lying(0.482f).Plate(Line.Of(s.Level, true, V(0.460f, z - 0.17f), V(0.460f, z + 0.17f), V(0.660f, z + 0.10f, 0.04f), V(0.660f, z - 0.10f, 0.04f)), 0.012f, 0.002f);
            foreach (float e in new[] { -0.105f, 0.105f })
                s.FrontOn(z + e).Plate(Line.Of(s.Level, true, V(0.462f, 0.130f, 0.01f), V(0.500f, 0.130f, 0.01f), V(0.655f, 0.420f, 0.02f), V(0.655f, 0.480f, 0.005f), V(0.462f, 0.480f)), 0.010f, 0.002f);
            s.SideOn(0.466f).Plate(Line.Rect(s.Level, 0.330f, 0.330f, 0.03f, z, 0.290f), 0.012f, 0.002f);
            s.Bar(new Vector3(0.580f, 0.476f, z), new Vector3(0.580f, 0.440f, z), 0.108f, 0.006f, 14);
            Vector3 eye = Plan.DamperHigh(axle, 1f);
            s.Place(eye.x - 0.055f, eye.y + 0.005f, eye.z).Box(0.140f, 0.060f, 0.055f, 0.006f);
            s.Skin = Skin.Rubber;
            s.Turned(new Vector3(0.420f, 0.090f, z), Vector3.down, V(0f, 0.042f), V(0.030f, 0.046f, 0.010f), V(0.070f, 0.026f, 0.015f), V(0.075f, 0f));
            s.Skin = Skin.Zinc;
            foreach (float y in new[] { 0.180f, 0.290f, 0.400f }) foreach (float e in new[] { -0.140f, 0.140f }) s.Bolt(new Vector3(0.472f, y, z + e), Vector3.right, 0.010f);
            // Bracket of the lower arm.
            Vector3 arm = Plan.ArmFrame(axle, 1f);
            s.Skin = Skin.Black;
            foreach (float e in new[] { -0.045f, 0.045f }) s.SideOn(arm.x + e).Plate(Line.Of(s.Level, true, V(arm.z - 0.110f, 0.170f), V(arm.z + 0.110f, 0.170f), V(arm.z + 0.050f, arm.y - 0.045f, 0.04f), V(arm.z - 0.050f, arm.y - 0.045f, 0.04f)), 0.010f, 0.002f);
            s.Skin = Skin.Zinc;
            s.Bar(arm + new Vector3(-0.060f, 0f, 0f), arm + new Vector3(0.062f, 0f, 0f), 0.014f, 0.002f, 6);
        }

        private static void LeafHangers(Sculpt s, float z)
        {
            const float x = Plan.LeafX, eye = Plan.LeafEye;
            float back = z - Plan.LeafReach, front = z + Plan.LeafReach;
            // Behind, the eye sits fast in a cast bracket. In front it hangs in two links that swing as the spring gets longer.
            s.Skin = Skin.Black;
            foreach (float at in new[] { back, front }) s.Place(x - 0.012f, 0.205f, at).Box(0.100f, 0.130f, 0.150f, 0.010f);
            foreach (float e in new[] { -0.050f, 0.050f })
            {
                s.SideOn(x + e).Plate(Line.Of(s.Level, true, V(back - 0.075f, 0.260f), V(back + 0.075f, 0.260f), V(back + 0.040f, eye - 0.042f, 0.03f), V(back - 0.040f, eye - 0.042f, 0.03f)), 0.014f, 0.002f);
                s.SideOn(x + e).Plate(Line.Of(s.Level, true, V(front - 0.060f, 0.260f), V(front + 0.060f, 0.260f), V(front + 0.036f, 0.050f, 0.02f), V(front - 0.036f, 0.050f, 0.02f)), 0.012f, 0.002f);
                s.SideOn(x + e * 1.26f).Plate(Line.Rect(s.Level, 0.062f, 0.165f, 0.030f, front, (eye + 0.085f) * 0.5f), 0.012f, 0.002f);
            }
            s.Skin = Skin.Zinc;
            foreach (Vector2 at in new[] { V(back, eye), V(front, eye), V(front, 0.085f) }) s.Bar(new Vector3(x - 0.076f, at.y, at.x), new Vector3(x + 0.082f, at.y, at.x), 0.015f, 0.002f, 6);
            foreach (float at in new[] { back, front }) foreach (float e in new[] { -0.050f, 0.050f }) foreach (float h in new[] { 0.170f, 0.240f }) s.Bolt(new Vector3(x + 0.038f, h, at + e), Vector3.right, 0.010f);
            // Post of the damper, stop of rubber under the rail.
            Vector3 top = Plan.DamperHigh(0, 1f);
            s.Skin = Skin.Black;
            s.SideOn(0.468f).Plate(Line.Of(s.Level, true, V(top.z - 0.095f, 0.120f), V(top.z + 0.095f, 0.120f), V(top.z + 0.045f, top.y + 0.050f, 0.02f), V(top.z - 0.045f, top.y + 0.050f, 0.02f)), 0.014f, 0.002f);
            s.Place(0.535f, top.y, top.z).Box(0.130f, 0.060f, 0.055f, 0.006f);
            s.Skin = Skin.Rubber;
            s.Turned(new Vector3(0.420f, 0.090f, z), Vector3.down, V(0f, 0.042f), V(0.030f, 0.046f, 0.010f), V(0.070f, 0.026f, 0.015f), V(0.075f, 0f));
        }

        private static void Tank(Sculpt s)
        {
            // Square fuel tank, right, held by two straps on brackets; tread plate on top edge.
            const float x = 0.850f, y = 0.215f, z = -0.040f, w = 0.560f, h = 0.560f, l = 1.060f;
            s.Skin = Skin.Alloy;
            s.FrontOn(z).Plate(Line.Rect(s.Level, w, h, 0.075f, x, y), l, 0.010f);
            foreach (float e in new[] { -0.5f, 0.5f }) s.FrontOn(z + e * (l + 0.006f)).Plate(Line.Rect(s.Level, w - 0.10f, h - 0.10f, 0.05f, x, y), 0.014f, 0.006f);
            foreach (float at in new[] { -0.300f, 0.260f })
            {
                s.Skin = Skin.Rubber;
                s.FrontOn(at).Extrude(Line.Rect(s.Level, w + 0.006f, h + 0.006f, 0.078f, x, y), 0.066f, 0f, false);
                s.Skin = Skin.Steel;
                s.FrontOn(at).Extrude(Line.Rect(s.Level, w + 0.013f, h + 0.013f, 0.082f, x, y), 0.048f, 0f, false);
                s.Skin = Skin.Black;
                s.Place(0.520f, y - 0.03f, at).Box(0.110f, h * 0.9f, 0.060f, 0.006f);
                s.Place(0.780f, y - h * 0.5f - 0.026f, at).Box(0.600f, 0.036f, 0.060f, 0.006f);
                s.Skin = Skin.Zinc;
                s.Bar(new Vector3(x + w * 0.5f + 0.018f, y - 0.05f, at), new Vector3(x + w * 0.5f + 0.018f, y + 0.05f, at), 0.007f, 0f, 6);
                s.Place(x + w * 0.5f + 0.014f, y, at).Box(0.020f, 0.022f, 0.050f, 0.003f);
            }
            // Filler with cap and chain, drain plug.
            s.Skin = Skin.Steel;
            s.Turned(new Vector3(x + 0.130f, y + h * 0.5f - 0.015f, 0.390f), new Vector3(0.5f, 0.86f, 0f), V(0f, 0.052f), V(0.055f, 0.052f, 0.003f));
            s.Skin = Skin.Black;
            s.Turned(new Vector3(x + 0.158f, y + h * 0.5f + 0.030f, 0.390f), new Vector3(0.5f, 0.86f, 0f), V(0f, 0.060f), V(0.024f, 0.060f, 0.005f), V(0.028f, 0.030f, 0.004f), V(0.030f, 0f));
            s.Skin = Skin.Rubber;
            s.Pipe(0.011f, 0.05f, new Vector3(0.70f, y + h * 0.5f, 0.10f), new Vector3(0.70f, y + h * 0.5f + 0.06f, 0.10f), new Vector3(0.44f, y + h * 0.5f + 0.05f, 0.16f), new Vector3(0.40f, 0.30f, 0.16f));
        }

        private static void Batteries(Sculpt s)
        {
            // Box with lid and catches, left; tool locker below it.
            const float x = -0.840f, z = 0.265f;
            s.Skin = Skin.Black;
            s.Place(-0.56f, 0.200f, z).Box(0.200f, 0.050f, 0.420f, 0.006f);
            s.Place(x, 0.075f, z).Box(0.520f, 0.030f, 0.500f, 0.006f);
            s.Skin = Skin.Paint;
            s.Place(x, 0.255f, z).Box(0.490f, 0.330f, 0.460f, 0.012f);
            s.Place(x, 0.437f, z).Box(0.515f, 0.050f, 0.485f, 0.014f);
            for (int i = 0; i < 4; i++) s.Place(x - 0.247f, 0.150f + i * 0.045f, z).Box(0.010f, 0.016f, 0.300f, 0.004f);
            s.Skin = Skin.Steel;
            foreach (float e in new[] { -0.140f, 0.140f }) { s.Place(x - 0.256f, 0.400f, z + e).Box(0.012f, 0.085f, 0.036f, 0.003f); s.Place(x - 0.264f, 0.372f, z + e).Box(0.012f, 0.020f, 0.046f, 0.003f); }
            // Hand pump and pipes on the end.
            s.Skin = Skin.Iron;
            s.Bar(new Vector3(-0.74f, 0.200f, -0.02f), new Vector3(-0.74f, 0.200f, 0.04f), 0.045f, 0.006f, 12);
        }

        private static void Air(Sculpt s)
        {
            // Three air tanks across, behind the batteries, with bands and drain valves.
            for (int i = 0; i < 2; i++)
            {
                float y = 0.300f - i * 0.265f;
                s.Skin = Skin.Black;
                s.Turned(new Vector3(-0.560f, y, -0.230f), Vector3.left, V(0f, 0f), V(0.012f, 0.070f, 0.04f), V(0.050f, 0.120f, 0.04f), V(0.480f, 0.120f, 0.04f), V(0.518f, 0.070f, 0.04f), V(0.530f, 0f));
                s.Skin = Skin.Steel;
                foreach (float x in new[] { -0.70f, -0.95f }) s.Within(new Vector3(x, y, -0.230f), Quaternion.identity, () => s.Spin(Line.Of(s.Level, false, V(-0.018f, 0.1205f), V(-0.018f, 0.1245f), V(0.018f, 0.1245f), V(0.018f, 0.1205f)), 0f, 360f, s.Level == 0 ? 24 : 12));
                s.Skin = Skin.Zinc;
                s.Bar(new Vector3(-0.83f, y - 0.118f, -0.230f), new Vector3(-0.83f, y - 0.145f, -0.230f), 0.010f, 0.002f, 6);
            }
            s.Skin = Skin.Black;
            foreach (float x in new[] { -0.70f, -0.95f }) s.Place(x, 0.170f, -0.365f).Box(0.045f, 0.480f, 0.014f, 0.003f);
            s.Place(-0.72f, 0.395f, -0.372f).Box(0.560f, 0.040f, 0.030f, 0.004f);
            s.Skin = Skin.Rubber;
            s.Pipe(0.008f, 0.04f, new Vector3(-0.60f, 0.420f, -0.23f), new Vector3(-0.60f, 0.480f, -0.23f), new Vector3(-0.47f, 0.470f, -0.10f), new Vector3(-0.42f, 0.28f, 0.0f));
            s.Pipe(0.008f, 0.04f, new Vector3(-0.60f, 0.155f, -0.23f), new Vector3(-0.53f, 0.180f, -0.12f), new Vector3(-0.47f, 0.10f, -0.02f), new Vector3(-0.42f, 0.24f, 0.05f));
        }

        private static void Intake(Sculpt s)
        {
            // Air cleaner behind the cab, right, with a riser to a cyclone above the roof.
            const float x = 0.855f, z = 0.215f;
            s.Skin = Skin.Black;
            s.Turned(new Vector3(x, 0.700f, z), Vector3.up, V(0f, 0f), V(0f, 0.130f, 0.02f), V(0.030f, 0.142f, 0.01f), V(0.055f, 0.142f), V(0.060f, 0.134f), V(0.470f, 0.134f), V(0.475f, 0.142f), V(0.510f, 0.142f, 0.01f), V(0.560f, 0.085f, 0.03f), V(0.590f, 0.068f));
            s.Skin = Skin.Steel;
            foreach (float a in new[] { -40f, 60f, 160f }) { Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; s.Place(new Vector3(x, 0.745f, z) + d * 0.142f, Quaternion.Euler(0f, a, 0f)).Box(0.030f, 0.080f, 0.014f, 0.003f); }
            s.Skin = Skin.Black;
            s.Bar(new Vector3(x, 1.285f, z), new Vector3(x, 2.440f, z), 0.066f, 0.004f, 18);
            s.Skin = Skin.Steel;
            foreach (float y in new[] { 1.305f, 1.400f }) s.Within(new Vector3(x, y, z), Sculpt.Facing(Vector3.up), () => s.Spin(Line.Of(s.Level, false, V(-0.007f, 0.0665f), V(-0.007f, 0.073f), V(0.007f, 0.073f), V(0.007f, 0.0665f)), 0f, 360f, s.Level == 0 ? 18 : 10));
            s.Skin = Skin.Rubber;
            s.Turned(new Vector3(x, 1.310f, z), Vector3.up, V(0f, 0.069f), V(0.020f, 0.077f, 0.008f), V(0.040f, 0.069f), V(0.060f, 0.077f, 0.008f), V(0.085f, 0.069f));
            // Cyclone: skirt with vanes, bowl, cap.
            s.Skin = Skin.Plastic;
            s.Turned(new Vector3(x, 2.430f, z), Vector3.up, V(0f, 0.068f), V(0.010f, 0.105f, 0.006f), V(0.050f, 0.118f, 0.006f), V(0.055f, 0.105f), V(0.180f, 0.112f, 0.03f), V(0.215f, 0.075f, 0.03f), V(0.225f, 0f));
            if (s.Level == 0) for (int i = 0; i < 14; i++) { Quaternion q = Quaternion.Euler(0f, i * 360f / 14f, 0f); s.Place(new Vector3(x, 2.459f, z) + q * new Vector3(0f, 0f, 0.113f), q * Quaternion.Euler(0f, 0f, 24f)).Box(0.006f, 0.040f, 0.018f, 0f); }
            // Stays to the cab, pipe under the cab to the engine.
            s.Skin = Skin.Black;
            foreach (float y in new[] { 1.55f, 2.10f }) { s.Place(x, y, z + 0.115f).Box(0.050f, 0.040f, 0.220f, 0.005f); s.Within(new Vector3(x, y, z), Sculpt.Facing(Vector3.up), () => s.Spin(Line.Of(s.Level, false, V(-0.016f, 0.0665f), V(-0.016f, 0.0705f), V(0.016f, 0.0705f), V(0.016f, 0.0665f)), 0f, 360f, s.Level == 0 ? 18 : 10)); }
            s.Skin = Skin.Rubber;
            s.Pipe(0.062f, 0.12f, new Vector3(x, 0.720f, z), new Vector3(x, 0.535f, z), new Vector3(0.58f, 0.500f, 0.62f), new Vector3(0.44f, 0.480f, 1.95f), new Vector3(0.30f, 0.620f, 2.35f));
        }

        private static void Exhaust(Sculpt s)
        {
            const float x = -0.860f, z = 0.215f;
            // Pipe from the engine along the frame, then up behind the cab through the silencer.
            s.Skin = Skin.Iron;
            s.Pipe(0.046f, 0.14f, new Vector3(-0.30f, 0.55f, 2.45f), new Vector3(-0.34f, 0.30f, 2.20f), new Vector3(-0.62f, 0.50f, 1.72f), new Vector3(-0.62f, 0.50f, 0.52f), new Vector3(x, 0.560f, z), new Vector3(x, 0.830f, z));
            s.Turned(new Vector3(x, 0.800f, z), Vector3.up, V(0f, 0.046f), V(0.030f, 0.100f, 0.015f), V(0.780f, 0.100f, 0.015f), V(0.810f, 0.052f), V(1.480f, 0.052f));
            s.Skin = Skin.Steel;
            Vector3 mouth = new Vector3(x, 2.400f, z);
            s.Home();
            // Outlet, bent back and out, open inside.
            s.Pipe(0.058f, 0.12f, new Vector3(x, 2.180f, z), mouth, new Vector3(x - 0.105f, 2.560f, z - 0.070f));
            s.Skin = Skin.Dial;
            s.Bar(new Vector3(x - 0.100f, 2.552f, z - 0.0665f), new Vector3(x - 0.1062f, 2.5615f, z - 0.0708f), 0.051f, 0f, 14);
            // Heat shield: bent sheet with slots, on stand-offs, open towards the cab.
            s.Skin = Skin.Steel;
            const float r = 0.128f, span = 1.46f; // 1.46 times half a turn
            var slots = new List<Line>();
            float wide = r * Mathf.PI * span, step = wide / 8f;
            // Every slot lies between two lines where the sheet bends.
            if (s.Level == 0)
                for (int i = 0; i < 8; i++) for (int k = 0; k < 4; k++)
                {
                    float x0 = wide * -0.5f + step * (i + 0.5f), y0 = 0.905f + k * 0.160f + (i % 2) * 0.045f;
                    slots.Add(Line.Of(2, true, V(x0 - 0.013f, y0, 0.012f), V(x0 + 0.013f, y0 + 0.008f, 0.012f), V(x0 + 0.013f, y0 + 0.088f, 0.012f), V(x0 - 0.013f, y0 + 0.080f, 0.012f)));
                }
            s.Bend = p => { float a = p.x / r + Mathf.PI * 1.08f; return new Vector3(x + Mathf.Sin(a) * (r + p.z), p.y, z + Mathf.Cos(a) * (r + p.z)); };
            s.Home().Plate(Line.Rect(s.Level, wide, 0.690f, 0.02f, 0f, 1.190f), 0.003f, 0f, slots, Plan.Steps(-wide * 0.5f, wide * 0.5f, 8), null, true, false);
            s.Bend = null;
            s.Skin = Skin.Zinc;
            foreach (float y in new[] { 0.870f, 1.510f }) s.Within(new Vector3(x, y, z), Sculpt.Facing(Vector3.up), () => s.Spin(Line.Of(s.Level, false, V(-0.010f, 0.1295f), V(-0.010f, 0.1335f), V(0.010f, 0.1335f), V(0.010f, 0.1295f)), 0f, 360f, s.Level == 0 ? 20 : 10));
            s.Skin = Skin.Black;
            foreach (float y in new[] { 0.93f, 1.46f, 2.02f }) s.Place(x + (y > 2f ? 0f : 0.04f), y, z + 0.135f).Box(0.050f, 0.040f, 0.175f, 0.005f);
        }

        private static void Carrier(Sculpt s)
        {
            // Frame that holds the spare wheel upright between cab and bed, with a small hand winch.
            s.Skin = Skin.Black;
            s.Both(side =>
            {
                s.Skin = Skin.Black;
                s.Place(0.36f, 0.400f, 0.200f).Box(0.100f, 0.100f, 0.340f, 0.006f);
                s.Home();
                s.Pipe(0.022f, 0.06f, new Vector3(0.640f, 0.440f, 0.02f), new Vector3(0.640f, 1.700f, 0.02f), new Vector3(0f, 1.700f, 0.02f));
                s.Place(0.50f, 0.445f, 0.12f).Box(0.360f, 0.030f, 0.200f, 0.005f);
            });
            s.Bar(new Vector3(-0.64f, 1.170f, 0.02f), new Vector3(0.64f, 1.170f, 0.02f), 0.018f, 0f, 8);
            s.Skin = Skin.Steel;
            s.Bar(new Vector3(0f, 1.170f, 0.02f), new Vector3(0f, 1.170f, 0.330f), 0.020f, 0.004f, 8);
            s.Skin = Skin.Iron;
            s.Bar(new Vector3(-0.12f, 1.760f, 0.05f), new Vector3(0.12f, 1.760f, 0.05f), 0.038f, 0.005f, 12);
            s.Place(0f, 1.728f, 0.03f).Box(0.300f, 0.012f, 0.100f, 0.003f);
        }
    }
}
