using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>
/// The wheels of the trailer on measured soils and on tyres that give way, a slice of it without Unity: four wheels, rocker and bar under a body that turns up and down round the hook and rolls, towed through fresh ground or through
/// the track of a truck. docs/plans/trailer-wheels.md.
/// </summary>
internal static class TrailerSoilTests
{
    private const float Dt = 0.01f, Cell = 0.05f;

    /// <summary>Which trials are on; and whether the sinking hears of what it takes off the load one step late.</summary>
    internal readonly struct Way
    {
        public readonly bool Soil, Giving, Late;
        public Way(bool soil, bool giving, bool late = false) { Soil = soil; Giving = giving; Late = late; }
    }

    /// <summary>On average over the way: how deep each wheel stands, m, what it carries, N, what holds the trailer back as a share of what its wheels carry; how far the load of all wheels jumps to and fro with every step, N, the most and the least one wheel carried, what the hook carries, N, and how much of that only because it pulls above the ground.</summary>
    internal struct Trip { public float[] Sink, Load, Drag; public float Share, Jumps, Most, Least, Hook, Pulled; }

    private readonly struct Floor : IGround
    {
        private readonly Func<float, float> _height;
        public Floor(Func<float, float> height) => _height = height;
        public float Height(float x, float z) => _height == null ? 0f : _height(z);
    }

