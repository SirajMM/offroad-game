using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Offroad.Core;

/// <summary>What is heard of the drive besides the engine: gears, ground, winch, blows. Figures only; whether it sounds good is for ears.</summary>
internal static class DrivingSoundTests
{
    private const int Rate = 48000, PerStep = Rate / 100;
    private const float Dt = 0.01f;
    private static readonly PowertrainConfig Gears = VehicleTests.Heavy.Powertrain;
    private static readonly WinchConfig WinchMotor = VehicleTests.Heavy.Winch.Motor;
    private static readonly SuspensionConfig Springs = new SuspensionConfig();
    private static readonly float MostTorque = Gears.TorqueCurve.Max();

    /// <summary>One moment of a drive, the same for all six wheels.</summary>
    private class Moment
    {
        public TruckState Truck = new TruckState { EngineRpm = 700f, ClutchSlip = 700f, Mode = GearMode.Auto, Gear = 1 };
        public WheelState Wheel = new WheelState { Grounded = true, Load = 20000f, Ground = On.Gravel, Compression = 0.4f };
        public float Length = -1f, Pull, Reel, Strain;

        /// <summary>Rolls at m/s in a gear, with this share of the engine's torque on the teeth.</summary>
        public static Moment Rolling(Surface ground, float speed, int gear = 3, float torque = 0.3f)
        {
            var m = new Moment();
            m.Wheel.Ground = ground;
            m.Wheel.TreadSpeed = m.Wheel.GroundSpeed = m.Truck.Speed = speed;
            m.Wheel.TurnSpeed = speed / VehicleTests.Heavy.Tyre.Radius;
            m.Truck.Gear = gear;
            m.Truck.EngineRpm = m.Wheel.TurnSpeed * Gears.Gears[gear - 1] * Gears.FinalDrive * Mathx.RadPerSecToRpm;
            m.Truck.ClutchSlip = 0f;
            m.Truck.ClutchTorque = torque * MostTorque;
            m.Truck.EngineLoad = MathF.Max(0f, torque);
            return m;
        }

        public static Moment Spinning(Surface ground, float slip, float sink = 0f)
        {
            Moment m = Rolling(ground, 0.5f);
            m.Wheel.TreadSpeed = 0.5f + slip;
            m.Wheel.SlipSpeed = slip;
            m.Wheel.Sink = sink;
            return m;
        }
    }

    private static TruckSound Listen(TruckEar ear, Moment m)
    {
        ear.Begin(m.Truck, 6, Dt);
        for (int i = 0; i < 6; i++) ear.Add(m.Wheel, Springs);
        if (m.Length >= 0f) ear.Winch(m.Length, m.Pull, m.Reel);
        ear.Cargo(m.Strain);
        return ear.End();
    }

    private static VoiceConfig Only(float gears = 0f, float ground = 0f, float winch = 0f, float blows = 0f)
        => new VoiceConfig { Exhaust = 0f, Knock = 0f, Intake = 0f, Turbo = 0f, Air = 0f, Gears = gears, Ground = ground, Winch = winch, Blows = blows };

    private static VoiceConfig Drive => Only(1f, 1f, 1f, 1f);

    /// <summary>Plays a drive that <paramref name="at"/> tells step by step, as the game does it.</summary>
    private static float[] Play(VoiceConfig config, float seconds, Func<int, Moment> at)
    {
        var ear = new TruckEar(Gears, WinchMotor.MaxPull);
        var voice = new TruckVoice(config, Rate);
        var sound = new float[(int)(seconds * 100f) * PerStep];
        var now = new TruckSound();
        for (int i = 0; i < sound.Length / PerStep; i++)
        {
            TruckSound goal = Listen(ear, at(i));
            now.Driving = goal.Driving;
            now.Braked = goal.Braked;
            for (int k = 0; k < PerStep; k++) { now.Follow(goal, 0.0017f); sound[i * PerStep + k] = voice.Next(now); }
        }
        return sound;
    }

    private static float[] Hold(VoiceConfig config, Moment m, float seconds = 2f) => Play(config, seconds, i => m);

    public static void Run(Action<string, bool, string> check)
    {
        Teeth(check);
        GroundKinds(check);
        Blows(check);
        Winch(check);
        Safe(check);
        Beside(check);
        Cost(check);
    }

