using System;
using Offroad.Core;

/// <summary>
/// A first calculation for tyres that bend (A9), docs/plans/bending-tyres.md: footprint from load and pressure, and a side that gives way. Nothing of it is in the game; it stands here so that
/// its rules are held against measured tyres before anybody builds on them.
/// </summary>
internal static class BendingTyreTests
{
    private const float Pound = 4.448222f, Psi = 0.0689476f, Inch = 0.0254f;
    /// <summary>Of the straight line that a stiff wheel would cut out of the ground, how much really touches; and of width times length, how much is rubber on the ground. From the four measurements below.</summary>
    private const float LengthShare = 0.66f, Filled = 0.886f;

    private static float Length(float radius, float into) => LengthShare * 2f * MathF.Sqrt(2f * radius * into - into * into);

    public static void Run(Action<string, bool, string> check)
    {
        // Radial 11R24.5, printed on a steel plate: psi, lb, length in, area by two ways in², stiffness lb/in at that pressure. Width of the print 7.48 in.
        var measured = new[] { (95f, 6000f, 9.65f, 66.39f, 62.92f, 4600f), (95f, 8000f, 11.14f, 70.72f, 74.17f, 4600f), (110f, 6000f, 9.21f, 61.05f, 58.12f, 5020f), (110f, 8000f, 10.63f, 73.69f, 71.75f, 5020f) };
        float worstLength = 0f, worstArea = 0f, worstBalance = 0f;
        foreach ((float psi, float pounds, float inches, float one, float two, float rate) in measured)
        {
            float load = pounds * Pound, k = rate * Pound / Inch, length = Length(0.55f, load / k), area = Filled * 7.48f * Inch * length, real = 0.5f * (one + two) * Inch * Inch;
            worstLength = MathF.Max(worstLength, MathF.Abs(length / (inches * Inch) - 1f));
            worstArea = MathF.Max(worstArea, MathF.Abs(area / real - 1f));
            float carried = load / ((psi * Psi + TyreGive.Carcass) * 100000f);
            worstBalance = MathF.Max(worstBalance, MathF.Abs(carried / real - 1f));
        }
        check("bending tyre: length and area of four measured footprints follow from how far the tyre is pressed in", worstLength < 0.05f && worstArea < 0.08f, $"at most {worstLength * 100f:0.0} and {worstArea * 100f:0.0} % off; load by pressure, as the trial does it, {worstBalance * 100f:0.0} %");

        // The line for the stiffness is from another tyre; only its slope is used.
        float line = TyreGive.Flattening(95f * Psi) / TyreGive.Flattening(110f * Psi), tyre = 5020f / 4600f, other = 5020f / 4420f;
        check("bending tyre: more air makes it stiffer as in two measured tyres", line > 0.95f * tyre && line < 1.05f * other, $"110 against 95 psi: {line:0.000}, measured {tyre:0.000} and {other:0.000}");

        // Kneading: what is lost grows with how far it is pressed in for each metre of footprint. The share that is lost falls out.
        float Kneads(float bar) { float into = TyreGive.Flattening(bar); return into / Length(0.55f, into); }
        float less = Kneads(0.8f * 8f) / Kneads(8f) - 1f, soft = Kneads(1f) / Kneads(TyreConfig.RoadPressure) - 1f;
        check("bending tyre: a fifth less air makes it roll harder by about what is published", less > 0.04f && less < 0.10f, $"{less * 100f:0.0} %, published about 6; at 1 instead of {TyreConfig.RoadPressure} bar {soft * 100f:0} %");

        // Our truck, loaded. Two rules for the area that should agree, and do not at the ends.
        float usual = VehicleTests.Heavy.DesignMass * Mathx.Gravity / 6f, width = VehicleTests.Heavy.Tyre.Width;
        string told = "";
        float before = 0f;
        bool grows = true;
        foreach (float bar in new[] { 3.2f, 2.4f, 1f })
        {
            float into = TyreGive.Flattening(bar), shape = Filled * width * Length(0.55f, into), balance = usual / ((bar + TyreGive.Carcass) * 100000f);
            grows &= shape > before && balance > 0f;
            before = shape;
            told += $"{bar} bar: {into * 1000f:0} mm in, {shape * 10000f:0} cm² by shape, {balance * 10000f:0} by load and pressure; ";
        }
        check("bending tyre: with less air our wheel stands on more ground", grows, told);

        // The side of the tyre as a second spring behind that of the tread. Half as stiff as up and down: judgement, no measurement was found.
        float tread = VehicleTests.Heavy.Tyre.Stiffness;
        told = "";
        foreach (float bar in new[] { 3.2f, 1f })
        {
            float side = 0.5f * usual / TyreGive.Flattening(bar), both = tread * side / (tread + side), shift = 0.5f * usual / side;
            told += $"{bar} bar: {side / 1000f:0} kN/m, with the tread {both / 1000f:0} instead of {tread / 1000f:0}, {shift * 1000f:0} mm aside at half its load; ";
            // The whole truck held sideways on six of these at 100 steps a second, let go at 50 mm: it has to come to rest and never swing wider.
            float mass = VehicleTests.Heavy.DesignMass, x = 0.05f, v = 0f, widest = 0f;
            for (int i = 0; i < 1000; i++)
            {
                v += -6f * (both * x + VehicleTests.Heavy.Tyre.Damping * both / tread * v) / mass * 0.01f;
                x += v * 0.01f;
                if (i > 100) widest = MathF.Max(widest, MathF.Abs(x));
            }
            grows &= widest < 0.05f && MathF.Abs(x) < 0.001f;
        }
        check("bending tyre: a side that gives way comes to rest at 100 steps a second", grows, told);
    }
}
