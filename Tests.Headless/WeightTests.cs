using System;
using System.Linq;
using Offroad;
using Offroad.Core;

/// <summary>A13: weight on each wheel and tipping, worked out for every cargo and for the trailer. The part "weights" of the game tests puts the same loads on a tilt table.</summary>
internal static class WeightTests
{
    private static readonly Point3 Hook = new Point3(0f, 0.05f, -3.95f); // TrailerBuilder.Hitch
    private const float Lower = 0.70f - 0.84f; // floor of the trailer against that of the truck

    public static void Run(Action<string, bool, string> check)
    {
        VehicleSpec v = VehicleTests.Heavy;
        SuspensionConfig standard = SuspensionPreset.All[0].Suspension;
        TrailerSpec t = TrailerSpec.Cargo(v.Tyre);
        Cargo[] all = new[] { new Cargo { Name = "Empty" } }.Concat(UnityAsset.Read<CargoList>("Content/Cargo", "list").All).ToArray();
        static double Slope(double degrees) => Math.Tan(degrees * Math.PI / 180.0);

        bool whole = true, same = true, later = true;
        double empty = 0.0, logs = 0.0;
        var axles = new float[3];
        foreach (Cargo c in all)
        {
            var truck = new WeightByHand(v, standard, c.Mass, c.Height);
            double weight = (v.KerbMass + c.Mass) * Mathx.Gravity;
            double[] each = Enumerable.Range(0, 3).Select(a => truck.Load[2 * a] + truck.Load[2 * a + 1]).ToArray();
            whole &= Math.Abs(each.Sum() / weight - 1.0) < 1e-5;
            float along = (v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * c.Mass) / (v.KerbMass + c.Mass);
            Program.AxleLoads(v, (float)weight, along, axles);
            for (int a = 0; a < 3; a++) same &= Math.Abs(each[a] - axles[a]) < 0.015 * weight;
            string loads = string.Join(" ", truck.Load.Select(l => (l / 1000.0).ToString("0.0")));
            double tips = truck.Tips();
            if (c.Mass <= 0f) empty = tips; else later &= tips < empty;
            if (c.Id == "logs") logs = tips;
            Console.WriteLine($"WEIGHT  truck, {c.Name}, {c.Mass:0} kg: {loads} kN; tips at {tips:0.0} degrees, {Slope(tips):0.000} g, leaning {truck.Lean:0.0} more");
        }
        check("the wheels carry the whole truck, whatever lies on it", whole, $"{all.Length} loads");
        check("and share it as worked out in another way", same, "three axles on equal springs, within 1.5 % of the weight");
        check("it tips where the tilt table of the game says", Math.Abs(Slope(logs) - 0.74) < 0.03 && Math.Abs(Slope(empty) - 0.85) < 0.03 && later, $"logs {Slope(logs):0.000} g, the table 0.74; empty {Slope(empty):0.000}, the table 0.85");

        double hook = new WeightByHand(v, standard, 0f, 0f).HeightOf(Hook), bare = 0.0;
        bool hooked = true, sooner = true, even = true;
        foreach (Cargo c in all.Where(c => c.Mass <= t.MostLoad))
        {
            var trailer = new WeightByHand(t, c.Mass, c.Height + Lower, (float)hook);
            double weight = (t.KerbMass + c.Mass) * Mathx.Gravity, on = trailer.OnHook;
            hooked &= Math.Abs(trailer.Load.Sum() + on - weight) < 1.0 && Math.Abs(on / t.HitchLoad(c.Mass) - 1.0) < 0.10;
            even &= Math.Abs(trailer.Load[0] - trailer.Load[2]) < 1.0;
            string loads = string.Join(" ", trailer.Load.Select(l => (l / 1000.0).ToString("0.0")));
            double tips = trailer.Tips();
            if (c.Mass <= 0f) bare = tips; else sooner &= tips < bare;
            Console.WriteLine($"WEIGHT  trailer, {c.Name}, {c.Mass:0} kg: {loads} kN, {on / 1000.0:0.0} on the hook; tips at {tips:0.0} degrees, {Slope(tips):0.000} g, leaning {trailer.Lean:0.0} more");
        }
        check("the trailer gives the hook its share, the rocker makes the axles even", hooked && even, $"hook at {hook:0.00} m");
        check("loaded it tips sooner than empty", sooner, "");

        // Without springs it is a matter of width and height alone.
        VehicleSpec hard = v.Copy();
        hard.RollAssist = 0f;
        var stiff = new SuspensionConfig { Travel = 0.45f, Frequency = 40f, AntiRoll = 0f };
        double height = v.Tyre.Radius + stiff.Travel - v.Axles[0].MountHeight + v.CentreOfMass.Y, plain = v.Axles[0].TrackWidth * 0.5 / height, got = Slope(new WeightByHand(hard, stiff, 0f, 0f).Tips());
        check("a truck without springs tips by its width and height alone", Math.Abs(got / plain - 1.0) < 0.02, $"{got:0.000} and {plain:0.000}");
    }
}

internal static partial class Program
{
    /// <summary>The older way to share a weight among the axles, from the tests against published figures.</summary>
    public static void AxleLoads(VehicleSpec v, float weight, float along, float[] load) => Balance.Axles(v, weight, along, 0f, load);
}
