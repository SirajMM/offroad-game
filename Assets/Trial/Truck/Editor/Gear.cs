using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// The parts that move with the wheels, drawn where they are when the truck stands: live axles, steering, arms, springs, dampers, shafts,
    /// and the winch drum. Every corner knows the moving part that carries it; springs and hoses hang between two.
    /// </summary>
    public static class Gear
    {
        private static Vector3 V(float x, float y, float r = 0f) => new Vector3(x, y, r);

        public static void Build(Sculpt s)
        {
            s.Density = 0.55f;
            s.MostSides = 13;
            for (int a = 0; a < 3; a++) { s.Bone = Plan.Axle + a; Axle(s, a); }
            s.Note("axles");
            foreach (float side in new[] { 1f, -1f }) { s.Bone = side > 0f ? Plan.Knuckle : Plan.Knuckle + 1; Knuckle(s, side); }
            s.Note("steering");
            for (int a = 0; a < 3; a++)
            {
                foreach (float side in new[] { 1f, -1f })
                {
                    int k = a * 2 + (side > 0f ? 0 : 1);
                    s.Bone = Plan.LowerArm + k;
                    Arm(s, Plan.ArmFrame(a, side), Plan.ArmAxle(a, side), 0.032f, true);
                    Damper(s, a, side, k);
                    Spring(s, a, side);
                }
                s.Bone = Plan.UpperArm + a;
                Arm(s, Plan.UpperFrame(a), Plan.UpperAxle(a), a == 0 ? 0.021f : 0.026f, false);
                Hoses(s, a);
                Shaft(s, a);
            }
            s.Note("arms, springs, dampers, shafts");
            s.Bone = Plan.DrumBone;
            Nose.WinchDrum(s);
            s.Note("drum");
            s.Bone = 0;
            s.MostSides = 32;
            s.Density = 1f;
        }

        private static void Axle(Sculpt s, int axle)
        {
            float y = Plan.Rest, z = Plan.AxleZ[axle], offset = Plan.Offset(axle);
            s.Skin = Skin.Iron;
            // Beam: a forged tube that swells into the housing of the differential.
            float end = axle == 0 ? 0.735f : 0.935f;
            // The front one is driven from behind, the rear ones from the front.
            Vector3 drive = axle == 0 ? Vector3.back : Vector3.forward;
            foreach (float side in new[] { 1f, -1f })
            {
                float at = side * offset;
                s.Turned(new Vector3(offset, y, z), Vector3.right * side, V(0.060f, 0.176f), V(0.150f, 0.150f, 0.06f), V(0.270f, 0.088f, 0.10f), V(end - at - 0.10f, 0.074f, 0.10f), V(end - at - 0.03f, 0.096f, 0.02f), V(end - at, 0.096f, 0.006f), V(end - at, 0.040f));
                // Seat of the spring, bracket of the arm.
                float seat = side * 0.580f;
                s.Skin = Skin.Black;
                s.Place(seat, y + 0.050f, z).Box(0.120f, 0.070f, 0.130f, 0.010f);
                s.Bar(new Vector3(seat, y + 0.080f, z), new Vector3(seat, y + 0.100f, z), 0.085f, 0.005f, 16);
                Vector3 arm = Plan.ArmAxle(axle, side);
                foreach (float e in new[] { -0.042f, 0.042f }) s.SideOn(arm.x + e).Plate(Line.Of(s.Level, true, V(z - 0.075f, y - 0.020f), V(z + 0.075f, y - 0.020f), V(arm.z + 0.040f, arm.y - 0.040f, 0.03f), V(arm.z - 0.040f, arm.y - 0.040f, 0.03f)), 0.010f, 0.002f);
                Vector3 foot = Plan.DamperLow(axle, side);
                s.Place(foot.x - side * 0.035f, foot.y, (foot.z + z) * 0.5f).Box(0.030f, 0.060f, Mathf.Abs(foot.z - z) + 0.060f, 0.006f);
                s.Skin = Skin.Zinc;
                s.Bar(arm - Vector3.right * 0.056f, arm + Vector3.right * 0.058f, 0.014f, 0.002f, 6);
                foreach (float e in new[] { -0.045f, 0.045f }) foreach (float f in new[] { -0.048f, 0.048f }) s.Bar(new Vector3(seat + e, y - 0.095f, z + f), new Vector3(seat + e, y + 0.018f, z + f), 0.007f, 0f, 6);
                // Brake chamber with its rod.
                s.Skin = Skin.Black;
                float behind = axle == 0 ? -1f : 1f;
                var chamber = new Vector3(side * 0.665f, y + 0.115f, z + behind * 0.120f);
                if (axle > 0) { s.Turned(chamber, Vector3.left * side, V(0f, 0.020f), V(0.010f, 0.066f, 0.008f), V(0.060f, 0.074f, 0.004f), V(0.075f, 0.074f, 0.004f), V(0.130f, 0.064f, 0.012f), V(0.140f, 0f)); s.Skin = Skin.Steel; s.Bar(chamber, chamber + new Vector3(side * 0.120f, -0.010f, -behind * 0.02f), 0.010f, 0f, 6); }
                s.Skin = Skin.Iron;
            }
            // Differential: domed cover behind, flanged carrier with ribs in front.
            var centre = new Vector3(offset, y, z);
            s.Turned(centre, -drive, V(0.030f, 0.196f), V(0.052f, 0.196f, 0.004f), V(0.054f, 0.178f), V(0.110f, 0.150f, 0.05f), V(0.152f, 0.070f, 0.05f), V(0.160f, 0f));
            s.Turned(centre, drive, V(-0.035f, 0.196f), V(0.050f, 0.190f, 0.02f), V(0.052f, 0.204f), V(0.078f, 0.204f, 0.004f), V(0.080f, 0.176f), V(0.130f, 0.128f, 0.03f), V(0.215f, 0.082f, 0.02f), V(0.225f, 0.098f), V(0.250f, 0.098f, 0.004f), V(0.252f, 0.058f), V(0.285f, 0.052f));
            if (s.Level < 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    Quaternion q = Quaternion.Euler(0f, 0f, i * 60f + 30f);
                    s.Place(centre + q * new Vector3(0f, 0.118f, 0f) + drive * 0.150f, q * Quaternion.Euler(30f * drive.z, 0f, 0f)).Box(0.012f, 0.030f, 0.135f, 0.004f);
                }
                s.Skin = Skin.Zinc;
                s.Bolts(centre - drive * 0.052f, -drive, 0.187f, 14, 0.0085f);
                s.Bolts(centre + drive * 0.078f, drive, 0.192f, 14, 0.0075f);
                s.Bolt(centre + new Vector3(0f, -0.060f, -0.153f * drive.z), -drive, 0.014f);
            }
            if (axle == 1)
            {
                // The shaft for the last axle leaves this one at the back.
                s.Skin = Skin.Iron;
                s.Turned(centre + new Vector3(0f, 0.060f, -0.120f), Vector3.back, V(0f, 0.082f), V(0.050f, 0.076f, 0.01f), V(0.060f, 0.056f), V(0.110f, 0.052f));
            }
            // Brake pipes along the beam.
            if (s.Level > 0) return;
            s.Skin = Skin.Steel;
            s.Home();
            s.Pipe(0.0055f, 0.03f, new Vector3(-0.70f, y + 0.082f, z - 0.035f), new Vector3(-0.30f, y + 0.088f, z - 0.035f), new Vector3(-0.20f, y + 0.150f, z - 0.060f), new Vector3(0.20f, y + 0.150f, z - 0.060f), new Vector3(0.30f, y + 0.100f, z - 0.035f), new Vector3(0.70f, y + 0.082f, z - 0.035f));
        }

        private static void Knuckle(Sculpt s, float side)
        {
            Vector3 pin = Plan.KingPin;
            pin.x *= side;
            Vector3 way = Vector3.right * side;
            s.Skin = Skin.Iron;
            // Ball at the end of the beam, swivel round it with pins above and below, brake plate.
            s.Turned(pin + way * -0.125f, way, V(0f, 0.096f), V(0.010f, 0.110f), V(0.050f, 0.136f, 0.04f), V(0.120f, 0.146f, 0.05f), V(0.150f, 0.150f, 0.01f), V(0.150f, 0.110f));
            s.Turned(pin + new Vector3(0f, 0.110f, 0f), Vector3.up, V(0f, 0.066f), V(0.050f, 0.060f, 0.008f), V(0.056f, 0.044f), V(0.070f, 0.040f, 0.006f), V(0.072f, 0f));
            s.Turned(pin + new Vector3(0f, -0.110f, 0f), Vector3.down, V(0f, 0.066f), V(0.050f, 0.060f, 0.008f), V(0.056f, 0.044f), V(0.070f, 0.040f, 0.006f), V(0.072f, 0f));
            s.Skin = Skin.Zinc;
            s.Bolts(pin + new Vector3(0f, 0.160f, 0f), Vector3.up, 0.051f, 4, 0.007f, 45f);
            s.Bolts(pin + new Vector3(0f, -0.160f, 0f), Vector3.down, 0.051f, 4, 0.007f, 45f);
            s.Skin = Skin.Black;
            s.Turned(pin + way * 0.030f, way, V(0f, 0.100f), V(0f, 0.196f), V(0.012f, 0.200f), V(0.012f, 0.150f));
            // Arm to the track rod.
            s.Skin = Skin.Iron;
            Vector3 tie = Plan.TieEnd(side);
            s.Bar(pin + new Vector3(-side * 0.020f, -0.080f, -0.060f), tie + new Vector3(0f, -0.030f, -0.010f), 0.030f, 0.008f, 8);
            s.Bar(tie + Vector3.down * 0.055f, tie + Vector3.up * 0.035f, 0.024f, 0.006f, 10);
            if (side < 0f)
            {
                s.Bone = Plan.TieRod;
                Vector3 a = Plan.TieEnd(1f), b = Plan.TieEnd(-1f);
                s.Skin = Skin.Iron;
                s.Bar(a + new Vector3(0.02f, 0.012f, 0f), b + new Vector3(-0.02f, 0.012f, 0f), 0.022f, 0.004f, 10);
                foreach (Vector3 e in new[] { a, b }) s.Bar(e + new Vector3(-0.09f * Mathf.Sign(e.x), 0.012f, 0f), e + new Vector3(-0.02f * Mathf.Sign(e.x), 0.012f, 0f), 0.030f, 0.004f, 10);
            }
        }

        private static void Arm(Sculpt s, Vector3 a, Vector3 b, float radius, bool bushes)
        {
            s.Skin = Skin.Black;
            Vector3 d = (b - a).normalized;
            s.Bar(a + d * 0.030f, b - d * 0.030f, radius, 0f, 12);
            foreach (Vector3 e in new[] { a, b })
            {
                Vector3 across = bushes ? Vector3.right : Vector3.Cross(d, Vector3.up).normalized;
                s.Skin = Skin.Black;
                s.Bar(e - across * 0.034f, e + across * 0.034f, radius * 1.65f, 0.004f, 12);
                s.Skin = Skin.Rubber;
                s.Bar(e - across * 0.038f, e + across * 0.038f, radius * 1.30f, 0f, 10);
                if (bushes) continue;
                s.Skin = Skin.Zinc;
                s.Bar(e - across * 0.050f, e + across * 0.050f, 0.011f, 0f, 6);
            }
        }

        private static void Damper(Sculpt s, int axle, float side, int k)
        {
            Vector3 top = Plan.DamperHigh(axle, side), foot = Plan.DamperLow(axle, side), d = (foot - top).normalized;
            float length = (foot - top).magnitude;
            void Eye(Vector3 at) { s.Skin = Skin.Rubber; s.Bar(at - Vector3.right * 0.026f, at + Vector3.right * 0.026f, 0.030f, 0f, 10); s.Skin = Skin.Zinc; s.Bar(at - Vector3.right * 0.040f, at + Vector3.right * 0.040f, 0.010f, 0f, 6); }
            // Upper half with its dust tube, lower half slides in it.
            s.Bone = Plan.DamperTop + k;
            Eye(top);
            s.Skin = Skin.Black;
            s.Turned(top + d * 0.030f, d, V(0f, 0f), V(0f, 0.040f), V(0.012f, 0.044f, 0.004f), V(0.300f, 0.044f), V(0.300f, 0.036f));
            s.Bone = Plan.DamperFoot + k;
            Eye(foot);
            s.Skin = Skin.Damper;
            s.Turned(foot - d * 0.030f, -d, V(0f, 0f), V(0f, 0.034f), V(0.012f, 0.037f, 0.004f), V(length * 0.52f, 0.037f, 0.004f), V(length * 0.52f, 0f));
        }

        private static void Spring(Sculpt s, int axle, float side)
        {
            float low = Plan.Rest + 0.100f, high = 0.440f, z = Plan.AxleZ[axle];
            s.Bone = Plan.Frame;
            s.OtherBone = Plan.Axle + axle;
            s.Share = p => (high - p.y) / (high - low);
            s.Skin = Skin.Black;
            float least = s.Least;
            s.Place(side * 0.580f, low, z);
            s.Coil(0.078f, 0.0145f, 6.2f, high - low);
            s.Least = least;
            s.Share = null;
        }

        private static void Hoses(Sculpt s, int axle)
        {
            if (s.Level > 1) return;
            // Brake hoses that hang between frame and axle and bend with them.
            float z = Plan.AxleZ[axle];
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 a = new Vector3(side * 0.40f, 0.120f, z - 0.30f), b = new Vector3(side * 0.30f, Plan.Rest + 0.095f, z - 0.050f);
                s.Bone = Plan.Frame;
                s.OtherBone = Plan.Axle + axle;
                s.Share = p => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a.z, b.z, p.z));
                s.Skin = Skin.Rubber;
                s.Pipe(0.0085f, 0.09f, a, a + new Vector3(0f, -0.090f, 0.01f), (a + b) * 0.5f + new Vector3(0f, -0.080f, 0f), b + new Vector3(0f, 0.060f, -0.02f), b);
                s.Share = null;
            }
        }

        private static void Shaft(Sculpt s, int axle)
        {
            Vector3 a = Plan.ShaftFrom[axle], b = Plan.ShaftTo[axle], d = (b - a).normalized;
            float length = (b - a).magnitude;
            void Joint(Vector3 at, Vector3 way)
            {
                // Fork, cross with four caps, fork.
                s.Skin = Skin.Iron;
                s.Turned(at - way * 0.075f, way, V(0f, 0.064f), V(0.014f, 0.064f, 0.003f), V(0.018f, 0.044f), V(0.034f, 0.040f), V(0.034f, 0f));
                Quaternion q = Quaternion.LookRotation(way, Vector3.up);
                foreach (float e in new[] { -0.043f, 0.043f })
                {
                    s.Place(at + q * new Vector3(e, 0f, -0.020f), q).Box(0.018f, 0.046f, 0.070f, 0.005f);
                    s.Place(at + q * new Vector3(0f, e, 0.020f), q).Box(0.046f, 0.018f, 0.070f, 0.005f);
                }
                s.Skin = Skin.Steel;
                s.Bar(at - q * new Vector3(0.056f, 0f, 0f), at + q * new Vector3(0.056f, 0f, 0f), 0.014f, 0.002f, 8);
                s.Bar(at - q * new Vector3(0f, 0.056f, 0f), at + q * new Vector3(0f, 0.056f, 0f), 0.014f, 0.002f, 8);
                s.Skin = Skin.Iron;
                s.Turned(at + way * 0.034f, way, V(0f, 0f), V(0f, 0.046f), V(0.030f, 0.046f, 0.004f), V(0.045f, 0.036f));
            }
            s.Bone = Plan.Shaft + axle * 2;
            Joint(a, d);
            s.Skin = Skin.Iron;
            float tube = Mathf.Max(0.10f, length * 0.62f);
            s.Turned(a + d * 0.070f, d, V(0f, 0.040f), V(tube - 0.05f, 0.040f), V(tube - 0.04f, 0.047f, 0.004f), V(tube, 0.047f, 0.006f), V(tube, 0.030f));
            s.Bone = Plan.Shaft + axle * 2 + 1;
            Joint(b, -d);
            s.Skin = Skin.Steel;
            s.Turned(b - d * 0.070f, -d, V(0f, 0.029f), V(Mathf.Max(0.08f, length * 0.40f), 0.029f));
        }
    }
}
