using System;
using Offroad.Core;

/// <summary>
/// D62: a wheel on tyres that give way keeps its speed along the springs as one number. When truck or trailer nods, the springs point another way, and another share of its whole speed lies along them. Does the wheel hear of it?
/// Against what can be worked out by hand, without Unity. docs/results/2027-01-02-computer-giving-turn.md.
/// </summary>
internal static class GivingTurnTests
{
    private const float Dt = 0.01f, G = Mathx.Gravity;

    /// <summary>
    /// A wheel that nothing pushes, on a body that goes straight on and nods evenly round its own middle. Along the springs it is a bead on a turning rod: so far from the middle of the turn it grows with cosh(spin x time), whatever the speed is.
    /// </summary>
    /// <returns>How far it is from there after a second, m.</returns>
    private static float Rod(float ahead, float falls, float spin, bool hears, bool axle)
    {
        const float below = -1.2f, most = 10f, start = 5f; // the middle of the turn is over the wheel; most and start keep it off the stops
        var g = new GivingWheel();
        var b = new SolidAxle();
        float nod = 0f, v0 = -MathF.Sin(nod) * ahead + MathF.Cos(nod) * falls;
        g.Place(start, v0);
        b.Place(start, 0f, v0, 0f);
        for (int i = 0; i < 100; i++)
        {
            nod += spin * Dt;
            float x = -MathF.Sin(nod), y = MathF.Cos(nod), along = ahead * x + falls * y, at = below + (axle ? b.Compression : g.Compression) - start;
            // What turns under the middle moves across the springs: speed = spin x (at * up).
            float more = TyreGive.Turned(new Point3(ahead - spin * at * y, falls + spin * at * x, 0f), new Point3(0f, 0f, spin), new Point3(x, y, 0f), Dt);
            if (hears && axle) b.Turn(more);
            else if (hears) g.Turn(more);
            if (axle) b.Move(along, 0f, most, Dt);
            else g.Move(along, most, Dt);
        }
        return MathF.Abs((axle ? b.Compression : g.Compression) - start + below - below * MathF.Cosh(spin));
    }

    /// <summary>
    /// A body led over a round crest, its springs always pointing away from the middle of it, and under it a wheel or an axle between spring and a tyre that is a plain spring. Once it is steady, the ground carries what the spring presses
    /// and the weight of the wheel less what keeps it on its round way: mass x speed² / radius.
    /// </summary>
    /// <returns>What the ground carries of the weight of one wheel, N, and what it should.</returns>
    private static (float Carries, float Should) Crest(float speed, float radius, bool hears, bool axle, float dt)
    {
        const float tyre = 600000f, high = 1.0f; // the body above the hub with its spring hanging free, m; only that it stays there counts
        SuspensionConfig s = SuspensionPreset.All[0].Suspension;
        float share = VehicleTests.Heavy.DesignMass / 6f, spin = -speed / radius, most = s.Travel * 1.3f, mass = axle ? AxleBeam.Mass : TyreGive.WheelMass, count = axle ? 2f : 1f, nod = 0f, load, carries = 0f;
        var g = new GivingWheel();
        var b = new SolidAxle();
        g.Place(0.1f, 0f);
        b.Place(0.1f, 0f, 0f, 0f);
        for (int i = 0; i * dt < 10f; i++)
        {
            nod += spin * dt;
            float x = -MathF.Sin(nod), y = MathF.Cos(nod), pressed = axle ? b.Compression : g.Compression, hub = radius + pressed;
            // The place of the hub is hub * (x, y), on a circle round the middle of the crest.
            float more = TyreGive.Turned(new Point3(-spin * hub * y, spin * hub * x, 0f), new Point3(0f, 0f, spin), new Point3(x, y, 0f), dt);
            if (hears && axle) b.Turn(more);
            else if (hears) g.Turn(more);
            if (axle) b.Move(0f, 0f, most, dt);
            else g.Move(0f, most, dt);
            (pressed, hub) = axle ? (b.Compression, b.Speed) : (g.Compression, g.Speed);
            load = MathF.Max(0f, count * (tyre * (0.14f - pressed) - TyreGive.Damping * hub));
            float speeds = axle ? b.Pressing : g.Pressing, left = SuspensionModel.Force(s, share, pressed, speeds), right = left, damps = SuspensionModel.DamperRate(s, share, speeds);
            // The weight always along the springs, so that there is a place where all of it stands still.
            if (axle) b.Drive(load, 0f, ref left, ref right, damps, damps, AxleBeam.Bar(s, share, high), 0f, 0f, 1f, dt);
            else g.Drive(load, ref left, damps, 1f, dt);
            // Over the last second: damping up is not as hard as down, so it trembles by some thousandths of a millimetre.
            if (i * dt >= 9f) carries += (load - count * left) / count * dt;
        }
        float at = radius + (axle ? b.Compression : g.Compression);
        return (carries, mass / count * (G - spin * spin * at));
    }

