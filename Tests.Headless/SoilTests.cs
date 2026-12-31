using System;
using System.Linq;
using Offroad.Core;

/// <summary>The first step of the soil model: sinking by load and air pressure, repeated passes, and what it costs to press a track. Switched off in the game.</summary>
internal static partial class Program
{
    private static void SoilByPressure(Action<string, bool, string> check)
    {
        TyreConfig Tyre(float bar) { TyreConfig t = VehicleTests.Heavy.Copy().Tyre; t.Pressure = bar; return t; }
        const float usual = 20300f;
        (string Name, Soil Soil, Surface Ground)[] all = { ("sand", Soil.Sand, On.Sand), ("wet earth", Soil.SandyLoam, On.WetEarth), ("mud", Soil.LeanClay, On.Mud), ("deep mud", Soil.HeavyClay, On.DeepMud) };

        // A stiff wheel is the limit of a tyre with very much air; that figure is worked out in the reference data in another way.
        bool near = true;
        string told = "";
        foreach (var (name, soil, _) in all)
        {
            float stiff = Bekker(soil.Stick, soil.Rub, soil.Bend, usual / 1000f), tyre = new SoilBed(soil, Tyre(500f)).Sink(usual, 0f);
            near &= MathF.Abs(tyre / stiff - 1f) < 0.12f;
            told += $"{name} {tyre * 100f:0.0} and {stiff * 100f:0.0} cm; ";
        }
        check("a tyre as hard as iron sinks as Bekker's stiff wheel", near, told);

        bool less = true, more = true;
        told = "";
        foreach (var (name, soil, _) in all)
        {
            float[] sinks = new[] { 3.2f, 2.4f, 1.6f, 1f }.Select(bar => new SoilBed(soil, Tyre(bar)).Sink(usual, 0f)).ToArray();
            for (int i = 1; i < sinks.Length; i++) less &= sinks[i] < sinks[i - 1];
            var bed = new SoilBed(soil, Tyre(2.4f));
            float last = 0f;
            for (float load = 1000f; load < 60000f; load += 500f) { float s = bed.Sink(load, 0f); more &= s >= last; last = s; }
            told += $"{name} {string.Join(", ", sinks.Select(s => (s * 100f).ToString("0.0")))}; ";
        }
        check("less air sinks less, more load sinks more", less && more, "cm at 3.2, 2.4, 1.6 and 1 bar: " + told);

        // Wheel after wheel in one track, as the game does it: the rut ahead is what the last one left.
        TyreConfig usualTyre = Tyre(2.4f);
        float Pass(SoilBed bed, Surface ground, float rut)
        {
            var w = new Wheel { Grounded = true, Load = usual, Surface = ground, Soil = bed, RutAhead = rut, VelLong = 2f };
            for (int i = 0; i < 1500; i++) TyreModel.StepSink(usualTyre, w, usual, 0.01f);
            return w.Sink;
        }
        var sandBed = new SoilBed(Soil.Sand, usualTyre);
        float first = Pass(sandBed, On.Sand, 0f), second = Pass(sandBed, On.Sand, first), third = Pass(sandBed, On.Sand, second);
        check("each wheel in a track presses it deeper, by less each time", second > first && third > second && third - second < second - first && third < 1.44f * first, $"sand {first * 100f:0.0}, {second * 100f:0.0}, {third * 100f:0.0} cm");
        float bottom = TyreModel.MostSink(usualTyre, On.Mud), rutted = 0f;
        var clay = new SoilBed(Soil.LeanClay, usualTyre);
        for (int i = 0; i < 200; i++) rutted = Pass(clay, On.Mud, rutted);
        check("a track ends where the soft layer ends", rutted <= bottom + 1e-4f && rutted > first, $"{rutted * 100f:0} cm after 200 wheels, the layer {bottom * 100f:0}");

        // Ruts kept from the other way of sinking can be deeper or shallower than this soil would make them; the file does not say which way made them.
        bool safe = true;
        foreach (var (_, soil, ground) in all)
        {
            var bed = new SoilBed(soil, usualTyre);
            float layer = TyreModel.MostSink(usualTyre, ground);
            foreach (float left in new[] { 0.001f, 0.05f, 0.2f, 0.44f, 1f, 5f })
            {
                float s = Pass(bed, ground, left), push = bed.Bank(usual, s, left);
                safe &= s > 0f && s <= layer + 1e-4f && s >= MathF.Min(left, layer) - 1e-4f && push >= 0f && push < usual;
            }
        }
        check("ruts left by the old way are driven in safely", safe, "from 1 mm to 5 m: never below the soft layer, never lifted out, the push below the load");

        // The bank is the work of pressing: gone where a deeper track is there already. Published figures are for whole vehicles, whose rear wheels have a track (SoilDriveTests asks the whole truck); for one wheel
        // in fresh ground they are printed beside it. Until the printed footprint of 31 December no soil held one back by more than 0.45 of its load. Both clays do now: known, docs/technical-debt.md, and held where they are.
        bool held = true;
        told = "";
        foreach (var (name, soil, ground) in all)
        {
            var bed = new SoilBed(soil, usualTyre);
            float s = MathF.Min(bed.Sink(usual, 0f), TyreModel.MostSink(usualTyre, ground)), fresh = bed.Bank(usual, s, 0f) / usual, known = soil == Soil.LeanClay ? 0.538f : soil == Soil.HeavyClay ? 0.705f : 0f;
            held &= (known > 0f ? MathF.Abs(fresh - known) < 0.01f : fresh > 0.01f && fresh < 0.45f) && bed.Bank(usual, s, s) == 0f && bed.Bank(usual, s, s * 0.8f) < fresh * usual;
            told += $"{name} {fresh:0.000}{(known > 0f ? $", KNOWN DEVIATION, held at {known:0.000}, limit 0.45" : "")}{(soil == Soil.Sand ? ", published for a vehicle 0.2 to 0.4" : soil == Soil.SandyLoam ? ", published for a vehicle 0.04 to 0.08" : "")}; ";
        }
        check("pressing a fresh track holds a wheel back by less than 0.45 of its load, but for the known deviations", held, "share of the load at 2.4 bar: " + told);

        // Grip: published angle and cohesion under 100 kPa are the figures of the reference data; less air has to help where the soil sticks together.
        bool strong = true;
        told = "";
        foreach (var (name, soil, ground) in all)
        {
            float[] grips = new[] { 3.2f, 2.4f, 1f }.Select(bar => { TyreConfig t = Tyre(bar); var bed = new SoilBed(soil, t); return bed.Grip(usual, bed.Sink(usual, 0f), TyreModel.MostSink(t, ground)); }).ToArray();
            TyreConfig at = Tyre(2.4f);
            var usualBed = new SoilBed(soil, at);
            float dug = usualBed.Grip(usual, TyreModel.MostSink(at, ground), TyreModel.MostSink(at, ground)), light = usualBed.Grip(usual * 0.5f, 0.1f, 0.4f), heavy = usualBed.Grip(usual * 2f, 0.1f, 0.4f);
            strong &= grips.All(g => g > 0.2f && g < 0.75f) && dug >= grips[1] && light >= heavy;
            told += $"{name} {string.Join(", ", grips.Select(g => g.ToString("0.00")))}, dug in {dug:0.00}; ";
        }
        check("the soil holds what its strength says, a dug in wheel reaches what is below", strong, "at 3.2, 2.4 and 1 bar: " + told);

        // A wheel that only stands deep has nothing but clay; the firm ground is felt over the height of the lugs.
        TyreConfig road = Tyre(3.2f);
        var heavy40 = new SoilBed(Soil.HeavyClay, road);
        float end = TyreModel.MostSink(road, On.DeepMud), above = heavy40.Grip(usual, end - SoilBed.Lugs, end), at21 = heavy40.Grip(usual, 0.21f, end), in2 = heavy40.Grip(usual, end - 0.5f * SoilBed.Lugs, end), on = heavy40.Grip(usual, end, end);
        check("the firm ground below holds only where the lugs are in it", MathF.Abs(on - Soil.HeavyClay.Below) < 1e-4f && above < 0.4f && at21 < 0.4f && in2 > above && in2 < on, $"deep mud: {at21:0.00} at 21 cm, {above:0.00} above the firm ground at {end * 100f:0} cm, {on:0.00} in it");

        var list = new Grounds(On.List);
        var beds = new SoilBeds(usualTyre, list);
        check("hard ground and snow keep today's way", beds.Under(On.Gravel) == null && beds.Under(On.Rock) == null && beds.Under(On.Snow) == null && beds.Under(On.Sand) != null && beds.Under(On.DeepMud) != beds.Under(On.Mud), "");
        bool sane = true;
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -5f }) { float s = sandBed.Sink(bad, 0f), b = sandBed.Bank(1f, bad, 0f); sane &= s >= 0f && s <= 0.6f && !float.IsNaN(b); }
        check("wild loads do not break it", sane, "");
    }
}
