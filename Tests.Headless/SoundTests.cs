using System;
using Offroad.Core;

/// <summary>The voice of the truck: the right note, no garbage, and nothing that hurts the ears, whatever the simulation says.</summary>
internal static class SoundTests
{
    private const int Rate = 24000;

    public static void Run(Action<string, bool, string> check)
    {
        foreach (float rpm in new[] { 740f, 1500f, 2400f })
        {
            float[] s = Hold(new TruckSound { EngineRpm = rpm, GearboxRpm = rpm, EngineLoad = 0.8f, Carried = 0.8f }, 2);
            double want = rpm / 20.0, best = 0, at = 0; // three ignitions in a turn
            for (double f = want * 0.75; f < want * 1.3; f += 0.25) { double v = At(s, f); if (v > best) { best = v; at = f; } }
            check($"the engine has the note of its speed, {rpm:0} turns", Math.Abs(at - want) < 0.6, $"{at:0.0} Hz, should be {want:0.0}");
        }
        double low = Loud(Hold(new TruckSound { EngineRpm = 1500f, EngineLoad = 0f }, 1)), high = Loud(Hold(new TruckSound { EngineRpm = 1500f, EngineLoad = 1f }, 1));
        check("pulling is louder than rolling", high > low * 1.4, $"{20 * Math.Log10(high / low):0.0} dB");

        var truck = new TruckState { EngineRpm = 1600f, ClutchSlip = 300f, EngineLoad = 0.7f, ClutchTorque = 450f, Brake = 1f };
        TruckSound heard = TruckSound.Of(truck, 900f);
        for (int i = 0; i < 4; i++) heard.Add(new WheelState { Grounded = i < 3, SlipSpeed = 2f, TurnSpeed = -2f * MathF.PI, Ground = i == 0 ? On.Mud : On.Gravel }, 0.25f);
        check("what is heard comes from the state of the truck", heard.GearboxRpm == 1300f && heard.Carried == 0.5f && heard.Braked && heard.Slip == 1.5f && heard.WheelTurns == 1f && heard.Soft == 0.25f && heard.Loose == 0.5f, $"{heard.GearboxRpm}, {heard.Slip}, {heard.Soft}, {heard.Loose}");
        check("in neutral no gears turn", TruckSound.Of(new TruckState { EngineRpm = 900f, Mode = GearMode.Neutral }, 900f).GearboxRpm == 0f, "");

        // Far beyond what the simulation gives, jumping from one to the next.
        var random = new Random(5);
        var voice = new TruckVoice(new VoiceConfig(), Rate);
        float worst = 0f;
        bool number = true;
        for (int k = 0; k < 400; k++)
        {
            float R(float most) => (float)random.NextDouble() * most;
            var wild = new TruckSound { EngineRpm = R(6000f), GearboxRpm = R(6000f), EngineLoad = R(1.5f), Carried = R(1f), WheelTurns = R(30f), Speed = R(60f) - 30f, Slip = R(30f), Sink = R(0.6f), Loose = R(1f), Soft = R(1f), WinchSpeed = R(1f), WinchPull = R(1f), Braked = R(1f) > 0.5f };
            for (int i = 0; i < 60; i++) { float v = voice.Next(wild); number &= !float.IsNaN(v); worst = MathF.Max(worst, MathF.Abs(v)); }
        }
        check("never louder than it may be, whatever happens", number && worst <= 1f, $"{worst:0.00}");
        long before = GC.GetAllocatedBytesForCurrentThread();
        float keep = 0f;
        for (int i = 0; i < Rate; i++) keep += voice.Next(heard);
        check("the sound makes no garbage", GC.GetAllocatedBytesForCurrentThread() == before && !float.IsNaN(keep), "");

        // Behind a page that stops time: gone soon, without a crack, and back the same way.
        voice = new TruckVoice(new VoiceConfig(), Rate);
        var pulling = new TruckSound { EngineRpm = 1800f, GearboxRpm = 1800f, EngineLoad = 1f, Carried = 1f };
        float Step(int count, bool runs, bool last, out float loudest)
        {
            float jump = 0f, was = 0f;
            loudest = 0f;
            for (int i = 0; i < count; i++)
            {
                float v = voice.Next(pulling, runs);
                if (i > 0) jump = MathF.Max(jump, MathF.Abs(v - was));
                if (!last || i > count / 2) loudest = MathF.Max(loudest, MathF.Abs(v));
                was = v;
            }
            return jump;
        }
        Step(Rate, true, false, out float loud);
        float usual = Step(Rate, true, false, out loud), closing = Step(Rate, false, true, out float left), opening = Step(Rate, true, false, out float again);
        check("silent while the game stands still, without a crack", left == 0f && closing <= usual * 1.1f && opening <= usual * 1.1f && again > loud * 0.7f, $"loudest {loud:0.00}, then {left:0.00}, then {again:0.00}; largest step {usual:0.000}, {closing:0.000}, {opening:0.000}");
    }

    private static float[] Hold(TruckSound s, int seconds)
    {
        var voice = new TruckVoice(new VoiceConfig { Hunting = 0f }, Rate);
        var sound = new float[Rate * seconds];
        for (int i = 0; i < sound.Length; i++) sound[i] = voice.Next(s);
        return sound;
    }

    private static double Loud(float[] s) { double sum = 0; for (int i = s.Length / 2; i < s.Length; i++) sum += s[i] * s[i]; return Math.Sqrt(sum / (s.Length / 2)); }

    private static double At(float[] s, double hertz) // Goertzel, on the second half
    {
        int from = s.Length / 2, count = s.Length - from;
        double w = 2 * Math.PI * hertz / Rate, c = 2 * Math.Cos(w), a = 0, b = 0;
        for (int i = 0; i < count; i++) { double y = s[from + i] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / count)) + c * a - b; b = a; a = y; }
        return Math.Sqrt(Math.Max(0, a * a + b * b - c * a * b)) / count * 4;
    }
}