    private static void Teeth(Action<string, bool, string> check)
    {
        var teeth = new GearTeeth(Gears);
        float off = 0f;
        string pairs = "";
        for (int gear = 1; gear < Gears.Gears.Length; gear++)
        {
            int lower = teeth.Pair(gear);
            float ratio = (float)GearTeeth.InputWheel / GearTeeth.InputPinion * (GearTeeth.PairSum - lower) / lower;
            off = MathF.Max(off, MathF.Abs(ratio / Gears.Gears[gear - 1] - 1f));
            pairs += $"{lower}:{GearTeeth.PairSum - lower} ";
        }
        check("whole teeth give the ratios of the truck", off < 0.04f && teeth.Pair(5) == 0 && teeth.Crown == 39, $"{pairs}and straight through, axle 6:{teeth.Crown}; at most {off * 100f:0.0} % beside");

        // From the ratios, not from the class that is tested.
        double worst = 0;
        string heard = "";
        for (int gear = 1; gear <= 4; gear++)
        {
            Moment m = Moment.Rolling(On.Gravel, 14f / Gears.Gears[gear - 1], gear, 0.8f);
            float[] s = Hold(Only(gears: 1f), m, 3f);
            double turns = m.Truck.EngineRpm / 60.0, wheel = turns / (Gears.Gears[gear - 1] * Gears.FinalDrive);
            foreach (double want in new[] { turns * 23, turns * 23 / 41 * teeth.Pair(gear), wheel * 39 })
            {
                if (want < 60) continue; // felt more than heard
                double at = Peak(s, want);
                worst = Math.Max(worst, Math.Abs(at - want));
                heard += $"{at:0} ";
            }
        }
        check("the gears sing at the pitch at which their teeth meet", worst < 1.0, $"{heard}Hz, at most {worst:0.0} beside");

        var standing = new Moment();
        standing.Truck.ClutchTorque = 0.5f * MostTorque; // the clutch slips, the wheels stand
        check("no whine while the truck stands", Hold(Only(gears: 1f), standing).All(v => v == 0f), "exactly silent, with the clutch pulling");
        double low = Loud(Hold(Only(gears: 1f), Moment.Rolling(On.Gravel, 5f, 3, 0.1f))), high = Loud(Hold(Only(gears: 1f), Moment.Rolling(On.Gravel, 5f, 3, 0.9f)));
        check("the whine is louder the more the teeth carry", high - low > 6, $"{high - low:0.0} dB from a tenth to nine tenths of the torque");
        float[] direct = Hold(Only(gears: 1f), Moment.Rolling(On.Gravel, 16f, 5, 0.8f), 3f), fourth = Hold(Only(gears: 1f), Moment.Rolling(On.Gravel, 16f / 1.5f, 4, 0.8f), 3f);
        double input = 23 * Moment.Rolling(On.Gravel, 16f, 5).Truck.EngineRpm / 60.0;
        check("the highest gear goes straight through and is quiet", At(fourth, input) - At(direct, input) > 12, $"first pair {At(fourth, input) - At(direct, input):0.0} dB weaker than in fourth");
        Moment neutral = Moment.Rolling(On.Gravel, 5f);
        neutral.Truck.Mode = GearMode.Neutral;
        TruckSound free = Listen(new TruckEar(Gears, 1f), neutral);
        check("in neutral only what the wheels turn still turns", free.Driving.InputTeeth == 0f && free.Driving.PairTeeth == 0f && MathF.Abs(free.Driving.AxleTeeth - 5f / 0.55f / (2f * MathF.PI) * 39f) < 0.1f, $"axle {free.Driving.AxleTeeth:0.0} teeth a second");
    }

    private static void GroundKinds(Action<string, bool, string> check)
    {
        string kinds = string.Join(", ", On.List.All.Select(g => $"{g.Id} {GroundLevels.Kind(g.Surface)}"));
        check("every ground of the game has its kind of sound", kinds == "asphalt Hard, wet-asphalt Hard, gravel Gravel, earth Earth, wet-earth Earth, grass Earth, rock Hard, sand Sand, mud Mud, deep-mud Mud, snow Snow, ice Hard", kinds);

        var grounds = new[] { ("gravel", On.Gravel), ("earth", On.Earth), ("mud", On.Mud), ("sand", On.Sand), ("snow", On.Snow), ("rock", On.Rock) };
        foreach (bool slides in new[] { false, true })
        {
            double[][] bands = grounds.Select(g => Bands(Hold(Only(ground: 1f), slides ? Moment.Spinning(g.Item2, 5f, g.Item2.SinkDepth) : Moment.Rolling(g.Item2, 6f), 4f))).ToArray();
            double least = double.MaxValue;
            string which = "";
            for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++)
            {
                double sum = 0;
                for (int i = 0; i < bands[a].Length; i++) sum += Math.Pow(bands[a][i] - bands[b][i], 2);
                sum = Math.Sqrt(sum / bands[a].Length);
                if (sum < least) { least = sum; which = $"{grounds[a].Item1} and {grounds[b].Item1}"; }
            }
            check($"the grounds sound different, {(slides ? "sliding" : "rolling")}", least > 3, $"closest {which}, {least:0.0} dB between their octaves with the loudness taken out; " +
                string.Join("; ", grounds.Select((g, i) => $"{g.Item1} {string.Join(" ", bands[i].Select(v => v.ToString("0")))}")));
        }

