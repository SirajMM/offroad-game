using System;
using System.Linq;
using Offroad;
using Offroad.Core;

/// <summary>
/// Tyres that bend to the side and are kneaded (A9), <see cref="BendingTyre"/>, on trial: docs/plans/bending-tyres.md. Held against a 16.00 R20 off-road tyre measured at the University of Pretoria and against the rolling
/// resistance of two truck tyres, and the tipping worked out with <see cref="AxlesByHand"/>. The part "bending-axles-weights" holds the game against that.
/// </summary>
internal static class BendingSideTests
{
    private static readonly VehicleSpec Truck = VehicleTests.Heavy;
    private static readonly float Usual = Truck.DesignMass * Mathx.Gravity / 6f;
    private static readonly float[] Airs = { 3.2f, 2.4f, 1f };

    private static TyreConfig Tyre(float bar) { TyreConfig c = Truck.Tyre.Copy(); c.Pressure = bar; return c; }

    public static void Run(Action<string, bool, string> check)
    {
        Rolls(check);
        Measured(check);
        Side(check);
        Tips(check);
        Costs();
    }

    private static void Rolls(Action<string, bool, string> check)
    {
        // Two truck tyres on a drum: load N and loss N, before and after, at constant pressure.
        var loads = new[] { (1f, 1.17f, 1.16f), (1f, 1.33f, 1.32f), (1f, 3f, 2.95f), (1f, 4f, 4.07f) };
        float Lost(float load, float bar, Surface on) => BendingTyre.RollingTorque(Tyre(bar), new Wheel { Grounded = true, Load = load, Surface = on }) / Truck.Tyre.Radius;
        float worst = loads.Max(m => MathF.Abs(Lost(Usual * m.Item2, 1f, On.Asphalt) / Lost(Usual, 1f, On.Asphalt) / m.Item3 - 1f));
        // The rule this plan had before: what is lost for each kilo goes with how far it is pressed in for each metre of footprint, and that with the root of the load.
        float before = loads.Max(m => MathF.Abs(m.Item2 * MathF.Sqrt(m.Item2) / m.Item3 - 1f));
        check("bending tyre: it loses as much more under more load as two measured truck tyres", worst < 0.03f && before > 0.5f, $"at most {worst * 100f:0.0} % off; the rule the plan had is up to {before * 100f:0} % off at four times the load");

        float More(float bar) => (BendingTyre.Loses + BendingTyre.Kneaded(bar)) / BendingTyre.Loses;
        float power = MathF.Log(More(1.6f)) / MathF.Log(TyreConfig.RoadPressure / 1.6f);
        check("bending tyre: with less air it loses more, by the power of the pressure that was measured", power > 0.4968f && power < 0.5326f, $"power {power:0.00}, measured 0.50 and 0.53; a fifth less air {(MathF.Pow(1.25f, power) - 1f) * 100f:0} % more");
        string told = string.Join("; ", Airs.Select(bar => $"{bar} bar: {Lost(Usual, bar, On.Asphalt) / Usual:0.0000}, today {TyreModel.RollingTorque(Tyre(bar), new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt }) / Truck.Tyre.Radius / Usual:0.0000}"));
        bool road = Lost(Usual, TyreConfig.RoadPressure, On.Asphalt) == TyreModel.RollingTorque(Tyre(TyreConfig.RoadPressure), new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt }) / Truck.Tyre.Radius;
        check("bending tyre: at road pressure it rolls as today, and a tyre without air loses no endless amount", road && BendingTyre.Kneaded(0f) == BendingTyre.Kneaded(1f), "share of the load on asphalt: " + told);
    }

    private static void Measured(Action<string, bool, string> check)
    {
        // Rubber on glass, m², at 100 and at 300 kPa under 39.2 to 58.9 kN: below the 2.2 bar where the printed footprints end.
        float[] soft = { 0.104f, 0.111f, 0.121f, 0.124f, 0.124f }, hard = { 0.073f, 0.077f, 0.087f, 0.088f, 0.073f };
        float grown = Enumerable.Range(0, 5).Average(i => soft[i] / hard[i]), ours = TyreGive.Footprint(Tyre(1f), Usual) / TyreGive.Footprint(Tyre(3f), Usual);
        check("bending tyre: at 1 bar the footprint has grown, but less than that of a measured off-road tyre", ours > 1f && ours < grown && ours > 0.85f * grown, $"from 3 to 1 bar {ours:0.00} times as large, measured {grown:0.00}");
        // That tyre pressed on a plate, N at mm; ours is a little smaller, so only how much softer it gets is compared. Nothing is asked of it: it shows what the line of the trial does not know.
        static float At(float[] force, float newtons) { int i = 1; while (force[i] < newtons) i++; return 10f * (i - 1 + (newtons - force[i - 1]) / (force[i] - force[i - 1])); }
        float[] one = { 0, 1905, 4716, 7221, 9947, 13415, 17673, 21582, 25616 }, three = { 0, 3496, 9445, 15559, 21968, 29011, 37581, 45717, 54191 };
        Console.WriteLine($"BENDING pressed in by {Usual / 1000f:0.0} kN at 3 and 1 bar: measured {At(three, Usual):0} and {At(one, Usual):0} mm, the trial {TyreGive.Flattening(3f) * 1000f:0} and {TyreGive.Flattening(1f) * 1000f:0} mm");
    }

    private static void Side(Action<string, bool, string> check)
    {
        check("bending tyre: pulled aside it is as stiff as the one that was measured", MathF.Abs(BendingTyre.SideRate(3f) / 223100f - 1f) < 1e-5f, string.Join(", ", Airs.Select(b => $"{b} bar {BendingTyre.SideRate(b) / 1000f:0} kN/m")) + $"; today {Truck.Tyre.Stiffness / 1000f:0} at any");

        // Standing, holding, and rolling through a long bend.
        bool alike = true, same = true;
        float longest = 0f;
        foreach (float bar in Airs)
        {
            TyreConfig c = Tyre(bar);
            var w = new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt };
            BendingTyre.Hold(c, w, 3000f, -5000f);
            var held = BendingTyre.Standing(c, w);
            alike &= MathF.Abs(held.Long - 3000f) < 1f && MathF.Abs(held.Lat + 5000f) < 1f && MathF.Abs(w.Stretch.Lat * BendingTyre.SideRate(bar) + 5000f) < 1f;
            BendingTyre.Step(c, w, 0.0025f); // nothing moves: the same force as at rest
            alike &= MathF.Abs(w.StepLat + 5000f) < 1f && MathF.Abs(w.StepLong - 3000f) < 1f;
            BendingTyre.Hold(c, w, 0f, 10f * Usual);
            alike &= BendingTyre.Standing(c, w).Lat <= On.Asphalt.Grip * Usual * 1.0001f;

            Wheel a = new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt, VelLong = 10f, VelLat = -0.1f, AngularSpeed = 10f / c.Radius }, b = new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt, VelLong = 10f, VelLat = -0.1f, AngularSpeed = 10f / c.Radius };
            for (int i = 0; i < 4000; i++) { TyreModel.Step(c, a, 0.0025f); BendingTyre.Step(c, b, 0.0025f); }
            longest = MathF.Max(longest, MathF.Abs(b.StepLat / a.StepLat - 1f));
            // In the air it lets go.
            b.Grounded = false;
            BendingTyre.Step(c, b, 0.0025f);
            same &= b.StepLat == 0f && b.Stretch == (0f, 0f, 0f);
        }
        check("bending tyre: a standing wheel gives what it is held with, no more than its grip, and nothing in the air", alike && same, "");
        check("bending tyre: in a long bend it holds as much at the same slip as today", longest < 0.01f, $"at most {longest * 100f:0.00} % apart");

        // One that has lost its air, as the trial of damage makes it: no pressure, a softer tread.
        TyreConfig flat = Tyre(0f);
        flat.Stiffness *= 0.4f;
        flat.Kneading = 0.1f;
        var burst = new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt, VelLong = 5f, VelLat = 0.5f, AngularSpeed = 5f / flat.Radius };
        for (int i = 0; i < 4000; i++) BendingTyre.Step(flat, burst, 0.0025f);
        float drags = BendingTyre.RollingTorque(flat, burst) / flat.Radius / Usual;
        check("bending tyre: a tyre without air holds and drags by sane amounts", burst.StepLat < 0f && burst.StepLat > -Usual && MathF.Abs(burst.Stretch.Lat) < 0.2f && drags > 0.1f && drags < 0.13f, $"{-burst.StepLat / 1000f:0.0} kN at a slip of 0.1, {-burst.Stretch.Lat * 1000f:0} mm aside, {drags:0.000} of its load to roll it");

        // The whole truck held by six of them, 100 steps a second, four parts each: pushed aside it comes to rest, whatever the stiffness in question.
        string told = "";
        bool rests = true;
        foreach (float bar in Airs)
        {
            TyreConfig c = Tyre(bar);
            float v = 0.3f, widest = 0f, x = 0f, late = 0f;
            var w = new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt };
            for (int i = 0; i < 1000; i++)
            {
                w.VelLat = v;
                float push = 0f;
                for (int s = 0; s < 4; s++) { BendingTyre.Step(c, w, 0.0025f); push += w.StepLat / 4f; }
                v += 6f * push / Truck.DesignMass * 0.01f;
                x += v * 0.01f;
                widest = MathF.Max(widest, MathF.Abs(x));
                if (i > 500) late = MathF.Max(late, MathF.Abs(v));
            }
            rests &= late < 0.001f && widest < 0.05f;
            told += $"{bar} bar: {widest * 1000f:0} mm aside, after 5 s at most {late * 1000f:0.00} mm/s; ";
        }
        check("bending tyre: a truck pushed aside comes to rest on them at 100 steps a second", rests, told);
    }

    private static void Tips(Action<string, bool, string> check)
    {
        SuspensionConfig standard = SuspensionPreset.All[0].Suspension;
        Cargo[] all = new[] { new Cargo { Name = "Empty" } }.Concat(UnityAsset.Read<CargoList>("Content/Cargo", "list").All).ToArray();
        // The stiffness worked out here once more, so that a mistake there does not agree with itself.
        static double Rate(double bar) => 223100.0 * (314.0 + 94.0 * bar) / (314.0 + 94.0 * 3.0);
        double least = 90.0, most = 0.0;
        foreach (Cargo c in all)
        {
            double stiff = new AxlesByHand(Truck, standard, c.Mass, c.Height).Tips(), bends = new AxlesByHand(Truck, standard, c.Mass, c.Height, false, null, Rate(3.2)).Tips();
            (least, most) = (Math.Min(least, stiff - bends), Math.Max(most, stiff - bends));
            Console.WriteLine($"BENDING {c.Name}, {c.Mass:0} kg: tips at {bends:0.0} degrees instead of {stiff:0.0}, {Math.Tan(bends * Math.PI / 180.0):0.000} g instead of {Math.Tan(stiff * Math.PI / 180.0):0.000}");
        }
        check("bending tyre: the truck tips sooner with every cargo, because the load moves aside", least > 0.3 && most < 8.0, $"{least:0.0} to {most:0.0} degrees");

        // By hand without springs: the lever is half the track less what the tyres give, height times slope is what turns it.
        VehicleSpec hard = Truck.Copy();
        hard.RollAssist = 0f;
        hard.Tyre.Width = 0.01f;
        var rigid = new SuspensionConfig { Travel = 0.45f, Frequency = 40f, AntiRoll = 0f };
        double height = Truck.Tyre.Radius + rigid.Travel - Truck.Axles[0].MountHeight + Truck.CentreOfMass.Y, half = Truck.Axles[0].TrackWidth * 0.5, rate = Rate(3.2), weight = Truck.KerbMass * (double)Mathx.Gravity, angle = 0.0;
        for (int i = 0; i < 50; i++) angle = Math.Atan((half - weight * Math.Sin(angle) / 3.0 / rate) / height); // on the three lower wheels
        double got = new AxlesByHand(hard, rigid, 0f, 0f, false, tilt => 1.0 + 19.0 * Math.Min(1.0, tilt / 0.2), rate).Tips() * Math.PI / 180.0;
        check("bending tyre: and without springs as width, height and stiffness say", Math.Abs(Math.Tan(got) / Math.Tan(angle) - 1.0) < 0.03, $"{Math.Tan(got):0.000} and {Math.Tan(angle):0.000} g");

        // What is not known: how soft the side gets at 1 bar. From as soft as the measured tyre gets up and down to no softer than at 3 bar.
        string told = "";
        foreach (Cargo c in new[] { all[0], all.OrderByDescending(a => a.Mass * a.Height).First() })
        {
            double At(double k) => new AxlesByHand(Truck, standard, c.Mass, c.Height, false, null, k).Tips();
            double load = (Truck.KerbMass + c.Mass) * Mathx.Gravity / 6.0;
            told += $"{c.Name}: " + string.Join(", ", new[] { 104000.0, Rate(1.0), 223100.0 }.Select(k => $"{k / 1000.0:0} kN/m tips at {At(k):0.0}, {0.3 * load / k * 1000.0:0} mm aside at 0.3 g")) + "; ";
        }
        Console.WriteLine("BENDING range at 1 bar, springs and height of the tyre as at road pressure: " + told);
    }

    /// <summary>What the two ways cost, side by side in turns; only to be read, other programs disturb it.</summary>
    private static void Costs()
    {
        TyreConfig c = Tyre(2.4f);
        var w = new Wheel { Grounded = true, Load = Usual, Surface = On.Asphalt, VelLong = 10f, VelLat = 0.05f, AngularSpeed = 10f / c.Radius };
        double[] best = { 1e9, 1e9 };
        float sum = 0f;
        for (int round = 0; round < 40; round++)
        {
            int way = round % 2;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int i = 0; i < 20000; i++)
            {
                if (way == 0) { TyreModel.Step(c, w, 0.0025f); sum += TyreModel.RollingTorque(c, w); }
                else { BendingTyre.Step(c, w, 0.0025f); sum += BendingTyre.RollingTorque(c, w); }
            }
            best[way] = Math.Min(best[way], (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1e9 / System.Diagnostics.Stopwatch.Frequency / 20000);
        }
        Console.WriteLine($"BENDING cost of one tyre in one part of a step: {best[0]:0} ns today, {best[1]:0} ns bending; of a physics step, six wheels in four parts, {24 * best[0] / 1000.0:0.00} and {24 * best[1] / 1000.0:0.00} µs{(float.IsNaN(sum) ? "!" : "")}");
    }
}
