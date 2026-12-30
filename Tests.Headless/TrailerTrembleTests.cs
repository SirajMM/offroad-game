using System;
using System.Linq;
using Offroad.Core;

/// <summary>
/// D33: the loaded trailer jumped from side to side with every step on soft ground. A slice of it without Unity: its four wheels, rocker and bar on level
/// ground, free to go up and down, sideways and to roll. docs/results/2026-12-30-computer-trailer-trembling.md.
/// </summary>
internal static class TrailerTrembleTests
{
    private const float Dt = 0.01f;

    /// <summary>How far roll rate, the push of the wheels and the sideways push jump to and fro with every step, how deep it is at the end, and what share of its weight it carried.</summary>
    private struct Shake { public float Roll, Press, Side, Sink, Load; }

    /// <param name="together">Sinking and spring worked out together, as the trailer does now.</param>
    private static Shake Drive(TrailerSpec t, Surface ground, float load, float speed, bool together, float seconds = 8f, float dt = Dt)
    {
        float mass = t.KerbMass + load, middle = (t.CentreOfMass.Y * t.KerbMass + t.Load.Y * load) / mass, sprung = t.DesignMass / 4f, weight = mass * Mathx.Gravity;
        // Unity spreads the weight evenly over the boxes; the biggest decides.
        float inertia = mass * (2.4f * 2.4f + 0.64f * 0.64f) / 12f;
        var wheels = Enumerable.Range(0, 4).Select(_ => new Wheel { Surface = ground, AngularSpeed = speed / t.Tyre.Radius }).ToArray();
        var pushed = new float[4];
        var spring = new float[4];
        var still = new float[4];
        var answer = new float[4];
        var sank = new float[4];
        // Its springs hardly pushed in, one degree askew.
        float height = t.Suspension.Travel - t.MountHeight + t.Tyre.Radius - 0.02f, rise = 0f, lean = 0.0175f, rolls = 0f, aside = 0f;
        (float, float) roll = default, press = default, side = default;
        double sumRoll = 0, sumPress = 0, sumSide = 0, sumLoad = 0;
        int steps = (int)(seconds / dt), counted = 0;
        float Jump(ref (float Last, float Before) had, float now)
        {
            float jump = (now - 2f * had.Last + had.Before) * 0.25f;
            had = (now, had.Last);
            return jump;
        }
        for (int s = 0; s < steps; s++)
        {
            for (int i = 0; i < 4; i++)
            {
                Wheel w = wheels[i];
                float x = t.TrackWidth * (i % 2 == 0 ? -0.5f : 0.5f), was = pushed[i], drop = height + t.MountHeight + x * lean - t.Tyre.Radius + w.Sink;
                w.Grounded = drop < t.Suspension.Travel;
                pushed[i] = Math.Clamp(t.Suspension.Travel - drop, 0f, t.Suspension.Travel * 1.3f);
                float moves = s == 0 ? 0f : (pushed[i] - was) / dt;
                spring[i] = w.Grounded ? SuspensionModel.Force(t.Suspension, sprung, pushed[i], moves) : 0f;
                float alone = moves + (s == 0 ? 0f : sank[i] / dt);
                still[i] = w.Grounded ? SuspensionModel.Force(t.Suspension, sprung, pushed[i], alone) : 0f;
                answer[i] = together ? SuspensionModel.Answer(t.Suspension, sprung, pushed[i], alone, dt) : 0f;
            }
            foreach (float[] force in new[] { spring, still })
            {
                // On level ground the rocker never comes to its stop, so it halves the load.
                for (int l = 0; l < 2; l++) if (wheels[l].Grounded && wheels[l + 2].Grounded) force[l] = force[l + 2] = 0.5f * (force[l] + force[l + 2]);
                for (int l = 0; l < 4; l += 2)
                {
                    float bar = SuspensionModel.AntiRollForce(t.Suspension, sprung, pushed[l], pushed[l + 1]);
                    if (wheels[l].Grounded) force[l] = MathF.Max(0f, force[l] + bar);
                    if (wheels[l + 1].Grounded) force[l + 1] = MathF.Max(0f, force[l + 1] - bar);
                }
            }
            float arm = middle + height;
            for (int i = 0; i < 4; i++)
            {
                Wheel w = wheels[i];
                w.Load = w.Grounded ? spring[i] : 0f;
                float sink = w.Sink;
                TyreModel.StepSink(t.Tyre, w, t.SinkLoad, dt, still[i], answer[i]);
                sank[i] = w.Sink - sink;
                (w.VelLong, w.VelLat) = (speed, aside + arm * rolls);
            }
            FreeWheels.Step(t.Tyre, wheels, 0f, dt, 4);
            float up = 0f, across = 0f, turns = 0f;
            for (int i = 0; i < 4; i++)
            {
                up += wheels[i].Load;
                across += wheels[i].ForceLat;
                turns += wheels[i].Load * t.TrackWidth * (i % 2 == 0 ? -0.5f : 0.5f);
            }
            rise += (up / mass - Mathx.Gravity) * dt;
            aside += across / mass * dt;
            rolls += (turns + across * arm) / inertia * dt;
            // The middle of the weight goes up and down and the body turns round it.
            lean += rolls * dt;
            height += rise * dt;
            float a = Jump(ref roll, rolls), b = Jump(ref press, up), c = Jump(ref side, across);
            if (s * dt < 2f) continue;
            sumRoll += a * a; sumPress += b * b; sumSide += c * c; sumLoad += up;
            counted++;
        }
        float Usual(double sum) => (float)Math.Sqrt(sum / counted);
        return new Shake { Roll = Usual(sumRoll), Press = Usual(sumPress), Side = Usual(sumSide), Sink = wheels.Average(w => w.Sink), Load = (float)(sumLoad / counted / weight) };
    }

