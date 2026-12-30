using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>
/// D35: the wheels of the truck press hard and lightly in turn with every step in loose sand and deep mud. A slice of it without Unity: six wheels towed over level
/// ground at a steady speed under a body free to go up and down, to nod and to roll. On trial with the cure of the trailer: docs/plans/steady-sinking.md.
/// </summary>
internal static class TruckSinkTests
{
    /// <summary>How far the push of all wheels and the tilt by them jump to and fro with every step, N and N m; mean depth, m; what holds it back as a share of its weight, and what share of its weight the wheels carry.</summary>
    private struct Ride { public float Press, Tilt, Sink, Holds, Load; }

    /// <param name="steady">As <c>TruckController.SteadySinking</c> does it; without, as the truck of today.</param>
    private static Ride Tow(Surface ground, int preset, float load, float speed, bool steady, float dt = 0.01f)
    {
        VehicleSpec v = VehicleTests.Heavy;
        SuspensionConfig s = SuspensionPreset.All[preset].Suspension;
        TyreConfig tyre = v.Tyre.Copy();
        tyre.Pressure = SuspensionPreset.All[preset].Pressure;
        float mass = v.KerbMass + load, sprung = v.DesignMass / 6f, usual = v.KerbMass / 6f * Mathx.Gravity, weight = mass * Mathx.Gravity;
        float along = (v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * load) / mass;
        // Of a box as large as the truck; Unity works it out from its parts.
        float overRoll = mass * (2.4f * 2.4f + 1.8f * 1.8f) / 12f, overNod = mass * (7.6f * 7.6f + 1.8f * 1.8f) / 12f;
        var wheels = Enumerable.Range(0, 6).Select(_ => new Wheel { Surface = ground, AngularSpeed = speed / tyre.Radius }).ToArray();
        float[] pushed = new float[6], spring = new float[6], still = new float[6], answer = new float[6], sank = new float[6];
        float height = s.Travel - v.Axles[0].MountHeight + tyre.Radius - 0.05f, rise = 0f, lean = 0.0175f, rolls = 0f, nod = 0f, nods = 0f; // one degree askew
        float X(int i) => v.Axles[i / 2].TrackWidth * (i % 2 == 0 ? -0.5f : 0.5f);
        float Z(int i) => v.Axles[i / 2].Z - along;
        (float, float) press = default, tilt = default;
        double sumPress = 0, sumTilt = 0, sumSink = 0, sumHolds = 0, sumLoad = 0;
        int counted = 0;
        float Jump(ref (float Last, float Before) had, float now)
        {
            float jump = (now - 2f * had.Last + had.Before) * 0.25f;
            had = (now, had.Last);
            return jump;
        }
        for (int step = 0; step < (int)(12f / dt); step++)
        {
            for (int i = 0; i < 6; i++)
            {
                Wheel w = wheels[i];
                float was = pushed[i], drop = height + v.Axles[i / 2].MountHeight + X(i) * lean + Z(i) * nod - tyre.Radius + w.Sink;
                w.Grounded = drop < s.Travel;
                pushed[i] = Math.Clamp(s.Travel - drop, 0f, s.Travel * 1.3f);
                float moves = step == 0 ? 0f : (pushed[i] - was) / dt, alone = moves + (step == 0 ? 0f : sank[i] / dt);
                spring[i] = w.Grounded ? SuspensionModel.Force(s, sprung, pushed[i], moves) : 0f;
                still[i] = w.Grounded ? SuspensionModel.Force(s, sprung, pushed[i], alone) : 0f;
                answer[i] = SuspensionModel.Answer(s, sprung, pushed[i], alone, dt);
            }
            foreach (float[] force in new[] { spring, still })
                for (int l = 0; l < 6; l += 2)
                {
                    float bar = SuspensionModel.AntiRollForce(s, sprung, pushed[l], pushed[l + 1]);
                    if (wheels[l].Grounded) force[l] = MathF.Max(0f, force[l] + bar);
                    if (wheels[l + 1].Grounded) force[l + 1] = MathF.Max(0f, force[l + 1] - bar);
                }
            for (int i = 0; i < 6; i++)
            {
                Wheel w = wheels[i];
                w.Load = w.Grounded ? spring[i] : 0f;
                float sink = w.Sink;
                if (steady) TyreModel.StepSink(tyre, w, usual, dt, still[i], answer[i]);
                else TyreModel.StepSink(tyre, w, usual, dt);
                sank[i] = w.Sink - sink;
                w.VelLong = speed;
            }
            FreeWheels.Step(tyre, wheels, 0f, dt, v.Powertrain.Substeps);
            float up = 0f, turns = 0f, dips = 0f, back = 0f;
            for (int i = 0; i < 6; i++)
            {
                up += wheels[i].Load;
                turns += wheels[i].Load * X(i);
                dips += wheels[i].Load * Z(i);
                back -= wheels[i].ForceLong;
            }
            rise += (up / mass - Mathx.Gravity) * dt;
            rolls += turns / overRoll * dt;
            nods += dips / overNod * dt;
            height += rise * dt;
            lean += rolls * dt;
            nod += nods * dt;
            float a = Jump(ref press, up), b = Jump(ref tilt, turns);
            if (step * dt < 6f) continue;
            sumPress += a * a; sumTilt += b * b; sumSink += wheels.Average(w => w.Sink); sumHolds += back; sumLoad += up;
            counted++;
        }
        return new Ride { Press = (float)Math.Sqrt(sumPress / counted), Tilt = (float)Math.Sqrt(sumTilt / counted), Sink = (float)(sumSink / counted), Holds = (float)(sumHolds / counted / weight), Load = (float)(sumLoad / counted / weight) };
    }

