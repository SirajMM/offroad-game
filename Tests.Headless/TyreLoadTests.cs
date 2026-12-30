using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>Grip that depends on load (roadmap A8). It is switched off in the game; here it is tried out, and its price is shown for the owner to decide on.</summary>
internal static partial class Program
{
    /// <summary>From the curve through measurements of truck tyres on dry concrete, docs/reference-data.md.</summary>
    private const float PublishedLoss = TyreModel.PublishedLoss;
    /// <summary>Load on one wheel of the loaded truck, N: the figures of the loaded truck were compared with published ones, so they shall stay where they are.</summary>
    private static readonly float LoadedWheel = VehicleTests.Heavy.DesignMass * Mathx.Gravity / 6f;

    private static Action<TyreConfig> SwitchOn(float reference) => t =>
    {
        t.LoadLoss = PublishedLoss;
        t.ReferenceLoad = reference;
    };

    /// <summary>The grip limit of a rolling wheel as it was before there was a loss with load, word for word.</summary>
    private static (float Long, float Lat) Before(TyreConfig c, Wheel w, float dt)
    {
        float slipLong = w.AngularSpeed * c.Radius - w.VelLong;
        float slipLat = -w.VelLat;
        float rollSpeed = MathF.Abs(w.AngularSpeed * c.Radius);
        float relax = 1f + rollSpeed * dt / c.RelaxationLength;
        (float along, float across, _) = w.Stretch;
        along = (along + slipLong * dt) / relax;
        across = (across + slipLat * dt) / relax;
        float damping = c.Damping / (1f + rollSpeed);
        float fx = c.Stiffness * along + damping * slipLong;
        float fy = c.Stiffness * across + damping * slipLat;
        float slip = MathF.Sqrt(slipLong * slipLong + slipLat * slipLat);
        float soft = w.Surface.SinkDepth > 0f ? 1f + 0.12f * c.Softness : 1f;
        float mu = w.Surface.Grip * soft * Mathx.Lerp(w.Surface.SlideRatio, 1f, MathF.Exp(-slip / c.SlideSpeed));
        float limit = mu * w.Load;
        float force = MathF.Sqrt(fx * fx + fy * fy);
        if (force > limit)
        {
            float scale = limit / force;
            fx *= scale;
            fy *= scale;
        }
        return (fx, fy);
    }

    private static Wheel AnyWheel(Random random, TyreConfig t)
    {
        float Between(float low, float high) => low + (high - low) * (float)random.NextDouble();
        Surface[] grounds = Array.ConvertAll(On.List.All, g => g.Surface);
        float speed = Between(-3f, 23f), slip = random.Next(2) == 0 ? 0.05f : 8f;
        return new Wheel
        {
            Grounded = true, Load = Between(50f, 120000f), Surface = grounds[random.Next(grounds.Length)], VelLong = speed, VelLat = Between(-slip, slip), AngularSpeed = (speed + Between(-slip, slip)) / t.Radius,
            Sink = Between(0f, 0.3f), RutAhead = Between(0f, 0.3f), Stretch = (Between(-0.1f, 0.1f), Between(-0.1f, 0.1f), Between(-0.1f, 0.1f)),
        };
    }

