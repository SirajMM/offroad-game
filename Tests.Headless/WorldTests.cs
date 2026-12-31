using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Offroad.Core;

/// <summary>The large map on trial: which squares are wanted, and whether its land can be driven.</summary>
internal static partial class Program
{
    private static void WorldTests()
    {
        var tree = new CellTree(-1024f, -944f, 32f, 7);
        Check("the coarsest square is the whole map", tree.Width == 2048f && tree.FineWithin == 96f, $"{tree.Width:0} m, fine within {tree.FineWithin:0} m");

        // Driven all over the map, also beside it: every place covered once, fine where the truck is, never too many.
        var wanted = new List<CellId>();
        var random = new Random(3);
        bool once = true, fine = true;
        int most = 0, changes = 0;
        HashSet<CellId> before = null;
        float x = -900f, z = -900f, heading = 0.6f;
        for (int step = 0; step < 6000; step++)
        {
            heading += (float)(random.NextDouble() - 0.5) * 0.3f;
            x += MathF.Sin(heading) * 4f; z += MathF.Cos(heading) * 4f;
            if (MathF.Abs(x) > 1100f || MathF.Abs(z - 80f) > 1100f) heading += 1.5f;
            tree.Choose(x, z, wanted);
            float area = wanted.Sum(id => tree.Size(id.Level) * tree.Size(id.Level));
            once &= area == 2048f * 2048f;
            foreach (CellId id in wanted) fine &= id.Level == 0 || tree.Distance(id, x, z) >= tree.FineWithin;
            most = Math.Max(most, wanted.Count);
            var now = new HashSet<CellId>(wanted);
            if (before != null) changes += now.Count(id => !before.Contains(id));
            before = now;
        }
        bool apart = true;
        for (int i = 0; i < wanted.Count; i++) for (int j = 0; j < i; j++) apart &= !wanted[i].Overlaps(wanted[j]);
        Check("the squares cover the map exactly once, wherever the truck is", once && apart, "6000 places");
        Check("near the truck all of them are fine", fine, "within 96 m");
        Check("their number stays small", most < 250, $"at most {most}, {changes / 24f:0} new ones for each km");

        // To and fro over a border.
        var still = new CellTree(-1024f, -944f, 32f, 7);
        still.Choose(0f, 0f, wanted);
        int flips = 0;
        HashSet<CellId> last = null;
        for (int i = 0; i < 100; i++)
        {
            still.Choose(i % 2 == 0 ? -6f : 6f, 3f, wanted);
            var now = new HashSet<CellId>(wanted);
            if (i > 2 && !now.SetEquals(last)) flips++;
            last = now;
        }
        Check("to and fro over a border loads nothing", flips == 0, "");
        still.Choose(float.NaN, float.PositiveInfinity, wanted);
        Check("nonsense does no harm", wanted.Count > 0 && still.At(float.NaN, 1e9f).Equals(new CellId(0, 0, 63)), $"{wanted.Count} squares");
        Check("squares know who lies in whom", new CellId(0, 5, 6).Overlaps(new CellId(2, 1, 1)) && new CellId(2, 1, 1).Overlaps(new CellId(0, 5, 6)) && !new CellId(0, 8, 6).Overlaps(new CellId(2, 1, 1)) && !new CellId(0, 1, 0).Overlaps(new CellId(0, 0, 0)), "");

        HeldTests();

        var watch = Stopwatch.StartNew();
        Land land = Land.CreateWide(On.List);
        double seconds = watch.Elapsed.TotalSeconds;
        Route way = land.Routes[land.Routes.Length - 1];
        Check("the large land can be made, and is large", land.MinX == -1024f && land.MaxX == 1024f && land.MinZ <= -944f && land.MaxZ >= 1104f, $"{land.MaxX - land.MinX:0} by {land.MaxZ - land.MinZ:0} m in {seconds:0.0} s");
        Check("its long way can be driven", way.Length > 4000f && way.SteepestGrade() < 0.125f && way.SharpestBend() > 16f, $"{way.Length:0} m, at most {way.SteepestGrade() * 100f:0} % steep, sharpest bend {way.SharpestBend():0} m, up to {way.HighestPoint():0} m high");
        PlantingTests(land, way);
        LargeMapTests(land, way);
        bool real = true;
        for (int i = 0; i < 4000; i++) { float h = land.Height((float)random.NextDouble() * 2048f - 1024f, (float)random.NextDouble() * 2048f - 944f); real &= h > -30f && h < 250f; }
        Check("every place on it has a height", real, "4000 places");
    }

