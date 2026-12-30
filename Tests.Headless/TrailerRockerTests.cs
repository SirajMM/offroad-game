using System;
using Offroad.Core;

/// <summary>
/// D34: over humps one axle of the trailer hung at the end of its springs while the rocker still gave it half of the load; its wheels left the ground and came back with a
/// blow. One side of it without Unity: two wheels, their springs and the rocker under a body that turns round the hook. docs/plans/trailer.md.
/// </summary>
internal static class TrailerRockerTests
{
    /// <summary>How often a wheel left the ground, the hardest change of all load from one step to the next, how far the load of all jumps to and fro, usual, and the most one wheel carried while the other hung.</summary>
    private struct Ride { public int Left; public float Blow, Jump; }

    /// <param name="stops">With the rocker as it is now. Without: it halves the load whatever hangs, and a wheel in the air comes up 2 cm with each step.</param>
    private static Ride Over(Func<float, float> ground, Surface on, float load, float speed, bool stops, float way = 30f)
    {
        const float dt = 0.01f, least = 0.001f;
        TrailerSpec t = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
        float half = (t.KerbMass + load) * 0.5f, middle = (t.CentreOfMass.Z * t.KerbMass + t.Load.Z * load) / (t.KerbMass + load), sprung = t.DesignMass / 4f, reach = stops ? t.RockerSwing : 0f, eye = t.Eye.Z, arm = eye - middle;
        // Round the hook: the weight at its arm, and a box as long as the bed.
        float inertia = half * (arm * arm + 5.3f * 5.3f / 12f);
        var w = new[] { new Wheel { Surface = on }, new Wheel { Surface = on } };
        float[] up = new float[2], pushed = new float[2], sank = new float[2], spring = new float[2], still = new float[2], answer = new float[2], own = new float[2];
        // How far the middle of the axles is above where it stands on hard level ground with free springs, by the turn round the hook.
        float turn = 0f, turns = 0f, all = 0f, was = 0f, before = 0f;
        var down = new[] { true, true };
        var ride = new Ride();
        double sum = 0;
        int counted = 0;
        for (int step = 0; step * dt * speed < way + 6f; step++)
        {
            float x = step * dt * speed;
            for (int i = 0; i < 2; i++)
            {
                w[i].VelLong = speed;
                float height = turn * (eye - t.Axles[i]), at = ground(x + t.Axles[i]) - height + (stops ? reach : 0f) - w[i].Sink;
                w[i].Grounded = at > 0f;
                up[i] = Math.Clamp(at, 0f, (t.Suspension.Travel + reach) * 1.3f) - reach;
            }
            float swing = stops ? FreeWheels.Swing(up[0], up[1], reach) : 0f, alone = stops ? FreeWheels.Swing(up[0] + sank[0], up[1] + sank[1], reach) : 0f;
            for (int i = 0; i < 2; i++)
            {
                float last = pushed[i], sign = i == 0 ? 1f : -1f;
                pushed[i] = MathF.Max(0f, up[i] + sign * swing);
                own[i] = step == 0 ? 0f : (MathF.Max(0f, up[i] + sank[i] + sign * alone) - last) / dt;
                spring[i] = w[i].Grounded ? SuspensionModel.Force(t.Suspension, sprung, pushed[i], step == 0 ? 0f : (pushed[i] - last) / dt) : 0f;
                still[i] = w[i].Grounded ? SuspensionModel.Force(t.Suspension, sprung, pushed[i], own[i]) : 0f;
                answer[i] = SuspensionModel.Answer(t.Suspension, sprung, pushed[i], own[i], dt);
            }
            if (!stops && w[0].Grounded && w[1].Grounded)
            {
                spring[0] = spring[1] = 0.5f * (spring[0] + spring[1]);
                still[0] = still[1] = 0.5f * (still[0] + still[1]);
            }
            (before, was, all) = (was, all, 0f);
            float lifts = 0f;
            for (int i = 0; i < 2; i++)
            {
                w[i].Load = spring[i];
                float sink = w[i].Sink;
                if (w[i].Grounded || !stops) TyreModel.StepSink(t.Tyre, w[i], t.SinkLoad, dt, still[i], answer[i]);
                else FreeWheels.Lifted(t.Tyre, w[i], dt);
                if (w[i].Sink > sink) w[i].Sink = MathF.Max(sink, MathF.Min(w[i].Sink, sink + up[i] + reach - least));
                sank[i] = w[i].Sink - sink;
                all += w[i].Load;
                lifts += w[i].Load * (eye - t.Axles[i]);
            }
            turns += (lifts - half * Mathx.Gravity * arm) / inertia * dt;
            turn += turns * dt;
            if (x < 6f) { for (int i = 0; i < 2; i++) down[i] = w[i].Grounded; continue; } // it settles
            for (int i = 0; i < 2; i++)
            {
                if (down[i] && !w[i].Grounded) ride.Left++;
                down[i] = w[i].Grounded;
            }
            ride.Blow = MathF.Max(ride.Blow, MathF.Abs(all - was));
            float jump = (all - 2f * was + before) * 0.25f;
            sum += jump * jump;
            counted++;
        }
        ride.Jump = (float)Math.Sqrt(sum / counted);
        return ride;
    }

