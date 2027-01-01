#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// The rear axles as a pair, <see cref="TruckController.PairedAxles"/>, in the real game, beside today's truck and solid axles alone: bumps, a ditch, a slope, a bend, the hardest
    /// setup a player can choose, setting down, a second truck, and what a step costs. The roads are "part-roads-pair", tipping is "pair-weights". docs/plans/rear-axles.md.
    /// </summary>
    internal static class RearPairCheck
    {
        private static readonly string[] Names = { "today", "giving tyres", "solid axles", "rear pair" };
        private static readonly Vector3 High = new Vector3(0f, 200f, 0f);
        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();
        private const float Dt = 0.01f, Logs = 2905f;

        private static DriveCheck _check;
        private static TruckController _truck;
        private static Rigidbody _body;
        private static GroundList _grounds;
        private static readonly List<GameObject> Things = new List<GameObject>();

        /// <param name="only">One of the things alone, by its name below; empty for all.</param>
        public static IEnumerator Run(DriveCheck check, string only)
        {
            _check = check;
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            _grounds = Object.FindFirstObjectByType<TestTrack>().grounds.Copy();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            check.Report("the rear axles of the game are as they were: each on its own springs", !_truck.PairedAxles && !_truck.SolidAxles && !_truck.GivingTyres, "");
            // As a player would choose it; and it waits, doing nothing, while the axles are not there. A made-up store, so that nobody's settings change.
            string keys = Options.Keys;
            Options.Keys = "RearPairTest.";
            Options.Forget();
            Options.Set(Option.RearPair, 1);
            TyreTrial trial = TyreTrial.Add(_truck.gameObject, _truck, Object.FindFirstObjectByType<TestTrack>().look);
            yield return null;
            yield return null;
            bool waits = !_truck.SolidAxles && !_truck.GivingTyres;
            Options.Set(Option.NewTyres, 2);
            bool both = _truck.PairedAxles && _truck.SolidAxles && _truck.GivingTyres;
            Options.Set(Option.RearPair, 0);
            bool alone = !_truck.PairedAxles && _truck.SolidAxles;
            Options.Set(Option.NewTyres, 0);
            Object.DestroyImmediate(trial);
            Options.Forget();
            bool usual = Options.Get(Option.RearPair) == 0;
            Options.Keys = keys;
            check.Report("the setting makes the rear axles a pair, only together with the solid axles, and is off until somebody asks", usual && waits && both && alone && !_truck.PairedAxles && !_truck.SolidAxles, $"{usual}, {waits}, {both}, {alone}");
            Time.timeScale = 5f;
            var all = new Dictionary<string, Func<IEnumerator>>
            {
                ["bumps"] = Bumps, ["trembles"] = Trembles, ["ditch"] = Ditch, ["slope"] = Slope, ["bend"] = Bend, ["down"] = SetsDown, ["again"] = SetsDownAsBefore, ["quick"] = SetsDownQuickly, ["second"] = Second, ["cost"] = Cost,
            };
            if (only != "" && !all.ContainsKey(only)) check.Report("there is such a part", false, only);
            foreach (KeyValuePair<string, Func<IEnumerator>> one in all) if (only == "" || only == one.Key) yield return one.Value();
            Choose(_truck, 0);
            _truck.SetLoad(0f);
            Time.timeScale = 1f;
        }

        private static void Choose(TruckController truck, int way)
        {
            truck.PairedAxles = way == 3;
            truck.SolidAxles = way >= 2;
            truck.GivingTyres = way >= 1;
        }

        private static float Axle(int a) => _truck.WheelState(a * 2).Load + _truck.WheelState(a * 2 + 1).Load;

        private static void Block(Vector3 middle, Vector3 size, Quaternion turned, string ground)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetPositionAndRotation(middle, turned);
            block.transform.localScale = size;
            block.AddComponent<SurfaceZone>().surface = _grounds.Get(ground);
            Things.Add(block);
        }

        private static void Clear()
        {
            foreach (GameObject thing in Things) { thing.SetActive(false); Object.Destroy(thing); }
            Things.Clear();
            Physics.SyncTransforms();
        }

        private static IEnumerator Stand(Vector3 at, float yaw, float seconds)
        {
            Physics.SyncTransforms();
            _truck.MoveTo(at, yaw);
            _truck.SteerInput = 0f;
            yield return Wait(seconds);
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
                yield return Next;
            }
        }

        /// <summary>Blocks of 10 cm under the middle axle and under one of its wheels.</summary>
        private static IEnumerator Bumps()
        {
            _truck.SetLoad(Logs);
            foreach (bool both in new[] { true, false })
            {
                string line = "";
                float apart = 0f, alone = 0f;
                for (int way = 0; way < 4; way++)
                {
                    Choose(_truck, way);
                    Block(High, new Vector3(20f, 1f, 20f), Quaternion.identity, "asphalt");
                    Block(High + new Vector3(both ? 0f : -1.05f, 0.1f, _truck.axles[1].z), new Vector3(both ? 4f : 0.8f, 1f, 0.7f), Quaternion.identity, "asphalt");
                    yield return Stand(High + Vector3.up * 0.5f, 0f, 8f);
                    if (way == 2) alone = Mathf.Abs(Axle(1) - Axle(2));
                    if (way == 3) apart = Mathf.Abs(Axle(1) - Axle(2));
                    line += $"{Names[way]} {Axle(0) / 1000f:0.0} {Axle(1) / 1000f:0.0} {Axle(2) / 1000f:0.0}; ";
                    Clear();
                }
                _check.Report($"10 cm under {(both ? "the middle axle" : "one middle wheel")}: a pair carries alike", apart < 1000f && alone > 5000f, $"kN, front middle last: {line}");
            }
        }

        /// <summary>The hardest setup a player can choose. Nothing moves the truck, so whatever moves comes from the steps.</summary>
        private static IEnumerator Trembles()
        {
            SuspensionConfig usual = _truck.suspension;
            float pressure = _truck.tyre.Pressure;
            var hard = new SuspensionConfig { Travel = usual.Travel, Frequency = SetupLimits.MostFrequency, BumpDamping = SetupLimits.MostBump, ReboundDamping = SetupLimits.MostRebound, AntiRoll = SetupLimits.MostAntiRoll };
            foreach (float air in new[] { pressure, TyreConfig.RoadPressure })
                foreach (float load in new[] { 0f, Logs })
                {
                    string line = "";
                    var worst = new float[4];
                    for (int way = 0; way < 4; way++)
                    {
                        _truck.suspension = hard;
                        _truck.tyre.Pressure = air;
                        _truck.SetLoad(load);
                        Choose(_truck, way);
                        Block(High, new Vector3(20f, 1f, 20f), Quaternion.identity, "asphalt");
                        yield return Stand(High + Vector3.up * 0.5f, 0f, 10f);
                        float low = float.MaxValue, high = float.MinValue;
                        var last = new float[6];
                        for (int i = 0; i < 200; i++)
                        {
                            yield return Wait(Dt * 0.5f);
                            for (int w = 0; w < 6; w++)
                            {
                                float now = _truck.WheelState(w).Load;
                                if (i > 0) worst[way] = Mathf.Max(worst[way], Mathf.Abs(now - last[w]));
                                last[w] = now;
                                float at = _truck.WheelState(w).Compression * _truck.suspension.Travel;
                                if (w == 3) { low = Mathf.Min(low, at); high = Mathf.Max(high, at); }
                            }
                        }
                        line += $"{Names[way]} {worst[way]:0} N from step to step, wheel moves {(high - low) * 1000f:0.00} mm; ";
                        Clear();
                    }
                    _check.Report($"with the hardest setup solid axles and the pair stand still, {load:0} kg, {air:0.0} bar", worst[2] < 100f && worst[3] < 100f, line);
                }
            _truck.suspension = usual;
            _truck.tyre.Pressure = pressure;
        }

        /// <summary>The last axle over an edge, standing, and a gap of 1 m driven across: how much one axle and one wheel carries.</summary>
        private static IEnumerator Ditch()
        {
            string line = "";
            float carried = 0f, shifted = 0f;
            _truck.SetLoad(Logs);
            for (int way = 0; way < 4; way++)
            {
                Choose(_truck, way);
                // Its edge just behind the middle axle, so that the last wheels do not touch it however low they hang.
                Block(High + new Vector3(0f, 0f, 10f - 1.65f), new Vector3(20f, 1f, 20f), Quaternion.identity, "asphalt");
                Physics.SyncTransforms();
                _truck.MoveTo(High + Vector3.up * 0.5f, 0f);
                _body.position = _truck.transform.position = High + Vector3.up * 1.4f; // about as high as it stands, 0.83 m above the block: after a fall it hops forward until the last wheels lean on the edge
                Physics.SyncTransforms();
                yield return Wait(8f);
                shifted = Mathf.Max(shifted, Mathf.Abs(_body.position.z - High.z));
                if (way == 3) carried = Axle(1) / Mathf.Max(1f, Axle(0) + Axle(1) + Axle(2));
                line += $"{Names[way]} {Axle(0) / 1000f:0.0} {Axle(1) / 1000f:0.0} {Axle(2) / 1000f:0.0}, a wheel {_truck.WheelState(2).Load / 1000f:0.0}, nose {Mathf.Asin(_truck.transform.forward.y) * Mathf.Rad2Deg:0.0} degrees up; ";
                Clear();
            }
            _check.Report("the last axle hangs over a ditch: the middle one carries for both", carried > 0.6f && carried < 0.85f && shifted < 0.15f, $"kN, front middle last: {line}moved at most {shifted * 100f:0} cm along");

            line = "";
            bool over = true;
            for (int way = 0; way < 4; way++)
            {
                Choose(_truck, way);
                Block(High + new Vector3(0f, 0f, 0f), new Vector3(20f, 1f, 20f), Quaternion.identity, "gravel");
                Block(High + new Vector3(0f, 0f, 21f), new Vector3(20f, 1f, 20f), Quaternion.identity, "gravel");
                yield return Stand(High + new Vector3(0f, 0.5f, 0f), 0f, 4f);
                var ride = new Ride();
                yield return Go(1.5f, 0f, () => _truck.transform.position.z > 18f, 40f, ride);
                over &= _truck.transform.position.z > 18f;
                line += $"{Names[way]} {ride}; ";
                Clear();
            }
            _check.Report("every kind drives over a gap of 1 m", over, line);
        }

        private class Ride
        {
            public float Time, Most, Worked, Slipped, Air, Apart;
            public override string ToString() => $"{Time:0.0} s, a rear wheel up to {Most / 1000f:0.0} kN, {Air / Time * 100f:0.0} % of the time in the air, axles {Apart / Time / 1000f:0.0} kN apart, {Slipped / Mathf.Max(1f, Worked) * 100f:0.0} % of the work slipped away";
        }

        private static IEnumerator Go(float pace, float side, Func<bool> there, float most, Ride ride)
        {
            while (ride.Time < most && !there())
            {
                Vector3 ahead = _truck.transform.forward;
                _truck.SteerInput = Mathf.Clamp((-Mathf.Atan2(ahead.x, ahead.z) - 0.2f * (_truck.transform.position.x - side)) * 1.5f, -1f, 1f);
                _truck.Input = new DriverInput { Drive = Mathf.Clamp((pace - _truck.Speed) * 0.9f, _truck.Speed > pace + 1f ? -0.3f : 0f, 1f), AllWheelDrive = true, Mode = GearMode.Low };
                yield return Next;
                ride.Time += Dt;
                ride.Apart += Mathf.Abs(Axle(1) - Axle(2)) * Dt;
                for (int i = 0; i < 6; i++)
                {
                    WheelState w = _truck.WheelState(i);
                    ride.Worked += Mathf.Max(0f, w.ForceLong * w.TreadSpeed) * Dt;
                    ride.Slipped += Mathf.Abs(w.ForceLong * (w.TreadSpeed - w.GroundSpeed)) * Dt;
                    if (i < 2) continue;
                    ride.Most = Mathf.Max(ride.Most, w.Load);
                    if (!w.Grounded) ride.Air += 0.25f * Dt;
                }
            }
        }

        /// <summary>Up 25 %: standing, against levers; driven on gravel; and driven over blocks left and right in turn, so that wheels hang.</summary>
        private static IEnumerator Slope()
        {
            const float slope = 0.25f, length = 60f;
            float angle = Mathf.Atan(slope) * Mathf.Rad2Deg;
            Quaternion up = Quaternion.Euler(-angle, 0f, 0f);
            foreach (float load in new[] { 0f, Logs })
            {
                string stands = "", drives = "", hangs = "";
                float apart = 0f;
                bool through = true;
                for (int way = 0; way < 4; way++)
                {
                    _truck.SetLoad(load);
                    Choose(_truck, way);
                    foreach (bool rough in new[] { false, true })
                    {
                        Block(High, new Vector3(10f, 1f, length), up, "gravel");
                        if (rough) for (int i = 0; i < 9; i++) Block(High + up * new Vector3(i % 2 == 0 ? -1.05f : 1.05f, 0.25f, -12f + i * 2.65f), new Vector3(1.2f, 1f, 1.2f), up, "gravel");
                        Physics.SyncTransforms();
                        Vector3 start = High + up * new Vector3(0f, 0.5f, -22f);
                        _truck.Restore(start + Vector3.up * 1.5f, up, Array.Empty<float>());
                        string problem = _truck.SetDown(start, up);
                        if (problem != null) _check.Report("it stands on the slope", false, problem);
                        yield return Wait(4f);
                        if (!rough)
                        {
                            stands += $"{Names[way]} {Axle(0) / 1000f:0.0} {Axle(1) / 1000f:0.0} {Axle(2) / 1000f:0.0}; ";
                            if (way == 3) apart = Mathf.Abs(Axle(1) - Axle(2));
                        }
                        var ride = new Ride();
                        float from = _truck.transform.position.z, to = from + 38f * Mathf.Cos(angle * Mathf.Deg2Rad);
                        yield return Go(1.5f, 0f, () => _truck.transform.position.z > to, 90f, ride);
                        bool came = _truck.transform.position.z > to;
                        if (!rough) through &= came;
                        string told = $"{Names[way]} {(came ? "" : $"STOPS after {_truck.transform.position.z - from:0.0} m, ")}{ride}; ";
                        if (rough) hangs += told; else drives += told;
                        Clear();
                    }
                }
                _check.Report($"standing on 25 %, {load:0} kg: a pair carries alike", apart < 1000f, $"kN, front middle last: {stands}");
                _check.Report($"every kind drives up 25 %, {load:0} kg", through, drives);
                Debug.Log($"DRIVECHECK pair, up 25 % over blocks of 25 cm left and right in turn, {load:0} kg: {hangs}");
            }
        }

        /// <summary>Round and round on asphalt, 25 m from the middle: how the load goes to the outer wheels, how far the truck leans and how much it has to be steered.</summary>
        private static IEnumerator Bend()
        {
            const float radius = 25f;
            foreach (float load in new[] { 0f, Logs })
                foreach (float speed in new[] { 5f, 7.5f, 9f })
                {
                    string line = "";
                    var lean = new float[4];
                    for (int way = 0; way < 4; way++)
                    {
                        _truck.SetLoad(load);
                        Choose(_truck, way);
                        Block(High, new Vector3(90f, 1f, 90f), Quaternion.identity, "asphalt");
                        yield return Stand(High + new Vector3(-radius, 0.5f, 0f), 0f, 3f);
                        float steer = 0f, away = 0f, went = 0f, g = 0f, inner = 0f, count = 0f;
                        var axle = new float[3];
                        for (int i = 0; i < 4000; i++)
                        {
                            Vector3 p = _truck.transform.position - High;
                            float r = new Vector2(p.x, p.z).magnitude;
                            // Clockwise: ahead is across the way to the middle.
                            Vector3 round = new Vector3(p.z, 0f, -p.x) / r, ahead = _truck.transform.forward;
                            float off = Vector3.SignedAngle(Vector3.ProjectOnPlane(ahead, Vector3.up), round, Vector3.up) * Mathf.Deg2Rad;
                            _truck.SteerInput = Mathf.Clamp(0.35f + off * 1.5f + (r - radius) * 0.15f, -1f, 1f);
                            _truck.Input = new DriverInput { Drive = Mathf.Clamp((speed - _truck.Speed) * 0.6f, -0.2f, 1f), Mode = GearMode.Auto };
                            yield return Next;
                            if (i < 2800) continue;
                            count++;
                            steer += 0.5f * (_truck.WheelState(0).SteerAngle + _truck.WheelState(1).SteerAngle);
                            away += r;
                            went += _truck.Speed;
                            g += _truck.Speed * _truck.Speed / r / Mathx.Gravity;
                            lean[way] += Mathf.Asin(Mathf.Clamp(-_truck.transform.right.y, -1f, 1f)) * Mathf.Rad2Deg;
                            for (int a = 0; a < 3; a++) axle[a] += _truck.WheelState(a * 2 + 1).Load / Mathf.Max(1f, Axle(a));
                            inner = Mathf.Max(inner, _truck.WheelState(3).Grounded && _truck.WheelState(5).Grounded ? 0f : 1f);
                        }
                        lean[way] /= count;
                        line += $"{Names[way]} {g / count:0.00} g at {away / count:0.0} m, wheels turned {steer / count:0.0} degrees, leans {lean[way]:0.0}, inner wheels carry {axle[0] / count * 100f:0} {axle[1] / count * 100f:0} {axle[2] / count * 100f:0} %{(inner > 0f ? ", one in the air" : "")}; ";
                        Clear();
                    }
                    _check.Report($"round a bend at {speed * 3.6f:0} km/h, {load:0} kg: the pair leans as solid axles do", Mathf.Abs(lean[3] - lean[2]) < 0.3f, line);
                }
        }

        /// <summary>Set down on logs, rocks and bumps, turned any way: how long it takes, how often the axles were asked, and whether it then stands.</summary>
        private static IEnumerator SetsDown()
        {
            string line = "";
            int most = 0;
            float left = 0f, moves = 0f;
            for (int way = 0; way < 4; way++)
            {
                _truck.SetLoad(Logs);
                Choose(_truck, way);
                var random = new System.Random(7);
                float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
                double sum = 0.0, longest = 0.0;
                float moved = 0f;
                int refused = 0;
                _truck.Settled = default;
                for (int n = 0; n < 60; n++)
                {
                    float z = n % 3 == 0 ? R(6f, 28f) : n % 3 == 1 ? R(44f, 70f) : R(86f, 98f), yaw = R(0f, 360f);
                    var at = new Vector3(R(-22f, -18f), 0f, z);
                    _truck.Restore(at + Vector3.up * 1.5f, Quaternion.Euler(0f, yaw, 0f), Array.Empty<float>());
                    var clock = Stopwatch.StartNew();
                    string problem = _truck.SetDown(at, Quaternion.Euler(0f, yaw, 0f));
                    double ms = clock.Elapsed.TotalMilliseconds;
                    sum += ms;
                    longest = Math.Max(longest, ms);
                    if (problem != null) { refused++; continue; }
                    Vector3 stands = _body.position;
                    yield return Wait(1f);
                    moved = Mathf.Max(moved, (_body.position - stands).magnitude);
                }
                if (way == 3) (moves, most, left) = (moved, _truck.Settled.Turns, _truck.Settled.Moved);
                line += $"{Names[way]} {sum / 60.0:0.00} ms, at most {longest:0.0}, {refused} of 60 places refused, moved at most {moved * 1000f:0.0} mm in the second after; ";
            }
            _check.Report("set down anywhere on logs, rocks and bumps the pair is found standing", most < 20 && left < 1e-5f && moves < 0.05f, $"{line}the pair was asked in at most {most} turns, {left * 1000f:0.000} mm left");
        }

        /// <summary>The same places with every question to the ground asked anew, as before 1 January 2027, and with the last answer kept: time, and the same truck to the bit.</summary>
        private static IEnumerator SetsDownAsBefore()
        {
            for (int way = 1; way < 4; way++)
            {
                _truck.SetLoad(Logs);
                Choose(_truck, way);
                var sum = new double[2];
                var longest = new double[2];
                var asked = new (int Felt, int Kept)[2];
                int same = 0;
                string apart = ""; // the first place where the two do not stand the same
                var random = new System.Random(7);
                float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
                for (int n = 0; n < 60; n++)
                {
                    float z = n % 3 == 0 ? R(6f, 28f) : n % 3 == 1 ? R(44f, 70f) : R(86f, 98f), yaw = R(0f, 360f);
                    var at = new Vector3(R(-22f, -18f), 0f, z);
                    var stands = new string[2];
                    var told = new string[2];
                    for (int turn = 0; turn < 2; turn++)
                    {
                        int k = (n + turn) % 2; // in turns first, so that neither has the warmer memory
                        _truck.AsksAnew = k == 0;
                        _truck.Recover(); // both begin with springs let out: where they were left is where the search begins
                        _truck.Restore(at + Vector3.up * 1.5f, Quaternion.Euler(0f, yaw, 0f), Array.Empty<float>());
                        _truck.Asked = default;
                        var clock = Stopwatch.StartNew();
                        stands[k] = _truck.SetDown(at, Quaternion.Euler(0f, yaw, 0f)) ?? "";
                        double ms = clock.Elapsed.TotalMilliseconds;
                        sum[k] += ms;
                        longest[k] = Math.Max(longest[k], ms);
                        asked[k] = (asked[k].Felt + _truck.Asked.Felt, asked[k].Kept + _truck.Asked.Kept);
                        stands[k] += Bits(_body.position.x) + Bits(_body.position.y) + Bits(_body.position.z) + Bits(_body.rotation.x) + Bits(_body.rotation.y) + Bits(_body.rotation.z) + Bits(_body.rotation.w);
                        told[k] = $"height {_body.position.y * 1000f:0.0000} mm, wheels";
                        for (int i = 0; i < 6; i++) told[k] += $" {_truck.Wheels[i].Load:0.000} N {_truck.Wheels[i].Sink * 1000f:0.0000} mm";
                        for (int i = 0; i < 6; i++) stands[k] += Bits(_truck.Wheels[i].Load) + Bits(_truck.Wheels[i].Sink) + Bits(_truck.Hub(i).y); // the wheels themselves: what is shown of them is filled in the next step only
                    }
                    if (stands[0] == stands[1]) same++;
                    else if (apart == "") apart = $"; place {n}, {at.x:0.00} {at.z:0.00}, {yaw:0} degrees: asked anew {told[0]}, kept {told[1]}";
                }
                _truck.AsksAnew = false;
                FromElsewhere(way);
                _check.Report($"set down, {Names[way]}: with the last answer of the ground kept it stands the same to the bit", same == 60 && asked[0].Kept == 0 && asked[1].Felt < asked[0].Felt,
                    $"{same} of 60 places the same; before {sum[0] / 60.0:0.0} ms, at most {longest[0]:0.0}, now {sum[1] / 60.0:0.0} and {longest[1]:0.0}; a wheel felt the ground {asked[0].Felt / 60} times for each place, now {asked[1].Felt / 60}{apart}");
                yield return null;
            }
        }

        /// <summary>
        /// Each place twice, and before each time the truck stood somewhere else: it has to stand the same to the bit. The check above comes to the second time from the very place it goes to, and found this in 1 of 180 places only.
        /// Once it is put there from above, as a truck that is found, and once set down from where it stands, as a truck that is recovered.
        /// </summary>
        private static void FromElsewhere(int way)
        {
            var random = new System.Random(11);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            (Vector3 At, Quaternion Turn) Anywhere(int n) => (new Vector3(R(-22f, -18f), 0f, n % 3 == 0 ? R(6f, 28f) : n % 3 == 1 ? R(44f, 70f) : R(86f, 98f)), Quaternion.Euler(0f, R(0f, 360f), 0f));
            var same = new int[2];
            string apart = "";
            for (int n = 0; n < 60; n++)
            {
                (Vector3 at, Quaternion turn) = Anywhere(n);
                for (int straight = 0; straight < 2; straight++)
                {
                    var stands = new string[2];
                    var heights = new float[2];
                    for (int time = 0; time < 2; time++)
                    {
                        (Vector3 before, Quaternion turned) = Anywhere(n + 1 + time);
                        _truck.Restore(before + Vector3.up * 1.5f, turned, Array.Empty<float>());
                        _truck.SetDown(before, turned);
                        foreach (Wheel w in _truck.Wheels) w.Sink = 0f; // how deep it stood goes along on purpose, and is not what is asked
                        if (straight == 0) _truck.Restore(at + Vector3.up * 1.5f, turn, Array.Empty<float>());
                        stands[time] = _truck.SetDown(at, turn) ?? "";
                        heights[time] = _body.position.y * 1000f;
                        stands[time] += Bits(_body.position.x) + Bits(_body.position.y) + Bits(_body.position.z) + Bits(_body.rotation.x) + Bits(_body.rotation.y) + Bits(_body.rotation.z) + Bits(_body.rotation.w) + Bits(_body.centerOfMass.y);
                        for (int i = 0; i < 6; i++) stands[time] += Bits(_truck.Wheels[i].Load) + Bits(_truck.Wheels[i].Sink) + Bits(_truck.Hub(i).y);
                    }
                    if (stands[0] == stands[1]) same[straight]++;
                    else if (apart == "") apart = $"; place {n}, {(straight == 0 ? "from above" : "from where it stood")}, {at.x:0.00} {at.z:0.00}: height {heights[0]:0.0000} and {heights[1]:0.0000} mm";
                }
            }
            _check.Report($"set down, {Names[way]}: wherever it stood before, in the same place it stands the same to the bit", same[0] == 60 && same[1] == 60, $"{same[0]} of 60 places the same when it is put there from above, {same[1]} when it is set down from where it stood{apart}");
        }

        /// <summary>The same places by small steps alone, as before, and in few tries: how often the body was tried and the ground felt, how long it took, whether the truck stands in the same place, and whether it stays there.</summary>
        private static IEnumerator SetsDownQuickly()
        {
            foreach ((float load, int preset) in new[] { (Logs, 0), (0f, 3) })
            {
                SuspensionPreset setup = SuspensionPreset.All[preset];
                _truck.GetComponent<TruckSetup>().Use(setup);
                for (int way = 1; way < 4; way++)
                {
                    _truck.SetLoad(load);
                    Choose(_truck, way);
                    var took = new[] { new List<double>(), new List<double>() };
                    var felt = new[] { new List<int>(), new List<int>() };
                    var tries = new[] { new List<int>(), new List<int>() };
                    var refused = new int[2];
                    var moved = new float[2];
                    var loose = new int[2]; // places where it could not stand exactly where it was asked to
                    var apart = new List<float>();
                    var random = new System.Random(7);
                    float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
                    for (int n = 0; n < 60; n++)
                    {
                        float z = n % 3 == 0 ? R(6f, 28f) : n % 3 == 1 ? R(44f, 70f) : R(86f, 98f), yaw = R(0f, 360f);
                        var at = new Vector3(R(-22f, -18f), 0f, z);
                        var stands = new Vector3[2];
                        var turned = new Quaternion[2];
                        string told = "";
                        for (int turn = 0; turn < 2; turn++)
                        {
                            int k = (n + turn) % 2;
                            _truck.SettlesAsBefore = k == 0;
                            _truck.Recover();
                            _truck.Restore(at + Vector3.up * 1.5f, Quaternion.Euler(0f, yaw, 0f), Array.Empty<float>());
                            _truck.Asked = default;
                            var clock = Stopwatch.StartNew();
                            string problem = _truck.SetDown(at, Quaternion.Euler(0f, yaw, 0f));
                            took[k].Add(clock.Elapsed.TotalMilliseconds);
                            felt[k].Add(_truck.Asked.Felt);
                            tries[k].Add(_truck.Tries);
                            if (problem != null) refused[k]++;
                            if (_truck.LetGo != null) loose[k]++;
                            string which = k == 0 ? "by small steps" : "quickly";
                            if (_truck.LetGo != null) told += $"; {which} let go: {_truck.LetGo}, then {Vector3.ProjectOnPlane(_body.position - at, _body.rotation * Vector3.up).magnitude * 1000f:0.0} mm aside";
                            if (problem != null) told += $"; {which} refused: {problem}";
                            (stands[k], turned[k]) = (_body.position, _body.rotation);
                            yield return Wait(1f);
                            if (problem == null) moved[k] = Mathf.Max(moved[k], (_body.position - stands[k]).magnitude);
                        }
                        apart.Add(Mathf.Max((stands[0] - stands[1]).magnitude, Quaternion.Angle(turned[0], turned[1]) * Mathf.Deg2Rad * 2.5f) * 1000f);
                        if (apart[n] > 5f) told += $"; quickly it stands {(stands[1].y - stands[0].y) * 1000f:0.0} mm higher and turned by {Quaternion.Angle(turned[0], turned[1]):0.00} degrees against the small steps";
                        Debug.Log($"DRIVECHECK quick {Names[way]} {setup.Name} {n:00}: {took[0][n]:0.0} and {took[1][n]:0.0} ms, tries {tries[0][n]} and {tries[1][n]}, felt {felt[0][n]} and {felt[1][n]}, {apart[n]:0.00} mm apart{told}");
                    }
                    _truck.SettlesAsBefore = false;
                    apart.Sort();
                    string Line(int k) => $"{took[k].Average():0.0} ms, at most {took[k].Max():0.0}; tries {tries[k].Average():0.0}, {tries[k].Max()}; a wheel felt the ground {felt[k].Average():0} times, {felt[k].Max()}; {refused[k]} refused, {loose[k]} let go; moved at most {moved[k] * 1000f:0.0} mm in the second after";
                    _check.Report($"set down in few tries, {Names[way]}, {setup.Name}, {load:0} kg: it stands in the same places as before", refused[1] <= refused[0] && tries[1].Max() <= 60 && felt[1].Average() < 0.6 * felt[0].Average() && felt[1].Max() < felt[0].Max() && apart[30] < 1f && apart[54] < 5f && moved[1] < moved[0] + 0.01f,
                        $"before {Line(0)}. Now {Line(1)}. Apart, mm: middle {apart[30]:0.00}, sixth last {apart[54]:0.00}, most {apart[59]:0.00}");
                }
            }
            _truck.GetComponent<TruckSetup>().Use(SuspensionPreset.All[0]);
        }

        private static string Bits(float value) => BitConverter.ToString(BitConverter.GetBytes(value));

        /// <summary>Another truck, built as the stuck one is, without a driver: it stands, sleeps, wakes and has not moved. The first keeps its own axles.</summary>
        private static IEnumerator Second()
        {
            var track = Object.FindFirstObjectByType<TestTrack>();
            Choose(_truck, 0);
            yield return Stand(new Vector3(-60f, 0.3f, -40f), 0f, 1f);
            var nobody = new GameObject("Nobody near").transform;
            nobody.position = new Vector3(0f, 1000f, 0f);
            float today = 0f; // today's truck creeps on some of these places as well; the others are held against that
            foreach (int way in new[] { 0, 1, 2, 3 })
            {
                TruckController other = VehicleBuilder.Build(track.vehicle.Copy(), track.look, _truck.defaultSurface, new Vector3(-60f, 1.8f, 20f));
                yield return null;
                yield return null;
                other.GetComponent<TruckSetup>().SetLogs(0);
                Choose(other, way);
                LoneTruck alone = LoneTruck.Leave(other, nobody, true);
                var body = other.GetComponent<Rigidbody>();
                bool stands = true, slept = true, woke = true;
                float moved = 0f, jump = 0f;
                string problems = "", places = "";
                foreach (Vector3 place in new[] { new Vector3(-20f, 0f, 12f), new Vector3(-20f, 0f, 55f), new Vector3(-20f, 0f, 90f), new Vector3(-60f, 0f, 20f) })
                {
                    other.Restore(place + Vector3.up * 1.5f, Quaternion.Euler(0f, 20f, 0f), Array.Empty<float>());
                    string problem = other.SetDown(place, Quaternion.Euler(0f, 20f, 0f));
                    if (problem != null) problems += $" {problem};";
                    stands &= problem == null;
                    Vector3 at = body.position;
                    for (int i = 0; i < 600; i++) yield return Next;
                    slept &= alone.Asleep;
                    float crept = (body.position - at).magnitude;
                    at = body.position;
                    body.WakeUp();
                    for (int i = 0; i < 100; i++)
                    {
                        yield return Next;
                        if (i == 2) woke &= !alone.Asleep;
                        jump = Mathf.Max(jump, body.linearVelocity.magnitude);
                    }
                    places += $" {crept * 1000f:0.0} and {(body.position - at).magnitude * 1000f:0.0}";
                    moved = Mathf.Max(moved, crept + (body.position - at).magnitude);
                }
                if (way == 0) today = moved;
                _check.Report($"a second truck without a driver, {Names[way]}: stands, sleeps, wakes and stays where it is", stands && slept && woke && moved < Mathf.Max(0.02f, today + 0.001f) && !_truck.SolidAxles && !_truck.PairedAxles,
                    $"stands {stands}{problems}, slept {slept}, woke {woke}, moved, mm, until it slept and after waking, on logs, rocks, bumps and level ground:{places}; at most {jump * 1000f:0} mm/s after waking");
                Object.Destroy(other.gameObject);
                yield return null;
            }
            Object.Destroy(nobody.gameObject);
        }

        /// <summary>One step on gravel and over bumps, each way three times in turn.</summary>
        private static IEnumerator Cost()
        {
            _truck.SetLoad(0f);
            var clock = _truck.gameObject.AddComponent<StepStart>();
            var end = _truck.gameObject.AddComponent<StepEnd>();
            end.start = clock;
            foreach ((string name, Vector3 at) in new[] { ("on gravel", new Vector3(-45f, 0.1f, -20f)), ("over bumps", new Vector3(-20f, 0.1f, 80f)) })
            {
                var took = new float[4];
                var made = new int[4];
                for (int round = 0; round < 4; round++) // the first pays for the compiler and does not count
                    for (int way = 0; way < 4; way++)
                    {
                        Choose(_truck, way);
                        yield return Stand(at, 0f, 1.5f);
                        clock.Clear();
                        for (int i = 0; i < 600; i++) { _truck.Input = new DriverInput { Drive = 0.4f, AllWheelDrive = true, Mode = GearMode.Low }; yield return Next; }
                        clock.Freeze(true);
                        if (round == 0) continue;
                        took[way] = round == 1 ? clock.Mean : Mathf.Min(took[way], clock.Mean);
                        made[way] += clock.Made;
                    }
                string line = "";
                for (int way = 0; way < 4; way++) line += $"{Names[way]} {took[way] * 1000f:0} µs, {made[way]} objects; ";
                _check.Report($"{name} the pair makes no garbage and costs what solid axles cost", made[3] < 8 && took[3] < took[2] * 1.15f, line + "best of three, in the editor");
            }
            Object.Destroy(end);
            Object.Destroy(clock);
        }
    }
}
#endif
