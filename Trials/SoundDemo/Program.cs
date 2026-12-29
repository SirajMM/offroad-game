using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Offroad.Core;

/// <summary>Drives the truck with the real simulation core, lets the voice of the truck hear its state, writes a WAV file and checks it.</summary>
internal static class Program
{
    private const int Rate = 48000, PerStep = Rate / 100;
    private static int _failed;

    private static readonly VehicleSpec Truck = UnityAsset.Read<VehicleSpec>("Vehicles/Heavy6x6", "spec");
    private static readonly float MostTorque = Truck.Powertrain.TorqueCurve.Max();

    /// <summary>
    /// Engine, gears, tyres, springs, sinking and winch are the real ones of the game. Only the body is simpler than in Unity: it goes along a
    /// line, up and down, and nods; the road under each wheel is made of a few waves.
    /// </summary>
    private class Drive
    {
        private const float Dt = 0.01f, Mass = 9500f + 2900f, Nod = Mass * 2.2f * 2.2f; // kg, kg m²
        private static readonly SuspensionConfig Springs = SuspensionPreset.All[0].Suspension;
        private readonly Wheel[] _wheels = new Wheel[6];
        private readonly Powertrain _powertrain = new Powertrain(Truck.Powertrain, Truck.Tyre, Array.ConvertAll(Truck.Axles, a => a.Drive));
        private readonly TruckEar _ear = new TruckEar(Truck.Powertrain, Truck.Winch.Motor.MaxPull);
        private readonly float[] _pushed = new float[6];
        public readonly List<TruckSound> Heard = new List<TruckSound>();
        public readonly List<TruckState> States = new List<TruckState>();
        public readonly List<(float From, string Name)> Parts = new List<(float, string)>();
        public WinchModel Winch;
        public float V, X, Anchor, Slope;
        private float _height = 0.25f, _rise, _tilt, _nod; // of the mounts over a flat road, m; upwards, m/s; front up, rad and rad/s

        public Drive() { for (int i = 0; i < 6; i++) _wheels[i] = new Wheel(); }

