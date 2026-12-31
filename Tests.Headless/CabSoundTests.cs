using System;
using System.Linq;
using Offroad.Core;

/// <summary>What the driver hears against what is heard from behind the truck. Figures only; whether it sounds good is for ears.</summary>
internal static class CabSoundTests
{
    private const int Rate = 48000;
    // How the ear weighs the octaves from 31 Hz on: the A curve of IEC 61672, dB.
    private static readonly double[] Weights = { -39.4, -26.2, -16.1, -8.6, -3.2, 0, 1.2, 1.0, -1.1 };

    private static double Weighed(float[] s) => 10 * Math.Log10(DrivingSoundTests.Octaves(s).Select((v, i) => Math.Pow(10, (v + Weights[i]) / 10)).Sum());

    private static float[] Hold(TruckSound s, float inside, float seconds = 4f)
    {
        var voice = new TruckVoice(new VoiceConfig(), Rate) { Inside = inside };
        var sound = new float[(int)(seconds * Rate)];
        for (int i = 0; i < sound.Length; i++) sound[i] = voice.Next(s);
        return sound;
    }

    public static void Run(Action<string, bool, string> check)
    {
        BoxSpec cab = VehicleTests.Heavy.Boxes[3];
        var c = new VoiceConfig();
        check("the room of the cab is that of the truck, less its walls", cab.Size.X - c.CabWidth is > 0.05f and < 0.2f && cab.Size.Y - c.CabHeight is > 0.05f and < 0.2f && cab.Size.Z - c.CabLength is > 0.05f and < 0.2f, $"{c.CabWidth} by {c.CabHeight} by {c.CabLength} m in {cab.Size.X} by {cab.Size.Y} by {cab.Size.Z}");

        TruckSound S(float rpm, float load, float speed, float tread)
        {
            var s = new TruckSound { EngineRpm = rpm, GearboxRpm = rpm, EngineLoad = load, Carried = load, Speed = speed, WheelTurns = speed / 3.5f, Loose = 1f };
            s.Driving.Tread = speed;
            s.Driving.Roll.Gravel = speed / (speed + 7f);
            s.Driving.Slide.Gravel = tread;
            s.Driving.GearboxLoad = s.Driving.AxleLoad = load;
            s.Driving.InputTeeth = rpm / 60f * 23f;
            s.Driving.AxleTeeth = speed / 3.5f * 39f;
            return s;
        }
        double least = 99, most = -99;
        string all = "";
        foreach ((string name, TruckSound s) in new[] { ("idle", S(740f, 0.1f, 0f, 0f)), ("slow, pulling", S(1100f, 0.9f, 2f, 0f)), ("1500", S(1500f, 0.5f, 8f, 0f)), ("2300, pulling", S(2300f, 1f, 12f, 0f)), ("rolling", S(1800f, 0f, 14f, 0f)), ("spinning", S(1900f, 0.8f, 1f, 0.6f)) })
        {
            float[] outside = Hold(s, 0f), inside = Hold(s, 1f);
            double apart = Weighed(inside) - Weighed(outside) - 20 * Math.Log10(9.0 / 12.0); // the camera is 12 m behind, and the sound loses from 9 m on
            double[] a = DrivingSoundTests.Octaves(outside), b = DrivingSoundTests.Octaves(inside);
            least = Math.Min(least, apart);
            most = Math.Max(most, apart);
            all += $"{name} {apart:0.0} (octaves {string.Join(" ", a.Select((v, i) => (b[i] - v).ToString("0")))}); ";
        }
        // Every speed of the engine, pulling: none may boom in this room.
        double worst = -99, quietest = 99;
        int where = 0;
        for (int rpm = 700; rpm <= 2500; rpm += 50)
        {
            TruckSound s = S(rpm, 0.8f, 6f, 0f);
            double apart = Weighed(Hold(s, 1f, 1.5f)) - Weighed(Hold(s, 0f, 1.5f)) - 20 * Math.Log10(9.0 / 12.0);
            if (apart > worst) (worst, where) = (apart, rpm);
            quietest = Math.Min(quietest, apart);
        }
        check("no speed of the engine booms in the cab", worst < 0 && worst - quietest < 9, $"loudest at {where} turns, {worst:0.0} dB(A) against outside; the least {quietest:0.0}");
        check("getting in is a little quieter, never a blow or a hole", least > -10 && most < 0, all + "dB(A)");

        // In and out ten times while it drives and strikes, never at the same place of the wave.
        var ear = new TruckEar(VehicleTests.Heavy.Powertrain, 1f);
        var moves = new TruckVoice(new VoiceConfig { Air = 0f }, Rate);
        var stays = new TruckVoice(new VoiceConfig { Air = 0f }, Rate);
        float jump = 0f, usual = 0f, a0 = 0f, b0 = 0f;
        var now = new TruckSound();
        for (int i = 0; i < 1000; i++)
        {
            ear.Begin(new TruckState { EngineRpm = 1500f + 400f * MathF.Sin(i * 0.013f), ClutchTorque = i / 90 % 2 == 0 ? 500f : -100f, EngineLoad = i / 90 % 2 == 0 ? 0.8f : 0f, Speed = 6f, Mode = GearMode.Auto, Gear = 3 }, 6, 0.01f);
            for (int w = 0; w < 6; w++) ear.Add(new WheelState { Grounded = true, Load = 20000f, Ground = On.Gravel, TreadSpeed = 6f, GroundSpeed = 6f, TurnSpeed = 11f, Compression = i % 130 == 7 ? 1.1f : 0.4f }, new SuspensionConfig());
            TruckSound goal = ear.End();
            (now.Braked, now.Driving) = (goal.Braked, goal.Driving);
            moves.Inside = i / 97 % 2;
            for (int k = 0; k < Rate / 100; k++)
            {
                now.Follow(goal, 0.0017f);
                float a = moves.Next(now), b = stays.Next(now);
                if (i + k > 0) (jump, usual) = (MathF.Max(jump, MathF.Abs(a - a0)), MathF.Max(usual, MathF.Abs(b - b0)));
                (a0, b0) = (a, b);
            }
        }
        check("in and out while it drives: no crack", jump <= usual * 1.05f, $"largest step {jump:0.000}, {usual:0.000} for who stays outside");
    }
}
