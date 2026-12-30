using System;
using System.Diagnostics;
using System.Linq;
using Offroad.Core;

/// <summary>
/// How long the voices take, compared with each other. On a computer that does other things too, a time alone says little: so all take turns every hundredth of a second of sound, each is compared with the engine
/// that ran right beside it, and the middle of many comparisons counts, for every step of a second on its own. So a blow that is rare still counts, and an interruption does not.
/// </summary>
internal static class SoundCost
{
    public const int Steps = 100;
    private const int Rate = 48000, PerStep = Rate / 100, Rounds = 41;

    /// <param name="nano">What the first takes for a sample, ns, in the middle of all.</param>
    /// <param name="plays">Each plays the given step of its second; the first is what the others are compared with.</param>
    /// <returns>The time of each as a multiple of the first.</returns>
    public static double[] Shares(out double nano, params Func<int, float>[] plays)
    {
        int n = plays.Length;
        var took = new double[n];
        var shares = new double[n, Steps, Rounds];
        var first = new double[Steps * Rounds];
        float keep = 0f;
        for (int warm = 0; warm < 4; warm++) for (int i = 0; i < Steps; i++) foreach (var play in plays) keep += play(i); // the compiler does its work first
        for (int r = 0; r < Rounds; r++)
            for (int i = 0; i < Steps; i++)
            {
                for (int k = 0; k < n; k++)
                {
                    int c = (k + r) % n; // nobody always comes first
                    long from = Stopwatch.GetTimestamp();
                    keep += plays[c](i);
                    took[c] = Stopwatch.GetTimestamp() - from;
                }
                first[r * Steps + i] = took[0];
                for (int c = 0; c < n; c++) shares[c, i, r] = took[c] / took[0];
            }
        nano = float.IsNaN(keep) ? double.NaN : Middle(first) * 1e9 / Stopwatch.Frequency / PerStep;
        return Enumerable.Range(0, n).Select(c => Enumerable.Range(0, Steps).Average(i => Middle(Enumerable.Range(0, Rounds).Select(r => shares[c, i, r]).ToArray()))).ToArray();
    }

    private static double Middle(double[] all)
    {
        Array.Sort(all);
        return all[all.Length / 2];
    }