    /// <summary>Ground stays under what the truck leaves behind: fine there, the map still covered once, and few squares more.</summary>
    private static void HeldTests()
    {
        var with = new CellTree(-1024f, -944f, 32f, 7);
        var without = new CellTree(-1024f, -944f, 32f, 7);
        var wanted = new List<CellId>();
        var alone = new List<CellId>();
        var held = new List<(float X, float Z)> { (0f, 0f), (700f, -500f) };
        bool once = true, fine = true, same = true;
        int more = 0;
        for (int step = 0; step < 2000; step++)
        {
            float x = MathF.Sin(step * 0.011f) * 900f, z = 80f + MathF.Cos(step * 0.007f) * 900f;
            held[0] = (MathF.Sin(step * 0.05f) * 300f, step * 0.4f); // one rolls, one stands
            with.Choose(x, z, wanted, held);
            without.Choose(x, z, alone);
            once &= wanted.Sum(id => with.Size(id.Level) * with.Size(id.Level)) == 2048f * 2048f;
            foreach ((float hx, float hz) in held)
                for (int i = 0; i < 9; i++) fine &= wanted.Contains(with.At(hx + (i % 3 - 1) * 16f, hz + (i / 3 - 1) * 16f)); // At gives the finest square
            more = Math.Max(more, wanted.Count - alone.Count);
        }
        for (int i = 0; i < wanted.Count; i++) for (int j = 0; j < i; j++) once &= !wanted[i].Overlaps(wanted[j]);
        held.Clear();
        with.Choose(-900f, -900f, wanted, held);
        without.Choose(-900f, -900f, alone);
        same = new HashSet<CellId>(wanted).SetEquals(alone);
        Check("what is left behind keeps the finest ground under it, wherever the truck goes", fine, "a standing and a rolling one, 2000 places");
        Check("and the map is still covered exactly once", once, "");
        Check("each costs a few squares, not a second view", more > 0 && more <= 110, $"at most {more} more for two");
        Check("let go, nothing of it stays", same, "");
    }

    /// <summary>Trees and rocks on trial: the same whatever is asked for first, once each, and where they may stand.</summary>
    private static void PlantingTests(Land land, Route way)
    {
        var planting = new Planting(land, way, 1800f, 2700f, 160f);
        static string Text(IEnumerable<Plant> plants) => string.Join("|", plants.OrderBy(p => p.X).ThenBy(p => p.Z).Select(p => FormattableString.Invariant($"{p.X:R},{p.Z:R},{p.Size:R},{p.Turn:R},{p.LeanX:R},{p.LeanZ:R},{p.Kind},{p.Rock}")));
        List<Plant> All(float square, bool backwards)
        {
            var found = new List<Plant>();
            var corners = new List<(float, float)>();
            for (float cx = -1024f; cx < 1024f; cx += square) for (float cz = -944f; cz < 1104f; cz += square) corners.Add((cx, cz));
            if (backwards) corners.Reverse();
            foreach ((float cx, float cz) in corners) planting.In(cx, cz, square, found);
            return found;
        }
        List<Plant> all = All(32f, false);
        string text = Text(all);
        Check("the same forest from small and large squares, forwards and backwards", text == Text(All(32f, true)) && text == Text(All(128f, false)), $"{all.Count} plants, {all.Count(p => p.Rock)} of them rocks");
        var bags = new System.Collections.Concurrent.ConcurrentBag<Plant>();
        System.Threading.Tasks.Parallel.For(0, 32 * 32, i => { var some = new List<Plant>(); planting.In(-1024f + i % 32 * 64f, -944f + i / 32 * 64f, 64f, some); foreach (Plant p in some) bags.Add(p); });
        Check("and from many threads at once", text == Text(bags), "");
        Check("another list from the same land is the same", text == Text(new Func<List<Plant>>(() => { planting = new Planting(land, way, 1800f, 2700f, 160f); return All(64f, false); })()), "");

        float nearest = float.MaxValue, road = float.MaxValue;
        List<Plant> row = all.OrderBy(p => p.X).ToList();
        for (int i = 0; i < row.Count; i++)
        {
            for (int j = i + 1; j < row.Count && row[j].X - row[i].X < 4f; j++) nearest = MathF.Min(nearest, MathF.Sqrt((row[i].X - row[j].X) * (row[i].X - row[j].X) + (row[i].Z - row[j].Z) * (row[i].Z - row[j].Z)));
            road = MathF.Min(road, land.FromRoad(row[i].X, row[i].Z) - (row[i].Rock ? row[i].Size * 0.5f : 0f));
        }
        Check("none stands on the road or in another", nearest > Planting.Apart - 0.01f && road >= 2.99f, $"{nearest:0.0} m apart, {road:0.0} m from the road at least");
        Check("all their values can be used", all.All(p => p.Size >= (p.Rock ? 0.5f : 0.75f) && p.Size <= (p.Rock ? 2.5f : 1.45f) && p.Kind >= 0 && p.Kind < (p.Rock ? Planting.RockKinds : Planting.TreeKinds) && MathF.Abs(p.LeanX) <= 3f)
            && all.Where(p => !p.Rock).Select(p => p.Kind).Distinct().Count() == Planting.TreeKinds && all.Where(p => p.Rock).Select(p => p.Kind).Distinct().Count() == Planting.RockKinds, "");
    }
}
