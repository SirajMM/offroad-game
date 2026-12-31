using System;
using System.Linq;
using Offroad.Core;

/// <summary>What water does to a truck, against figures worked out by hand.</summary>
internal static class WaterTests
{
    public static void Run(Action<string, bool, string> check)
    {
        var crate = new WetPart { Size = new Point3(1f, 2f, 3f), Tight = 0.5f };
        check("a part is under water by as much as the surface covers", Wading.Under(0f, 1f) == 0.5f && Wading.Under(-1.5f, 1f) == 0f && Wading.Under(4f, 1f) == 1f && Wading.Under(0.5f, 1f) == 0.75f, "");
        check("it is lifted by the water it pushes away", Math.Abs(Wading.Lift(crate, 1f) - 3000f * Mathx.Gravity) < 1f && Math.Abs(Wading.Lift(crate, 0.25f) - 750f * Mathx.Gravity) < 1f, "3 of 6 m³");
        check("a tilted box is as high as its corners", Math.Abs(Wading.HalfHeight(crate.Size, 1f, 0f, 0f) - 0.5f) < 1e-5f && Math.Abs(Wading.HalfHeight(crate.Size, 0f, 0.8f, 0.6f) - 1.7f) < 1e-5f, "");

        // 0.5 x 1000 x 1.05 x 2 m² x (3 m/s)² = 9450 N
        Point3 f = Wading.Drag(crate, 1f, new Point3(0f, 0f, 3f), 1e9f, 0.01f);
        check("it is held back with the square of the speed", Math.Abs(f.Z + 9450f) < 1f && f.X == 0f && Math.Abs(Wading.Drag(crate, 1f, new Point3(0f, 0f, 6f), 1e9f, 0.01f).Z + 37800f) < 4f, $"{f.Z:0} N");
        float v = 60f, least = 60f;
        for (int i = 0; i < 2000; i++) { v += Wading.Drag(crate, 1f, new Point3(0f, 0f, v), 10f, 0.01f).Z / 10f * 0.01f; least = Math.Min(least, v); }
        check("however fast and light, it is never thrown back", least >= 0f && v < 0.1f, $"{v:0.000} m/s after 20 s");

        WetPart[] parts = Wading.Parts(VehicleTests.Heavy);
        float all = parts.Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity, tyres = parts.Skip(parts.Length - 6).Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity;
        check("the wheels of the truck push away what six cylinders do", Math.Abs(tyres - 6f * MathF.PI * 0.55f * 0.55f * 0.4f * 1000f) < 5f, $"{tyres:0} kg, all parts together {all:0} kg");

        WetPart[] towed = Wading.Parts(TrailerSpec.Cargo(VehicleTests.Heavy.Tyre));
        float wheels = towed.Skip(towed.Length - 4).Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity;
        check("the trailer has the same wheels, four of them, and a frame, a bed and a drawbar", towed.Length == 7 && Math.Abs(wheels - tyres * 4f / 6f) < 1f, $"{wheels:0} kg, all parts together {towed.Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity:0} kg");

        check("the water carried along by a part is half of what it pushes away, as for a ball", Math.Abs(Wading.CarriedMass(crate, 1f) - 1500f) < 0.1f && Wading.CarriedMass(crate, 0f) == 0f, "3 m³ pushed away");

        // Explicit, so it follows by one step: it has to settle, and at the speed worked out by hand. A constant pull on a crate that weighs twice the water it carries.
        float mass = 3000f, moving = 0f, was = 0f, worst = 0f;
        for (int i = 0; i < 300; i++)
        {
            float carried = i == 0 ? 0f : -Wading.CarriedMass(crate, 1f) * (moving - was) / 0.01f;
            was = moving;
            moving += (9000f + carried) / mass * 0.01f;
            if (i > 20) worst = Math.Max(worst, Math.Abs((moving - was) / 0.01f - 2f));
        }
        check("pulled in water it gains speed as if it were that much heavier, without trembling", worst < 0.001f, $"2 m/s² by hand, at most {worst:0.0000} beside it");

        string told = "";
        float last = -1f;
        bool grows = true;
        foreach (float d in new[] { 0.5f, 1.3f, 2f, 4f, 8f, 100f }) { float left = Wading.InWake(d, 0f, 0.4f); grows &= left >= last; last = left; told += $"{d} m {left:0.00}, "; }
        check("a wheel in the wake of another is held back less, and beside it as if alone", grows && last < 1f && last > 0.8f && Wading.InWake(1.3f, 0.4f, 0.4f) == 1f && Wading.InWake(-1f, 0f, 0.4f) == 1f && Wading.InWake(1.3f, 0f, 0.4f) < 0.2f, told + "wheel 0.4 m wide");

        WetPart cab = Wading.Parts(VehicleTests.Heavy)[3];
        float empty = Wading.Lift(cab, 1f);
        for (int i = 0; i < 9000; i++) Wading.Fill(cab, 1f, 0.01f);
        float full = Wading.Lift(cab, 1f), carries = Wading.Lift(cab, 0f);
        for (int i = 0; i < 9100; i++) Wading.Fill(cab, 0f, 0.01f);
        check("a cab fills in its time and lifts little then, weighs more when it comes out, and runs empty", Math.Abs(full - 0.1f * empty) < 0.01f * empty && carries < -0.8f * empty && cab.Filled == 0f && parts.Count(p => p.FillTime > 0f) == 1,
            $"lifts {empty / Mathx.Gravity:0} kg empty, {full / Mathx.Gravity:0} full; out of the water {-carries / Mathx.Gravity:0} kg heavier");

        var engine = new DrownedEngine();
        for (int i = 0; i < 40; i++) engine.Step(true, 0.01f);
        engine.Step(false, 0.01f);
        for (int i = 0; i < 40; i++) engine.Step(true, 0.01f);
        bool splash = !engine.Dead;
        for (int i = 0; i < 20; i++) engine.Step(true, 0.01f);
        for (int i = 0; i < 1000; i++) engine.Step(false, 0.01f);
        check("a splash leaves the engine running, breathing water stops it for good", splash && engine.Dead, "");
        engine.Dry();
        check("until it is dried", !engine.Dead, "");

        // Waves, only to look at.
        var waves = new Ripples();
        waves.Follow(0f, 0f);
        void Stand(float x) { waves.Give(x, 0f, 0.8f, 0.3f); waves.Give(x, 0f, 0.8f, -0.3f); }
        for (int i = 0; i < 50; i++) { Stand(0f); waves.Advance(); }
        check("something that stands in the water makes no waves", waves.Height.Max(Math.Abs) < 1e-6f, "");
        waves.Give(0f, 0f, 0.8f, -0.3f);
        float taken = waves.Volume();
        for (int i = 0; i < 80; i++) waves.Advance(); // 3.2 s, 7.8 m: not yet at the edge of 16 m
        int crest = 0;
        for (int i = 0; i < Ripples.Size / 2; i++) if (Math.Abs(waves.Height[Ripples.Size / 2 * Ripples.Size + Ripples.Size / 2 + i]) > Math.Abs(waves.Height[Ripples.Size / 2 * Ripples.Size + Ripples.Size / 2 + crest])) crest = i;
        check("a wave runs as fast as long waves in water that deep", Math.Abs(crest * Ripples.Cell - 3.2f * Ripples.Speed) < 1.2f && Math.Abs(taken + 0.3f) < 0.01f, $"{crest * Ripples.Cell:0.0} m in 3.2 s, worked out {3.2f * Ripples.Speed:0.0}");
        for (int i = 0; i < 3000; i++) waves.Advance();
        check("and then the water is calm again", waves.Height.Max(Math.Abs) < 1e-3f, $"{waves.Height.Max(Math.Abs) * 1000f:0.000} mm");
        waves.Give(float.NaN, 1e9f, 1f, float.NaN);
        waves.Froth(1e9f, float.NaN, 1f, 1f);
        waves.Advance();
        check("nonsense does no harm to the waves", waves.Height.All(h => h == h), "");

        Land land = Land.CreateFord(On.List, out Brook brook);
        Route way = land.Routes[0];
        float deepest = 0f, dry = 9f;
        for (float a = 0f; a <= way.Length; a += 0.5f) { way.Sample(a, out float x, out _, out float z, out _, out _); float d = brook.Level - land.Height(x, z); deepest = Math.Max(deepest, d); if (a < 20f || a > way.Length - 20f) dry = Math.Min(dry, -d); }
        check("the road goes through the brook, as deep as such a truck may wade, and is dry on both sides", deepest > 0.45f && deepest < 0.8f && dry > 0.3f, $"{deepest:0.00} m deep, ends at least {dry:0.0} m above it, {way.SteepestGrade() * 100f:0} % steep");
    }
}
