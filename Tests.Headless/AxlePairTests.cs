using System;
using Offroad.Core;

/// <summary>
/// Milestone A7, second step, switched off in the game: the rear axles share their springs, <see cref="AxlePair"/>. The truck is that of
/// <see cref="SolidAxleTests"/>; what it has to show is worked out by levers alone, or by equations that share nothing with the model.
/// </summary>
internal static partial class Program
{
    /// <summary>
    /// The truck at rest by levers: with a pair, the three axles are two supports, and no spring matters. Front axle and each rear one, N, on the ground.
    /// </summary>
    /// <param name="forward">What the ground pushes it forward with, N; braking is negative.</param>
    private static (float Front, float Rear) ByLevers(OnAxles t, float forward, float height, float rearAt)
    {
        // Rods and pushes: what turns the truck is the push at the ground times the height of the centre of mass. The weight of the axles sits on the ground at their place.
        float body = t.Mass * Mathx.Gravity, own = AxleBeam.Mass * Mathx.Gravity, front = (-body * rearAt - forward * height) / (t.At[0] - rearAt);
        return (front + own, body - front);
    }

    /// <summary>The truck with a pair as nine linear equations, as <see cref="NineEquations"/>.</summary>
    private static float[] PairEquations(OnAxles t)
    {
        double k = SuspensionModel.SpringRate(t.Spring, OnAxles.Share), w = OnAxles.HalfTrack, s = AxleBeam.HalfSprings, own = 4 * k * w * w * t.Spring.AntiRoll, rest = 2 * k * (w * w - s * s);
        var m = new double[9, 10]; // height, pitch, lean, then height and lean of each axle
        void Join(double rate, double push, params (int At, double Times)[] parts)
        {
            foreach ((int i, double p) in parts) { m[i, 9] += push * p; foreach ((int j, double q) in parts) m[i, j] += rate * p * q; }
        }
        (m[0, 9], m[1, 9], m[2, 9]) = (-t.Mass * Mathx.Gravity, t.Nod, t.Push);
        for (int a = 0; a < 3; a++)
        {
            int h = 3 + a * 2;
            m[h, 9] = -AxleBeam.Mass * Mathx.Gravity;
            Join(own, 0, (h + 1, 1), (2, -1));
            foreach (int side in new[] { -1, 1 }) Join(OnAxles.Tyre, OnAxles.Tyre * t.Ground[a * 2 + (side + 1) / 2], (h, 1), (h + 1, side * w));
        }
        foreach (int side in new[] { -1, 1 })
        {
            Join(k, 0, (3, 1), (4, side * s), (0, -1), (1, -t.At[0]), (2, -side * s));
            // Two springs in one: pressed by the mean of both axles, against the frame at the pivot between them.
            Join(2 * k, 0, (5, 0.5), (6, 0.5 * side * s), (7, 0.5), (8, 0.5 * side * s), (0, -1), (1, -0.5 * (t.At[1] + t.At[2])), (2, -side * s));
        }
        Join(rest, 0, (4, 1), (2, -1));
        Join(2 * rest, 0, (6, 0.5), (8, 0.5), (2, -1));
        for (int p = 0; p < 9; p++)
            for (int r = 0; r < 9; r++)
            {
                if (r == p) continue;
                double times = m[r, p] / m[p, p];
                for (int j = p; j < 10; j++) m[r, j] -= times * m[p, j];
            }
        double At(int i) => m[i, 9] / m[i, i];
        var load = new float[6];
        for (int i = 0; i < 6; i++) load[i] = (float)(OnAxles.Tyre * (t.Ground[i] - At(3 + i / 2 * 2) - (i % 2 == 0 ? -1 : 1) * w * At(4 + i / 2 * 2)));
        return load;
    }

