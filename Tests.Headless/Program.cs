using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>Drives the truck physics without Unity: a 6x6 on a straight slope, with even wheel loads.</summary>
internal static partial class Program
{
    private static int _failed;

    private class Rig
    {
        public const float Dt = 0.01f;
        public static readonly float Kerb = VehicleTests.Heavy.KerbMass;
        public float Mass = Kerb;
        public readonly PowertrainConfig Config = VehicleTests.Heavy.Powertrain.Copy();
        public readonly TyreConfig Tyre = VehicleTests.Heavy.Tyre.Copy();
        public readonly Wheel[] Wheels = new Wheel[6];
        public readonly Powertrain Powertrain;
        public DriverInput Input;
        public WinchModel Winch;
        public float Reel, AnchorX, MaxTension;
        public float SlopeDeg, X, V, SideV, SideX, SidePush, MaxRpm;

        public Rig(Surface surface, float slopeDeg = 0f)
        {
            SlopeDeg = slopeDeg;
            for (int i = 0; i < 6; i++) Wheels[i] = new Wheel { Surface = surface };
            Powertrain = new Powertrain(Config, Tyre, Array.ConvertAll(VehicleTests.Heavy.Axles, a => a.Drive));
        }

        public Rig HookTo(float ahead)
        {
            Winch = new WinchModel(VehicleTests.Heavy.Winch.Motor);
            AnchorX = X + ahead;
            Winch.Hook(ahead);
            return this;
        }

        public Rig Run(float seconds)
        {
            float slope = SlopeDeg * MathF.PI / 180f;
            float load = Mass * Mathx.Gravity * MathF.Cos(slope) / 6f;
            int steps = (int)MathF.Round(seconds / Dt);
            for (int s = 0; s < steps; s++)
            {
                foreach (Wheel w in Wheels)
                {
                    w.Grounded = true;
                    w.Load = load;
                    w.VelLong = V;
                    w.VelLat = SideV;
                    TyreModel.StepSink(Tyre, w, Kerb * Mathx.Gravity / 6f, Dt);
                }
                Powertrain.Step(Wheels, Winch != null ? Winch.Assist(Input, Reel) : Input, V, Dt);
                float force = -Mass * Mathx.Gravity * MathF.Sin(slope) - 0.5f * 1.2f * 6f * V * MathF.Abs(V);
                float side = SidePush;
                if (Winch != null)
                {
                    Winch.Step(AnchorX - X, -V, Reel, Dt);
                    force += Winch.Tension;
                    MaxTension = MathF.Max(MaxTension, Winch.Tension);
                }
                foreach (Wheel w in Wheels) { force += w.ForceLong; side += w.ForceLat; }
                V += force / Mass * Dt;
                X += V * Dt;
                SideV += side / Mass * Dt;
                SideX += SideV * Dt;
                MaxRpm = MathF.Max(MaxRpm, Powertrain.Rpm);
                if (float.IsNaN(V) || float.IsNaN(Powertrain.Rpm)) throw new Exception("NaN at step " + s);
            }
            return this;
        }
    }

