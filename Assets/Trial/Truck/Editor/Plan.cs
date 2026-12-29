using System.Collections.Generic;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// The measures the shapes are drawn to, in the truck's own frame: x right, y up, z ahead, metres. Those of axles, wheels, bed and
    /// winch come from the simulation (Heavy6x6.asset); the check in play mode compares them.
    /// </summary>
    public static class Plan
    {
        public static readonly float[] AxleZ = { 2.70f, -1.30f, -2.60f };
        public const float HalfTrack = 1.05f, WheelRadius = 0.55f, WheelWidth = 0.40f;
        /// <summary>Height of the hubs when the truck stands empty on the flat; the running gear is drawn in this pose.</summary>
        public const float Rest = -0.30f;
        public const float BedFloor = 0.84f, BedFront = -0.05f, BedBack = -3.85f;
        public const float RailX = 0.42f, RailTop = 0.35f, RailLow = 0.09f;
        public static readonly Vector3 Drum = new Vector3(0f, 0.60f, 3.86f), Fairlead = new Vector3(0f, 0.60f, 4.05f);

        public const int Frame = 0, Axle = 1, Knuckle = 4, TieRod = 6, LowerArm = 7, UpperArm = 13, DamperTop = 16, DamperFoot = 22, Shaft = 28, DrumBone = 34, Bones = 35;

        /// <summary>Two points on two moving parts, with something between them that turns to follow both.</summary>
        public struct Link
        {
            public int Bone, From, To;
            public Vector3 A, B;
            /// <summary>Turns round its own length with the wheels.</summary>
            public bool Turns;
        }

        public static Vector3 ArmFrame(int axle, float side) => new Vector3(side * 0.50f, axle == 0 ? 0.02f : 0.00f, AxleZ[axle] + (axle == 0 ? -0.92f : 0.86f));
        public static Vector3 ArmAxle(int axle, float side) => new Vector3(side * 0.50f, Rest - 0.12f, AxleZ[axle] + (axle == 0 ? -0.05f : 0.05f));
        public static Vector3 UpperFrame(int axle) => axle == 0 ? new Vector3(-0.40f, 0.03f, AxleZ[0] - 0.20f) : new Vector3(axle == 1 ? -0.30f : 0.30f, 0.27f, AxleZ[axle] + 0.62f);
        public static Vector3 UpperAxle(int axle) => axle == 0 ? new Vector3(0.52f, Rest + 0.10f, AxleZ[0] - 0.20f) : new Vector3(axle == 1 ? -0.13f : 0.13f, Rest + 0.20f, AxleZ[axle]);
        public static Vector3 DamperHigh(int axle, float side) => new Vector3(side * 0.60f, 0.46f, AxleZ[axle] + (axle == 0 ? 0.26f : -0.24f));
        public static Vector3 DamperLow(int axle, float side) => new Vector3(side * 0.62f, Rest - 0.06f, AxleZ[axle] + (axle == 0 ? 0.13f : -0.12f));
        public static Vector3 TieEnd(float side) => new Vector3(side * 0.74f, Rest - 0.02f, AxleZ[0] - 0.24f);
        public static readonly Vector3 KingPin = new Vector3(0.86f, Rest, AxleZ[0]);
        // The front differential sits to the right, in line with the output of the transfer case.
        public static float Offset(int axle) => axle == 0 ? 0.20f : 0f;
        public static readonly Vector3[] ShaftFrom = { new Vector3(0.20f, -0.03f, 0.80f), new Vector3(0f, -0.03f, 0.24f), new Vector3(0f, Rest + 0.06f, AxleZ[1] - 0.24f) };
        public static readonly Vector3[] ShaftTo = { new Vector3(0.20f, Rest, AxleZ[0] - 0.33f), new Vector3(0f, Rest, AxleZ[1] + 0.33f), new Vector3(0f, Rest, AxleZ[2] + 0.33f) };

        // Stands below the points it reads: static fields are set in the order they are written.
        public static readonly List<Link> Links = MakeLinks();

        private static List<Link> MakeLinks()
        {
            var links = new List<Link>();
            links.Add(new Link { Bone = TieRod, From = Knuckle, To = Knuckle + 1, A = TieEnd(1f), B = TieEnd(-1f) });
            for (int a = 0; a < 3; a++)
            {
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? 1f : -1f;
                    links.Add(new Link { Bone = LowerArm + a * 2 + s, From = Frame, To = Axle + a, A = ArmFrame(a, side), B = ArmAxle(a, side) });
                    links.Add(new Link { Bone = DamperTop + a * 2 + s, From = Frame, To = Axle + a, A = DamperHigh(a, side), B = DamperLow(a, side) });
                    links.Add(new Link { Bone = DamperFoot + a * 2 + s, From = Axle + a, To = Frame, A = DamperLow(a, side), B = DamperHigh(a, side) });
                }
                links.Add(new Link { Bone = UpperArm + a, From = Frame, To = Axle + a, A = UpperFrame(a), B = UpperAxle(a) });
                int from = a == 2 ? Axle + 1 : Frame;
                links.Add(new Link { Bone = Shaft + a * 2, From = from, To = Axle + a, A = ShaftFrom[a], B = ShaftTo[a], Turns = true });
                links.Add(new Link { Bone = Shaft + a * 2 + 1, From = Axle + a, To = from, A = ShaftTo[a], B = ShaftFrom[a], Turns = true });
            }
            return links;
        }

        /// <summary>Where each moving part has its turning point when the truck stands.</summary>
        public static Vector3[] BoneRest()
        {
            var rest = new Vector3[Bones];
            for (int a = 0; a < 3; a++) rest[Axle + a] = new Vector3(0f, Rest, AxleZ[a]);
            rest[Knuckle] = KingPin;
            rest[Knuckle + 1] = new Vector3(-KingPin.x, KingPin.y, KingPin.z);
            rest[DrumBone] = Drum;
            foreach (Link link in Links) rest[link.Bone] = link.A;
            return rest;
        }

        // ---- Frames for shapes drawn flat

        /// <summary>Drawn as seen from the side: along the truck and up; thickness goes across.</summary>
        public static Sculpt SideOn(this Sculpt s, float x) => s.Place(x, 0f, 0f, 0f, -90f, 0f);
        /// <summary>Drawn as seen from above: across and along the truck; thickness goes down.</summary>
        public static Sculpt Lying(this Sculpt s, float y) => s.Place(0f, y, 0f, 90f, 0f, 0f);
        /// <summary>Drawn as seen from the front.</summary>
        public static Sculpt FrontOn(this Sculpt s, float z) => s.Place(0f, 0f, z);

        public static float[] Steps(float from, float to, int count)
        {
            var steps = new float[count + 1];
            for (int i = 0; i <= count; i++) steps[i] = from + (to - from) * i / count;
            return steps;
        }

        public static float[] Join(params float[][] lists)
        {
            var all = new List<float>();
            foreach (float[] list in lists) foreach (float f in list) { bool there = false; foreach (float g in all) there |= Mathf.Abs(f - g) < 0.004f; if (!there) all.Add(f); }
            return all.ToArray();
        }
    }
}
