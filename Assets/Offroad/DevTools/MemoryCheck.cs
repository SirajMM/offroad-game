#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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

        /// <summary>MB for each kind: PROPOSED. For the phone the flagship column of docs/plans/map-cells.md. For the computer, where textures are not packed as on a phone, what was
        /// measured there on 31 December 2026 and room for as much again: it notices what is new, and says nothing about a phone.</summary>
        private static readonly (string Kind, float Computer, float Phone)[] Shares =
        {
            (MemoryKinds.Squares, 40f, 25f), (MemoryKinds.Heights, 10f, 10f), (MemoryKinds.Ground, 90f, 90f), (MemoryKinds.Plants, 120f, 120f),
            (MemoryKinds.Places, 60f, 60f), (MemoryKinds.Ruts, 40f, 25f), (MemoryKinds.Far, 10f, 10f), (MemoryKinds.Unknown, 5f, 5f),
        };

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            var all = new StringBuilder();
            foreach (bool large in new[] { false, true }) yield return Map(check, large, all);
            Judging(check);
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
            int behind = 0, nowhere = 0;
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
                            for (float until = Time.time + 10f; stream != null && stream.Open > 0 && Time.time < until;) yield return null;
                            if (stream != null)
                            {
                                (int left, int lost) = Behind(stream);
                                behind = Mathf.Max(behind, left);
                                nowhere = Mathf.Max(nowhere, lost);
                            }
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
            string over = MemoryKinds.Judge(most, Limits);
            check.Report($"{map}: no kind is above its share (proposed)", over == "", over == "" ? string.Join(", ", most.Sums.Where(s => !s.Key.StartsWith("-")).Select(s => $"{s.Key} {s.Value:0.0} of {Limits[s.Key]:0}")) : over);
            check.Report($"{map}: the second round holds no more than the first", sums[1] <= sums[0] * (1f + Growth), $"{sums[0]:0.0} and {sums[1]:0.0} MB in the mean of ten stops, {(sums[1] / sums[0] - 1f) * 100f:+0.0;-0.0} %");
            if (stream == null) yield break;
            check.Report($"{map}: squares that were left are gone", behind == 0 && nowhere == 0, $"{behind} still there, {nowhere} shapes in memory that nothing shows");
            // And would it be noticed? The same way once more, with nothing given back.
            stream.keep = true;
            for (float along = 5f; along < 900f; along += 90f * Time.deltaTime)
            {
                ways[0].Sample(along, out float x, out float y, out float z, out float dx, out float dz);
                body.position = truck.transform.position = new Vector3(x, y + 1f, z);
                yield return null;
            }
            for (float until = Time.time + 10f; stream.Open > 0 && Time.time < until;) yield return null;
            (int kept, _) = Behind(stream);
            stream.keep = false;
            check.Report("squares that stay would be noticed", kept > 0, $"{kept} with nothing given back");
        }

        private static Dictionary<string, float> Limits => Shares.ToDictionary(s => s.Kind, s => Application.isMobilePlatform ? s.Phone : s.Computer);

        /// <summary>Squares nobody wants any more, and shapes of the ground in memory that nothing in the scene shows.</summary>
        private static (int Left, int Lost) Behind(WorldStream stream)
        {
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            int left = 0;
            foreach (object cell in ((IDictionary)typeof(WorldStream).GetField("_cells", hidden).GetValue(stream)).Values) if (!(bool)cell.GetType().GetField("Wanted", hidden).GetValue(cell)) left++;
            var used = new HashSet<Mesh>(Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(f => f.sharedMesh));
            return (left, Resources.FindObjectsOfTypeAll<Mesh>().Count(m => m.name == "Land" && !used.Contains(m)));
        }

        /// <summary>Does the judge see what it is there for? A share that is too small, and something with a name nobody has heard of.</summary>
        private static void Judging(DriveCheck check)
        {
            MemoryKinds now = MemoryKinds.Now(null, Object.FindFirstObjectByType<RouteMap>().land);
            Dictionary<string, float> small = Limits;
            small[MemoryKinds.Plants] = now.Sums[MemoryKinds.Plants] - 1f;
            string said = MemoryKinds.Judge(now, small);
            check.Report("a kind above its share is named with its three largest things", said.StartsWith(MemoryKinds.Plants) && said.Split(';').Length == 3 && !said.Contains("|"), said);
            var stranger = new Texture2D(2048, 1024, TextureFormat.RGBA32, false) { name = "Something new" };
            said = MemoryKinds.Judge(MemoryKinds.Now(null, Object.FindFirstObjectByType<RouteMap>().land), Limits);
            check.Report("something new that nobody shared out is noticed", said.StartsWith(MemoryKinds.Unknown) && said.Contains("Something new"), said);
            Object.Destroy(stranger);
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
