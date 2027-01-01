using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>
/// D57: the truck on tyres that give way works out how far its wheels sink after what presses on them, one step late. Does that make them press hard and lightly in turn, as it did for the trailer? A slice of the truck without Unity:
/// six wheels with a weight of their own, alone or on axles, towed over level ground that keeps tracks, under a body free to go up and down, to nod and to roll. docs/plans/trailer-wheels.md.
/// </summary>
internal static class GivingSinkTests
{
    private const float Cell = 0.05f;

    internal enum Axles { None, Solid, Pair }

    /// <summary>How far what all wheels carry jumps to and fro with every step, and how far that of the worst single wheel does, N (root mean square); mean depth, m; what holds the truck back and what its wheels carry, as shares of its weight; the most and least one wheel carried, N.</summary>
    internal struct Ride
    {
        public float All, One, Sink, Holds, Carried, Most, Least;
        public readonly bool Lost => float.IsNaN(All) || float.IsNaN(One) || MathF.Abs(Carried - 1f) > 0.02f;
    }

    private readonly struct Level : IGround { public float Height(float x, float z) => 0f; }

    /// <param name="late">The sinking hears of the load one step late.</param>
    internal static Ride Tow(Surface ground, Soil soil, int preset, float load, float speed, bool late, Axles axles = Axles.None, float dt = 0.01f)
    {
        VehicleSpec v = VehicleTests.Heavy;
        SuspensionConfig s = SuspensionPreset.All[preset].Suspension;
        TyreConfig tyre = v.Tyre.Copy();
        tyre.Pressure = SuspensionPreset.All[preset].Pressure;
        SoilBed bed = soil == null ? null : new SoilBed(soil, tyre);
        float mass = v.KerbMass + load, body = mass - 6f * TyreGive.WheelMass, sprung = v.DesignMass / 6f, usual = v.KerbMass / 6f * Mathx.Gravity, weight = mass * Mathx.Gravity, most = s.Travel * 1.3f;
        // The middle of the body without its wheels; and of a box as large as the truck, Unity works it out from its parts.
        float along = ((v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * load) - 2f * TyreGive.WheelMass * v.Axles.Sum(a => a.Z)) / body;
        float overRoll = body * (2.4f * 2.4f + 1.8f * 1.8f) / 12f, overNod = body * (7.6f * 7.6f + 1.8f * 1.8f) / 12f;
        var wheels = Enumerable.Range(0, 6).Select(_ => new Wheel { Surface = ground, Soil = bed, AngularSpeed = speed / tyre.Radius }).ToArray();
        GivingWheel[] given = Enumerable.Range(0, 6).Select(_ => new GivingWheel()).ToArray();
        SolidAxle[] beams = Enumerable.Range(0, 3).Select(_ => new SolidAxle()).ToArray();
        int pair = axles == Axles.Pair ? AxlePair.First(v.Axles) : -1;
        SolidAxle Partner(int a) => pair < 0 || a < pair ? null : beams[2 * pair + 1 - a];
        var contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
        float rate = TyreGive.TreadRate(tyre, sprung), x = 10f;
        float[] at = new float[6], spring = new float[6], stop = new float[6], answer = new float[6], last = new float[7], before = new float[7];
        double[] jumps = new double[7];
        float Half(int a) => 0.5f * v.Axles[a].TrackWidth;
        float X(int i) => i % 2 == 0 ? -Half(i / 2) : Half(i / 2);
        float Z(int i) => v.Axles[i / 2].Z - along;
        float height = s.Travel - v.Axles[0].MountHeight + tyre.Radius - 0.12f, rise = 0f, lean = 0.0175f, rolls = 0f, nod = 0f, nods = 0f; // one degree askew
        foreach (GivingWheel g in given) g.Place(0.10f, 0f);
        foreach (SolidAxle b in beams) b.Place(0.10f, 0f, 0f, 0f);
        float settle = MathF.Max(5f, 12f / speed), whole = settle + MathF.Max(5f, 12f / speed);
        float[][] track = { new float[(int)((whole * speed + 30f) / Cell)], new float[(int)((whole * speed + 30f) / Cell)] };
        var ride = new Ride { Least = float.MaxValue };
        int counted = 0;
        for (int step = 0; step * dt < whole; step++)
        {
            float Body(int i) => rise + Z(i) * nods + X(i) * rolls;
            for (int a = 0; a < 3 && axles != Axles.None; a++)
            {
                beams[a].Move(0.5f * (Body(2 * a) + Body(2 * a + 1)), rolls, most, dt);
                at[2 * a] = beams[a].At(-Half(a));
                at[2 * a + 1] = beams[a].At(Half(a));
            }
            for (int i = 0; i < 6; i++)
            {
                Wheel w = wheels[i];
                SolidAxle beam = beams[i / 2];
                if (axles == Axles.None)
                {
                    stop[i] = given[i].Move(Body(i), most, dt);
                    at[i] = given[i].Compression;
                }
                float ahead = (x + Z(i) + tyre.Radius + 0.15f) / Cell, up = axles == Axles.None ? given[i].Speed : Body(i) + beam.PressingAt(X(i));
                w.RutAhead = Mathx.Lerp(track[i % 2][(int)ahead], track[i % 2][(int)ahead + 1], ahead - (int)ahead);
                float hub = height + v.Axles[i / 2].MountHeight + X(i) * lean + Z(i) * nod - (s.Travel - at[i]);
                TyreTouch touch = contact.Find(new Level(), new WheelPose { Y = hub + w.Sink, HeadX = 0f, HeadZ = 1f });
                w.Load = TyreGive.Push(rate, touch.Volume, -up);
                w.Grounded = w.Load > 0f;
                w.VelLong = speed;
                answer[i] = w.Grounded ? GivingRocker.Answer(rate, tyre, touch.Volume) : 0f;
            }
            for (int i = 0; i < 6; i++)
            {
                if (axles == Axles.None)
                {
                    spring[i] = SuspensionModel.Force(s, sprung, at[i], given[i].Pressing);
                    if (i % 2 == 0) continue;
                    float bar = SuspensionModel.AntiRollForce(s, sprung, at[i - 1], at[i]);
                    spring[i - 1] = MathF.Max(0f, spring[i - 1] + bar);
                    spring[i] = MathF.Max(0f, spring[i] - bar);
                    continue;
                }
                float side = i % 2 == 0 ? -AxleBeam.HalfSprings : AxleBeam.HalfSprings;
                SolidAxle own = beams[i / 2], other = Partner(i / 2);
                spring[i] = other == null ? SuspensionModel.Force(s, sprung, own.At(side), own.PressingAt(side)) : AxlePair.Spring(s, sprung, own.At(side), other.At(side), own.PressingAt(side));
            }
            foreach ((Wheel w, float gives) in wheels.Zip(answer))
                if (late) TyreModel.StepSinkClimbing(tyre, w, usual, dt);
                else GivingRocker.Sink(tyre, w, usual, dt, gives);
            FreeWheels.Step(tyre, wheels, 0f, dt, v.Powertrain.Substeps);

            float pushes = 0f, turns = 0f, dips = 0f;
            for (int a = 0; a < 3; a++)
            {
                int l = 2 * a, r = l + 1;
                float force, turn;
                if (axles == Axles.None)
                {
                    for (int i = l; i <= r; i++) given[i].Drive(wheels[i].Load, ref spring[i], SuspensionModel.DamperRate(s, sprung, given[i].Pressing), 1f, dt);
                    (force, turn) = (spring[l] - stop[l] + spring[r] - stop[r], Half(a) * (spring[r] - stop[r] - spring[l] + stop[l]));
                }
                else
                {
                    SolidAxle b = beams[a], other = Partner(a);
                    float stiff = other == null ? AxleBeam.Bar(s, sprung, Half(a)) : AxlePair.OwnBar(s, sprung, Half(a)), shared = other == null ? 0f : AxlePair.SharedBar(s, sprung, Half(a), b.Lean, other.Lean);
                    float bar = b.Drive(wheels[l].Load + wheels[r].Load, Half(a) * (wheels[r].Load - wheels[l].Load), ref spring[l], ref spring[r], SuspensionModel.DamperRate(s, sprung, b.PressingAt(-AxleBeam.HalfSprings)),
                        SuspensionModel.DamperRate(s, sprung, b.PressingAt(AxleBeam.HalfSprings)), stiff, AxleBeam.BarDamper(s, sprung, Half(a)), shared, 1f, dt);
                    float left = spring[l] - b.StopLeft, right = spring[r] - b.StopRight;
                    (force, turn) = (left + right, AxleBeam.HalfSprings * (right - left) + bar - b.StopLean);
                }
                pushes += force;
                turns += turn;
                dips += force * Z(l);
            }
            rise += (pushes / body - Mathx.Gravity) * dt;
            rolls += turns / overRoll * dt;
            nods += dips / overNod * dt;
            height += rise * dt;
            lean += rolls * dt;
            nod += nods * dt;
            x += speed * dt;
            for (int i = 0; i < 6; i++)
            {
                if (!wheels[i].Grounded || wheels[i].Sink < 0.002f) continue;
                float r = tyre.Radius, sink = wheels[i].Sink, half = MathF.Sqrt(2f * r * sink - sink * sink), hub = x + Z(i);
                for (int k = (int)((hub - half) / Cell) + 1; k * Cell < hub + half; k++)
                {
                    float off = k * Cell - hub;
                    track[i % 2][k] = MathF.Max(track[i % 2][k], sink - (r - MathF.Sqrt(r * r - off * off)));
                }
            }
            bool counts = step * dt >= settle;
            for (int i = 0; i < 7; i++)
            {
                float now = i < 6 ? wheels[i].Load : wheels.Sum(w => w.Load), jump = (now - 2f * last[i] + before[i]) * 0.25f;
                (before[i], last[i]) = (last[i], now);
                if (!counts) continue;
                jumps[i] += jump * jump;
                if (i == 6) { ride.Carried += now / weight; continue; }
                ride.Sink += wheels[i].Sink / 6f;
                ride.Holds -= wheels[i].ForceLong / weight;
                (ride.Most, ride.Least) = (MathF.Max(ride.Most, now), MathF.Min(ride.Least, now));
            }
            if (counts) counted++;
        }
        ride.All = (float)Math.Sqrt(jumps[6] / counted);
        ride.One = (float)Math.Sqrt(jumps.Take(6).Max() / counted);
        (ride.Sink, ride.Holds, ride.Carried) = (ride.Sink / counted, ride.Holds / counted, ride.Carried / counted);
        return ride;
    }

