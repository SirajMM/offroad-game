using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Offroad.Core;

/// <summary>Drives the truck with the real simulation core, lets the voice of the truck hear its state, writes a WAV file and checks it.</summary>
internal static class Program
{
    private const int Rate = 48000, PerStep = Rate / 100;
    private static int _failed;

    private class Drive
    {
        private const float Dt = 0.01f;
        private static readonly VehicleSpec Truck = UnityAsset.Read<VehicleSpec>("Vehicles/Heavy6x6", "spec");
        public readonly Wheel[] Wheels = new Wheel[6];
        public readonly Powertrain Powertrain = new Powertrain(Truck.Powertrain, Truck.Tyre, Array.ConvertAll(Truck.Axles, a => a.Drive));
        public readonly List<TruckSound> States = new List<TruckSound>();
        public readonly List<(float From, string Name)> Parts = new List<(float, string)>();
        public WinchModel Winch;
        public float V, X, Anchor, Slope;

        public Drive() { for (int i = 0; i < 6; i++) Wheels[i] = new Wheel { Surface = On.Gravel }; }

        public Drive Part(string name, Surface ground, float seconds, Func<float, DriverInput> input, float reel = 0f)
        {
            bool soft = ground.SinkDepth > On.Gravel.SinkDepth * 2f; // gives way: mud and deep mud here
            Parts.Add((States.Count * Dt, name));
            foreach (Wheel w in Wheels) w.Surface = ground;
            float mass = Truck.KerbMass + 2900f, load = mass * Mathx.Gravity / 6f;
            for (int s = 0; s < seconds / Dt; s++)
            {
                DriverInput driver = input(s * Dt);
                foreach (Wheel w in Wheels)
                {
                    w.Grounded = true;
                    w.Load = load;
                    w.VelLong = V;
                    TyreModel.StepSink(Truck.Tyre, w, Truck.KerbMass * Mathx.Gravity / 6f, Dt);
                }
                if (Winch != null) driver = Winch.Assist(driver, reel);
                Powertrain.Step(Wheels, driver, V, Dt);
                float force = -0.5f * 1.2f * 6f * V * MathF.Abs(V) - mass * Mathx.Gravity * MathF.Sin(Slope);
                if (Winch != null) { Winch.Step(Anchor - X, -V, reel, Dt); force += Winch.Tension; }
                float slip = 0f, sink = 0f, turns = 0f;
                foreach (Wheel w in Wheels) { force += w.ForceLong; slip += w.SlipSpeed / 6f; sink += w.Sink / 6f; }
                for (int i = 2; i < 6; i++) turns += Wheels[i].AngularSpeed / (8f * MathF.PI);
                V += force / mass * Dt;
                X += V * Dt;
                bool deep = soft;
                States.Add(new TruckSound
                {
                    EngineRpm = Powertrain.Rpm, GearboxRpm = Powertrain.Mode == GearMode.Neutral ? 0f : MathF.Max(0f, Powertrain.Rpm - Powertrain.ClutchSlip),
                    EngineLoad = Powertrain.Shifting ? 0f : Powertrain.EngineLoad, Carried = Mathx.Clamp01(MathF.Abs(Powertrain.ClutchLoad) / 900f),
                    WheelTurns = MathF.Abs(turns), Speed = V, Slip = slip, Sink = sink, Loose = deep ? 0f : 1f, Soft = deep ? 1f : 0f,
                    WinchSpeed = Winch != null && reel > 0f && Winch.Tension > 0f ? 0.2f * reel : 0f, WinchPull = Winch != null ? MathF.Min(1f, Winch.Tension / Truck.Winch.Motor.MaxPull) : 0f,
                    Braked = Powertrain.Brake > 0.5f || driver.Handbrake,
                });
            }
            return this;
        }
    }

    private static float[] Sound(List<TruckSound> states, VoiceConfig voice = null)
    {
        var synth = new TruckVoice(voice ?? new VoiceConfig(), Rate);
        var sound = new float[states.Count * PerStep];
        for (int i = 0; i < states.Count; i++)
        {
            TruckSound a = states[Math.Max(0, i - 1)], b = states[i];
            for (int k = 0; k < PerStep; k++) sound[i * PerStep + k] = synth.Next(TruckSound.Between(a, b, (k + 1f) / PerStep));
        }
        return sound;
    }

