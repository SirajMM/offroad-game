using System;
using System.Threading.Tasks;
using Offroad.Core;

/// <summary>The ruts in the mud between two sessions, <see cref="MudTracks"/>, and the ruts of the land written while wheels go on: the same again, small, limited, and never a stop because of damaged bytes.</summary>
internal static partial class Program
{
    private static void MudTracksTests()
    {
        const int land = 3;
        float radius = VehicleTests.Heavy.Tyre.Radius, width = VehicleTests.Heavy.Tyre.Width;
        void check(string name, bool ok, string detail) => Check("mud kept: " + name, ok, detail);
        bool Same(byte[] a, byte[] b) => a.AsSpan().SequenceEqual(b);
        MudTracks Of(params RutField[] fields)
        {
            var t = new MudTracks(land);
            for (int i = 0; i < fields.Length; i++) t.Add(i * 30f - 20.004f, 25f - i * 0.5f, fields[i]);
            return t;
        }
        RutField Field() => new RutField(12f, 40f, 0.1f);
        byte[] Bytes(MudTracks t) { t.Take(); return t.Write(); }
        // Six wheels through the patch, each time a little beside the last.
        void Through(RutField f, int times, float sink = 0.22f)
        {
            for (int n = 0; n < times; n++)
                for (int side = -1; side <= 1; side += 2)
                    for (float z = 0f; z < 40f; z += 0.05f)
                        for (int axle = 0; axle < 3; axle++)
                        {
                            float at = z - axle * 1.4f, x = 6f + side + 0.7f * MathF.Sin(at * 0.2f + n * 2.4f), slope = 0.14f * MathF.Cos(at * 0.2f + n * 2.4f), far = MathF.Sqrt(1f + slope * slope);
                            f.Press(x, at, slope / far, 1f / far, sink + 0.05f * MathF.Sin(at * 1.7f + n), radius, width);
                        }
        }

        RutField once = Field(), often = Field(), whole = Field();
        Through(once, 1);
        Through(often, 8);
        MudTracks tracks = Of(once, often, whole);
        byte[] bytes = Bytes(tracks);
        check("nothing new, nothing to write", !tracks.Take() && Same(tracks.Write(), bytes), "");
        RutField[] back = { Field(), Field(), Field() };
        MudTracks again = Of(back);
        int told = 0;
        RutStore.Found found = again.Read(bytes, (f, r) => { if (f.CountX == once.CountX && !r.Empty) told++; });
        float off = 0f;
        for (int k = 0; k < 2; k++)
            for (int i = 0; i < once.Heights.Length; i++)
            {
                float was = (k == 0 ? once : often).Heights[i], now = back[k].Heights[i];
                off = MathF.Max(off, MathF.Abs(was - now));
            }
        check("the ruts are there again, half a mm off at most", found == RutStore.Found.Good && told == 2 && off < 0.00051f && back[2].Changes == 0, $"{off * 1000f:0.000} mm");
        check("read and written again they are the same to the bit", !again.Take() && Same(again.Write(), bytes) && Same(Bytes(again), bytes), $"{bytes.Length} bytes");
        MudTracks half = Of(once), full = Of(often);
        Console.WriteLine($"mud kept: a patch of 12 x 40 m driven through once takes {Bytes(half).Length} bytes, eight times {Bytes(full).Length}, of {once.Heights.Length * 4} as numbers");

        // A wheel standing in its rut presses once after each start, and the walls slump a little each time. Writing and reading must add nothing to that.
        RutField pit = Field(), stays = Field();
        foreach (RutField f in new[] { pit, stays }) for (int i = 0; i < 60; i++) f.Press(6f, 20f, 0f, 1f, 0.3f * i / 60f, radius, width);
        RutField last = pit;
        for (int start = 0; start < 50; start++)
        {
            RutField next = Field();
            Of(next).Read(Bytes(Of(last)), (f, r) => { });
            next.Press(6f, 20f, 0f, 1f, 0.295f, radius, width);
            stays.Press(6f, 20f, 0f, 1f, 0.295f, radius, width);
            last = next;
        }
        float apart = 0f, grown = 0f;
        for (int i = 0; i < pit.Heights.Length; i++) { grown = MathF.Max(grown, stays.Heights[i] - pit.Heights[i]); apart = MathF.Max(apart, MathF.Abs(last.Heights[i] - stays.Heights[i])); }
        check("fifty starts in the same rut are as fifty presses without a start", apart < 0.012f, $"{apart * 1000f:0.0} mm apart; the banks grew by {grown * 1000f:0.0} mm either way");

        // Ground that is not the same any more.
        MudTracks other = new MudTracks(land + 1), smaller = new MudTracks(land), used = Of(back[2], Field(), Field());
        var little = new RutField(12f, 30f, 0.1f);
        smaller.Add(-20.004f, 25f, little);
        Through(back[2], 1, 0.1f);
        float mine = back[2].Heights[200 * back[2].CountX + 70];
        bool left = other.Read(bytes, (f, r) => { }) == RutStore.Found.OtherLand && smaller.Read(bytes, (f, r) => { }) == RutStore.Found.Good && little.Heights[little.CountX * 100 + 50] == 0f;
        check("another land, or a patch of another size, stays smooth", left && little.Changes == 0, "");
        check("ground that was driven on meanwhile keeps what it has", used.Read(bytes, (f, r) => { }) == RutStore.Found.Good && back[2].Heights[200 * back[2].CountX + 70] == mine, "");

        int good = 0, thrown = 0, looksWhole = 0;
        MudTracks judge = Of(Field(), Field(), Field());
        for (int n = 0; n < bytes.Length; n += n < 200 ? 1 : 37)
            try { if (judge.Read(bytes.AsSpan(0, n).ToArray(), null) == RutStore.Found.Good) good++; } catch { thrown++; }
        var random = new Random(8);
        for (int n = 0; n < 600; n++)
        {
            byte[] bad = (byte[])bytes.Clone();
            for (int k = random.Next(1, 4); k > 0; k--) bad[n % 2 == 0 ? random.Next(40) : random.Next(bad.Length)] = (byte)random.Next(256);
            try { if (judge.Read(bad, null) == RutStore.Found.Good && !Same(bad, bytes)) looksWhole++; } catch { thrown++; }
        }
        byte[] newer = (byte[])bytes.Clone();
        newer[3]++;
        check("damaged bytes never stop the game", good == 0 && thrown == 0 && judge.Read(null, null) == RutStore.Found.Damaged && judge.Read(newer, null) == RutStore.Found.Newer, $"{thrown} thrown; {looksWhole} of 600 changed ones look whole, so the file needs its checksum");

        // The worst there can be: every cell as different from its neighbours as heights allow.
        RutField wild = Field();
        for (int i = 0; i < wild.Heights.Length; i++) wild.Heights[i] = random.Next(2) == 0 ? -0.6f : 0.14f;
        wild.Press(6f, 20f, 0f, 1f, 0.2f, radius, width);
        int worst = Bytes(Of(wild)).Length;
        check("a patch never takes more than 2.1 bytes a cell", worst < wild.Heights.Length * 2.1f, $"{worst} bytes for {wild.Heights.Length} cells of noise");

        // Pressed on while another thread writes: the file is the moment of the copy.
        RutField busy = Field();
        Through(busy, 2);
        MudTracks live = Of(busy);
        live.Take();
        Task<byte[]> writing = Task.Run(live.Write);
        Through(busy, 1, 0.35f);
        RutField quiet = Field();
        Through(quiet, 2);
        check("what is written is one moment, however long it takes", Same(writing.Result, Bytes(Of(quiet))) && live.Take(), "");
        long made = GC.GetAllocatedBytesForCurrentThread();
        live.Take();
        Through(busy, 1, 0.4f);
        live.Take();
        made = GC.GetAllocatedBytesForCurrentThread() - made;
        check("copying asks for no new memory", made == 0, $"{made} bytes");

        LimitedRuts(land, radius, width);
        // These tests leave much behind. Collected while a later test counts its garbage, some of it was counted there.
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    /// <summary>The ruts of the land: taken in one go, packed on another thread, and never more than there may be.</summary>
    private static void LimitedRuts(int land, float radius, float width)
    {
        bool Same(byte[] a, byte[] b) => a.AsSpan().SequenceEqual(b);
        void Track(RutStore s, float x, float from, float to) { for (float z = from; z < to; z += 0.05f) s.Roll(x, z - 0.05f, x, z, 0f, 1f, 0.12f + 0.02f * MathF.Sin(z), radius, width, false); }
        RutStore s = new RutStore(land), twin = new RutStore(land);
        foreach (RutStore one in new[] { s, twin }) { Track(one, 0f, 0f, 200f); Track(one, 40f, 0f, 200f); }
        var copy = new RutStore.Copy();
        s.Take(copy);
        Task<byte[]> writing = Task.Run(() => RutStore.Write(copy, int.MaxValue));
        Track(s, 0f, 0f, 100f);
        byte[] moment = writing.Result, all = twin.Write();
        s.Give(copy);
        Check("ruts: written on another thread they are one moment", Same(moment, all) && s.Changed > 0 && s.Changed < s.Count, $"{moment.Length} bytes, {s.Count} pieces, {s.Changed} to pack again");
        Track(twin, 0f, 0f, 100f);
        Check("ruts: what was pressed meanwhile is in the next ones", Same(s.Write(), twin.Write()) && s.Changed == 0, "");

        // Copied in several goes while a wheel goes on pressing, also in pieces that were not there at the beginning.
        RutStore goes = new RutStore(land), same = new RutStore(land);
        foreach (RutStore one in new[] { goes, same }) Track(one, 0f, 0f, 200f);
        var parts = new RutStore.Copy();
        int from = 0, times = 0, mostRooms = 0;
        while ((from = goes.Take(parts, from, 8)) >= 0)
        {
            foreach (RutStore one in new[] { goes, same }) Track(one, times % 2 == 0 ? 0f : 20f, times * 5f, times * 5f + 5f);
            mostRooms = Math.Max(mostRooms, parts.Rooms.Count - 8 * times++);
        }
        byte[] first = RutStore.Write(parts, int.MaxValue);
        goes.Give(parts);
        bool whole = RutStore.Read(first, land, 5000, out RutStore early) == RutStore.Found.Good;
        for (float z = 1f; z < 199f; z += 1f) whole &= early.Depth(0f, z) > 0.05f && early.Depth(0f, z) <= same.Depth(0f, z);
        Check("ruts: copied a few pieces at a time nothing is lost, whatever is pressed meanwhile", whole && times > 5 && mostRooms <= 8 && goes.Changed > 0 && Same(goes.Write(), same.Write()), $"{times + 1} goes, {goes.Count} pieces");

        // The first track is older than the second; then both are from an earlier session.
        int room = all.Length * 2 / 3;
        s.Take(copy);
        Track(s, 40f, 0f, 200f);
        s.Take(copy);
        byte[] limited = RutStore.Write(copy, room);
        RutStore.Read(limited, land, 5000, out RutStore kept);
        bool newest = true, some = false;
        for (float z = 1f; z < 199f; z += 1f) { newest &= kept.Depth(40f, z) > 0.05f; some |= kept.Depth(0f, z) == 0f; }
        Check("ruts: there are never more than there may be; the ones used longest ago go", limited.Length <= room && copy.LeftOut > 0 && newest && some, $"{limited.Length} of at most {room} bytes, {copy.LeftOut} pieces left out");
        RutStore.Read(all, land, 5000, out RutStore old);
        old.Take(copy);
        RutStore.Read(RutStore.Write(copy, room, 40f, 0f), land, 5000, out kept);
        Check("ruts: of those from an earlier session the furthest go", kept.Depth(40f, 2f) > 0.05f && kept.Depth(40f, 80f) > 0.05f && kept.Depth(40f, 198f) == 0f && Same(RutStore.Write(copy, room, 40f, 0f), RutStore.Write(copy, room, 40f, 0f)), "");
        var way = new RutStore(land);
        for (int lap = 0; lap < 3; lap++) for (int side = -1; side <= 1; side += 2) Track(way, side + lap * 0.25f, 0f, 300f);
        Console.WriteLine($"ruts: {way.Write().Length / 300f:0} bytes for each metre of road driven three times, {way.Count / 300f:0.0} pieces");
    }
}
