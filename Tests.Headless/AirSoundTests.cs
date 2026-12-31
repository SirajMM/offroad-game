using System;
using System.Diagnostics;
using Offroad.Core;

/// <summary>Wind, forest and the way into the cab. Figures only; whether it sounds good is for ears.</summary>
internal static class AirSoundTests
{
    private const int Rate = 48000;

    private static float[][] Blow(AirSound air, float seconds, int rate = Rate)
    {
        var voice = new AirVoice(rate);
        var ears = new[] { new float[(int)(seconds * rate)], new float[(int)(seconds * rate)] };
        for (int i = 0; i < ears[0].Length; i++) voice.Next(air, true, out ears[0][i], out ears[1][i]);
        return ears;
    }

    private static float Loud(float[] s, int from = Rate)
    {
        double sum = 0;
        for (int i = from; i < s.Length; i++) sum += s[i] * s[i];
        return (float)Math.Sqrt(sum / (s.Length - from));
    }

    /// <summary>Share of the power above about 1000 Hz.</summary>
    private static float Bright(float[] s, float rate = Rate)
    {
        float k = 1f - MathF.Exp(-2f * MathF.PI * 1000f / rate), low = 0f;
        double high = 0, all = 0;
        for (int i = 0; i < s.Length; i++) { low += (s[i] - low) * k; high += (s[i] - low) * (s[i] - low); all += s[i] * s[i]; }
        return (float)(high / all);
    }

    public static void Run(Action<string, bool, string> check)
    {
        float[] tick = TickVoice.Make(44100);
        float most = 0f;
        foreach (float s in tick) most = MathF.Max(most, MathF.Abs(s));
        check("the tick of a button starts and ends at nothing", tick[0] == 0f && tick[tick.Length - 1] == 0f && MathF.Abs(most - TickVoice.Loudest) < 1e-4f, $"{tick.Length} samples, {most:0.000} at most");
        float[] calm = Blow(new AirSound { Wind = 2f }, 12f)[0], pass = Blow(new AirSound { Wind = 9f }, 12f)[0], storm = Blow(new AirSound { Wind = 20f }, 12f)[0];
        check("more wind is louder", Loud(calm) > 0f && Loud(pass) > 3f * Loud(calm) && Loud(storm) > Loud(pass), $"{Loud(calm):0.0000} at 2 m/s, {Loud(pass):0.0000} at 9, {Loud(storm):0.0000} at 20");
        float[][] forest = Blow(new AirSound { Wind = 5f, Trees = 1f }, 12f);
        float[] open = Blow(new AirSound { Wind = 5f }, 12f)[0], seat = Blow(new AirSound { Wind = 5f, Trees = 1f, Inside = 1f }, 12f)[0];
        check("needles are heard as high, soft noise", Bright(forest[0]) > 0.4f && Bright(open) < 0.1f, $"share above 1000 Hz {Bright(forest[0]):0.00} in the forest, {Bright(open):0.00} in the open");
        check("the cab keeps most of it out", Loud(seat) < 0.35f * Loud(forest[0]) && Bright(seat) < Bright(forest[0]) * 0.5f, $"{Loud(seat) / Loud(forest[0]):0.00} of it");

        double same = 0;
        for (int i = Rate; i < forest[0].Length; i++) same += forest[0][i] * forest[1][i];
        same /= (forest[0].Length - Rate) * (double)(Loud(forest[0]) * Loud(forest[1]));
        check("the two ears hear air of their own", Math.Abs(same) < 0.1, $"{same:0.000} alike");

        float weakest = float.MaxValue, strongest = 0f;
        for (int s = 1; s < 12; s++) { float part = Loud(pass[(s * Rate)..((s + 1) * Rate)], 0); weakest = MathF.Min(weakest, part); strongest = MathF.Max(strongest, part); }
        check("wind comes in gusts", strongest > 1.4f * weakest, $"{strongest / weakest:0.0} times between seconds");

        bool sane = true;
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -5f, 1e9f })
            foreach (float[] ear in Blow(new AirSound { Wind = bad, Trees = bad, Inside = bad }, 0.5f)) foreach (float v in ear) sane &= v >= -1f && v <= 1f;
        check("wild values stay between -1 and 1", sane, "");
        float slow = Loud(Blow(new AirSound { Wind = 9f }, 12f, 24000)[0], 24000);
        check("as loud at another sample rate", MathF.Abs(slow / Loud(pass) - 1f) < 0.2f, $"{slow / Loud(pass):0.00}");

        var quiet = new AirVoice(Rate);
        float last = 1f;
        for (int i = 0; i < Rate * 2; i++) { quiet.Next(new AirSound { Wind = 9f }, i < Rate, out last, out _); }
        check("silent while a page stops the game", last == 0f, "");

        long before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        var air = new AirVoice(Rate);
        long made = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < Rate * 10; i++) air.Next(new AirSound { Wind = 9f, Trees = 1f }, true, out _, out _);
        long garbage = GC.GetAllocatedBytesForCurrentThread() - made;
        check("wind makes no garbage and is cheap", garbage == 0 && watch.Elapsed.TotalSeconds < 0.5, $"{garbage} bytes, {watch.Elapsed.TotalMilliseconds / 100.0:0.00} % of one core on this computer");

        // Into the cab and out again, while the engine runs.
        var truck = new TruckSound { EngineRpm = 1500f, EngineLoad = 0.6f, GearboxRpm = 1500f };
        TruckVoice outside = new TruckVoice(new VoiceConfig(), Rate), moves = new TruckVoice(new VoiceConfig(), Rate), stays = new TruckVoice(new VoiceConfig(), Rate), cab = new TruckVoice(VoiceConfig.Cab(), Rate);
        var a = new float[Rate * 3]; var b = new float[Rate * 3];
        bool alike = true;
        double apart = 0, whole = 0;
        for (int i = 0; i < a.Length; i++)
        {
            a[i] = outside.Next(truck);
            alike &= stays.Next(truck) == a[i];
            moves.Inside = i > Rate && i < 2 * Rate ? 1f : 0f;
            b[i] = moves.Next(truck);
            float seated = cab.Next(truck);
            if (i > Rate + Rate / 2 && i < 2 * Rate) { apart += (b[i] - seated) * (b[i] - seated); whole += seated * seated; }
        }
        float[] In(float[] s) => s[(Rate + Rate / 2)..(2 * Rate)];
        float step = 0f, usual = 0f;
        for (int i = 1; i < b.Length; i++) { step = MathF.Max(step, MathF.Abs(b[i] - b[i - 1])); usual = MathF.Max(usual, MathF.Abs(a[i] - a[i - 1])); }
        check("in the cab the engine is duller, outside it is as it was", alike && Bright(In(b)) < Bright(In(a)) && b[Rate / 2] == a[Rate / 2], $"share above 1000 Hz {Bright(In(a)):0.000} outside, {Bright(In(b)):0.000} inside");
        check("getting in ends at the sound the cab always had", apart < 1e-4 * whole, $"{Math.Sqrt(apart / whole):0.00000} apart");
        check("the change does not crack", step <= usual * 1.1f, $"largest jump {step:0.000}, {usual:0.000} without it");
    }
}
