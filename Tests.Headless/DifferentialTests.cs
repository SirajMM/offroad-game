using System;
using Offroad.Core;

/// <summary>Differentials and transfer case as data of the truck, on trial: docs/plans/differentials.md. Each kind against what it should do by hand.</summary>
internal static partial class Program
{
    /// <summary>The loaded truck where each wheel has ground, load and way of its own. In a bend a wheel goes further than the middle of the truck by its <see cref="Way"/>.</summary>
    private class Uneven
    {
        public const float Dt = 0.01f;
        public readonly VehicleSpec Spec = VehicleTests.Heavy.Copy();
        public readonly Wheel[] Wheels = new Wheel[6];
        public readonly float[] Way = { 1f, 1f, 1f, 1f, 1f, 1f };
        public readonly Powertrain Powertrain;
        public DriverInput Input = new DriverInput { Mode = GearMode.Low };
        public float V, X, Slope;
        /// <summary>Held at its speed by something that does not give way, whatever the wheels pull.</summary>
        public bool Tethered;

        public Uneven(DrivelineSpec line, Surface ground)
        {
            for (int i = 0; i < 6; i++) Wheels[i] = new Wheel { Surface = ground, Grounded = true, Load = Spec.DesignMass * Mathx.Gravity / 6f };
            Powertrain = new Powertrain(Spec.Powertrain, Spec.Tyre, Array.ConvertAll(Spec.Axles, a => a.Drive));
            Powertrain.Use(line);
        }

        public Uneven Left(Surface ground)
        {
            for (int i = 0; i < 6; i += 2) Wheels[i].Surface = ground;
            return this;
        }

        public Uneven Lift(int wheel) { Wheels[wheel].Grounded = false; Wheels[wheel].Load = 0f; return this; }

        /// <summary>A bend to the right with this radius for the middle of the rear bogie: how far each wheel goes for each metre of it.</summary>
        public Uneven Bend(float radius)
        {
            float pivot = 0.5f * (Spec.Axles[1].Z + Spec.Axles[2].Z);
            for (int i = 0; i < 6; i++)
            {
                AxleSpec axle = Spec.Axles[i / 2];
                float side = radius + (i % 2 == 0 ? 0.5f : -0.5f) * axle.TrackWidth, ahead = axle.Steer != 0f ? axle.Z - pivot : 0f;
                Way[i] = MathF.Sqrt(side * side + ahead * ahead) / radius;
            }
            return this;
        }

        public Uneven Run(float seconds, Action<Uneven> each = null)
        {
            for (int s = 0; s < (int)MathF.Round(seconds / Dt); s++)
            {
                for (int i = 0; i < 6; i++) Wheels[i].VelLong = V * Way[i];
                Powertrain.Step(Wheels, Input, V, Dt);
                float force = 0f;
                for (int i = 0; i < 6; i++) force += Wheels[i].ForceLong * Way[i];
                if (!Tethered) V += (force / Spec.DesignMass - Mathx.Gravity * Slope) * Dt;
                X += V * Dt;
                if (float.IsNaN(V)) throw new Exception("NaN");
                each?.Invoke(this);
            }
            return this;
        }

        public float Pull { get { float sum = 0f; foreach (Wheel w in Wheels) sum += w.ForceLong; return sum; } }
    }

    private static DrivelineSpec Line(string kind)
    {
        int axles = VehicleTests.Heavy.Axles.Length;
        return kind switch
        {
            "open" => DrivelineSpec.Of(new DifferentialSpec(), axles),
            "plates" => DrivelineSpec.Of(DrivelineSpec.UsualPlates, axles),
            "sensing" => DrivelineSpec.Of(DrivelineSpec.UsualSensing, axles),
            "locked" => DrivelineSpec.Of(new DifferentialSpec { Kind = DifferentialKind.Locked }, axles),
            _ => null,
        };
    }

    private static readonly string[] AllKinds = { "open", "plates", "sensing", "locked" };

