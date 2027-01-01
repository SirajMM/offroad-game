#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Which part of the truck gets up which road: everything that exists, one after the other, over the same ground with the same driver. It measures and does not judge: a road that nobody gets up is a
    /// finding, not a fault. What it checks is only that it measures the same when it measures again. One row for each drive in part-roads-....csv. docs/plans/parts-and-roads.md.
    /// </summary>
    internal static class PartRoadCheck
    {
        /// <summary>One truck to try: parts, load and what the driver uses.</summary>
        private class PartRig
        {
            public string Name;
            public string[] Parts = Array.Empty<string>();
            public float Load = 2905f; // the logs of the first jobs
            public bool Rear, NoLock, HardTyres, Soils; // on trial: soils that were measured, which know how large a tyre is
            public float Air; // bar; 0: what the driver would set for that ground
            public int Differentials, Tyres; // as the settings count them: plates, sensing; giving way, on solid axles, the rear ones as a pair
        }

        private const string Axles = "axles-7-49", Large = "tyres-395-85-r20", Strong = "winch-133";

        private static readonly PartRig[] Tries =
        {
            new PartRig { Name = "today" },
            new PartRig { Name = "empty", Load = 0f },
            new PartRig { Name = "4.6 t", Load = 4600f },
            new PartRig { Name = "2.4 bar", HardTyres = true },
            new PartRig { Name = "rear drive", Rear = true },
            new PartRig { Name = "no lock", NoLock = true },
            new PartRig { Name = "plates without lock", NoLock = true, Differentials = 1 },
            new PartRig { Name = "sensing without lock", NoLock = true, Differentials = 2 },
            new PartRig { Name = "large tyres", Parts = new[] { Large } },
            new PartRig { Name = "axles 7.49", Parts = new[] { Axles } },
            new PartRig { Name = "both parts", Parts = new[] { Axles, Large } },
            new PartRig { Name = "both parts 4.6 t", Parts = new[] { Axles, Large }, Load = 4600f },
            new PartRig { Name = "giving tyres", Tyres = 1 },
            new PartRig { Name = "solid axles", Tyres = 2 },
            new PartRig { Name = "soils", Soils = true },
            new PartRig { Name = "soils 4.6 t", Soils = true, Load = 4600f },
            new PartRig { Name = "soils 2.4 bar", Soils = true, HardTyres = true },
            new PartRig { Name = "soils large tyres", Soils = true, Parts = new[] { Large } },
        };

        // "pair": what the rear axles gain by sharing their load, with the loads that matter for tipping.
        private static readonly PartRig[] Pairs = OnTyres(new[] { 0, 2, 3 }, 2905f, 0f, 4600f);
        // "peaks": where on the routes a single wheel is pressed hardest, and which step brought it.
        private static readonly PartRig[] Peaks = OnTyres(new[] { 0, 1, 2, 3 }, 2905f, 0f);

        private static PartRig[] OnTyres(int[] all, params float[] loads) => loads.SelectMany(load => all.Select(tyres => new PartRig
        {
            Name = $"{new[] { "today", "giving tyres", "solid axles", "rear pair" }[tyres]} {(load / 1000f).ToString("0.0", CultureInfo.InvariantCulture)} t", Load = load, Tyres = tyres,
        })).ToArray();

        // "soils": what letting air out is worth in measured soils, for today's tyre and the large one.
        private static readonly PartRig[] Airs = new[] { 3.2f, 2.4f, 1f }.SelectMany(bar => new[]
        {
            new PartRig { Name = $"soils {bar.ToString("0.0", CultureInfo.InvariantCulture)} bar", Soils = true, Air = bar },
            new PartRig { Name = $"soils {bar.ToString("0.0", CultureInfo.InvariantCulture)} bar large tyres", Soils = true, Air = bar, Parts = new[] { Large } },
        }).ToArray();

        /// <summary>A way to drive: a line, how fast at most, and what a driver would set springs and air to there.</summary>
        private class RoadLine
        {
            public string Name;
            public float Length, Pace;
            public bool Soft; // somewhere wheels sink in
            public SuspensionPreset Setup;
            public Func<float, Vector3> At;
            public Func<float, string> Where = _ => "";
        }

        private const string OnItsSide = "lies on its side";

        private struct RoadRide
        {
            public bool Through;
            public float Along, Time, Fuel, Slip, Sink, Mean, Tilt, Slowest, SlowestAt;
            // Of the four rear wheels: time in the air, how far the loads of both axles are apart on average, the largest load, and how the axles twist against each other.
            public float Air, Apart, Most, Twist, MostTwist;
            public string Peak; // where and how the most was
            public int Over; // steps in which a rear wheel carried more than any printed footprint, 106 kN
            public string End;
        }

        /// <summary>The steps round the one in which a rear wheel carried most: what the wheel, the ground under it and its sinking did, one row a step.</summary>
        private class StepTrace
        {
            private const int Before = 12, After = 12;
            private readonly string[][] _last = new string[4][];
            private readonly List<string> _kept = new List<string>();
            private int _step, _follow = -1, _left;

            public StepTrace() { for (int i = 0; i < 4; i++) _last[i] = new string[Before]; }

            /// <param name="most">This wheel carried more in this step than any did before.</param>
            public void Take(TruckController truck, int first, int wheel, bool most, float along)
            {
                int i = first + wheel;
                WheelState w = truck.WheelState(i);
                Vector3 hub = truck.Hub(i);
                (float volume, float closing) = truck.Felt(i);
                string row = string.Format(CultureInfo.InvariantCulture, "{0},{1:0.00},{2},{3:0.000},{4:0.000},{5:0.0},{6:0.0},{7},{8:0.0},{9:0.0},{10:0.00},{11:0.00}", _step, along, i, hub.y, _land.Height(hub.x, hub.z),
                    w.Ground.SinkDepth * 100f, w.Sink * 100f, w.InMud ? 1 : 0, w.Load / 1000f, volume * 1000f, closing, w.Compression);
                if (most)
                {
                    _kept.Clear();
                    for (int n = 0; n < Before; n++) if (_last[wheel][(_step + n) % Before] is string old) _kept.Add(old);
                    _follow = wheel;
                    _left = After + 1;
                }
                if (wheel == _follow && _left > 0) { _kept.Add(row); _left--; }
                _last[wheel][_step % Before] = row;
                if (wheel == 3) _step++;
            }

            public void Write(string way, string truck, StringBuilder to) { foreach (string row in _kept) to.Append(way).Append(',').Append(truck).Append(',').AppendLine(row); }
        }

        private static StringBuilder _steps; // of "peaks"

        private static DriveCheck _check;
        private static TestTrack _track;
        private static Land _land;
        private static TruckController _scene;
        private static readonly Dictionary<string, TruckController> Trucks = new Dictionary<string, TruckController>();
        private static StringBuilder _rows;
        // Where the driver changed gear. It does so at a speed, and in a soft place a hair decides whether that is one metre earlier, before the deep mud, and then it takes 18 s longer. Whether the TRUCK is as before is asked with the same gears.
        private static readonly List<(float At, int Steps, GearMode Gear)> Gears = new List<(float, int, GearMode)>(); // so many steps after it came there
        private static readonly List<GameObject> Ruts = new List<GameObject>();

        public static IEnumerator Run(DriveCheck check, string folder, string which)
        {
            _check = check;
            _track = Object.FindFirstObjectByType<TestTrack>();
            _land = Object.FindFirstObjectByType<RouteGuide>().land;
            _scene = Object.FindFirstObjectByType<TruckController>();
            _rows = new StringBuilder("way,truck,through,along m,of m,time s,fuel l,slip %,sink cm,mean sink cm,tilt deg,slowest m/s,slowest at m,rear wheels in the air %,rear axles apart kN,most on a rear wheel kN,mean twist deg,most twist deg,end\n");
            _steps = which == "peaks" ? new StringBuilder("way,truck,step,along m,wheel,hub m,land m,ground sinks cm,sunk cm,in mud,load kN,pressed in l,closing m/s,spring in\n") : null;
            Trucks.Clear();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            _scene.GetComponent<Winch>().enabled = false;
            _scene.MoveTo(new Vector3(-60f, 0.3f, -40f), 0f);
            Time.timeScale = 8f;
            for (int i = 0; i < 300; i++) { _scene.Input = new DriverInput { Handbrake = true }; yield return Next; }
            _scene.FallAsleep(); // the trucks to compare are all built the same way, by themselves
            float most = Time.maximumDeltaTime;
            Time.maximumDeltaTime = 0.5f;
            Time.timeScale = 50f;

            var ways = new List<RoadLine>();
            PartRig[] tries = which == "soils" ? Airs : which == "pair" ? Pairs : which == "peaks" ? Peaks : Tries;
            if (which == "field") ways.AddRange(Field());
            else if (which == "pair" || which == "peaks") { if (which == "pair") ways.AddRange(Field().Where(w => w.Name == "Logs" || w.Name == "Rocks" || w.Name.StartsWith("Cross"))); foreach (int road in new[] { 0, 1 }) foreach (bool back in new[] { false, true }) ways.Add(Road(_land.Routes[road], back)); }
            else if (which == "soils") { ways.AddRange(Field().Take(2)); ways.Add(Road(_land.Routes[0], false)); ways.Add(Road(_land.Routes[3], false)); }
            else
            {
                int road = Array.IndexOf(new[] { "forest", "canyon", "ridge", "sand" }, which);
                if (road < 0) { check.Report("there is such a road", false, which); yield break; }
                ways.Add(Road(_land.Routes[road], false));
                ways.Add(Road(_land.Routes[road], true));
            }
            foreach (RoadLine way in ways)
            {
                RoadRide first = default, again = default;
                foreach (PartRig with in tries.Where(t => way.Soft || !t.Soils).Append(null))
                {
                    RoadRide drive = default;
                    yield return Over(way, with ?? tries[0], d => drive = d, with == null ? GearsOf.Repeat : with == tries[0] ? GearsOf.Keep : GearsOf.Own);
                    if (with == tries[0]) first = drive;
                    if (with == null) { again = drive; break; }
                    Write(way, with.Name, drive);
                }
                // On its side it is given throttle until it counts as stuck: what the engine burns with its wheels in the air says nothing and is never the same.
                bool fell = first.End.StartsWith(OnItsSide) && again.End.StartsWith(OnItsSide);
                check.Report($"{way.Name}: the first truck drives as before after all others, within 2 %", first.Through == again.Through && Near(first.Along, again.Along) && Near(first.Time, again.Time) && (fell || Near(first.Fuel, again.Fuel)) && first.Time > 1f,
                    $"{first.Along:0.00} m in {first.Time:0.00} s with {first.Fuel:0.000} l, again {again.Along:0.00} m in {again.Time:0.00} s with {again.Fuel:0.000} l");
            }
            if (which == "field") yield return ByWinch();
            File.WriteAllText(Path.Combine(folder, $"part-roads-{which}.csv"), _rows.ToString());
            if (_steps != null) File.WriteAllText(Path.Combine(folder, "part-roads-peaks-steps.csv"), _steps.ToString());
            foreach (TruckController truck in Trucks.Values) Object.Destroy(truck.gameObject);
            foreach (GameObject block in Ruts) Object.Destroy(block);
            Ruts.Clear();
            _scene.WakeUp();
            Time.maximumDeltaTime = most;
            Time.timeScale = 1f;
        }

        /// <summary>Not to the bit: other trucks were built and hidden in between, and the mud was laid anew. What differs less than this between two parts says nothing.</summary>
        private static bool Near(float a, float b) => Mathf.Abs(a - b) <= 0.02f * Mathf.Max(a, b);

        private static void Write(RoadLine way, string truck, RoadRide d)
        {
            _rows.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:0.0},{4:0.0},{5:0.0},{6:0.000},{7:0.0},{8:0.0},{9:0.0},{10:0},{11:0.00},{12:0},{13:0.0},{14:0.0},{15:0.0},{16:0.00},{17:0.0},{18}", way.Name, truck, d.Through ? 1 : 0, d.Along, way.Length, d.Time, d.Fuel, d.Slip * 100f, d.Sink * 100f, d.Mean * 100f, d.Tilt, d.Slowest, d.SlowestAt, d.Air * 100f, d.Apart / 1000f, d.Most / 1000f, d.Twist, d.MostTwist, d.End));
            Debug.Log($"DRIVECHECK ROAD {way.Name} | {truck} | {(d.Through ? "through" : $"STOPS at {d.Along:0} of {way.Length:0} m")} | {d.Time:0} s, {d.Fuel:0.00} l, slip {d.Slip * 100f:0} %, sunk {d.Sink * 100f:0} cm, on average {d.Mean * 100f:0.0}, tilt {d.Tilt:0}, slowest {d.Slowest:0.0} m/s at {d.SlowestAt:0} m{(d.Through ? "" : ": " + d.End)}; a rear wheel up to {d.Most / 1000f:0} kN ({d.Peak}), {d.Over} steps above 106");
        }

        private static RoadLine Road(Route route, bool back)
        {
            Vector3 At(float a)
            {
                route.Sample(back ? route.Length - a : a, out float x, out _, out float z, out _, out _);
                return new Vector3(x, _land.Height(x, z), z);
            }
            string Where(float a)
            {
                float on = back ? route.Length - a : a;
                foreach (MudHole hole in route.Mud) if (Mathf.Abs(on - hole.At) < hole.Length * 0.5f + 4f) return hole.Deep ? "deep mud" : "mud";
                return route.Ground.ToString();
            }
            bool soft = route.Ground == Ground.Sand || route.Ground == Ground.WetEarth;
            return new RoadLine
            {
                Name = route.Name + (back ? " back" : ""), Length = route.Length, Soft = soft || route.Mud.Length > 0, At = At, Where = Where, Pace = route.Ground == Ground.Rock ? 2.6f : route.Width < 3.5f ? 4f : 4.5f,
                Setup = SuspensionPreset.All[route.Ground == Ground.Rock ? 2 : soft ? 3 : 0],
            };
        }

        private static IEnumerable<RoadLine> Field()
        {
            RoadLine Line(string name, float x, float from, float to, int setup, float pace) => new RoadLine { Name = name, Length = to - from, Pace = pace, Setup = SuspensionPreset.All[setup], At = a => new Vector3(x, 0f, from + a) };
            foreach (RoadLine mud in new[] { Line("Mud", 0f, -6f, 52f, 3, 4.5f), Line("Deep mud", 0f, 41f, 101f, 3, 4.5f) }) { mud.Soft = true; yield return mud; }
            for (int i = 0; i < 3; i++)
            {
                float steep = 15f + i * 10f;
                yield return Line($"Hill of {steep:0} degrees", 20f + i * 14f, 8f, 20f + Mathf.Cos(steep * Mathf.Deg2Rad) * 24f + 12f, 0, 4.5f);
            }
            yield return Line("Logs", -20f, -8f, 44f, 2, 2.6f);
            yield return Line("Rocks", -20f, 30f, 84f, 2, 2.6f);
            yield return Line("Cross humps", -20f, 72f, 114f, 2, 2.6f);
            // The cross ruts of the test "differentials": blocks left and right in turn, half a metre high, so that wheels leave the ground.
            Surface rock = _track.grounds.Copy().Get("rock");
            for (int i = 0; i < 8; i++)
            {
                GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = "Cross rut";
                block.transform.position = new Vector3(-50f + (i % 2 == 0 ? -1.05f : 1.05f), 0.02f, 60f + i * 2.65f);
                block.transform.localScale = new Vector3(1.2f, 1f, 1.2f);
                block.AddComponent<SurfaceZone>().surface = rock;
                Ruts.Add(block);
            }
            yield return Line("Cross ruts", -50f, 46f, 94f, 2, 2.6f);
        }

        /// <summary>The truck with these parts, built once, alone on the land and at the start of the way.</summary>
        private static IEnumerator Take(PartRig with, RoadLine way, float from, Action<TruckController> built)
        {
            string key = string.Join("+", with.Parts);
            foreach (KeyValuePair<string, TruckController> other in Trucks) if (other.Key != key) other.Value.gameObject.SetActive(false);
            if (!Trucks.TryGetValue(key, out TruckController truck))
            {
                var shop = new Workshop(_track.parts.Copy(), _track.vehicle.Copy(), true);
                foreach (string part in with.Parts) if (shop.Fit(part) != null) _check.Report("the part fits", false, part);
                truck = VehicleBuilder.Build(shop.Build(), _track.look, _land.Grounds.Gravel, new Vector3(-60f, 1.8f, -20f));
                Trucks[key] = truck;
                yield return null;
                yield return null; // it has set itself up
                truck.GetComponent<TruckSetup>().SetLogs(0);
                truck.GetComponent<Winch>().enabled = false;
                truck.GetComponent<WheelEffects>().enabled = false;
            }
            truck.gameObject.SetActive(true);
            Vector3 start = way.At(from), next = way.At(from + 2f);
            truck.MoveTo(start, Mathf.Atan2(next.x - start.x, next.z - start.z) * Mathf.Rad2Deg);
            truck.PairedAxles = with.Tyres == 3;
            truck.SolidAxles = with.Tyres >= 2;
            truck.GivingTyres = with.Tyres > 0;
            truck.SoilGrounds = with.Soils ? _land.Grounds : null;
            truck.Differentials = DrivelineSpec.OnTrial(with.Differentials, truck.axles.Length);
            truck.GetComponent<TruckSetup>().Use(way.Setup);
            if (with.HardTyres) truck.tyre.Pressure = SuspensionPreset.All[0].Pressure;
            if (with.Air > 0f) truck.tyre.Pressure = with.Air;
            truck.SetLoad(with.Load);
            built(truck);
        }

        /// <summary>Mud keeps ruts, so the next one would drive in those of the last. Every patch is laid anew in its place.</summary>
        private static IEnumerator Smooth()
        {
            TruckController last = Trucks.Values.FirstOrDefault(t => t.gameObject.activeSelf);
            if (last != null)
            {
                last.MoveTo(new Vector3(-60f, 0.3f, -20f), 0f); // it may stand in mud, and would press the first rut
                last.SteerInput = 0f;
                for (int i = 0; i < 100; i++) { last.Input = new DriverInput { Handbrake = true }; yield return Next; }
            }
            foreach (MudField old in Object.FindObjectsByType<MudField>(FindObjectsSortMode.None))
            {
                Vector3 size = old.GetComponent<BoxCollider>().size;
                MudField mud = MudField.Create(old.name, old.transform.position, size.x, size.z, _track.look.mud, old.GetComponent<SurfaceZone>().surface, old.transform.eulerAngles.y);
                mud.transform.rotation = old.transform.rotation;
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
            yield return null;
            Physics.SyncTransforms();
        }

        private enum GearsOf { Own, Keep, Repeat }

        private static IEnumerator Over(RoadLine way, PartRig with, Action<RoadRide> found, GearsOf gears = GearsOf.Own)
        {
            yield return Smooth();
            TruckController truck = null;
            yield return Take(with, way, 6f, t => truck = t);
            Transform t = truck.transform;
            truck.SteerInput = 0f;
            for (int i = 0; i < 400; i++) { truck.Input = new DriverInput { Handbrake = true }; yield return Next; }

            Vector3 off = t.position - way.At(6f);
            off.y = 0f;
            if (off.magnitude > 1.5f) _check.Report($"{way.Name}: {with.Name} stands at the start", false, $"{off.magnitude:0.0} m away");

            // The driver of the routes in DriveCheck, for everybody: aims ahead, slower in bends, all-wheel drive, and low range with the lock as soon as the truck falls behind.
            float along = 6f, stuck = 0f, travel = 0f, tread = 0f, ground = 0f, lately = 0f, latelyAt = 6f;
            var gear = GearMode.Auto;
            if (gears == GearsOf.Keep) Gears.Clear();
            int next = 0, steps = 0;
            var drive = new RoadRide { Slowest = 99f };
            StepTrace trace = _steps != null ? new StepTrace() : null;
            float spins = 0f, load = 0f, sunk = 0f;
            int soft = 0;
            while (along < way.Length - 8f && drive.Time < 420f && stuck < 25f)
            {
                Vector3 p = t.position;
                float nearest = float.MaxValue, best = along;
                for (float a = along - 3f; a < along + 6f; a += 0.5f)
                {
                    Vector3 q = way.At(a);
                    float d = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z);
                    if (d < nearest) { nearest = d; best = a; }
                }
                stuck = best > along + 0.01f ? 0f : stuck + Dt;
                steps = best > along ? 0 : steps + 1;
                along = Mathf.Max(along, best);
                Vector3 to = way.At(along + 5.5f + truck.Speed * 0.7f), rear = t.TransformPoint(0f, 0f, -1.95f), aim = t.InverseTransformDirection(new Vector3(to.x - rear.x, 0f, to.z - rear.z));
                float angle = Mathf.Atan2(aim.x, aim.z), wanted = Mathf.Atan(2f * 4.65f * Mathf.Sin(angle) / new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
                float speed = Mathf.Lerp(way.Pace, 2f, Mathf.Abs(wanted) / 25f), gap = speed - truck.Speed;
                GearMode was = gear;
                if (gears == GearsOf.Repeat) { if (next < Gears.Count && (along > Gears[next].At || along == Gears[next].At && steps >= Gears[next].Steps)) gear = Gears[next++].Gear; }
                else gear = gear == GearMode.Auto && gap > speed * 0.7f && drive.Time > 4f ? GearMode.Low : gear == GearMode.Low && truck.Speed > 1.2f && travel > 6f ? GearMode.Auto : gear;
                if (gears == GearsOf.Keep && gear != was) Gears.Add((along, steps, gear));
                travel = gear == GearMode.Low ? travel + Dt : 0f;
                truck.SteerInput = Mathf.Clamp(wanted / 29f, -1f, 1f);
                truck.Input = new DriverInput { Drive = Mathf.Clamp(gap * 0.9f, truck.Speed > 1.5f ? -0.6f : 0f, 1f), AllWheelDrive = !with.Rear, DiffLock = gear == GearMode.Low && !with.NoLock, Mode = gear };
                yield return Next;

                drive.Time += Dt;
                drive.Fuel += truck.State.FuelRate * Dt / 3600f;
                drive.Tilt = Mathf.Max(drive.Tilt, Vector3.Angle(t.up, Vector3.up));
                float turns = 0f, goes = 0f;
                for (int i = 0; i < truck.WheelCount; i++)
                {
                    WheelState w = truck.WheelState(i);
                    drive.Sink = Mathf.Max(drive.Sink, w.Sink);
                    if (w.Grounded && w.Ground.SinkDepth > 0f) { sunk += w.Sink; soft++; }
                    if (i < 2) continue; // the front ones only roll along with rear drive
                    turns += Mathf.Abs(w.TreadSpeed) * 0.25f;
                    goes += Mathf.Abs(w.GroundSpeed) * 0.25f;
                }
                int first = truck.WheelCount - 4;
                float RearLoad(int axle) => truck.WheelState(first + axle * 2).Load + truck.WheelState(first + axle * 2 + 1).Load;
                float RearLean(int axle) => Mathf.Atan((truck.WheelState(first + axle * 2 + 1).Compression - truck.WheelState(first + axle * 2).Compression) * truck.suspension.Travel / truck.axles[1].trackWidth) * Mathf.Rad2Deg;
                for (int i = first; i < truck.WheelCount; i++)
                {
                    if (!truck.WheelState(i).Grounded) drive.Air += 0.25f * Dt;
                    WheelState w = truck.WheelState(i);
                    if (w.Load > 106000f) drive.Over++;
                    trace?.Take(truck, first, i - first, w.Load > drive.Most, along);
                    if (w.Load <= drive.Most) continue;
                    drive.Most = w.Load;
                    if (w.Load > 60000f) drive.Peak = $"wheel {i} at {along:0} m, {truck.Speed:0.0} m/s, {w.Ground.SinkDepth * 100f:0} cm ground, sunk {w.Sink * 100f:0}, spring in by {w.Compression * 100f:0} %{(w.InMud ? ", in mud" : "")}";
                }
                float twist = Mathf.Abs(RearLean(0) - RearLean(1));
                drive.Apart += Mathf.Abs(RearLoad(0) - RearLoad(1)) * Dt;
                drive.Twist += twist * Dt;
                drive.MostTwist = Mathf.Max(drive.MostTwist, twist);
                tread += turns * Dt;
                ground += goes * Dt;
                spins = Mathf.Lerp(spins, turns, 0.005f); // over the last 2 s
                load = Mathf.Lerp(load, truck.State.EngineLoad, 0.005f);
                // The slowest 5 m, once it is under way: where it comes closest to stopping.
                if (along >= latelyAt + 5f)
                {
                    if (latelyAt > 15f && 5f / (drive.Time - lately) < drive.Slowest) (drive.Slowest, drive.SlowestAt) = (5f / (drive.Time - lately), latelyAt);
                    (lately, latelyAt) = (drive.Time, along);
                }
            }
            trace?.Write(way.Name, with.Name, _steps);
            drive.Through = along >= way.Length - 8f;
            drive.Along = along;
            drive.Air /= drive.Time; // shares and averages over the whole drive
            drive.Apart /= drive.Time;
            drive.Twist /= drive.Time;
            drive.Mean = soft > 0 ? sunk / soft : 0f;
            drive.Slip = tread > 0.1f ? Mathf.Max(0f, 1f - ground / tread) : 0f;
            if (!drive.Through)
            {
                Vector3 here = way.At(along), on = way.At(along + 2f);
                float deep = 0f;
                int air = 0;
                for (int i = 0; i < truck.WheelCount; i++) { deep += truck.WheelState(i).Sink / truck.WheelCount; if (!truck.WheelState(i).Grounded) air++; }
                (drive.Slowest, drive.SlowestAt) = (0f, along);
                string why = t.up.y < 0.5f ? OnItsSide : spins > 0.4f ? $"wheels spin with {spins:0.0} m/s" : $"wheels stand with the engine giving {load * 100f:0} %";
                drive.End = $"{why}; {way.Where(along)} {(on.y - here.y) * 50f:0} % up; sunk {deep * 100f:0} cm on average; {air} wheels in the air; nose {Mathf.Asin(t.forward.y) * Mathf.Rad2Deg:0} degrees up".Trim();
            }
            else drive.End = "";
            found(drive);
        }

        /// <summary>The steepest hill has a post at the top. Both winches, with the heaviest load.</summary>
        private static IEnumerator ByWinch()
        {
            WinchAnchor top = WinchAnchor.All.First(a => a.name == "Winch post");
            var way = new RoadLine { Name = "Hill of 35 degrees by winch", Length = 40f, Setup = SuspensionPreset.All[0], At = a => new Vector3(48f, 0f, 8f + a) };
            foreach (string[] parts in new[] { Array.Empty<string>(), new[] { Strong } })
                foreach (float load in new[] { 2905f, 4600f })
                {
                    TruckController truck = null;
                    yield return Smooth();
                    yield return Take(new PartRig { Parts = parts, Load = load }, way, 5f, t => truck = t);
                    var winch = truck.GetComponent<Winch>();
                    winch.enabled = true;
                    truck.SteerInput = 0f;
                    for (int i = 0; i < 400; i++) { truck.Input = new DriverInput { Handbrake = true }; yield return Next; }
                    bool hooked = winch.Hook(top);
                    var drive = new RoadRide();
                    float most = 0f, idle = 0f, last = winch.Length;
                    while (hooked && winch.Hooked && winch.Length > 5f && drive.Time < 240f && idle < 10f)
                    {
                        winch.Reel = 1f;
                        truck.Input = winch.Assist(default);
                        yield return Next;
                        drive.Time += Dt;
                        drive.Fuel += truck.State.FuelRate * Dt / 3600f;
                        drive.Tilt = Mathf.Max(drive.Tilt, Vector3.Angle(truck.transform.up, Vector3.up));
                        most = Mathf.Max(most, winch.Tension);
                        idle = winch.Length < last - 0.0005f ? 0f : idle + Dt;
                        last = Mathf.Min(last, winch.Length);
                    }
                    drive.Through = hooked && winch.Hooked && winch.Length <= 5f;
                    drive.Along = 40f - winch.Length;
                    drive.End = $"hooked {hooked}, {winch.Length:0.0} m of cable left, up to {most / 1000f:0} kN";
                    winch.Unhook();
                    winch.enabled = false;
                    Write(way, $"{(parts.Length > 0 ? "winch 133" : "today")} {load / 1000f:0.0} t, {most / 1000f:0} kN", drive);
                }
        }

        private const float Dt = 0.01f;
        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();
    }
}
#endif