    public static void Run(Action<string, bool, string> check)
    {
        TrailerSpec spec = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
        PowertrainConfig gears = VehicleTests.Heavy.Powertrain;
        var springs = new SuspensionConfig();
        float pull = VehicleTests.Heavy.Winch.Motor.MaxPull;
        // Everything at its loudest: driven, spinning in mud and water, the winch pulls, blows all the time.
        TruckSound[] Busy(bool place)
        {
            var ear = new TruckEar(gears, pull) { Place = place };
            return Enumerable.Range(0, Steps).Select(i =>
            {
                ear.Begin(new TruckState { EngineRpm = 2100f, EngineLoad = 0.9f, ClutchTorque = 900f, Gear = 2, Speed = 3f }, 6, 0.01f);
                for (int w = 0; w < 6; w++)
                {
                    ear.Add(new WheelState { Grounded = true, Ground = w < 3 ? On.Mud : On.Gravel, Load = 20000f, TreadSpeed = 9f, GroundSpeed = 3f, SlipSpeed = 6f, Sink = 0.2f, Compression = i % 12 < 6 ? 0.2f : 1f }, springs);
                    ear.Water(0.5f, 9f);
                }
                ear.Winch(20f - i * 0.005f, 60000f, -1f);
                ear.Cargo(i % 12 < 6 ? 0f : 2f);
                return ear.End();
            }).ToArray();
        }
        Func<int, float> Truck(TruckSound[] heard, float inside = 0f, bool echo = false)
        {
            var voice = new TruckVoice(new VoiceConfig(), Rate) { Inside = inside };
            var back = new EchoVoice(Rate);
            var rocks = new Surroundings { Near = 9f, NearAnswers = 1f, Far = 14f, FarAnswers = 1f, Forest = 1f };
            return i =>
            {
                float keep = 0f;
                for (int k = 0; k < PerStep; k++) { float dry = voice.Next(heard[i]); keep += echo ? EchoVoice.Join(dry, back.Next(dry, rocks)) : dry; }
                return keep;
            };
        }
        var tows = new TrailerEar();
        TrailerSound[] towed = Enumerable.Range(0, Steps).Select(i =>
        {
            tows.Begin(true, i % 30 < 15 ? 15000f : -15000f, 0f, 45000f, 0f, 4, 0.01f);
            for (int w = 0; w < 4; w++) tows.Add(new WheelState { Grounded = true, Ground = On.Gravel, Load = i % 8 < 4 ? 4000f : 22000f, TreadSpeed = 9f, GroundSpeed = 9f, Compression = i % 12 < 6 ? 0.2f : 1f }, spec.Suspension);
            return tows.End();
        }).ToArray();
        Func<int, float> Trailer(TrailerSound[] heard) { var voice = new TrailerVoice(Rate); return i => { float keep = 0f; for (int k = 0; k < PerStep; k++) keep += voice.Next(heard[i]); return keep; }; }
        var wind = new AirVoice(Rate);
        var air = new AirSound { Wind = 7f, Trees = 1f, Rain = 1f, Inside = 0.5f };
        TruckSound[] idles = Enumerable.Repeat(new TruckSound { EngineRpm = 700f, GearboxRpm = 700f }, Steps).ToArray();
        double[] t = Shares(out double engine, Truck(idles), Truck(Busy(false)), Truck(Busy(true)), Truck(idles, 0f, true), Truck(idles, 1f), Trailer(towed), Trailer(new TrailerSound[Steps]),
            i => { float keep = 0f; for (int k = 0; k < PerStep; k++) { wind.Next(air, true, out float left, out float right); keep += left + right; } return keep; });
        double whole = t[2] + (t[3] - 1) + (t[4] - 1) + t[5] + t[7];
        check("all voices of truck, trailer, place and air at once cost less than six engines", whole < 6, $"engine {engine:0} ns a sample on this computer; as multiples of it: truck with everything {t[1]:0.00}, with water and clods {t[2]:0.00}, echo {t[3] - 1:0.00}, cab {t[4] - 1:0.00}, trailer {t[5]:0.00}, air with rain {t[7]:0.00}; together {whole:0.00}, that is {whole * engine * Rate / 1e7:0.0} % of one core");
        check("a trailer that stands costs nearly nothing", t[6] < 0.12, $"{t[6]:0.000} engines");

        // Numbers next to 0 can take a processor many times as long: a sound that dies away must reach 0.
        TruckSound[] loud = Busy(true);
        var fades = new TruckVoice(new VoiceConfig(), Rate);
        var echoes = new EchoVoice(Rate);
        var trails = new TrailerVoice(Rate);
        var calm = new TruckVoice(new VoiceConfig(), Rate);
        for (int i = 0; i < Steps; i++) for (int k = 0; k < PerStep; k++) { float v = fades.Next(loud[i]); echoes.Next(v, new Surroundings { Near = 9f, NearAnswers = 1f, Forest = 1f }); trails.Next(towed[i]); calm.Next(idles[0]); }
        var still = new AirVoice(Rate);
        for (int i = 0; i < Rate; i++) still.Next(air, true, out _, out _);
        double worst = 0;
        for (int second = 0; second < 40; second++)
        {
            var share = new double[Steps];
            for (int i = 0; i < Steps; i++)
            {
                long a = Stopwatch.GetTimestamp();
                for (int k = 0; k < PerStep; k++) { float v = fades.Next(idles[0]); echoes.Next(v * 0f, new Surroundings { Near = 9f, NearAnswers = 1f, Forest = 1f }); trails.Next(default); still.Next(default, true, out _, out _); }
                long b = Stopwatch.GetTimestamp();
                for (int k = 0; k < PerStep; k++) calm.Next(idles[0]);
                share[i] = (double)(b - a) / (Stopwatch.GetTimestamp() - b);
            }
            double middle = Middle(share);
            worst = Math.Max(worst, middle);
        }
        check("what dies away never takes longer than what sounds", worst < 2.1, $"truck that idles, echo, trailer and air after everything went quiet: at most {worst:0.00} engines in 40 s");
    }
}
