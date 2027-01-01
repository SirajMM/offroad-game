#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Offroad
{
    /// <summary>
    /// Measures how physics steps and pictures go together. It only measures: whatever it changes about time holds for this run
    /// of the test alone. Parts: "timing" slow frames and slow steps, "steps" how results depend on the length of a step,
    /// "resume" what happens around leaving the app and coming back.
    /// </summary>
    [DefaultExecutionOrder(-32000)]
    internal class TimingCheck : MonoBehaviour
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private TruckController _truck;
        private Rigidbody _body;
        private int _steps;
        private double _last;
        private float _load, _frameLoad;
        private readonly List<float> _cost = new List<float>();
        private Action<string> _note;
        private SaveCheck _life;
        private FrameMeter _meter;

        private double Ms => _clock.Elapsed.TotalMilliseconds;

        private void FixedUpdate()
        {
            double now = Ms;
            if (_steps > 0 && _load == 0f) _cost.Add((float)(now - _last)); // from one step to the next in the same frame: a whole step
            _last = now;
            _steps++;
            Burn(_load);
        }

        private void Update() => Burn(_frameLoad);

        private void Burn(float ms) { for (double until = Ms + ms; ms > 0f && Ms < until;) { } }

        public static IEnumerator Run(DriveCheck check, string part, SaveCheck life)
        {
            var t = new GameObject("Timing check").AddComponent<TimingCheck>();
            t._truck = PlayersTruck.Find();
            t._body = t._truck.GetComponent<Rigidbody>();
            while (!WarmUp.Done) yield return null;
            if (part == "resume")
            {
                DontDestroyOnLoad(t.gameObject);
                t._life = life;
                yield return life.Life();
                t._truck = PlayersTruck.Find();
                t._body = t._truck.GetComponent<Rigidbody>();
                yield return t.Resume();
                yield break;
            }
            FindFirstObjectByType<TruckInput>().enabled = false;
            yield return part == "steps" ? t.Lengths(check) : t.Slow(check);
        }

        private struct Seen { public int Frames, Steps, Most; public float Longest, Speed; public double Real; }

        private IEnumerator Watch(double seconds, Action<Seen> done)
        {
            var seen = new Seen();
            double real = Time.realtimeSinceStartupAsDouble, game = Time.timeAsDouble;
            while (Time.realtimeSinceStartupAsDouble - real < seconds)
            {
                _steps = 0;
                double a = Ms;
                yield return null;
                seen.Longest = Mathf.Max(seen.Longest, (float)(Ms - a));
                seen.Most = Math.Max(seen.Most, _steps);
                seen.Steps += _steps;
                seen.Frames++;
            }
            seen.Real = Time.realtimeSinceStartupAsDouble - real;
            seen.Speed = (float)((Time.timeAsDouble - game) / seen.Real);
            done(seen);
        }

        private static float At(List<float> sorted, float share) => sorted.Count == 0 ? 0f : sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * share))];

        // Two rules hold on every machine, however slow: no picture has more steps than fit into the limit, and as long as every picture
        // is shorter than the limit no game time is lost. How long steps and pictures take is measured only.
        private IEnumerator Slow(DriveCheck check)
        {
            const float lost = 0.05f; // a stretch begins and ends in the middle of a picture
            float limit = Time.maximumDeltaTime;
            Seen s = default;
            _truck.MoveTo(new Vector3(-60f, 0f, -40f), 0f);
            yield return new WaitForSeconds(2f);
            _truck.Input = new DriverInput { Drive = 0.4f };
            _truck.SteerInput = 0.5f;
            _cost.Clear();
            yield return Watch(8.0, x => s = x);
            _cost.Sort();
            Debug.Log($"DRIVECHECK timing now: limit {limit:0.000} s, step {Time.fixedDeltaTime:0.000} s, {s.Frames / s.Real:0} frames a second, {(float)s.Steps / s.Frames:0.00} steps a frame, at most {s.Most}; one step {At(_cost, 0.5f):0.00} ms, 95 % within {At(_cost, 0.95f):0.00}, worst {At(_cost, 1f):0.00} ({_cost.Count} seen); longest frame {s.Longest:0.0} ms, game speed {s.Speed * 100f:0} %");
            float one = At(_cost, 0.5f);
            check.Report("100 steps a second, and their cost was seen", Mathf.Approximately(Time.fixedDeltaTime, 0.01f) && _cost.Count > 100, $"{Time.fixedDeltaTime * 1000f:0.0} ms a step, {_cost.Count} seen");
            check.Report("game time runs as fast as real time", s.Longest >= limit * 1000f || Mathf.Abs(s.Speed - 1f) < lost, $"{s.Speed * 100f:0.0} %, longest frame {s.Longest:0} ms");
            foreach (float most in new[] { limit, 0.2f, 0.1f, 0.05f })
            {
                Time.maximumDeltaTime = most;
                int fit = Mathf.RoundToInt(most / Time.fixedDeltaTime) + 1, steps = 0, whole = 0; // one more: what was left from the picture before
                float slowest = 1f;
                yield return Watch(0.5, _ => { });
                double game = Time.timeAsDouble, real = Time.realtimeSinceStartupAsDouble;
                Thread.Sleep(400);
                yield return Watch(0.25, x => s = x);
                steps = s.Most;
                string line = $"DRIVECHECK timing limit {most:0.000}: after a 400 ms stop at most {s.Most} steps in a frame, about {s.Most * one:0.0} ms of work, longest frame {s.Longest:0} ms, game time {(Time.timeAsDouble - game) * 1000:0} of {(Time.realtimeSinceStartupAsDouble - real) * 1000:0} ms";
                foreach (float slow in new[] { 45f, 120f, 250f }) // a picture that takes this much longer
                {
                    _frameLoad = slow;
                    yield return Watch(0.4, _ => { });
                    yield return Watch(1.6, x => s = x);
                    steps = Math.Max(steps, s.Most);
                    if (s.Longest < most * 1000f) { whole++; slowest = Mathf.Min(slowest, s.Speed); }
                    line += $"; at {s.Frames / s.Real:0} fps {(float)s.Steps / s.Frames:0.0} steps a frame, speed {s.Speed * 100f:0} %";
                }
                _frameLoad = 0f;
                yield return Watch(0.4, _ => { });
                _load = 12f; // steps dearer than the time they stand for
                yield return Watch(0.8, _ => { });
                yield return Watch(1.6, x => s = x);
                _load = 0f;
                steps = Math.Max(steps, s.Most);
                Debug.Log(line + $"; with steps 12 ms dearer {s.Real * 1000 / s.Frames:0} ms a frame, {(float)s.Steps / s.Frames:0.0} steps, speed {s.Speed * 100f:0} %");
                check.Report($"with a limit of {most:0.000} s no picture has more steps than fit into it", steps > 1 && steps <= fit, $"{steps} of at most {fit}");
                check.Report($"with a limit of {most:0.000} s shorter pictures lose no game time", slowest > 1f - lost, $"{whole} of 3 speeds were shorter, slowest {slowest * 100f:0.0} %");
                yield return Watch(0.8, _ => { });
            }
            Time.maximumDeltaTime = limit;
        }

        // The same drives with steps of different length, all counted in game time.
        private IEnumerator Lengths(DriveCheck check)
        {
            float step = Time.fixedDeltaTime, limit = Time.maximumDeltaTime;
            var all = new List<(string Name, Dictionary<string, float> Values)>();
            DontDestroyOnLoad(gameObject);
            DontDestroyOnLoad(check.gameObject);
            foreach (var (length, most, stops) in new[] { (step, limit, false), (step, 0.1f, true), (0.005f, limit, false), (1f / 80f, limit, false), (0.02f, limit, false) })
            {
                // The same smooth ground for everyone. The scene sets its own step when it starts, so ours comes after.
                Time.timeScale = 0f;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                yield return null;
                _truck = PlayersTruck.Find();
                _body = _truck.GetComponent<Rigidbody>();
                FindFirstObjectByType<TruckInput>().enabled = false;
                Time.fixedDeltaTime = length;
                Time.maximumDeltaTime = most;
                Time.timeScale = 8f;
                var values = new Dictionary<string, float>();
                yield return Drives(values, stops);
                all.Add(($"{length * 1000f:0.0} ms{(stops ? ", limit 0.1 s, with stops" : "")}", values));
            }
            Time.fixedDeltaTime = step;
            Time.maximumDeltaTime = limit;
            yield return PutDown(check);
            Time.timeScale = 1f;
            foreach (string key in all[0].Values.Keys)
            {
                string line = $"DRIVECHECK steps {key}:";
                foreach (var (name, values) in all) line += $" {name} {values[key]:0.000};";
                Debug.Log(line);
            }
            bool same = true;
            foreach (string key in all[0].Values.Keys) same &= Mathf.Abs(all[0].Values[key] - all[1].Values[key]) <= Mathf.Max(1e-4f, Mathf.Abs(all[0].Values[key]) * 1e-4f);
            check.Report("the limit and slow frames change no result", same, "same steps, same drive");
        }

        /// <summary>
        /// Set down between two steps of the same picture, the truck falls: in the first step no wheel may be found where it stood before. That threw it up,
        /// or did not, as pictures and steps happened to lie.
        /// </summary>
        private IEnumerator PutDown(DriveCheck check)
        {
            const int times = 20;
            int same = 0, thrown = 0;
            float most = 0f;
            for (int i = 0; i < times; i++)
            {
                _truck.MoveTo(new Vector3(-60f, 0.3f, -40f), 0f);
                yield return For(2f + i * 0.01f, new DriverInput { Handbrake = true }, false);
                _truck.Recover();
                int picture = Time.frameCount;
                yield return new WaitForFixedUpdate();
                if (Time.frameCount == picture) same++;
                float load = 0f;
                foreach (Wheel wheel in _truck.Wheels) load = Mathf.Max(load, wheel.Load);
                if (load > 0f) thrown++;
                most = Mathf.Max(most, load);
            }
            check.Report("set down between two steps the truck falls and is not thrown up", thrown == 0 && same >= times / 2, $"{thrown} of {times} thrown, up to {most / 1000f:0.0} kN on a wheel; {same} within one picture");
        }

        private IEnumerator For(float seconds, DriverInput input, bool stops, Action each = null, float steer = 0f)
        {
            int count = Mathf.RoundToInt(seconds / Time.fixedDeltaTime);
            var wait = new WaitForFixedUpdate();
            for (int i = 0; i < count; i++)
            {
                _truck.Input = input;
                _truck.SteerInput = steer;
                if (stops && i % 97 == 50) Thread.Sleep(60);
                yield return wait;
                each?.Invoke();
            }
        }

        private IEnumerator Drives(Dictionary<string, float> v, bool stops)
        {
            var setup = _truck.GetComponent<TruckSetup>();
            var winch = _truck.GetComponent<Winch>();
            var run = FindFirstObjectByType<DeliveryRun>();
            setup.Use(SuspensionPreset.All[0]);
            var hold = new DriverInput { Handbrake = true };
            IEnumerator Place(float x, float z)
            {
                winch.Unhook();
                _truck.transform.SetPositionAndRotation(new Vector3(x, 0.3f, z), Quaternion.identity);
                Physics.SyncTransforms();
                _truck.Recover();
                run.Moved();
                yield return For(3f, hold, stops);
            }

            // Suspension and stability: dropped from 0.3 m.
            yield return Place(-60f, -40f);
            _truck.transform.position = _body.position += Vector3.up * 0.3f; // both, or a step within this picture still finds the wheels where they stood
            float push = 0f, low = 9f;
            yield return For(3f, hold, stops, () => { for (int i = 0; i < 6; i++) push = Mathf.Max(push, _truck.Compression(i)); low = Mathf.Min(low, _body.position.y); });
            v["drop: most spring used, share"] = push;
            v["drop: height at rest, m"] = _body.position.y;
            v["at rest: load on a wheel, kN"] = _truck.Wheels[0].Load / 1000f;

            // Engine, gears and grip on gravel, then braking.
            float to30 = 0f, slip = 0f, clock = 0f, rpm = 0f;
            float dt = Time.fixedDeltaTime;
            yield return For(10f, new DriverInput { Drive = 1f }, stops, () => { clock += dt; if (to30 == 0f && _truck.Speed > 30f / 3.6f) to30 = clock; slip = Mathf.Max(slip, _truck.Wheels[4].SlipSpeed); rpm += _truck.Powertrain.Rpm * dt / 10f; });
            v["gravel: seconds to 30 km/h"] = to30;
            v["gravel: speed after 10 s, km/h"] = _truck.Speed * 3.6f;
            v["gravel: most wheel slip, m/s"] = slip;
            v["gravel: engine, mean rpm"] = rpm;
            Vector3 from = _body.position;
            float fast = _truck.Speed, stopped = 0f;
            yield return For(5f, new DriverInput { Drive = -1f }, stops, () => { if (stopped == 0f && _truck.Speed < 0.5f) stopped = Vector3.Distance(from, _body.position); });
            v["gravel: stops within, m, for v² / 2g"] = stopped / (fast * fast / 19.62f);

            // Standing on 25 degrees, and up the hill.
            yield return Place(34f, 16f);
            yield return For(5f, new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, stops);
            yield return For(1.5f, hold, stops);
            v["hill: way after 5 s, m"] = _body.position.z - 16f;
            from = _body.position;
            yield return For(4f, hold, stops);
            v["hill: creeps in 4 s, cm"] = Vector3.Distance(from, _body.position) * 100f;

            // Mud: way, depth, slip.
            yield return Place(3.5f, 4f);
            float deep = 0f;
            slip = 0f;
            int n = 0;
            yield return For(9f, new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true }, stops, () => { foreach (Wheel w in _truck.Wheels) { deep = Mathf.Max(deep, w.Sink); slip += w.SlipSpeed; n++; } });
            v["mud: way in 9 s, m"] = _body.position.z - 4f;
            v["mud: deepest wheel, cm"] = deep * 100f;
            v["mud: mean wheel slip, m/s"] = slip / n;

            // Winch up 35 degrees.
            yield return Place(48f, 13f);
            yield return For(4f, new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, stops);
            winch.Hook(GameObject.Find("Winch post").GetComponent<WinchAnchor>());
            winch.Reel = 1f;
            float pull = 0f, height = _body.position.y;
            int reel = Mathf.RoundToInt(10f / dt);
            var wait = new WaitForFixedUpdate();
            for (int i = 0; i < reel; i++) { _truck.SteerInput = 0f; _truck.Input = winch.Assist(default); if (stops && i % 97 == 50) Thread.Sleep(60); yield return wait; pull += winch.Tension / reel; }
            v["winch: climbs in 10 s, m"] = _body.position.y - height;
            v["winch: mean pull, kN"] = pull / 1000f;
            winch.Reel = 0f;
            yield return For(3f, default, stops);
            v["winch: holds with, kN"] = winch.Tension / 1000f;
            winch.Unhook();

            // Cargo over the logs, fast enough to hurt.
            Job job = run.jobs.All[0];
            _truck.MoveTo(new Vector3(job.From.X, 0f, job.From.Z), 90f);
            run.Take(job);
            run.Moved();
            yield return For(3f, hold, stops);
            run.Handle();
            yield return For(4.5f, hold, stops);
            yield return Place(-20f, -20f);
            float tilt = 0f;
            yield return For(12f, new DriverInput { Drive = 1f, AllWheelDrive = true }, stops, () => tilt = Mathf.Max(tilt, Vector3.Angle(Vector3.up, _body.rotation * Vector3.up)));
            v["logs: cargo whole, %"] = run.Delivery.State != null ? run.Delivery.State.Condition * 100f : 0f;
            v["logs: way in 12 s, m"] = _body.position.z + 20f;
            v["logs: most tilt, degrees"] = tilt;
            run.GiveUp();
            run.Delivery.Dismiss();
        }

        private float _until;
        private int _frame;

        private void OnApplicationPause(bool paused)
        {
            if (_note == null) return;
            if (paused) _life.Paused();
            Say($"pause {paused}, resolution {PhoneQuality.Scale:0.00}, {_life.Saves}");
            if (paused) _meter.Tell("before leaving");
            else { _life.Back(); _meter.Restart(); _told = 0; }
        }

        // Frames in three stretches after coming back: at once, soon, and when everything is calm again.
        private static readonly int[] Stretches = { 60, 300, 900 };
        private int _told = 3;

        private void OnApplicationFocus(bool focused) { Say($"focus {focused}"); if (focused) { _until = Time.unscaledTime + 40f; _frame = 0; } }
        private void Say(string what) { if (_note != null) _note(what); }

        /// <summary>Plays normally and writes down the frames after coming back. Someone, or a script, has to press Home.</summary>
        private IEnumerator Resume()
        {
            _note = what => Debug.Log($"DRIVECHECK resume {Time.realtimeSinceStartup:0.00} s: {what}");
            _meter = FrameMeter.Begin();
            _note("ready");
            float scale = PhoneQuality.Scale;
            int late = 0;
            Vector3 at = _body.position;
            while (true)
            {
                _steps = 0;
                yield return null;
                float ms = Time.unscaledDeltaTime * 1000f;
                if (PhoneQuality.Scale != scale) _note($"resolution {scale:0.00} to {PhoneQuality.Scale:0.00}");
                scale = PhoneQuality.Scale;
                if (_told < 3 && _meter.Times.Count >= Stretches[_told] - (_told == 0 ? 0 : Stretches[_told - 1])) { _meter.Tell($"back, up to frame {Stretches[_told]}"); _told++; }
                if (_until <= 0f || Time.unscaledTime > _until) { at = _body.position; continue; }
                _frame++;
                if (ms > 1300f / Application.targetFrameRate) { late++; _note($"frame {_frame} after coming back: {ms:0} ms, {_steps} steps, game time {Time.deltaTime * 1000f:0} ms, late so far {late}"); }
                if (_frame == 60) { _note($"after 60 frames the truck has moved {(_body.position - at).magnitude * 100f:0.00} cm"); late = 0; }
            }
        }
    }
}
#endif