    /// <summary>Sideways slope at which the loaded wheels no longer hold the truck, as its tangent, while it still stands on all of them; 9 when it does not slide before it tips.</summary>
    private static float SlidingSideways(Surface surface, bool loaded, TyreConfig t)
    {
        VehicleSpec v = VehicleTests.Heavy;
        SuspensionConfig s = SuspensionPreset.All[0].Suspension;
        (float height, float along) = Balance.Centre(loaded);
        float half = v.Axles[0].TrackWidth * 0.5f, stiff = 3f * SuspensionModel.SpringRate(s, v.DesignMass / 6f) * (1f + 2f * s.AntiRoll), tips = Tipping(loaded);
        var axle = new float[3];
        for (float tangent = 0.001f; tangent < tips; tangent += 0.001f)
        {
            float weight = (loaded ? v.DesignMass : v.KerbMass) * Mathx.Gravity / MathF.Sqrt(1f + tangent * tangent), holds = 0f, carried = 0f;
            float moved = weight * tangent * (height - v.RollAssist) / (half - weight * height / (stiff * 2f * half)); // below minus above
            Balance.Axles(v, weight, along, 0f, axle);
            for (int i = 0; i < 6; i++)
            {
                float load = MathF.Max(0f, axle[i / 2] * 0.5f + (i % 2 == 0 ? moved : -moved) / 6f);
                carried += load;
                if (load > 0f) holds += GripOf(surface, load, t) * load;
            }
            if (holds / carried < tangent) return tangent;
        }
        return 9f;
    }

