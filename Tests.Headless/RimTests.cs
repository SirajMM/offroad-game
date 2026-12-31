using System;
using Offroad.Core;

/// <summary>A tyre that gives way is cut when stone or ground presses it onto its rim, on trial: docs/plans/damage.md. How far it is pressed in decides, not the load alone.</summary>
internal static partial class Program
{
    private static readonly (string Name, Func<float, float, float> Height)[] Rims =
    {
        ("level ground", (x, z) => 0f),
        ("a hump of 15 cm, 1.2 m long", (x, z) => MathF.Abs(z) < 0.6f ? 0.15f : 0f),
        ("a log 30 cm thick, half in the ground", (x, z) => MathF.Abs(z) < 0.15f ? MathF.Sqrt(0.0225f - z * z) : 0f),
        ("a stone 15 cm wide and long, 12 cm high", (x, z) => MathF.Abs(z) < 0.075f && MathF.Abs(x) < 0.075f ? 0.12f : 0f),
        ("the same 25 cm high", (x, z) => MathF.Abs(z) < 0.075f && MathF.Abs(x) < 0.075f ? 0.25f : 0f),
    };

    /// <summary>Pressed down slowly in the middle: the load at which the rim touches, times the usual one.</summary>
    private static float ToRim(Func<float, float, float> ground, float pressure)
    {
        TyreConfig tyre = VehicleTests.Heavy.Tyre.Copy();
        tyre.Pressure = pressure;
        var contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
        float rate = TyreGive.TreadRate(tyre, OneWheel.Share), y = tyre.Radius + ground(0f, 0f);
        for (; y > 0f; y -= 0.0005f)
        {
            TyreTouch t = contact.Find(new Shape(ground), new WheelPose { Y = y, HeadZ = 1f });
            if (t.Pressed >= DamageModel.RimDepth) return rate * t.Volume / OneWheel.Usual;
        }
        return float.MaxValue;
    }

    /// <summary>One wheel with its share of the loaded truck rolls over it: what is cut of the tyre, how near the rim came, and the largest load.</summary>
    private static (float Cut, float Near, float Load) Over(Func<float, float, float> ground, float pressure, float speed)
    {
        TyreConfig tyre = VehicleTests.Heavy.Tyre.Copy();
        tyre.Pressure = pressure;
        var harm = new DamageModel(VehicleTests.Heavy.Powertrain, tyre, 1, OneWheel.Usual);
        var one = new Wheel[1];
        var pressed = new float[1];
        float rate = OneWheel.Rate;
        OneWheel.Rate = TyreGive.TreadRate(tyre, OneWheel.Share);
        var w = new OneWheel(ground, 0f, -4f).Stand(tyre.Radius);
        one[0] = w.Tread;
        w.Tread.AngularSpeed = speed / tyre.Radius;
        for (int i = 0; i < 3000 && w.Z < 3f; i++)
        {
            w.VZ = speed; // the rest of the truck pushes it
            w.Tread.AngularSpeed = speed / tyre.Radius;
            w.Step(0.01f);
            pressed[0] = w.Now.Pressed;
            harm.Step(one, 1000f, 0f, 0f, 0.01f, pressed);
        }
        OneWheel.Rate = rate;
        return (harm.Tyre(0), harm.MostPinch, harm.MostLoad / OneWheel.Usual);
    }

    private static void CutOnTheRim(Action<string, bool, string> check)
    {
        TyreConfig tyre = VehicleTests.Heavy.Tyre;
        var contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);

        // How far it is pressed in, by hand: on level ground as far as it is lowered, at a step ahead from the edge towards the hub.
        TyreTouch level = contact.Find(new Shape((x, z) => 0f), new WheelPose { Y = tyre.Radius - 0.1f, HeadZ = 1f }), step = contact.Find(new Shape((x, z) => z > 0.25f ? 0.2f : -1f), new WheelPose { Y = 0.5f, HeadZ = 1f }), air = contact.Find(new Shape((x, z) => -1f), new WheelPose { Y = 0.5f, HeadZ = 1f });
        float byHand = tyre.Radius - MathF.Sqrt(0.25f * 0.25f + 0.3f * 0.3f);
        check("how far a tyre is pressed in counts towards its hub", MathF.Abs(level.Pressed - 0.1f) < 1e-4f && MathF.Abs(step.Pressed - byHand) < 0.002f && step.Lift > step.Pressed && air.Pressed == 0f, $"level {level.Pressed * 100f:0.00} cm, at a step {step.Pressed * 100f:0.0}, by hand {byHand * 100f:0.0}, straight up {step.Lift * 100f:0.0}");