        double L(Moment m) => Loud(Hold(Only(ground: 1f), m, 3f));
        Moment heavy = Moment.Rolling(On.Gravel, 6f), light = Moment.Rolling(On.Gravel, 6f);
        heavy.Wheel.Load = 35000f;
        light.Wheel.Load = 10000f;
        double speed = L(Moment.Rolling(On.Gravel, 12f)) - L(Moment.Rolling(On.Gravel, 3f)), load = L(heavy) - L(light), slip = L(Moment.Spinning(On.Mud, 7f, 0.2f)) - L(Moment.Spinning(On.Mud, 1f, 0.2f)), sink = L(Moment.Spinning(On.Mud, 4f, 0.3f)) - L(Moment.Spinning(On.Mud, 4f));
        check("the ground is louder with speed, load, slip and depth", speed > 4 && load > 3 && slip > 6 && sink > 2, $"{speed:0.0}, {load:0.0}, {slip:0.0} and {sink:0.0} dB");

        // A loop is like itself again after its length and all multiples of it: the wave itself, and how loud it is from moment to moment.
        // What wavers slowly is like itself a moment later too, so the loudness is compared from one second on.
        double wave = 0, shape = 0;
        string where = "";
        foreach ((string name, Surface g) in grounds) foreach (Moment m in new[] { Moment.Rolling(g, 6f), Moment.Spinning(g, 5f, g.SinkDepth) })
        {
            float[] s = Hold(Only(ground: 1f), m, 30f);
            wave = Math.Max(wave, Again(Thin(s, 8, false), Rate / 8 / 10, Rate / 8, 12000));
            double again = Again(Thin(s, 480, true), 100, 500);
            if (again > shape) { shape = again; where = name + (m.Wheel.SlipSpeed > 0f ? " sliding" : " rolling"); }
        }
        float[] loop = Hold(Only(ground: 1f), Moment.Rolling(On.Gravel, 6f), 30f);
        for (int i = Rate * 2; i < loop.Length; i++) loop[i] = loop[i - Rate * 7 / 10]; // what a recording of 0.7 s would do
        double known = Math.Min(Again(Thin(loop, 8, false), Rate / 8 / 10, Rate / 8, 12000), Again(Thin(loop, 480, true), 100, 500));
        check("the ground never repeats itself like a loop", wave < 0.25 && shape < 0.5 && known > 0.9, $"most alike later on: the wave {wave:0.00}, its loudness {shape:0.00} ({where}); the same gravel made into a loop {known:0.00}");

