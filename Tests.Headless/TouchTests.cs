using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>When the phone vibrates, told from made-up steps of a truck. How it feels is for a hand.</summary>
internal static class TouchTests
{
    private const float Step = 0.01f;
    private static readonly SuspensionConfig Springs = new SuspensionConfig { Travel = 0.4f, BumpStopZone = 0.15f };

    private struct Moment { public float Speed, Compression, Tread, Pull; public bool Hooked; }

    private static List<(float At, Touch What)> Feel(float seconds, Func<float, Moment> drive)
    {
        var ear = new TouchEar();
        var all = new List<(float, Touch)>();
        for (int i = 0; i * Step < seconds; i++)
        {
            Moment m = drive(i * Step);
            ear.Begin(new TruckState { Speed = m.Speed }, Step);
            for (int w = 0; w < 6; w++) ear.Add(new WheelState { Grounded = true, Compression = m.Compression, GroundSpeed = m.Speed, TreadSpeed = m.Speed + m.Tread }, Springs);
            if (m.Hooked) ear.Winch(m.Pull);
            Touch now = ear.End();
            if (now != Touch.None) all.Add((i * Step, now));
        }
        return all;
    }

    private static string Said(List<(float At, Touch What)> all) => string.Join(", ", all.Take(8).Select(t => $"{t.What} {t.At:0.00}"));

    public static void Run(Action<string, bool, string> check)
    {
        var none = Feel(20f, t => new Moment { Speed = 8f + MathF.Sin(t), Compression = 0.4f + 0.15f * MathF.Sin(9f * t) });
        check("touch: driving over waves is not felt", none.Count == 0, Said(none));

        // From 0.4 to the stop at 1 with a given speed of the spring, once.
        List<(float At, Touch What)> Hit(float speed) => Feel(2f, t => new Moment { Speed = 5f, Compression = t < 1f ? 0.4f : MathF.Min(1f, 0.4f + (t - 1f) * speed / Springs.Travel) });
        var soft = Hit(0.4f); var middle = Hit(1f); var hard = Hit(2.5f);
        check("touch: a spring at its stop is felt as hard as it struck", soft.All(t => t.What < Touch.Hard) && middle.Count > 0 && hard.Count > 0 && hard.Max(t => t.What) == Touch.Hard && hard.Max(t => t.What) >= middle.Max(t => t.What), $"0.4 m/s: {Said(soft)}; 1 m/s: {Said(middle)}; 2.5 m/s: {Said(hard)}");

        var wall = Feel(3f, t => new Moment { Speed = t < 1f ? 6f : 3f, Compression = 0.4f });
        var brakes = Feel(3f, t => new Moment { Speed = t < 1f ? 10f : MathF.Max(0.1f, 10f - (t - 1f) * 8f), Compression = 0.4f });
        var placed = Feel(3f, t => new Moment { Speed = t < 1f ? 6f : 0f, Compression = 0.4f });
        check("touch: a rock that stops the truck is one hard blow; brakes and being set down are none", wall.Count == 1 && wall[0].What == Touch.Hard && brakes.Count == 0 && placed.Count == 0, $"{Said(wall)}; {Said(brakes)}; {Said(placed)}");

        // As the simulation has it, the pull jumps between 0 and all while the winch reels easily.
        int n = 0;
        var easy = Feel(10f, t => new Moment { Speed = 0.2f, Compression = 0.4f, Hooked = true, Pull = n++ % 2 });
        var limit = Feel(10f, t => new Moment { Speed = 0.01f, Compression = 0.4f, Hooked = t < 8f, Pull = t < 2f ? 0.5f : 1f });
        check("touch: the winch is felt at its limit only", easy.Count == 0 && limit.Count >= 4 && limit.Count <= 6 && limit[0].What == Touch.Middle && limit[0].At > 2f && limit[0].At < 2.7f && limit[limit.Count - 1].At < 8.2f, $"easy: {Said(easy)}; limit: {Said(limit)}");

        var spin = Feel(30f, t => new Moment { Speed = 0.1f, Compression = 0.4f, Tread = t < 25f ? 6f : 0f });
        var slip = Feel(10f, t => new Moment { Speed = 4f, Compression = 0.4f, Tread = 1f });
        check("touch: spinning wheels are felt, then more seldom, and a little slip not", slip.Count == 0 && spin.Count(t => t.At < 3f) >= 3 && spin.Count(t => t.At >= 5f) <= 11 && spin.All(t => t.At < 25.1f && t.What == Touch.Light), $"{spin.Count} in 25 s: {Said(spin)}");

        // The worst there can be: everything at once, and numbers that are none.
        var random = new Random(5);
        var wild = Feel(60f, t => new Moment { Speed = (float)random.NextDouble() * 20f, Compression = (float)random.NextDouble(), Tread = 9f, Hooked = true, Pull = 1f });
        var broken = Feel(5f, t => new Moment { Speed = float.NaN, Compression = float.NaN, Tread = float.NaN, Hooked = true, Pull = float.NaN });
        float nearest = wild.Zip(wild.Skip(1), (a, b) => b.At - a.At).Min();
        int milder = 0;
        for (int i = 0; i < wild.Count; i++) milder = Math.Max(milder, wild.Count(t => t.What != Touch.Hard && t.At >= wild[i].At && t.At < wild[i].At + TouchEar.Window - Step));
        check("touch: never in a row without a gap, and nothing breaks it", nearest >= TouchEar.Gap - 0.001f && milder <= TouchEar.MostInWindow && broken.Count == 0, $"{wild.Count} in 60 s, {nearest:0.00} s apart at least, {milder} milder ones in {TouchEar.Window} s; not a number: {broken.Count}");
    }
}