    /// <param name="rut">How deep a truck has pressed the track already, m.</param>
    /// <param name="tracks">The ground keeps the track of a wheel for the next one. Off, each treads untouched ground, as on the soft roads with ruts switched off.</param>
    /// <param name="bumps">Height of the ground along the way, or null.</param>
    internal static Trip Tow(Surface ground, Soil soil, float load, float bar, float speed, Way way, float rut = 0f, Func<float, float> bumps = null, float far = 20f, float dt = Dt, float lean = 0.01f, bool tracks = true)
    {
        TrailerSpec t = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
        t.Tyre.Pressure = bar;
        TyreConfig tyre = t.Tyre;
        SuspensionConfig s = t.Suspension;
        var bed = way.Soil && soil != null ? new SoilBed(soil, tyre) : null;
        float mass = t.KerbMass + load, sprung = t.DesignMass / 4f, swing = t.RockerSwing, eye = t.Eye.Z;
        float behind = (t.CentreOfMass.Z * t.KerbMass + t.Load.Z * load) / mass; // of its weight before the axles
        float body = way.Giving ? mass - 4f * TyreGive.WheelMass : mass, arm = eye - (way.Giving ? behind * mass / body : behind);
        float overNod = body * arm * arm + body * (5.3f * 5.3f + 0.64f * 0.64f) / 12f, overRoll = body * (2.4f * 2.4f + 0.64f * 0.64f) / 12f;
        Wheel[] wheels = Enumerable.Range(0, 4).Select(_ => new Wheel { Surface = ground, Soil = bed, AngularSpeed = speed / tyre.Radius }).ToArray();
        GivingWheel[] given = Enumerable.Range(0, 4).Select(_ => new GivingWheel()).ToArray();
        var contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
        float rate = TyreGive.TreadRate(tyre, t.DesignMass / 4f);
        float[] at = new float[4], pushed = new float[4], spring = new float[4], still = new float[4], answer = new float[4], sank = new float[4], damper = new float[4], stop = new float[4];
        float[][] track = { new float[1200], new float[1200] };
        foreach (float[] side in track) Array.Fill(side, rut);
        float X(int i) => t.TrackWidth * (i % 2 == 0 ? -0.5f : 0.5f);
        float Z(int i) => t.Axles[i / 2];
        float Share(int i) => (eye - Z(i)) / eye; // how far a wheel goes up when the middle of the axles does by one
        // Nearly at rest.
        float height = s.Travel - t.MountHeight + tyre.Radius - mass * Mathx.Gravity / 4f / SuspensionModel.SpringRate(s, sprung), rise = 0f, rolls = 0f, x = 10f, last = 0f, before = 0f;
        foreach (GivingWheel g in given) g.Place(swing + 0.08f, 0f);
        foreach (Wheel w in wheels) w.Sink = rut;
        float highest = swing + (s.Travel + swing) * 1.3f - swing;
        float hung = 0f, heavier = way.Giving ? TyreGive.WithoutWheels(mass, 4) : 1f;
        var trip = new Trip { Sink = new float[4], Load = new float[4], Drag = new float[4], Least = float.MaxValue };
        bool[] free = new bool[2];
        int counted = 0, steps = (int)((far + 8f) / MathF.Max(speed, 0.5f) / dt);
        double jumps = 0;
        for (int step = 0; step < steps; step++)
        {
            for (int i = 0; i < 4; i++)
            {
                Wheel w = wheels[i];
                float mount = height * Share(i) + (1f - Share(i)) * (s.Travel - t.MountHeight + tyre.Radius - 0.06f) + t.MountHeight + X(i) * lean, ahead = (x + Z(i) + tyre.Radius + 0.15f) / Cell;
                w.RutAhead = !tracks ? 0f : Mathx.Lerp(track[i % 2][(int)ahead], track[i % 2][(int)ahead + 1], ahead - (int)ahead);
                if (way.Giving)
                {
                    stop[i] = given[i].Move(rise * Share(i) + X(i) * rolls, highest, dt);
                    at[i] = given[i].Compression - swing;
                    float hub = mount - (s.Travel - at[i]);
                    TyreTouch touch = contact.Find(new Floor(bumps), new WheelPose { X = X(i), Y = hub + w.Sink, Z = x + Z(i), HeadX = 0f, HeadZ = 1f });
                    float closing = touch.SlopeLong * speed - given[i].Speed, push = TyreGive.Push(rate, touch.Volume, closing);
                    w.Grounded = push > 0f;
                    w.Load = push * MathF.Sqrt(1f + touch.SlopeLong * touch.SlopeLong);
                    still[i] = w.Load;
                    answer[i] = GivingRocker.Answer(rate, tyre, touch.Volume);
                }
                else
                {
                    float drop = mount - tyre.Radius + w.Sink;
                    w.Grounded = drop < s.Travel + swing;
                    at[i] = Math.Clamp(s.Travel + swing - drop, 0f, (s.Travel + swing) * 1.3f) - swing;
                }
            }
            for (int side = 0; side < 2; side++)
            {
                int rear = side + 2;
                if (way.Giving)
                {
                    (float front, float back, float frontSpeed, float backSpeed, bool turns) = GivingRocker.Pushed(given[side], given[rear], swing);
                    (pushed[side], pushed[rear], free[side]) = (front, back, turns);
                    spring[side] = SuspensionModel.Force(s, sprung, front, frontSpeed);
                    spring[rear] = SuspensionModel.Force(s, sprung, back, backSpeed);
                    damper[side] = SuspensionModel.DamperRate(s, sprung, frontSpeed);
                    damper[rear] = SuspensionModel.DamperRate(s, sprung, backSpeed);
                    continue;
                }
                float swings = FreeWheels.Swing(at[side], at[rear], swing), alone = FreeWheels.Swing(at[side] + sank[side], at[rear] + sank[rear], swing);
                foreach ((int i, float own, float without) in new[] { (side, swings, alone), (rear, -swings, -alone) })
                {
                    float was = pushed[i];
                    pushed[i] = MathF.Max(0f, at[i] + own);
                    float moves = step == 0 ? 0f : (pushed[i] - was) / dt, steady = step == 0 ? 0f : (MathF.Max(0f, at[i] + sank[i] + without) - was) / dt;
                    spring[i] = wheels[i].Grounded ? SuspensionModel.Force(s, sprung, pushed[i], moves) : 0f;
                    still[i] = wheels[i].Grounded ? SuspensionModel.Force(s, sprung, pushed[i], steady) : 0f;
                    answer[i] = SuspensionModel.Answer(s, sprung, pushed[i], steady, dt);
                }
            }
            for (int l = 0; l < 4; l += 2)
            {
                float bar2 = SuspensionModel.AntiRollForce(s, sprung, pushed[l], pushed[l + 1]);
                foreach (float[] force in way.Giving ? new[] { spring } : new[] { spring, still })
                {
                    if (way.Giving || wheels[l].Grounded) force[l] = MathF.Max(0f, force[l] + bar2);
                    if (way.Giving || wheels[l + 1].Grounded) force[l + 1] = MathF.Max(0f, force[l + 1] - bar2);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                Wheel w = wheels[i];
                if (!way.Giving) w.Load = w.Grounded ? spring[i] : 0f;
                w.VelLong = speed;
                float sink = w.Sink;
                if (!w.Grounded) FreeWheels.Lifted(tyre, w, dt);
                else if (way.Giving && !way.Late) GivingRocker.Sink(tyre, w, t.SinkLoad, dt, answer[i]);
                else if (way.Late) TyreModel.StepSinkClimbing(tyre, w, t.SinkLoad, dt);
                else if (w.Soil != null) SoilSinking.Step(tyre, w, dt, still[i], answer[i]);
                else TyreModel.StepSink(tyre, w, t.SinkLoad, dt, still[i], answer[i]);
                sank[i] = w.Sink - sink;
            }
            FreeWheels.Step(tyre, wheels, 0f, dt, 4);

            float all = wheels.Sum(w => w.Load), up = 0f, turnsOver = 0f, lifts = 0f;
            if (way.Giving) for (int side = 0; side < 2; side++) GivingRocker.Drive(given[side], given[side + 2], wheels[side].Load, wheels[side + 2].Load, ref spring[side], ref spring[side + 2], damper[side], damper[side + 2], free[side], 1f, dt);
            for (int i = 0; i < 4; i++)
            {
                float gives = way.Giving ? spring[i] - stop[i] : wheels[i].Load;
                lifts += gives;
                up += gives * (eye - Z(i));
                turnsOver += gives * X(i);
            }
            // The hook pulls above the ground that holds the wheels back: that takes weight off the wheels and puts it on the hook.
            float lifted = up;
            for (int i = 0; i < 4; i++) up -= wheels[i].ForceLong * (t.Eye.Y - t.MountHeight + s.Travel - at[i] + tyre.Radius - wheels[i].Sink);
            lifted = (up - lifted) / eye;
            float nods = (up - body * Mathx.Gravity * arm) / overNod;
            rise += nods * dt * eye;
            rolls += turnsOver / overRoll * dt;
            // What a joint gives Unity's body, which is as heavy as all of it and gets the springs as much larger: it holds the ring where it is.
            float joint = mass * (nods * arm + Mathx.Gravity) - heavier * lifts - (heavier - 1f) * hung;
            hung = GivingHook.Carries(hung, joint, heavier);
            height += rise * dt;
            lean += rolls * dt;
            x += speed * dt;
            for (int i = 0; i < 4; i++)
            {
                if (!wheels[i].Grounded || wheels[i].Sink < 0.002f) continue;
                float r = tyre.Radius, sink = wheels[i].Sink, half = MathF.Sqrt(2f * r * sink - sink * sink), hub = x + Z(i);
                for (int k = (int)((hub - half) / Cell) + 1; k * Cell < hub + half; k++)
                {
                    float off = k * Cell - hub;
                    track[i % 2][k] = MathF.Max(track[i % 2][k], sink - (r - MathF.Sqrt(r * r - off * off)));
                }
            }
            float jump = (all - 2f * last + before) * 0.25f;
            (before, last) = (last, all);
            if (step * dt < MathF.Max(3f, 6f / MathF.Max(speed, 0.5f))) continue;
            counted++;
            jumps += jump * jump;
            trip.Hook += joint;
            trip.Pulled += lifted;
            for (int i = 0; i < 4; i++)
            {
                trip.Sink[i] += wheels[i].Sink;
                trip.Load[i] += wheels[i].Load;
                trip.Drag[i] -= wheels[i].ForceLong;
                trip.Most = MathF.Max(trip.Most, wheels[i].Load);
                trip.Least = MathF.Min(trip.Least, wheels[i].Load);
            }
        }
        trip.Share = trip.Drag.Sum() / trip.Load.Sum();
        for (int i = 0; i < 4; i++) { trip.Sink[i] /= counted; trip.Load[i] /= counted; trip.Drag[i] /= counted; }
        trip.Hook /= counted;
        trip.Pulled /= counted;
        trip.Jumps = (float)Math.Sqrt(jumps / counted);
        return trip;
    }

    private static readonly (string Name, Soil Soil, Surface On, string Published)[] Soils =
        { ("sand", Soil.Sand, On.Sand, "0.2-0.4"), ("wet earth", Soil.SandyLoam, On.WetEarth, "0.04-0.08"), ("mud", Soil.LeanClay, On.Mud, "0.1-0.35 j"), ("deep mud", Soil.HeavyClay, On.DeepMud, "0.1-0.35 j") };

    /// <summary>One free wheel of the truck that carries this load through fresh ground: depth, m, and what holds it back, as a share of the load.</summary>
    private static (float Sink, float Drag) TruckWheel(Surface on, Soil soil, float load, float bar, float rut)
    {
        TyreConfig tyre = VehicleTests.Heavy.Tyre.Copy();
        tyre.Pressure = bar;
        var w = new Wheel { Surface = on, Soil = soil == null ? null : new SoilBed(soil, tyre), Grounded = true, Load = load, VelLong = 1.5f, RutAhead = rut, AngularSpeed = 1.5f / tyre.Radius };
        for (int i = 0; i < 1500; i++) { TyreModel.StepSink(tyre, w, VehicleTests.Heavy.KerbMass / 6f * Mathx.Gravity, Dt); FreeWheels.Step(tyre, new[] { w }, 0f, Dt, 4); }
        return (w.Sink, -w.ForceLong / load);
    }

    public static void Table()
    {
        foreach (var (name, soil, on, published) in Soils)
            foreach (float load in new[] { 0f, 2905f, 4536f })
                foreach (float rut in new[] { -1f, 0f, 1f })
                {
                    float per = (4594f + load) * Mathx.Gravity * (4.4f - 0.32f) / 4.4f / 4f;
                    (float deepNow, _) = TruckWheel(on, null, 20300f, 2.4f, 0f);
                    (float deepSoil, _) = TruckWheel(on, soil, 20300f, 2.4f, 0f);
                    string line = $"{name,-9} {load,5:0} kg {(rut > 0f ? "in track" : rut < 0f ? "no tracks" : "fresh   ")} {per / 1000f:0.0} kN a wheel; published {published}";
                    foreach (Way way in new[] { new Way(false, false), new Way(true, false), new Way(false, true), new Way(true, true), new Way(true, true, true) })
                    {
                        float there = rut > 0f ? (way.Soil ? deepSoil : deepNow) : 0f;
                        Trip a = Tow(on, soil, load, 2.4f, 1.5f, way, there, tracks: rut >= 0f);
                        line += $" | {(way.Soil ? "soil" : "now")}{(way.Giving ? "+give" : "")}{(way.Late ? " late" : "")} {a.Share:0.000} {a.Sink[0] * 100f:0.0}/{a.Sink[2] * 100f:0.0} cm {a.Load[0] / 1000f:0.0}/{a.Load[2] / 1000f:0.0} j{a.Jumps:0}";
                    }
                    var one = TruckWheel(on, null, per, 2.4f, 0f); var two = TruckWheel(on, soil, per, 2.4f, 0f);
                    Console.WriteLine(line + $" || truck wheel now {one.Drag:0.000} {one.Sink * 100f:0.0}, soil {two.Drag:0.000} {two.Sink * 100f:0.0}");
                }
    }

    /// <summary>What is known to lie outside the published range, as share of the load: docs/technical-debt.md, D42 and D43. It must not drift.</summary>
    private static readonly Dictionary<string, (float Low, float High)> Allowed = new Dictionary<string, (float, float)>
        { ["sand"] = (0.2f, 0.4f), ["wet earth"] = (0.10f, 0.125f), ["mud"] = (0.1f, 0.36f), ["deep mud"] = (0.25f, 0.50f) };

    public static void Run(Action<string, bool, string> check)
    {
        SameAsTruck(check);
        Calm(check);
        Rocker(check);
        AtRest(check);
        Hook(check);
        NoGarbage(check);
    }

    private static void SameAsTruck(Action<string, bool, string> check)
    {
        foreach (bool giving in new[] { false, true })
            foreach (var (name, soil, on, _) in Soils)
            {
                float worst = 0f, least = float.MaxValue, most = 0f, pulled = 0f;
                bool heavier = true;
                string line = "";
                foreach (float load in new[] { 0f, 2905f, 4536f })
                {
                    Trip a = Tow(on, soil, load, 2.4f, 1.5f, new Way(true, giving));
                    for (int i = 0; i < 2; i++)
                    {
                        (float sink, float drag) = TruckWheel(on, soil, a.Load[i], 2.4f, 0f);
                        worst = MathF.Max(worst, MathF.Max(MathF.Abs(a.Sink[i] / sink - 1f), MathF.Abs(a.Drag[i] / a.Load[i] / drag - 1f)));
                    }
                    (least, most) = (MathF.Min(least, a.Share), MathF.Max(most, a.Share));
                    heavier &= a.Drag.Sum() > pulled;
                    pulled = a.Drag.Sum();
                    line += $" {load:0} kg {a.Share:0.000} ({pulled / 1000f:0.0} kN), {a.Sink[0] * 100f:0.0} and {a.Sink[2] * 100f:0.0} cm;";
                }
                string what = name + (giving ? ", tyres that give way" : "");
                check($"on measured soil a front wheel of the trailer sinks and drags as a free wheel of the truck does: {what}", worst < 0.02f, $"differs by at most {worst * 100f:0.0}%");
                (float low, float high) = Allowed[name];
                check($"and the trailer drags as load and soil say: {what}", heavier && least >= low && most <= high, line.Trim());
            }
    }

    private static void Calm(Action<string, bool, string> check)
    {
        foreach (bool giving in new[] { false, true })
        {
            float worst = 0f;
            string where = "";
            foreach (var (name, soil, on, _) in Soils)
                foreach (float load in new[] { 0f, 3200f, 4536f })
                    foreach (float bar in new[] { 1f, 3.2f })
                        foreach (float speed in new[] { 0.3f, 4.5f, 8f, 12f })
                            foreach (bool measured in giving ? new[] { true, false } : new[] { true })
                            {
                                Trip a = Tow(on, soil, load, bar, speed, new Way(measured, giving), 0f, null, MathF.Min(36f, 8f * speed));
                                float share = a.Jumps / a.Load.Sum();
                                if (share > worst || float.IsNaN(share)) (worst, where) = (share, $"{name}{(measured ? "" : " as today")}, {load:0} kg, {bar:0.0} bar, {speed * 3.6f:0} km/h");
                            }
            check($"no wheel of the trailer presses hard and lightly in turn{(giving ? ", tyres that give way" : "")}", worst < 0.005f, $"to and fro with every step at most {worst * 100f:0.00}% of the load: {where}");
        }
    }

    private static void Rocker(Action<string, bool, string> check)
    {
        TrailerSpec t = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
        float swing = t.RockerSwing, sprung = t.DesignMass / 4f, weight = TyreGive.WheelMass * Mathx.Gravity;
        (GivingWheel Front, GivingWheel Rear, bool Free) After(float front, float rear, float up, float ground, int steps)
        {
            var a = new GivingWheel(); var b = new GivingWheel();
            a.Place(front, up); b.Place(rear, -up);
            bool free = false;
            for (int i = 0; i < steps; i++)
            {
                a.Move(0f, 1f, Dt); b.Move(0f, 1f, Dt);
                (float pa, float pb, float va, float vb, bool turns) = GivingRocker.Pushed(a, b, swing);
                free = turns;
                float sa = SuspensionModel.Force(t.Suspension, sprung, pa, va), sb = SuspensionModel.Force(t.Suspension, sprung, pb, vb);
                GivingRocker.Drive(a, b, ground, ground, ref sa, ref sb, SuspensionModel.DamperRate(t.Suspension, sprung, va), SuspensionModel.DamperRate(t.Suspension, sprung, vb), turns, 1f, Dt);
            }
            return (a, b, free);
        }
        float level = swing + 0.10f, holds = SuspensionModel.Force(t.Suspension, sprung, 0.10f, 0f) + weight;
        var turned = After(level, level, 0.5f, holds, 5);
        check("a rocker that turns brakes neither wheel", turned.Free && MathF.Abs(turned.Front.Speed - 0.5f) < 1e-3f && MathF.Abs(turned.Rear.Speed + 0.5f) < 1e-3f, $"{turned.Front.Speed:0.0000} and {turned.Rear.Speed:0.0000} m/s after 5 steps, 0.5 each way before");
        var stopped = After(level + 0.05f, level - 0.05f, 0.5f, holds, 5);
        check("and at its stop each spring is its own", !stopped.Free && stopped.Front.Speed < 0.4f, $"{stopped.Front.Speed:0.000} and {stopped.Rear.Speed:0.000} m/s");
    }

    private static void AtRest(Action<string, bool, string> check)
    {
        TrailerSpec t = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
        float swing = t.RockerSwing, sprung = t.DesignMass / 4f, weight = TyreGive.WheelMass * Mathx.Gravity, most = (t.Suspension.Travel + swing) * 1.3f, rate = TyreGive.TreadRate(t.Tyre, sprung);
        var contact = new TyreContact(t.Tyre.Radius, t.Tyre.Width, 5, 9);
        float worst = 0f;
        bool found = true, hangs = true;
        foreach (float[] stone in new[] { new[] { 0f, 0f, 0f, 0f }, new[] { 0.05f, 0f, 0f, 0f }, new[] { 0.2f, 0f, 0f, 0.1f }, new[] { -1f, 0f, 0f, 0f }, new[] { -1f, -1f, -1f, -1f } })
        {
            float Ground(int i, float up)
            {
                float height = stone[i];
                TyreTouch touch = contact.Find(new Floor(_ => height), new WheelPose { Y = t.Tyre.Radius - 0.12f - swing + up, HeadX = 0f, HeadZ = 1f });
                return TyreGive.Push(rate, touch.Volume, 0f);
            }
            var at = new float[4];
            found &= GivingRocker.Rest(at, Ground, t.Suspension, sprung, swing, most, weight);
            if (stone[0] < 0f) hangs &= at[0] < 0.5f * swing + 0.12f;
            GivingWheel[] g = at.Select(u => { var w = new GivingWheel(); w.Place(u, 0f); return w; }).ToArray();
            for (int step = 0; step < 100; step++)
            {
                var spring = new float[4]; var pushed = new float[4]; var damper = new float[4]; var free = new bool[2]; var ground = new float[4];
                for (int i = 0; i < 4; i++) { g[i].Move(0f, most, Dt); ground[i] = Ground(i, g[i].Compression); }
                for (int s = 0; s < 2; s++)
                {
                    float va, vb;
                    (pushed[s], pushed[s + 2], va, vb, free[s]) = GivingRocker.Pushed(g[s], g[s + 2], swing);
                    (spring[s], spring[s + 2]) = (SuspensionModel.Force(t.Suspension, sprung, pushed[s], va), SuspensionModel.Force(t.Suspension, sprung, pushed[s + 2], vb));
                    (damper[s], damper[s + 2]) = (SuspensionModel.DamperRate(t.Suspension, sprung, va), SuspensionModel.DamperRate(t.Suspension, sprung, vb));
                }
                for (int l = 0; l < 4; l += 2)
                {
                    float bar = SuspensionModel.AntiRollForce(t.Suspension, sprung, pushed[l], pushed[l + 1]);
                    (spring[l], spring[l + 1]) = (MathF.Max(0f, spring[l] + bar), MathF.Max(0f, spring[l + 1] - bar));
                }
                for (int s = 0; s < 2; s++) GivingRocker.Drive(g[s], g[s + 2], ground[s], ground[s + 2], ref spring[s], ref spring[s + 2], damper[s], damper[s + 2], free[s], 1f, Dt);
            }
            for (int i = 0; i < 4; i++) worst = MathF.Max(worst, MathF.Abs(g[i].Compression - at[i]));
        }
        check("set down, each wheel of the trailer is where it stays: level, on a stone, over a hole, in the air", found && hangs && worst < 1e-4f, $"moved at most {worst * 1000f:0.000} mm in a second");
    }

    private static void Hook(Action<string, bool, string> check)
    {
        float worst = 0f;
        foreach (float load in new[] { 0f, 2905f, 4536f })
        {
            Trip a = Tow(On.Gravel, null, load, 2.4f, 1.5f, new Way(true, true));
            float hook = a.Hook - a.Pulled, wanted = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre).HitchLoad(load);
            worst = MathF.Max(worst, MathF.Abs(hook / wanted - 1f));
        }
        check("the hook carries its share of a trailer whose wheels move by themselves", worst < 0.005f, $"at most {worst * 100f:0.00}% off what is worked out by hand");

        // How much of what is added at the hook the joint gives less for it: all of it between two heavy ends, next to none when one end is free.
        bool calm = true;
        foreach (float heavier in new[] { 1.2f, 1.53f, 2f })
            foreach (float part in new[] { 0f, 0.3f, 1f })
            {
                float hung = 0f, settled = 1000f * heavier / (1f + part * (heavier - 1f)), before = float.MaxValue;
                for (int i = 0; i < 60; i++)
                {
                    hung = GivingHook.Carries(hung, 1000f * heavier - part * (heavier - 1f) * hung, heavier);
                    float off = settled - hung;
                    calm &= off > -0.01f && off <= before + 0.01f;
                    before = off;
                }
                calm &= MathF.Abs(before) < 0.1f;
            }
        check("and comes to it from one side, without swinging", calm, "");
    }

