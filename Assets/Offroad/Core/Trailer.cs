using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>
    /// A trailer with a drawbar and its axles close together under the bed. Its origin is the middle of the axles; X to the right, Y up,
    /// Z forward. The sources of the values are in docs/plans/trailer.md.
    /// </summary>
    [Serializable]
    public class TrailerSpec
    {
        /// <summary>Weight without load, the most it may carry, and the weight its springs are made for, kg.</summary>
        public float KerbMass, MostLoad, DesignMass;
        /// <summary>Balance of the empty trailer, and of what lies on it.</summary>
        public Point3 CentreOfMass, Load;
        /// <summary>The ring at the end of the drawbar.</summary>
        public Point3 Eye;
        /// <summary>From front to back, m. Two axles share their load through a rocker on each side.</summary>
        public float[] Axles;
        public float MountHeight, TrackWidth;
        /// <summary>
        /// How far the rocker between two axles lets one wheel go down while the other goes up, from level to its stop, m. A wheel reaches that much
        /// further down than its spring alone.
        /// </summary>
        public float RockerSwing;
        /// <summary>What can hit something.</summary>
        public BoxSpec[] Boxes;
        /// <summary>Holds up the drawbar while it is not coupled.</summary>
        public BoxSpec Leg;
        public TyreConfig Tyre;
        public SuspensionConfig Suspension;
        /// <summary>N m for each wheel, and the time the brakes need to follow the pedal of the truck, s.</summary>
        public float BrakeTorque, BrakeDelay;
        /// <summary>Load at which a wheel sinks as deep as the list of grounds says, N.</summary>
        public float SinkLoad;
        /// <summary>How far the coupling turns: up and down, and round the drawbar, degrees. Sideways the bodies themselves end it.</summary>
        public float MostPitch, MostRoll;

        /// <summary>What presses on the hitch when it stands level, N. The axles carry the rest.</summary>
        public float HitchLoad(float load)
            => (KerbMass * CentreOfMass.Z + load * Load.Z) / Eye.Z * Mathx.Gravity;

        /// <summary>What makes this trailer impossible to build; empty when it is all right.</summary>
        public List<string> Problems()
        {
            var found = new List<string>();
            void Need(bool good, string what) { if (!good) found.Add(what); }
            if (Axles == null || Boxes == null || Leg == null || Tyre == null || Suspension == null) { found.Add("a whole part is missing"); return found; }
            Need(KerbMass > 100f && KerbMass < 60000f, "KerbMass");
            Need(MostLoad >= 0f && MostLoad < 60000f, "MostLoad");
            Need(DesignMass >= KerbMass && DesignMass < 120000f, "DesignMass");
            Need(Axles.Length == 1 || Axles.Length == 2, "Axles: one or two");
            foreach (float z in Axles) Need(MathF.Abs(z) < 5f, "Axles");
            Need(Axles.Length != 2 || Axles[0] > Axles[1], "Axles: from front to back");
            Need(Eye.Z > 1f && Eye.Z < 12f, "Eye");
            // A trailer that is heavier behind lifts the truck and starts to swing.
            Need(CentreOfMass.Z > 0f && CentreOfMass.Z < Eye.Z, "CentreOfMass: behind the axles");
            Need(Load.Z > 0f && Load.Z < Eye.Z, "Load: behind the axles");
            Need(RockerSwing >= 0f && RockerSwing < 0.5f, "RockerSwing");
            Need(TrackWidth > 0.5f && TrackWidth < 4f, "TrackWidth");
            Need(Tyre.Radius > 0.1f && Tyre.Radius < 2f && Tyre.Inertia > 0f && Tyre.Stiffness > 0f && Tyre.RelaxationLength > 0f, "Tyre");
            Need(Suspension.Travel > 0.05f && Suspension.Travel < 1f && Suspension.Frequency > 0.5f && Suspension.Frequency < 5f, "Suspension");
            Need(BrakeTorque > 0f && BrakeTorque < 100000f, "BrakeTorque");
            Need(BrakeDelay >= 0f && BrakeDelay < 2f, "BrakeDelay");
            Need(SinkLoad > 0f && SinkLoad < 1e6f, "SinkLoad");
            Need(MostPitch > 0f && MostPitch <= 90f && MostRoll > 0f && MostRoll <= 175f, "MostPitch, MostRoll");
            return found;
        }

        /// <summary>
        /// A cargo trailer for a heavy 6x6, on the truck's own tyres. Weights, load on the hitch and turning of the coupling are published
        /// figures of a comparable one; measures, springs and brakes are judged. The rocker is 14.5 inches long between the ends of the springs, as published for a
        /// heavy trailer with its axles as close; that it turns 20 degrees each way is judged. The wheels hang in the middle of their springs, so they go half as
        /// far as its ends: 0.184 m x sin 20 / 2.
        /// </summary>
        public static TrailerSpec Cargo(TyreConfig tyre) => new TrailerSpec
        {
            KerbMass = 4594f, MostLoad = 4536f, DesignMass = 9130f,
            CentreOfMass = new Point3(0f, 0.30f, 0.32f), Load = new Point3(0f, 1.10f, 0.32f),
            Eye = new Point3(0f, 0.17f, 4.4f),
            Axles = new[] { 0.65f, -0.65f }, MountHeight = 0.05f, TrackWidth = 2.1f, RockerSwing = 0.031f,
            Boxes = new[]
            {
                new BoxSpec { Centre = new Point3(0f, 0.52f, 0f), Size = new Point3(0.9f, 0.22f, 5.4f) },
                new BoxSpec { Centre = new Point3(0f, 1.00f, 0f), Size = new Point3(2.4f, 0.64f, 5.3f) },
                new BoxSpec { Centre = new Point3(0f, 0.28f, 3.4f), Size = new Point3(0.25f, 0.20f, 1.6f) },
            },
            Leg = new BoxSpec { Centre = new Point3(0f, -0.28f, 3.3f), Size = new Point3(0.30f, 0.90f, 0.30f) },
            Tyre = tyre.Copy(),
            Suspension = new SuspensionConfig { Travel = 0.30f, Frequency = 1.9f, BumpDamping = 0.30f, ReboundDamping = 0.45f, AntiRoll = 0.25f },
            BrakeTorque = 9000f, BrakeDelay = 0.3f, SinkLoad = 15500f,
            MostPitch = 62f, MostRoll = 105f,
        };
    }

    /// <summary>Wheels without an engine. The same tyre as under the truck, in the same small parts of a step.</summary>
    public static class FreeWheels
    {
        public static void Step(TyreConfig tyre, Wheel[] wheels, float brakeTorque, float dt, int substeps)
        {
            foreach (Wheel w in wheels) w.ForceLong = w.ForceLat = 0f;
            int steps = Math.Max(1, substeps);
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
                foreach (Wheel w in wheels)
                {
                    TyreConfig its = w.Own ?? tyre; // a flat one has its own
                    TyreModel.Step(its, w, h);
                    w.AngularSpeed -= w.StepLong * tyre.Radius / tyre.Inertia * h;
                    // Brakes and rolling resistance can stop a wheel but never turn it backwards.
                    w.AngularSpeed = Mathx.MoveTowards(w.AngularSpeed, 0f, (brakeTorque + TyreModel.RollingTorque(its, w)) / tyre.Inertia * h);
                    w.ForceLong += (w.StepLong + w.StepGround) / steps;
                    w.ForceLat += w.StepLat / steps;
                }
        }

        /// <summary>
        /// How far a rocker between two axles pushes the spring of the front wheel in and lets that of the rear one out, m: so far that both carry the same, whichever
        /// wheel stands higher, or to its stop. There a wheel that hangs carries what its own spring still gives, and nothing at the end of its reach.
        /// </summary>
        /// <param name="front">How far the wheels are up from where their springs hang free with a level rocker, m. Negative below it.</param>
        public static float Swing(float front, float rear, float most) => Mathx.Clamp(0.5f * (rear - front), -most, most);

        /// <summary>
        /// A wheel in the air. The hollow under it stays where it is, so it forgets its depth only as far as it moves on from there. Before, it lost 2 cm with
        /// each step, met the ground on top again, and came back with a blow.
        /// </summary>
        public static void Lifted(TyreConfig tyre, Wheel w, float dt) => w.Sink *= 1f - Mathx.Clamp01(MathF.Abs(w.VelLong) / tyre.Radius * dt);
    }
}