    private static void Differentials(Action<string, bool, string> check)
    {
        float wheel = VehicleTests.Heavy.Tyre.Inertia, radius = VehicleTests.Heavy.Tyre.Radius;
        VehicleSpec plain = VehicleTests.Heavy.Copy();
        check("the truck of the game has no other differentials than ever", plain.Powertrain.Driveline == null && new Powertrain(plain.Powertrain, plain.Tyre, Array.ConvertAll(plain.Axles, a => a.Drive)).Driveline == null, "");

        // All open is what the truck has today, by another way through the code: the same drive but for rounding.
        float apart = 0f, went = 0f;
        var random = new Random(11);
        var today = new Uneven(null, On.Gravel).Left(On.Mud);
        var data = new Uneven(Line("open"), On.Gravel).Left(On.Mud);
        for (int i = 0; i < 40; i++)
        {
            today.Input = data.Input = new DriverInput { Drive = (float)random.NextDouble() * 1.4f - 0.4f, AllWheelDrive = random.Next(2) == 0, DiffLock = random.Next(3) == 0, Mode = (GearMode)random.Next(3) };
            today.Run(1f);
            data.Run(1f);
            apart = MathF.Max(apart, MathF.Abs(today.V - data.V));
            went = MathF.Max(went, MathF.Abs(today.V));
        }
        check("all open, with the driver's lock, drives as the truck does today", apart < 0.002f * went && went > 2f, $"{apart * 1000f:0.000} mm/s apart at most, up to {went:0.0} m/s, 40 s of changing pedals and switches");

        // Pulling something that keeps it at 1 m/s, with the left wheels on ice. Every wheel turns, so rolling resistance is known. The ice wheel slides; what the other gets then is worked out by hand from the torque of the ice wheel, rolling resistance and all.
        string told = "";
        bool right = true;
        float share = DrivelineSpec.UsualPlates.OnDrive, spring = DrivelineSpec.UsualPlates.Preload, bias = DrivelineSpec.UsualSensing.Bias;
        for (int k = 0; k < 4; k++)
        {
            var truck = new Uneven(Line(AllKinds[k]), On.Asphalt).Left(On.Ice);
            (truck.Tethered, truck.V) = (true, 1f);
            truck.Input.Drive = 1f;
            float low = 0f, high = 0f, into = 0f;
            truck.Run(6f);
            truck.Run(4f, t => { low += t.Wheels[2].ForceLong / 400f; high += t.Wheels[3].ForceLong / 400f; into += t.Powertrain.Driveline.Into(1) / 400f; });
            low = low * radius + TyreModel.RollingTorque(truck.Spec.Tyre, truck.Wheels[2]);
            high = high * radius + TyreModel.RollingTorque(truck.Spec.Tyre, truck.Wheels[3]);
            // Plates: high - low = spring + share x (high + low).
            float hand = AllKinds[k] switch { "open" => low, "plates" => ((1f + share) * low + spring) / (1f - share), "sensing" => bias * low, _ => 0f };
            told += $"{AllKinds[k]} {low:0} and {high:0} N m{(hand > 0f ? $", by hand {hand:0}" : "")}; ";
            right &= MathF.Abs(low + high - into) < 0.02f * into && (hand > 0f ? MathF.Abs(high / hand - 1f) < 0.02f : high > 5f * low);
        }
        check("on split grip each kind gives the wheel that holds what it should", right, told);

        // One wheel of the only axle that would matter in the air.
        told = "";
        var pull = new float[4];
        for (int k = 0; k < 4; k++)
        {
            var truck = new Uneven(Line(AllKinds[k]), On.Asphalt).Lift(2).Lift(3).Lift(4);
            truck.Tethered = true;
            truck.Input.Drive = 0.5f;
            truck.Run(6f);
            truck.Run(2f, t => pull[k] += t.Pull / 200f);
            told += $"{AllKinds[k]} {pull[k] / 1000f:0.0} kN; ";
        }
        // Rear drive, only one of its four wheels on the ground. The faster side gives nothing, so by hand the plates let through spring / (1 - share), between the axles and again in the axle.
        float held = spring / (1f - share) / radius;
        check("with only one driven wheel on the ground open and torque sensing give nothing, plates what their spring holds, locked all", pull[0] < 300f && pull[2] < 600f && MathF.Abs(pull[1] / held - 1f) < 0.1f && pull[3] > 12000f, told + $"plates by hand {held / 1000f:0.0}");

        // A bend of 11 m on asphalt: open lets every wheel go its own way, a lock drags them all.
        told = "";
        var drag = new float[4];
        var off = new float[4];
        for (int k = 0; k < 4; k++)
        {
            var truck = new Uneven(Line(AllKinds[k]), On.Asphalt).Bend(11f);
            float work = 0f;
            for (int i = 0; i < 1200; i++)
            {
                truck.Input.Drive = Mathx.Clamp((1.5f - truck.V) * 2f, 0f, 1f);
                truck.Run(Uneven.Dt);
                if (i < 800) continue;
                foreach (Wheel w in truck.Wheels) { work += MathF.Abs(w.ForceLong * (w.AngularSpeed * radius - w.VelLong)) * Uneven.Dt; off[k] = MathF.Max(off[k], MathF.Abs(w.AngularSpeed * radius / w.VelLong - 1f)); }
            }
            drag[k] = work / (1.5f * 4f);
            told += $"{AllKinds[k]} {drag[k]:0} N lost by sliding, wheels up to {off[k] * 100f:0.0} % off; ";
        }
        check("in a bend of 11 m an open truck rolls freely and a locked one drags its wheels, the others lie between", off[0] < 0.01f && off[3] > 0.05f && drag[0] < drag[2] && drag[2] < drag[3] && drag[1] <= drag[3] * 1.02f, told);

        // The transfer case: 30 to 70, and locked by the switch.
        var middle = new DifferentialSpec();
        var split = new Uneven(DrivelineSpec.Of(new DifferentialSpec(), 3, middle), On.Asphalt) { Tethered = true };
        split.Input = new DriverInput { Drive = 0.35f, Mode = GearMode.Low };
        split.Run(5f);
        float front = split.Powertrain.Driveline.Into(0), back = split.Powertrain.Driveline.Into(1) + split.Powertrain.Driveline.Into(2);
        check("a middle differential shares 30 to 70 without any switch", MathF.Abs(front / (front + back) - DrivelineSpec.UsualFrontShare) < 0.001f && split.Wheels[0].ForceLong > 1000f, $"{front:0} and {back:0} N m");
        float Along(bool all)
        {
            var truck = new Uneven(DrivelineSpec.Of(new DifferentialSpec(), 3, middle), On.Asphalt) { Tethered = true };
            truck.Wheels[0].Surface = truck.Wheels[1].Surface = On.Ice;
            truck.Input = new DriverInput { Drive = 0.5f, AllWheelDrive = all, Mode = GearMode.Low };
            float sum = 0f;
            truck.Run(6f);
            truck.Run(2f, t => sum += t.Pull / 200f);
            return sum;
        }
        float loose = Along(false), tied = Along(true);
        check("with the front wheels on ice the switch for all-wheel drive locks it", loose < 0.4f * tied, $"{loose / 1000f:0.0} kN open, {tied / 1000f:0.0} locked");

        Rules(check, wheel);
        Standing(check);
    }

