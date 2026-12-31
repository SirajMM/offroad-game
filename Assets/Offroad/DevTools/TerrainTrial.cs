#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "terrain": the large map as Unity's own Terrain, for the comparison the technology rules ask for. Not in the game. Four tiles of 1,024 m with a height every metre, which is what our own
    /// squares have near the truck. Measures what making them takes, what they hold in memory, and how far they are from the land; asks for no picture. docs/plans/map-cells.md, M2.
    /// </summary>
    internal static class TerrainTrial
    {
        private const int Side = 1024, Points = Side + 1;

        public static IEnumerator Run(DriveCheck check)
        {
            while (!WarmUp.Done) yield return null;
            Land land = Land.CreateWide(Object.FindFirstObjectByType<TestTrack>().grounds.Copy(), TestTrack.LargeMap());
            const float left = -1024f, below = -944f;
            var tiles = new float[4][,];
            var clock = Stopwatch.StartNew();
            for (int t = 0; t < 4; t++)
            {
                float[,] all = tiles[t] = new float[Points, Points];
                float x0 = left + t % 2 * Side, z0 = below + t / 2 * Side;
                Parallel.For(0, Points, z => { for (int x = 0; x < Points; x++) all[z, x] = land.At(x0 + x, z0 + z).Height; });
            }
            double worked = clock.Elapsed.TotalSeconds;
            float low = tiles.Min(t => t.Cast<float>().Min()), high = tiles.Max(t => t.Cast<float>().Max()), tall = high - low;
            foreach (float[,] t in tiles) for (int z = 0; z < Points; z++) for (int x = 0; x < Points; x++) t[z, x] = (t[z, x] - low) / tall;
            yield return null;

            long before = Profiler.GetTotalAllocatedMemoryLong(), graphics = Profiler.GetAllocatedMemoryForGraphicsDriver(), held = 0;
            double handed = 0.0, bodies = 0.0, longest = 0.0;
            var made = new Terrain[4];
            for (int t = 0; t < 4; t++)
            {
                clock.Restart();
                var data = new TerrainData { heightmapResolution = Points };
                data.size = new Vector3(Side, tall, Side);
                data.SetHeights(0, 0, tiles[t]);
                handed += clock.Elapsed.TotalMilliseconds;
                double one = clock.Elapsed.TotalMilliseconds;
                clock.Restart();
                var thing = new GameObject("Terrain " + t);
                thing.transform.position = new Vector3(left + t % 2 * Side, low + 500f, below + t / 2 * Side); // above the real land, so nothing else is hit
                thing.AddComponent<TerrainCollider>().terrainData = data;
                made[t] = thing.AddComponent<Terrain>();
                made[t].terrainData = data;
                Physics.SyncTransforms();
                bodies += clock.Elapsed.TotalMilliseconds;
                longest = Math.Max(longest, one + clock.Elapsed.TotalMilliseconds);
                held += Profiler.GetRuntimeMemorySizeLong(data);
                yield return null;
            }
            long taken = Profiler.GetTotalAllocatedMemoryLong() - before, more = Profiler.GetAllocatedMemoryForGraphicsDriver() - graphics;

            float most = 0f, onRoad = 0f;
            int rays = 0, missed = 0;
            var random = new System.Random(4);
            foreach (Route way in land.Routes)
                for (float along = 0f; along < way.Length; along += 2.3f)
                {
                    way.Sample(along, out float x, out _, out float z, out _, out _);
                    onRoad = Mathf.Max(onRoad, Off(x, z));
                }
            for (int i = 0; i < 4000; i++) most = Mathf.Max(most, Off(left + 2f + (float)random.NextDouble() * 2044f, below + 2f + (float)random.NextDouble() * 2044f));
            float Off(float x, float z)
            {
                rays++;
                if (Physics.Raycast(new Vector3(x, high + 600f, z), Vector3.down, out RaycastHit hit, 700f + tall, ~0, QueryTriggerInteraction.Ignore) && hit.collider is TerrainCollider) return Mathf.Abs(hit.point.y - 500f - land.At(x, z).Height);
                missed++;
                return 0f;
            }
            check.Report("the large map stands as four Terrains", missed < rays / 100, $"{missed} of {rays} rays missed");
            Debug.Log($"DRIVECHECK terrain {Points * Points * 4 / 1e6:0.0} million heights worked out in {worked:0.00} s with {Environment.ProcessorCount} cores; handed over in {handed:0} ms, colliders {bodies:0} ms, the longest tile {longest:0} ms on the main thread");
            Debug.Log($"DRIVECHECK terrain holds {held / 1048576f:0.0} MB as Unity counts the data, {taken / 1048576f:0.0} MB more in all, {more / 1048576f:0.0} MB more for graphics; heights in steps of {tall / 32767f * 1000f:0.0} mm");
            Debug.Log($"DRIVECHECK terrain is at most {onRoad * 100f:0.0} cm off on the roads and {most * 100f:0.0} cm elsewhere");
            foreach (Terrain t in made) Object.Destroy(t.gameObject);
        }
    }
}
#endif
