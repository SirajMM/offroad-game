using System;
using System.Collections.Generic;
using System.Linq;
using Offroad;
using Offroad.Core;

/// <summary>
/// What is heard of cable, logs, play and springs, on trial. Winch, cargo and drivetrain are those of the game; the truck on its cable is one mass, and ruts are waves under two springs. Figures only; whether it
/// sounds good is for ears.
/// </summary>
internal static partial class Program
{
    /// <summary>A truck that can be pulled, driven and leaned, and the ear beside it.</summary>
    private class Hauled
    {
        public const float Mass = 12405f; // kg, with logs
        private static readonly SuspensionConfig Springs = new SuspensionConfig();
        private static readonly VehicleSpec Spec = VehicleTests.Heavy;
        public readonly List<TruckSound> Heard = new List<TruckSound>();
        public readonly List<float> Pulls = new List<float>();
        public readonly TruckEar Ear;
        public TruckState State = new TruckState { EngineRpm = 1100f, ClutchSlip = 1100f, Gear = 1, AllWheelDrive = true };
        public WinchModel Cable;
        public CargoState Logs;
        public LooseLoad Loose;
        public float X, V, Hook, Holds, Back; // m, m/s, m; N the mud holds, N downhill
        public float Lean, Hop = 1f, Left = 0.4f, Right = 0.4f; // g to the right and onto the bed; springs pushed in, as a share
        private readonly CableReading _reading = new CableReading();

        public Hauled(bool haul = true) => Ear = new TruckEar(Spec.Powertrain, Spec.Winch.Motor.MaxPull) { Haul = haul };

        public float Time => Heard.Count * Dt;
        private const float Dt = 0.01f;

        public Hauled Tie(float distance)
        {
            Cable = new WinchModel(Spec.Winch.Motor);
            Cable.Hook(distance);
            Hook = X + distance;
            _reading.Begin(0f);
            return this;
        }

        public Hauled Run(float seconds, float reel = 0f, Action<float> each = null)
        {
            for (int i = 0; i < (int)MathF.Round(seconds / Dt); i++)
            {
                each?.Invoke(i * Dt);
                if (Cable != null)
                {
                    Cable.Step(Hook - X, -V, reel, Dt);
                    _reading.Step(Cable.Tension, Cable.Length - (Hook - X), reel, Spec.Winch.Motor.MaxPull, Dt);
                    float push = (Cable.Tension - Back) * Dt / Mass, most = Holds * Dt / Mass; // mud holds as long as it can, then it drags
                    V = MathF.Abs(V + push) <= most ? 0f : V + push - MathF.Sign(V + push) * most;
                    X += V * Dt;
                }
                Ear.Begin(State, 6, Dt);
                for (int w = 0; w < 6; w++) Ear.Add(new WheelState { Grounded = true, Ground = On.Earth, Load = 20000f, Compression = w % 2 == 0 ? Left : Right }, Springs);
                if (Cable != null)
                {
                    Ear.Winch(Cable.Length, Cable.Tension, reel);
                    Ear.Cable(Cable.Length, _reading.Pull, reel);
                }
                Loose?.Step(0f, Lean, Hop, Dt);
                if (Logs != null)
                {
                    Logs.Step(0f, Lean, Hop, Dt, Loose != null && Loose.Sliding);
                    Ear.Logs(Logs, Loose);
                }
                Heard.Add(Ear.End());
                Pulls.Add(_reading.Pull);
            }
            return this;
        }

        /// <summary>Over ruts of this depth, m, and this distance from each other, m, not at the same place left and right.</summary>
        public Hauled Ruts(float seconds, float speed, float deep, float apart)
        {
            const float track = 2f, stiff = 100f, damp = 7f; // the springs of the truck: 1.6 Hz, 0.35
            float a = 0f, b = 0f, va = 0f, vb = 0f, x = 0f;
            return Run(seconds, 0f, t =>
            {
                float ease = MathF.Min(1f, MathF.Min(t, seconds - t)), at = 2f * MathF.PI * x / apart;
                x += speed * Dt;
                float ga = deep * 0.5f * ease * (MathF.Sin(at) + 0.3f * MathF.Sin(2.7f * at)), gb = deep * 0.5f * ease * MathF.Sin(at * 0.83f + 1.9f);
                float fa = stiff * (ga - a) - damp * va, fb = stiff * (gb - b) - damp * vb;
                va += fa * Dt; vb += fb * Dt; a += va * Dt; b += vb * Dt;
                Lean = (a - b) / track - (fa - fb) / track * 1.25f / Mathx.Gravity; // the left is higher: to the right; less what the load is thrown by, 1.25 m up
                Hop = 1f + 0.5f * (fa + fb) / Mathx.Gravity;
                (Left, Right) = (0.4f + (ga - a) / Springs.Travel, 0.4f + (gb - b) / Springs.Travel);
                State.Speed = speed;
            });
        }