    private static void Check(string name, bool ok, string detail)
    {
        if (!ok) _failed++;
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}  [{detail}]");
    }

    /// <summary>Rolls one wheel along the middle of a patch.</summary>
    private static void Roll(RutField f, float sink)
    {
        for (float z = 1f; z <= 9f; z += 0.05f) f.Press(3f, z, 0f, 1f, sink, 0.55f, 0.4f);
    }

    private static void Ruts()
    {
        var f = new RutField(6f, 10f, 0.1f);
        Roll(f, 0.2f);
        float bank = 0f, sum = 0f, edge = 0f;
        for (int z = 0; z < f.CountZ; z++)
        for (int x = 0; x < f.CountX; x++)
        {
            float h = f.Heights[z * f.CountX + x];
            sum += h;
            if (h > bank) bank = h;
            if (x == 0 || z == 0 || x == f.CountX - 1 || z == f.CountZ - 1) edge = MathF.Max(edge, MathF.Abs(h));
        }
        Check("a wheel leaves a rut as deep as it sank", MathF.Abs(f.Depth(3f, 5f) - 0.2f) < 0.04f, $"{f.Depth(3f, 5f) * 100f:0.0} cm");
        Check("mud is pushed up beside it, never created", bank > 0.02f && bank < 0.15f && sum < 0f, $"bank {bank * 100f:0.0} cm");
        Check("the edge of the patch stays level", edge < 0.001f && f.Depth(-1f, 5f) == 0f && f.Depth(99f, 5f) == 0f, $"{edge * 100f:0.00} cm");
        float before = f.Depth(3f, 5f);
        Roll(f, 0.1f);
        Check("a lighter wheel does not fill the rut", f.Depth(3f, 5f) > before - 0.03f, $"{f.Depth(3f, 5f) * 100f:0.0} cm");
        for (int i = 0; i < 20; i++) Roll(f, 0.4f);
        float low = 0f, high = 0f;
        foreach (float h in f.Heights) { low = MathF.Min(low, h); high = MathF.Max(high, h); }
        Check("many passes stay within limits", low > -0.41f && high < 0.15f, $"{low * 100f:0} to {high * 100f:0} cm");

        var wide = new RutField(12f, 40f, 0.1f);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 6000; i++) wide.Press(6f, 2f + i * 0.006f, 0f, 1f, 0.3f, 0.55f, 0.4f);
        float ms = (float)watch.Elapsed.TotalMilliseconds / 1000f;
        Check("six wheels cost little time per step", ms < 0.5f, $"{ms:0.000} ms");

        float push(float rut)
        {
            var w = new Wheel { Grounded = true, Load = 15000f, VelLong = 1f, AngularSpeed = 1f / 0.55f, Surface = On.Mud, Sink = 0.14f, RutAhead = rut };
            TyreConfig t = VehicleTests.Heavy.Tyre;
            for (int i = 0; i < 200; i++) TyreModel.Step(t, w, 0.0025f);
            return -w.PushBack;
        }
        Check("an existing rut is easier to roll in", push(0.14f) < 0.6f * push(0f), $"fresh {push(0f):0} N, rut {push(0.14f):0} N");
    }

    private static void WinchTests()
    {
        WinchConfig config = VehicleTests.Heavy.Winch.Motor;
        var none = default(DriverInput);

        var loose = new Rig(On.Gravel) { Input = none }.HookTo(30f).Run(5f);
        Check("a loose winch cable does not pull", loose.MaxTension == 0f && MathF.Abs(loose.X) < 0.01f, $"{loose.MaxTension:0} N");

        var flat = new Rig(On.Gravel) { Input = none, Reel = 1f }.HookTo(30f).Run(10f);
        Check("winch pulls the truck along at a steady crawl", flat.V > 0.6f && flat.V < config.LineSpeed, $"{flat.V:0.00} m/s, {flat.Winch.Tension / 1000f:0} kN");
        flat.Run(40f);
        Check("winch stops before the hook", flat.AnchorX - flat.X > 2f && MathF.Abs(flat.V) < 0.05f, $"{flat.AnchorX - flat.X:0.0} m away");

        var stuck = new Rig(On.DeepMud) { Input = new DriverInput { Drive = 1f, Mode = GearMode.Low } }.Run(15f);
        float at = stuck.X;
        stuck.Input = none;
        stuck.Reel = 1f;
        stuck.HookTo(35f).Run(30f);
        Check("winch frees a truck dug into deep mud", stuck.X - at > 10f, $"moved {stuck.X - at:0.0} m, peak {stuck.MaxTension / 1000f:0} kN");

        var steep = new Rig(On.Gravel, 35f) { Input = new DriverInput { Handbrake = true } }.Run(0.5f).HookTo(38f);
        steep.Input = none;
        steep.Reel = 1f;
        steep.Run(30f);
        float up = steep.X;
        Check("winch climbs a 35 degree slope", up > 10f, $"{up:0.0} m, {steep.Winch.Tension / 1000f:0} kN");
        steep.Reel = 0f;
        steep.Run(1f);
        float held = steep.X;
        steep.Run(20f);
        Check("winch brake holds it there", MathF.Abs(steep.X - held) < 0.02f, $"moved {steep.X - held:0.000} m");
        steep.Reel = -1f;
        held = steep.X;
        steep.Run(5f);
        Check("letting out lowers it gently", steep.X < held - 3f && steep.V > -1.3f, $"{steep.X - held:0.0} m at {steep.V:0.00} m/s");

        var down = new Rig(On.Gravel, -20f) { Reel = 1f }.HookTo(35f);
        float fastest = 0f;
        for (int i = 0; i < 40; i++) fastest = MathF.Max(fastest, down.Run(1f).V);
        Check("reeling in downhill does not run away", fastest < 2.5f && down.AnchorX - down.X > 1f, $"fastest {fastest:0.0} m/s, stops {down.AnchorX - down.X:0.0} m away");

        var wall = new WinchModel(config);
        wall.Hook(20f);
        for (int i = 0; i < 3000; i++) wall.Step(20f, 0f, 1f, Rig.Dt);
        Check("winch stalls at its limit against something fixed", wall.Tension > 0.95f * config.MaxPull && wall.Tension < 1.02f * config.MaxPull, $"{wall.Tension / 1000f:0} kN");

        var line = new WinchModel(config);
        line.Hook(30f);
        float far = 30f, most = 0f;
        for (int i = 0; i < 1000 && !line.RanOut; i++) { far += 5f * Rig.Dt; line.Step(far, 5f, 0f, Rig.Dt); most = MathF.Max(most, line.Tension); }
        Check("too much load slips the brake, then runs the cable out", line.RanOut && most <= config.MaxHold && far < 42f, $"at {far:0.0} m, {most / 1000f:0} kN");
    }

    /// <summary>Compares the truck with published figures. The README gives the sources.</summary>
    private static void RealWorld()
    {
        const float g = Mathx.Gravity;
        float laden = VehicleTests.Heavy.DesignMass;
        PowertrainConfig c = VehicleTests.Heavy.Powertrain;
        float power = 0f, torque = 0f;
        for (int i = 0; i < c.TorqueCurve.Length; i++)
        {
            float rpm = c.MaxRpm * i / (c.TorqueCurve.Length - 1f);
            torque = MathF.Max(torque, c.TorqueCurve[i]);
            power = MathF.Max(power, c.TorqueCurve[i] * rpm * Mathx.RpmToRadPerSec / 735.5f);
        }
        Check("REAL engine power and torque of a Ural 6x6 (180-310 hp, 640-1226 N m)", power > 180f && power < 310f && torque > 640f && torque < 1226f, $"{power:0} hp, {torque:0} N m");

        var top = new Rig(On.Asphalt) { Mass = laden, Input = new DriverInput { Drive = 1f } }.Run(150f);
        Check("REAL top speed of a loaded Ural (75-85 km/h)", top.V * 3.6f > 72f && top.V * 3.6f < 88f, $"{top.V * 3.6f:0} km/h");

        var climb = new Rig(On.Gravel, 31f) { Mass = laden, Input = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low } }.Run(20f);
        Check("REAL climbs a 60 % grade loaded", climb.X > 5f, $"{climb.X:0.0} m, {climb.V * 3.6f:0.0} km/h");

        var park = new Rig(On.Asphalt, 10.2f) { Mass = laden, Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral } }.Run(60f);
        var parkUp = new Rig(On.Asphalt, -10.2f) { Mass = laden, Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral } }.Run(60f);
        Check("REAL parking brake holds 18 % up and down (UN R13)", MathF.Abs(park.X) < 0.05f && MathF.Abs(parkUp.X) < 0.05f, $"moved {park.X:0.000} and {parkUp.X:0.000} m");

        Rig OnSnow(float percent) => new Rig(On.Snow, MathF.Atan(percent / 100f) * 180f / MathF.PI) { Mass = laden, Input = new DriverInput { Drive = 0.4f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low } }.Run(20f);
        Rig gentle = OnSnow(9f), sheer = OnSnow(20f);
        Check("REAL climbs 9 % of packed snow, but not 20 % without chains", gentle.X > 8f && sheer.X < 1f, $"{gentle.X:0.0} m and {sheer.X:0.0} m");
        // A stop can never be better than peak grip allows, and should not be much worse than sliding grip.
        void Stop(string name, Surface surface, float kmh, float sliding, float peak)
        {
            var rig = new Rig(surface) { Mass = laden, V = kmh / 3.6f };
            foreach (Wheel w in rig.Wheels) w.AngularSpeed = rig.V / rig.Tyre.Radius;
            rig.Input = new DriverInput { Drive = -1f };
            float v = rig.V, time = 0f;
            while (rig.V > 0.6f && time < 120f) { rig.Run(Rig.Dt); time += Rig.Dt; }
            float best = v * v / (2f * peak * g), worst = v * v / (2f * sliding * g);
            Check($"REAL stops from {kmh:0} km/h on {name}", rig.X > best * 0.90f && rig.X < worst * 1.20f, $"{rig.X:0} m, published grip gives {best:0}-{worst:0} m");
        }
        Stop("dry asphalt", On.Asphalt, 60f, 0.51f, 0.90f); // 0.51 g is the 5 m/s² expected of truck brakes
        Stop("wet asphalt", On.WetAsphalt, 60f, 0.45f, 0.70f);
        Stop("gravel", On.Gravel, 50f, 0.51f, 0.70f);
        Stop("wet earth", On.WetEarth, 40f, 0.40f, 0.62f);
        Stop("packed snow", On.Snow, 40f, 0.15f, 0.26f);
        Stop("ice", On.Ice, 30f, 0.07f, 0.12f);

        // Resistance: tow it slowly and read the force.
        void Drag(string name, Surface surface, float pressure, float low, float high)
        {
            var rig = new Rig(surface) { Mass = laden, Input = new DriverInput { FreeRoll = true } };
            rig.Tyre.Pressure = pressure;
            float sum = 0f;
            for (int i = 0; i < 1000; i++)
            {
                rig.V = 1.5f;
                rig.Run(Rig.Dt);
                if (i >= 500) sum += (1.5f - rig.V) * laden / Rig.Dt / 500f;
            }
            float k = sum / (laden * g);
            Check($"REAL rolling resistance on {name} ({low}-{high})", k >= low * 0.95f && k <= high * 1.05f, $"{k:0.000}");
        }
        Drag("asphalt", On.Asphalt, 3.2f, 0.006f, 0.010f);
        Drag("gravel", On.Gravel, 3.2f, 0.02f, 0.04f);
        Drag("firm earth", On.Earth, 2.4f, 0.04f, 0.08f);
        Drag("loose sand", On.Sand, 2.4f, 0.2f, 0.4f);
        Drag("mud", On.Mud, 2.4f, 0.1f, 0.35f);

        Rig sand(float bar)
        {
            var rig = new Rig(On.DeepMud) { Mass = laden, Input = new DriverInput { Drive = 0.5f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low } };
            rig.Tyre.Pressure = bar;
            return rig.Run(15f);
        }
        float hard = sand(3.2f).X, soft = sand(1f).X;
        Check("REAL letting air out helps in deep mud", soft > hard + 1f, $"{hard:0.0} m at 3.2 bar, {soft:0.0} m at 1 bar");

        // The EU test for lorry suspension: drop it 80 mm, count the bounce. At most 2.0 Hz, damping over 20 %.
        foreach (SuspensionPreset preset in SuspensionPreset.All)
        {
            float design = laden / 6f, z = 0f, v = 0f, still;
            for (int i = 0; i < 4000; i++) { v += (design * g - SuspensionModel.Force(preset.Suspension, design, z, v)) / design * 0.002f; z += v * 0.002f; }
            still = z;
            z = MathF.Max(0f, still - 0.08f);
            v = 0f;
            float firstLow = 0f, firstHigh = 0f, t1 = 0f, t2 = 0f, before = 0f;
            for (int i = 1; i < 2000 && t2 == 0f; i++)
            {
                v += (design * g - SuspensionModel.Force(preset.Suspension, design, z, v)) / design * 0.002f;
                z += v * 0.002f;
                if (before > 0f && v <= 0f && t1 == 0f) { t1 = i * 0.002f; firstLow = z - still; }
                else if (before < 0f && v >= 0f && t1 > 0f) { t2 = i * 0.002f; firstHigh = still - z; }
                before = v;
            }
            float hertz = 0.5f / (t2 - t1), log = MathF.Log(firstLow / MathF.Max(firstHigh, 1e-5f)), damping = log / MathF.Sqrt(MathF.PI * MathF.PI + log * log);
            Check($"REAL EU drop test, {preset.Name}", hertz <= 2.0f && hertz > 1f && damping > 0.20f, $"{hertz:0.00} Hz, damping {damping * 100f:0} %, sits {still * 100f:0} of {preset.Suspension.Travel * 100f:0} cm");
        }
    }

    private static void JobTests()
    {
        Land land = Land.Create(On.List);
        var jobs = new Jobs(land, Cargos, Works);
        foreach (Route route in land.Routes)
        {
            LayBy bay = route.Stops[0];
            float slope = 0f, level = 0f;
            route.Sample(bay.At, out _, out float middle, out _, out _, out _);
            for (float a = -bay.Length * 0.5f; a <= bay.Length * 0.5f; a += 1f)
            {
                route.Sample(bay.At + a, out float x, out float y, out float z, out float dx, out float dz);
                slope = MathF.Max(slope, MathF.Abs(y - middle));
                for (float o = 0f; o < route.Width * 0.5f + LayBy.Wider - 0.5f; o += 0.5f)
                    level = MathF.Max(level, MathF.Abs(land.Height(x + dz * o * bay.Side, z - dx * o * bay.Side) - y));
            }
            route.Sample(bay.At, out float sx, out _, out float sz, out _, out _);
            Check($"lay-by on {route.Name} is level", slope < 0.1f && level < 0.12f, $"along {slope * 100f:0} cm, across {level * 100f:0} cm, {middle:0} m high, snow {Land.Snow(sx, middle, sz):0.0}");
        }
        foreach (Job job in jobs.All)
        {
            float gap = 0f;
            var way = jobs.Path(job.From.X, job.From.Z, job.From.Route, job.From.Along, job.To);
            for (int i = 1; i < way.Count; i++) if (way[i].Route >= 0 && way[i - 1].Route >= 0) gap = MathF.Max(gap, MathF.Sqrt(MathF.Pow(way[i].X - way[i - 1].X, 2) + MathF.Pow(way[i].Z - way[i - 1].Z, 2)));
            bool arrives = job.To.Near(way[^1].X, way[^1].Z) && job.From.Near(way[0].X, way[0].Z);
            Check($"JOB {job.Name}", arrives && gap < 2.5f && job.Distance > 80f && job.Distance < 1200f, $"{job.From.Name} to {job.To.Name}, {job.Cargo.Name} {job.Cargo.Mass / 1000f:0.0} t, {job.Distance:0} m, {job.Par:0} s, pays {job.Pay} + {job.Bonus}");
        }

        // The way is looked for again and again while driving: into the same list it has to be the same way, without garbage.
        var again = new List<Jobs.Way>();
        bool same = true;
        long garbage = 0;
        for (int turn = 0; turn < 3; turn++)
            foreach (Job job in jobs.All)
                foreach (Stop from in jobs.Stops)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    jobs.Path(from.X, from.Z, from.Route, from.Along, job.To, again);
                    if (turn > 0) garbage += GC.GetAllocatedBytesForCurrentThread() - before;
                    same &= again.SequenceEqual(jobs.Path(from.X, from.Z, from.Route, from.Along, job.To));
                }
        Check("the way to a goal is found without garbage", same && garbage == 0, $"{garbage} bytes, {jobs.All.Length * jobs.Stops.Length} ways");

        CargoState Felt(float forward, float side, float down, float seconds)
        {
            var state = new CargoState(Cargos.Find("supplies"));
            for (float t = 0f; t < seconds; t += 0.01f) state.Step(forward, side, down, 0.01f);
            return state;
        }
        Check("lashed cargo stands 0.8 g braking, 0.5 g to the sides and rear", Felt(0.79f, 0f, 1f, 60f).Condition == 1f && Felt(0f, 0.49f, 1f, 60f).Condition == 1f && Felt(-0.49f, 0f, 1f, 60f).Condition == 1f, "");
        Check("cargo stands a 29 degree lean and suffers at 35", Felt(0f, MathF.Sin(29f * MathF.PI / 180f), 0.87f, 60f).Condition == 1f && Felt(0f, MathF.Sin(35f * MathF.PI / 180f), 0.82f, 3f).Condition < 0.95f, $"{Felt(0f, 0.574f, 0.82f, 3f).Condition * 100f:0} % after 3 s");
        Check("cargo falls off when the truck lies on its side", Felt(0f, 1f, 0f, 2f).Lost, "");
        Check("one hard knock hurts but does not destroy it", Felt(-1.5f, 0f, 1f, 0.15f).Condition is < 0.97f and > 0.6f, $"{Felt(-1.5f, 0f, 1f, 0.15f).Condition * 100f:0} %");

        Job first = jobs.All[0];
        Delivery Run(float seconds, int tows, float lean)
        {
            var run = new Delivery();
            run.Take(first);
            run.Handle(first.From.X, first.From.Z, 0f);
            for (float t = 0f; t < 5f; t += 0.01f) run.Step(first.From.X, first.From.Z, 0f, 0.01f);
            for (float t = 0f; t < seconds; t += 0.01f) { run.State?.Step(0f, t < 2f ? lean : 0f, 1f, 0.01f); run.Step(0f, 0f, 5f, 0.01f); }
            for (int i = 0; i < tows; i++) run.Towed();
            run.Handle(first.To.X, first.To.Z, 0f);
            for (float t = 0f; t < 5f; t += 0.01f) run.Step(first.To.X, first.To.Z, 0f, 0.01f);
            return run;
        }
        Delivery good = Run(20f, 0, 0f), late = Run(first.Par + 5f, 0, 0f), towed = Run(20f, 1, 0f), rolled = Run(20f, 0, 1f), hurt = Run(20f, 0, 0.6f);
        Check("a clean delivery pays in full with the bonus", good.Money == first.Pay + first.Bonus && good.Stage == Stage.Free && good.Done == 1, $"{good.Money}");
        Check("a late one pays without the bonus", late.Money == first.Pay, $"{late.Money}");
        Check("a tow costs a tenth", towed.Money == first.Pay + first.Bonus - (int)MathF.Round(first.Pay * 0.1f), $"{towed.Money}");
        Check("damaged cargo pays less", hurt.Money < good.Money && hurt.Money > 0, $"{hurt.Money}");
        Check("lost cargo pays nothing and ends the job", rolled.Money == 0 && rolled.Last.Lost && rolled.Stage == Stage.Free, $"{rolled.Money}");
        var away = new Delivery();
        away.Take(first);
        away.Handle(first.From.X + 30f, first.From.Z, 0f);
        bool refused = away.Stage == Stage.ToPickup;
        away.Handle(first.From.X, first.From.Z, 3f);
        refused &= away.Stage == Stage.ToPickup;
        away.Handle(first.From.X, first.From.Z, 0f);
        away.Step(first.From.X, first.From.Z, 2f, 0.01f);
        Check("loads only at the place, standing still", refused && away.Stage == Stage.ToPickup, "");
    }

    private static void LandTests()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Land land = Land.Create(On.List);
        long built = watch.ElapsedMilliseconds;
        float edge = 0f;
        for (float t = 0f; t <= 1f; t += 0.002f)
        {
            float x = land.FlatMinX + (land.FlatMaxX - land.FlatMinX) * t, z = land.FlatMinZ + (land.FlatMaxZ - land.FlatMinZ) * t;
            edge = MathF.Max(edge, MathF.Max(MathF.Abs(land.Height(x, land.FlatMaxZ + 0.5f)), MathF.Abs(land.Height(land.FlatMinX - 0.5f, z))));
        }
        Check("hills meet the flat field without a step", edge < 0.12f, $"{edge * 100f:0} cm, made in {built} ms");
        foreach (Route route in land.Routes)
        {
            float cross = 0f, off = 0f, drop = 0f, wall = 0f;
            for (float a = 12f; a < route.Length - 12f; a += 1f)
            {
                route.Sample(a, out float x, out float y, out float z, out float dx, out float dz);
                bool mud = false;
                foreach (MudHole hole in route.Mud) mud |= MathF.Abs(a - hole.At) < hole.Length;
                float left = land.Height(x - dz * 1.05f, z + dx * 1.05f), right = land.Height(x + dz * 1.05f, z - dx * 1.05f);
                cross = MathF.Max(cross, MathF.Abs(left - right) / 2.1f);
                off = MathF.Max(off, MathF.Abs(land.Height(x, z) - y));
                foreach (float s in new[] { -8f, 8f })
                {
                    float beside = land.Height(x + dz * s, z - dx * s) - y;
                    drop = MathF.Max(drop, -beside);
                    wall = MathF.Max(wall, beside);
                }
            }
            float snowy = 0f, snowLength = 0f;
            for (int i = 1; i < route.Count; i++)
            {
                if (Land.Snow(route.X[i], MathF.Max(route.Y[i], route.Y[i - 1]), route.Z[i]) < 0.5f) continue;
                snowLength += 2f;
                snowy = MathF.Max(snowy, MathF.Abs(route.Y[i] - route.Y[i - 1]) / 2f);
            }
            if (snowLength > 0f) Check($"{route.Name} is gentle enough in the snow", snowy < 0.10f, $"{snowLength:0} m of snow, at most {snowy * 100f:0} %");
            float uneven = 0f;
            foreach (MudHole hole in route.Mud)
            {
                route.Sample(hole.At, out _, out float middle, out _, out _, out _);
                for (float a = -hole.Length * 0.5f; a <= hole.Length * 0.5f; a += 1f)
                {
                    route.Sample(hole.At + a, out _, out float y, out _, out _, out _);
                    uneven = MathF.Max(uneven, MathF.Abs(y - middle));
                }
            }
            if (route.Mud.Length > 0)
            {
                float Bow(float at, float length)
                {
                    route.Sample(at - length * 0.5f, out float ax, out _, out float az, out _, out _);
                    route.Sample(at + length * 0.5f, out float bx, out _, out float bz, out _, out _);
                    route.Sample(at, out float mx, out _, out float mz, out _, out _);
                    return MathF.Abs((mx - ax) * (bz - az) - (mz - az) * (bx - ax)) / length;
                }
                float bow = 0f;
                foreach (MudHole hole in route.Mud) bow = MathF.Max(bow, Bow(hole.At, hole.Length));
                var straight = new System.Text.StringBuilder();
                for (float at = 20f; at < route.Length - 20f; at += 6f) if (Bow(at, 18f) < 0.3f) straight.Append($" {at:0}");
                Check($"mud holes on {route.Name} lie on straight parts", bow < 0.45f, $"{bow:0.00} m off; straight at{straight}");
            }
            if (route.Mud.Length > 0) Check($"mud holes on {route.Name} are level", uneven < 0.08f, $"{uneven * 100f:0} cm");
            float bend = route.SharpestBend(), grade = route.SteepestGrade();
            Check($"route {route.Name} can be driven", bend > 9f && grade <= route.MaxGrade * 1.02f && cross < 0.25f && off < 0.3f,
                $"{route.Length:0} m, {route.Width} m wide, sharpest bend {bend:0} m, grade {grade * 100f:0} %, side slope {MathF.Atan(cross) * 57.3f:0} deg, top {route.HighestPoint():0} m, drop {drop:0.0} m, wall {wall:0.0} m");
        }

        string picture = Environment.GetEnvironmentVariable("OFFROAD_MAP");
        if (string.IsNullOrEmpty(picture)) return;
        const float px = 0.8f;
        int w = (int)((land.MaxX - land.MinX) / px), h = (int)((land.MaxZ - land.MinZ) / px);
        var bytes = new byte[w * h * 3];
        for (int i = 0; i < w * h; i++)
        {
            float x = land.MinX + i % w * px, z = land.MaxZ - i / w * px;
            Place p = land.At(x, z);
            float shade = Mathx.Clamp01(0.62f + (land.Height(x - 1f, z + 1f) - p.Height) * -0.45f);
            bool line = MathF.Floor(p.Height / 5f) != MathF.Floor(land.Height(x + px, z) / 5f) || MathF.Floor(p.Height / 5f) != MathF.Floor(land.Height(x, z + px) / 5f);
            float grey = shade * (line ? 0.6f : 1f), snow = Land.Snow(x, p.Height, z);
            bool road = p.Route >= 0 && p.Road > 0.5f;
            bytes[i * 3] = (byte)(255 * Mathx.Clamp01(grey * (road ? 1.3f : 0.55f + 0.45f * snow)));
            bytes[i * 3 + 1] = (byte)(255 * Mathx.Clamp01(grey * (road ? 0.7f : 0.68f + 0.32f * snow)));
            bytes[i * 3 + 2] = (byte)(255 * Mathx.Clamp01(grey * (road ? 0.2f : 0.42f + 0.58f * snow)));
        }
        using var file = System.IO.File.Create(picture);
        file.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {w} {h} 255\n"));
        file.Write(bytes);
        Console.WriteLine($"map in {watch.ElapsedMilliseconds} ms");
    }

    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "trailer-wheels") { TrailerSoilTests.Table(); return 0; }
        if (args.Length == 1 && args[0] == "giving-sink") { GivingSinkTests.Table(); return 0; }
        if (args.Length == 1 && args[0] == "giving-cable") { GivingCableTests.Table(); return 0; }
        if (args.Length == 1 && args[0] == "giving-body") { GivingBodyTests.Table(); return 0; }
        if (args.Length == 1 && args[0] == "giving-nod") { GivingNodTests.Table(); return 0; }
        if (args.Length == 1 && args[0] == "giving-turn") { GivingTurnTests.Table(); return 0; }
        if (args.Length == 1 && args[0] == "content") { foreach (string line in Content()) Console.WriteLine(line); return 0; }

        var idle = new Rig(On.Gravel).Run(5f);
        Check("idles steadily and stays still", MathF.Abs(idle.Powertrain.Rpm - 700f) < 80f && MathF.Abs(idle.X) < 0.01f,
            $"{idle.Powertrain.Rpm:0} rpm, moved {idle.X:0.000} m");

        var hill = new Rig(On.Gravel, 20f) { Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral } }.Run(60f);
        Check("handbrake holds a 20 degree hill for a minute", MathF.Abs(hill.X) < 0.05f, $"moved {hill.X:0.000} m");

        var side = new Rig(On.Gravel) { SidePush = 0.4f * Rig.Kerb * Mathx.Gravity }.Run(30f);
        Check("does not creep sideways on a side slope", MathF.Abs(side.SideX) < 0.10f, $"moved {side.SideX:0.000} m");

        var road = new Rig(On.Asphalt) { Input = new DriverInput { Drive = 1f } }.Run(60f);
        Check("reaches a believable top speed", road.V * 3.6f > 65f && road.V * 3.6f < 90f && road.Powertrain.Gear == 4,
            $"{road.V * 3.6f:0} km/h in gear {road.Powertrain.GearLabel}");
        Check("the limiter protects the engine", road.MaxRpm < road.Config.MaxRpm * 1.03f, $"peak {road.MaxRpm:0} rpm");

        float from = road.X, speed = road.V;
        road.Input = new DriverInput { Drive = -1f };
        float time = 0f;
        while (road.V > 0.6f && time < 20f) { road.Run(0.01f); time += 0.01f; }
        float decel = speed / time;
        Check("brakes hard but within tyre grip", decel > 5f && decel < 0.95f * 9.81f + 0.5f, $"{decel:0.0} m/s², {road.X - from:0} m");

        road.Input = new DriverInput { Drive = -1f };
        road.Run(4f);
        Check("reverses after stopping", road.V < -1f && road.Powertrain.Reversing, $"{road.V * 3.6f:0.0} km/h");

        var lowAwd = new Rig(On.Gravel, 30f) { Input = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low } }.Run(10f);
        Check("climbs 30 degrees in low with AWD and lock", lowAwd.X > 5f, $"{lowAwd.X:0.0} m");
        var rear = new Rig(On.Gravel, 30f) { Input = new DriverInput { Drive = 1f, Mode = GearMode.Low } }.Run(10f);
        Check("cannot climb it on the rear axles alone", rear.X < 0.5f, $"{rear.X:0.0} m");

        float oneSide(bool locked)
        {
            var rig = new Rig(On.Gravel, 8f) { Input = new DriverInput { Drive = 0.8f, AllWheelDrive = true, DiffLock = locked, Mode = GearMode.Low } };
            for (int i = 0; i < 6; i += 2) rig.Wheels[i].Surface = On.Ice;
            return rig.Run(8f).X;
        }
        float open = oneSide(false), lockedX = oneSide(true);
        Check("diff lock gets it moving with one side on ice", open < 1f && lockedX > 5f, $"open {open:0.0} m, locked {lockedX:0.0} m");

        Rig mud(bool awd, Surface s)
            => new Rig(s) { Input = new DriverInput { Drive = 1f, AllWheelDrive = awd, DiffLock = awd, Mode = GearMode.Low } }.Run(15f);
        Rig mudRear = mud(false, On.Mud), mudAwd = mud(true, On.Mud), deepRear = mud(false, On.DeepMud), deepAwd = mud(true, On.DeepMud);
        Check("AWD beats rear drive in mud", mudAwd.X > mudRear.X, $"rear {mudRear.X:0.0} m, AWD {mudAwd.X:0.0} m");
        Check("deep mud is slower than mud", deepAwd.X < mudAwd.X, $"rear {deepRear.X:0.0} m, AWD {deepAwd.X:0.0} m");
        var gentle = new Rig(On.DeepMud) { Input = new DriverInput { Drive = 0.4f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low } }.Run(15f);
        Check("AWD and a gentle foot get through deep mud", gentle.X > 8f, $"{gentle.X:0.0} m");
        float dug = 0f;
        foreach (Wheel w in deepRear.Wheels) dug = MathF.Max(dug, w.Sink);
        Check("spinning wheels dig in when stuck in deep mud", deepRear.X < 3f && dug > On.DeepMud.SinkDepth * 1.3f, $"{dug * 100f:0} cm deep");

        var descend = new Rig(On.Gravel, -15f) { Input = new DriverInput { AllWheelDrive = true, Mode = GearMode.Low }, V = 1f }.Run(15f);
        Check("engine braking in low controls a 15 degree descent", descend.V > 0f && descend.V * 3.6f < 12f, $"{descend.V * 3.6f:0.0} km/h");

        Ruts();
        WinchTests();
        RealWorld();
        ReferenceTests();
        TyreLoadTests();
        BrakingWheelsTests();
        TyreContactTests();
        SolidAxleTests();
        SettlingTests();
        AxlePairTests();
        HardestSetupTests();
        RutStoreTests();
        MudTracksTests();
        LandTests();
        JobTests();
        ContentTests();
        CargoTests();
        WorkTests();
        CableTests();
        WorldTests();
        PartsTests();
        GaragePartsTests();
        GarageSaveTests();
        GroundTests();

        var spring = new SuspensionConfig();
        float mass = Rig.Kerb / 6f, z = 0f, vz = 0f;
        for (int i = 0; i < 500; i++)
        {
            vz += (mass * Mathx.Gravity - SuspensionModel.Force(spring, mass, z, vz)) / mass * Rig.Dt;
            z += vz * Rig.Dt;
        }
        Check("suspension settles inside its travel", MathF.Abs(vz) < 0.001f && z > 0.05f && z < spring.Travel * 0.6f, $"{z * 100f:0.0} of {spring.Travel * 100f:0} cm");

        float left = Steering.WheelAngle(30f, 4.6f, -1.05f), right = Steering.WheelAngle(30f, 4.6f, 1.05f);
        Check("inner wheel steers more", right > 30f && left < 30f && MathF.Abs(Steering.WheelAngle(-30f, 4.6f, -1.05f) + right) < 0.01f, $"left {left:0.0}, right {right:0.0}");

        VehicleTests.Run(Check);
        SteeringWheelTests.Run(Check);
        LooseLoadTests.Run(Check);
        WaterTests.Run(Check);
        RouteTests.Run(Check);
        LandFileTests.Run(Check);
        RoadIndexTests.Run(Check);
        CircleTests.Run(Check);
        BorderTests.Run(Check);
        SoundTests.Run(Check);
        DrivingSoundTests.Run(Check);
        AirSoundTests.Run(Check);
        CabSoundTests.Run(Check);
        CrackJudgeTests.Run(Check);
        TrailerSoundTests.Run(Check);
        PlaceSoundTests.Run(Check);
        HaulSounds();
        SoundCost.Run(Check);
        TouchTests.Run(Check);
        RainTests.Run(Check);
        GearsByHand(Check);
        Differentials(Check);
        DamageTests.Run(Check);
        TwoOnACableTests.Run(Check);
        CableRestoredTests.Run(Check);
        BendingTyreTests.Run(Check);
        BendingSideTests.Run(Check);
        Stalling(Check);
        StallSounds(Check);
        FuelInTank(Check);
        FuelFelt(Check);
        CutOnTheRim(Check);
        EasingTests.Run(Check);
        SaveTests.Run(Check);
        TrailerTests.Run(Check);
        TrailerTrembleTests.Run(Check);
        TrailerSoilTests.Run(Check);
        TruckSinkTests.Run(Check);
        GivingSinkTests.Run(Check);
        GivingCableTests.Run(Check);
        GivingTurnTests.Run(Check);
        GivingBodyTests.Run(Check);
        GivingNodTests.Run(Check);
        SoilDriveTests.Run(Check);
        SnowTests.Run(Check);
        GroundUnderWheelTests.Run(Check);
        RutBitsTests.Run(Check);
        TrailerRockerTests.Run(Check);
        WeightTests.Run(Check);
        HardHitTests.Run(Check);
        AxleTippingTests.Run(Check);
        WayTests.Run(Check, new Jobs(Land.Create(On.List), Cargos, Works));
        CableWords();
        AssemblyRules.Run(Check);
        SoilByPressure(Check);
        Console.WriteLine(_failed == 0 ? "All passed" : $"{_failed} failed");
        return _failed == 0 ? 0 : 1;
    }
}
