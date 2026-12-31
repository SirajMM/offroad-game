using System;
using System.Linq;
using Offroad;
using Offroad.Core;

/// <summary>Tipping on solid axles and tyres that give way, worked out by itself: docs/results/2026-12-31-computer-weight-and-tipping.md. The parts "axles-weights" and "pair-weights" hold the game against it.</summary>
internal static class AxleTippingTests
{
    public static void Run(Action<string, bool, string> check)
    {
        VehicleSpec v = VehicleTests.Heavy;
        SuspensionConfig standard = SuspensionPreset.All[0].Suspension;
        Cargo[] all = new[] { new Cargo { Name = "Empty" } }.Concat(UnityAsset.Read<CargoList>("Content/Cargo", "list").All).ToArray();
        static double Slope(double degrees) => Math.Tan(degrees * Math.PI / 180.0);

        bool whole = true, alike = true;
        double least = 9.0, most = 0.0;
        foreach (Cargo c in all)
            foreach (bool paired in new[] { false, true })
            {
                var axles = new AxlesByHand(v, standard, c.Mass, c.Height, paired);
                var wheels = new WeightByHand(v, standard, c.Mass, c.Height, paired);
                whole &= Math.Abs(axles.Load.Sum() / ((v.KerbMass + c.Mass) * Mathx.Gravity) - 1.0) < 1e-5;
                for (int i = 0; i < 6; i++) alike &= Math.Abs(axles.Load[i] / wheels.Load[i] - 1.0) < 0.01;
                double tips = axles.Tips(), before = wheels.Tips();
                (least, most) = (Math.Min(least, tips - before), Math.Max(most, tips - before));
                Console.WriteLine($"WEIGHT  truck on axles{(paired ? ", rear pair" : "")}, {c.Name}, {c.Mass:0} kg: tips at {tips:0.0} degrees, {Slope(tips):0.000} g, body leaning {axles.Lean:0.0} more, axles {axles.AxleLean:0.0}; without axles {before:0.0}");
            }
        check("on level ground solid axles carry what six wheels do", whole && alike, $"{all.Length} loads, with and without the pair, within 1 %");
        check("on solid axles it tips a little later: their weight does not lean with the body", least > 0.3 && most < 1.2, $"{least:0.0} to {most:0.0} degrees");

        // Without springs, and on tyres that hardly give, it is a matter of width and height alone.
        VehicleSpec hard = v.Copy();
        hard.RollAssist = 0f;
        hard.Tyre.Width = 0.01f; // the whole tread stands where its middle is
        var stiff = new SuspensionConfig { Travel = 0.45f, Frequency = 40f, AntiRoll = 0f };
        double height = v.Tyre.Radius + stiff.Travel - v.Axles[0].MountHeight + v.CentreOfMass.Y, plain = v.Axles[0].TrackWidth * 0.5 / height;
        double got = Slope(new AxlesByHand(hard, stiff, 0f, 0f, false, tilt => 1.0 + 19.0 * Math.Min(1.0, tilt / 0.2)).Tips());
        check("and without springs by width and height alone, worked out this way too", Math.Abs(got / plain - 1.0) < 0.03, $"{got:0.000} and {plain:0.000}");
    }
}
