#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Step R2 of the plan for recovery: a second truck that nobody sits in, only here. docs/plans/driverless-truck.md. It rolls and sinks as it must, sleeps and wakes, is winched out of the mud,
    /// and what it costs awake and asleep, on this computer.
    /// </summary>
    internal static class LoneTruckCheck
    {
        private const float X = -50f;

        private static DriveCheck _check;
        private static TruckController _truck, _other;
        private static Rigidbody _body;
        private static LoneTruck _alone;
        private static Winch _winch;
        private static GroundList _grounds;
        private static Transform _nobody;
        private static readonly List<GameObject> Things = new List<GameObject>();

        /// <summary>Time from one physics step to the next within the same picture: a whole step with everything in it.</summary>
        [DefaultExecutionOrder(-32000)]
        private class StepWatch : MonoBehaviour
        {
            public readonly List<float> Cost = new List<float>();
            private readonly Stopwatch _clock = Stopwatch.StartNew();
            private double _last;
            private int _frame = -1;

            private void FixedUpdate()
            {
                double now = _clock.Elapsed.TotalMilliseconds;
                if (Time.frameCount == _frame) Cost.Add((float)(now - _last));
                (_last, _frame) = (now, Time.frameCount);
            }
        }

        public static IEnumerator Run(DriveCheck check)
        {
            _check = check;
            var track = Object.FindFirstObjectByType<TestTrack>();
            _truck = Object.FindFirstObjectByType<TruckController>();
            _winch = _truck.GetComponent<Winch>();
            _grounds = track.grounds.Copy();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            _nobody = new GameObject("Nobody near").transform;
            _nobody.position = new Vector3(0f, 1000f, 0f);
            _truck.MoveTo(new Vector3(X, 0.3f, -20f), 0f);
            Time.timeScale = 5f;
            yield return Drive(0f, 3f);

            _other = VehicleBuilder.Build(track.vehicle.Copy(), track.look, _truck.defaultSurface, new Vector3(X, 1.8f, 30f));
            _body = _other.GetComponent<Rigidbody>();
            _alone = LoneTruck.Leave(_other, _truck.transform);
            yield return null;
            yield return null;
            _other.GetComponent<TruckSetup>().SetLogs(0);
            yield return Stands();
            yield return Rolls();
            yield return Parks();
            yield return Sinks();
            yield return Sleeps();
            yield return LeftAsleep();
            yield return IsPulled(false);
            yield return IsPulled(true);
            yield return Costs();
            Object.Destroy(_other.gameObject);
            Object.Destroy(_nobody.gameObject);
            Clear();
            Time.timeScale = 1f;
        }

        private static IEnumerator Stands()
        {
            yield return Put(new Vector3(X, 0.3f, 30f), 180f, 4f);
            _other.Input = new DriverInput { Drive = 1f }; // nobody hears it
            _other.SteerInput = 1f;
            Vector3 at = _body.position;
            yield return Drive(0f, 3f);
            TruckState s = _other.State;
            float carried = 0f;
            foreach (Wheel w in _other.Wheels) carried += w.Load;
            float weight = _body.mass * Mathx.Gravity;
            _check.Report("a truck without a driver stands on its wheels with its own weight, engine off, in neutral, and takes no commands",
                Mathf.Abs(_body.mass - 9500f) < 1f && Mathf.Abs(carried / weight - 1f) < 0.01f && s.EngineRpm == 0f && s.Mode == GearMode.Neutral && s.Brake == 0f && s.FuelRate == 0f && Vector3.Distance(at, _body.position) < 0.02f && Mathf.Abs(_other.WheelState(0).SteerAngle) < 0.01f,
                $"{carried / 1000f:0.0} of {weight / 1000f:0.0} kN, {s.EngineRpm:0} turns a minute, gear {s.GearLabel}, moved {Vector3.Distance(at, _body.position) * 1000f:0.0} mm");
        }

        /// <summary>Down an even slope: weight along it, less rolling, over the weight and what the wheels have to be turned with.</summary>
        private static IEnumerator Rolls()
        {
            const float slope = 8f, length = 50f;
            Quaternion down = Quaternion.Euler(slope, 0f, 0f);
            Vector3 low = new Vector3(X, 0f, 60f), along = down * Vector3.forward, up = down * Vector3.up;
            Block(low - along * (length * 0.5f) - up * 0.5f, new Vector3(8f, 1f, length), down, "asphalt");
            _other.Restore(low - along * 42f + up * 1.0f, down, new float[0]);
            string problem = _other.SetDown(low - along * 42f, down);
            _body.linearVelocity = Vector3.zero;
            yield return Drive(0f, 1f);
            float before = Vector3.Dot(_body.linearVelocity, along);
            yield return Drive(0f, 3f);
            float gained = (Vector3.Dot(_body.linearVelocity, along) - before) / 3f, steep = slope * Mathf.Deg2Rad;
            Wheel one = _other.Wheels[2];
            float rolling = TyreModel.RollingTorque(_other.tyre, one) / (one.Load * _other.tyre.Radius), turning = 6f * _other.tyre.Inertia / (_other.tyre.Radius * _other.tyre.Radius);
            float speed = _other.Speed, air = 0.5f * 1.2f * _other.dragArea * speed * speed / 3f; // mean over a speed that grows evenly from about nothing
            float worked = (_body.mass * Mathx.Gravity * (Mathf.Sin(steep) - rolling * Mathf.Cos(steep)) - air) / (_body.mass + turning);
            _check.Report("it rolls down a slope by itself, as fast as worked out", problem == null && Mathf.Abs(gained / worked - 1f) < 0.05f && before > 0.3f, $"{gained:0.000} m/s² on {slope:0} degrees, worked out {worked:0.000}; {speed * 3.6f:0} km/h after 4 s{(problem == null ? "" : ", " + problem)}");
            Clear();
        }

        /// <summary>The parking brake is a choice of the test, and off without it. It holds with four of six wheels.</summary>
        private static IEnumerator Parks()
        {
            const float slope = 8f, length = 50f;
            Quaternion down = Quaternion.Euler(slope, 0f, 0f);
            Vector3 low = new Vector3(X, 0f, 60f), along = down * Vector3.forward, up = down * Vector3.up;
            Block(low - along * (length * 0.5f) - up * 0.5f, new Vector3(8f, 1f, length), down, "asphalt");
            bool off = !_other.Parked;
            _other.Restore(low - along * 42f + up * 1.0f, down, new float[0]);
            string problem = _other.SetDown(low - along * 42f, down);
            _other.Parked = true;
            Object.Destroy(_alone); // it would take the brake off again: this one was left without
            yield return Drive(0f, 1f);
            Vector3 at = _body.position;
            yield return Drive(0f, 10f);
            float moved = Vector3.Distance(at, _body.position);
            _other.Parked = false;
            yield return Drive(0f, 3f);
            float rolled = Vector3.Distance(at, _body.position);
            foreach (WinchAnchor hook in _other.GetComponentsInChildren<WinchAnchor>()) Object.Destroy(hook.gameObject);
            yield return null;
            _alone = LoneTruck.Leave(_other, _truck.transform);
            _check.Report("with its parking brake it stands on that slope, and without it it rolls", off && problem == null && moved < 0.01f && rolled > 2f, $"{moved * 1000f:0.0} mm in 10 s, then {rolled:0.0} m in 3 s{(problem == null ? "" : ", " + problem)}");
            Clear();
        }

        private static IEnumerator Sinks()
        {
            Block(new Vector3(X, -0.4f, 30f), new Vector3(8f, 1f, 14f), Quaternion.identity, "deep-mud");
            yield return Put(new Vector3(X, 0.4f, 30f), 180f, 8f);
            float its = Deepest(_other);
            yield return Put(new Vector3(X, 0.3f, 60f), 180f, 1f);
            _truck.MoveTo(new Vector3(X, 0.4f, 30f), 180f);
            yield return Drive(0f, 8f);
            float ours = Deepest(_truck);
            _truck.MoveTo(new Vector3(X, 0.3f, -10f), 0f); // 70 m from it: well on this side of where it may sleep
            yield return Drive(0f, 3f);
            _check.Report("it sinks into mud as deep as the same truck with a driver", its > 0.1f && Mathf.Abs(its - ours) < 0.01f, $"{its * 100f:0.0} and {ours * 100f:0.0} cm");
            Clear();
        }

        private static float Deepest(TruckController truck)
        {
            float sink = 0f;
            foreach (Wheel w in truck.Wheels) sink = Mathf.Max(sink, w.Sink);
            return sink;
        }

        private static IEnumerator Sleeps()
        {
            LoneTruck old = _alone;
            Object.Destroy(old);
            foreach (WinchAnchor hook in _other.GetComponentsInChildren<WinchAnchor>()) Object.Destroy(hook.gameObject);
            yield return null;
            var walker = new GameObject("Walker").transform; // stands for the player, so that each way to wake it is tried alone
            Things.Add(walker.gameObject);
            walker.position = _nobody.position;
            Block(new Vector3(X, -0.4f, 30f), new Vector3(8f, 1f, 14f), Quaternion.identity, "mud");
            _alone = LoneTruck.Leave(_other, walker);
            yield return Put(new Vector3(X, 0.4f, 30f), 180f, 1f);
            float waited = 1f;
            while (!_alone.Asleep && waited < 40f) { yield return Drive(0f, 0.5f); waited += 0.5f; }
            bool slept = _alone.Asleep && !_other.enabled;
            Vector3 at = _body.position;
            Quaternion turned = _body.rotation;
            yield return Drive(0f, 60f);
            bool still = _alone.Asleep && _body.position == at && _body.rotation == turned;

            // Somebody comes near.
            walker.position = _body.position + Vector3.right * (LoneTruck.Wakes + 1f);
            yield return Drive(0f, 0.5f);
            bool notYet = _alone.Asleep;
            walker.position = _body.position + Vector3.right * (LoneTruck.Wakes - 1f);
            bool woke = false;
            float jump = 0f;
            for (int i = 0; i < 300; i++)
            {
                yield return Drive(0f, 0.01f);
                if (i == 1) woke = !_alone.Asleep && _other.enabled;
                jump = Mathf.Max(jump, _body.linearVelocity.magnitude);
            }
            float moved = Vector3.Distance(_body.position, at);
            walker.position = _body.position + Vector3.right * (LoneTruck.Sleeps - 5f);
            yield return Drive(0f, 5f);
            bool between = !_alone.Asleep;
            walker.position = _body.position + Vector3.right * (LoneTruck.Sleeps + 1f);
            yield return Drive(0f, 0.03f);
            bool atOnce = _alone.Asleep; // it stood still all the time
            _check.Report("far away and at rest it sleeps and does not move at all; when somebody comes near it wakes and stands as it stood", slept && still && notYet && woke && between && atOnce && jump < 0.02f && moved < 0.003f,
                $"asleep after {waited:0.0} s, still for 60 s {still}, awake at {LoneTruck.Wakes - 1f:0} m {woke}, then up to {jump * 1000f:0.0} mm/s and {moved * 1000f:0.00} mm; stays awake in between {between}, asleep at once at {LoneTruck.Sleeps + 1f:0} m {atOnce}");

            // Something runs into it: 1 t at 4 m/s.
            walker.position = _nobody.position;
            for (int i = 0; i < 40 && !_alone.Asleep; i++) yield return Drive(0f, 0.5f);
            bool again = _alone.Asleep;
            var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Things.Add(stone);
            stone.transform.position = _body.position + new Vector3(4f, 0.9f, 0f);
            var falls = stone.AddComponent<Rigidbody>();
            falls.mass = 1000f;
            falls.useGravity = false;
            falls.linearVelocity = Vector3.left * 4f;
            at = _body.position;
            float push = 0f;
            for (int i = 0; i < 200; i++) { yield return Drive(0f, 0.01f); push = Mathf.Max(push, -_body.linearVelocity.x); }
            _check.Report("touched, it wakes and gives way as its weight says", again && !_alone.Asleep && push > 0.05f && push < 1f, $"asleep before {again}, now awake {!_alone.Asleep}, pushed to {push:0.00} m/s by 1 t at 4 m/s, at most {4f * 2f * 1000f / (1000f + _body.mass):0.00} without wheels and ground");
            Object.Destroy(stone);
            yield return null;

            // A winch pulls it, from near, while the walker is far.
            for (int i = 0; i < 40 && !_alone.Asleep; i++) yield return Drive(0f, 0.5f);
            again = _alone.Asleep;
            _truck.MoveTo(new Vector3(X, 0.3f, 5f), 0f);
            yield return Drive(0f, 3f);
            again &= _alone.Asleep;
            bool hooked = Hook();
            yield return Drive(1f, 2f);
            _check.Report("pulled by a winch, it wakes", again && hooked && !_alone.Asleep && _winch.Moves, $"asleep before {again}, now awake {!_alone.Asleep}, {_winch.Tension / 1000f:0} kN");
            _winch.Unhook();
            Clear();
            yield return null;
        }

        /// <summary>One takes over a truck that another let sleep: it is awake, and set down elsewhere it has its springs from the first step on.</summary>
        private static IEnumerator LeftAsleep()
        {
            Object.Destroy(_alone);
            foreach (WinchAnchor hook in _other.GetComponentsInChildren<WinchAnchor>()) Object.Destroy(hook.gameObject);
            yield return null;
            _alone = LoneTruck.Leave(_other, _nobody);
            yield return Put(new Vector3(X, 0.3f, 60f), 180f, 1f);
            for (int i = 0; i < 40 && !_alone.Asleep; i++) yield return Drive(0f, 0.5f);
            bool slept = _alone.Asleep && !_other.enabled;
            Object.Destroy(_alone);
            foreach (WinchAnchor hook in _other.GetComponentsInChildren<WinchAnchor>()) Object.Destroy(hook.gameObject);
            yield return null;
            _alone = LoneTruck.Leave(_other, _truck.transform);
            bool awake = _other.enabled && !_alone.Asleep;
            _winch.Unhook();
            // Twice the same drop: taken over asleep, and awake all the time.
            var up = new float[2];
            var lowest = new[] { float.MaxValue, float.MaxValue };
            for (int k = 0; k < 2; k++)
            {
                _other.MoveTo(new Vector3(X, 0.3f, 50f), 180f);
                for (int i = 0; i < 400; i++)
                {
                    yield return Drive(0f, 0.01f);
                    up[k] = Mathf.Max(up[k], _body.linearVelocity.y);
                    lowest[k] = Mathf.Min(lowest[k], _body.position.y);
                }
            }
            _check.Report("left by one while it slept and taken over by another, it is awake and comes down on its springs like one that never slept", slept && awake && Mathf.Abs(up[0] - up[1]) < 0.01f && Mathf.Abs(lowest[0] - lowest[1]) < 0.001f,
                $"slept {slept}, awake {awake}, up again with {up[0]:0.000} and {up[1]:0.000} m/s at most, lowest {(_body.position.y - lowest[0]) * 100f:0.00} and {(_body.position.y - lowest[1]) * 100f:0.00} cm below where it stands");
        }

        /// <summary>
        /// m. The drum stops with <c>All</c> of cable left, the shortest its winch allows, and slows down for the last 2 m. What it pulls runs ahead of it there, with open brakes for as long as no more
        /// than 0.35 hang loose and it comes no faster than 1.8 m/s (CableBetween). Then the parking brake closes: on two of three axles, on gravel, that takes 1.8 * 1.8 / (2 * 3.5) = 0.46 m. So it
        /// may stop nearer than <c>All</c> by both together. Seen: 0.17 m loose, 0.05 to stop from 0.55 m/s, 2.31 left.
        /// </summary>
        private const float All = 2.5f, Stops = 0.35f + 0.46f;

        /// <summary>m that has to stay between the two bodies at any time, also without a brake: the hooks and what is drawn in front of the bumpers need some of it. Judgement.</summary>
        private const float Apart = 0.5f;

        /// <summary>From the boxes of one to those of the other, m: from each corner to the nearest place of the other's boxes.</summary>
        private static float Between(TruckController a, TruckController b) => Mathf.Min(Corners(a, b), Corners(b, a));

        private static float Corners(TruckController from, TruckController to)
        {
            float least = float.MaxValue;
            BoxCollider[] others = to.GetComponents<BoxCollider>();
            foreach (BoxCollider box in from.GetComponents<BoxCollider>())
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = box.transform.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    foreach (BoxCollider other in others) least = Mathf.Min(least, Vector3.Distance(corner, other.ClosestPoint(corner)));
                }
            return least;
        }

        /// <summary>Out of deep mud, by a truck of the same weight.</summary>
        private static IEnumerator IsPulled(bool parks)
        {
            Object.Destroy(_alone);
            foreach (WinchAnchor hook in _other.GetComponentsInChildren<WinchAnchor>()) Object.Destroy(hook.gameObject);
            yield return null;
            _alone = LoneTruck.Leave(_other, _truck.transform, parks);
            Block(new Vector3(X, -0.4f, 30f), new Vector3(10f, 1f, 16f), Quaternion.identity, "deep-mud");
            _truck.MoveTo(new Vector3(X, 0.3f, 0f), 0f);
            yield return Put(new Vector3(X, 0.4f, 30f), 180f, 8f);
            _winch.Search();
            string offered = "";
            foreach (WinchAnchor anchor in _winch.InReach) if (anchor.carrier == _body) offered += $"{anchor.transform.localPosition.x:0.00} {anchor.transform.localPosition.z:0.0}, ";
            Vector3 mine = _truck.transform.position, its = _body.position;
            bool hooked = Hook();
            float most = 0f, tilt = 0f, gap = float.MaxValue, came = 0f, end = -1f;
            for (int i = 0; i < 3000; i++)
            {
                yield return Drive(1f, 0.01f);
                most = Mathf.Max(most, _winch.Tension);
                tilt = Mathf.Max(tilt, Vector3.Angle(_other.transform.up, Vector3.up));
                gap = Mathf.Min(gap, Between(_truck, _other));
                if (end < 0f && _winch.Length <= All) end = Vector3.Dot(_body.linearVelocity, (_winch.PullPoint - _winch.HookPoint).normalized);
                if (i == 600 && !parks) { _winch.DrawCable(); _check.TakePicture("lone-1-out-of-the-mud", new Vector3(X - 11f, 4f, 13f), new Vector3(X, 1f, 14f)); }
            }
            came = its.z - _body.position.z;
            float slid = Vector3.Distance(mine, _truck.transform.position), left = Vector3.Distance(_winch.PullPoint, _winch.HookPoint);
            _winch.Unhook();
            yield return Drive(0f, 0.1f); // the brake closes in the step after that
            _check.Report(parks ? "and with its parking brake it comes as well, and stops in front of the winch" : "the winch pulls it out of deep mud", offered.Length > 0 && hooked && came > 10f && tilt < 15f && gap > Apart && (!parks || left > All - Stops && _other.State.Handbrake), $"came {came:0.0} m, own truck {slid * 100f:0} cm, up to {most / 1000f:0} kN, leaned up to {tilt:0.0} degrees, {left:0.00} m left; {end:0.00} m/s when the cable was all in, never nearer than {gap:0.00} m body to body; hooks offered: {offered}");
            Clear();
        }

        /// <summary>The same truck driving in circles, with nobody else, with one that sleeps and one that is awake. In turns, so that what else the computer does falls on all.</summary>
        private static IEnumerator Costs()
        {
            var watch = new GameObject("Step watch").AddComponent<StepWatch>();
            var names = new[] { "alone", "second asleep", "second awake" };
            var all = new[] { new List<float>(), new List<float>(), new List<float>() };
            Object.Destroy(_alone);
            yield return null;
            _other.WakeUp();
            yield return Put(new Vector3(X, 0.3f, 80f), 180f, 4f);
            var effects = _other.GetComponent<WheelEffects>();
            bool slept = true;
            Time.timeScale = 10f;
            for (int round = 0; round < 5; round++)
                for (int k = 0; k < 3; k++)
                {
                    _other.gameObject.SetActive(k != 0);
                    if (effects != null) effects.enabled = k == 2;
                    if (k == 1) _other.FallAsleep();
                    if (k == 2) _other.WakeUp();
                    _truck.MoveTo(new Vector3(X, 0.3f, -20f), 0f);
                    yield return Circle(3f);
                    watch.Cost.Clear();
                    yield return Circle(8f);
                    all[k].AddRange(watch.Cost);
                    if (k == 1) slept &= _body.IsSleeping() && !_other.enabled;
                }
            var half = new float[3];
            string told = "";
            for (int k = 0; k < 3; k++)
            {
                all[k].Sort();
                half[k] = all[k].Count > 0 ? all[k][all[k].Count / 2] : 0f;
                told += $"{names[k]} {half[k]:0.000} ms (95 % within {(all[k].Count > 0 ? all[k][(int)(all[k].Count * 0.95f)] : 0f):0.000}, {all[k].Count} steps); ";
            }
            Object.Destroy(watch.gameObject);
            _check.Report("what a second truck costs was seen, on this computer and not on a phone", slept && all[0].Count > 500 && all[1].Count > 500 && all[2].Count > 500 && half[2] > half[0] && half[1] < half[2],
                $"{told}awake {half[2] - half[0]:0.000} ms more in each step, asleep {half[1] - half[0]:0.000}");
        }

        private static IEnumerator Circle(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                _truck.Input = new DriverInput { Drive = 0.4f };
                _truck.SteerInput = 1f;
                yield return Next;
            }
        }

        private static bool Hook()
        {
            foreach (WinchAnchor anchor in WinchAnchor.Moving)
                if (anchor.carrier == _body && Vector3.Dot(anchor.transform.forward, _winch.PullPoint - anchor.transform.position) > 0f) return _winch.Hook(anchor) && _winch.Moves;
            return false;
        }

        private static IEnumerator Put(Vector3 at, float yaw, float seconds)
        {
            _winch.Unhook();
            _other.MoveTo(at, yaw);
            yield return Drive(0f, seconds);
        }

        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();

        /// <summary>The player's truck stands; only the winch works, or nothing.</summary>
        private static IEnumerator Drive(float reel, float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 100f); i++)
            {
                _winch.Reel = reel;
                _truck.SteerInput = 0f;
                _truck.Input = _winch.Assist(new DriverInput { Handbrake = !_winch.Hooked });
                yield return Next;
            }
        }

        private static void Block(Vector3 at, Vector3 size, Quaternion turn, string ground)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetPositionAndRotation(at, turn);
            block.transform.localScale = size;
            block.AddComponent<SurfaceZone>().surface = _grounds.Get(ground);
            Things.Add(block);
        }

        private static void Clear()
        {
            foreach (GameObject thing in Things) if (thing != null) { thing.SetActive(false); Object.Destroy(thing); }
            Things.Clear();
        }
    }
}
#endif
