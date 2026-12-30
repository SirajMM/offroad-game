using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>What is heard of an engine that is dragged down, dies and is started again. The simulation drives; figures only, whether it sounds good is for ears.</summary>
internal static partial class Program
{
    private const int SoundRate = 48000, SoundStep = SoundRate / 100;

    /// <summary>The loaded truck and its ear. What it hears is kept, step by step.</summary>
    private class Listened
    {
        public readonly Balance Truck;
        public readonly List<TruckSound> Heard = new List<TruckSound>();
        public readonly List<TruckState> States = new List<TruckState>();
        private readonly TruckEar _ear;
        private static readonly SuspensionConfig Springs = new SuspensionConfig();

        public Listened(Balance truck, bool heardStalling)
        {
            Truck = truck;
            _ear = new TruckEar(truck.Spec.Powertrain, truck.Spec.Winch.Motor.MaxPull) { CanStall = heardStalling };
        }

        public float Time => Heard.Count * Balance.Dt;

        public Listened Run(float seconds, Func<Balance, bool> until = null)
        {
            for (int i = 0; i < (int)MathF.Round(seconds / Balance.Dt) && !(until != null && until(Truck)); i++)
            {
                Truck.Run(Balance.Dt);
                Powertrain p = Truck.Powertrain;
                var state = new TruckState
                {
                    Speed = Truck.V, EngineRpm = p.Rpm, EngineLoad = p.EngineLoad, Throttle = p.Throttle, Brake = p.Brake, ClutchSlip = p.ClutchSlip, ClutchTorque = p.ClutchLoad,
                    Stalled = p.Stalled, Starting = p.Starting, Mode = p.Mode, Gear = p.Gear + 1, Reversing = p.Reversing, Shifting = p.Shifting,
                };
                States.Add(state);
                _ear.Begin(state, 6, Balance.Dt);
                foreach (Wheel w in Truck.Wheels) _ear.Add(WheelState.Of(w, Truck.Spec.Tyre, 0.4f, 0f, false), Springs);
                Heard.Add(_ear.End());
            }
            return this;
        }

        public float[] Play(VoiceConfig config, float inside = 0f)
        {
            var voice = new TruckVoice(config, SoundRate) { Inside = inside };
            var sound = new float[Heard.Count * SoundStep];
            var now = new TruckSound();
            for (int i = 0; i < Heard.Count; i++)
            {
                now.Driving = Heard[i].Driving;
                now.Braked = Heard[i].Braked;
                for (int k = 0; k < SoundStep; k++) { now.Follow(Heard[i], 0.0017f); sound[i * SoundStep + k] = voice.Next(now); }
            }
            return sound;
        }
    }

    private static double Level(float[] s, float from, float to)
    {
        double sum = 0;
        int a = (int)(from * SoundRate), b = Math.Min(s.Length, (int)(to * SoundRate));
        for (int i = a; i < b; i++) sum += s[i] * s[i];
        return 10 * Math.Log10(sum / Math.Max(1, b - a) + 1e-14);
    }

    private static float Largest(float[] s, float from, float to) { float most = 0f; for (int i = (int)(from * SoundRate); i < Math.Min(s.Length, (int)(to * SoundRate)); i++) most = MathF.Max(most, MathF.Abs(s[i])); return most; }

    private static float Jump(float[] s, float from, float to) { float most = 0f; for (int i = (int)(from * SoundRate) + 1; i < Math.Min(s.Length, (int)(to * SoundRate)); i++) most = MathF.Max(most, MathF.Abs(s[i] - s[i - 1])); return most; }