        check("nothing moves: silence", Hold(Drive, new Moment()).All(v => v == 0f), "everything but the engine, exactly 0");
        Moment air = Moment.Rolling(On.Gravel, 8f);
        air.Wheel.Grounded = false;
        check("wheels in the air make no sound of ground", Hold(Only(ground: 1f), air).All(v => v == 0f), "");
    }

    private static void Blows(Action<string, bool, string> check)
    {
        int Count(Func<TruckSound, Blow> which, int steps, Func<int, Moment> at)
        {
            var ear = new TruckEar(Gears, WinchMotor.MaxPull);
            int count = 0;
            for (int i = 0; i < steps; i++) count = which(Listen(ear, at(i))).Count;
            return count;
        }
        Moment pull = Moment.Rolling(On.Gravel, 5f, 3, 0.6f), brake = Moment.Rolling(On.Gravel, 5f, 3, -0.15f);
        int once = Count(s => s.Driving.Clunk, 200, i => i < 100 ? pull : brake), never = Count(s => s.Driving.Clunk, 200, i => pull), little = Count(s => s.Driving.Clunk, 200, i => Moment.Rolling(On.Gravel, 5f, 3, i % 2 == 0 ? 0.03f : -0.03f)), rattle = Count(s => s.Driving.Clunk, 200, i => i % 2 == 0 ? pull : brake);
        check("one clunk when the load changes direction, none while it stays", once == 1 && never == 0 && little == 0 && rattle <= 8, $"{once}, {never}, around zero {little}, in 2 s of trembling {rattle}");
        Moment shifting = Moment.Rolling(On.Gravel, 5f, 4, 0f);
        shifting.Truck.Shifting = true;
        Moment Change(int i) => i < 50 ? pull : i < 85 ? shifting : Moment.Rolling(On.Gravel, 5f, 4, 0.6f);
        int goes = Count(s => s.Driving.GearOut, 150, Change), comes = Count(s => s.Driving.GearIn, 150, Change), clunks = Count(s => s.Driving.Clunk, 150, Change);
        check("a gear is heard going out and in, once each", goes == 1 && comes == 1 && clunks == 0, $"{goes}, {comes}, clunks {clunks}");

        Moment Pushed(float c, bool ground = true) { var m = new Moment(); m.Wheel.Compression = c; m.Wheel.Grounded = ground; return m; }
        Func<int, Moment> Hit(float perStep) => i => Pushed(MathF.Min(1.02f, 0.4f + perStep * i));
        int hard = Count(s => s.Driving.Stop, 200, Hit(0.045f)), rests = Count(s => s.Driving.Stop, 200, i => Pushed(0.85f)), slow = Count(s => s.Driving.Stop, 400, Hit(0.002f)), drops = Count(s => s.Driving.Droop, 200, i => i < 100 ? Pushed(0.4f) : Pushed(0f, false));
        check("a spring is heard when it hits its stop, not when it rests on it", hard == 2 && rests == 0 && slow == 0 && drops == 1, $"fast {hard} (rubber, then through), resting {rests}, slow {slow}, dropping out {drops}");
        double Into(float perStep) => Loud(Play(Only(blows: 1f), 1f, i => Pushed(MathF.Min(0.95f, 0.4f + perStep * Math.Max(0, i - 20)))), 0.2); // into the rubber, not through it
        double soft = Into(0.015f), strong = Into(0.06f);
        check("a fast spring hits louder", strong - soft > 5, $"{strong - soft:0.0} dB");
        int lies = Count(s => s.Driving.Cargo, 300, i => new Moment { Strain = 0.98f }), shifts = Count(s => s.Driving.Cargo, 300, i => new Moment { Strain = i == 150 ? 1.4f : 0.6f });
        check("cargo knocks only when the simulation says it shifts", lies == 0 && shifts == 1, $"strain 0.98: {lies}, once 1.4: {shifts}");

        // The sound thread sees every second or third step only, and nothing of what happened behind a loading page.
        var one = new TruckEar(Gears, 1f);
        var voice = new TruckVoice(Only(blows: 1f), Rate);
        float Peak(TruckSound s, int count, bool runs = true) { float most = 0f; for (int i = 0; i < count; i++) most = MathF.Max(most, MathF.Abs(voice.Next(s, runs))); return most; }
        for (int i = 0; i < 40; i++) Listen(one, pull);
        Peak(Listen(one, pull), Rate / 2);
        for (int i = 0; i < 3; i++) Listen(one, brake);
        float late = Peak(Listen(one, brake), Rate / 4);
        for (int i = 0; i < 40; i++) Listen(one, brake);
        Peak(Listen(one, brake), Rate, false);
        for (int i = 0; i < 40; i++) Listen(one, pull);
        TruckSound after = Listen(one, pull);
        Peak(after, Rate, false);
        float made = Peak(after, Rate);
        check("a blow between two looks is not lost, one behind a page is not made up for", late > 0.02f && made < 1e-5f && after.Driving.Clunk.Count == 2, $"{late:0.000}, then {made:0.000}, {after.Driving.Clunk.Count} struck");
    }

    private static void Winch(Action<string, bool, string> check)
    {
        float[] Pulls(float share, float speed, float reel = 1f) => Play(Only(winch: 1f), 3f, i => new Moment { Length = 30f - speed * i * Dt, Pull = share * WinchMotor.MaxPull, Reel = reel });
        // The speeds are those of the winch in the simulation at that pull.
        float[] light = Pulls(0.1f, WinchMotor.LineSpeed * 0.9f), heavy = Pulls(0.8f, WinchMotor.LineSpeed * 0.2f), stands = Pulls(1f, 0f);
        double a = Strongest(light, 30, 900), b = Strongest(heavy, 30, 900);
        check("the winch sinks in pitch the harder it pulls, and gets louder", a > 400 && b > 100 && b < 180 && Loud(heavy) > Loud(light) + 2, $"{a:0} Hz at a tenth of its pull, {b:0} Hz at eight tenths, {Loud(heavy) - Loud(light):0.0} dB louder; too heavy it hums at {Strongest(stands, 30, 900):0} Hz");
        check("switched off it is silent, also with a tight cable", Pulls(0.6f, 0f, 0f).Skip(Rate / 2).All(v => v == 0f), "");
        float[] steady = Pulls(0.6f, 0f, 0f), jerks = Play(Only(winch: 1f), 3f, i => new Moment { Length = 30f, Pull = (0.6f + 0.2f * MathF.Sin(i * 0.15f)) * WinchMotor.MaxPull });
        check("the cable creaks while its pull changes", Loud(jerks) > Loud(steady) + 20 && jerks.Max() < 0.2f, $"{Loud(jerks):0} dB, peaks {jerks.Max():0.00}; steady {Loud(steady):0} dB");
        var ear = new TruckEar(Gears, WinchMotor.MaxPull);
        Listen(ear, new Moment { Length = 5f, Pull = 0f, Reel = 1f });
        Listen(ear, new Moment());
        TruckSound hooked = Listen(ear, new Moment { Length = 30f, Pull = 0f, Reel = 1f });
        // The real winch against 50 kN. Its pull jumps from step to step; that must be heard neither as a rattle nor as creaking.
        var model = new WinchModel(WinchMotor);
        model.Hook(25f);
        float x = 0f, v = 0f, least = 1f, most = 0f, work = 0f, speed = 0f;
        ear = new TruckEar(Gears, WinchMotor.MaxPull);
        for (int i = 0; i < 600; i++)
        {
            model.Step(25f - x, -v, 1f, Dt);
            v = MathF.Max(0f, v + (model.Tension - 50000f) / 12400f * Dt);
            x += v * Dt;
            TruckSound s = Listen(ear, new Moment { Length = model.Length, Pull = model.Tension, Reel = 1f });
            if (i < 400) continue;
            least = MathF.Min(least, s.WinchPull);
            most = MathF.Max(most, s.WinchPull);
            work = MathF.Max(work, s.Driving.CableWork);
            speed = s.WinchSpeed;
        }
        check("an even pull of the real winch is heard as even", least > 0.45f && most < 0.55f && most - least < 0.02f && work < 0.05f && MathF.Abs(speed - v) < 0.05f, $"{least * 100f:0.0} to {most * 100f:0.0} % of the most, cable {speed:0.00} m/s, truck {v:0.00}");
        check("hooking anew is no pull of the cable", hooked.WinchSpeed == 0f && hooked.Driving.CableWork == 0f, $"{hooked.WinchSpeed}");
    }

    private static void Safe(Action<string, bool, string> check)
    {
        var random = new Random(11);
        float R(float most) => random.Next(12) == 0 ? new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -1e30f }[random.Next(5)] : (float)(random.NextDouble() * 1.4 - 0.2) * most;
        var ear = new TruckEar(Gears, WinchMotor.MaxPull);
        var voice = new TruckVoice(new VoiceConfig(), Rate);
        bool number = true;
        float worst = 0f;
        for (int k = 0; k < 6000; k++)
        {
            ear.Begin(new TruckState { EngineRpm = R(2600f), ClutchSlip = R(2000f), ClutchTorque = R(900f), EngineLoad = R(1f), Speed = R(30f), Brake = R(1f), Mode = (GearMode)random.Next(4), Gear = random.Next(-1, 9), Reversing = random.Next(5) == 0, Shifting = random.Next(4) == 0 }, 6, Dt);
            for (int i = 0; i < 6; i++) ear.Add(new WheelState { Grounded = random.Next(4) > 0, Ground = On.List.All[random.Next(12)].Surface, Load = R(60000f), TurnSpeed = R(40f), TreadSpeed = R(25f), GroundSpeed = R(25f), SideSpeed = R(5f), SlipSpeed = R(20f), Sink = R(0.5f), Compression = R(1.3f) }, Springs);
            if (random.Next(3) > 0) ear.Winch(R(40f), R(130000f), R(1f));
            ear.Cargo(R(2f));
            TruckSound s = ear.End();
            for (int i = 0; i < 120; i++) { float v = voice.Next(s); number &= v >= -1f && v <= 1f; worst = MathF.Max(worst, MathF.Abs(v)); }
        }
        // And it must come to rest again: nothing senseless may stay behind in a filter.
        var calm = new TruckEar(Gears, 1f);
        TruckSound still = Listen(calm, new Moment());
        voice = new TruckVoice(Drive, Rate);
        for (int k = 0; k < 200; k++) voice.Next(Listen(ear, Moment.Spinning(On.Gravel, R(20f))));
        float rest = 0f;
        for (int i = 0; i < Rate * 2; i++) { float v = voice.Next(still); if (i > Rate) rest = MathF.Max(rest, MathF.Abs(v)); }
        check("senseless values do no harm: a number, never too loud, and calm afterwards", number && rest < 1e-6f, $"60 s of nonsense, at most {worst:0.00}, afterwards {rest:0.000000}");

        // A crack is a step far larger than those of the sound itself.
        var parts = new[] { Moment.Rolling(On.Gravel, 12f, 4, 0.9f), Moment.Spinning(On.Mud, 8f, 0.3f), new Moment(), Moment.Spinning(On.Rock, 6f), Moment.Rolling(On.Sand, 9f), Moment.Rolling(On.Snow, 9f) };
        float usual = parts.Max(p => Step(Hold(Drive, p, 1f))), jumps = Step(Play(Drive, 12f, i => parts[i / 23 % parts.Length]));
        float struck = 0f;
        foreach (Func<int, Moment> hit in new Func<int, Moment>[] { i => i % 60 < 30 ? Moment.Rolling(On.Gravel, 0f, 1, 1f) : Moment.Rolling(On.Gravel, 0f, 1, -1f), i => new Moment { Strain = i % 40 == 0 ? 2f : 0f }, i => { var m = new Moment(); m.Wheel.Compression = i % 50 < 25 ? 0.2f : 1.1f; return m; } })
            struck = MathF.Max(struck, Step(Play(Only(blows: 1f), 3f, hit)));
        check("no clicks when everything changes at once, nor from the hardest blows", jumps < usual * 1.5f && struck < 0.12f, $"largest step between two samples {jumps:0.000}, in the steady sound {usual:0.000}, in blows {struck:0.000}");

        ear = new TruckEar(Gears, WinchMotor.MaxPull);
        voice = new TruckVoice(new VoiceConfig(), Rate);
        Moment busy = Moment.Spinning(On.Mud, 5f, 0.2f), other = Moment.Rolling(On.Gravel, 5f, 3, -0.3f);
        busy.Length = other.Length = 20f;
        busy.Reel = other.Reel = 1f;
        busy.Pull = 60000f;
        busy.Strain = 1.5f;
        busy.Wheel.Compression = 1.1f;
        var hand = new Handover<TruckSound>();
        float keep = 0f;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 300; i++)
        {
            hand.Give(Listen(ear, i / 40 % 2 == 0 ? busy : other));
            ref readonly TruckSound s = ref hand.Take();
            for (int k = 0; k < PerStep; k++) keep += voice.Next(s);
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        check("listening, handing over and playing make no garbage", bytes == 0 && !float.IsNaN(keep), $"{bytes} bytes in 3 s with everything on");

        // One thread writes as fast as it can, the other reads: every value whole, never an older one after a newer one.
        var door = new Handover<(long A, long B, long C, long D)>();
        bool whole = true, forward = true, done = false;
        long last = 0;
        int seen = 0;
        var writer = new Thread(() => { for (long n = 1; n <= 3000000; n++) door.Give((n, -n, n * 3, ~n)); Volatile.Write(ref done, true); });
        writer.Start();
        while (true)
        {
            bool end = Volatile.Read(ref done);
            (long A, long B, long C, long D) v = door.Take();
            if (v.A != 0) { whole &= v.B == -v.A && v.C == v.A * 3 && v.D == ~v.A; forward &= v.A >= last; if (v.A != last) seen++; last = v.A; }
            if (end) break;
        }
        writer.Join();
        check("between the threads only whole values change hands, without waiting", whole && forward && last == 3000000, $"3,000,000 written, {seen} different ones read, the last one arrived");
    }

    private static void Beside(Action<string, bool, string> check)
    {
        // Listening changes nothing, and the same drive sounds the same.
        string Drives(bool listen, out float[] sound)
        {
            var wheels = Enumerable.Range(0, 6).Select(i => new Wheel { Surface = On.Mud }).ToArray();
            var train = new Powertrain(Gears, VehicleTests.Heavy.Tyre, Array.ConvertAll(VehicleTests.Heavy.Axles, a => a.Drive));
            var ear = new TruckEar(Gears, WinchMotor.MaxPull);
            var voice = new TruckVoice(new VoiceConfig(), Rate);
            sound = new float[listen ? 600 * PerStep : 0];
            float v = 0f;
            var bits = new System.Text.StringBuilder();
            for (int s = 0; s < 600; s++)
            {
                foreach (Wheel w in wheels) { w.Grounded = true; w.Load = 18000f; w.VelLong = v; TyreModel.StepSink(VehicleTests.Heavy.Tyre, w, 15500f, Dt); }
                train.Step(wheels, new DriverInput { Drive = s < 400 ? 0.8f : 0f, AllWheelDrive = true }, v, Dt);
                v += wheels.Sum(w => w.ForceLong) / 11000f * Dt;
                bits.Append(BitConverter.SingleToInt32Bits(v)).Append(BitConverter.SingleToInt32Bits(train.Rpm));
                if (!listen) continue;
                ear.Begin(new TruckState { Speed = v, EngineRpm = train.Rpm, EngineLoad = train.EngineLoad, ClutchSlip = train.ClutchSlip, ClutchTorque = train.ClutchLoad, Gear = train.Gear + 1, Shifting = train.Shifting }, 6, Dt);
                foreach (Wheel w in wheels) ear.Add(WheelState.Of(w, VehicleTests.Heavy.Tyre, 0.4f, 0f, true), Springs);
                TruckSound heard = ear.End();
                for (int k = 0; k < PerStep; k++) sound[s * PerStep + k] = voice.Next(heard);
            }
            return bits.ToString();
        }
        string with = Drives(true, out float[] first), without = Drives(false, out _);
        Drives(true, out float[] second);
        check("listening leaves the drive the same to the bit", with == without, "600 steps through mud");
        check("the same drive sounds the same to the bit", first.SequenceEqual(second), $"{first.Length} samples");

        // The engine stays in front wherever the truck is driven with some load.
        double nearest = double.MaxValue;
        string all = "";
        foreach ((string name, Moment m) in new[] { ("gravel, 20 km/h", Moment.Rolling(On.Gravel, 5.5f, 3, 0.4f)), ("gravel, 45 km/h", Moment.Rolling(On.Gravel, 12.5f, 4, 0.5f)), ("snow", Moment.Rolling(On.Snow, 6f, 3, 0.4f)), ("sand", Moment.Rolling(On.Sand, 5f, 2, 0.7f)), ("rock", Moment.Rolling(On.Rock, 2f, 1, 0.5f)), ("spinning in mud", Pulling(Moment.Spinning(On.Mud, 5f, 0.25f), 1500f, 0.7f)) })
        {
            double ahead = Loud(Hold(VoiceConfig.EngineOnly(), m)) - Loud(Hold(Drive, m));
            nearest = Math.Min(nearest, ahead);
            all += $"{name} {ahead:0.0}; ";
        }
        check("the engine stays in front", nearest > 3, all + "dB");
        Moment on = Moment.Rolling(On.Gravel, 8f, 3, 0.6f);
        double Bright(VoiceConfig c) { double[] o = Octaves(Hold(c, on, 3f)); return o[7] - o[1]; } // 4 to 8 kHz against 63 to 125 Hz
        check("in the cab the high tones are gone", Bright(new VoiceConfig()) - Bright(VoiceConfig.Cab()) > 12, $"{Bright(new VoiceConfig()) - Bright(VoiceConfig.Cab()):0.0} dB");
    }

    private static Moment Pulling(Moment m, float rpm, float torque)
    {
        m.Truck.EngineRpm = rpm;
        m.Truck.ClutchTorque = torque * MostTorque;
        m.Truck.EngineLoad = torque;
        return m;
    }

    /// <summary>Time for each sample: everything asleep, then with one part more. Says nothing about a phone.</summary>
    private static void Cost(Action<string, bool, string> check)
    {
        var still = new Moment();
        Moment gravel = Moment.Rolling(On.Gravel, 8f, 3, 0.6f), mud = Moment.Spinning(On.Mud, 5f, 0.2f), turning = Moment.Rolling(On.Gravel, 8f, 3, 0.6f), reels = new Moment { Length = 20f, Reel = 1f, Pull = 50000f };
        turning.Wheel.Grounded = false;
        Moment Struck(int i) => new Moment { Strain = i % 36 == 0 ? 2f : 0f };
        double Time(Func<int, Moment> at)
        {
            var ear = new TruckEar(Gears, WinchMotor.MaxPull);
            var heard = Enumerable.Range(0, 100).Select(i => { Moment m = at(i); if (m == reels) m.Length -= 0.005f; return Listen(ear, m); }).ToArray();
            var voice = new TruckVoice(new VoiceConfig(), Rate);
            double best = double.MaxValue;
            float keep = 0f;
            for (int n = 0; n < 7; n++)
            {
                var watch = Stopwatch.StartNew();
                foreach (TruckSound s in heard) for (int k = 0; k < PerStep; k++) keep += voice.Next(s);
                best = Math.Min(best, watch.Elapsed.TotalMilliseconds * 1e6 / (100 * PerStep));
            }
            return float.IsNaN(keep) ? double.NaN : best;
        }
        Time(i => gravel); // the compiler does its work first
        // By turns, and the quickest of each: a computer that is busy for a moment would else slow down only some of them.
        var cases = new Func<int, Moment>[] { i => still, i => turning, i => gravel, i => mud, i => reels, Struck };
        double[] least = cases.Select(c => double.MaxValue).ToArray();
        for (int round = 0; round < 4; round++)
            for (int c = 0; c < cases.Length; c++) least[c] = Math.Min(least[c], Time(cases[c]));
        double engine = least[0], gears = least[1] - engine, ground = least[2] - engine - gears, soft = least[3] - engine - gears, winch = least[4] - engine, blows = least[5] - engine;

        double most = gears + Math.Max(ground, soft) + winch + blows;
        check("the other sounds together cost less than the engine", most < engine, $"ns a sample on this computer: engine {engine:0}, gears {gears:0}, gravel {ground:0}, mud {soft:0}, winch {winch:0}, blows {blows:0}; all at once {most / engine * 100:0} % of the engine");
    }

    private static double Loud(float[] s, double from = 0.5) { double sum = 0; int start = (int)(s.Length * from); for (int i = start; i < s.Length; i++) sum += s[i] * s[i]; return 10 * Math.Log10(sum / (s.Length - start) + 1e-14); }

    private static float Step(float[] s) { float most = 0f; for (int i = 1; i < s.Length; i++) most = MathF.Max(most, MathF.Abs(s[i] - s[i - 1])); return most; }

    private static double At(float[] s, double hertz) // dB, Goertzel, on the last two thirds
    {
        int from = s.Length / 3, count = s.Length - from;
        double w = 2 * Math.PI * hertz / Rate, c = 2 * Math.Cos(w), a = 0, b = 0;
        for (int i = 0; i < count; i++) { double y = s[from + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / count)) + c * a - b; b = a; a = y; }
        return 20 * Math.Log10(Math.Sqrt(Math.Max(0, a * a + b * b - c * a * b)) / count * 4 + 1e-9);
    }

    private static double Peak(float[] s, double near)
    {
        double best = -999, at = 0;
        for (double f = near * 0.94; f <= near * 1.06; f += 0.25) { double v = At(s, f); if (v > best) { best = v; at = f; } }
        return at;
    }

    private static double Strongest(float[] s, double low, double high)
    {
        double best = -999, at = 0;
        for (double f = low; f <= high; f += 1) { double v = At(s, f); if (v > best) { best = v; at = f; } }
        return at;
    }

    /// <summary>Energy in the octaves from 31 Hz to 16 kHz, dB, by a plain fast Fourier transform over many windows.</summary>
    internal static double[] Octaves(float[] s)
    {
        const int size = 8192;
        var sums = new double[9];
        for (int from = s.Length / 4; from + size <= s.Length; from += size / 2)
        {
            var x = new System.Numerics.Complex[size];
            for (int i = 0; i < size; i++) x[i] = s[from + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / size));
            Fourier(x);
            for (int i = 1; i < size / 2; i++)
            {
                int band = (int)Math.Floor(Math.Log2(i * (double)Rate / size / 31.25));
                if (band >= 0 && band < 9) sums[band] += x[i].Magnitude * x[i].Magnitude;
            }
        }
        return sums.Select(v => 10 * Math.Log10(v + 1e-12)).ToArray();
    }

    /// <summary>The octaves with the loudness taken out. What is 40 dB under the whole does not count, no ear would hear it beside the rest.</summary>
    private static double[] Bands(float[] s)
    {
        double[] o = Octaves(s);
        double all = 10 * Math.Log10(o.Sum(v => Math.Pow(10, v / 10)));
        return o.Select(v => Math.Max(-40, v - all)).ToArray();
    }

    private static void Fourier(System.Numerics.Complex[] x)
    {
        int n = x.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) (x[i], x[j]) = (x[j], x[i]);
        }
        for (int size = 2; size <= n; size *= 2)
        {
            var turn = System.Numerics.Complex.FromPolarCoordinates(1, -2 * Math.PI / size);
            for (int from = 0; from < n; from += size)
            {
                System.Numerics.Complex w = 1;
                for (int k = 0; k < size / 2; k++, w *= turn)
                {
                    System.Numerics.Complex a = x[from + k], b = x[from + k + size / 2] * w;
                    x[from + k] = a + b;
                    x[from + k + size / 2] = a - b;
                }
            }
        }
    }

    /// <summary>Fewer samples: means of the wave, or how loud it is in each piece.</summary>
    private static double[] Thin(float[] s, int piece, bool loudness)
    {
        var thin = new double[s.Length / piece / 2]; // the second half
        for (int i = 0; i < thin.Length; i++)
        {
            double sum = 0;
            for (int k = 0; k < piece; k++) { double v = s[s.Length / 2 + i * piece + k]; sum += loudness ? v * v : v; }
            thin[i] = loudness ? Math.Sqrt(sum / piece) : sum / piece;
        }
        double mean = thin.Average();
        for (int i = 0; i < thin.Length; i++) thin[i] -= mean;
        return thin;
    }

    /// <summary>How much it is like itself some time later, at the worst place: 1 is a loop.</summary>
    private static double Again(double[] s, int from, int to, int most = int.MaxValue)
    {
        if (s.Length > most) s = s.Take(most).ToArray();
        double best = 0;
        for (int lag = from; lag <= Math.Min(to, s.Length / 2); lag++)
        {
            double both = 0, a = 0, b = 0;
            for (int i = 0; i + lag < s.Length; i++) { both += s[i] * s[i + lag]; a += s[i] * s[i]; b += s[i + lag] * s[i + lag]; }
            best = Math.Max(best, both / Math.Sqrt(a * b + 1e-30));
        }
        return best;
    }
}
