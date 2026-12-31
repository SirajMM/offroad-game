using System;
using System.Linq;
using Offroad.Core;

/// <summary>What water does to a truck, against figures worked out by hand.</summary>
internal static class WaterTests
{
    public static void Run(Action<string, bool, string> check)
    {
        var crate = new WetPart { Size = new Point3(1f, 2f, 3f), Tight = 0.5f };
        check("a part is under water by as much as the surface covers", Wading.Under(0f, 1f) == 0.5f && Wading.Under(-1.5f, 1f) == 0f && Wading.Under(4f, 1f) == 1f && Wading.Under(0.5f, 1f) == 0.75f, "");
        check("it is lifted by the water it pushes away", Math.Abs(Wading.Lift(crate, 1f) - 3000f * Mathx.Gravity) < 1f && Math.Abs(Wading.Lift(crate, 0.25f) - 750f * Mathx.Gravity) < 1f, "3 of 6 m³");
        check("a tilted box is as high as its corners", Math.Abs(Wading.HalfHeight(crate.Size, 1f, 0f, 0f) - 0.5f) < 1e-5f && Math.Abs(Wading.HalfHeight(crate.Size, 0f, 0.8f, 0.6f) - 1.7f) < 1e-5f, "");

        // 0.5 x 1000 x 1.05 x 2 m² x (3 m/s)² = 9450 N
        Point3 f = Wading.Drag(crate, 1f, new Point3(0f, 0f, 3f), 1e9f, 0.01f);
        check("it is held back with the square of the speed", Math.Abs(f.Z + 9450f) < 1f && f.X == 0f && Math.Abs(Wading.Drag(crate, 1f, new Point3(0f, 0f, 6f), 1e9f, 0.01f).Z + 37800f) < 4f, $"{f.Z:0} N");
        float v = 60f, least = 60f;
        for (int i = 0; i < 2000; i++) { v += Wading.Drag(crate, 1f, new Point3(0f, 0f, v), 10f, 0.01f).Z / 10f * 0.01f; least = Math.Min(least, v); }
        check("however fast and light, it is never thrown back", least >= 0f && v < 0.1f, $"{v:0.000} m/s after 20 s");

        WetPart[] parts = Wading.Parts(VehicleTests.Heavy);
        float all = parts.Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity, tyres = parts.Skip(parts.Length - 6).Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity;
        check("the wheels of the truck push away what six cylinders do", Math.Abs(tyres - 6f * MathF.PI * 0.55f * 0.55f * 0.4f * 1000f) < 5f, $"{tyres:0} kg, all parts together {all:0} kg");

        WetPart[] towed = Wading.Parts(TrailerSpec.Cargo(VehicleTests.Heavy.Tyre));
        float wheels = towed.Skip(towed.Length - 4).Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity;
        check("the trailer has the same wheels, four of them, and a frame, a bed and a drawbar", towed.Length == 7 && Math.Abs(wheels - tyres * 4f / 6f) < 1f, $"{wheels:0} kg, all parts together {towed.Sum(p => Wading.Lift(p, 1f)) / Mathx.Gravity:0} kg");

        check("the water carried along by a part is half of what it pushes away, as for a ball", Math.Abs(Wading.CarriedMass(crate, 1f) - 1500f) < 0.1f && Wading.CarriedMass(crate, 0f) == 0f, "3 m³ pushed away");

        // Explicit, so it follows by one step: it has to settle, and at the speed worked out by hand. A constant pull on a crate that weighs twice the water it carries.
        float mass = 3000f, moving = 0f, was = 0f, worst = 0f;
        for (int i = 0; i < 300; i++)
        {
            float carried = i == 0 ? 0f : -Wading.CarriedMass(crate, 1f) * (moving - was) / 0.01f;
            was = moving;
            moving += (9000f + carried) / mass * 0.01f;
            if (i > 20) worst = Math.Max(worst, Math.Abs((moving - was) / 0.01f - 2f));
        }
        check("pulled in water it gains speed as if it were that much heavier, without trembling", worst < 0.001f, $"2 m/s² by hand, at most {worst:0.0000} beside it");

        string told = "";
        float last = -1f;
        bool grows = true;
        foreach (float d in new[] { 0.5f, 1.3f, 2f, 4f, 8f, 100f }) { float left = Wading.InWake(d, 0f, 0.4f); grows &= left >= last; last = left; told += $"{d} m {left:0.00}, "; }
        check("a wheel in the wake of another is held back less, and beside it as if alone", grows && last < 1f && last > 0.8f && Wading.InWake(1.3f, 0.4f, 0.4f) == 1f && Wading.InWake(-1f, 0f, 0.4f) == 1f && Wading.InWake(1.3f, 0f, 0.4f) < 0.2f, told + "wheel 0.4 m wide");

        WetPart cab = Wading.Parts(VehicleTests.Heavy)[3];
        float empty = Wading.Lift(cab, 1f);
        for (int i = 0; i < 9000; i++) Wading.Fill(cab, 1f, 0.01f);
        float full = Wading.Lift(cab, 1f), carries = Wading.Lift(cab, 0f);
        for (int i = 0; i < 9100; i++) Wading.Fill(cab, 0f, 0.01f);
        check("a cab fills in its time and lifts little then, weighs more when it comes out, and runs empty", Math.Abs(full - 0.1f * empty) < 0.01f * empty && carries < -0.8f * empty && cab.Filled == 0f && parts.Count(p => p.FillTime > 0f) == 1,
            $"lifts {empty / Mathx.Gravity:0} kg empty, {full / Mathx.Gravity:0} full; out of the water {-carries / Mathx.Gravity:0} kg heavier");

        var engine = new DrownedEngine();
        for (int i = 0; i < 40; i++) engine.Step(true, 0.01f);
        engine.Step(false, 0.01f);
        for (int i = 0; i < 40; i++) engine.Step(true, 0.01f);
        bool splash = !engine.Dead;
        for (int i = 0; i < 20; i++) engine.Step(true, 0.01f);
        for (int i = 0; i < 1000; i++) engine.Step(false, 0.01f);
        check("a splash leaves the engine running, breathing water stops it for good", splash && engine.Dead, "");
        engine.Dry();
        check("until it is dried", !engine.Dead, "");

        // Waves, only to look at.
        var waves = new Ripples();
        waves.Follow(0f, 0f);
        void Stand(float x) { waves.Give(x, 0f, 0.8f, 0.3f); waves.Give(x, 0f, 0.8f, -0.3f); }
        for (int i = 0; i < 50; i++) { Stand(0f); waves.Advance(); }
        check("something that stands in the water makes no waves", waves.Height.Max(Math.Abs) < 1e-6f, "");
        waves.Give(0f, 0f, 0.8f, -0.3f);
        float taken = waves.Volume();
        for (int i = 0; i < 80; i++) waves.Advance(); // 3.2 s, 7.8 m: not yet at the edge of 16 m
        int crest = 0;
        for (int i = 0; i < Ripples.Size / 2; i++) if (Math.Abs(waves.Height[Ripples.Size / 2 * Ripples.Size + Ripples.Size / 2 + i]) > Math.Abs(waves.Height[Ripples.Size / 2 * Ripples.Size + Ripples.Size / 2 + crest])) crest = i;
        check("a wave runs as fast as long waves in water that deep", Math.Abs(crest * Ripples.Cell - 3.2f * Ripples.Speed) < 1.2f && Math.Abs(taken + 0.3f) < 0.01f, $"{crest * Ripples.Cell:0.0} m in 3.2 s, worked out {3.2f * Ripples.Speed:0.0}");
        for (int i = 0; i < 3000; i++) waves.Advance();
        check("and then the water is calm again", waves.Height.Max(Math.Abs) < 1e-3f, $"{waves.Height.Max(Math.Abs) * 1000f:0.000} mm");
        waves.Give(float.NaN, 1e9f, 1f, float.NaN);
        waves.Froth(1e9f, float.NaN, 1f, 1f);
        waves.Advance();
        check("nonsense does no harm to the waves", waves.Height.All(h => h == h), "");
        RestingWaves(check);

        Land land = Land.CreateFord(On.List, out Brook brook);
        Route way = land.Routes[0];
        float deepest = 0f, dry = 9f;
        for (float a = 0f; a <= way.Length; a += 0.5f) { way.Sample(a, out float x, out _, out float z, out _, out _); float d = brook.Level - land.Height(x, z); deepest = Math.Max(deepest, d); if (a < 20f || a > way.Length - 20f) dry = Math.Min(dry, -d); }
        check("the road goes through the brook, as deep as such a truck may wade, and is dry on both sides", deepest > 0.45f && deepest < 0.8f && dry > 0.3f, $"{deepest:0.00} m deep, ends at least {dry:0.0} m above it, {way.SteepestGrade() * 100f:0} % steep");
    }