    public static void Run(Action<string, bool, string> check)
    {
        // Round ones, 4 m from crest to crest, 0.5 m high. Without an edge at the foot: an edge knocks at any wheel, whatever the rocker does.
        static float Humps(float x) => x < 8f ? 0f : 0.25f * (1f - MathF.Cos((x - 8f) * MathF.PI / 2f));
        string Say(Ride r) => $"{r.Left} times off the ground, {r.Blow / 1000f:0.0} kN at once at most, {r.Jump / 1000f:0.00} to and fro";
        int before = 0, after = 0, worse = 0, drives = 0;
        float jumped = 0f, jumps = 0f;
        foreach (Surface on in new[] { On.Sand, On.Mud, On.DeepMud, On.Gravel })
            foreach (float load in new[] { 0f, 3200f, 4536f })
                foreach (float speed in new[] { 1f, 2f, 3f, 4f })
                {
                    Ride a = Over(Humps, on, load, speed, false), b = Over(Humps, on, load, speed, true);
                    Console.WriteLine($"ROCKER  sinks {on.SinkDepth:0.00} m, {load,4:0} kg, {speed:0} m/s: {Say(a)}; with a stop: {Say(b)}");
                    if (on.SinkDepth <= 0f) continue; // each wheel leaves hard ground once behind each of the 7 crests, with either rocker
                    before += a.Left; after += b.Left; drives++;
                    jumped += a.Jump; jumps += b.Jump;
                    if (b.Jump > a.Jump) worse++;
                }
        check("over humps in soft ground the wheels hop far less with a rocker that has an end", after < before / 3 && worse == 0, $"off the ground {before} times before, {after} now, at least {drives * 14} by the shape of the humps; worse in {worse} of {drives} drives");
        check("and so does the load on them", jumps < jumped * 0.5f, $"to and fro with every step {jumped / drives / 1000f:0.0} kN before, {jumps / drives / 1000f:0.0} now");
        Ride flat = Over(_ => 0f, On.Sand, 3200f, 4f, true);
        check("on level ground nothing of it is felt", flat.Left == 0 && flat.Jump < 50f, Say(flat));

        TyreConfig tyre = VehicleTests.Heavy.Tyre;
        Wheel stands = new Wheel { Sink = 0.12f }, rolls = new Wheel { Sink = 0.12f, VelLong = 2f };
        for (int i = 0; i < 100; i++) { FreeWheels.Lifted(tyre, stands, 0.01f); FreeWheels.Lifted(tyre, rolls, 0.01f); }
        check("a lifted wheel finds its hollow again where it stood, and whole ground further on", stands.Sink == 0.12f && rolls.Sink < 0.12f * 0.05f, $"{stands.Sink * 100f:0.0} cm after a second on the spot, {rolls.Sink * 100f:0.00} after 2 m");
    }
}
