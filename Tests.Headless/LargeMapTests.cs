using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>The large map as something to play on: its roads hang together, its job can be done, and its forest leaves room.</summary>
internal static partial class Program
{
    private static readonly WorkList LargeWorks = UnityAsset.Read<WorkList>("Content/WorkLarge", "list");

    private static void LargeMapTests(Land land, Route way)
    {
        Check("the large map has a name of its own in saved games", land.Id == "large-map" && land.IsLarge && Land.Create(On.List).Id == "proving-ground", $"{land.Id}");
        bool ends = land.Routes.All(r => land.OnField(r.X[0], r.Z[0]) && land.OnField(r.X[r.Count - 1], r.Z[r.Count - 1]));
        Check("every road of the large map begins and ends at the field, so all are connected", ends, string.Join(", ", land.Routes.Select(r => $"{r.Id} {r.X[r.Count - 1]:0} {r.Z[r.Count - 1]:0}")));

        List<string> wrong = LargeWorks.Problems(land, Cargos);
        Check("the places and the job of the large map can be used", wrong.Count == 0 && LargeWorks.Jobs.Length == 1 && LargeWorks.Places.Length == 2, string.Join("; ", wrong));
        if (wrong.Count > 0) return;
        var jobs = new Jobs(land, Cargos, LargeWorks);
        Job job = jobs.All[0];
        // The rule of the usual jobs, worked out here a second time from the way itself.
        List<Jobs.Way> road = jobs.Path(job.From.X, job.From.Z, job.From.Route, job.From.Along, job.To);
        float seconds = 0f, longest = 0f;
        for (int i = 1; i < road.Count; i++)
        {
            float part = MathF.Sqrt((road[i].X - road[i - 1].X) * (road[i].X - road[i - 1].X) + (road[i].Z - road[i - 1].Z) * (road[i].Z - road[i - 1].Z));
            seconds += part / (road[i].Route < 0 ? 5.5f : 3.2f);
            if (road[i].Route >= 0 && road[i - 1].Route >= 0) longest = MathF.Max(longest, part);
        }
        int pay = (int)MathF.Round((100f + seconds * 1.5f + job.Cargo.Mass * 0.05f + job.Cargo.Fragility * 60f) / 10f) * 10;
        Check("its pay and time come from the rule of all jobs", job.Pay == pay && job.Bonus == (int)MathF.Round(pay * 0.025f) * 10 && job.Par == MathF.Ceiling((seconds + 15f) / 10f) * 10f,
            $"{job.Name}: {job.Distance:0} m, {job.Par:0} s, {job.Pay} and {job.Bonus} for being on time");
        Check("the way to the goal follows the long way without a gap", job.Distance > 1400f && job.Distance < 1700f && longest < 2.1f, $"{job.Distance:0} m, points at most {longest:0.0} m apart");

        // Lost in the hills: the way begins at the nearest road, not across the land to the field.
        (int route, float along) = land.NearestRoad(-650f, -300f);
        way.Sample(along, out float x, out _, out float z, out _, out _);
        float away = MathF.Sqrt((x + 650f) * (x + 650f) + (z + 300f) * (z + 300f)), least = float.MaxValue;
        for (int i = 0; i < way.Count; i++) least = MathF.Min(least, MathF.Sqrt((way.X[i] + 650f) * (way.X[i] + 650f) + (way.Z[i] + 300f) * (way.Z[i] + 300f)));
        Check("off every road the nearest one is found", land.Routes[route] == way && MathF.Abs(away - least) < 0.01f && !land.OnField(-650f, -300f), $"{away:0} m away, {along:0} m along");

        var planting = new Planting(land, 160f);
        var all = new List<Plant>();
        planting.In(-1024f, -944f, 2048f, all);
        float field = float.MaxValue, place = float.MaxValue, edge = float.MaxValue;
        foreach (Plant p in all)
        {
            float dx = MathF.Max(MathF.Max(land.FlatMinX - p.X, p.X - land.FlatMaxX), 0f), dz = MathF.Max(MathF.Max(land.FlatMinZ - p.Z, p.Z - land.FlatMaxZ), 0f);
            field = MathF.Min(field, MathF.Max(dx, dz));
            foreach (Stop stop in jobs.Stops) place = MathF.Min(place, MathF.Sqrt((p.X - stop.X) * (p.X - stop.X) + (p.Z - stop.Z) * (p.Z - stop.Z)));
            edge = MathF.Min(edge, land.FromRoad(p.X, p.Z) - (p.Rock ? p.Size * 0.5f : 0f));
        }
        Check("its forest stands along all roads and leaves field, places and roads free", all.Count > 20000 && field >= 8f && place >= 17.9f && edge >= 2.99f, $"{all.Count} plants, {field:0.0} m from the field, {place:0.0} m from a place, {edge:0.0} m from a road at least");
        int without = 0;
        for (float a = 20f; a < way.Length - 160f; a += 100f)
        {
            way.Sample(a + 50f, out x, out _, out z, out _, out _);
            if (!all.Any(p => (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < 80f * 80f)) without++;
        }
        Check("nowhere on the long way is it bare", without == 0, $"{without} of {(int)(way.Length / 100f)} stretches");
    }
}
