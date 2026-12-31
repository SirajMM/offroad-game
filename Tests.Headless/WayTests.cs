using System;
using System.Collections.Generic;
using Offroad.Core;

/// <summary>The way shown with a trailer: only forwards, and to one that was left somewhere.</summary>
internal static class WayTests
{
    public static void Run(Action<string, bool, string> check, Jobs jobs)
    {
        Land land = jobs.Land;
        var way = new List<Jobs.Way>();
        bool OnRoad(Jobs.Way w, int road, float from, float to)
        {
            if (w.Route != road) return true;
            float along = land.At(w.X, w.Z).Along;
            return along > from - 1f && along < to + 1f;
        }

        // From each lay-by to each other place, looking either way: it goes on that way, out at that end, and arrives.
        string wrong = "";
        int ways = 0;
        foreach (Stop from in jobs.Stops)
            foreach (Stop to in jobs.Stops)
                foreach (int ahead in new[] { 1, -1 })
                {
                    if (from == to || from.Route < 0) continue;
                    jobs.Path(from.X, from.Z, from.Route, from.Along, to, way, ahead);
                    ways++;
                    float end = land.Routes[from.Route].Length;
                    bool forwards = way.TrueForAll(w => OnRoad(w, from.Route, ahead > 0 ? from.Along : 0f, ahead > 0 ? end : from.Along));
                    if (!forwards || !to.Near(way[^1].X, way[^1].Z)) wrong += $" {from.Id}-{to.Id} {ahead}";
                }
        check("with a trailer the way goes on forwards from every lay-by", wrong == "" && ways > 0, $"{ways} ways{wrong}");

        // Which jobs a trailer that carries 4,536 kg can do: not the stone, and nothing up the sand. Down from there it can.
        wrong = "";
        foreach (Job j in jobs.All)
        {
            bool sand = j.To.Route >= 0 && land.Routes[j.To.Route].Ground == Ground.Sand;
            if (j.With(land, 4536f) != (j.Cargo.Id == "stone-blocks" ? Towing.TooHeavy : sand ? Towing.TooSteep : Towing.Can)) wrong += " " + j.Id;
        }
        int can = Array.FindAll(jobs.All, j => j.With(land, 4536f) == Towing.Can).Length;
        check("the trailer does six of the eight jobs: the stone is too heavy, and it does not get up the sand with a load", wrong == "" && can == 6, $"{can}{wrong}");

        // The place lies behind on the same road: a little way back is backed up, a long one driven round.
        Stop camp = Array.Find(jobs.Stops, s => s.Route == 0);
        Route road = land.Routes[0];
        road.Sample(camp.Along + 12f, out float x, out _, out float z, out _, out _);
        jobs.Path(x, z, 0, camp.Along + 12f, camp, way, 1);
        float near = Jobs.Length(way);
        road.Sample(camp.Along + 40f, out x, out _, out z, out _, out _);
        jobs.Path(x, z, 0, camp.Along + 40f, camp, way, 1);
        float round = Jobs.Length(way);
        jobs.Path(x, z, 0, camp.Along + 40f, camp, way);
        check("driven past by 12 m it leads back, by 40 m round and in again", near < 14f && round > 200f && Jobs.Length(way) < 42f, $"{near:0} and {round:0} m, without a trailer {Jobs.Length(way):0} m");

        Alone(check, jobs, camp);

        // To a trailer that was left on every road, beside it, on the field and up in the hills.
        wrong = "";
        long garbage = 0;
        var left = new List<(string Where, Stop At, float Within)>();
        for (int i = 0; i < land.Routes.Length; i++)
        {
            Route r = land.Routes[i];
            r.Sample(r.Length * 0.4f, out x, out _, out z, out float dx, out float dz);
            left.Add((r.Id, new Stop("Trailer", x, z, land), 1f));
            left.Add((r.Id + ", beside it", new Stop("Trailer", x + dz * 5f, z - dx * 5f, land), 6f));
        }
        left.Add(("field", new Stop("Trailer", -12f, -18f, land), 0.1f));
        left.Add(("hills", new Stop("Trailer", land.MinX + 20f, land.MinZ + 20f, land), 0.1f));
        foreach ((string where, Stop at, float within) in left)
            foreach (Stop from in jobs.Stops)
                for (int turn = 0; turn < 2; turn++)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    jobs.Path(from.X, from.Z, from.Route, from.Along, at, way);
                    if (turn > 0) garbage += GC.GetAllocatedBytesForCurrentThread() - before;
                    float off = MathF.Sqrt(MathF.Pow(way[^1].X - at.X, 2) + MathF.Pow(way[^1].Z - at.Z, 2));
                    if (off > within) wrong += $" {where} from {from.Id} {off:0.0} m";
                }
        check("the way leads to a trailer wherever it was left, without garbage", wrong == "" && garbage == 0, $"{left.Count} places, {garbage} bytes{wrong}");
        Stop home = new Stop("Trailer", -12f, -18f, land);
        jobs.Path(0f, -20f, -1, 0f, home, way);
        check("close by on the field it leads straight to it", way.Count == 2 && Jobs.Length(way) < 13f, $"{Jobs.Length(way):0.0} m");
    }

    /// <summary>A truck without a trailer: it goes on the way it looks, and backs up only where that is really shorter.</summary>
    private static void Alone(Action<string, bool, string> check, Jobs jobs, Stop camp)
    {
        Land land = jobs.Land;
        Route road = land.Routes[camp.Route];
        Stop depot = Array.Find(jobs.Stops, s => s.Route < 0);
        MudHole deep = Array.Find(road.Mud, m => m.Deep);
        var way = new List<Jobs.Way>();
        void From(float along, int looks, Stop to, float backing = Jobs.Backwards)
        {
            road.Sample(along, out float x, out _, out float z, out _, out _);
            jobs.Path(x, z, camp.Route, along, to, way, looks, backing);
        }
        bool Through(float along)
        {
            road.Sample(along, out float x, out _, out float z, out _, out _);
            return way.Exists(w => w.Route == camp.Route && (w.X - x) * (w.X - x) + (w.Z - z) * (w.Z - z) < 4f);
        }

        // Pulled out of the deep mud and looking on: before, the way led back through it, because that is shorter.
        float beyond = deep.At + deep.Length * 0.5f + 5f;
        From(beyond, 1, depot, 0f);
        float on = Jobs.Length(way);
        From(beyond, 0, depot);
        float shortest = Jobs.Length(way);
        bool before = Through(deep.At);
        From(beyond, 1, depot);
        check("out of the deep mud the way goes on, not back through it", before && !Through(deep.At) && Jobs.Length(way) == on, $"{Jobs.Length(way):0} m; the shortest, {shortest:0} m, led back through the mud: {before}");
        From(beyond, -1, depot);
        check("whoever looks back there goes back: it is the only road", Through(deep.At) && Jobs.Length(way) == shortest, $"{Jobs.Length(way):0} m");

        // Mud lies on both ways from the camp, and there is no third.
        From(camp.Along, 1, depot);
        (float ahead, bool wet) = (Jobs.Length(way), Through(deep.At));
        From(camp.Along, -1, depot);
        check("from the camp every way out goes through mud", wet && Array.Exists(road.Mud, m => !m.Deep && Through(m.At)), $"on {ahead:0} m through the deep hole, back {Jobs.Length(way):0} m through the other");

        From(camp.Along + 40f, 1, camp);
        float past = Jobs.Length(way);
        From(30f, 1, depot);
        check("driven past by 40 m, or 30 m into the wrong road, it leads back", past < 42f && !Through(60f) && Jobs.Length(way) < 100f, $"{past:0} and {Jobs.Length(way):0} m");

        // Everywhere on every road, looking either way, to every place: it arrives, and is never longer than going on would be.
        string wrong = "";
        int ways = 0;
        long garbage = 0;
        for (int round = 0; round < 2; round++)
            for (int i = 0; i < land.Routes.Length; i++)
                for (float along = 1f; along < land.Routes[i].Length; along += 23f)
                    foreach (Stop to in jobs.Stops)
                        foreach (int looks in new[] { 1, -1 })
                        {
                            land.Routes[i].Sample(along, out float x, out _, out float z, out _, out _);
                            long store = GC.GetAllocatedBytesForCurrentThread();
                            jobs.Path(x, z, i, along, to, way, looks, Jobs.Backwards);
                            if (round > 0) garbage += GC.GetAllocatedBytesForCurrentThread() - store;
                            float length = Jobs.Length(way);
                            bool arrives = to.Near(way[^1].X, way[^1].Z);
                            jobs.Path(x, z, i, along, to, way, looks);
                            ways++;
                            if (!arrives || length > Jobs.Length(way) + 0.01f) wrong += $" {i}/{along:0}-{to.Id} {looks}";
                        }
        check("from everywhere on every road the way arrives, without garbage", wrong == "" && garbage == 0, $"{ways} ways, {garbage} bytes{wrong}");
    }
}