    private static void TyreLoadTests()
    {
        TyreConfig off = VehicleTests.Heavy.Tyre, on = off.Copy();
        SwitchOn(LoadedWheel)(on);

        Check("the trial in the game uses the published loss at the load of the loaded truck", PublishedLoss == 0.179f && MathF.Abs(TyreModel.ComparedLoad / LoadedWheel - 1f) < 0.001f, $"{PublishedLoss}, {TyreModel.ComparedLoad:0} N, a wheel of the loaded truck {LoadedWheel:0} N");

        // As it is in the game: not one bit different.
        var random = new Random(8);
        int same = 0;
        const int tries = 50000;
        for (int i = 0; i < tries; i++)
        {
            Wheel w = AnyWheel(random, off);
            float limit = w.Surface.Grip * (w.Surface.SinkDepth > 0f ? 1f + 0.12f * off.Softness : 1f) * w.Load;
            (float along, float across) = Before(off, w, 0.0025f);
            TyreModel.Step(off, w, 0.0025f);
            TyreModel.Hold(off, w, 1e6f, 0f);
            w.Stretch = (w.Stretch.Long, 0f, 0f);
            if (w.StepLong.Equals(along) && w.StepLat.Equals(across) && TyreModel.Standing(off, w).Long.Equals(1e6f / off.Stiffness * off.Stiffness * (limit / MathF.Sqrt(1e6f / off.Stiffness * off.Stiffness * (1e6f / off.Stiffness * off.Stiffness))))) same++;
        }
        check("the truck of the game has it switched off, and its tyres give the same force to the bit", off.LoadLoss == 0f && off.ReferenceLoad == 0f && same == tries, $"{same} of {tries} wheels");

        // The curve against its source, and what it does further out.
        float worst = 0f, least = 9f, most = 0f;
        bool falls = true, grows = true;
        for (float share = TyreModel.LeastLoad; share <= TyreModel.MostLoad; share += 0.1f)
            worst = MathF.Max(worst, MathF.Abs(GripOf(On.Asphalt, share * LoadedWheel, on) / On.Asphalt.Grip / MathF.Pow(share, -PublishedLoss) - 1f));
        check("grip falls with load as published for truck tyres", worst < 0.001f && MathF.Abs(GripOf(On.Asphalt, LoadedWheel, on) - On.Asphalt.Grip) < 0.001f, $"at most {worst * 100f:0.00} % off; twice the load leaves {GripOf(On.Asphalt, 2f * LoadedWheel, on) / On.Asphalt.Grip:0.000}, published 0.883");
        for (float load = 100f, grip = 9f, force = 0f; load < 400000f; load *= 1.02f)
        {
            float now = GripOf(On.Asphalt, load, on) / On.Asphalt.Grip;
            falls &= now <= grip + 1e-5f;
            grows &= now * load > force;
            (grip, force) = (now, now * load);
            least = MathF.Min(least, now);
            most = MathF.Max(most, now);
        }
        check("more load never gives more grip per kilo and never less force, and both ends are bounded", falls && grows && least > 0.77f && most < 1.14f, $"between {least:0.000} and {most:0.000} times, from 0.01 to 40 t on a wheel");

        // Slipping along and to the side at once.
        float over = 0f, apart = 0f, straight = 1f;
        for (int i = 0; i < tries; i++)
        {
            Wheel w = AnyWheel(random, on);
            float soft = w.Surface.SinkDepth > 0f ? 1f + 0.12f * on.Softness : 1f;
            for (int s = 0; s < 4; s++) TyreModel.Step(on, w, 0.0025f);
            float force = MathF.Sqrt(w.StepLong * w.StepLong + w.StepLat * w.StepLat);
            over = MathF.Max(over, force / (w.Surface.Grip * soft * TyreModel.LoadFactor(on, w) * w.Load) - 1f);

            // Put back standing, it holds with what the next step gives.
            var parked = new Wheel { Grounded = true, Load = w.Load, Surface = w.Surface, Sink = w.Sink, RutAhead = w.RutAhead, Stretch = w.Stretch };
            (float along, float across) = TyreModel.Standing(on, parked);
            TyreModel.Step(on, parked, 0.0025f);
            apart = MathF.Max(apart, MathF.Max(MathF.Abs(parked.StepLong + parked.StepGround - along), MathF.Abs(parked.StepLat - across)) / w.Load);
        }
        check("slipping along and sideways at once never gives more than the grip", over < 1e-5f, $"at most {over * 100f:0.0000} % over");
        for (int i = 0; i < 2000; i++)
        {
            Wheel w = AnyWheel(random, on);
            for (int s = 0; s < 400; s++) TyreModel.Step(on, w, 0.0025f);
            if (w.SlipSpeed < 2f) continue;
            float along = w.AngularSpeed * on.Radius - w.VelLong, across = -w.VelLat;
            straight = MathF.Min(straight, (w.StepLong * along + w.StepLat * across) / (MathF.Sqrt(w.StepLong * w.StepLong + w.StepLat * w.StepLat) * w.SlipSpeed));
        }
        check("a sliding tyre pushes straight against its sliding", straight > 0.9999f, $"at most {MathF.Acos(MathF.Min(1f, straight)) * 180f / MathF.PI:0.0} degrees off");
        check("a parked truck that is put back stands as firmly as before it was saved", apart < 1e-5f, $"at most {apart:0.0000000} of the load off");

        float Soft(TyreConfig t) => On.List.All.Where(g => g.Surface.SinkDepth > 0f).Sum(g => GripOf(g.Surface, 40000f, t));
        check("soft ground is left out", Soft(on).Equals(Soft(off)), "");

        var missed = new List<string>();
        foreach ((float loss, float load, bool good) in new[] { (0f, 0f, true), (0f, 20000f, true), (0.179f, 20000f, true), (0.5f, 1000f, true), (-0.1f, 20000f, false), (0.6f, 20000f, false), (float.NaN, 20000f, false), (0.179f, 0f, false), (0.179f, float.NaN, false), (0f, float.NaN, false), (0.179f, float.PositiveInfinity, false), (0f, -1f, false) })
        {
            VehicleSpec v = VehicleTests.Heavy.Copy();
            v.Tyre.LoadLoss = loss;
            v.Tyre.ReferenceLoad = load;
            if (v.Problems().Count == 0 != good) missed.Add($"{loss} at {load}");
        }
        check("values that cannot be are refused, a copy keeps the good ones", missed.Count == 0 && on.Copy().LoadLoss == PublishedLoss && on.Copy().ReferenceLoad == LoadedWheel, string.Join(", ", missed));

        // What a step costs.
        double Cost(TyreConfig t)
        {
            var w = new Wheel { Grounded = true, Load = 23000f, Surface = On.Asphalt, VelLong = 10f, VelLat = 0.1f, AngularSpeed = 19f };
            double best = double.MaxValue;
            for (int round = 0; round < 10; round++)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 100000; i++) TyreModel.Step(t, w, 0.0025f);
                best = Math.Min(best, watch.Elapsed.TotalMilliseconds * 10.0);
            }
            return best;
        }
        Cost(on);
        double before = Cost(off), after = Cost(on);
        var rolling = new Wheel { Grounded = true, Load = 23000f, Surface = On.Asphalt, VelLong = 10f, AngularSpeed = 19f };
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) TyreModel.Step(on, rolling, 0.0025f);
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        check("it makes no garbage", bytes == 0, $"{before:0} ns for a wheel without, {after:0} ns with; {(after - before) * 24 / 1000:0.0} µs for six wheels in a step of 10 ms, on this computer");

        WhatIf();

        void check(string name, bool ok, string detail) => Check("LOAD " + name, ok, detail);
    }

    /// <summary>
    /// How the truck would change with the loss switched on, for two choices of the load at which the grip in the list of grounds counts,
    /// because no source says it: that of the loaded truck, and half of it.
    /// </summary>
    private static void WhatIf()
    {
        bool real = true;
        Action<TyreConfig>[] ways = { null, SwitchOn(LoadedWheel), SwitchOn(LoadedWheel * 0.5f) };
        void Row(string what, string unit, Func<Action<TyreConfig>, float> figure, string format = "0.0")
        {
            float[] value = Array.ConvertAll(ways, w => figure(w));
            foreach (float f in value) real &= f > 0f && f < 1e6f;
            string Changed(float f) => $"{f.ToString(format),6} {(f / value[0] - 1f) * 100f,6:+0.0;-0.0;0.0} %";
            Console.WriteLine($"WHATIF  {what,-53} {unit,-4} {value[0].ToString(format),6} | {Changed(value[1])} | {Changed(value[2])}");
        }
        TyreConfig Tyre(Action<TyreConfig> way) { TyreConfig t = VehicleTests.Heavy.Tyre.Copy(); way?.Invoke(t); return t; }

        Console.WriteLine($"WHATIF  loss with load {PublishedLoss}: off | reference {LoadedWheel / 1000f:0.0} kN on a wheel | reference {LoadedWheel / 2000f:0.0} kN");
        foreach (bool loaded in new[] { true, false })
        {
            string truck = loaded ? "12.4 t" : "9.5 t";
            Row($"stops from 60 km/h on asphalt, rear drive, {truck}", "m", w => StopFrom(60f / 3.6f, On.Asphalt, loaded, w));
            Row($"stops from 50 km/h on gravel, rear drive, {truck}", "m", w => StopFrom(50f / 3.6f, On.Gravel, loaded, w));
            Row($"steepest climb on asphalt, {truck}", "%", w => SteepestClimb(On.Asphalt, loaded, w), "0");
            Row($"steepest climb on gravel, {truck}", "%", w => SteepestClimb(On.Gravel, loaded, w), "0");
            float tips = MathF.Atan(Tipping(loaded)) * 180f / MathF.PI;
            Row($"slides sideways on asphalt, or tips at {tips:0.0}, {truck}", "deg", w => MathF.Min(tips, MathF.Atan(SlidingSideways(On.Asphalt, loaded, Tyre(w))) * 180f / MathF.PI));
            Row($"slides sideways on gravel, or tips at {tips:0.0}, {truck}", "deg", w => MathF.Min(tips, MathF.Atan(SlidingSideways(On.Gravel, loaded, Tyre(w))) * 180f / MathF.PI));
        }
        // Two axles with 40 kN each; part of it goes from one to the other, as in braking or on a hump.
        foreach (float moved in new[] { 0f, 10000f, 20000f, 40000f })
            Row($"most force of two axles, {moved / 1000f:0} of 40 kN moved across", "kN", w => new[] { 20000f + moved / 2f, 20000f - moved / 2f }.Sum(l => l > 0f ? 2f * l * GripOf(On.Asphalt, l, Tyre(w)) : 0f) / 1000f);
        Check("LOAD the table of what would change could be worked out", real, "for the owner to decide on, docs/plans/tyres.md");
    }
}