    public static void Run(Action<string, bool, string> check)
    {
        TrailerSpec Cargo(Action<TrailerSpec> change = null) { TrailerSpec t = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre); change?.Invoke(t); return t; }
        string Say(Shake s) => $"pressing {s.Press / 1000f:0.0} kN and rolling {s.Roll:0.0000} rad/s to and fro, {s.Sink * 1000f:0} mm deep";
        bool Calm(Shake s) => s.Press < 100f && s.Roll < 0.001f && s.Side < 100f && Math.Abs(s.Load - 1f) < 0.01f;
        bool Jumps(Shake s) => s.Press > 20000f || s.Roll > 0.05f; // up and down or from side to side, by how it began
        const float rocks = 3200f, pace = 4.5f; // kg, m/s: as down the Sand Pit

        // Where it comes from: the wheel hears one step late what its own sinking takes off it.
        Shake late = Drive(Cargo(), On.Sand, rocks, pace, false), slow = Drive(Cargo(), On.Sand, rocks, 1f, false), fine = Drive(Cargo(), On.Sand, rocks, pace, false, 8f, 0.001f);
        check("a wheel that hears of its damper one step late jumps on sand at 4.5 m/s, not at 1", Jumps(late) && Calm(slow), $"{Say(late)}; at 1 m/s {Say(slow)}");
        check("smaller steps do not help against that", Jumps(fine), $"a tenth of the step: {Say(fine)}");
        Shake grip = Drive(Cargo(t => { t.Tyre.Stiffness *= 0.25f; t.Tyre.Damping *= 0.25f; }), On.Sand, rocks, pace, false), free = Drive(Cargo(t => t.Suspension.BumpDamping = t.Suspension.ReboundDamping = 0f), On.Sand, rocks, pace, false), hard = Drive(Cargo(), On.Gravel, rocks, pace, false);
        check("it hangs on damper and soft ground, not on the sideways force of the tyres", Jumps(grip) && Calm(free) && Calm(hard), $"tread a quarter as stiff: {Say(grip)}; no dampers: {Say(free)}; gravel: {Say(hard)}");

        // And that it is gone.
        var shaking = new System.Collections.Generic.List<string>();
        int drives = 0;
        foreach (Surface on in new[] { On.Sand, On.Mud, On.DeepMud, On.Snow, On.Grass, On.Gravel })
            foreach (float load in new[] { 0f, rocks, 4536f })
                foreach (float speed in new[] { 0f, 1f, 2f, 3f, pace, 6f, 8f, 12f })
                {
                    Shake s = Drive(Cargo(), on, load, speed, true, 6f);
                    drives++;
                    if (!Calm(s)) shaking.Add($"{on.SinkDepth} m, {load} kg, {speed} m/s: {Say(s)}");
                }
        check("sinking and spring worked out together: the trailer is calm on every ground at every speed", shaking.Count == 0, shaking.Count == 0 ? $"{drives} drives" : string.Join("; ", shaking));
        Shake now = Drive(Cargo(), On.Sand, rocks, 1f, true);
        // By the list of grounds: a wheel carries a quarter of the weight, and sinks by that over the usual load.
        float worked = On.Sand.SinkDepth * (1f - 0.35f * Cargo().Tyre.Softness) * (4594f + rocks) * Mathx.Gravity / 4f / Cargo().SinkLoad;
        check("and it sinks as deep as it did where nothing trembled, which is what its weight asks for", Math.Abs(now.Sink - slow.Sink) < 0.002f && Math.Abs(now.Sink - worked) < 0.002f, $"{now.Sink * 1000f:0.0} mm, before {slow.Sink * 1000f:0.0}, worked out {worked * 1000f:0.0}");
        Shake tiny = Drive(Cargo(), On.Sand, rocks, pace, true, 8f, 0.001f), usual = Drive(Cargo(), On.Sand, rocks, pace, true);
        check("a tenth of the step gives the same", Math.Abs(tiny.Sink - usual.Sink) < 0.002f && Calm(tiny), $"{Say(usual)}; {Say(tiny)}");

        // The truck does not hand in what its springs do; for it every bit has to stay.
        var a = new Wheel { Grounded = true, Surface = On.Sand, VelLong = 3f, RutAhead = 0.02f };
        var b = new Wheel { Grounded = true, Surface = On.Sand, VelLong = 3f, RutAhead = 0.02f };
        TyreConfig tyre = VehicleTests.Heavy.Tyre;
        bool same = true;
        for (int i = 0; i < 300; i++)
        {
            a.Load = b.Load = 15000f + 9000f * MathF.Sin(i * 0.3f);
            TyreModel.StepSink(tyre, a, 15500f, Dt);
            float depth = On.Sand.SinkDepth * (1f - 0.35f * tyre.Softness), max = MathF.Min(depth * 2.5f, 0.8f * tyre.Radius), target = MathF.Max(depth * Mathx.Clamp(b.Load / 15500f, 0f, 1.6f), MathF.Min(b.RutAhead, max));
            b.Sink += (target - b.Sink) * Mathx.Clamp01((MathF.Abs(b.VelLong) / tyre.Radius + (b.Sink < target ? 1.5f : 0f)) * Dt);
            b.Sink = Mathx.Clamp(b.Sink, 0f, max);
            same &= a.Sink == b.Sink;
        }
        check("under the truck a wheel sinks to the bit as before", same, $"{a.Sink * 1000f:0.000} mm after 300 steps");
    }
}
