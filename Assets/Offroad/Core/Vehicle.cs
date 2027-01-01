using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>A place or size in the truck's own axes, m: X to the right, Y up, Z forward. The origin is the truck's.</summary>
    [Serializable]
    public struct Point3
    {
        public float X, Y, Z;

        public Point3(float x, float y, float z) { X = x; Y = y; Z = z; }

        public static Point3 operator +(Point3 a, Point3 b) => new Point3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Point3 operator -(Point3 a, Point3 b) => new Point3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Point3 operator *(Point3 a, float s) => new Point3(a.X * s, a.Y * s, a.Z * s);
        public static float Dot(Point3 a, Point3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static Point3 Cross(Point3 a, Point3 b) => new Point3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    }

    /// <summary>
    /// Everything that makes one kind of truck different from another. Settings only: nothing here changes while playing. It has no
    /// standard values on purpose, so that a value that was forgotten is found by <see cref="Problems"/> instead of being taken from
    /// another truck. Springs and tyre pressure are the player's setup, see <see cref="SuspensionPreset"/>. The sources of the
    /// values are in docs/game.md.
    /// </summary>
    [Serializable]
    public class VehicleSpec
    {
        /// <summary>Never changes once a player has the truck: saved games name it. Small letters, digits and dashes.</summary>
        public string Id;
        /// <summary>Shown to the player.</summary>
        public string Name;

        /// <summary>Weight without load, kg.</summary>
        public float KerbMass;
        /// <summary>Weight the springs are made for, kg. A lighter truck rides higher.</summary>
        public float DesignMass;
        /// <summary>Balance without load.</summary>
        public Point3 CentreOfMass;
        /// <summary>Drag coefficient times frontal area, m².</summary>
        public float DragArea;
        /// <summary>Raises the sideways tyre force, m. More is harder to roll over.</summary>
        public float RollAssist;

        public SteeringSpec Steering;
        /// <summary>From front to back.</summary>
        public AxleSpec[] Axles;
        /// <summary>What can hit something: frame, bonnet, bumper, cab, bed.</summary>
        public BoxSpec[] Boxes;
        public TyreConfig Tyre;
        public PowertrainConfig Powertrain;
        public WinchSpec Winch;
        public BedSpec Bed;

        public int WheelCount => Axles.Length * 2;

        /// <summary>A copy that shares nothing with this one.</summary>
        public VehicleSpec Copy()
        {
            var copy = (VehicleSpec)MemberwiseClone();
            copy.Steering = Steering.Copy();
            copy.Axles = Array.ConvertAll(Axles, a => a.Copy());
            copy.Boxes = Array.ConvertAll(Boxes, b => b.Copy());
            copy.Tyre = Tyre.Copy();
            copy.Powertrain = Powertrain.Copy();
            copy.Winch = Winch.Copy();
            copy.Bed = Bed.Copy();
            return copy;
        }

        /// <summary>
        /// What cannot be, in words; empty when all is well. It finds what would break the simulation or make no truck, not whether a
        /// truck is realistic. Conditions are written so that "not a number" fails them.
        /// </summary>
        public List<string> Problems()
        {
            var found = new List<string>();
            void Need(bool ok, string what) { if (!ok) found.Add(what); }
            bool Real(float v) => v > -1e7f && v < 1e7f;
            bool Place(Point3 p) => MathF.Abs(p.X) < 20f && MathF.Abs(p.Y) < 20f && MathF.Abs(p.Z) < 20f;

            if (Steering == null || Axles == null || Boxes == null || Tyre == null || Powertrain == null || Winch?.Motor == null || Bed == null)
            {
                found.Add("a whole part is missing");
                return found;
            }
            Need(Ids.Valid(Id), "Id: " + Ids.Rule);
            Need(!string.IsNullOrWhiteSpace(Name), "Name");
            Need(KerbMass >= 100f && KerbMass <= 100000f, "KerbMass");
            Need(DesignMass >= KerbMass && DesignMass <= 200000f, "DesignMass: at least KerbMass");
            Need(Place(CentreOfMass), "CentreOfMass");
            Need(DragArea >= 0f && Real(DragArea), "DragArea");
            Need(RollAssist >= 0f && RollAssist < 2f, "RollAssist");

            Need(Steering.LowSpeedAngle > 0f && Steering.LowSpeedAngle < 60f, "Steering.LowSpeedAngle");
            Need(Steering.HighSpeedAngle > 0f && Steering.HighSpeedAngle <= Steering.LowSpeedAngle, "Steering.HighSpeedAngle: at most LowSpeedAngle");
            Need(Steering.HighSpeed > 0f && Real(Steering.HighSpeed), "Steering.HighSpeed");
            Need(Steering.Rate > 0f && Real(Steering.Rate), "Steering.Rate");

            Need(Axles.Length >= 2 && Axles.Length <= 8, "Axles: 2 to 8");
            bool steers = false, driven = false, parks = false;
            for (int i = 0; i < Axles.Length; i++)
            {
                AxleSpec a = Axles[i];
                if (a?.Drive == null) { found.Add($"Axles[{i}]"); return found; }
                Need(MathF.Abs(a.Z) < 20f && (i == 0 || a.Z < Axles[i - 1].Z), $"Axles[{i}].Z: from front to back");
                Need(a.TrackWidth > 0.3f && a.TrackWidth < 6f, $"Axles[{i}].TrackWidth");
                Need(MathF.Abs(a.MountHeight) < 3f, $"Axles[{i}].MountHeight");
                Need(a.Steer >= -1f && a.Steer <= 1f, $"Axles[{i}].Steer: -1 to 1");
                steers |= MathF.Abs(a.Steer) > 0.01f;
                driven |= a.Drive.AlwaysDriven;
                parks |= a.Drive.Handbrake;
            }
            Need(steers, "Axles: none steers");
            Need(driven, "Axles: none is always driven");
            Need(parks, "Axles: none has a parking brake");
            if (Axles.Length >= 2) Need(CentreOfMass.Z < Axles[0].Z && CentreOfMass.Z > Axles[Axles.Length - 1].Z, "CentreOfMass: between first and last axle");

            Need(Boxes.Length > 0, "Boxes: none");
            for (int i = 0; i < Boxes.Length; i++)
                Need(Boxes[i] != null && Place(Boxes[i].Centre) && Place(Boxes[i].Size) && Boxes[i].Size.X > 0f && Boxes[i].Size.Y > 0f && Boxes[i].Size.Z > 0f, $"Boxes[{i}]");

            TyreConfig t = Tyre;
            Need(t.Radius > 0.1f && t.Radius < 3f, "Tyre.Radius");
            Need(t.Width > 0.05f && t.Width < 3f, "Tyre.Width");
            Need(t.Pressure >= TyreConfig.LowestPressure && t.Pressure <= TyreConfig.RoadPressure, "Tyre.Pressure");
            Need(t.Inertia > 0f && Real(t.Inertia), "Tyre.Inertia");
            Need(t.Stiffness > 0f && Real(t.Stiffness), "Tyre.Stiffness");
            Need(t.Damping >= 0f && Real(t.Damping), "Tyre.Damping");
            Need(t.RelaxationLength > 0f && Real(t.RelaxationLength), "Tyre.RelaxationLength");
            Need(t.SlideSpeed > 0f && Real(t.SlideSpeed), "Tyre.SlideSpeed");
            Need(t.SinkResistance >= 0f && Real(t.SinkResistance), "Tyre.SinkResistance");
            Need(t.RutRelief >= 0f && t.RutRelief <= 1f, "Tyre.RutRelief: 0 to 1");
            Need(t.DigRate >= 0f && Real(t.DigRate), "Tyre.DigRate");
            Need(t.LoadLoss >= 0f && t.LoadLoss <= 0.5f, "Tyre.LoadLoss: 0 to 0.5");
            Need(t.LoadLoss == 0f ? t.ReferenceLoad >= 0f && Real(t.ReferenceLoad) : t.ReferenceLoad >= 1000f && t.ReferenceLoad <= 200000f, "Tyre.ReferenceLoad: needed with LoadLoss");

            Problems(Powertrain, Need, Real);
            Powertrain.Driveline?.Problems(Array.ConvertAll(Axles, a => a.Drive), Need);

            WinchConfig w = Winch.Motor;
            Need(w.MaxPull > 0f && Real(w.MaxPull), "Winch.Motor.MaxPull");
            Need(w.MaxHold >= w.MaxPull && Real(w.MaxHold), "Winch.Motor.MaxHold: at least MaxPull");
            Need(w.LineSpeed > 0f && w.SlackSpeed > 0f && w.LetOutSpeed > 0f && Real(w.LineSpeed + w.SlackSpeed + w.LetOutSpeed), "Winch.Motor: speeds");
            Need(w.MinLength > 0f && w.MaxLength > w.MinLength && Real(w.MaxLength), "Winch.Motor: MinLength below MaxLength");
            Need(w.Stiffness > 0f && w.Damping >= 0f && Real(w.Stiffness + w.Damping), "Winch.Motor: Stiffness and Damping");
            Need(Place(Winch.Fairlead) && Place(Winch.DrumTop), "Winch: Fairlead and DrumTop");
            Need(Winch.MaxAngle > 0f && Winch.MaxAngle <= 180f, "Winch.MaxAngle");

            Need(Place(Bed.Load), "Bed.Load");
            Need(Bed.LogMass >= 0f && Real(Bed.LogMass), "Bed.LogMass");
            return found;
        }

        private static void Problems(PowertrainConfig p, Action<bool, string> need, Func<float, bool> real)
        {
            float strongest = 0f;
            bool curve = p.TorqueCurve != null && p.TorqueCurve.Length >= 2;
            if (curve) foreach (float torque in p.TorqueCurve) { curve &= torque >= 0f && real(torque); strongest = MathF.Max(strongest, torque); }
            need(curve && strongest > 0f, "Powertrain.TorqueCurve: two or more values, none negative");
            need(p.IdleRpm > 0f && p.MaxRpm > p.IdleRpm && real(p.MaxRpm), "Powertrain: IdleRpm below MaxRpm");
            need(p.EngineInertia > 0f && real(p.EngineInertia), "Powertrain.EngineInertia");
            need(p.DragAtZero >= 0f && p.DragAtMax >= 0f && real(p.DragAtZero + p.DragAtMax), "Powertrain: engine drag");
            need(p.ClutchTorque > strongest && real(p.ClutchTorque), "Powertrain.ClutchTorque: more than the engine gives");
            need(p.ClutchStartRpm > 0f && p.ClutchFullRpm > p.ClutchStartRpm && p.ClutchFullRpm < p.MaxRpm, "Powertrain: ClutchStartRpm below ClutchFullRpm below MaxRpm");

            bool gears = p.Gears != null && p.Gears.Length > 0;
            if (gears) for (int i = 0; i < p.Gears.Length; i++) gears &= p.Gears[i] > 0f && real(p.Gears[i]) && (i == 0 || p.Gears[i] < p.Gears[i - 1]);
            need(gears, "Powertrain.Gears: from low to high, each number smaller than the one before");
            need(p.ReverseGear > 0f && p.FinalDrive > 0f && p.LowRange >= 1f && real(p.ReverseGear + p.FinalDrive + p.LowRange), "Powertrain: ReverseGear, FinalDrive, LowRange");
            need(p.Efficiency > 0f && p.Efficiency <= 1f, "Powertrain.Efficiency: 0 to 1");
            need(p.ShiftTime >= 0f && p.ShiftCooldown >= 0f && real(p.ShiftTime + p.ShiftCooldown), "Powertrain: ShiftTime and ShiftCooldown");
            need(p.DownshiftRpm > 0f && p.UpshiftRpm > p.DownshiftRpm && p.UpshiftRpm < p.MaxRpm, "Powertrain: DownshiftRpm below UpshiftRpm below MaxRpm");
            // Right after shifting up the engine turns slower. If that is already slow enough to shift down, it goes back and forth.
            if (gears) for (int i = 1; i < p.Gears.Length; i++) need(p.UpshiftRpm * p.Gears[i] / p.Gears[i - 1] > p.DownshiftRpm, $"Powertrain.Gears[{i}]: too far from the one before, it would shift back at once");
            need(p.BrakeTorque > 0f && p.HandbrakeTorque > 0f && real(p.BrakeTorque + p.HandbrakeTorque), "Powertrain: brakes");
            need(p.Substeps >= 1 && p.Substeps <= 50, "Powertrain.Substeps: 1 to 50");
        }
    }

    [Serializable]
    public class SteeringSpec
    {
        /// <summary>Largest angle when slow and when fast, degrees.</summary>
        public float LowSpeedAngle, HighSpeedAngle;
        /// <summary>From this speed on the smaller angle counts, m/s.</summary>
        public float HighSpeed;
        /// <summary>How fast the wheels turn, degrees a second.</summary>
        public float Rate;

        public SteeringSpec Copy() => (SteeringSpec)MemberwiseClone();
    }

    [Serializable]
    public class AxleSpec
    {
        /// <summary>Place along the truck, m. Forward is positive.</summary>
        public float Z;
        /// <summary>Height of the wheel centre when the spring is pushed in fully, m.</summary>
        public float MountHeight;
        /// <summary>Between the wheel centres, m.</summary>
        public float TrackWidth;
        /// <summary>1 steers fully, 0 not at all, negative steers against the front.</summary>
        public float Steer;
        public AxleDrive Drive;

        public AxleSpec Copy()
        {
            var copy = (AxleSpec)MemberwiseClone();
            copy.Drive = Drive.Copy();
            return copy;
        }
    }

    [Serializable]
    public class BoxSpec
    {
        public Point3 Centre, Size;

        public BoxSpec Copy() => (BoxSpec)MemberwiseClone();
    }

    [Serializable]
    public class WinchSpec
    {
        public WinchConfig Motor;
        /// <summary>Where the cable leaves the bumper, and the top of the drum.</summary>
        public Point3 Fairlead, DrumTop;
        /// <summary>Furthest the cable may point away from straight ahead, degrees.</summary>
        public float MaxAngle;

        public WinchSpec Copy()
        {
            var copy = (WinchSpec)MemberwiseClone();
            copy.Motor = Motor.Copy();
            return copy;
        }
    }

    [Serializable]
    public class BedSpec
    {
        /// <summary>Middle of the practice logs. Job cargo lies at the same place along the truck, with a height of its own.</summary>
        public Point3 Load;
        /// <summary>One practice log, kg.</summary>
        public float LogMass;

        public BedSpec Copy() => (BedSpec)MemberwiseClone();
    }
}