        public float[] Play(VoiceConfig config = null)
        {
            var voice = new TruckVoice(config ?? Only(), SoundRate);
            var sound = new float[Heard.Count * SoundStep];
            TruckSound now = Heard[0];
            for (int i = 0; i < Heard.Count; i++)
            {
                now.Driving = Heard[i].Driving;
                for (int k = 0; k < SoundStep; k++) { now.Follow(Heard[i], 0.0017f); sound[i * SoundStep + k] = voice.Next(now); }
            }
            return sound;
        }

        /// <summary>Nothing but what is new.</summary>
        public static VoiceConfig Only() => new VoiceConfig { Exhaust = 0f, Knock = 0f, Intake = 0f, Turbo = 0f, Air = 0f, Gears = 0f, Ground = 0f, Winch = 0f, Blows = 0f };

        public int Count(Func<HaulSound, Blow> which, float from = 0f, float to = 1e6f)
        {
            int a = (int)MathF.Round(from / Dt), b = Math.Min(Heard.Count, (int)MathF.Round(to / Dt));
            return which(Heard[b - 1].Driving.Haul).Count - (a == 0 ? 0 : which(Heard[a - 1].Driving.Haul).Count);
        }

        public float Hardest(Func<HaulSound, Blow> which, float from = 0f)
        {
            float most = 0f;
            for (int i = Math.Max(1, (int)(from / Dt)); i < Heard.Count; i++) if (which(Heard[i].Driving.Haul).Count != which(Heard[i - 1].Driving.Haul).Count) most = MathF.Max(most, which(Heard[i].Driving.Haul).Strength);
            return most;
        }

        public float Most(Func<HaulSound, float> which, float from = 0f, float to = 1e6f) => Heard.Skip((int)(from / Dt)).Take((int)((MathF.Min(to, Time) - from) / Dt)).Max(s => which(s.Driving.Haul));
    }

    private static Cargo Timber => new Cargo { Id = "logs", Name = "Logs", Kind = CargoKind.Logs, Mass = 2905f, Height = 1.25f, Fragility = 0f };

    /// <summary>The truck is dug in: cable taken up, pulled, held, let out, pulled again and taken off while it is tight.</summary>
    private static Hauled Recovery(bool haul = true)
    {
        Hauled h = new Hauled(haul) { Holds = 50000f }.Tie(25f);
        h.Run(1f).Run(8f, 1f).Run(2f).Run(2f, -1f).Run(4f, 1f);
        h.Cable = null;
        return h.Run(2f);
    }

    /// <summary>The loaded truck sets off and goes up through its gears, with the drivetrain of the game.</summary>
    private static Hauled Gearwork(bool haul = true)
    {
        var h = new Hauled(haul);
        var truck = new Balance(On.Earth);
        void Go(float seconds, float pedal) => h.Run(seconds, 0f, t =>
        {
            truck.Input = new DriverInput { Drive = pedal, AllWheelDrive = true, Handbrake = pedal == 0f && truck.V < 0.1f };
            truck.Run(0.01f);
            Powertrain p = truck.Powertrain;
            h.State = new TruckState { Speed = truck.V, EngineRpm = p.Rpm, EngineLoad = p.EngineLoad, ClutchSlip = p.ClutchSlip, ClutchTorque = p.ClutchLoad, Mode = p.Mode, Gear = p.Gear + 1, Reversing = p.Reversing, Shifting = p.Shifting, AllWheelDrive = true };
        });
        Go(1f, 0f);
        Go(11f, 0.9f);
        Go(2f, 0f);
        Go(3f, 0.9f);
        return h;
    }

    private static float Steepest(float[] s) { float most = 0f; for (int i = 1; i < s.Length; i++) most = MathF.Max(most, MathF.Abs(s[i] - s[i - 1])); return most; }

    private static void HaulSounds()
    {
        HaulCable();
        HaulLogs();
        HaulGears();
        HaulSafe();
    }