    public static void Run(Action<string, bool, string> check)
    {
        bool Calm(Ride r) => r.Press < 200f && r.Tilt < 200f && MathF.Abs(r.Load - 1f) < 0.01f;
        bool Jumps(Ride r) => r.Press > 10000f || r.Tilt > 10000f;
        (string Name, Surface On)[] soft = { ("sand", On.Sand), ("mud", On.Mud), ("deep mud", On.DeepMud) };
        Console.WriteLine("STEADY  towed over level ground, 9.5 t: load jumping to and fro, kN | tilt of it, kNm | depth, cm | holding back, % of the weight; today, then on trial");
        foreach ((string name, Surface on) in soft)
            foreach (int preset in new[] { 0, 1, 3 })
                foreach (float speed in new[] { 1f, 2f, 3f, 4f, 6f, 8f })
                {
                    Ride a = Tow(on, preset, 0f, speed, false), b = Tow(on, preset, 0f, speed, true);
                    Console.WriteLine($"STEADY  {name,-8} {SuspensionPreset.All[preset].Name,-8} {speed:0} m/s  {a.Press / 1000f,5:0.0} {b.Press / 1000f,5:0.0} | {a.Tilt / 1000f,5:0.0} {b.Tilt / 1000f,5:0.0} | {a.Sink * 100f,5:0.0} {b.Sink * 100f,5:0.0} | {a.Holds * 100f,5:0.0} {b.Holds * 100f,5:0.0}");
                }

        Ride late = Tow(On.Sand, 1, 0f, 4.5f, false), slow = Tow(On.Sand, 1, 0f, 1f, false), now = Tow(On.Sand, 1, 0f, 4.5f, true), creeping = Tow(On.Sand, 1, 0f, 1f, true);
        check("as it is today the wheels jump with every step on sand at 4.5 m/s, not at 1", Jumps(late) && Calm(slow), $"{late.Press / 1000f:0.0} kN, {late.Tilt / 1000f:0.0} kNm; at 1 m/s {slow.Press / 1000f:0.0} and {slow.Tilt / 1000f:0.0}");
        var shaking = new List<string>();
        int drives = 0;
        foreach ((string name, Surface on) in soft.Concat(new[] { ("snow", On.Snow), ("grass", On.Grass), ("wet earth", On.WetEarth), ("gravel", On.Gravel) }))
            for (int preset = 0; preset < SuspensionPreset.All.Length; preset++)
                foreach (float load in new[] { 0f, 2900f, 4600f })
                    foreach (float speed in new[] { 0f, 1f, 3f, 4.5f, 8f, 12f })
                    {
                        Ride r = Tow(on, preset, load, speed, true);
                        drives++;
                        if (!Calm(r)) shaking.Add($"{name}, {SuspensionPreset.All[preset].Name}, {load} kg, {speed} m/s: {r.Press:0} N, {r.Tilt:0} N m, carries {r.Load:0.00}");
                    }
        check("on trial they are calm on every ground, with every setup and load, at every speed", shaking.Count == 0, shaking.Count == 0 ? $"{drives} drives" : $"{shaking.Count} of {drives}: " + string.Join("; ", shaking.Take(12)));
        check("on trial they sink at speed as deep as today where nothing jumps", MathF.Abs(now.Sink - slow.Sink) < 0.003f && MathF.Abs(creeping.Sink - slow.Sink) < 0.002f, $"{now.Sink * 100f:0.0} cm at 4.5 m/s, {creeping.Sink * 100f:0.0} at 1; today {late.Sink * 100f:0.0} and {slow.Sink * 100f:0.0}");
        Ride fine = Tow(On.Sand, 1, 0f, 4.5f, true, 0.001f);
        check("a tenth of the step gives the same", MathF.Abs(fine.Sink - now.Sink) < 0.002f && MathF.Abs(fine.Holds - now.Holds) < 0.005f, $"{fine.Sink * 100f:0.0} and {now.Sink * 100f:0.0} cm");
    }
}
