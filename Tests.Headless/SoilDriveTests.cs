using System;
using System.Linq;
using Offroad.Core;

/// <summary>
/// The truck in measured soils, a slice of it without Unity: six wheels under a body free to go up and down, to nod and to roll, driven by its own engine through the tracks of its own front wheels. A tyre that
/// presses less on each bit of ground has to sink less, while driving too and not only on paper: docs/plans/soil-pressure.md.
/// </summary>
internal static class SoilDriveTests
{
    /// <summary>Mean depth of all wheels, m; how far the push of all wheels jumps to and fro with every step, N; m driven; what holds the whole truck back on average, as a share of its weight; each wheel on average and at the end, m.</summary>
    private struct Trip { public float Sink, Jumps, Far, Drag; public float[] Each, End; }

    private const float Dt = 0.01f, Cell = 0.05f;
    private const string Stays = "deep mud with today's; deep mud with 395/85; deep mud with a quarter wider; ";

    /// <param name="high">Radius and width of the tyre, as a share of the usual ones.</param>
    /// <param name="tow">Pulled at this speed, m/s, with wheels that roll free; 0: it drives itself as the script on the roads does.</param>
    /// <param name="together">As the game does it in measured soils since 31 December; without, as before.</param>
    private static Trip Go(Surface ground, Soil soil, float high, float wide, float bar, float load, float tow, bool together)
    {
        VehicleSpec v = VehicleTests.Heavy;
        SuspensionConfig s = SuspensionPreset.All[3].Suspension;
        TyreConfig tyre = v.Tyre.Copy();
        tyre.Radius *= high;
        tyre.Width *= wide;
        tyre.Pressure = bar;
        var bed = new SoilBed(soil, tyre);
        float mass = v.KerbMass + load, sprung = v.DesignMass / 6f, usual = v.KerbMass / 6f * Mathx.Gravity;
        float along = (v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * load) / mass;
        float overRoll = mass * (2.4f * 2.4f + 1.8f * 1.8f) / 12f, overNod = mass * (7.6f * 7.6f + 1.8f * 1.8f) / 12f; // of a box as large as the truck
        Wheel[] wheels = Enumerable.Range(0, 6).Select(_ => new Wheel { Surface = ground, Soil = bed }).ToArray();
        var engine = new Powertrain(v.Powertrain.Copy(), tyre, Array.ConvertAll(v.Axles, a => a.Drive));
        float[] pushed = new float[6], spring = new float[6], still = new float[6], answer = new float[6], sank = new float[6];
        float height = s.Travel - v.Axles[0].MountHeight + tyre.Radius - 0.05f, rise = 0f, lean = 0f, rolls = 0f, nod = 0f, nods = 0f, x = 10f, speed = 0f, last = 0f, before = 0f;
        float[][] track = { new float[2000], new float[2000] };
        float X(int i) => v.Axles[i / 2].TrackWidth * (i % 2 == 0 ? -0.5f : 0.5f);
        float Z(int i) => v.Axles[i / 2].Z - along;
        double depth = 0, jumps = 0, drag = 0;
        var each = new double[6];
        int counted = 0;
        for (int step = 0; step < 6400 && x < 56f; step++)
        {
            bool stands = step < 400;
            for (int i = 0; i < 6; i++)
            {
                Wheel w = wheels[i];
                float was = pushed[i], drop = height + v.Axles[i / 2].MountHeight + X(i) * lean + Z(i) * nod - tyre.Radius + w.Sink;
                w.Grounded = drop < s.Travel;
                pushed[i] = Math.Clamp(s.Travel - drop, 0f, s.Travel * 1.3f);
                float moves = step == 0 ? 0f : (pushed[i] - was) / Dt, alone = moves + sank[i] / Dt;
                spring[i] = w.Grounded ? SuspensionModel.Force(s, sprung, pushed[i], moves) : 0f;
                still[i] = w.Grounded ? SuspensionModel.Force(s, sprung, pushed[i], alone) : 0f;
                answer[i] = SuspensionModel.Answer(s, sprung, pushed[i], alone, Dt);
                float at = (x + Z(i) + tyre.Radius + 0.15f) / Cell;
                w.RutAhead = Mathx.Lerp(track[i % 2][(int)at], track[i % 2][(int)at + 1], at - (int)at);
            }
            for (int i = 0; i < 6; i++)
            {
                Wheel w = wheels[i];
                w.Load = w.Grounded ? spring[i] : 0f;
                float sink = w.Sink;
                if (together && w.Grounded) SoilSinking.Step(tyre, w, Dt, still[i], answer[i]);
                else TyreModel.StepSink(tyre, w, usual, Dt);
                sank[i] = w.Sink - sink;
                if (tow > 0f) speed = stands ? 0f : tow;
                w.VelLong = speed;
            }
            if (tow > 0f) FreeWheels.Step(tyre, wheels, 0f, Dt, v.Powertrain.Substeps);
            else engine.Step(wheels, stands ? new DriverInput { Handbrake = true } : new DriverInput { Drive = Mathx.Clamp((4.5f - speed) * 0.9f, speed > 1.5f ? -0.6f : 0f, 1f), AllWheelDrive = true }, speed, Dt);
            float up = 0f, turns = 0f, dips = 0f, push = 0f;
            for (int i = 0; i < 6; i++)
            {
                Wheel w = wheels[i];
                up += w.Load;
                turns += w.Load * X(i);
                dips += w.Load * Z(i);
                push += w.ForceLong;
            }
            rise += (up / mass - Mathx.Gravity) * Dt;
            rolls += turns / overRoll * Dt;
            nods += dips / overNod * Dt;
            height += rise * Dt;
            lean += rolls * Dt;
            nod += nods * Dt;
            if (!(tow > 0f)) speed += push / mass * Dt;
            x += speed * Dt;
            for (int i = 0; i < 6; i++)
            {
                if (!wheels[i].Grounded || wheels[i].Sink < 0.002f) continue;
                float r = tyre.Radius, sink = wheels[i].Sink, half = MathF.Sqrt(2f * r * sink - sink * sink), hub = x + Z(i);
                for (int k = (int)((hub - half) / Cell) + 1; k * Cell < hub + half; k++)
                {
                    float off = k * Cell - hub;
                    track[i % 2][k] = MathF.Max(track[i % 2][k], sink - (r - MathF.Sqrt(r * r - off * off)));
                }
            }
            float jump = (up - 2f * last + before) * 0.25f;
            (before, last) = (last, up);
            if (stands) continue;
            counted++;
            jumps += jump * jump;
            drag -= push;
            for (int i = 0; i < 6; i++) each[i] += wheels[i].Sink;
            depth += wheels.Average(w => w.Sink);
        }
        return new Trip { Sink = (float)(depth / counted), Jumps = (float)Math.Sqrt(jumps / counted), Far = x - 10f, Drag = (float)(drag / counted) / (mass * Mathx.Gravity), Each = each.Select(d => (float)(d / counted)).ToArray(), End = wheels.Select(w => w.Sink).ToArray() };
    }

