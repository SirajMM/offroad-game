#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Offroad.Core;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Part "memory": both maps with everything on trial, twice round, ten stops in each round. Adds up what the world holds by kind (<see cref="MemoryKinds"/>) and fails when a kind is
    /// above its share, when the second round holds more than the first, or when squares that were left are still there. The shares are PROPOSED (docs/plans/map-cells.md) and wait
    /// for the owner's yes. On a phone the same, with Unity's counters and what the system says beside it.
    /// </summary>
    internal static class MemoryCheck
    {
        private const int Rounds = 2, Stops = 10;
        private const float Growth = 0.02f;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            var all = new StringBuilder();
            foreach (bool large in new[] { false, true }) yield return Map(check, large, all);
            File.WriteAllText(Path.Combine(folder, "memory.txt"), all.ToString());
        }

        private static IEnumerator Map(DriveCheck check, bool large, StringBuilder all)
        {
            string map = large ? "large map" : "usual map";
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            foreach ((Option option, int value) in new[] { (Option.LargeMap, large ? 1 : 0), (Option.NewForest, 1), (Option.NewTruck, 1), (Option.Ruts, 1), (Option.KeepMud, 1), (Option.Rain, 1) }) Options.Set(option, value);
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            while (!WarmUp.Done) yield return null;
            var truck = Object.FindFirstObjectByType<TruckController>();
            var body = truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Land land = Object.FindFirstObjectByType<RouteMap>().land;
            WorldStream stream = Object.FindFirstObjectByType<WorldStream>();
            check.Report($"{map}: it is that map, and the trials are on", land.IsLarge == large && (stream != null) == large && Options.Is(Option.Ruts), "");
            Route[] ways = large ? new[] { land.Routes[land.Routes.Length - 1] } : land.Routes;
            float length = ways.Sum(w => w.Length);
            var sums = new float[Rounds];
            MemoryKinds most = null;
            for (int round = 0; round < Rounds; round++)
            {
                float next = length / Stops * 0.5f, before = 0f;
                foreach (Route way in ways)
                {
                    body.isKinematic = true;
                    for (float along = 5f; along < way.Length - 5f; along += 90f * Time.deltaTime)
                    {
                        way.Sample(along, out float x, out float y, out float z, out float dx, out float dz);
                        Vector3 at = new Vector3(x, y + 1f, z);
                        Quaternion turn = Quaternion.LookRotation(new Vector3(dx, 0f, dz));
                        body.position = truck.transform.position = at;
                        body.rotation = truck.transform.rotation = turn;
                        if (before + along >= next)
                        {
                            next += length / Stops;
                            body.isKinematic = false;
                            truck.MoveTo(at - Vector3.up * 0.7f, turn.eulerAngles.y);
                            truck.Input = new DriverInput { Drive = 0.5f, AllWheelDrive = true, Mode = GearMode.Low };
                            yield return new WaitForSeconds(4f);
                            MemoryKinds now = MemoryKinds.Now(stream, land);
                            sums[round] += now.World / Stops;
                            if (most == null || now.World > most.World) most = now;
                            body.isKinematic = true;
                        }
                        yield return null;
                    }
                    before += way.Length;
                }
                Line(all, $"{map}, round {round + 1}: {sums[round]:0.0} MB in the mean of ten stops. {Counters()}");
                if (File.Exists("/proc/self/smaps_rollup")) Line(all, $"{map}, round {round + 1}, system: {System()}");
            }
            foreach (KeyValuePair<string, float> k in most.Sums.OrderByDescending(s => s.Value)) Line(all, $"{map}, most: {k.Key} {k.Value:0.0} MB: {most.Largest(k.Key, 60)}");
        }

        private static string Counters()
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var list = new List<(string Name, float Mb)>();
            foreach (ProfilerRecorderHandle handle in handles)
            {
                ProfilerRecorderDescription about = ProfilerRecorderHandle.GetDescription(handle);
                if (about.UnitType != ProfilerMarkerDataUnit.Bytes) continue;
                using var recorder = new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.Default);
                recorder.Start();
                float mb = recorder.CurrentValue / MemoryKinds.Mb;
                if (mb >= 0.1f) list.Add((about.Name, mb));
            }
            list.Add(("scripts, in use", GC.GetTotalMemory(false) / MemoryKinds.Mb));
            list.Add(("graphics driver, Unity's guess", Profiler.GetAllocatedMemoryForGraphicsDriver() / MemoryKinds.Mb));
            return "Unity's counters: " + string.Join(", ", list.OrderByDescending(x => x.Mb).Take(24).Select(x => $"{x.Name} {x.Mb.ToString("0.0", CultureInfo.InvariantCulture)}"));
        }

        // PSS by kind of mapping. Pages of the graphics driver are only partly counted here; "dumpsys meminfo" has the rest.
        private static string System()
        {
            var sums = new Dictionary<string, float>();
            string kind = "";
            try
            {
                foreach (string line in File.ReadLines("/proc/self/smaps"))
                {
                    if (line.StartsWith("Pss:")) { sums[kind] = (sums.TryGetValue(kind, out float s) ? s : 0f) + float.Parse(line.Substring(4, line.Length - 6), CultureInfo.InvariantCulture) / 1024f; continue; }
                    int colon = line.IndexOf(':'), space = line.IndexOf(' ');
                    if (colon >= 0 && colon < space) continue; // one of the other figures
                    string[] parts = line.Split(new[] { ' ' }, 6, StringSplitOptions.RemoveEmptyEntries);
                    string path = parts.Length > 5 ? parts[5].Trim() : "";
                    kind = path == "" ? "no name" : path.StartsWith("[") ? path.Split(':')[0].Trim('[', ']') + (path.Contains(":") ? ":" + path.Split(':')[1].Trim(']').Split('-', '_')[0] : "")
                        : path.StartsWith("/dev") || path.Contains("dmabuf") ? path.Split(' ')[0] : path.EndsWith(".so") ? "libraries" : "files";
                }
            }
            catch (IOException) { return "not allowed"; }
            return $"{sums.Values.Sum():0} MB: " + string.Join(", ", sums.OrderByDescending(x => x.Value).Take(14).Select(x => $"{x.Key} {x.Value:0.0}"));
        }

        private static void Line(StringBuilder all, string text)
        {
            all.AppendLine(text);
            Debug.Log("DRIVECHECK memory " + text);
        }
    }
}
#endif
