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
        for (float t = 0f; t < 20f; t += dt) rig.Step();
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

    /// <summary>
    /// Set down along a road of 20 degrees with its brakes closed, nose up, on springs pressed as on the level: it leans back until the rocker is at its stop, and nods.
    /// </summary>
    /// <returns>How far its nose stands above the road in the end, degrees; by how many degrees it still nods from 1 to 4, 4 to 7 and 7 to 10 s; and how far its frame is at 7 s from where it was at 4 s, cm.</returns>
    private static (float Nose, float[] Nods, float Moved) Parked(float load, float dt, bool old, bool atHub)
    {
        (GivingCableTests.Rig.Old, GivingCableTests.Rig.AtHub) = (old, atHub);
        GivingCableTests.Rig rig = GivingCableTests.Rig.Trailer(load);
        rig.Dt = dt;
        rig.Park(20f * MathF.PI / 180f, TrailerSpec.Cargo(VehicleTests.Heavy.Tyre).RockerSwing);
        float[] least = { 9f, 9f, 9f }, most = { -9f, -9f, -9f };
        (float X, float Y) at = default, end = default;
        int steps = (int)MathF.Round(20f / dt), second = (int)MathF.Round(1f / dt);
        for (int i = 1; i <= steps; i++)
        {
            rig.Step();
            int part = i < second ? 3 : (i - second) / (3 * second);
            if (part < 3) (least[part], most[part]) = (MathF.Min(least[part], rig.Nod), MathF.Max(most[part], rig.Nod));
            if (i == 4 * second) at = rig.Origin;
            if (i == 7 * second) end = rig.Origin;
        }
        (GivingCableTests.Rig.Old, GivingCableTests.Rig.AtHub) = (false, false);
        return (rig.Nod * 180f / MathF.PI, most.Select((m, i) => (m - least[i]) * 180f / MathF.PI).ToArray(), 100f * MathF.Sqrt((end.X - at.X) * (end.X - at.X) + (end.Y - at.Y) * (end.Y - at.Y)));
    }

    public static void Table()
    {
        Console.WriteLine("parked on 20 degrees: trailer kg | step, ms | middles | the ground pushes along the springs | nose above the road, degrees | nods by, degrees, 1 to 4 s, 4 to 7, 7 to 10 | moved from 4 to 7 s, cm");
        foreach (float load in new[] { 0f, 4536f })
            foreach (float dt in new[] { 0.01f, 0.001f })
                foreach (var (old, hub) in new[] { (true, true), (false, true), (true, false), (false, false) })
                {
                    var p = Parked(load, dt, old, hub);
                    Console.WriteLine($"{load:0} | {dt * 1000f:0} | {(old ? "one" : "two")} | {(hub ? "at the hub" : "where the tyre touches")} | {p.Nose:0.0} | {string.Join(" ", p.Nods.Select(n => $"{n:0.00}"))} | {p.Moved:0.00}");
                }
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
        {
            var (game, fine, old, hub) = (Parked(4536f, 0.01f, false, false), Parked(4536f, 0.001f, false, false), Parked(4536f, 0.01f, true, false), Parked(4536f, 0.01f, false, true));
            bool good = true;
            for (int i = 0; i < 3; i++) good &= MathF.Abs(game.Nods[i] / fine.Nods[i] - 1f) < 0.1f && game.Nods[i] < 1.1f * old.Nods[i] && game.Nods[i] < 0.9f * hub.Nods[i];
            string Line((float Nose, float[] Nods, float Moved) p) => $"{p.Nods[0]:0.0} {p.Nods[1]:0.0} {p.Nods[2]:0.0}";
            check("giving tyres: the full trailer parked on 20 degrees nods on as it does with a tenth of the step, no longer than with one middle for two weights", good && game.Nose < hub.Nose,
                $"degrees from 1 to 4, 4 to 7 and 7 to 10 s: {Line(game)}, a tenth of the step {Line(fine)}, one middle {Line(old)}; nose {game.Nose:0.0} degrees above the road. If the ground pushed along the springs at the hub: {Line(hub)}, nose {hub.Nose:0.0}");
        }
    }
}