        // Slowly pressed onto each.
        string told = "";
        bool sharper = true, softer = true;
        foreach (var (name, height) in Rims)
        {
            float road = ToRim(height, 3.2f), low = ToRim(height, 1.2f);
            told += $"{name}: {road:0.0} times the usual load at 3.2 bar, {low:0.0} at 1.2; ";
            softer &= low < road;
            sharper &= road <= ToRim(Rims[0].Height, 3.2f) + 0.01f;
        }
        check("with less air and on sharper things the rim is reached under less load", softer && sharper && ToRim(Rims[4].Height, 1.2f) < 0.4f * ToRim(Rims[0].Height, 1.2f), told);

        // Rolled over. What a careful driver does cuts nothing; with little air a high stone does.
        Console.WriteLine("RIM  one wheel with a sixth of 12.4 t: how near the rim comes, % of the way, the largest load, times the usual, and how much of the tyre is cut, %");
        bool care = true, finite = true;
        foreach (var (name, height) in Rims)
            foreach (float pressure in new[] { 3.2f, 2.4f, 1.2f, 0.8f })
            {
                string row = "";
                foreach (float kmh in new[] { 3f, 10f, 20f, 30f })
                {
                    (float cut, float near, float load) = Over(height, pressure, kmh / 3.6f);
                    row += $"  {kmh:0} km/h {near * 100f:0} {load:0.0} {cut * 100f:0}";
                    finite &= cut >= 0f && cut <= 1f && near < 2.4f;
                    if (name == Rims[0].Name) care &= cut == 0f && near < 0.35f;
                    if (pressure >= 2.4f && kmh <= 10f && name != Rims[4].Name) care &= cut == 0f;
                }
                Console.WriteLine($"RIM  {name}, {pressure:0.0} bar:{row}");
            }
        check("a careful driver with road pressure cuts nothing, and level ground cuts at no pressure", care && finite, "up to 10 km/h over all but the stone of 25 cm");

        // By hand: with the ground beside it carrying, a stone gets to the rim when its height and the flattening are the way to the rim together: 19.6 cm high at 3.2 bar, 17.6 at 0.8.
        // One of 20 cm lies near both. It carries a part itself, so it takes a little more than by hand.
        float firm = 0f, soft = 0f;
        int cuts = 0;
        string at = "";
        foreach (float kmh in new[] { 3f, 5f, 10f, 15f, 20f, 30f })
        {
            float hard = Over(High(0.20f), 3.2f, kmh / 3.6f).Cut, little = Over(High(0.20f), 0.8f, kmh / 3.6f).Cut;
            firm = MathF.Max(firm, hard);
            soft = MathF.Max(soft, little);
            if (little > 0f) cuts++;
            at += $"{kmh:0} km/h {hard * 100f:0} and {little * 100f:0} %, ";
        }
        check("a stone 20 cm high cuts a tyre with little air and leaves one with road pressure whole", firm == 0f && soft > 0f && cuts >= 4, $"at 3.2 and 0.8 bar: {at}{cuts} of 6 speeds cut");
        bool low14 = true, high25 = true;
        foreach (float kmh in new[] { 3f, 10f, 30f })
            foreach (float pressure in new[] { 3.2f, 0.8f })
            {
                low14 &= Over(High(0.14f), pressure, kmh / 3.6f).Cut == 0f;
                high25 &= Over(High(0.25f), pressure, kmh / 3.6f).Cut > 0f;
            }
        check("a stone well below the way to the rim cuts at no pressure, one higher than it at every pressure", low14 && high25, "14 and 25 cm high, 3 to 30 km/h, 3.2 and 0.8 bar");

        Func<float, float, float> High(float high) => (x, z) => MathF.Abs(z) < 0.075f && MathF.Abs(x) < 0.075f ? high : 0f;

        // One without air is lower, by its own softer tread and nothing else.
        TyreConfig flat = new DamageModel(VehicleTests.Heavy.Powertrain, tyre, 1, OneWheel.Usual) { Harm = new TruckHarm { Tyres = new[] { 1f } } }.Flat(0);
        float whole = Sits(tyre), empty = Sits(flat);
        check("a cut tyre stands lower because less air lets it in further", empty > 1.6f * whole && empty < DamageModel.RimDepth, $"pressed in {whole * 100f:0.0} cm whole, {empty * 100f:0.0} without air");

        float Sits(TyreConfig its)
        {
            float rate = TyreGive.TreadRate(its, OneWheel.Share);
            for (float into = 0f; into < 0.4f; into += 0.0005f) if (rate * contact.Find(new Shape((x, z) => 0f), new WheelPose { Y = tyre.Radius - into, HeadZ = 1f }).Volume >= OneWheel.Usual) return into;
            return 1f;
        }
    }
}
