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
    }
}