    /// <summary>Truck and trailer on one cable, in free fall: nothing but the cable acts, so the middle of both falls as if there were none. How far it is off after 3 s, m. Only the winch's own pull, in full along the springs.</summary>
    private static (float Off, float Nods) Fall(float load, float steep, bool hears)
    {
        GivingCableTests.Rig a = GivingCableTests.Rig.Truck(0f), b = GivingCableTests.Rig.Trailer(load, false);
        a.Hears = b.Hears = hears;
        a.Y += 300f;
        b.Y += 300f;
        for (int i = 0; i < 100; i++) { a.Step(); b.Step(); } // the springs let go and the wheels come to hang
        a.Vx = b.Vx = 0f;
        b.Vy = a.Vy;
        a.Spin = b.Spin = 0f;
        for (int i = 0; i < 50; i++) { a.Step(); b.Step(); }
        var cable = new CableBetween(VehicleTests.Heavy.Winch.Motor);
        float far = 17f * MathF.Cos(steep * MathF.PI / 180f), high = 17f * MathF.Sin(steep * MathF.PI / 180f), startY = a.Hook.Y + a.Y - b.Hook.Y - b.Y, apart = far + a.X + b.X + a.Hook.X + b.Hook.X;
        // The trailer looks back at the truck: its x runs the other way.
        (float X, float Y) Both() => ((a.Middle.X - b.Middle.X) / (a.Mass + b.Mass), (a.Middle.Y + b.Middle.Y) / (a.Mass + b.Mass));
        (float X, float Y) from = Both();
        float drop = 0f, falls = (a.Mass * a.Vy + b.Mass * b.Vy) / (a.Mass + b.Mass);
        for (int i = 0; i < 300; i++)
        {
            (float X, float Y) p = a.Hook, q = b.Hook, v = a.HookSpeed, u = b.HookSpeed;
            float x = apart - b.X - q.X - a.X - p.X, y = high + startY + b.Y + q.Y - a.Y - p.Y, d = MathF.Sqrt(x * x + y * y);
            (x, y) = (x / d, y / d);
            if (i == 0) cable.Hook(d);
            cable.Step(d, (-u.X - v.X) * x + (u.Y - v.Y) * y, 1f, a.Gives(x, y, true) + b.Gives(x, -y, true), Dt);
            float t = cable.Model.Tension;
            a.Cable(t * x, t * y, true);
            b.Cable(t * x, -t * y, true);
            a.Step();
            b.Step();
            falls -= G * Dt;
            drop += falls * Dt;
        }
        (float X, float Y) to = Both();
        float offX = to.X - from.X, offY = to.Y - from.Y - drop;
        return (MathF.Sqrt(offX * offX + offY * offY), MathF.Max(MathF.Abs(a.Nod), MathF.Abs(b.Nod)) * 57.3f);
    }

    /// <summary>A turn worked out with the whole rotation, sine and cosine, against the short way of the game. Any direction.</summary>
    private static float Exactly(Point3 v, Point3 w, Point3 up)
    {
        float size = MathF.Sqrt(w.X * w.X + w.Y * w.Y + w.Z * w.Z);
        if (size == 0f) return 0f;
        double a = -size * Dt, c = Math.Cos(a), s = Math.Sin(a), x = w.X / size, y = w.Y / size, z = w.Z / size, lies = x * up.X + y * up.Y + z * up.Z;
        // Back by one step: where the springs pointed before.
        double wasX = up.X * c + (y * up.Z - z * up.Y) * s + x * lies * (1 - c), wasY = up.Y * c + (z * up.X - x * up.Z) * s + y * lies * (1 - c), wasZ = up.Z * c + (x * up.Y - y * up.X) * s + z * lies * (1 - c);
        return (float)(v.X * (up.X - wasX) + v.Y * (up.Y - wasY) + v.Z * (up.Z - wasZ));
    }