    // Strength at one frequency (Goertzel), with a window that keeps neighbours out.
    private static double At(float[] s, int from, int count, double hertz)
    {
        double w = 2 * Math.PI * hertz / Rate, c = 2 * Math.Cos(w), a = 0, b = 0;
        for (int i = 0; i < count; i++) { double x = s[from + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / count)), y = x + c * a - b; b = a; a = y; }
        return Math.Sqrt(Math.Max(0, a * a + b * b - c * a * b)) / count * 4;
    }

    private static double Loud(float[] s, int from, int count) { double sum = 0; for (int i = 0; i < count; i++) sum += s[from + i] * s[from + i]; return 10 * Math.Log10(sum / count + 1e-12); }

    private static double Band(float[] s, int from, int count, double low, double high) { double sum = 0; int n = 0; for (double f = low; f <= high; f *= 1.03) { double v = At(s, from, count, f); sum += v * v; n++; } return 10 * Math.Log10(sum / n + 1e-16); }

    private static void Check(string name, bool ok, string detail) { if (!ok) _failed++; Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}: {detail}"); }

    private static TruckSound Steady(float rpm, float throttle, float loose = 0f, float soft = 0f, float speed = 0f, float slip = 0f) => new TruckSound { EngineRpm = rpm, GearboxRpm = rpm, EngineLoad = throttle, Carried = throttle, Loose = loose, Soft = soft, Speed = speed, Slip = slip };

    private static float[] Hold(TruckSound s, float seconds) { var list = new List<TruckSound>(); for (int i = 0; i < seconds * 100; i++) list.Add(s); return Sound(list); }

    private static void Write(string file, float[] sound)
    {
        using var w = new BinaryWriter(File.Create(file));
        int bytes = sound.Length * 2;
        w.Write(0x46464952); w.Write(36 + bytes); w.Write(0x45564157); w.Write(0x20746D66); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16); w.Write(0x61746164); w.Write(bytes);
        foreach (float v in sound) w.Write((short)(v * 32000f));
    }

    private static int Main(string[] args)
    {
        var low = new DriverInput { AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
        DriverInput Low(float drive) { DriverInput i = low; i.Drive = drive; return i; }
        var drive = new Drive();
        drive.Part("Idling", On.Gravel, 5f, t => new DriverInput { Handbrake = true })
            .Part("Pulling away on gravel, through the gears", On.Gravel, 19f, t => new DriverInput { Drive = MathF.Min(1f, 0.35f + t * 0.4f) })
            .Part("Off the pedal", On.Gravel, 4f, t => new DriverInput())
            .Part("Braking", On.Gravel, 5f, t => new DriverInput { Drive = t < 3.2f ? -0.6f : 0f })
            .Part("Low range through mud", On.Mud, 11f, t => Low(0.45f + 0.35f * MathF.Sin(t * 0.9f)));
        drive.Slope = 0.2f;
        drive.Part("Stuck in deep mud, wheels spinning", On.DeepMud, 7f, t => Low(t < 5.5f ? 1f : 0f));
        drive.Winch = new WinchModel(UnityAsset.Read<VehicleSpec>("Vehicles/Heavy6x6", "spec").Winch.Motor);
        drive.Anchor = drive.X + 24f;
        drive.Winch.Hook(24f);
        drive.Part("Winch pulls it out, wheels helping gently", On.DeepMud, 11f, t => Low(0.3f), 1f);
        drive.Winch = null;
        drive.Slope = 0f;
        drive.Part("Idling again", On.Gravel, 4f, t => new DriverInput { Handbrake = true });

        float[] sound = Sound(drive.States);
        var watch = Stopwatch.StartNew();
        Sound(drive.States);
        double ns = watch.Elapsed.TotalMilliseconds * 1e6 / sound.Length;
        foreach ((float from, string name) in drive.Parts)
        {
            int i = Math.Min(drive.States.Count - 1, (int)(from * 100) + 300);
            TruckSound s = drive.States[i];
            Console.WriteLine($"{from,5:0.0} s  {name}: {s.EngineRpm:0} rpm, load {s.EngineLoad:0.00}, {s.Speed * 3.6f:0} km/h, slip {s.Slip:0.0} m/s, sunk {s.Sink * 100:0} cm, winch {s.WinchPull * 100:0} %, {Loud(sound, i * PerStep, Rate / 2):0.0} dB");
        }

        // The note of a six-cylinder four-stroke engine is three ignitions a turn. It must be the strongest near its place at every speed.
        foreach (float rpm in new[] { 700f, 1200f, 1800f, 2400f })
        {
            float[] s = Hold(Steady(rpm, 0.8f), 2f);
            double want = rpm / 20.0, best = 0, at = 0;
            for (double f = want * 0.75; f < want * 1.3; f += 0.1) { double v = At(s, Rate, Rate * 9 / 10, f); if (v > best) { best = v; at = f; } }
            Check($"note at {rpm:0} rpm", Math.Abs(at - want) < 0.5, $"{at:0.0} Hz, should be {want:0.0}");
        }
        // Half orders are what an uneven cylinder sounds like. A little is alive, much is a misfire.
        float[] even = Hold(Steady(2400f, 0.8f), 3f);
        double uneven = 20 * Math.Log10(At(even, Rate, Rate, 140) / At(even, Rate, Rate, 120));
        Check("no misfire", uneven < -9 && uneven > -30, $"half order {uneven:0.0} dB against the note at 2400 rpm");
        float[] light = Hold(Steady(1500f, 0f), 2f), full = Hold(Steady(1500f, 1f), 2f);
        double more = Loud(full, Rate, Rate) - Loud(light, Rate, Rate);
        Check("pulling is louder than coasting at the same speed", more > 4 && more < 16, $"{more:0.0} dB");
        float[] none = Hold(Steady(900f, 0.1f, 0, 0, 5f), 3f), gravel = Hold(Steady(900f, 0.1f, 1, 0, 5f), 3f), mud = Hold(Steady(900f, 0.1f, 0, 1, 1f, 4f), 3f);
        double high = Band(gravel, Rate, 65536, 1500, 5000) - Band(none, Rate, 65536, 1500, 5000), deep = Band(mud, Rate, 65536, 130, 260) - Band(none, Rate, 65536, 130, 260);
        Check("gravel adds a bright sound", high > 6, $"{high:0.0} dB more from 1.5 to 5 kHz");
        Check("spinning in mud adds a dull one", deep > 3, $"{deep:0.0} dB more from 130 to 260 Hz");
        float peak = 0f, jump = 0f; int hot = 0;
        for (int i = 1; i < sound.Length; i++) { peak = MathF.Max(peak, MathF.Abs(sound[i])); jump = MathF.Max(jump, MathF.Abs(sound[i] - sound[i - 1])); if (MathF.Abs(sound[i]) > 0.9f) hot++; }
        Check("never overdriven", peak < 0.98f && hot < sound.Length / 2000, $"peak {peak:0.00}, {hot} of {sound.Length} samples above 0.9");
        Check("no clicks", jump < 0.5f, $"largest step between two samples {jump:0.00}");
        float[] again = Sound(drive.States);
        bool same = true;
        for (int i = 0; i < sound.Length; i++) same &= sound[i] == again[i];
        Check("the same drive sounds the same", same, "to the bit");
        long before = GC.GetAllocatedBytesForCurrentThread();
        var one = new TruckVoice(new VoiceConfig(), Rate);
        long made = GC.GetAllocatedBytesForCurrentThread();
        TruckSound held = Steady(1500f, 0.6f, 1f, 0f, 5f, 1f);
        float keep = 0f;
        for (int i = 0; i < Rate; i++) keep += one.Next(held);
        Check("no garbage while it runs", GC.GetAllocatedBytesForCurrentThread() == made, $"{made - before} bytes once at the start, {(keep == 0f ? "silent" : "0 after")}");
        Console.WriteLine($"cost: {ns:0} ns a sample on this computer, {ns * Rate / 1e7:0.00} % of one of its cores at 48 kHz");

        string file = args.Length > 0 ? args[0] : "truck.wav";
        Write(file, sound);
        if (args.Length > 2) Write(args[2], Sound(drive.States, new VoiceConfig { Open = 0f, Knock = 0.7f, Gears = 1.6f, Ground = 0.7f }));
        if (args.Length > 1) using (var w = new StreamWriter(args[1])) { w.WriteLine("t,rpm,throttle,kmh,slip,sink,winch"); for (int i = 0; i < drive.States.Count; i += 10) { TruckSound s = drive.States[i]; w.WriteLine(FormattableString.Invariant($"{i / 100f:0.0},{s.EngineRpm:0},{s.EngineLoad:0.00},{s.Speed * 3.6f:0.0},{s.Slip:0.00},{s.Sink:0.000},{s.WinchPull:0.00}")); } }
        Console.WriteLine(_failed == 0 ? $"All passed; {sound.Length / (float)Rate:0} s of sound in {Path.GetFileName(file)}" : $"{_failed} failed");
        return _failed;
    }
}