    private static void HaulCable()
    {
        Hauled w = Recovery();
        float[] s = w.Play();
        Check("the cable strikes once when it comes under load, not while it pulls", w.Count(h => h.Taut, 0f, 9f) == 1 && w.Count(h => h.Taut) == 2, $"{w.Count(h => h.Taut, 0f, 9f)} in 8 s of pulling, {w.Count(h => h.Taut)} in all; the pull of single steps jumps there by {StepOfPull():0} kN");
        Check("it falls when it is let out and when it is taken off tight, not when the truck only eases", w.Count(h => h.Slack, 0f, 11f) == 0 && w.Count(h => h.Slack, 11f, 13f) == 1 && w.Count(h => h.Slack, 17f) == 1, $"{w.Count(h => h.Slack, 0f, 11f)} while holding, {w.Count(h => h.Slack, 11f, 13f)} letting out, {w.Count(h => h.Slack, 17f)} taken off at {w.Pulls[1690] / 1000f:0} kN");
        Check("an even pull is not heard by the new voice", Largest(s, 4f, 8.9f) == 0f, "exactly 0 from 4 to 8.9 s; the motor itself is heard as before");
        Hauled Taken(float reel) => new Hauled { Holds = 50000f }.Tie(25f).Run(4f, reel);
        Hauled gently = Taken(0.15f), fully = Taken(1f);
        double softly = Level(gently.Play(), 0f, 4f), hard = Level(fully.Play(), 0f, 4f);
        Check("the faster the cable comes tight, the harder the blow", fully.Hardest(h => h.Taut) > gently.Hardest(h => h.Taut) + 0.2f && hard > softly + 4, $"lever at 15 %: {gently.Hardest(h => h.Taut):0.00}, {softly:0.0} dB; full: {fully.Hardest(h => h.Taut):0.00}, {hard:0.0} dB");

        // Down a slope on the cable: the brake of the drum holds the truck, the motor is helped.
        Hauled Down(float back) { var h = new Hauled { Back = back, Holds = 2000f }.Tie(10f); h.Run(3f, 1f).Run(1f); h.Run(4f, -1f); return h; }
        Hauled steep = Down(40000f), flat = Down(22000f);
        double rubs = Level(steep.Play(), 5f, 7.5f), little = Level(flat.Play(), 5f, 7.5f);
        Check("letting out under load the brake rubs, the more the truck hangs on it", steep.Heard[650].Driving.Haul.Drag > 0.4f && rubs > little + 4, $"{steep.Pulls[650] / 1000f:0} kN: {rubs:0.0} dB, {flat.Pulls[650] / 1000f:0} kN: {little:0.0} dB");
        VoiceConfig motor = Hauled.Only();
        (motor.Winch, motor.Haul) = (1f, 0f);
        float[] down = steep.Play(motor);
        var before = new Hauled(false) { Back = 40000f, Holds = 2000f }.Tie(10f);
        before.Run(3f, 1f).Run(1f);
        before.Run(4f, -1f);
        float[] old = before.Play(motor);
        double high = Tone(old, 5f, 7.5f, 200, 800, 1), low = Tone(down, 5f, 7.5f, 200, 800, 1);
        Check("the motor runs lighter when it lets out than it did", Level(down, 5f, 7.5f) < Level(old, 5f, 7.5f) - 1 && low < high * 0.95, $"{low:0} instead of {high:0} Hz, {Level(old, 5f, 7.5f) - Level(down, 5f, 7.5f):0.0} dB less; reeling in it is the same");
        Hauled slips = new Hauled().Tie(10f);
        slips.Run(0.5f);
        slips.Cable = null;
        for (int i = 0; i < 100; i++) { slips.Ear.Begin(slips.State, 6, 0.01f); slips.Ear.Cable(10f + i * 0.004f, 130000f, 0f); slips.Heard.Add(slips.Ear.End()); slips.Pulls.Add(130000f); }
        Check("the brake is heard when it slips under too heavy a load", slips.Heard[^1].Driving.Haul.Drag > 0.5f, $"{slips.Heard[^1].Driving.Haul.Drag:0.00} at 0.4 m/s and 130 kN, with the lever let go");
    }

    private static float StepOfPull()
    {
        Hauled h = new Hauled { Holds = 50000f }.Tie(25f).Run(3f, 1f);
        float most = 0f, was = h.Cable.Tension;
        h.Run(1f, 1f, t => { most = MathF.Max(most, MathF.Abs(h.Cable.Tension - was)); was = h.Cable.Tension; });
        return most / 1000f;
    }