    private static void AxlePairTests()
    {
        void check(string name, bool ok, string detail) => Check("A7 pair: " + name, ok, detail);
        const float dt = 0.01f;
        SuspensionConfig springs = SuspensionPreset.All[0].Suspension;
        float half = OnAxles.HalfTrack, inside = AxleBeam.HalfSprings;
        float Axle(OnAxles t, int a) => t.Load[a * 2] + t.Load[a * 2 + 1];
        string Loads(OnAxles t) => $"{Axle(t, 0) / 1000f:0.0} {Axle(t, 1) / 1000f:0.0} {Axle(t, 2) / 1000f:0.0}";

        check("the heavy truck has one, the last two axles", AxlePair.First(VehicleTests.Heavy.Axles) == 1 && AxlePair.First(new[] { VehicleTests.Heavy.Axles[0], VehicleTests.Heavy.Axles[1] }) < 0, "");

        // As stiff as today in sum: moved alike, not a bit differs, and what turns the truck is the same with every setup.
        {
            int different = 0;
            float apart = 0f;
            foreach (SuspensionPreset p in SuspensionPreset.All)
            {
                for (float at = -0.05f; at < 0.62f; at += 0.013f)
                    for (float speed = -4f; speed <= 4f; speed += 0.37f)
                        if (AxlePair.Spring(p.Suspension, OnAxles.Share, at, at, speed) != SuspensionModel.Force(p.Suspension, OnAxles.Share, at, speed)) different++;
                float both = 2f * AxleBeam.Bar(p.Suspension, OnAxles.Share, half) * 0.01f;
                apart = MathF.Max(apart, MathF.Abs(2f * (AxlePair.OwnBar(p.Suspension, OnAxles.Share, half) * 0.01f + AxlePair.SharedBar(p.Suspension, OnAxles.Share, half, 0.01f, 0.01f)) / both - 1f));
            }
            check("axles that move alike feel the springs of today", different == 0 && apart < 1e-5f, $"{different} of about 5,000 forces differ, bars at most {apart * 100f:0.0000} % apart");
        }

        // At rest, against equations: level, bumps under one axle and one wheel, a hollow, pushed sideways, uphill and braking.
        {
            float off = 0f, uneven = 0f, alone = 0f;
            string line = "";
            foreach ((string name, int wheel, float high, bool both, float push, float nod) in new[]
            {
                ("level", 0, 0f, false, 0f, 0f), ("10 cm under the middle axle", 2, 0.1f, true, 0f, 0f), ("10 cm under one middle wheel", 2, 0.1f, false, 0f, 0f), ("the last axle 10 cm down", 4, -0.1f, true, 0f, 0f),
                ("pushed sideways", 0, 0f, false, 15000f, 0f), ("30 % uphill", 0, 0f, false, 0f, 45000f), ("braking", 0, 0f, false, 0f, -60000f),
            })
            {
                var trucks = new[] { new OnAxles { Push = push, Nod = nod }, new OnAxles { Push = push, Nod = nod, Pair = true } };
                foreach (OnAxles t in trucks)
                {
                    t.Ground[wheel] = high;
                    if (both) t.Ground[wheel + 1] = high;
                    t.Run(40f);
                }
                float[] right = PairEquations(trucks[1]);
                for (int w = 0; w < 6; w++) off = MathF.Max(off, MathF.Abs(trucks[1].Load[w] - right[w]));
                uneven = MathF.Max(uneven, MathF.Abs(Axle(trucks[1], 1) - Axle(trucks[1], 2)));
                alone = MathF.Max(alone, MathF.Abs(Axle(trucks[0], 1) - Axle(trucks[0], 2)));
                line += $"\n          {name}: axles alone {Loads(trucks[0])}, as a pair {Loads(trucks[1])} kN";
            }
            check("it stands as nine equations say, wherever the ground is uneven", off < 100f, $"a wheel off by at most {off:0} N{line}");
            check("both axles carry the same", uneven < 20f, $"at most {uneven:0} N apart; axles alone up to {alone / 1000f:0.0} kN");
        }

        // A slope, driving hard and braking hard, by levers: springs do not matter, and rods that lie level move nothing between the two.
        {
            float off = 0f;
            string line = "";
            foreach (bool loaded in new[] { true, false })
                foreach ((string name, float slope, float forward) in new[] { ("level", 0f, 0f), ("standing on 30 %", 0.3f, 0f), ("standing on 60 %", 0.6f, 0f), ("standing on 30 % down", -0.3f, 0f), ("gaining 0.3 g", 0f, 0.3f), ("braking with 0.6 g", 0f, -0.6f) })
                {
                    float angle = MathF.Atan(slope), height = Balance.Centre(loaded).Height, whole = (loaded ? VehicleTests.Heavy.DesignMass : VehicleTests.Heavy.KerbMass) * Mathx.Gravity;
                    float push = whole * (MathF.Sin(angle) + forward);
                    var truck = new OnAxles(null, loaded) { Pair = true, Nod = push * height };
                    truck.Run(40f);
                    float rearAt = 0.5f * (truck.At[1] + truck.At[2]);
                    (float front, float rear) = ByLevers(truck, push, height, rearAt);
                    float each = 0.5f * rear + AxleBeam.Mass * Mathx.Gravity;
                    off = MathF.Max(off, MathF.Max(MathF.Abs(Axle(truck, 0) - front), MathF.Max(MathF.Abs(Axle(truck, 1) - each), MathF.Abs(Axle(truck, 2) - each))));
                    line += $"\n          {(loaded ? "12.4 t" : " 9.5 t")}, {name}: {Loads(truck)} kN";
                }
            check("on a slope, driving hard and braking it loads its axles as levers say", off < 60f, $"an axle off by at most {off:0} N{line}");
        }

        // A ditch: deeper than the pack can rock, the axle hangs at the end of its travel and the other one carries alone.
        {
            string line = "";
            float off = 0f, uneven = 0f;
            foreach (float deep in new[] { 0.1f, 0.2f, 0.3f, 0.8f })
            {
                var truck = new OnAxles { Pair = true };
                truck.Ground[4] = truck.Ground[5] = -deep;
                truck.Run(40f);
                bool hangs = truck.Axles[2].Compression < 0.001f;
                var alone = new OnAxles();
                alone.Ground[4] = alone.Ground[5] = -deep;
                alone.Run(40f);
                line += $"\n          {deep * 100f:0} cm: axles alone {Loads(alone)}, nose {alone.Pitch * 57.3f:0.0} degrees up; as a pair {Loads(truck)} kN, the last axle {truck.Axles[2].Compression * 100f:0.0} cm from hanging, nose {truck.Pitch * 57.3f:0.0} degrees up";
                if (!hangs) uneven = MathF.Max(uneven, MathF.Abs(Axle(truck, 1) - Axle(truck, 2)));
                if (deep < 0.5f) continue;
                // It hangs with its own weight on the body.
                float body = truck.Mass * Mathx.Gravity, own = AxleBeam.Mass * Mathx.Gravity, middle = (body * truck.At[0] + own * (truck.At[0] - truck.At[2])) / (truck.At[0] - truck.At[1]) + own;
                off = MathF.Max(MathF.Abs(Axle(truck, 1) - middle), Axle(truck, 2));
            }
            check("over a ditch they share until the pack has no more to rock, then one carries as levers say", uneven < 50f && off < 100f, $"{uneven:0} N apart, alone off by {off:0} N{line}");
        }

        // The longest step that still holds: every setup, the hardest and the weakest dampers a player can choose, empty and loaded, all axles thrown at once.
        {
            SuspensionConfig hard = springs.Copy(), weak = springs.Copy(), stiff = springs.Copy();
            hard.Frequency = stiff.Frequency = SetupLimits.MostFrequency;
            (hard.BumpDamping, hard.ReboundDamping, hard.AntiRoll) = (SetupLimits.MostBump, SetupLimits.MostRebound, SetupLimits.MostAntiRoll);
            (weak.BumpDamping, weak.ReboundDamping, weak.AntiRoll, weak.Frequency) = (SetupLimits.LeastDamping, SetupLimits.LeastDamping, 0f, SetupLimits.LeastFrequency);
            (stiff.BumpDamping, stiff.ReboundDamping, stiff.AntiRoll) = (SetupLimits.LeastDamping, SetupLimits.LeastDamping, SetupLimits.MostAntiRoll);
            float shortest = 1f;
            string line = "";
            foreach (SuspensionConfig c in new[] { springs, SuspensionPreset.All[1].Suspension, SuspensionPreset.All[2].Suspension, SuspensionPreset.All[3].Suspension, SuspensionPreset.All[4].Suspension, hard, weak, stiff })
                foreach (bool loaded in new[] { true, false })
                {
                    var good = new float[2];
                    for (int way = 0; way < 2; way++)
                    {
                        // Where it stands, found with a fine step.
                        var rest = new OnAxles(c, loaded) { Pair = way == 1 }.Run(60f, 0.004f);
                        for (float step = 0.006f; step < 0.03f; step += 0.001f)
                        {
                            var t = new OnAxles(c, loaded) { Pair = way == 1, Height = rest.Height, Pitch = rest.Pitch };
                            for (int a = 0; a < 3; a++) t.Axles[a].Place(rest.Axles[a].Compression + (a == 1 ? 0.01f : a == 2 ? -0.01f : 0.005f), a == 1 ? 0.01f : -0.01f, 0f, 0f);
                            t.Run(30f, step);
                            float moved = 0f;
                            for (int a = 0; a < 3; a++) moved = MathF.Max(moved, MathF.Abs(t.Axles[a].Compression - rest.Axles[a].Compression) + half * MathF.Abs(t.Axles[a].Lean));
                            if (!(moved < 0.002f)) break;
                            good[way] = step;
                        }
                    }
                    shortest = MathF.Min(shortest, good[1]);
                    line += $"{(line == "" ? "" : ", ")}{good[0] * 1000f:0.0}/{good[1] * 1000f:0.0}";
                }
            check("a step of 10 ms calms down with every setup a player can choose, empty and loaded", shortest >= 0.013f, $"longest that does, axles alone/as a pair, ms: {line}");
        }

        // Without dampers nothing may grow: the whole truck swings for a minute.
        {
            SuspensionConfig loose = springs.Copy();
            loose.BumpDamping = loose.ReboundDamping = 0f;
            var rest = new OnAxles { Pair = true }.Run(60f);
            var t = new OnAxles(loose) { Pair = true, TyreDamper = 0f, Height = rest.Height, Pitch = rest.Pitch };
            for (int a = 0; a < 3; a++) t.Axles[a].Place(rest.Axles[a].Compression + (a == 1 ? 0.01f : a == 2 ? -0.01f : 0f), a == 1 ? 0.005f : -0.005f, 0f, 0f);
            float first = 0f, last = 0f;
            for (int i = 0; i < 6000; i++)
            {
                t.Run(dt);
                float swing = MathF.Abs(t.Axles[1].Compression - t.Axles[2].Compression) + half * MathF.Abs(t.Axles[1].Lean - t.Axles[2].Lean);
                if (i < 500) first = MathF.Max(first, swing);
                if (i >= 5500) last = MathF.Max(last, swing);
            }
            check("without dampers the axles do not rock more after a minute", last < first * 1.05f, $"at most {first * 1000f:0} mm in the first 5 s, {last * 1000f:0} in the last");
        }

        // Found at once where it would come to rest: each axle against the place of the other, in turns.
        {
            float wrong = 0f;
            int most = 0;
            foreach ((float height, float a, float b, float c, float d) in new[] { (-0.14f, 0f, 0f, 0f, 0f), (-0.14f, 0.12f, 0f, 0f, 0f), (-0.14f, 0.2f, 0.2f, 0f, 0f), (-0.14f, 0.1f, -0.1f, -0.1f, 0.1f), (-0.2f, 0f, 0f, -0.6f, -0.6f), (0.3f, 0f, 0f, 0f, 0f), (-0.45f, 0.1f, 0f, 0.05f, 0f) })
            {
                var truck = new OnAxles { Held = true, Pair = true, Height = height };
                (truck.Ground[2], truck.Ground[3], truck.Ground[4], truck.Ground[5]) = (a, b, c, d);
                truck.Run(20f);
                var at = new (float Compression, float Lean)[3];
                int n = 0;
                for (float moved = 1f; n < 30 && moved > 1e-5f; n++)
                {
                    moved = 0f;
                    for (int i = 1; i < 3; i++)
                    {
                        int axle = i;
                        var next = AxleRest.Find(springs, OnAxles.Share, half, truck.Most, AxleBeam.Mass * Mathx.Gravity, (up, leans) => truck.OnAxle(axle, up, leans, 0f, 0f), at[3 - i]);
                        moved = MathF.Max(moved, MathF.Abs(next.Compression - at[i].Compression) + half * MathF.Abs(next.Lean - at[i].Lean));
                        at[i] = next;
                    }
                }
                most = Math.Max(most, n);
                for (int i = 1; i < 3; i++) wrong = MathF.Max(wrong, MathF.Abs(at[i].Compression - truck.Axles[i].Compression) + half * MathF.Abs(at[i].Lean - truck.Axles[i].Lean));
            }
            check("the place to stand is found at once", wrong < 0.001f && most < 20, $"at most {wrong * 1000f:0.00} mm from where it settles by itself, after at most {most} turns");
        }

        {
            var cost = new double[2];
            long bytes = 0;
            for (int round = 0; round < 6; round++)
                for (int way = 0; way < 2; way++)
                {
                    var truck = new OnAxles { Pair = way == 1 };
                    truck.Ground[2] = 0.1f;
                    truck.Run(5f);
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    truck.Run(100f);
                    bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                    double each = watch.Elapsed.TotalMilliseconds * 0.1;
                    cost[way] = round == 0 ? each : Math.Min(cost[way], each);
                }
            check("it makes no garbage and costs next to nothing", bytes == 0 && cost[1] < 20.0, $"three axles, their springs and plain tyres: {cost[0]:0.00} us a step alone, {cost[1]:0.00} as a pair, on this computer");
        }
    }
}