    /// <summary>Friction only: nothing it does may add energy or turn, whatever the wheels do.</summary>
    private static void Rules(Action<string, bool, string> check, float wheel)
    {
        var random = new Random(12);
        AxleDrive[] axles = Array.ConvertAll(VehicleTests.Heavy.Axles, a => a.Drive);
        var wheels = new Wheel[6];
        for (int i = 0; i < 6; i++) wheels[i] = new Wheel();
        DifferentialSpec Any() => new DifferentialSpec { Kind = (DifferentialKind)random.Next(4), Preload = random.Next(3000), OnDrive = (float)random.NextDouble() * 0.9f, OnOverrun = (float)random.NextDouble() * 0.9f, Bias = 1f + (float)random.NextDouble() * 6f, NoLock = random.Next(2) == 0 };
        double made = 0, turned = 0, crossed = 0, shaft = 0;
        const float h = 0.0025f;
        for (int n = 0; n < 100000; n++)
        {
            var spec = new DrivelineSpec { Axles = new[] { Any(), Any(), Any() }, Rear = Any(), Middle = random.Next(2) == 0 ? Any() : null, FrontShare = 0.1f + (float)random.NextDouble() * 0.8f };
            var line = new Driveline(spec, axles);
            line.Select(new DriverInput { AllWheelDrive = random.Next(2) == 0, DiffLock = random.Next(3) == 0 });
            double before = 0, turn = 0;
            var had = new float[3];
            for (int i = 0; i < 6; i++) { wheels[i].AngularSpeed = (float)random.NextDouble() * 40f - 20f; before += 0.5 * wheel * wheels[i].AngularSpeed * wheels[i].AngularSpeed; turn += wheel * wheels[i].AngularSpeed; }
            for (int a = 0; a < 3; a++) had[a] = wheels[a * 2].AngularSpeed - wheels[a * 2 + 1].AngularSpeed;
            float torque = (float)random.NextDouble() * 160000f - 80000f, power = 0f;
            for (int i = 0; i < 6; i++) power += 0.5f * torque * line.Share(i / 2) * wheels[i].AngularSpeed;
            shaft = Math.Max(shaft, Math.Abs(power - torque * line.Speed(wheels)) / 1e6);
            line.Couple(wheels, torque, wheel, h);
            foreach (Wheel w in wheels) { before -= 0.5 * wheel * w.AngularSpeed * w.AngularSpeed; turn -= wheel * w.AngularSpeed; }
            made = Math.Max(made, -before);
            turned = Math.Max(turned, Math.Abs(turn));
            for (int a = 0; a < 3; a++) crossed = Math.Max(crossed, -had[a] * (wheels[a * 2].AngularSpeed - wheels[a * 2 + 1].AngularSpeed));
        }
        check("no differential makes energy or turning out of nothing, nor turns a pair of wheels the other way", made < 0.1 && turned < 0.01 && crossed < 1e-3 && shaft < 1e-5,
            $"100,000 random ones: {made:0.0000} J made at most of some 15,000, {turned:0.0000} N m s, power at the shaft and at the wheels {shaft * 1e6:0.0} W apart of up to 1,600,000");

        VehicleSpec odd = VehicleTests.Heavy.Copy();
        odd.Powertrain.Driveline = Line("plates");
        bool fine = odd.Problems().Count == 0;
        VehicleSpec copy = odd.Copy();
        copy.Powertrain.Driveline.Axles[1].Preload = -1f;
        copy.Powertrain.Driveline.Rear.OnDrive = float.NaN;
        copy.Powertrain.Driveline.Middle = new DifferentialSpec { Kind = DifferentialKind.Sensing };
        bool apart = odd.Powertrain.Driveline.Axles[1].Preload > 0f;
        int found = copy.Problems().Count;
        copy.Powertrain.Driveline = DrivelineSpec.Of(new DifferentialSpec(), 2);
        check("a truck with impossible differentials is refused, and a copy shares nothing", fine && apart && found == 4 && copy.Problems().Count == 1, $"{found} faults found");
    }