    /// <summary>Only water that moves is worked out. Held against every cell of the square worked out in the simplest way, while something is pulled through it and the square follows.</summary>
    private static void RestingWaves(Action<string, bool, string> check)
    {
        const int size = Ripples.Size;
        var quick = new Ripples();
        float[] height = new float[size * size], before = new float[size * size], foam = new float[size * size];
        check("water nobody touched is calm", quick.Calm, "");
        float worst = 0f, worstFoam = 0f, x = 0f, z = 0f, wasX = 0f, wasZ = 0f;
        int calmAt = -1, busy = 0;
        bool outside = true, shown = true;
        for (int step = 0; step < 2500; step++)
        {
            // A curve at up to 4 m/s, a stop, then out of the water.
            float speed = step < 300 ? 4f : step < 400 ? 0f : step < 600 ? 1f : 0f, heading = step * 0.013f;
            (x, z) = (x + speed * Ripples.Step * MathF.Sin(heading), z + speed * Ripples.Step * MathF.Cos(heading));
            (int oldX, int oldZ) = (quick.X, quick.Z);
            quick.Follow(x, z);
            foreach (float[] field in new[] { height, before, foam }) Move(field, quick.X - oldX, quick.Z - oldZ);
            if (step <= 600)
            {
                void Both(float px, float pz, float volume, float froth)
                {
                    var alone = new Ripples();
                    alone.Follow(x, z);
                    foreach (Ripples r in new[] { quick, alone }) { if (volume != 0f) r.Give(px, pz, 0.9f, volume); if (froth > 0f) r.Froth(px, pz, 0.5f, froth); }
                    // A square that holds only this shows what was added. One that follows from afar lies elsewhere by up to 3 cells.
                    int dx = quick.X - alone.X, dz = quick.Z - alone.Z;
                    for (int iz = 1; iz < size - 1; iz++) for (int ix = 1; ix < size - 1; ix++)
                    {
                        int from = (iz + dz) * size + ix + dx, to = iz * size + ix;
                        if (iz + dz < 0 || iz + dz >= size || ix + dx < 0 || ix + dx >= size) continue;
                        height[to] += alone.Height[from]; before[to] += alone.Height[from]; foam[to] = MathF.Min(1f, foam[to] + alone.Foam[from]);
                    }
                }
                if (step > 0) Both(wasX, wasZ, 0.05f, 0f);
                if (step < 600) Both(x, z, -0.05f, speed * 0.02f);
                (wasX, wasZ) = (x, z);
            }
            quick.Advance();
            All(ref height, ref before, foam);
            for (int i = 0; i < height.Length; i++)
            {
                worst = MathF.Max(worst, MathF.Abs(height[i] - quick.Height[i]));
                worstFoam = MathF.Max(worstFoam, MathF.Abs(foam[i] - quick.Foam[i]));
                if (quick.Height[i] != 0f) { busy++; int ix = i % size, iz = i / size; outside &= ix > 0 && iz > 0 && ix < size - 1 && iz < size - 1; }
            }
            for (int row = 1; row < size - 1 && step % 10 == 0; row++)
            {
                (int from, int to) = quick.Shown(row);
                float[] h = quick.Height;
                for (int i = row * size + 1; i < row * size + size - 1; i++)
                    if (i - row * size < from || i - row * size > to) shown &= h[i + 1] == h[i - 1] && h[i + size] == h[i - size] && quick.Foam[i] == 0f;
            }
            if (quick.Calm && calmAt < 0) calmAt = step;
        }
        check("waves worked out only where water moves are those of the whole square", worst < 5e-4f && worstFoam < 1e-3f && outside, $"{worst * 1000f:0.00} mm and {worstFoam:0.0000} of foam apart at most, {100f * busy / 2500 / height.Length:0} % of the cells in the mean");
        check("and once they have run out nothing is worked out any more", calmAt > 600 && calmAt < 1700 && quick.Calm && quick.Height.All(h => h == 0f) && quick.Foam.All(f => f == 0f), $"{(calmAt - 600) * Ripples.Step:0} s after the last push");
        check("whoever draws them is told every cell that slopes or foams", shown, "");
        long was = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) { quick.Give(x, z + i * 0.1f, 0.8f, 0.01f); quick.Follow(x, z + i * 0.1f); quick.Advance(); }
        check("waves make no garbage", GC.GetAllocatedBytesForCurrentThread() == was, "");
        quick.Follow(1e6f, -1e6f);
        quick.Advance();
        check("set down far away the water is smooth", quick.Calm && quick.Height.All(h => h == 0f), "");
    }

    private static void Move(float[] field, int dx, int dz)
    {
        if (dx == 0 && dz == 0) return;
        const int size = Ripples.Size;
        var old = (float[])field.Clone();
        for (int z = 0; z < size; z++) for (int x = 0; x < size; x++)
        {
            bool there = x > 0 && z > 0 && x < size - 1 && z < size - 1 && x + dx >= 0 && z + dz >= 0 && x + dx < size && z + dz < size;
            field[z * size + x] = there ? old[(z + dz) * size + x + dx] : 0f;
        }
    }

    private static void All(ref float[] height, ref float[] before, float[] foam)
    {
        const int size = Ripples.Size;
        const float k = Ripples.Speed * Ripples.Step / Ripples.Cell * (Ripples.Speed * Ripples.Step / Ripples.Cell);
        var next = new float[size * size];
        for (int z = 1; z < size - 1; z++) for (int x = 1; x < size - 1; x++)
        {
            int i = z * size + x, edge = Math.Min(Math.Min(x, size - 1 - x), Math.Min(z, size - 1 - z));
            float h = height[i], keep = edge < 12 ? 0.985f * (0.88f + 0.01f * edge) : 0.985f;
            next[i] = Mathx.Clamp((h + (h - before[i]) * keep + k * (height[i - 1] + height[i + 1] + height[i - size] + height[i + size] - 4f * h)) * (edge < 12 ? 0.97f : 0.999f), -0.4f, 0.4f);
            foam[i] = MathF.Min(1f, foam[i] * 0.955f + MathF.Max(0f, MathF.Abs(next[i] - h) - 0.014f) * 1.6f);
        }
        (before, height) = (height, next);
    }
}