    private static void NoGarbage(Action<string, bool, string> check)
    {
        TyreConfig tyre = VehicleTests.Heavy.Tyre.Copy();
        var w = new Wheel { Surface = On.Mud, Soil = new SoilBed(Soil.LeanClay, tyre), Grounded = true, VelLong = 2f };
        var a = new GivingWheel(); var b = new GivingWheel();
        float total = 0f;
        long Steps(int count)
        {
            long had = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < count; i++)
            {
                w.Load = 15000f + 3000f * (i % 3);
                GivingRocker.Sink(tyre, w, 15500f, Dt, 1e6f);
                (float front, float rear, _, _, bool free) = GivingRocker.Pushed(a, b, 0.03f);
                (front, rear) = (front * 1e5f, rear * 1e5f);
                GivingRocker.Drive(a, b, 15000f, 15000f, ref front, ref rear, 1e4f, 1e4f, free, 1f, Dt);
                total += a.Move(0f, 0.4f, Dt) + b.Move(0f, 0.4f, Dt) + w.Sink;
            }
            return GC.GetAllocatedBytesForCurrentThread() - had;
        }
        Steps(50);
        long made = Steps(1000);
        check("the trailer's wheels make no garbage in a step", made == 0 && !float.IsNaN(total), $"{made} bytes in 1000 steps");
    }
}
