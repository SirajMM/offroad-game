#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Where the trailer has room: the circle truck and trailer need, the room each place has, every road both ways with the heaviest load
    /// a job brings there, and all eight jobs the way the map shows, forwards only. By pedals and wheel. docs/plans/trailer-delivery.md.
    /// </summary>
    internal static partial class TowCheck
    {
        private const float Hook = 8.35f; // m from the middle of the truck to that of the trailer
        private static DriveCheck _check;
        private static TruckController _truck;
        private static TrailerUse _use;
        private static DeliveryRun _run;
        private static Land _land;
        private static KnockWatch _bumps;
        private static TrailerController Trailer => _use.Trailer;

        /// <summary>What the bodies of truck and trailer ran against.</summary>
        private class KnockWatch : MonoBehaviour
        {
            public float Hardest;
            public string Into = "nothing";
            private void OnCollisionEnter(Collision hit)
            {
                float push = hit.impulse.magnitude / 1000f;
                if (push <= Hardest) return;
                Hardest = push;
                Into = hit.collider.name;
            }
        }

        /// <summary>What a stretch of driving was like.</summary>
        private class Trip
        {
            public float Fold, Lean, Nose, Beside, Truck, Slow, Clock;
            public bool Arrived;
            /// <summary>Of a picture where the wheels of the trailer are furthest beside the road, and how far they were in the last one, m.</summary>
            public string Name;
            public float Seen = 0.2f;
            /// <summary>What the cargo felt at worst, where 1 is all it stands, and where that was.</summary>
            public float Strain, Whole = 1f;
            public string Worst = "";
            public string Text => $"{Clock:0} s, folded up to {Fold:0} degrees, trailer leaning up to {Lean:0} and climbing up to {Nose:0}, its wheels up to {Beside:0.0} m beside the road, those of the truck {Truck:0.0} m, {Slow:0} s slower than walking{(Strain > 0f ? $", cargo strained up to {Strain:0.00} {Worst}" : "")}";
        }

        /// <param name="what">Nothing for all of it; else "room", "roads", "jobs", "sand", "tremble", "tremblewhy", "trembletruck", "wheels", "road1" to "road4" or "job1" to "job8", several with a plus.</param>
        public static IEnumerator Run(DriveCheck check, string what)
        {
            _check = check;
            _truck = Object.FindFirstObjectByType<TruckController>();
            _use = Object.FindFirstObjectByType<TrailerUse>();
            _run = Object.FindFirstObjectByType<DeliveryRun>();
            _land = _run.land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            string keys = Options.Keys;
            Options.Keys = "TowTest.";
            Options.Set(Option.Trailer, 2);
            yield return null;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            _bumps = Trailer.gameObject.AddComponent<KnockWatch>();
            string[] parts = what == "" ? new[] { "room", "roads", "jobs" } : what.Split('+');
            Time.timeScale = 5f;
            if (parts.Contains("room")) yield return Room();
            Time.timeScale = 8f;
            for (int i = 0; i < _land.Routes.Length; i++)
                if (parts.Contains("roads") || parts.Contains("road" + (i + 1)))
                    foreach (int way in new[] { 1, -1 }) yield return Road(i, way);
            if (parts.Contains("sand")) yield return Sand();
            if (parts.Contains("tremble") || parts.Contains("tremblewhy")) yield return Tremble(parts.Contains("tremblewhy"));
            if (parts.Contains("trembletruck")) yield return TrembleOfTruck();
            if (parts.Contains("wheels")) yield return WheelsInTracks();
            for (int i = 0; i < _run.jobs.All.Length; i++)
                if (parts.Contains("jobs") || parts.Contains("job" + (i + 1))) yield return Whole(i);
            Time.timeScale = 1f;
            Options.Forget();
            Options.Keys = keys;
        }

        // Driving

        private static IEnumerator Hold(float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float s = 0f; s < seconds; s += Time.fixedDeltaTime) { _truck.Input = new DriverInput { Handbrake = true }; _truck.SteerInput = 0f; yield return step; }
        }

        /// <summary>Truck and trailer in one line, hooked up and standing.</summary>
        private static IEnumerator Stand(float x, float z, float yaw)
        {
            Trailer.Uncouple();
            Trailer.PutDown(new Vector3(-50f, 0f, 150f), 0f); // out of the way
            _truck.MoveTo(new Vector3(x, _land.Height(x, z), z), yaw);
            _run.Moved();
            yield return Hold(3f);
            Trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Hold(2f);
            Trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Hold(3f);
            if (!Trailer.Locked) _check.Report("the trailer hangs on the hook at the start", false, $"{Trailer.Gap:0.00} m, at {x:0} {z:0}");
            _bumps.Hardest = 0f;
            _bumps.Into = "nothing";
        }

        /// <summary>Drives on the way truck and trailer look, as the map shows it.</summary>
        private static JobPilot Pilot(Stop to, int ahead = 0)
        {
            Vector3 p = _truck.transform.position;
            Place on = _land.At(p.x, p.z);
            int road = on.Road > 0f ? on.Route : -1;
            if (road >= 0 && ahead == 0 && Trailer.Locked)
            {
                _land.Routes[road].Sample(on.Along, out _, out _, out _, out float dx, out float dz);
                ahead = Vector3.Dot(_truck.transform.forward, new Vector3(dx, 0f, dz)) > 0f ? 1 : -1;
            }
            return new JobPilot(_truck, _run, p.x, p.z, road, on.Along, to, road < 0 ? 0 : ahead) { Tows = Trailer.Locked };
        }

        private static IEnumerator Drive(JobPilot pilot, Func<bool> there, Trip trip)
        {
            var step = new WaitForFixedUpdate();
            Transform t = _truck.transform, r = Trailer.transform;
            CargoState had = null;
            Vector3 was = Vector3.zero;
            List<float> shakes = new List<float>(), rolls = new List<float>();
            while (pilot.Clock < 500f && pilot.Stuck < 25f && (!pilot.Tows || Trailer.Locked && r.up.y > 0.5f) && !(trip.Arrived = there()))
            {
                pilot.Steer();
                yield return step;
                if (_truck.Speed < 0.8f) trip.Slow += Time.fixedDeltaTime;
                CargoState cargo = _run.Delivery.State;
                // What is pushed sideways where the cargo lies, step by step, for when it is lost.
                Vector3 now = Trailer.Body.GetPointVelocity(r.TransformPoint(0f, 1.3f, 0f));
                shakes.Add(Vector3.Dot((now - was) / Time.fixedDeltaTime - Physics.gravity, r.right) / 9.81f);
                rolls.Add(r.InverseTransformDirection(Trailer.Body.angularVelocity).z);
                if (shakes.Count > 40) { shakes.RemoveAt(0); rolls.RemoveAt(0); }
                if (cargo == null && had != null) Debug.Log($"DRIVECHECK the cargo is gone, {trip.Worst}; sideways in the last steps, g: {string.Join(" ", shakes.Select(g => g.ToString("0.0")))}; rolling, rad/s: {string.Join(" ", rolls.Select(g => g.ToString("0.00")))}");
                (had, was) = (cargo, now);
                if (cargo != null && (cargo.Strain > trip.Strain || cargo.Condition < trip.Whole - 0.1f))
                {
                    Vector3 p = r.position;
                    Place at = _land.At(p.x, p.z);
                    (trip.Strain, trip.Worst) = (Mathf.Max(trip.Strain, cargo.Strain), $"{(at.Route < 0 || OnField(p) ? "on the field" : $"at {at.Along:0} m of {_land.Routes[at.Route].Name}")}, {_truck.Speed:0.0} m/s, trailer {Trailer.NoseUp:0} degrees up");
                    if (cargo.Condition < trip.Whole - 0.1f) Debug.Log($"DRIVECHECK cargo {cargo.Condition * 100f:0} % whole, strain {cargo.Strain:0.00} {trip.Worst}, truck {Mathf.Asin(t.forward.y) * Mathf.Rad2Deg:0} degrees up, wheels down {Enumerable.Range(0, Trailer.WheelCount).Count(i => Trailer.Wheels[i].Grounded)}");
                    trip.Whole = Mathf.Min(trip.Whole, cargo.Condition);
                }
                if (!pilot.Tows) continue;
                trip.Fold = Mathf.Max(trip.Fold, Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, r.eulerAngles.y)));
                trip.Lean = Mathf.Max(trip.Lean, Mathf.Abs(Mathf.Asin(Mathf.Clamp(r.right.y, -1f, 1f)) * Mathf.Rad2Deg));
                trip.Nose = Mathf.Max(trip.Nose, Mathf.Abs(Mathf.Asin(Mathf.Clamp(r.forward.y, -1f, 1f)) * Mathf.Rad2Deg));
                for (int i = 0; i < Trailer.WheelCount; i++) trip.Beside = Mathf.Max(trip.Beside, Beside(Trailer.Under(i)));
                if (trip.Name != null && trip.Beside > trip.Seen + 0.1f)
                {
                    trip.Seen = trip.Beside;
                    _check.TakePicture(trip.Name, r.position - r.forward * 11f + Vector3.up * 5f, r.position + r.forward * 3f); // the last one stays: the tightest place
                }
                for (int i = 0; i < 6; i++) trip.Truck = Mathf.Max(trip.Truck, Beside(t.TransformPoint(i % 2 == 0 ? -1.05f : 1.05f, 0f, i < 2 ? 2.7f : i < 4 ? -1.25f : -2.65f)));
            }
            trip.Clock += pilot.Clock;
        }

        /// <summary>How far from the edge of its road something is, m; 0 on it and on the field.</summary>
        private static float Beside(Vector3 p) => OnField(p) ? 0f : Mathf.Min(99f, _land.FromRoad(p.x, p.z));

        private static bool OnField(Vector3 p) => p.x > _land.FlatMinX && p.x < _land.FlatMaxX && p.z > _land.FlatMinZ && p.z < _land.FlatMaxZ;

        private static void Look(string name)
        {
            Vector3 middle = (_truck.transform.position + Trailer.transform.position) * 0.5f;
            _check.TakePicture(name, middle + new Vector3(0f, 26f, -10f), middle);
        }

        /// <summary>What a player would set for this ground, as in <see cref="DriveCheck"/>.</summary>
        private static void Prepare(Ground ground) => _truck.GetComponent<TruckSetup>().Use(SuspensionPreset.All[ground == Ground.Rock ? 2 : ground == Ground.Sand ? 3 : 0]);

        // The roads

        /// <summary>From end to end with what the heaviest job brings there. Who comes out at the other end never has to turn round.</summary>
        private static IEnumerator Road(int number, int way)
        {
            Route road = _land.Routes[number];
            float load = _run.jobs.All.Where(j => (j.From.Route == number || j.To.Route == number) && j.Cargo.Mass <= Trailer.spec.MostLoad).Max(j => j.Cargo.Mass) * (road.UpWithTrailer ? 1f : 0f), begin = way > 0 ? 2f : road.Length - 2f; // the trailer still on the flat field
            road.Sample(begin, out float x, out _, out float z, out float dx, out float dz);
            Prepare(road.Ground);
            yield return Stand(x, z, Mathf.Atan2(dx * way, dz * way) * Mathf.Rad2Deg);
            Trailer.SetLoad(load);
            yield return Hold(2f);
            var trip = new Trip { Name = $"towing-road{number + 1}{(way > 0 ? "a" : "b")}-tightest" };
            JobPilot pilot = Pilot(_run.jobs.Stops.First(s => s.Route < 0), way);
            float most = 0f;
            yield return Drive(pilot, () =>
            {
                Vector3 p = Trailer.transform.position;
                Place on = _land.At(p.x, p.z);
                if (on.Route == number && !OnField(p)) most = Mathf.Max(most, way > 0 ? on.Along : road.Length - on.Along);
                return most > road.Length * 0.7f && OnField(p);
            }, trip);
            if (!trip.Arrived) Look($"towing-road{number + 1}{(way > 0 ? "a" : "b")}-stuck");
            _check.Report($"{road.Name} {(way > 0 ? "from its beginning" : "from its end")}, {load:0} kg on the trailer", trip.Arrived && Trailer.Locked, $"trailer came {most:0} of {road.Length:0} m, {trip.Text}, hardest knock {_bumps.Hardest:0.0} kNs into {_bumps.Into}");
            Trailer.SetLoad(0f);
        }

        /// <summary>How far truck and trailer get up the sand by their load and their air, both ways. The same load on the truck beside it, with the trailer empty behind and without one.</summary>
        private static IEnumerator Sand()
        {
            int number = Array.FindIndex(_land.Routes, r => r.Ground == Ground.Sand);
            Route road = _land.Routes[number];
            foreach (int way in new[] { 1, -1 })
                foreach ((int preset, float behind, float on, bool tows) in new[] { (0, 0f, 0f, true), (3, 0f, 0f, true), (3, 1600f, 0f, true), (3, 3200f, 0f, true), (3, 0f, 3200f, true), (3, 0f, 3200f, false) })
                {
                    float begin = way > 0 ? 2f : road.Length - 2f;
                    road.Sample(begin, out float x, out _, out float z, out float dx, out float dz);
                    _truck.GetComponent<TruckSetup>().Use(SuspensionPreset.All[preset]);
                    yield return Stand(x, z, Mathf.Atan2(dx * way, dz * way) * Mathf.Rad2Deg);
                    if (!tows) { Trailer.Uncouple(); Trailer.PutDown(new Vector3(-50f, 0f, 150f), 0f); }
                    Trailer.SetLoad(behind);
                    _truck.load = on;
                    yield return Hold(2f);
                    JobPilot pilot = Pilot(_run.jobs.Stops.First(s => s.Route < 0), way);
                    float most = 0f;
                    var step = new WaitForFixedUpdate();
                    while (pilot.Clock < 400f && pilot.Stuck < 25f && most < road.Length - 8f)
                    {
                        pilot.Steer();
                        yield return step;
                        Vector3 p = _truck.transform.position;
                        Place at = _land.At(p.x, p.z);
                        if (at.Route == number && at.Road > 0f) most = Mathf.Max(most, way > 0 ? at.Along : road.Length - at.Along);
                    }
                    road.Sample(way > 0 ? most : road.Length - most, out _, out float y0, out _, out _, out _);
                    road.Sample(way > 0 ? most + 6f : road.Length - most - 6f, out _, out float y1, out _, out _, out _);
                    bool gets = most >= road.Length - 8f;
                    _check.Report($"sand from its {(way > 0 ? "beginning" : "end")}, {SuspensionPreset.All[preset].Name} at {SuspensionPreset.All[preset].Pressure:0.0} bar, {(tows ? $"trailer with {behind:0} kg" : "no trailer")}, truck with {on:0} kg: {(gets ? "gets through" : "does not get up")}", gets == (preset == 3 && behind == 0f), $"came {most:0} of {road.Length:0} m in {pilot.Clock:0} s, {(y1 - y0) / 6f * 100f:0} % steep there");
                    _truck.load = 0f;
                }
            // From the lay-by on top, with what is fetched there, out by either end.
            foreach (int way in new[] { 1, -1 })
            {
                float top = road.Stops[0].At, load = _run.jobs.All.Where(j => j.From.Route == number).Max(j => j.Cargo.Mass);
                road.Sample(top, out float x, out _, out float z, out float dx, out float dz);
                Prepare(Ground.Sand);
                yield return Stand(x, z, Mathf.Atan2(dx * way, dz * way) * Mathf.Rad2Deg);
                Trailer.SetLoad(load);
                yield return Hold(2f);
                var trip = new Trip();
                yield return Drive(Pilot(_run.jobs.Stops.First(s => s.Route < 0), way), () => OnField(Trailer.transform.position), trip);
                if (!trip.Arrived) Look($"towing-sand-{(way > 0 ? "end" : "beginning")}-stuck");
                _check.Report($"from the drill site down to the {(way > 0 ? "end" : "beginning")} of the sand, {load:0} kg on the trailer", trip.Arrived && Trailer.Locked, $"{trip.Text}, hardest knock {_bumps.Hardest:0.0} kNs into {_bumps.Into}");
            }
            Trailer.SetLoad(0f);
        }

        // The jobs

        private static IEnumerator Whole(int number)
        {
            Job job = _run.jobs.All[number];
            Ground[] on = new[] { job.From, job.To }.Where(p => p.Route >= 0).Select(p => _land.Routes[p.Route].Ground).ToArray();
            Prepare(on.Contains(Ground.Sand) ? Ground.Sand : on.Contains(Ground.Rock) ? Ground.Rock : on[0]);
            yield return Stand(14f, -38f, 270f); // on the way round the field, looking at the depot
            _run.Take(job);
            var trips = new[] { new Trip(), new Trip(), new Trip() };
            bool towed = _run.Suits(job);
            bool There(JobPilot p) => p.There && _run.CarrierThere;
            JobPilot pilot = Pilot(job.From);
            yield return Drive(pilot, () => There(pilot), trips[0]);
            yield return Hold(3f);
            bool can = _run.CanHandle;
            Look($"towing-job{number + 1}-loads");
            _run.Handle();
            yield return Hold(5f);
            bool loaded = _run.Delivery.Stage == Stage.Carrying && _run.OnTrailer == towed;
            pilot = Pilot(job.To);
            if (loaded) yield return Drive(pilot, () => There(pilot) || _run.Delivery.State == null, trips[1]);
            yield return Hold(3f);
            float whole = _run.Delivery.State != null ? _run.Delivery.State.Condition : 0f, clock = _run.Delivery.Clock;
            Look($"towing-job{number + 1}-unloads");
            _run.Handle();
            yield return Hold(5f);
            Delivery.Receipt slip = _run.Delivery.Last;
            bool paid = slip != null && !slip.Lost && slip.Total > 0;
            // And away again, empty, until the trailer stands on the field.
            Stop depot = _run.jobs.Stops.First(s => s.Route < 0);
            if (paid && job.To.Route >= 0) { pilot = Pilot(depot); yield return Drive(pilot, () => OnField(Trailer.transform.position), trips[2]); }
            else trips[2].Arrived = paid;
            if (!trips.All(t => t.Arrived)) Look($"towing-job{number + 1}-stuck");
            _check.Report($"job {number + 1} {job.Name}, {(towed ? "on the trailer" : "on the truck, with the trailer behind")}", can && loaded && paid && trips.All(t => t.Arrived) && whole > 0.85f && towed == (job.With(_land, Trailer.spec.MostLoad) == Towing.Can) && Trailer.Locked,
                $"{job.From.Name} to {job.To.Name}, arrived {trips[0].Arrived}, loaded {loaded}, delivered {trips[1].Arrived} {whole * 100f:0} % whole after {clock:0} s of {job.Par:0}, paid {slip?.Total}, away {trips[2].Arrived}, hardest knock {_bumps.Hardest:0.0} kNs into {_bumps.Into}");
            for (int i = 0; i < 3; i++) if (trips[i].Clock > 0f) Debug.Log($"DRIVECHECK job {number + 1} {(i == 0 ? "there" : i == 1 ? "with the cargo" : "away")}: {trips[i].Text}");
            _run.GiveUp();
            _run.Delivery.Dismiss();
        }

        // The room

        private static IEnumerator Room()
        {
            float widest = 0f;
            foreach (float side in new[] { 1f, -1f })
            {
                yield return Stand(-35f, 150f, 0f);
                yield return Circle(side, 40f, null);
                var seen = new List<Vector3[]>();
                yield return Circle(side, 60f, seen);
                Vector3 middle = Vector3.zero;
                int whole = 1;
                for (float turned = 0f; whole < seen.Count && turned < 360f; whole++) turned += Mathf.Abs(Vector3.SignedAngle(Flat(seen[whole][1] - seen[whole][0]), Flat(seen[whole - 1][1] - seen[whole - 1][0]), Vector3.up));
                bool round = whole < seen.Count;
                for (int i = 0; i < whole; i++) middle += Flat(seen[i][0]) / whole;
                float outer = 0f, inner = float.MaxValue;
                for (int i = 0; i < whole; i++)
                    foreach (Vector3 p in seen[i])
                    {
                        float far = Vector3.Distance(Flat(p), middle);
                        (outer, inner) = (Mathf.Max(outer, far), Mathf.Min(inner, far));
                    }
                widest = Mathf.Max(widest, outer);
                _check.Report($"truck and trailer drive a circle to the {(side > 0f ? "right" : "left")} at full lock", round && Trailer.Locked && outer > 8f && outer < 25f, $"the outermost corner {outer:0.0} m from the middle, the innermost {inner:0.0} m: a circle of {outer * 2f:0.0} m, a lane of {outer - inner:0.0} m, folded {Mathf.Abs(Mathf.DeltaAngle(_truck.transform.eulerAngles.y, Trailer.transform.eulerAngles.y)):0} degrees");
            }
            (Vector3 front, Vector3 back) = (Corners(_truck).OrderByDescending(p => _truck.transform.InverseTransformPoint(p).z).First(), Corners(Trailer).OrderBy(p => Trailer.transform.InverseTransformPoint(p).z).First());
            float length = _truck.transform.InverseTransformPoint(front).z - TrailerBuilder.Hitch.z + Trailer.spec.Eye.Z - Trailer.transform.InverseTransformPoint(back).z;
            _truck.MoveTo(new Vector3(0f, 0f, -20f), 0f); // not in the way of what is measured
            Trailer.PutDown(new Vector3(-12f, 0f, -18f), 0f);
            Physics.SyncTransforms();
            Debug.Log($"DRIVECHECK truck and trailer in one line are {length:0.0} m long");
            foreach (Stop stop in _run.jobs.Stops)
            {
                float largest = Largest(stop);
                string bay = "";
                if (stop.Route >= 0)
                {
                    Route road = _land.Routes[stop.Route];
                    float least = float.MaxValue, open = 0f;
                    for (float d = -20f; d <= 20f; d += 0.5f)
                    {
                        float wide = Wide(road, stop.Along + d);
                        if (Mathf.Abs(d) <= Stop.Reach) least = Mathf.Min(least, wide);
                        if (wide >= 5.5f) open += 0.5f; // two lanes of a truck: another one gets past
                    }
                    bay = $"beside its buildings {least:0.0} m wide, wider than 5.5 m for {open:0} m, road {road.Width:0.0} m, sharpest bend {road.SharpestBend():0} m, up to {road.SteepestGrade() * 100f:0} % steep; ";
                }
                Debug.Log($"DRIVECHECK room at {stop.Name}: {bay}the largest free circle within 20 m has {largest * 2f:0.0} m, needed {widest * 2f:0.0}: {(largest >= widest ? "turns" : "does not turn")}");
                _check.Report($"at {stop.Name} the trailer can {(stop.Route < 0 ? "turn round" : "not turn round, so there has to be a way through")}", stop.Route < 0 == largest >= widest, $"{largest * 2f:0.0} of {widest * 2f:0.0} m");
            }
        }

        private static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        private static IEnumerable<Vector3> Corners(Component thing)
        {
            foreach (BoxCollider box in thing.GetComponents<BoxCollider>())
                for (int i = 0; i < 4; i++) yield return thing.transform.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, new Vector3((i & 1) * 2 - 1, 0f, (i >> 1) * 2 - 1)));
        }

        /// <summary>At full lock and walking pace. Keeps where the hook, the nose and all corners were, and the middle of both sides of the trailer.</summary>
        private static IEnumerator Circle(float side, float seconds, List<Vector3[]> seen)
        {
            var step = new WaitForFixedUpdate();
            Transform t = _truck.transform, r = Trailer.transform;
            int n = 0;
            for (float clock = 0f; clock < seconds; clock += Time.fixedDeltaTime)
            {
                _truck.Input = new DriverInput { Drive = Mathf.Clamp01((1.6f - _truck.Speed) * 1.5f), Mode = GearMode.Low };
                _truck.SteerInput = side;
                yield return step;
                if (seen == null || n++ % 20 != 0) continue;
                var at = new List<Vector3> { t.TransformPoint(TrailerBuilder.Hitch), t.position };
                at.AddRange(Corners(_truck));
                at.AddRange(Corners(Trailer));
                at.Add(r.TransformPoint(1.2f, 0f, 0f));
                at.Add(r.TransformPoint(-1.2f, 0f, 0f));
                seen.Add(at.ToArray());
            }
        }

        /// <summary>Whether something with wheels can stand here: no steeper than 15 %, and nothing in the way.</summary>
        private static bool Free(float x, float z)
        {
            const float d = 0.5f, steep = 0.15f;
            float h = _land.Height(x, z);
            if (Mathf.Abs(_land.Height(x + d, z) - _land.Height(x - d, z)) > steep * 2f * d || Mathf.Abs(_land.Height(x, z + d) - _land.Height(x, z - d)) > steep * 2f * d) return false;
            return !Physics.CheckSphere(new Vector3(x, h + 0.9f, z), 0.45f, _truck.groundMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>How wide it is across the road here, without leaving what is free, m.</summary>
        private static float Wide(Route road, float along)
        {
            road.Sample(along, out float x, out _, out float z, out float dx, out float dz);
            float wide = 0f;
            foreach (float side in new[] { 1f, -1f })
                for (float off = side > 0f ? 0f : 0.25f; off < 15f && Free(x + dz * off * side, z - dx * off * side); off += 0.25f) wide += 0.25f;
            return wide;
        }

        /// <summary>Radius of the largest circle that is free, with its middle within 20 m of a place, m.</summary>
        private static float Largest(Stop stop)
        {
            const int half = 80; // of half a metre
            var blocked = new List<Vector2>();
            for (int i = -half; i <= half; i++)
            for (int k = -half; k <= half; k++)
                if (!Free(stop.X + i * 0.5f, stop.Z + k * 0.5f)) blocked.Add(new Vector2(i * 0.5f, k * 0.5f));
            float largest = 0f;
            for (int i = -20; i <= 20; i++)
            for (int k = -20; k <= 20; k++)
            {
                var middle = new Vector2(i, k);
                if (middle.sqrMagnitude > 400f) continue;
                float least = 20f;
                foreach (Vector2 b in blocked) least = Mathf.Min(least, Vector2.Distance(b, middle));
                largest = Mathf.Max(largest, least);
            }
            return largest;
        }
    }
}
#endif