    private static readonly (string Name, Surface On, Soil Soil)[] Grounds =
        { ("mud", On.Mud, Soil.LeanClay), ("deep mud", On.DeepMud, Soil.HeavyClay), ("sand", On.Sand, Soil.Sand), ("wet earth", On.WetEarth, Soil.SandyLoam) };

    public static void Run(Action<string, bool, string> check)
    {
        // Without the cure, where it shows most; with steps ten times as short nothing jumps there, so it is the step and not the truck.
        foreach (Axles axles in new[] { Axles.None, Axles.Solid, Axles.Pair })
        {
            string on = axles == Axles.None ? "" : axles == Axles.Solid ? ", on solid axles" : ", on solid axles with a pair";
            Ride Deep(bool isLate, float dt) => Tow(On.DeepMud, Soil.HeavyClay, 0, 0f, 30f / 3.6f, isLate, axles, dt);
            Ride late = Deep(true, 0.01f), fine = Deep(true, 0.001f), now = Deep(false, 0.01f);
            check($"giving tyres: sinking one step late makes the truck's wheels jump in deep mud, and it is the length of the step{on}", late.One > 5000f && fine.One < 50f, $"{late.One / 1000f:0.0} kN to and fro, with a tenth of the step {fine.One / 1000f:0.00}");
            check($"giving tyres: worked out together the truck stands as deep and is held as hard as with a tenth of the step{on}", MathF.Abs(now.Sink - fine.Sink) < 0.003f && MathF.Abs(now.Holds - fine.Holds) < 0.01f,
                $"{now.Sink * 100f:0.0} and {fine.Sink * 100f:0.0} cm, late {late.Sink * 100f:0.0}; {now.Holds:0.000} and {fine.Holds:0.000} of its weight, late {late.Holds:0.000}");
        }
        foreach (Axles axles in new[] { Axles.None, Axles.Solid, Axles.Pair })
        {
            float worst = 0f;
            string where = "";
            int lost = 0, drives = 0;
            foreach (var (name, on, soil) in Grounds)
                foreach (Soil under in new[] { null, soil })
                    foreach (int preset in new[] { 0, 1, 3 })
                        foreach (float load in new[] { 0f, 4600f })
                            foreach (float speed in new[] { 5f, 20f, 40f })
                            {
                                Ride r = Tow(on, under, preset, load, speed / 3.6f, false, axles);
                                drives++;
                                if (r.Lost) lost++;
                                if (!(r.One <= worst)) (worst, where) = (r.One, $"{name}{(under == null ? "" : ", measured")}, {SuspensionPreset.All[preset].Name}, {load:0} kg, {speed:0} km/h");
                            }
            string what = axles == Axles.None ? "" : axles == Axles.Solid ? ", on solid axles" : ", on solid axles with a pair";
            check($"giving tyres: worked out together no wheel of the truck presses hard and lightly in turn{what}", lost == 0 && worst < 200f, $"{drives} drives, at most {worst:0} N to and fro: {where}{(lost > 0 ? $"; {lost} came to nothing" : "")}");
        }
    }