    /// <summary>Strongest tone between two pitches, Hz, looked for in steps.</summary>
    private static double Tone(float[] s, float from, float to, double low, double high, double by)
    {
        int a = (int)(from * SoundRate), count = (int)(to * SoundRate) - a;
        double best = -1, at = 0;
        for (double hertz = low; hertz <= high; hertz += by)
        {
            double c = 2 * Math.Cos(2 * Math.PI * hertz / SoundRate), y1 = 0, y2 = 0;
            for (int i = 0; i < count; i++) { double y = s[a + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / count)) + c * y1 - y2; y2 = y1; y1 = y; }
            double power = y1 * y1 + y2 * y2 - c * y1 * y2;
            if (power > best) (best, at) = (power, hertz);
        }
        return at;
    }

    /// <summary>How loud it is below 150 Hz, dB.</summary>
    private static double Low(float[] s)
    {
        var low = new float[s.Length];
        float a = 0f, b = 0f, k = 1f - MathF.Exp(-2f * MathF.PI * 150f / SoundRate);
        for (int i = 0; i < s.Length; i++) { a += (s[i] - a) * k; b += (a - b) * k; low[i] = b; }
        return Level(low, 1f, 99f);
    }

    private static void StallSounds(Action<string, bool, string> check)
    {
        PowertrainConfig c = VehicleTests.Heavy.Powertrain;
        var hill = new Listened(Up(0.20f, 4, true, 0f), true).Run(90f, t => t.Powertrain.Stalled);
        float dies = hill.Time;
        hill.Run(7f);
        hill.Truck.Input.Drive = 0f;
        hill.Run(1f);
        hill.Truck.Input = new DriverInput { Drive = 1f, AllWheelDrive = true, Hold = 1 };
        float pressed = hill.Time;
        hill.Run(5f, t => !t.Powertrain.Stalled);
        float runs = hill.Time;
        hill.Run(8f);
        int stands = hill.States.FindIndex(t => t.Stalled && t.EngineRpm < 1f);
        float rests = stands * Balance.Dt;
        float[] all = hill.Play(new VoiceConfig()), engine = hill.Play(VoiceConfig.EngineOnly());

        // Held where it is dragged, to be measured: 500 turns, and the same without the trial.
        TruckSound At(float rpm, float load, bool can)
        {
            var ear = new TruckEar(c, 1f) { CanStall = can };
            ear.Begin(new TruckState { EngineRpm = rpm, EngineLoad = load, ClutchTorque = load * 700f, Gear = 4, Mode = GearMode.Auto }, 1, 0.01f);
            return ear.End();
        }
        float[] Hold(TruckSound s, float seconds) { var v = new TruckVoice(new VoiceConfig { Hunting = 0f, Air = 0f, Gears = 0f, Ground = 0f, Winch = 0f, Blows = 0f }, SoundRate); var p = new float[(int)(seconds * SoundRate)]; for (int i = 0; i < p.Length; i++) p[i] = v.Next(s); return p; }
        // How differently strong one ignition is from the next.
        double Uneven(TruckSound s)
        {
            float[] p = Hold(s, 7f);
            float apart = 20f / s.EngineRpm;
            var each = new List<double>();
            for (float t = 1f; t < 6.9f; t += apart) each.Add(Math.Pow(10, Level(p, t, t + apart) / 20));
            double mean = each.Average();
            return Math.Sqrt(each.Average(v => (v - mean) * (v - mean))) / mean;
        }
        TruckSound dragged = At(500f, 1f, true), old = At(500f, 1f, false);
        float[] shakes = Hold(dragged, 4f), before = Hold(old, 4f);
        double note = Tone(shakes, 1f, 4f, 18, 34, 0.25);
        check("dragged down it still has the note of its speed", dragged.Labour > 0.7f && Math.Abs(note - 25) < 0.5, $"{note:0.0} Hz at 500 turns, should be 25.0; dragged {dragged.Labour:0.00}");
        double low = Low(shakes), lowBefore = Low(before);
        check("dragged down frame and cab shake with every ignition, and no two are alike", low > lowBefore + 4 && Uneven(dragged) > 1.5 * Uneven(old), $"below 150 Hz {low:0.0} dB, {lowBefore:0.0} without; ignitions differ by {Uneven(dragged) * 100:0} %, {Uneven(old) * 100:0} without; {Level(shakes, 1f, 4f) - Level(before, 1f, 4f):0.0} dB louder on the whole");

        double pulls = Level(engine, dies - 3f, dies - 2f), last = Level(engine, dies - 0.4f, dies), down = Level(engine, dies + 0.1f, rests);
        check("what dies gets quieter, and then nothing is heard of it", down < last - 3 && Largest(engine, rests + 1.5f, pressed) == 0f && Largest(all, rests + 2.5f, pressed) < 1e-6f, $"{pulls:0.0} dB pulling, {last:0.0} in its last 0.4 s, {down:0.0} running down for {rests - dies:0.0} s, then exactly 0; brakes and all {Largest(all, rests + 2.5f, pressed):0.0000000}");
        check("it is heard coming to rest, once, and the starter going in and out", hill.Heard[^1].Driving.Halt.Count == 1 && hill.Heard[^1].Driving.Starter.Count == 2, $"{hill.Heard[^1].Driving.Halt.Count} and {hill.Heard[^1].Driving.Starter.Count}");

        float turning = hill.States[(int)((pressed + runs) * 50f)].EngineRpm;
        double whine = Tone(engine, pressed + 0.2f, runs - 0.1f, 300, 900, 1), wanted = turning / 60 * StallVoiceTeeth;
        check("the starter sings with the teeth of the flywheel", Math.Abs(whine - wanted) < wanted * 0.08, $"{whine:0} Hz, {wanted:0} from {turning:0} turns; {Level(engine, pressed + 0.2f, runs):0.0} dB against {Level(engine, runs + 1.5f, runs + 2.5f):0.0} once it runs");

        TruckSound cold = new TruckSound { EngineRpm = 700f, EngineLoad = 0.3f, Catch = 1f }, warm = cold;
        warm.Catch = 0f;
        check("the first ignitions are uneven, later ones are not", Uneven(cold) > 2.5 * Uneven(warm) && hill.Heard[^1].Catch == 0f && hill.Heard[^1].Dead == 0f, $"they differ by {Uneven(cold) * 100:0} %, later {Uneven(warm) * 100:0} %");
        float rise = 0f;
        for (int i = (int)(runs * 100f); i < hill.Heard.Count; i++) if (i > 0) rise = MathF.Max(rise, hill.Heard[i].EngineRpm - hill.Heard[i - 1].EngineRpm);
        check("it does not jump from the speed of the starter to its own", rise < 60f && MathF.Abs(hill.Heard[^1].EngineRpm - hill.States[^1].EngineRpm) < 0.1f, $"at most {rise:0} turns in a step, the simulation {hill.States[(int)(runs * 100f)].EngineRpm - turning:0} in one");

        // Without the air of the brakes, which are let go in the same moment: that is noise, and noise is made of steps.
        float[] dry = hill.Play(new VoiceConfig { Air = 0f }), cab = hill.Play(new VoiceConfig { Air = 0f }, 1f);
        float usual = Jump(dry, 0.5f, dies - 2f), most = Jump(dry, dies - 2f, runs + 3f), usualIn = Jump(cab, 0.5f, dies - 2f), mostIn = Jump(cab, dies - 2f, runs + 3f);
        check("nothing cracks: dragged down, dying, started, outside and in the cab", most < usual && mostIn < usualIn * 1.4f && Largest(all, 0f, 99f) < 0.95f, $"largest step {most:0.000}, pulling before {usual:0.000}; in the cab {mostIn:0.000} and {usualIn:0.000}; loudest {Largest(all, 0f, 99f):0.00}");

        // The trial off: whatever the state says, nothing of this is heard.
        var plain = new Listened(Up(0.20f, 4, false, 0f), false).Run(20f);
        bool none = plain.Heard.All(s => s.Dead == 0f && s.Labour == 0f && s.Starter == 0f && s.Catch == 0f && s.Driving.Halt.Count == 0 && s.Driving.Starter.Count == 0);
        check("without the trial the ear hears nothing of it", none && old.Labour == 0f, "20 s on the same hill, and at 500 turns");
        var flat = new Listened(Up(0f, 3, true, 0f), true).Run(12f);
        var same = new Listened(Up(0f, 3, true, 0f), false).Run(12f);
        check("a truck that is driven well sounds the same to the bit with the trial on", flat.Play(new VoiceConfig()).SequenceEqual(same.Play(new VoiceConfig())), "12 s in third on the flat");

        // Water in the engine: the simulation lets it idle, the ear hears it die.
        var wet = new TruckEar(c, 1f);
        var idles = new TruckState { EngineRpm = 740f, ClutchSlip = 740f, Mode = GearMode.Auto, Gear = 1 };
        wet.Begin(idles, 1, 0.01f);
        TruckSound still = wet.End();
        wet.Drowned = true;
        int steps = 0;
        while (!wet.Silent && steps < 1000) { wet.Begin(idles, 1, 0.01f); wet.End(); steps++; }
        check("an engine full of water runs down by its own drag", still.Dead == 0f && steps > 20 && steps < 500, $"silent after {steps * 0.01f:0.0} s");

        // Wind and forest go on, and the ear opens for them.
        float[] Air(float quiet, float trees)
        {
            var voice = new AirVoice(SoundRate);
            var heard = new float[SoundRate * 20];
            for (int i = 0; i < heard.Length; i++) voice.Next(new AirSound { Wind = 2.2f, Trees = trees, Quiet = quiet }, true, out heard[i], out _);
            return heard;
        }
        double open = Level(Air(1f, 0f), 5f, 20f), wood = Level(Air(1f, 1f), 5f, 20f), covered = Level(Air(0f, 1f), 5f, 20f), idle = Level(Hold(At(740f, 0.1f, false), 4f), 1f, 4f);
        check("wind and forest are heard while it stands", wood > -60 && open > -60 && wood - covered > 6, $"calm valley {open:0.0} dB, forest {wood:0.0}, with the engine on {covered:0.0}; the idling engine {idle:0.0}");

        var awake = new TruckVoice(new VoiceConfig(), SoundRate);
        var ear = new TruckEar(c, 1f) { CanStall = true };
        float keep = 0f;
        long made = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 400; i++)
        {
            ear.Begin(new TruckState { EngineRpm = i < 100 ? 500f : i < 200 ? 0f : i < 300 ? 210f : 700f, ClutchTorque = i < 100 ? 600f : 0f, Stalled = i >= 100 && i < 300, Starting = i >= 200 && i < 300, Gear = 1 }, 1, 0.01f);
            TruckSound s = ear.End();
            for (int k = 0; k < SoundStep; k++) keep += awake.Next(s);
        }
        check("none of it makes garbage", GC.GetAllocatedBytesForCurrentThread() == made && !float.IsNaN(keep), "4 s through all of it");
    }

    private const int StallVoiceTeeth = StallVoice.RingTeeth;
}
