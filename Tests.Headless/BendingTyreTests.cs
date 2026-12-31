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
            float carried = load / ((psi * Psi + Carcass) * 100000f);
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
            float into = TyreGive.Flattening(bar), shape = Filled * width * Length(0.55f, into), balance = usual / ((bar + Carcass) * 100000f);
            grows &= shape > before && balance > 0f;
            before = shape;
            told += $"{bar} bar: {into * 1000f:0} mm in, {shape * 10000f:0} cm² by shape, {balance * 10000f:0} by load and pressure; ";
        }
        check("bending tyre: with less air our wheel stands on more ground", grows, told);

        Grows(check);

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

    /// <summary>What touches hard ground against what does at another load and pressure of the same tyre, as the soils on trial take it.</summary>
    private static float Grown(float load, float usual, float bar, float usualBar)
    {
        float Area(float newtons, float air) { TyreConfig c = VehicleTests.Heavy.Tyre.Copy(); c.Pressure = air; return TyreGive.Footprint(c, newtons); }
        return Area(load, bar) / Area(usual, usualBar);
    }

    // What the trial had until 31 December, for the comparison only: load over pressure, with 0.3 bar for the body of the tyre.
    private const float Carcass = 0.3f;

    /// <summary>
    /// Footprints of five truck tyres as straight lines over load and pressure, fitted by those who measured them, and the loads, lb, and pressures, psi, they measured at: report 0-4361-1 of the Texas
    /// Transportation Institute, equations 4.1 to 4.6 and tables 2.3 to 2.7. The sixth, whose line bends, is left out.
    /// </summary>
    private static readonly (string Name, float Fixed, float EachPound, float EachPsi, (float[] Pounds, float[] Psi)[] At)[] Printed =
    {
        ("11R24.5", 41.9417f, 0.0087f, -0.2228f, new[] { (new[] { 4600f, 5400f, 6200f, 7000f, 7800f }, new[] { 70f, 85f, 100f, 115f, 130f }) }),
        ("215/75R17.5", 36.9172f, 0.0059f, -0.1965f, new[] { (new[] { 3000f, 4000f, 5000f, 6000f, 7000f }, new[] { 85f, 100f, 115f, 130f, 145f }) }),
        ("11R22.5", 54.474f, 0.0066f, -0.4258f, Both), ("10x20", 66.6831f, 0.0059f, -0.4218f, Both),
        ("425/65R22.5", 53.64f, 0.0055f, -0.2915f, new[] { (new[] { 5860f, 10360f, 12610f, 14870f }, new[] { 73f, 102f, 131f, 145f }), (new[] { 19370f, 23880f }, new[] { 102f, 131f, 145f }) }),
    };

    private static (float[], float[])[] Both => new[]
    {
        (new[] { 5860f, 6980f, 8110f }, new[] { 32f, 61f, 75f, 90f, 100f, 104f, 119f, 133f }), (new[] { 9240f, 10360f }, new[] { 61f, 75f, 90f, 100f, 104f, 119f, 133f }),
        (new[] { 11490f, 12620f }, new[] { 75f, 90f, 100f, 104f, 119f, 133f }),
    };

    private static void Grows(Action<string, bool, string> check)
    {
        // How it grows: every tyre against its own middle, so that neither its size nor its stiffness is needed.
        (float Usual, float Most) Off(Func<float, float, float> rule)
        {
            double all = 0.0, most = 0.0;
            foreach (var t in Printed)
            {
                double sum = 0.0, squares = 0.0;
                var each = new System.Collections.Generic.List<double>();
                foreach ((float[] loads, float[] airs) in t.At) foreach (float pounds in loads) foreach (float psi in airs) each.Add(Math.Log(rule(pounds, psi * Psi) / (t.Fixed + t.EachPound * pounds + t.EachPsi * psi)));
                foreach (double e in each) sum += e / each.Count;
                foreach (double e in each) { squares += (e - sum) * (e - sum) / each.Count; most = Math.Max(most, Math.Abs(e - sum)); }
                all += squares / Printed.Length;
            }
            return ((float)Math.Sqrt(all), (float)Math.Exp(most) - 1f);
        }
        var now = Off((load, bar) => Grown(load, 7000f, bar, 7f));
        var shape = Off((load, bar) => MathF.Sqrt(load * TyreGive.Flattening(bar)));
        var carried = Off((load, bar) => load / (bar + Carcass));
        check("bending tyre: the footprint grows with load and with less air as that of five measured truck tyres", now.Usual < 0.05f && shape.Usual > 1.5f * now.Usual && carried.Usual > 3f * now.Usual,
            $"usually {now.Usual * 100f:0.0} % off and at most {now.Most * 100f:0}; by shape alone {shape.Usual * 100f:0.0} and {shape.Most * 100f:0}, by load over pressure alone {carried.Usual * 100f:0.0} and {carried.Most * 100f:0}");
        float Softer(int tyre) => (Printed[tyre].Fixed + Printed[tyre].EachPound * 6980f + Printed[tyre].EachPsi * 32f) / (Printed[tyre].Fixed + Printed[tyre].EachPound * 6980f + Printed[tyre].EachPsi * 100f);
        float ours = Grown(1f, 1f, 32f * Psi, 100f * Psi);
        check("bending tyre: down to 2.2 bar as well, the lowest pressure that was printed", MathF.Abs(ours / Softer(2) - 1f) < 0.1f && MathF.Abs(ours / Softer(3) - 1f) < 0.1f, $"2.2 instead of 6.9 bar: {ours:0.00} times as large, measured {Softer(2):0.00} and {Softer(3):0.00}");

        // What it does to a rut. A forest tyre 600/55-26.5 in a bin of clay, at 20 and 40 kN with 380 and with 100 kPa: cross-section of the rut, cm², read off figure 1 of McDonald and others, 1996. Our tyre with
        // that width and an assumed radius of 0.667 m, in clay that is softer than theirs: only how much less it sinks can be compared.
        string ruts = "";
        float astray = 0f;
        foreach ((float load, float hard, float slack) in new[] { (20000f, 154f, 113f), (40000f, 267f, 178f) })
        {
            float Deep(Soil soil, float bar) { TyreConfig c = VehicleTests.Heavy.Tyre.Copy(); (c.Radius, c.Width, c.Pressure) = (0.667f, 0.6f, bar); return new SoilBed(soil, c).Sink(load, 0f); }
            foreach (Soil clay in new[] { Soil.LeanClay, Soil.HeavyClay })
            {
                float less = 1f - Deep(clay, 1f) / Deep(clay, 3.8f), measured = 1f - slack / hard;
                astray = MathF.Max(astray, MathF.Abs(less - measured));
                ruts += $"{load / 1000f:0} kN {less * 100f:0} %, measured {measured * 100f:0}; ";
            }
        }
        check("bending tyre: letting air out makes a rut in clay as much smaller as was measured", astray < 0.1f, "3.8 to 1 bar: " + ruts);

        // How large it is, for the one size whose print, stiffness and line are all published: by its shape at one load and pressure of the first report, against the line of the second.
        float size = 0f, apart = 0f, at = Filled * 7.48f * Inch * Length(0.55f, 6000f * Inch / 4600f) / (Inch * Inch);
        float Line(float pounds, float psi) => Printed[0].Fixed + Printed[0].EachPound * pounds + Printed[0].EachPsi * psi;
        foreach (float pounds in Printed[0].At[0].Pounds) foreach (float psi in Printed[0].At[0].Psi) size = MathF.Max(size, MathF.Abs(at * Grown(pounds, 6000f, psi * Psi, 95f * Psi) / Line(pounds, psi) - 1f));
        foreach ((float pounds, float psi, float square) in new[] { (6000f, 95f, 64.66f), (8000f, 95f, 72.45f), (6000f, 110f, 59.59f), (8000f, 110f, 72.72f) }) apart = MathF.Max(apart, MathF.Abs(Line(pounds, psi) / square - 1f));
        check("bending tyre: it is about as large as that of the 11R24.5 in another report than the one its shares are from", size < apart, $"at most {size * 100f:0} % off at 25 loads and pressures; the two reports themselves are up to {apart * 100f:0} % apart");

        // Our wheel. Below 2.2 bar nobody has printed one: the rule is carried on there.
        TyreConfig tyre = VehicleTests.Heavy.Tyre;
        float usual = VehicleTests.Heavy.DesignMass * Mathx.Gravity / 6f, usually = Filled * tyre.Width * Length(tyre.Radius, TyreGive.Flattening(TyreConfig.RoadPressure)), before = 0f;
        string told = "";
        bool grows = true;
        foreach (float bar in new[] { 3.2f, 2.4f, 1f })
        {
            float half = usually * Grown(0.5f, 1f, bar, TyreConfig.RoadPressure), whole = usually * Grown(1f, 1f, bar, TyreConfig.RoadPressure), more = usually * Grown(1.5f, 1f, bar, TyreConfig.RoadPressure);
            grows &= more > whole && whole > half && whole > before;
            before = whole;
            told += $"{bar} bar: {half * 10000f:0} {whole * 10000f:0} {more * 10000f:0} cm², {usual / whole / 1000f:0} kPa under the usual load; ";
        }
        check("bending tyre: so grows that of our wheel, with half, the whole and one and a half of its usual load", grows, told);
    }
}
