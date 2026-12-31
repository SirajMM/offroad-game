using System;
using System.Linq;
using Offroad.Core;

/// <summary>What is heard of the trailer: its ring in the hook, boards, tyres. Springs and weights are those of the simulation; figures only, whether it sounds good is for ears.</summary>
internal static class TrailerSoundTests
{
    private const int Rate = 48000, PerStep = Rate / 100;
    private const float Dt = 0.01f;
    private static readonly TrailerSpec Spec = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);

    /// <summary>The trailer goes over waves in the road, up and down on its real springs, and is pulled as told.</summary>
    private class Towed
    {
        public readonly TrailerEar Ear = new TrailerEar();
        public readonly float Weight, Laden;
        public float Speed, Bumps, Along = 2500f;
        public Surface Ground = On.Gravel;
        public bool Coupled = true;
        private readonly float[] _pushed = new float[4];
        private float _height, _rise, _x;

        public Towed(float load)
        {
            Weight = (Spec.KerbMass + load) * Mathx.Gravity;
            Laden = load / Spec.MostLoad;
            _height = Spec.Suspension.Travel - Weight / 4f / SuspensionModel.SpringRate(Spec.Suspension, Spec.DesignMass / 4f);
            for (int i = 0; i < 4; i++) _pushed[i] = Spec.Suspension.Travel - _height;
        }

        public TrailerSound Step()
        {
            Ear.Begin(Coupled, Coupled ? Along : 0f, 0f, Weight, Laden, 4, Dt);
            float lift = -Weight;
            _x += Speed * Dt;
            for (int i = 0; i < 4; i++)
            {
                float at = _x - (i / 2) * 1.3f, before = _pushed[i];
                float road = Bumps * (MathF.Sin(at * 2.1f + i % 2) + 0.6f * MathF.Sin(at * 5.3f + i % 2 * 2f));
                _pushed[i] = Mathx.Clamp(Spec.Suspension.Travel - _height + road, 0f, Spec.Suspension.Travel * 1.2f);
                float load = _pushed[i] > 0f ? SuspensionModel.Force(Spec.Suspension, Spec.DesignMass / 4f, _pushed[i], (_pushed[i] - before) / Dt) : 0f;
                lift += load;
                Ear.Add(new WheelState { Grounded = _pushed[i] > 0f, Ground = Ground, Load = load, TreadSpeed = Speed, GroundSpeed = Speed, TurnSpeed = Speed / Spec.Tyre.Radius, Compression = _pushed[i] / Spec.Suspension.Travel }, Spec.Suspension);
            }
            _rise += lift / Weight * Mathx.Gravity * Dt;
            _height += _rise * Dt;
            return Ear.End();
        }

        public float[] Play(float seconds, Action<Towed, int> each = null, float inside = 0f)
        {
            var voice = new TrailerVoice(Rate) { Inside = inside };
            var sound = new float[(int)(seconds * 100f) * PerStep];
            for (int i = 0; i < sound.Length / PerStep; i++)
            {
                each?.Invoke(this, i);
                TrailerSound s = Step();
                for (int k = 0; k < PerStep; k++) sound[i * PerStep + k] = voice.Next(s);
            }
            return sound;
        }
    }

    private static double Loud(float[] s, float from = 1f, float to = 99f)
    {
        double sum = 0;
        int a = (int)(from * Rate), b = Math.Min(s.Length, (int)(to * Rate));
        for (int i = a; i < b; i++) sum += s[i] * s[i];
        return 10 * Math.Log10(sum / Math.Max(1, b - a) + 1e-14);
    }

    private static int Knocks(Func<int, float> along, int steps = 600, float load = 0f)
    {
        var t = new Towed(load) { Speed = 5f };
        int count = 0;
        for (int i = 0; i < steps; i++) { t.Along = along(i); count = t.Step().Hitch.Count; }
        return count;
    }

    public static void Run(Action<string, bool, string> check)
    {
        int pulled = Knocks(i => 2500f), brakes = Knocks(i => i < 300 ? 2500f : -9000f), noise = Knocks(i => 200f * MathF.Sin(i * 1.7f)), grows = Knocks(i => 500f + 30f * i), shakes = Knocks(i => i % 4 < 2 ? 6000f : -6000f);
        check("the ring knocks when the force in the coupling changes its side, once", pulled == 0 && brakes == 1 && noise == 0 && grows == 0 && shakes <= 40, $"pulled {pulled}, then braked {brakes}, 200 N of trembling {noise}, pulled harder and harder {grows}, 25 changes a second for 6 s {shakes}");
        float Strength(float to) { var t = new Towed(0f) { Speed = 5f }; TrailerSound s = default; for (int i = 0; i < 300; i++) { t.Along = i < 200 ? 2500f : 2500f + (to - 2500f) * MathF.Min(1f, (i - 200) / 5f); s = t.Step(); } return s.Hitch.Strength; }
        check("the harder it turns the louder", Strength(-9000f) > 1.5f * Strength(-1000f), $"{Strength(-1000f):0.00} at 1 kN, {Strength(-9000f):0.00} at 9 kN");
        var hung = new Towed(0f) { Coupled = false };
        int alone = 0, hooked = 0, off = 0;
        for (int i = 0; i < 300; i++) { hung.Coupled = i >= 100 && i < 200; int n = hung.Step().Hitch.Count; if (i < 100) alone = n; else if (i < 200) hooked = n; else off = n; }
        check("hanging it in and taking it out is heard", alone == 0 && hooked == 1 && off == 2, $"{alone}, {hooked}, {off}");

        var still = new Towed(0f);
        check("a trailer that stands is silent", still.Play(3f).All(v => v == 0f), "exactly 0, on the hook");

        float[] Over(float load, float bumps, float speed, Surface ground, float inside = 0f) => new Towed(load) { Speed = speed, Bumps = bumps, Ground = ground }.Play(8f, null, inside);
        float Rattle(float load, float bumps, float speed) { var t = new Towed(load) { Speed = speed, Bumps = bumps }; float sum = 0f; for (int i = 0; i < 800; i++) { float r = t.Step().Rattle; if (i >= 200) sum += r / 600f; } return sum; }
        float empty = Rattle(0f, 0.02f, 7f), laden = Rattle(Spec.MostLoad, 0.02f, 7f), smooth = Rattle(0f, 0f, 7f), slow = Rattle(0f, 0.02f, 1f);
        check("empty boards rattle over bumps; with a load, on a smooth road or slowly they do not", empty > 0.15f && laden < 0.15f * empty && smooth == 0f && slow < 0.2f * empty, $"empty {empty:0.000}, loaded {laden:0.000}, smooth {smooth:0.000}, at 1 m/s {slow:0.000}");
        double e = Loud(Over(0f, 0.02f, 7f, On.Earth)), l = Loud(Over(Spec.MostLoad, 0.02f, 7f, On.Earth));
        double[] eo = DrivingSoundTests.Octaves(Over(0f, 0.02f, 7f, On.Earth)), lo = DrivingSoundTests.Octaves(Over(Spec.MostLoad, 0.02f, 7f, On.Earth));
        check("the loaded trailer is quieter over bumps, where the boards are heard", eo[4] - lo[4] > 4 && eo[5] - lo[5] > 4, $"500 Hz {eo[4] - lo[4]:0.0} dB, 1 kHz {eo[5] - lo[5]:0.0} dB less; on the whole {e - l:0.0}");

        var grounds = new[] { ("gravel", On.Gravel), ("earth", On.Earth), ("mud", On.Mud), ("sand", On.Sand), ("snow", On.Snow), ("rock", On.Rock) };
        double[][] bands = grounds.Select(g => { double[] o = DrivingSoundTests.Octaves(Over(0f, 0f, 6f, g.Item2)); double all = 10 * Math.Log10(o.Sum(v => Math.Pow(10, v / 10))); return o.Select(v => Math.Max(-40, v - all)).ToArray(); }).ToArray();
        double least = 99;
        for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) least = Math.Min(least, Math.Sqrt(bands[a].Zip(bands[b], (x, y) => (x - y) * (x - y)).Average()));
        check("its tyres tell the grounds apart", least > 3, $"the closest two {least:0.0} dB between their octaves with the loudness taken out");

        // Against the truck that pulls it: it is behind, and must not cover the engine.
        TruckSound pull = new TruckSound { EngineRpm = 1600f, GearboxRpm = 1600f, EngineLoad = 0.6f, Carried = 0.6f };
        var engine = new TruckVoice(VoiceConfig.EngineOnly(), Rate);
        var alike = new float[Rate * 4];
        for (int i = 0; i < alike.Length; i++) alike[i] = engine.Next(pull);
        double ahead = Loud(alike) - Loud(Over(0f, 0.02f, 7f, On.Gravel)), rough = Loud(alike) - Loud(Over(0f, 0.04f, 7f, On.Gravel));
        check("the engine stays in front of the trailer", ahead > 5 && rough > 3, $"{ahead:0.0} dB on bumps of 2 cm, {rough:0.0} on 4 cm");
        float[] outside = Over(0f, 0.02f, 7f, On.Gravel), seat = Over(0f, 0.02f, 7f, On.Gravel, 1f);
        double[] oo = DrivingSoundTests.Octaves(outside), so = DrivingSoundTests.Octaves(seat);
        check("from the seat it is dull", Loud(outside) - Loud(seat) > 4 && oo[7] - so[7] > 15, $"{Loud(outside) - Loud(seat):0.0} dB quieter, {oo[7] - so[7]:0.0} dB at 4 kHz");

        // Everything at once, nonsense included.
        var random = new Random(3);
        float R(float most) => random.Next(12) == 0 ? new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -1e30f }[random.Next(5)] : (float)(random.NextDouble() * 1.4 - 0.2) * most;
        var ear = new TrailerEar();
        var voice = new TrailerVoice(Rate);
        bool sane = true;
        float keep = 0f;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 3000; i++)
        {
            if (i == 2900) before = GC.GetAllocatedBytesForCurrentThread() - before;
            bool calm = i >= 2600;
            ear.Begin(calm || random.Next(9) > 0, calm ? 0f : R(40000f) - 20000f, calm ? 0f : R(9000f), calm ? 45000f : R(90000f), calm ? 0f : R(1f), 4, Dt);
            for (int w = 0; w < 4; w++) ear.Add(calm ? new WheelState { Grounded = true, Load = 11250f, Compression = 0.4f } : new WheelState { Grounded = random.Next(5) > 0, Ground = On.Gravel, Load = R(60000f), TreadSpeed = R(20f), GroundSpeed = R(20f), SlipSpeed = R(9f), Sink = R(0.4f), Compression = R(1.2f) }, Spec.Suspension);
            TrailerSound s = ear.End();
            for (int k = 0; k < PerStep; k++) { float v = voice.Next(s); sane &= v >= -1f && v <= 1f; if (i >= 2900) keep = MathF.Max(keep, MathF.Abs(v)); }
        }
        check("nonsense does no harm, and it comes to rest", sane && keep == 0f, $"30 s of it, then at most {keep:0.000000}");
        var makes = new Towed(0f) { Speed = 7f, Bumps = 0.04f };
        voice = new TrailerVoice(Rate);
        TrailerSound first = makes.Step();
        voice.Next(first);
        long made = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 300; i++) { makes.Along = i % 60 < 30 ? 4000f : -4000f; TrailerSound s = makes.Step(); for (int k = 0; k < PerStep; k++) keep += voice.Next(s); }
        check("the trailer makes no garbage", GC.GetAllocatedBytesForCurrentThread() == made && !float.IsNaN(keep), "3 s of bumps and knocks");
        float Jump(float[] s) { float most = 0f; for (int i = 1; i < s.Length; i++) most = MathF.Max(most, MathF.Abs(s[i] - s[i - 1])); return most; }
        float[] struck = new Towed(0f) { Bumps = 0f }.Play(4f, (t, i) => t.Along = i % 50 < 25 ? 15000f : -15000f), quiet = Over(0f, 0f, 7f, On.Gravel);
        check("the hardest knock is no crack", Jump(struck) < 0.12f && struck.Max() > 0.05f, $"largest step {Jump(struck):0.000} with {struck.Max():0.00} at most; gravel alone {Jump(quiet):0.000}");
    }
}
