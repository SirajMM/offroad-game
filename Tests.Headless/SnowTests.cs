using System;
using Offroad.Core;

/// <summary>Where snow begins for the wheels, and the height told to whoever draws it: docs/plans/snow.md.</summary>
internal static class SnowTests
{
    public static void Run(Action<string, bool, string> check)
    {
        Land land = Land.Create(On.List);
        int asked = 0, wrong = 0, snowy = 0;
        float lowest = float.MaxValue, highest = 0f;
        for (float x = land.MinX + 1f; x < land.MaxX - 1f; x += 3.7f)
            for (float z = land.MinZ + 1f; z < land.MaxZ - 1f; z += 3.7f)
            {
                float height = land.At(x, z).Height, from = Land.SnowFrom(x, z);
                (lowest, highest) = (MathF.Min(lowest, from), MathF.Max(highest, from));
                if (MathF.Abs(height - from) < 0.001f) continue; // on the line itself the last digit decides
                asked++;
                bool snow = land.SurfaceAt(x, z).Equals(land.Grounds.Snow);
                if (snow) snowy++;
                if (snow != height > from) wrong++;
            }
        check("wheels grip as on snow exactly above the height that is told to the picture", wrong == 0 && snowy > 500, $"{wrong} of {asked} places the other way, {snowy} with snow");
        check("that height fits the small map of the trial ground, 40 to 53 m", lowest >= 40f && highest <= 53f, $"{lowest:0.0} to {highest:0.0} m");
    }
}
