using System;
using Offroad;
using Offroad.Core;

/// <summary>Hits on one wheel that no ground gave, found on Forest Track and in Rock Canyon with tyres that give way: docs/plans/tyre-contact.md.</summary>
internal static class HardHitTests
{
    private struct Under : IGround
    {
        public Func<float, float, float> F;
        public float Height(float x, float z) => F(x, z);
    }

    public static void Run(Action<string, bool, string> check)
    {
        TyreConfig tyre = VehicleTests.Heavy.Tyre;
        float usual = VehicleTests.Heavy.DesignMass / 6f * Mathx.Gravity;

        // Out of deep mud, 22.5 cm deep, onto wet earth at 3.5 m/s, as at the end of the second mud hole.
        (float Most, float Step, float Left) Out(bool climbs)
        {
            var w = new Wheel { Grounded = true, Surface = On.WetEarth, Sink = 0.225f, VelLong = 3.5f, Load = usual };
            var under = new Under { F = (x, z) => -w.Sink };
            var contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
            var given = new GivingWheel();
            float share = usual / Mathx.Gravity, rate = TyreGive.TreadRate(tyre, share), body = share - TyreGive.WheelMass, vy = 0f, most = 0f, step = 0f;
            SuspensionConfig spring = SuspensionPreset.All[0].Suspension;
            given.Place(body * Mathx.Gravity / SuspensionModel.SpringRate(spring, share), 0f);
            float y = tyre.Radius - 0.225f - TyreGive.AtLoad - given.Compression;
            for (int i = 0; i < 100; i++)
            {
                float stop = given.Move(vy, spring.Travel * 1.3f, 0.01f);
                TyreTouch t = contact.Find(under, new WheelPose { Y = y + given.Compression, HeadZ = 1f });
                w.Load = TyreGive.Push(rate, t.Volume, -given.Speed);
                most = MathF.Max(most, w.Load);
                float before = w.Sink, up = SuspensionModel.Force(spring, share, given.Compression, given.Pressing);
                w.Grounded = true;
                if (climbs) TyreModel.StepSinkClimbing(tyre, w, usual, 0.01f); else TyreModel.StepSink(tyre, w, usual, 0.01f);
                step = MathF.Max(step, before - w.Sink);
                given.Drive(w.Load, ref up, SuspensionModel.DamperRate(spring, share, given.Pressing), 1f, 0.01f);
                vy += ((up - stop) / body - Mathx.Gravity) * 0.01f;
                y += vy * 0.01f;
            }
            return (most, step, w.Sink);
        }
        var today = Out(false);
        var now = Out(true);
        check("a tyre that gives way climbs out of deep mud instead of being thrown out", now.Most < 3f * usual && now.Step < 0.02f && now.Left < 0.10f && today.Most > 6f * usual,
            $"at most {now.Most / 1000f:0} kN and {now.Step * 1000f:0} mm in a step, {now.Left * 100f:0} cm deep a second later; with the limit at once {today.Most / 1000f:0} kN and {today.Step * 1000f:0} mm");
        var still = new Wheel { Grounded = true, Surface = On.WetEarth, Sink = 0.225f, Load = usual };
        for (int i = 0; i < 100; i++) TyreModel.StepSinkClimbing(tyre, still, usual, 0.01f);
        bool same = true;
        foreach (Surface ground in new[] { On.Rock, On.WetEarth, On.Mud, On.DeepMud })
        {
            Wheel a = new Wheel { Grounded = true, Surface = ground, VelLong = 2f, SlipSpeed = 1f, Load = usual }, b = new Wheel { Grounded = true, Surface = ground, VelLong = 2f, SlipSpeed = 1f, Load = usual };
            for (int i = 0; i < 300; i++) { TyreModel.StepSink(tyre, a, usual, 0.01f); TyreModel.StepSinkClimbing(tyre, b, usual, 0.01f); same &= a.Sink == b.Sink; }
        }
        check("standing at the edge nothing lifts it, and inside one ground it sinks as before, to the bit", still.Sink == 0.225f && same, $"still {still.Sink * 100f:0.0} cm deep");

        // On the flat top of a rock whose side falls away beside or under the tyre.
        var touch = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
        float steepest = 0f, of = 0f;
        foreach (float falls in new[] { 1f, 2f, 4f, 8f, 15f, 30f, 100f })
            for (float edge = -0.19f; edge < 0.2f; edge += 0.0013f)
                foreach (float side in new[] { -1f, 1f })
                {
                    var rock = new Under { F = (x, z) => x * side < edge ? 0f : -MathF.Min(1f, (x * side - edge) * falls) };
                    TyreTouch t = touch.Find(rock, new WheelPose { Y = tyre.Radius - TyreGive.AtLoad, HeadZ = 1f });
                    float steep = MathF.Sqrt(1f + t.SlopeLat * t.SlopeLat + t.SlopeLong * t.SlopeLong);
                    if (t.Volume > 0f && steep > steepest) (steepest, of) = (steep, falls);
                }
        check("a drop beside the tyre does not turn its force to the side", steepest < 1.5f, $"on a flat top the load is at most {steepest:0.00} times what it carries, beside a side that falls {of:0} to 1");
    }
}