    private static void Standing(Action<string, bool, string> check)
    {
        // Held by the engine alone against a slope, with different ground left and right; and let go with the wheels wound up against each other.
        string told = "";
        bool still = true;
        foreach (string kind in AllKinds)
        {
            var truck = new Uneven(Line(kind), On.Gravel) { Slope = 0.05f }.Left(On.WetEarth).Bend(11f);
            truck.Input.Drive = 0.6f;
            truck.Run(4f);
            truck.Input.Drive = 0f;
            truck.Run(6f);
            float from = truck.X, least = float.MaxValue, most = float.MinValue, last = truck.Wheels[3].ForceLong, jump = 0f, spin = 0f;
            truck.Run(4f, t => { float f = t.Wheels[3].ForceLong; least = MathF.Min(least, f); most = MathF.Max(most, f); jump = MathF.Max(jump, MathF.Abs(f - last)); last = f; foreach (Wheel w in t.Wheels) spin = MathF.Max(spin, MathF.Abs(w.AngularSpeed)); });
            told += $"{kind} moves {MathF.Abs(truck.X - from) * 1000f:0.00} mm, force {most - least:0.0} N to and fro; ";
            still &= MathF.Abs(truck.X - from) < 0.001f && most - least < 20f && spin < 0.001f;
        }
        check("standing on a slope after a bend nothing creeps or trembles", still, told);

        // Driving steadily: from step to step the force of a wheel may not jump up and down.
        told = "";
        bool calm = true;
        foreach (string kind in AllKinds)
        {
            var truck = new Uneven(Line(kind), On.Asphalt).Left(On.Snow).Bend(15f);
            float a = 0f, b = 0f, worst = 0f;
            int n = 0;
            for (int i = 0; i < 1500; i++)
            {
                truck.Input.Drive = Mathx.Clamp((1.5f - truck.V) * 2f, 0f, 1f);
                truck.Run(Uneven.Dt);
                float f = truck.Wheels[3].ForceLong;
                if (n++ > 800) worst = MathF.Max(worst, MathF.Abs(f - 2f * a + b)); // a jump to and fro, not a slow change
                (b, a) = (a, f);
            }
            told += $"{kind} {worst:0} N; ";
            calm &= worst < 400f;
        }
        check("driving slowly round a bend with one side on snow the force does not tremble from step to step", calm, told);

        // What it costs.
        double Cost(DrivelineSpec line)
        {
            var truck = new Uneven(line, On.Gravel).Bend(15f);
            truck.Input = new DriverInput { Drive = 0.3f, Mode = GearMode.Low };
            truck.Run(20f);
            double best = double.MaxValue;
            for (int n = 0; n < 15; n++)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                truck.Run(20f);
                best = Math.Min(best, System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds / 2000.0 * 1000.0);
            }
            return best;
        }
        double none = Cost(null), with = Cost(DrivelineSpec.Of(DrivelineSpec.UsualSensing, 3, DrivelineSpec.UsualSensing));
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        var quiet = new Uneven(Line("plates"), On.Gravel);
        quiet.Run(0.1f);
        bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) quiet.Powertrain.Step(quiet.Wheels, quiet.Input, 1f, 0.01f);
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        check("it costs next to nothing and makes no garbage", with - none < 5.0 && bytes == 0, $"a step of the drivetrain {none:0.00} µs, with other differentials {with:0.00}, on this computer");
    }
}
