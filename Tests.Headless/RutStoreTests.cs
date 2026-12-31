using System;
using Offroad.Core;

/// <summary>Ruts along whole routes, <see cref="RutStore"/>: kept exactly, put away and saved without losing any, and never a stop because of damaged bytes.</summary>
internal static partial class Program
{
    private static void RutStoreTests()
    {
        const int land = 7;
        float radius = VehicleTests.Heavy.Tyre.Radius, width = VehicleTests.Heavy.Tyre.Width;
        void check(string name, bool ok, string detail) => Check("ruts: " + name, ok, detail);
        bool Same(byte[] a, byte[] b) => a.AsSpan().SequenceEqual(b);
        RutStore Again(byte[] data, int most = 100000) => RutStore.Read(data, land, most, out RutStore s) == RutStore.Found.Good ? s : null;

        const float hx = 0.6f, hz = 0.8f;
        void Line(RutStore s, float step, float sink, int times, float far = 10f)
        {
            for (int n = 0; n < times; n++)
                for (int i = 1; i * step <= far; i++)
                {
                    float a = (i - 1) * step, b = i * step;
                    s.Roll(-3f + hx * a, -4f + hz * a, -3f + hx * b, -4f + hz * b, hx, hz, sink, radius, width);
                }
        }
        string counted = "";
        bool right = true;
        foreach (float step in new[] { 0.001f, 0.0137f, 0.05f, 0.2f })
        {
            var s = new RutStore(land);
            Line(s, step, 0.15f, 3);
            int least = 255, most = 0;
            float shallow = 9f, deep = 0f;
            for (float a = 1f; a <= 9f; a += 0.05f)
            {
                int p = s.Passes(-3f + hx * a, -4f + hz * a);
                (least, most) = (Math.Min(least, p), Math.Max(most, p));
                float d = s.Depth(-3f + hx * a, -4f + hz * a);
                (shallow, deep) = (MathF.Min(shallow, d), MathF.Max(deep, d));
            }
            right &= least == 3 && most == 3 && deep <= 0.1501f && shallow > 0.135f;
            counted += $"{(counted == "" ? "" : "; ")}steps of {step * 100f:0.0} cm: {least} to {most} passes, {shallow * 100f:0.0} to {deep * 100f:0.0} cm";
        }
        check("three passes count as three and are as deep as the wheel sank, at any speed", right, counted + ", of 15");

        // What the game does while a wheel rolls: only the cells near its middle.
        RutStore full = new RutStore(land), quick = new RutStore(land);
        for (int i = 1; i <= 400; i++)
            foreach (RutStore s in new[] { full, quick }) s.Roll(hx * (i - 1) * 0.027f, hz * (i - 1) * 0.027f, hx * i * 0.027f, hz * i * 0.027f, hx, hz, 0.12f + 0.03f * MathF.Sin(i * 0.05f), radius, width, s == full);
        float off = 0f;
        for (float a = 1f; a < 9f; a += 0.031f) for (float b = -0.3f; b <= 0.3f; b += 0.031f) off = MathF.Max(off, MathF.Abs(full.Depth(hx * a - hz * b, hz * a + hx * b) - quick.Depth(hx * a - hz * b, hz * a + hx * b)));
        check("a rolling wheel leaves the same rut with a fifth of the work", off < 0.003f, $"{off * 1000f:0.0} mm apart at most");

        var standing = new RutStore(land);
        for (int i = 0; i < 500; i++) standing.Roll(1f, 1f, 1f, 1f, 0f, 1f, 0.1f, radius, width);
        check("a wheel that stands presses but does not pass", standing.Passes(1f, 1f) == 0 && standing.Depth(1f, 1f) > 0.09f, $"{standing.Depth(1f, 1f) * 100f:0.0} cm after 5 s");
        check("beside the wheel the ground stays whole", standing.Depth(1f + 0.5f * width + 0.11f, 1f) == 0f && standing.Depth(1f, 1f + radius) == 0f && standing.Depth(-50f, 80f) == 0f, "");
        int stamp = standing.Stamp(0, 0);
        standing.Roll(1f, 1f, 1f, 1f, 0f, 1f, 0.05f, radius, width);
        check("only what changes is shown anew", stamp > 0 && standing.Stamp(0, 0) == stamp && standing.Stamp(9, 9) == 0, "");

        // The wheel of the game put back into its own rut.
        var wheel = new TyreContact(radius, width, 5, 9);
        float lifted = 0f;
        for (int n = 0; n < 40; n++)
        {
            float angle = n % 4 * 0.23f, sx = MathF.Sin(angle), sz = MathF.Cos(angle), x = 2f + 0.05f * n / 40f;
            var s = new RutStore(land);
            for (int i = 1; i <= 80; i++) s.Roll(x + sx * ((i - 1) * 0.03f - 1.2f), 2f + sz * ((i - 1) * 0.03f - 1.2f), x + sx * (i * 0.03f - 1.2f), 2f + sz * (i * 0.03f - 1.2f), sx, sz, 0.2f, radius, width);
            lifted = MathF.Max(lifted, wheel.Find(new Shape((a, b) => -s.Depth(a, b)), new WheelPose { X = x, Y = radius - 0.2f, Z = 2f, HeadX = sx, HeadZ = sz }).Lift);
        }
        check("a wheel fits the rut it made", lifted < 0.01f, $"lifted by at most {lifted * 1000f:0.0} mm");

        var first = new RutStore(land);
        var second = new RutStore(land);
        void Track(RutStore s, float x) { for (int i = 1; i < 200; i++) s.Roll(x, i * 0.04f - 0.04f, x, i * 0.04f, 0f, 1f, 0.12f, radius, width); }
        Track(first, -20f); Track(first, 33f); Track(second, 33f); Track(second, -20f);
        byte[] bytes = first.Write();
        RutStore back = Again(bytes);
        bool equal = back != null && back.Count == first.Count;
        for (float x = -21f; equal && x < 35f; x += 0.11f) for (float z = -1f; z < 9f; z += 0.13f) equal &= back.Depth(x, z) == first.Depth(x, z) && back.Passes(x, z) == first.Passes(x, z);
        check("saved and read they are the same to the bit, in whatever order they were driven", equal && Same(back.Write(), bytes) && Same(bytes, second.Write()), $"{bytes.Length} bytes, {first.Count} pieces");

        // Hardly any room, and a break in the middle: nothing may be lost.
        RutStore roomy = new RutStore(land), small = new RutStore(land, 0.05f, 6), broken = new RutStore(land, 0.05f, 6);
        Line(roomy, 0.05f, 0.1f, 2, 40f); Line(roomy, 0.05f, 0.17f, 1, 40f);
        Line(small, 0.05f, 0.1f, 2, 40f); Line(small, 0.05f, 0.17f, 1, 40f);
        Line(broken, 0.05f, 0.1f, 2, 40f);
        broken = Again(broken.Write(), 6);
        Line(broken, 0.05f, 0.17f, 1, 40f);
        check("with little room and after a break they are the same", small.PutAway > 20 && small.Open <= 6 && Same(roomy.Write(), small.Write()) && Same(roomy.Write(), broken.Write()), $"{roomy.Count} pieces, put away {small.PutAway} times");

        int cut = 0, thrown = 0, looksWhole = 0, tried = 0;
        for (int n = 0; n < bytes.Length; n++)
            try { if (RutStore.Read(bytes.AsSpan(0, n).ToArray(), land, 100000, out _) == RutStore.Found.Good) cut++; } catch { thrown++; }
        var random = new Random(5);
        for (int n = 0; n < 5000; n++)
        {
            byte[] bad = (byte[])bytes.Clone();
            for (int k = random.Next(1, 4); k > 0; k--) bad[random.Next(bad.Length)] = (byte)random.Next(256);
            if (Same(bad, bytes)) continue;
            tried++;
            try { if (RutStore.Read(bad, land, 100000, out _) == RutStore.Found.Good) looksWhole++; } catch { thrown++; }
        }
        byte[] newer = (byte[])bytes.Clone();
        newer[3] = RutStore.Newest + 1;
        check("damaged bytes never stop the game", cut == 0 && thrown == 0, $"{bytes.Length} cut lengths and {tried} changed saves; {looksWhole} changed ones look whole, so the file needs its checksum");
        check("a newer layout and another land are told apart", RutStore.Read(newer, land, 9, out _) == RutStore.Found.Newer && RutStore.Read(bytes, land + 1, 9, out _) == RutStore.Found.OtherLand, "");

        // Six wheels in one step, 5 cm further each, across the grid.
        double best = double.MaxValue;
        for (int round = 0; round < 6; round++)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int n = 0; n < 6; n++) for (int i = 1; i <= 200; i++) roomy.Roll(hx * (i - 1) * 0.05f, hz * (i - 1) * 0.05f, hx * i * 0.05f, hz * i * 0.05f, hx, hz, 0.15f, radius, width, false);
            best = Math.Min(best, watch.Elapsed.TotalMilliseconds * 1000.0 / 200.0);
        }
        Console.WriteLine($"ruts: pressing by six wheels takes {best:0.0} us a step on this computer");

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 1; i < 200; i++) first.Roll(33f, i * 0.04f - 0.04f, 33f, i * 0.04f, 0f, 1f, 0.15f, radius, width);
        long made = GC.GetAllocatedBytesForCurrentThread() - before;
        check("pressing known ground makes no garbage", made == 0, $"{made} bytes");

        // Two tracks for 2 km: up to 1365 pieces lie open, then each new one sends an old one away. What is asked for after Ready stays: blocks for a thousand and more pieces, and for what is packed.
        var far = new RutStore(land);
        far.Ready();
        long Ask(float from, float to, float sink)
        {
            long was = GC.GetAllocatedBytesForCurrentThread();
            for (float z = from; z < to; z += 0.05f) for (int side = -1; side <= 1; side += 2) far.Roll(side, z, side, z + 0.05f, 0f, 1f, sink + 0.02f * MathF.Sin(z * 9f), radius, width, false);
            return GC.GetAllocatedBytesForCurrentThread() - was;
        }
        Ask(0f, 5f, 0.1f);
        long near = Ask(5f, 600f, 0.1f);
        int put = far.PutAway;
        long beyond = Ask(600f, 2000f, 0.1f);
        check("new pieces make nothing while there is room, and hardly anything beyond", near == 0 && put == 0 && far.PutAway > 500 && beyond < 300 * far.PutAway, $"{near} bytes in 600 m; {beyond / 1024} KB that stay in 1400 m more, {far.PutAway} put away");
        Ask(0f, 5f, 0.12f);
        put = far.PutAway;
        long one = Ask(5f, 500f, 0.12f), other = Ask(700f, 1300f, 0.12f);
        check("ruts that were put away are opened, pressed deeper and put away without garbage", one + other == 0 && far.PutAway > put + 500, $"{one + other} bytes for {far.PutAway - put} pieces");

        // The stock below it, against a plain list of rows.
        var stock = new ByteStock();
        var rows = new System.Collections.Generic.List<(int First, byte[] Row)>();
        var into = new byte[3000];
        bool good = true;
        int held = 0;
        for (int n = 0; n < 40000; n++)
        {
            if (rows.Count < 300 || (rows.Count < 600 && random.Next(2) == 0))
            {
                var row = new byte[random.Next(12) == 0 ? random.Next(3000) : 64 * random.Next(4) + random.Next(3)];
                random.NextBytes(row);
                rows.Add((stock.Keep(row, 0, row.Length), row));
            }
            else
            {
                int at = random.Next(rows.Count);
                stock.Get(rows[at].First, rows[at].Row.Length, into, 0);
                good &= into.AsSpan(0, rows[at].Row.Length).SequenceEqual(rows[at].Row);
                stock.GiveBack(rows[at].First);
                rows[at] = rows[rows.Count - 1];
                rows.RemoveAt(rows.Count - 1);
            }
            if (n == 20000) held = stock.Held;
        }
        foreach ((int begin, byte[] row) in rows) { stock.Get(begin, row.Length, into, 0); good &= into.AsSpan(0, row.Length).SequenceEqual(row); }
        check("rows of bytes come back as they were kept, and the room is used again", good && stock.Held <= held + 70000, $"{rows.Count} rows left, {stock.Held / 1024} KB, {held / 1024} half way");
    }
}