    private static void HaulLogs()
    {
        Hauled Logs(Action<Hauled> drives, bool haul = true) { var h = new Hauled(haul) { Logs = new CargoState(Timber) }; drives(h); return h; }
        Hauled stands = Logs(h => h.Run(5f)), leans = Logs(h => { h.Lean = 0.3f; h.Run(8f); });
        Check("logs on a truck that stands are silent, level or leaning", Largest(stands.Play(), 0f, 5f) == 0f && Largest(leans.Play(), 2f, 8f) == 0f, "exactly 0");
        Hauled road = Logs(h => h.Ruts(12f, 8f, 0.02f, 3.5f)), slow = Logs(h => h.Ruts(12f, 1.5f, 0.15f, 3.5f)), fast = Logs(h => h.Ruts(12f, 3f, 0.15f, 3.5f)), wild = Logs(h => h.Ruts(12f, 6f, 0.1f, 3.5f));
        string Say(Hauled h) => $"{h.Count(s => s.Log)} knocks, hardest {h.Hardest(s => s.Log):0.00}, creaking {h.Heard.Average(s => s.Driving.Haul.Logs):0.00}, springs {h.Heard.Average(s => s.Driving.Haul.Springs):0.00}, {Level(h.Play(), 0f, 12f):0.0} dB";
        double a = Level(slow.Play(), 0f, 12f), b = Level(fast.Play(), 0f, 12f), c = Level(wild.Play(), 0f, 12f);
        Check("logs knock and creak the more, the harder the ruts throw them", Level(road.Play(), 0f, 12f) < b - 6 && slow.Count(s => s.Log) >= 2 && fast.Hardest(s => s.Log) > slow.Hardest(s => s.Log) && b > a + 3 && c > b, $"gravel, 2 cm, 8 m/s: {Say(road)}; ruts of 15 cm, 1.5 m/s: {Say(slow)}; 3 m/s: {Say(fast)}; 10 cm, 6 m/s: {Say(wild)}");
        Check("never more than five knocks a second", wild.Count(s => s.Log) <= 60, $"{wild.Count(s => s.Log)} in 12 s");
        Hauled tips = Logs(h => { h.Lean = 0.2f; h.Run(3f); h.Lean = -0.2f; h.Run(3f); }), shifts = Logs(h => { h.Run(1f); h.Lean = 0.65f; h.Run(0.3f); h.Lean = 0f; h.Run(2f); });
        Check("one knock when they fall against the other stakes, and one when the lashings give way", tips.Count(s => s.Log) == 1 && shifts.Count(s => s.Log) == 1, $"{tips.Count(s => s.Log)} and {shifts.Count(s => s.Log)}, as hard as {tips.Hardest(s => s.Log):0.00} and {shifts.Hardest(s => s.Log):0.00}");
        Hauled loose = new Hauled { Logs = new CargoState(Timber), Loose = new LooseLoad(0.3f, 0.3f, 0.15f, 0f) };
        loose.Run(1f);
        loose.Lean = 0.6f;
        loose.Run(3f);
        Check("loose logs knock when they meet the side of the bed, as fast as they do", loose.Count(s => s.Log) == 1 && loose.Most(s => s.Logs) > 0.5f && loose.Heard[^1].Driving.Haul.Logs == 0f, $"{loose.Count(s => s.Log)} of {loose.Hardest(s => s.Log):0.00}, sliding {loose.Most(s => s.Logs):0.00}, then quiet");
    }