    public static void Table()
    {
        Console.WriteLine("ground | sinking | axles | setup | load kg | km/h | late: all wheels to and fro kN, worst wheel kN, least..most of a wheel kN, depth cm, held back % | together: the same | late with a tenth of the step: worst wheel kN, depth cm");
        foreach (var (name, on, soil) in Grounds)
            foreach (Soil under in new[] { null, soil })
                foreach (Axles axles in new[] { Axles.None, Axles.Solid, Axles.Pair })
                    foreach (int preset in new[] { 0, 1, 3 })
                        foreach (float load in new[] { 0f, 4600f })
                            foreach (float speed in new[] { 5f, 10f, 15f, 20f, 30f, 40f })
                            {
                                static string Say(Ride r) => $"{r.All / 1000f:0.00} {r.One / 1000f:0.00} {r.Least / 1000f:0.0}..{r.Most / 1000f:0.0} {r.Sink * 100f:0.0} {r.Holds * 100f:0.0}{(r.Lost ? " LOST" : "")}";
                                Ride a = Tow(on, under, preset, load, speed / 3.6f, true, axles), b = Tow(on, under, preset, load, speed / 3.6f, false, axles);
                                bool fine = axles == Axles.None && preset == 0;
                                Ride c = fine ? Tow(on, under, preset, load, speed / 3.6f, true, axles, 0.001f) : default;
                                Console.WriteLine($"{name} | {(under == null ? "today" : "soil")} | {axles} | {SuspensionPreset.All[preset].Name} | {load:0} | {speed:0} | {Say(a)} | {Say(b)}" + (fine ? $" | {c.One / 1000f:0.00} {c.Sink * 100f:0.0}" : ""));
                            }
    }
}
