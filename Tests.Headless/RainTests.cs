using System;
using Offroad.Core;

/// <summary>Rain, on trial: how it sounds.</summary>
internal static class RainTests
{
    public static void Run(Action<string, bool, string> check)
    {
        const int rate = 48000;
        float[] Hear(float rain, float inside)
        {
            var voice = new AirVoice(rate);
            var ear = new float[rate * 6];
            for (int i = 0; i < ear.Length; i++) voice.Next(new AirSound { Wind = 2f, Rain = rain, Inside = inside }, true, out ear[i], out _);
            return ear;
        }
        float Loud(float[] s) { double sum = 0; for (int i = rate; i < s.Length; i++) sum += s[i] * s[i]; return (float)Math.Sqrt(sum / (s.Length - rate)); }
        // How far the loudest moments stand out: about 3 to 4 for even noise, more where single drops are heard.
        float Peaks(float[] s) { double two = 0, four = 0; int n = s.Length - rate; for (int i = rate; i < s.Length; i++) { double q = s[i] * s[i]; two += q; four += q * q; } return (float)(four / n / (two / n * (two / n))); }
        float[] none = Hear(0f, 0f), light = Hear(0.3f, 0f), hard = Hear(1f, 0f), seat = Hear(1f, 1f), dryseat = Hear(0f, 1f);
        check("harder rain is louder", Loud(light) > Loud(none) && Loud(hard) > 1.5f * Loud(light), $"{Loud(none):0.0000}, {Loud(light):0.0000}, {Loud(hard):0.0000}");
        check("in the cab single drops are heard on the roof", Loud(seat) > 2f * Loud(dryseat) && Loud(seat) < 2f * Loud(hard) && Peaks(seat) > 1.3f * Peaks(hard), $"{Loud(seat):0.0000} for {Loud(dryseat):0.0000} when dry; peaks {Peaks(seat):0.0} for {Peaks(hard):0.0} outside");
        bool sane = true;
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -5f, 1e9f }) foreach (float v in Hear(bad, 1f)) sane &= v >= -1f && v <= 1f;
        check("rain that is no number does no harm", sane, "");
    }
}