    private static void HaulGears()
    {
        Hauled g = Gearwork();
        int gears = g.Heard[^1].Driving.GearIn.Count, clunks = g.Heard[^1].Driving.Clunk.Count;
        Check("the play is taken up when the load comes back: setting off and after each gear", gears == 3 && g.Count(h => h.TakeUp) == 1 + gears && clunks == 2, $"{g.Count(h => h.TakeUp)} for 1 start and {gears} gears, hardest {g.Hardest(h => h.TakeUp):0.00}; {clunks} clunks where the load changed its side, as before");
        var locks = new Hauled();
        locks.Run(1f);
        locks.State.DiffLock = true;
        locks.Run(1f);
        locks.State.AllWheelDrive = false;
        locks.Run(1f);
        Check("joining and freeing axles is heard once each", locks.Count(h => h.Lock) == 2, $"{locks.Count(h => h.Lock)}");
        Hauled Pushes(float speed) { var h = new Hauled(); h.Run(3f, 0f, t => h.Left = 0.2f + MathF.Min(0.5f, speed * t / 0.45f)); return h; }
        Hauled creeps = Pushes(0.02f), moves = Pushes(0.15f), moves2 = Pushes(0.4f), trembles = new Hauled();
        trembles.Run(3f, 0f, t => trembles.Left = 0.4f + 0.02f * MathF.Sin(2f * MathF.PI * 11f * t));
        Check("loaded springs rub while they move far, not while they creep or tremble", creeps.Most(h => h.Springs) == 0f && moves.Most(h => h.Springs) > 0.1f && moves2.Most(h => h.Springs) > moves.Most(h => h.Springs) && trembles.Most(h => h.Springs) < 0.1f, $"2 cm/s {creeps.Most(h => h.Springs):0.00}, 15 cm/s {moves.Most(h => h.Springs):0.00}, 40 cm/s {moves2.Most(h => h.Springs):0.00}, trembling by 9 mm 11 times a second {trembles.Most(h => h.Springs):0.00}");
    }

    private static void HaulSafe()
    {
        // Without the trial: nothing is heard of it, and everything else is the same to the bit as if the new parts did not exist for the ear.
        Hauled off = Recovery(false);
        bool none = off.Heard.All(s => s.Driving.Haul.Equals(default(HaulSound)));
        VoiceConfig without = new VoiceConfig { Haul = 0f };
        Check("without the trial nothing of it is made, and the truck sounds the same to the bit", none && off.Play(new VoiceConfig()).SequenceEqual(off.Play(without)), $"{off.Heard.Count} steps; compared with the version before over 94 s of driving, see docs/testing.md");

        Hauled all = new Hauled { Logs = new CargoState(Timber), Holds = 50000f }.Tie(25f);
        for (int i = 0; i < 1000; i++)
        {
            all.Lean = i / 30 % 2 == 0 ? 0.7f : -0.7f;
            all.Hop = i / 20 % 2 == 0 ? 0.3f : 2f;
            all.Left = i / 25 % 2 == 0 ? 0.1f : 0.7f;
            all.State.ClutchTorque = i / 50 % 2 == 0 ? 0f : 900f;
            all.State.DiffLock = i / 40 % 2 == 0;
            all.Run(0.01f, i / 200 % 2 == 0 ? 1f : -1f);
        }
        float[] s = all.Play(), whole = all.Play(new VoiceConfig());
        Check("no clicks and never too loud when everything happens at once", Steepest(s) < 0.12f && whole.Max() < 1f, $"largest step between two samples {Steepest(s):0.000}, peak {s.Max():0.00}; the whole truck {whole.Max():0.00}");
        // The limit for blows is the one DrivingSoundTests has.

        Hauled ends = all;
        (ends.Lean, ends.Hop, ends.Cable, ends.Logs) = (0f, 1f, null, null);
        ends.State.ClutchTorque = 0f;
        float from = ends.Time;
        ends.Run(3f);
        float[] quiet = ends.Play();
        int last = Array.FindLastIndex(quiet, v => v != 0f);
        Check("it dies away in bounded time, to exactly nothing", last / (float)SoundRate - from < 1.5f, $"{last / (float)SoundRate - from:0.00} s after the last of it");

        var random = new Random(23);
        float R(float most) => random.Next(10) == 0 ? new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -1e30f }[random.Next(5)] : (float)(random.NextDouble() * 1.6 - 0.3) * most;
        var ear = new TruckEar(VehicleTests.Heavy.Powertrain, 100000f) { Haul = true };
        var voice = new TruckVoice(Hauled.Only(), SoundRate);
        var springs = new SuspensionConfig();
        bool number = true;
        for (int k = 0; k < 5000; k++)
        {
            if (random.Next(400) == 0) ear.Haul = !ear.Haul;
            ear.Begin(new TruckState { EngineRpm = 900f, ClutchTorque = R(900f), DiffLock = random.Next(2) == 0 }, 6, 0.01f);
            for (int i = 0; i < 6; i++) ear.Add(new WheelState { Grounded = random.Next(4) > 0, Ground = On.Mud, Load = R(40000f), Compression = R(1.2f) }, springs);
            if (random.Next(3) > 0) { ear.Winch(R(40f), R(130000f), R(1f)); ear.Cable(R(40f), R(130000f), R(1f)); }
            var logs = new CargoState(Timber);
            logs.Step(R(1f), R(1f), R(2f), 0.01f);
            if (random.Next(5) > 0) ear.Logs(logs, null);
            TruckSound heard = ear.End();
            for (int i = 0; i < 60; i++) { float v = voice.Next(heard); number &= v >= -1f && v <= 1f; }
        }
        var calm = new TruckEar(VehicleTests.Heavy.Powertrain, 1f) { Haul = true };
        calm.Begin(new TruckState { EngineRpm = 700f }, 6, 0.01f);
        TruckSound still = calm.End();
        float rest = 0f;
        for (int i = 0; i < 3 * SoundRate; i++) { float v = voice.Next(still); if (i > 2 * SoundRate) rest = MathF.Max(rest, MathF.Abs(v)); }
        Check("senseless values do no harm, and it is calm afterwards", number && rest == 0f, $"50 s of nonsense, the trial switched on and off meanwhile; afterwards {rest}");