    public static void Run(Action<string, bool, string> check)
    {
        (string Name, Soil Soil, Surface On)[] all = { ("sand", Soil.Sand, On.Sand), ("wet earth", Soil.SandyLoam, On.WetEarth), ("mud", Soil.LeanClay, On.Mud), ("deep mud", Soil.HeavyClay, On.DeepMud) };
        float[] wides = { 1f, 1.1f, 1.25f, 1.5f, 2f }, highs = { 0.9f, 1f, 1.07f, 1.2f }, bars = { 1f, 1.4f, 2.4f, 3.2f };

        // The bed alone. Published pressures under a tyre all fall with its width and with its diameter.
        int wrong = 0, asked = 0;
        float Bed(Soil soil, float high, float wide, float bar, float load)
        {
            TyreConfig t = VehicleTests.Heavy.Tyre.Copy();
            (t.Radius, t.Width, t.Pressure) = (t.Radius * high, t.Width * wide, bar);
            return new SoilBed(soil, t).Sink(load, 0f);
        }
        foreach (var (_, soil, _) in all)
            foreach (float bar in bars)
                for (float load = 5000f; load < 40000f; load += 5000f)
                {
                    float[] w = wides.Select(b => Bed(soil, 1f, b, bar, load)).ToArray(), h = highs.Select(r => Bed(soil, r, 1f, bar, load)).ToArray();
                    for (int i = 1; i < w.Length; i++, asked++) if (!(w[i] < w[i - 1] || w[i - 1] >= 0.6f)) wrong++;
                    for (int i = 1; i < h.Length; i++, asked++) if (!(h[i] < h[i - 1] || h[i - 1] >= 0.6f)) wrong++;
                }
        check("a wider tyre and a higher one sink less in every soil, at every load and pressure", wrong == 0, $"{wrong} of {asked} the wrong way round");
        check("395/85 R20 is higher and a little narrower than today's, and sinks a little less", Bed(Soil.HeavyClay, 1.0691f, 0.9716f, 1f, 20300f) < Bed(Soil.HeavyClay, 1f, 1f, 1f, 20300f),
            $"{Bed(Soil.HeavyClay, 1f, 1f, 1f, 20300f) * 100f:0.0} and {Bed(Soil.HeavyClay, 1.0691f, 0.9716f, 1f, 20300f) * 100f:0.0} cm in deep mud at 1 bar");

        // One step: the same rule as before when the spring does not answer, and an end that fits its own load when it does.
        float apart = 0f, misses = 0f;
        int loose = 0;
        TyreConfig usual = VehicleTests.Heavy.Tyre.Copy();
        usual.Pressure = 1f;
        foreach (var (_, soil, on) in all)
            foreach (float sink in new[] { 0f, 0.05f, 0.15f, 0.3f, 0.48f })
                foreach (float rut in new[] { 0f, 0.1f, 0.3f })
                    foreach (float speed in new[] { 0f, 1f, 8f })
                        foreach (float load in new[] { 0f, 8000f, 20000f, 60000f })
                        {
                            Wheel Make() => new Wheel { Grounded = true, Surface = on, Soil = new SoilBed(soil, usual), Sink = sink, RutAhead = rut, VelLong = speed, SlipSpeed = 0.5f, Load = load };
                            Wheel a = Make(), b = Make(), c = Make(), d = Make();
                            TyreModel.StepSink(usual, a, 20000f, Dt);
                            SoilSinking.Step(usual, b, Dt, load, 0f);
                            apart = MathF.Max(apart, MathF.Abs(a.Sink - b.Sink));
                            const float answers = 3e6f;
                            SoilSinking.Step(usual, c, Dt, load, answers);
                            d.Load = load - answers * (c.Sink - sink);
                            TyreModel.StepSink(usual, d, 20000f, Dt);
                            // One that sinks until nothing presses it stops there: without a load the rule knows no track, with the least one it follows it.
                            if (MathF.Abs(d.Load) > 10f) misses = MathF.Max(misses, MathF.Abs(d.Sink - c.Sink));
                            else loose++;
                        }
        check("sinking together with the spring is the same rule, and ends where its own load puts it", apart == 0f && misses < 1e-5f && loose < 200, $"without a spring {apart * 1e6f:0} µm apart, with one {misses * 1e6f:0.0} µm; {loose} of 720 end without a load");

        // Pulled through its own tracks. Before, the damper answered a step late.
        // A wheel that has dug down to the end of the soft layer stands on what is below, and that lies deeper for a higher tyre (TyreModel.MostSink). Of such a wheel it is asked that it does stand there, to a
        // tenth of a millimetre; of every other one, that it sinks less where it presses less.
        wrong = asked = 0;
        int stood = 0, sank = 0;
        float worst = 0f, late = 0f;
        string told = "";
        foreach (var (name, soil, on) in all)
            foreach (float speed in new[] { 1f, 2.5f, 4.5f })
                foreach (float load in new[] { 0f, 2905f, 4600f })
                    foreach (float bar in new[] { 1f, 2.4f })
                    {
                        Trip Tyre(float high, float wide, float air, float on2) => Go(on, soil, high, wide, air, on2, speed, true);
                        Trip today = Tyre(1f, 1f, bar, load);
                        Trip[] less = { Tyre(1.0691f, 0.9716f, bar, load), Tyre(1f, 1.25f, bar, load) };
                        TyreConfig its = VehicleTests.Heavy.Tyre.Copy();
                        its.Pressure = bar;
                        float end = TyreModel.MostSink(its, on);
                        foreach (Trip t in less.Append(today)) worst = MathF.Max(worst, t.Jumps);
                        Trip heavier = Tyre(1f, 1f, bar, load + 1000f), harder = Tyre(1f, 1f, 2.4f, load);
                        bool right = true;
                        for (int i = 0; i < 6; i++)
                        {
                            if (MathF.Abs(today.End[i] - end) < 1e-4f) { stood++; continue; }
                            sank++;
                            right &= less.All(t => t.Each[i] <= today.Each[i] + 1e-4f) && heavier.Each[i] >= today.Each[i] - 1e-4f && (bar > 1f || harder.Each[i] >= today.Each[i] - 1e-4f);
                        }
                        asked++;
                        if (!right) { wrong++; told += $"; {name} {speed} m/s {load} kg {bar} bar"; }
                        late = MathF.Max(late, Go(on, soil, 1f, 1f, bar, load, speed, false).Jumps);
                    }
        check("pulled through its own tracks every wheel that has not reached the firm ground sinks less with a wider or higher tyre, less load or less air", wrong == 0, $"{wrong} of {asked} drives the wrong way round{told}; {sank} wheels asked, {stood} stand on the firm ground to a tenth of a millimetre");
        check("no wheel jumps with every step, as they did", worst < 500f && late > 10000f, $"the push of all wheels up to {worst / 1000f:0.00} kN to and fro, before {late / 1000f:0}");

        // Driving off from where it stands, 1 bar and 2.9 t of logs, without the lock. The drive that showed the wrong order was the one in deep mud; with the printed footprint the truck does not get away there any
        // more. In the game, where it arrives rolling and has low range and the lock, it does: docs/plans/soil-pressure.md.
        // Which these are is held by name: a case more or a case less has to be seen.
        bool order = true;
        told = "";
        string stays = "";
        foreach (var (name, soil, on) in all)
        {
            var tyres = new[] { ("today's", 1f, 1f), ("395/85", 1.0691f, 0.9716f), ("a quarter wider", 1f, 1.25f) };
            Trip[] trips = tyres.Select(t => Go(on, soil, t.Item2, t.Item3, 1f, 2905f, 0f, true)).ToArray();
            for (int i = 0; i < 3; i++)
            {
                if (trips[i].Far < 45f) stays += $"{name} with {tyres[i].Item1}; ";
                if (i > 0 && trips[0].Far > 45f && trips[i].Far > 45f) order &= trips[i].Sink <= trips[0].Sink + 1e-4f;
                told += $"{name} {tyres[i].Item1} {trips[i].Sink * 100f:0.0} cm, {trips[i].Far:0.0} m; ";
            }
        }
        check("driving off at 1 bar without the lock the truck stays in deep mud, with these tyres, and nowhere else", stays == Stays, stays);
        check("driving off at 1 bar the order is right wherever it gets away", order, told);

        // What holds the whole truck back, empty and towed at 1.5 m/s with 2.4 bar, against what is published for a vehicle: docs/reference-data.md, "Rolling". What lies outside is known, stands in
        // docs/technical-debt.md and is held where it is: it may neither move nor come inside unseen.
        bool held = true;
        told = "";
        foreach (var (name, soil, on) in all)
        {
            (float low, float high, float known) = soil == Soil.Sand ? (0.2f, 0.4f, 0f) : soil == Soil.SandyLoam ? (0.04f, 0.08f, 0.106f) : (0.1f, 0.35f, soil == Soil.HeavyClay ? 0.445f : 0f);
            float drag = Go(on, soil, 1f, 1f, 2.4f, 0f, 1.5f, true).Drag;
            bool inside = drag >= low && drag <= high;
            held &= known > 0f ? !inside && MathF.Abs(drag - known) < 0.005f : inside;
            told += $"{name} {drag:0.000}, published {low:0.00} to {high:0.00}{(soil.Below > 0f ? " (judgement)" : "")}{(known > 0f ? $", KNOWN DEVIATION, held at {known:0.000}" : "")}; ";
        }
        check("towed through soft ground the truck is held back as published, but for the known deviations", held, told);
    }
}
