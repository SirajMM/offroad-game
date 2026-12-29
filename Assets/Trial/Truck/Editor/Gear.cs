using System;
using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// The parts that move with the wheels, drawn where they are when the truck stands: live axles, steering, leaf springs in front and
    /// coils with arms behind, dampers, shafts, and the winch drum. Every corner knows the moving part that carries it; springs and hoses hang between two.
    /// </summary>
    public static class Gear
    {
        private static Vector3 V(float x, float y, float r = 0f) => new Vector3(x, y, r);

        public static void Build(Sculpt s)
        {
            s.Density = 0.55f;
            s.MostSides = s.Level == 0 ? 13 : 8;
            for (int a = 0; a < 3; a++) { s.Bone = Plan.Axle + a; Axle(s, a); }
            s.Note("axles");
            foreach (float side in new[] { 1f, -1f }) { s.Bone = side > 0f ? Plan.Knuckle : Plan.Knuckle + 1; Knuckle(s, side); }
            s.Note("steering");
            for (int a = 0; a < 3; a++)
            {
                foreach (float side in new[] { 1f, -1f })
                {
                    int k = a * 2 + (side > 0f ? 0 : 1);
                    Damper(s, a, side, k);
                    if (a == 0) { Leaves(s, side); continue; }
                    s.Bone = Plan.LowerArm + k;
                    Arm(s, Plan.ArmFrame(a, side), Plan.ArmAxle(a, side), 0.034f, true);
                    Spring(s, a, side);
                }
                if (a > 0) { s.Bone = Plan.UpperArm + a; Arm(s, Plan.UpperFrame(a), Plan.UpperAxle(a), 0.028f, false); }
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

        /// <summary>The axles for the last step, which has no moving parts.</summary>
        public static void Still(Sculpt s)
        {
            s.Home();
            s.Skin = Skin.Iron;
            s.Kept(3, () =>
            {
                for (int a = 0; a < 3; a++)
                {
                    s.Place(0f, Plan.Rest, Plan.AxleZ[a]).Box(1.80f, 0.160f, 0.160f);
                    s.Place(Plan.Offset(a), Plan.Rest, Plan.AxleZ[a]).Box(0.340f, 0.360f, 0.300f);
                }
            });
            s.Note("axles, still");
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
                Vector3 foot = Plan.DamperLow(axle, side);
                s.Skin = Skin.Black;
                s.Place(foot.x - side * 0.035f, foot.y, (foot.z + z) * 0.5f).Box(0.030f, 0.060f, Mathf.Abs(foot.z - z) + 0.060f, 0.006f);
                if (axle == 0) LeafClamp(s, side, y, z);
                else
                {
                    // Seat of the coil, bracket of the arm.
                    float seat = side * 0.580f;
                    s.Place(seat, y + 0.050f, z).Box(0.130f, 0.070f, 0.150f, 0.010f);
                    s.Bar(new Vector3(seat, y + 0.078f, z), new Vector3(seat, y + 0.100f, z), 0.108f, 0.005f, 14);
                    Vector3 arm = Plan.ArmAxle(axle, side);
                    foreach (float e in new[] { -0.048f, 0.048f }) s.SideOn(arm.x + e).Plate(Line.Of(s.Level, true, V(z - 0.075f, y - 0.020f), V(z + 0.075f, y - 0.020f), V(arm.z + 0.045f, arm.y - 0.045f, 0.03f), V(arm.z - 0.045f, arm.y - 0.045f, 0.03f)), 0.012f, 0.002f);
                    s.Skin = Skin.Zinc;
                    s.Bar(arm - Vector3.right * 0.062f, arm + Vector3.right * 0.064f, 0.014f, 0.002f, 6);
                }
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

        /// <summary>What ties the leaves to the beam: seat, plates above and below, two bent bolts with their nuts.</summary>
        private static void LeafClamp(Sculpt s, float side, float y, float z)
        {
            float x = side * Plan.LeafX, pack = Plan.LeafMiddle;
            s.Place(x, y + 0.078f, z).Box(0.105f, 0.030f, 0.170f, 0.006f);
            s.Place(x, y - 0.098f, z).Box(0.130f, 0.024f, 0.170f, 0.006f);
            s.Place(x, pack + 0.010f, z).Box(0.084f, 0.018f, 0.150f, 0.005f);
            if (s.Level > 1) return;
            s.Skin = Skin.Steel;
            foreach (float e in new[] { -0.055f, 0.055f })
            {
                float wide = Plan.LeafWide * 0.5f + 0.011f, high = pack + 0.028f, low = y - 0.128f;
                s.Home().Pipe(0.0095f, 0.018f, new Vector3(x - wide, low, z + e), new Vector3(x - wide, high, z + e), new Vector3(x + wide, high, z + e), new Vector3(x + wide, low, z + e));
                if (s.Level == 0) foreach (float f in new[] { -wide, wide }) s.Bolt(new Vector3(x + f, y - 0.110f, z + e), Vector3.down, 0.016f);
            }
            s.Skin = Skin.Black;
        }

        /// <summary>
        /// A pack of leaves over the front axle. Each leaf is a strip of its own whose edges catch the light; in the middle the pack goes with
        /// the axle, at its eyes it stays with the frame, and between them it bends like a sprung bar.
        /// </summary>
        private static void Leaves(Sculpt s, float side)
        {
            int count = s.Level == 0 ? 9 : s.Level == 1 ? 4 : 2;
            float middle = Plan.AxleZ[0], reach = Plan.LeafReach, thick = 0.1125f / count, half = Plan.LeafWide * 0.5f, x = side * Plan.LeafX;
            float Top(float z) { float t = z / reach; return Plan.LeafMiddle + (Plan.LeafEye - 0.027f - Plan.LeafMiddle) * t * t; }
            float Long(int leaf) => reach * (leaf == 0 ? 1f : 1f - 0.82f * leaf / count);
            s.Bone = Plan.Frame;
            s.OtherBone = Plan.Axle;
            s.Share = p => Plan.LeafShare((p.z - middle) / reach);
            s.Home();
            s.Skin = Skin.Leaf;
            for (int i = 0; i < count; i++)
            {
                float length = Long(i), under = i * thick;
                int pieces = Mathf.Max(2, Mathf.RoundToInt((s.Level == 0 ? 10f : s.Level == 1 ? 6f : 4f) * length / reach));
                Vector3[] Row(float across, float down, float from, float to, int n)
                {
                    var row = new Vector3[n + 1];
                    for (int k = 0; k <= n; k++) { float z = Mathf.Lerp(from, to, (float)k / n); row[k] = new Vector3(x + across, Top(z) - under - down, middle + z); }
                    return row;
                }
                float low = thick * 0.94f;
                foreach (float e in new[] { -1f, 1f })
                {
                    // Edges rounded by their normals alone.
                    s.Strip(Row(e * half, 0f, -length, length, pieces), Row(e * half, low, -length, length, pieces), new Vector3(e, 0.75f, 0f), new Vector3(e, -0.75f, 0f));
                    // Its end, and the piece of its underside that the next leaf leaves free.
                    Vector3[] a = Row(-half, 0f, e * length, e * length, 1), b = Row(half, 0f, e * length, e * length, 1);
                    Vector3 drop = Vector3.down * low;
                    s.Net4(a[0], b[0], b[0] + drop, a[0] + drop, p => new Vector3(0f, 0f, e));
                    float next = i + 1 < count ? Long(i + 1) : 0f;
                    s.Strip(Row(-half, low, e * next, e * length, 1), Row(half, low, e * next, e * length, 1), Vector3.down, Vector3.down);
                }
                if (i == 0) s.Strip(Row(-half, 0f, -length, length, pieces), Row(half, 0f, -length, length, pieces), Vector3.up, Vector3.up);
            }
            if (s.Level < 2)
            {
                // Eyes rolled from the top leaf, and clips that keep the pack together when the wheel hangs.
                foreach (float e in new[] { -1f, 1f }) s.Bar(new Vector3(x - half, Plan.LeafEye, middle + e * reach), new Vector3(x + half, Plan.LeafEye, middle + e * reach), 0.028f, 0f, 10);
                s.Skin = Skin.Black;
                if (s.Level == 0) foreach (float e in new[] { -0.33f, 0.33f }) s.Place(x, Top(e) - 0.030f, middle + e, Mathf.Sign(e) * -4f, 0f, 0f).Box(Plan.LeafWide + 0.014f, 0.074f, 0.026f, 0.003f);
            }
            s.Home();
            s.Share = null;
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
                // Arm on top of the left swivel, the rod that pushes it, and the arm on the steering box that pushes the rod.
                Vector3 end = Plan.SteerArm, up = Vector3.up * 0.030f;
                s.Bar(pin + new Vector3(0.010f, 0.150f, 0.010f), end - up, 0.026f, 0.006f, 8);
                s.Bar(end - up * 1.6f, end + up, 0.026f, 0.006f, 10);
                s.Bone = Plan.DragLink;
                s.Bar(Plan.DropEnd, end, 0.019f, 0f, 10);
                s.Bar(Plan.DropEnd - Vector3.right * 0.028f, Plan.DropEnd + Vector3.right * 0.028f, 0.028f, 0.005f, 10);
                s.Bone = Plan.DropArm;
                s.Bar(Plan.Drop, Plan.DropEnd, 0.021f, 0.005f, 8);
                s.Bar(Plan.Drop - Vector3.right * 0.020f, Plan.Drop + Vector3.right * 0.020f, 0.040f, 0.005f, 10);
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
            Vector3 d = (b - a).Unit();
            // The lower ones pull the axle along: boxed steel, as deep as the load asks for. The upper ones are tubes.
            if (bushes) s.Place((a + b) * 0.5f, Quaternion.LookRotation(d, Vector3.up)).Box(radius * 1.8f, radius * 2.7f, (b - a).magnitude - 0.070f, 0.012f);
            else s.Bar(a + d * 0.030f, b - d * 0.030f, radius, 0f, 10);
            foreach (Vector3 e in new[] { a, b })
            {
                Vector3 across = bushes ? Vector3.right : Vector3.Cross(d, Vector3.up).Unit();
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
            Vector3 top = Plan.DamperHigh(axle, side), foot = Plan.DamperLow(axle, side), d = (foot - top).Unit();
            float length = (foot - top).magnitude;
            void Eye(Vector3 at) { s.Skin = Skin.Rubber; s.Bar(at - Vector3.right * 0.026f, at + Vector3.right * 0.026f, 0.030f, 0f, 10); s.Skin = Skin.Zinc; s.Bar(at - Vector3.right * 0.040f, at + Vector3.right * 0.040f, 0.010f, 0f, 6); }
            // Upper half with its dust tube, lower half slides in it.
            s.Bone = Plan.DamperTop + k;
            Eye(top);
            s.Skin = Skin.Black;
            s.Turned(top + d * 0.030f, d, V(0f, 0f), V(0f, 0.044f), V(0.012f, 0.049f, 0.004f), V(0.310f, 0.049f), V(0.310f, 0.040f));
            s.Bone = Plan.DamperFoot + k;
            Eye(foot);
            s.Skin = Skin.Damper;
            s.Turned(foot - d * 0.030f, -d, V(0f, 0f), V(0f, 0.037f), V(0.012f, 0.041f, 0.004f), V(length * 0.50f, 0.041f, 0.004f), V(length * 0.52f, 0f));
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
            s.Coil(0.086f, 0.0190f, 5.4f, high - low);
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
            Vector3 a = Plan.ShaftFrom[axle], b = Plan.ShaftTo[axle], d = (b - a).Unit();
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