        var keep = new TruckEar(VehicleTests.Heavy.Powertrain, 100000f) { Haul = true };
        var plays = new TruckVoice(new VoiceConfig(), SoundRate);
        var load = new CargoState(Timber);
        float sum = 0f;
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 400; i++)
        {
            keep.Begin(new TruckState { EngineRpm = 1500f, ClutchTorque = i / 40 % 2 * 800f, DiffLock = i / 30 % 2 == 0 }, 6, 0.01f);
            for (int k = 0; k < 6; k++) keep.Add(new WheelState { Grounded = true, Ground = On.Mud, Load = 20000f, Compression = 0.4f + 0.2f * MathF.Sin(i * 0.05f) }, springs);
            keep.Winch(20f, 50000f, -1f);
            keep.Cable(20f + i * 0.01f, i / 50 % 2 * 50000f, -1f);
            load.Step(0f, i / 30 % 2 == 0 ? 0.4f : -0.4f, 1f, 0.01f);
            keep.Logs(load, null);
            TruckSound heard = keep.End();
            for (int k = 0; k < SoundStep; k++) sum += plays.Next(heard);
        }
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Check("hearing and playing it makes no garbage", bytes == 0 && !float.IsNaN(sum), $"{bytes} bytes in 4 s with everything on");

        // Both threads: what the ear takes of a step, and what the voice takes of a sample.
        TruckSound idle = new TruckSound { EngineRpm = 700f, GearboxRpm = 700f };
        Func<int, float> Voice(Func<int, TruckSound> at, VoiceConfig config) { var v = new TruckVoice(config, SoundRate); return i => { float k = 0f; for (int n = 0; n < SoundStep; n++) k += v.Next(at(i)); return k; }; }
        TruckSound Busy(int i) => all.Heard[i % 1000];
        double[] t = SoundCost.Shares(out double engine, Voice(i => idle, VoiceConfig.EngineOnly()), Voice(i => idle, Hauled.Only()), Voice(Busy, Hauled.Only()), Voice(i => idle, new VoiceConfig()));
        double Ear(bool haul)
        {
            var e = new TruckEar(VehicleTests.Heavy.Powertrain, 100000f) { Haul = haul };
            var took = new double[41];
            for (int r = 0; r < took.Length; r++)
            {
                long a = System.Diagnostics.Stopwatch.GetTimestamp();
                for (int i = 0; i < 1000; i++)
                {
                    e.Begin(new TruckState { EngineRpm = 1500f, ClutchTorque = 500f }, 6, 0.01f);
                    for (int k = 0; k < 6; k++) e.Add(new WheelState { Grounded = true, Ground = On.Mud, Load = 20000f, Compression = 0.4f + 0.0001f * i }, springs);
                    e.Winch(20f, 50000f, 1f);
                    e.Cable(20f, 50000f, 1f);
                    e.Logs(load, null);
                    e.End();
                }
                took[r] = (System.Diagnostics.Stopwatch.GetTimestamp() - a) * 1e6 / System.Diagnostics.Stopwatch.Frequency / 1000;
            }
            Array.Sort(took);
            return took[took.Length / 2];
        }
        double with = Ear(true), bare = Ear(false), voiceAll = (t[2] - t[1]) * engine;
        Check("the new voice costs less than half an engine, and the ear a small part of the main thread", t[2] - t[1] < 0.5 && with < 50, $"on this computer: voice {voiceAll:0} ns a sample with everything at once, {(t[2] - t[1]) * 100:0} % of the engine's {engine:0}; the ear {with:0.00} us a step instead of {bare:0.00}, of 500 us. A phone is not measured");
    }
}
