using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>
/// Let go on a slope, the trailer leans back until its rocker is at its stop, and nods. On tyres that give way that takes longer to die away than on today's. Is it the step, or what a spring with a damper does on top of a tyre that gives way without one?
/// Only the nodding, seen from the side without Unity, on level ground and without the small wheel: both axles on springs of their own, as at the stop of the rocker. docs/results/2027-01-01-computer-giving-loads.md.
/// </summary>
internal static class GivingNodTests
{
    /// <returns>Share of critical damping, and s from one nod to the next.</returns>
    private static (float Damping, float Period) Nod(float load, float dt, float stiffer)
    {
        GivingCableTests.Rig rig = GivingCableTests.Rig.Trailer(load, false);
        (rig.Dt, rig.Stiffer) = (dt, stiffer);
        // Let down gently: dropped level, the full trailer swings up so far without its small wheel that it all but falls over its wheels.
        float slower = MathF.Exp(-dt);
        for (float t = 0f; t < 20f; t += dt)
        {
            rig.Step();
            if (t < 10f) (rig.Spin, rig.Vx, rig.Vy) = (rig.Spin * slower, rig.Vx * slower, rig.Vy * slower);
        }
        float rests = rig.Nod;
        rig.Nod += 0.01f;
        rig.Spin = 0f;
        var ends = new List<(float At, float Out)>();
        float before = 0f;
        for (int i = 0; i * dt < 8f && ends.Count < 7; i++)
        {
            rig.Step();
            if (rig.Spin * before < 0f) ends.Add((i * dt, rig.Nod - rests));
            before = rig.Spin;
        }
        // From one end to the next one and the one after; the first belongs to the push.
        float gone = 0f, time = 0f;
        for (int i = 2; i < 6; i++)
        {
            gone += MathF.Log(MathF.Abs((ends[i].Out - ends[i - 1].Out) / (ends[i + 1].Out - ends[i].Out))) / 4f;
            time += (ends[i].At - ends[i - 1].At) / 4f;
        }
        return (gone / MathF.Sqrt(MathF.PI * MathF.PI + gone * gone), 2f * time);
    }

    public static void Run(Action<string, bool, string> check)
    {
        foreach (float load in new[] { 0f, 4536f })
        {
            var game = Nod(load, 0.01f, 1f);
            var fine = Nod(load, 0.001f, 1f);
            var hard = Nod(load, 0.0005f, 30f);
            check($"giving tyres: the trailer nods on as long as spring and tyre ask for, not longer because of the step, {load:0} kg", MathF.Abs(game.Damping / fine.Damping - 1f) < 0.1f && game.Damping < 0.85f * hard.Damping,
                $"damped by {game.Damping:0.000} of critical, {game.Period:0.00} s from nod to nod; with a tenth of the step {fine.Damping:0.000}, {fine.Period:0.00} s; on tyres thirty times as stiff {hard.Damping:0.000}, {hard.Period:0.00} s");
        }
    }
}
