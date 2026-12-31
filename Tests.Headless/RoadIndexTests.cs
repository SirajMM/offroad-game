using System;
using Offroad.Core;

/// <summary>Which roads are near a place, <see cref="Land.At(float, float)"/>: the same as looking at every stretch of every road, without garbage, and kept in little memory.</summary>
internal static class RoadIndexTests
{
    public static void Run(Action<string, bool, string> check)
    {
        Land usual = Land.Create(On.List);
        long before = GC.GetTotalMemory(true);
        Land large = Land.CreateWide(On.List);
        float kept = (GC.GetTotalMemory(true) - before) / 1e6f;
        foreach (Land land in new[] { usual, large })
        {
            var random = new Random(11);
            int near = 0, wrong = 0;
            float worst = 0f;
            for (int n = 0; n < 3000; n++)
            {
                Route by = land.Routes[n % land.Routes.Length];
                by.Sample((float)random.NextDouble() * by.Length, out float x, out _, out float z, out _, out _);
                x += ((float)random.NextDouble() - 0.5f) * 110f;
                z += ((float)random.NextDouble() - 0.5f) * 110f;
                float least = Nearest(land, x, z);
                Place p = land.At(x, z);
                bool found = p.Route >= 0;
                if (found) near++;
                if (found != least <= 44f) wrong++;
                else if (found) worst = MathF.Max(worst, MathF.Abs(MathF.Abs(p.Offset) - least));
            }
            check($"the road found near a place is the nearest of all, {land.Id}", wrong == 0 && worst < 1e-3f && near > 1500, $"{near} of 3000 places by a road, {wrong} wrong, at most {worst * 1000f:0.000} mm apart");
        }
        check("the large land, heights and roads, takes less than 2 MB", kept < 2f, $"{kept:0.0} MB");

        Route way = large.Routes[large.Routes.Length - 1];
        large.SurfaceAt(way.X[50], way.Z[50]);
        long made = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 20; i < way.Count - 20; i++) large.SurfaceAt(way.X[i] + 1f, way.Z[i]);
        made = GC.GetAllocatedBytesForCurrentThread() - made;
        check("asking for the ground along a road makes no garbage", made == 0, $"{made} bytes");
    }

    private static float Nearest(Land land, float x, float z)
    {
        float least = float.MaxValue;
        foreach (Route r in land.Routes)
            for (int p = 0; p < r.Count - 1; p++)
            {
                float dx = r.X[p + 1] - r.X[p], dz = r.Z[p + 1] - r.Z[p], t = Mathx.Clamp01(((x - r.X[p]) * dx + (z - r.Z[p]) * dz) / (dx * dx + dz * dz));
                float ox = x - r.X[p] - dx * t, oz = z - r.Z[p] - dz * t;
                least = MathF.Min(least, MathF.Sqrt(ox * ox + oz * oz));
            }
        return least;
    }
}