        /// <param name="rough">Height of the road for a place along it, m, and for the left (0) or right (1) wheels.</param>
        public Drive Part(string name, Surface ground, float seconds, Func<float, int, float> rough, Func<float, DriverInput> input, float reel = 0f)
        {
            Parts.Add((Heard.Count * Dt, name));
            float start = X;
            for (int s = 0; s < seconds / Dt; s++)
            {
                DriverInput driver = input(s * Dt);
                float lift = -Mass * Mathx.Gravity, turn = 0f, ease = MathF.Min(1f, s * Dt); // the new road begins gently
                for (int i = 0; i < 6; i++)
                {
                    Wheel w = _wheels[i];
                    float z = Truck.Axles[i / 2].Z, before = _pushed[i];
                    float allowed = _height + z * _tilt - ease * rough(X + z, i % 2) + w.Sink;
                    _pushed[i] = Mathx.Clamp(Springs.Travel - allowed, 0f, Springs.Travel * 1.3f);
                    w.Surface = ground;
                    w.Grounded = allowed < Springs.Travel;
                    w.Load = w.Grounded ? SuspensionModel.Force(Springs, Truck.DesignMass / 6f, _pushed[i], (_pushed[i] - before) / Dt) : 0f;
                    w.VelLong = V;
                    lift += w.Load;
                    turn += w.Load * z;
                    TyreModel.StepSink(Truck.Tyre, w, Truck.KerbMass * Mathx.Gravity / 6f, Dt);
                }
                if (Winch != null) driver = Winch.Assist(driver, reel);
                _powertrain.Step(_wheels, driver, V, Dt);
                float force = -0.5f * 1.2f * Truck.DragArea * V * MathF.Abs(V) - Mass * Mathx.Gravity * MathF.Sin(Slope);
                if (Winch != null) { Winch.Step(Anchor - X, -V, reel, Dt); force += Winch.Tension; }
                foreach (Wheel w in _wheels) force += w.ForceLong;
                V += force / Mass * Dt;
                X += V * Dt;
                _rise += lift / Mass * Dt;
                _height += _rise * Dt;
                _nod += turn / Nod * Dt;
                _tilt += _nod * Dt;

                var state = new TruckState
                {
                    Speed = V, EngineRpm = _powertrain.Rpm, EngineLoad = _powertrain.EngineLoad, Throttle = _powertrain.Throttle, Brake = _powertrain.Brake, ClutchSlip = _powertrain.ClutchSlip, ClutchTorque = _powertrain.ClutchLoad,
                    Mode = _powertrain.Mode, Gear = _powertrain.Gear + 1, Reversing = _powertrain.Reversing, Shifting = _powertrain.Shifting, Handbrake = driver.Handbrake,
                };
                _ear.Begin(state, 6, Dt);
                for (int i = 0; i < 6; i++) _ear.Add(WheelState.Of(_wheels[i], Truck.Tyre, _pushed[i] / Springs.Travel, 0f, ground.SinkDepth > 0.1f), Springs);
                if (Winch != null) _ear.Winch(Winch.Length, Winch.Tension, reel);
                Heard.Add(_ear.End());
                States.Add(state);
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

    private static double Loud(float[] s, int from, int count) { double sum = 0; for (int i = 0; i < count; i++) sum += s[from + i] * s[from + i]; return 10 * Math.Log10(sum / count + 1e-12); }

    private static void Check(string name, bool ok, string detail) { if (!ok) _failed++; Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}: {detail}"); }

    private static void Write(string file, float[] sound)
    {
        using var w = new BinaryWriter(File.Create(file));
        int bytes = sound.Length * 2;
        w.Write(0x46464952); w.Write(36 + bytes); w.Write(0x45564157); w.Write(0x20746D66); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16); w.Write(0x61746164); w.Write(bytes);
        foreach (float v in sound) w.Write((short)(v * 32000f));
    }

    private static float Bumps(float x, int side) => 0.012f * MathF.Sin(x * 2.1f + side) + 0.008f * MathF.Sin(x * 5.3f + side * 2f);
    private static float Holes(float x, int side) => 0.035f * MathF.Sin(x * 1.1f + side * 1.3f) + 0.02f * MathF.Sin(x * 2.7f);
    /// <summary>Boulders of up to 30 cm, left and right not at the same place.</summary>
    private static float Boulders(float x, int side) { float a = MathF.Max(0f, MathF.Sin(x * 1.9f + side * 2.1f)), b = MathF.Max(0f, MathF.Sin(x * 3.3f + side)); return 0.28f * MathF.Sqrt(a) * (0.6f + 0.4f * MathF.Sin(x * 0.7f)) + 0.05f * b; }

    private static VoiceConfig Only(Action<VoiceConfig> part) { var c = new VoiceConfig { Exhaust = 0f, Knock = 0f, Intake = 0f, Turbo = 0f, Air = 0f, Gears = 0f, Ground = 0f, Winch = 0f, Blows = 0f }; part(c); return c; }

    private static int Main(string[] args)
    {
        DriverInput Low(float pedal) => new DriverInput { AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low, Drive = pedal };
        DriverInput All(float pedal) => new DriverInput { AllWheelDrive = true, DiffLock = true, Drive = pedal };
        var drive = new Drive();
        drive.Part("Idling", On.Gravel, 2.5f, Bumps, t => new DriverInput { Handbrake = true })
            .Part("Gravel: pulling away, through the gears", On.Gravel, 13.5f, Bumps, t => new DriverInput { Drive = MathF.Min(1f, 0.4f + t * 0.4f) })
            .Part("Gravel: off the pedal, then braking", On.Gravel, 5f, Bumps, t => new DriverInput { Drive = t < 2f ? 0f : -0.55f })
            .Part("Mud", On.Mud, 5f, Holes, t => All(t < 0.5f ? 0.3f : 0.75f));
        drive.Slope = 0.12f;
        drive.Part("Deep mud: stuck, wheels spinning", On.DeepMud, 6f, Holes, t => All(t < 5f ? 1f : 0f));
        drive.Winch = new WinchModel(Truck.Winch.Motor);
        drive.Anchor = drive.X + 22f;
        drive.Winch.Hook(22f);
        drive.Part("The winch pulls it out, wheels helping from 37 s on", On.DeepMud, 9f, Holes, t => Low(t < 5f ? 0f : 0.3f), 1f);
        drive.Winch = null;
        drive.Slope = 0.16f;
        drive.Part("A climb on earth", On.Earth, 9f, Bumps, t => All(1f));
        drive.Slope = 0f;
        drive.Part("Rock: slowly over boulders", On.Rock, 6f, Boulders, t => t < 0.8f ? All(-0.7f) : Low(0.35f + 0.25f * MathF.Sin(t * 1.7f)))
            .Part("Rock: too fast, the springs hit their stops", On.Rock, 4f, Boulders, t => All(t < 2.6f ? 0.8f : -0.6f))
            .Part("Idling again", On.Gravel, 2f, Bumps, t => new DriverInput { Handbrake = true });

        float[] sound = Sound(drive.Heard), cab = Sound(drive.Heard, VoiceConfig.Cab()), engine = Sound(drive.Heard, VoiceConfig.EngineOnly());
        float[] gears = Sound(drive.Heard, Only(c => c.Gears = 1f)), ground = Sound(drive.Heard, Only(c => c.Ground = 1f)), winch = Sound(drive.Heard, Only(c => c.Winch = 1f)), blows = Sound(drive.Heard, Only(c => c.Blows = 1f));
        Console.WriteLine("Each second; loudness in dB of the engine alone, gears, ground, winch, blows; what struck: k clunk, g gear, s spring at its stop, d wheel dropped out");
        int part = 0;
        double nearest = 99;
        string where = "";
        for (int sec = 0; sec * 100 < drive.Heard.Count; sec++)
        {
            for (; part < drive.Parts.Count && drive.Parts[part].From < sec + 1; part++) Console.WriteLine($"  {drive.Parts[part].From:0.0} s  {drive.Parts[part].Name}");
            int from = sec * 100, to = Math.Min(from + 100, drive.Heard.Count);
            TruckState t = drive.States[from + (to - from) / 2];
            TruckSound h = drive.Heard[from + (to - from) / 2];
            DrivingSound a = drive.Heard[Math.Max(0, from - 1)].Driving, b = drive.Heard[to - 1].Driving;
            string struck = new string('k', b.Clunk.Count - a.Clunk.Count) + new string('g', b.GearIn.Count - a.GearIn.Count) + new string('s', b.Stop.Count - a.Stop.Count) + new string('d', b.Droop.Count - a.Droop.Count);
            double L(float[] s) => Loud(s, from * PerStep, (to - from) * PerStep);
            string D(float[] s) => L(s) < -90 ? "  -" : $"{L(s),3:0}";
            Console.WriteLine($"{sec,4}  {t.GearLabel} {t.EngineRpm,4:0} rpm load {t.EngineLoad:0.0} {t.Speed * 3.6f,4:0} km/h slip {h.Slip,4:0.0} sunk {h.Sink * 100,3:0} cm winch {h.WinchPull * 100,3:0} %  | {D(engine)} {D(gears)} {D(ground)} {D(winch)} {D(blows)}  {struck}");
            double others = 10 * Math.Log10(new[] { gears, ground, winch, blows }.Sum(s => Math.Pow(10, L(s) / 10)));
            if (L(engine) - others < nearest) { nearest = L(engine) - others; where = $"second {sec}"; }
        }
        Check("the engine stays in front", nearest > 0, $"closest in {where}, {nearest:0.0} dB; on the whole {Loud(engine, 0, engine.Length) - 10 * Math.Log10(new[] { gears, ground, winch, blows }.Sum(s => Math.Pow(10, Loud(s, 0, s.Length) / 10))):0.0} dB");
        foreach ((string name, float[] s) in new[] { ("outside", sound), ("cab", cab) })
        {
            float peak = 0f, jump = 0f;
            int hot = 0;
            for (int i = 1; i < s.Length; i++) { peak = MathF.Max(peak, MathF.Abs(s[i])); jump = MathF.Max(jump, MathF.Abs(s[i] - s[i - 1])); if (MathF.Abs(s[i]) > 0.9f) hot++; }
            Check($"never overdriven, {name}", peak < 0.98f && hot < s.Length / 2000, $"peak {peak:0.00}, {hot} of {s.Length} samples above 0.9, {Loud(s, 0, s.Length):0.0} dB");
            Check($"no clicks, {name}", jump < 0.5f, $"largest step between two samples {jump:0.00}");
        }
        Check("the same drive sounds the same", sound.SequenceEqual(Sound(drive.Heard)), "to the bit");
        double Time(VoiceConfig c, List<TruckSound> heard) { double best = 1e9; for (int n = 0; n < 3; n++) { var watch = Stopwatch.StartNew(); Sound(heard, c); best = Math.Min(best, watch.Elapsed.TotalMilliseconds * 1e6 / sound.Length); } return best; }
        double all = Time(new VoiceConfig(), drive.Heard), alone = Time(new VoiceConfig(), drive.Heard.Select(h => { h.Driving = default; return h; }).ToList());
        Console.WriteLine($"cost over the whole drive: {all:0} ns a sample on this computer, {all * Rate / 1e7:0.00} % of one of its cores at 48 kHz; the engine alone {alone:0} ns");

        string[] names = { "outside.wav", "states.csv", "cab.wav", "engine.wav" };
        for (int i = 0; i < Math.Min(4, args.Length); i++) names[i] = args[i];
        Write(names[0], sound);
        if (args.Length > 2) Write(names[2], cab);
        if (args.Length > 3) Write(names[3], engine);
        if (args.Length > 1) using (var w = new StreamWriter(names[1])) { w.WriteLine("t,gear,rpm,throttle,kmh,slip,sink,winch"); for (int i = 0; i < drive.Heard.Count; i += 10) { TruckSound s = drive.Heard[i]; w.WriteLine(FormattableString.Invariant($"{i / 100f:0.0},{drive.States[i].GearLabel},{s.EngineRpm:0},{s.EngineLoad:0.00},{s.Speed * 3.6f:0.0},{s.Slip:0.00},{s.Sink:0.000},{s.WinchPull:0.00}")); } }
        Console.WriteLine(_failed == 0 ? $"All passed; {sound.Length / (float)Rate:0} s of sound" : $"{_failed} failed");
        return _failed;
    }
}
