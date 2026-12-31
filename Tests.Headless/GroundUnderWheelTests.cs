using System;
using Offroad.Core;

/// <summary>What the ground under a wheel is made of is found by a shorter way on roads. It has to say the same as the long one, which works out height and slope everywhere: docs/plans/step-cost.md.</summary>
internal static class GroundUnderWheelTests
{
    public static void Run(Action<string, bool, string> check)
    {
        foreach (Land land in new[] { Land.Create(On.List), Land.CreateWide(On.List) })
        {
            int asked = 0, wrong = 0, short1 = 0;
            void Ask(float x, float z)
            {
                Place p = land.At(x, z);
                float height = p.Height;
                Surface now = land.SurfaceAt(x, z), long1;
                if (Land.Snow(x, height, z) > 0.5f) long1 = land.Grounds.Snow;
                else if (p.Road < 0.5f) long1 = MathF.Abs(land.Height(x + 1f, z) - height) + MathF.Abs(land.Height(x, z + 1f) - height) > 0.85f ? land.Grounds.Rock : land.Grounds.Grass;
                else { long1 = land.Grounds.Of(land.Routes[p.Route].Ground); short1++; }
                asked++;
                if (!now.Equals(long1)) wrong++;
            }
            float step = land.IsLarge ? 4.3f : 1.3f;
            for (float z = land.MinZ - 5f; z < land.MaxZ + 5f; z += step) for (float x = land.MinX - 5f; x < land.MaxX + 5f; x += step) Ask(x, z);
            foreach (Route road in land.Routes)
                for (float a = 0f; a < road.Length; a += 0.9f)
                {
                    road.Sample(a, out float x, out _, out float z, out _, out _);
                    for (float off = -5f; off <= 5f; off += 0.31f) { Ask(x + off, z); Ask(x, z + off); }
                }
            check($"the short way to the ground under a wheel says the same as the long one, {land.Id}", wrong == 0 && short1 > 10000, $"{wrong} of {asked} places differ, {short1} of them on a road");
        }
    }
}