    public static void Table()
    {
        Console.WriteLine("free fall, trailer kg | cable up, degrees | off after 3 s, mm, as it was | the wheels hear | nods, degrees");
        foreach (float load in new[] { 0f, 4536f })
            foreach (float steep in new[] { -30f, 0f, 30f })
            {
                var old = Fall(load, steep, false);
                var now = Fall(load, steep, true);
                Console.WriteLine($"{load:0} | {steep:0} | {old.Off * 1000f:0} | {now.Off * 1000f:0} | {now.Nods:0}");
            }
        Console.WriteLine("crest, km/h | radius, m | axle | carries of one wheel, N, as it was | now | with 1 ms | should");
        foreach (bool axle in new[] { false, true })
            foreach (var (speed, radius) in new[] { (30f, 28f), (50f, 40f), (15f, 12f) })
                Console.WriteLine($"{speed:0} | {radius:0} | {axle} | {Crest(speed / 3.6f, radius, false, axle, Dt).Carries:0} | {Crest(speed / 3.6f, radius, true, axle, Dt).Carries:0} | {Crest(speed / 3.6f, radius, true, axle, 0.001f).Carries:0} | {Crest(speed / 3.6f, radius, true, axle, Dt).Should:0}");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        float sum = 0f;
        for (int i = 0; i < 20000000; i++) sum += TyreGive.Turned(new Point3(i & 7, 1f, 2f), new Point3(0.1f, 0.2f, sum * 1e-9f), new Point3(0f, 1f, 0f), Dt);
        Console.WriteLine($"cost: {watch.Elapsed.TotalMilliseconds / 20f:0.0} ns for a wheel ({sum:0})");
        foreach (bool axle in new[] { false, true })
            foreach (float falls in new[] { 0f, -30f })
                Console.WriteLine($"rod, axle {axle}, falls {falls}: {Rod(8.33f, falls, 0.3f, false, axle) * 1000f:0.0} mm, hears {Rod(8.33f, falls, 0.3f, true, axle) * 1000f:0.00} mm");
    }

    public static void Run(Action<string, bool, string> check)
    {
        float worst = 0f, leans = 0f, still = 0f;
        var dice = new Random(62);
        float Any(float most) => most * (2f * (float)dice.NextDouble() - 1f);
        for (int i = 0; i < 2000; i++)
        {
            Point3 speed = new Point3(Any(30f), Any(30f), Any(30f)), spin = new Point3(Any(2f), Any(2f), Any(2f)), up = new Point3(Any(1f), Any(1f), Any(1f));
            float length = MathF.Sqrt(up.X * up.X + up.Y * up.Y + up.Z * up.Z);
            up = new Point3(up.X / length, up.Y / length, up.Z / length);
            worst = MathF.Max(worst, MathF.Abs(TyreGive.Turned(speed, spin, up, Dt) - Exactly(speed, spin, up)));
            leans = MathF.Max(leans, MathF.Abs(TyreGive.Turned(spin, spin, up, Dt)));
            still = MathF.Max(still, MathF.Abs(TyreGive.Turned(speed, default, up, Dt)));
        }
        check("giving tyres: what a wheel gains along its springs when they turn is what the whole turn says, in any direction", worst < 0.0005f, $"off by at most {worst * 1000f:0.000} mm/s in a step, at up to 50 m/s and 3 rad/s");
        check("giving tyres: whoever was put down and does not turn gives its wheels nothing, and an axle gains no leaning", still == 0f && leans < 1e-6f, $"{still} m/s, {leans:0.0000000} rad/s");

        foreach (bool axle in new[] { false, true })
        {
            string name = axle ? "a solid axle" : "a wheel";
            float off = 0f, old = float.MaxValue;
            foreach (float falls in new[] { 0f, -30f })
            {
                off = MathF.Max(off, Rod(8.33f, falls, 0.3f, true, axle));
                old = MathF.Min(old, Rod(8.33f, falls, 0.3f, false, axle));
            }
            check($"giving tyres: {name} that nothing pushes goes straight on while the truck nods round it", off < 0.001f && old > 0.5f, $"{off * 1000f:0.00} mm off after 1 s at 30 km/h and 0.3 rad/s, also falling at 30 m/s; without hearing of it at least {old * 1000f:0} mm");

            bool good = true;
            string line = "";
            foreach (var (speed, radius) in new[] { (30f, 28f), (50f, 40f), (15f, 12f) })
            {
                var now = Crest(speed / 3.6f, radius, true, axle, Dt);
                float before = Crest(speed / 3.6f, radius, false, axle, Dt).Carries;
                good &= MathF.Abs(now.Carries - now.Should) < 0.005f * TyreGive.WheelMass * G && MathF.Abs(before - now.Should) > 400f;
                line += $" {speed:0} km/h on {radius:0} m: {now.Carries:0} N, should be {now.Should:0}, before {before:0};";
            }
            check($"giving tyres: over a crest {name} presses on the ground less by what keeps it on its round way", good, $"of the weight of one wheel the ground carries{line}");
        }

        foreach (float load in new[] { 0f, 4536f })
            foreach (float steep in new[] { -30f, 0f, 30f })
            {
                var old = Fall(load, steep, false);
                var now = Fall(load, steep, true);
                check($"giving tyres: truck and trailer on one cable in free fall, cable {steep:0} degrees up, trailer with {load:0} kg: hearing that they nod takes away at least nine tenths of how far their middle strays", now.Off < 0.1f * old.Off,
                    $"{now.Off * 1000f:0} mm after 3 s, before {old.Off * 1000f:0}; what is left is above the 2 mm of the check in the game");
            }
    }
}
