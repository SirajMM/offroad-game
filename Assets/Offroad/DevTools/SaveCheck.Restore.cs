#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>Restarts of a parked truck: how exactly it comes back, and what happens when truck or ground have changed since.</summary>
    internal partial class SaveCheck
    {
        // For a truck that cannot come back as it was. Cargo is lashed for 0.5 g to the side (CargoState), so less than that breaks
        // nothing. The speeds are those of a drop of 5 cm. Set by judgement.
        private const float ChangedPush = 0.5f, ChangedRise = 0.3f, ChangedFall = 1.0f;

        private int _case;
        private float _rolled; // m, from where the test put it to where it came to rest

        private struct Pose
        {
            public Vector3 Place, Centre;
            public Quaternion Turn;
            public float[] Spring, Load, Sink, Stretch;
            public float Mass, Pull;
        }

        private Pose Now() => Of(_truck, _body, _winch.Tension);

        private static Pose Of(TruckController truck, Rigidbody body, float pull)
        {
            int count = truck.Wheels.Count;
            var pose = new Pose { Place = body.position, Turn = body.rotation, Mass = body.mass, Centre = body.centerOfMass, Pull = pull, Spring = new float[count], Load = new float[count], Sink = new float[count], Stretch = new float[count * 3] };
            for (int i = 0; i < count; i++)
            {
                Wheel w = truck.Wheels[i];
                pose.Spring[i] = truck.Compression(i) * truck.suspension.Travel;
                pose.Load[i] = w.Load;
                pose.Sink[i] = w.Sink;
                (pose.Stretch[i * 3], pose.Stretch[i * 3 + 1], pose.Stretch[i * 3 + 2]) = w.Stretch;
            }
            return pose;
        }

        private static float Largest(float[] a, float[] b) { float most = 0f; for (int i = 0; i < a.Length; i++) most = Mathf.Max(most, Mathf.Abs(a[i] - b[i])); return most; }

        /// <summary>Unity's Quaternion.Angle gives 0 for everything below about 0.16 degrees; this one does not.</summary>
        private static float Angle(Quaternion a, Quaternion b)
        {
            Quaternion d = Quaternion.Inverse(a) * b;
            return 2f * Mathf.Asin(Mathf.Min(1f, Mathf.Sqrt(d.x * d.x + d.y * d.y + d.z * d.z))) * Mathf.Rad2Deg;
        }

        /// <summary>The largest differences from a pose, over all physics steps of three seconds.</summary>
        private class Watched
        {
            public float Move, Turn, Push, First = -1f, Load, Spring, Sink, Stretch, Pull, Rise, Fall, Speed;
            private Vector3 _speed;

            public void See(Pose from, Pose now, Rigidbody body)
            {
                Vector3 v = body.linearVelocity;
                Move = Mathf.Max(Move, (now.Place - from.Place).magnitude);
                Turn = Mathf.Max(Turn, Angle(now.Turn, from.Turn));
                Push = Mathf.Max(Push, (v - _speed).magnitude / Time.fixedDeltaTime / Mathx.Gravity);
                if (First < 0f) First = Push;
                _speed = v;
                Load = Mathf.Max(Load, Largest(now.Load, from.Load));
                Spring = Mathf.Max(Spring, Largest(now.Spring, from.Spring));
                Sink = Mathf.Max(Sink, Largest(now.Sink, from.Sink));
                Stretch = Mathf.Max(Stretch, Largest(now.Stretch, from.Stretch));
                Pull = Mathf.Max(Pull, Mathf.Abs(now.Pull - from.Pull));
                Rise = Mathf.Max(Rise, v.y);
                Fall = Mathf.Max(Fall, -v.y);
                Speed = Mathf.Max(Speed, v.magnitude);
            }

            public override string ToString() => $"{Move * 1000f:0.000} mm, {Turn:0.0000} degrees, jolt {Push:0.0000} g, wheel load {Load:0.0} N, springs {Spring * 1000f:0.000} mm, depth {Sink * 1000f:0.000} mm, tyres {Stretch * 1000f:0.000} mm";
        }

        private IEnumerator Watch(Pose from, Watched seen, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) { yield return step; seen.See(from, Now(), _body); }
        }

        private int Down() { int down = 0; foreach (Wheel w in _truck.Wheels) if (w.Grounded) down++; return down; }

        /// <summary>
        /// Watches the parked truck for three seconds without a restart, saves, starts again and watches it for three seconds from the
        /// first physics step. What the first watch shows is the truck's own trembling; only what goes beyond it comes from the restart.
        /// </summary>
        private IEnumerator Same(string where)
        {
            // Something else each time in everything that is not physics.
            _case++;
            _run.SetProgress(1000 + _case, _case, id => id == "logs-depot" ? 400 + _case : 0);
            _guide.Progress.Resume(_case % 4, 10f + _case, _case % 2 == 0);
            _input.Restore(_case % 2 == 0, _case % 3 == 0, _case % 4 == 0, _winch.Hooked ? GearMode.Neutral : (GearMode)(_case % 2));
            yield return Settle(0.5f);

            Pose start = Now();
            var own = new Watched();
            yield return Watch(start, own, 3f);
            Pose before = Now();
            int down = Down();
            float still = _body.linearVelocity.magnitude, lean = Vector3.Angle(_truck.transform.up, Vector3.up);
            if (down < 4 || still > 0.05f || lean > 45f || _rolled > 1.5f) { _check.Report("restored " + where, false, $"the test is not valid: {down} wheels down, {still:0.00} m/s, leaning {lean:0}, rolled {_rolled:0.0} m"); yield break; }
            DriverInput was = _input.Switches;
            Delivery job = _run.Delivery;
            var things = (job.Money, job.Done, Best: _run.Best(1), Id: job.Job?.Id, job.Stage, Whole: job.State?.Condition, job.Tows, _guide.Progress.Chosen, _guide.Progress.Driven, _guide.Progress.Finished);
            float clock = job.Clock;
            _save.SaveNow();
            yield return Restart();

            Pose placed = Now(); // before any physics
            DriverInput now = _input.Switches;
            job = _run.Delivery;
            bool same = things.Equals((job.Money, job.Done, _run.Best(1), job.Job?.Id, job.Stage, job.State?.Condition, job.Tows, _guide.Progress.Chosen, _guide.Progress.Driven, _guide.Progress.Finished)) && Mathf.Abs(job.Clock - clock) < 0.05f
                && now.AllWheelDrive == was.AllWheelDrive && now.DiffLock == was.DiffLock && now.Handbrake == was.Handbrake && now.Mode == was.Mode;
            bool weight = Mathf.Abs(placed.Mass - before.Mass) < 0.01f && (placed.Centre - before.Centre).magnitude < 1e-4f;
            var seen = new Watched();
            yield return Watch(before, seen, 3f);
            float heaviest = 0f;
            foreach (float l in before.Load) heaviest = Mathf.Max(heaviest, l);
            bool ok = same && weight && Down() >= down && seen.Move < MostMove && seen.Turn < MostTurn && seen.Push < MostPush && seen.Load < heaviest * MostLoad && seen.Spring < MostSpring;
            string cable = "";
            if (before.Pull > 0f)
            {
                ok &= _winch.Hooked && seen.Pull < before.Pull * MostPull;
                cable = $"; cable {before.Pull / 1000f:0.00} kN, differs by at most {seen.Pull:0.0} N, by itself {own.Pull:0.0} N";
            }
            float far = Mathf.Max(Mathf.Abs(before.Place.x), Mathf.Abs(before.Place.z)), fine = Mathf.Pow(2f, Mathf.Floor(Mathf.Log(Mathf.Max(far, 1f), 2f)) - 23f);
            _check.Report("restored " + where, ok, $"{before.Mass / 1000f:0.0} t, leaning {lean:0} degrees, {down} wheels down; put back with {(placed.Place - before.Place).magnitude * 1000f:0.000} mm and {Angle(placed.Turn, before.Turn):0.0000} degrees off; then at most {seen}; by itself {own}{cable}; money, job, route, switches {(same ? "the same" : "DIFFERENT")}, weight and balance {(weight ? "the same" : "DIFFERENT")}; numbers are exact to {fine * 1000f:0.0000} mm");
        }

        /// <summary>A restart is no recovery: what lay on its side, on its roof or on a rock lies there again.</summary>
        private IEnumerator Lies()
        {
            void Rock(Scene scene, LoadSceneMode mode)
            {
                var rock = new GameObject("Rock").AddComponent<BoxCollider>();
                rock.transform.position = new Vector3(-60f, 0.55f, -40.3f);
                rock.size = new Vector3(1f, 1.1f, 1f);
                Physics.SyncTransforms();
            }
            foreach (var (name, turn, up) in new[] { ("on its side", Quaternion.Euler(0f, 40f, 90f), 1.5f), ("on its roof", Quaternion.Euler(0f, 40f, 180f), 3f), ("hung up on a rock", Quaternion.identity, 1.3f) })
            {
                bool rock = name.Contains("rock");
                if (rock) Rock(default, default);
                _truck.Recover();
                _body.position = _truck.transform.position = new Vector3(-60f, up, -40f);
                _body.rotation = _truck.transform.rotation = turn;
                Physics.SyncTransforms();
                yield return Settle(6f);
                Pose start = Now();
                var own = new Watched();
                yield return Watch(start, own, 3f);
                Pose before = Now();
                float lean = Vector3.Angle(_truck.transform.up, Vector3.up), carried = 0f;
                foreach (float l in before.Load) carried += l;
                carried /= before.Mass * Mathx.Gravity;
                bool valid = own.Move < 0.02f && (rock ? carried < 0.8f : lean > 60f);
                _save.SaveNow();
                if (rock) SceneManager.sceneLoaded += Rock;
                yield return Restart();
                if (rock) SceneManager.sceneLoaded -= Rock;
                var seen = new Watched();
                yield return Watch(before, seen, 3f);
                _check.Report("restored " + name, valid && seen.Move < MostMove && seen.Turn < MostTurn && seen.Push < MostPush, $"leaning {lean:0} degrees, the wheels carry {carried * 100f:0} %{(valid ? "" : ", NOT A VALID TEST")}; at most {seen}; by itself {own}");
            }
        }

        /// <summary>Starts again with a changed file or changed ground, and watches that nothing violent happens.</summary>
        /// <param name="near">How far from its old place it may end, m.</param>
        /// <param name="far">How far away it has to be, m.</param>
        /// <param name="stays">False when the truck slides away by itself, as it would on ice; then only the start is judged.</param>
        private IEnumerator Changed(string what, Action<SaveData> file, Action ground = null, bool stays = true, float near = 0.6f, float far = 0f)
        {
            Pose before = Now();
            if (_rolled > 1.5f) { _check.Report("changed since: " + what, false, $"the test is not valid: rolled {_rolled:0.0} m"); yield break; }
            _save.SaveNow();
            if (file != null) Edit(file);
            void Loaded(Scene scene, LoadSceneMode mode) { ground(); Physics.SyncTransforms(); } // the ground is there, GameSave has not started yet
            if (ground != null) SceneManager.sceneLoaded += Loaded;
            yield return Restart();
            if (ground != null) SceneManager.sceneLoaded -= Loaded;
            Pose placed = Now();
            var seen = new Watched();
            yield return Watch(before, seen, 4f);
            float tilt = Vector3.Angle(_truck.transform.up, before.Turn * Vector3.up), end = _body.linearVelocity.magnitude;
            bool ok = seen.First < ChangedPush && (!stays || (Down() >= 5 && seen.Push < ChangedPush && seen.Rise < ChangedRise && seen.Fall < ChangedFall && tilt < 12f && end < 0.05f && seen.Move < near && seen.Move >= far));
            _check.Report("changed since: " + what, ok, $"put {(placed.Place - before.Place).magnitude * 100f:0.0} cm away; then jolt {seen.Push:0.00} g (first step {seen.First:0.00}), up {seen.Rise:0.00} m/s, down {seen.Fall:0.00} m/s, moves {seen.Move * 100f:0.0} cm, {Down()} wheels down, ends at {end:0.00} m/s, tilted by {tilt:0.0}");
            // As it was, for the next one.
            SavedProgress.On = false;
            yield return Restart();
            SavedProgress.On = true;
        }

        private Transform Below(float x, float z)
        {
            Transform ground = null;
            float top = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 100f, z), Vector3.down, 120f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var zone = hit.collider.GetComponentInParent<SurfaceZone>();
                if (zone == null || hit.point.y <= top) continue;
                top = hit.point.y;
                ground = zone.transform;
            }
            return ground;
        }

        private IEnumerator Changes()
        {
            const float X = 34f, Z = 30f; // on the 25 degree hill
            IEnumerator Parked(bool across, int cargo = -1)
            {
                Fresh();
                yield return Restart();
                if (cargo >= 0) yield return Load(cargo); else { _run.GiveUp(); _setup.SetLogs(0); }
                yield return Put(X, Z, across ? 90f : 0f, 6f);
            }
            void Setup(SaveData d, Action<SetupSave> change) => change(d.Vehicles[0].Setup);

            foreach (var (name, change) in new (string, Action<SetupSave>)[]
            {
                ("longer wheel travel, 45 to 60 cm", s => s.Travel = 0.60f), ("shorter wheel travel, 45 to 30 cm", s => s.Travel = 0.30f),
                ("harder springs, 1.6 to 2.4 Hz", s => s.Frequency = 2.4f), ("softer springs, 1.6 to 1.0 Hz", s => s.Frequency = 1.0f),
                ("stiffest anti-roll bar", s => s.AntiRoll = 1f), ("tyres let down, 2.4 to 1.0 bar", s => s.Pressure = 1f),
            })
            {
                yield return Parked(true);
                yield return Changed(name, d => Setup(d, change));
            }
            yield return Parked(true, 3);
            yield return Changed("the job with its 4.6 t is gone", d => d.Job.Id = "a-job-that-was-removed");

            foreach (var (name, change) in new (string, Action<VehicleSave>)[]
            {
                ("tyre values of another place", v => { for (int i = 0; i < 18; i++) v.Stretch[i] = -v.Stretch[i]; }),
                ("tyre values far too large", v => { for (int i = 0; i < 18; i++) v.Stretch[i] = 0.19f; }),
                ("tyre values of 4 wheels", v => v.Stretch = new float[12]), ("no tyre values", v => v.Stretch = Array.Empty<float>()),
                ("wheel depth of other ground", v => { for (int i = 0; i < 6; i++) v.Sink[i] = 0.3f; }),
            })
            {
                yield return Parked(true);
                yield return Changed(name, d => change(d.Vehicles[0]));
            }

            foreach (float height in new[] { 0.15f, -0.15f, 0.5f, -0.5f })
            {
                yield return Parked(false);
                yield return Changed($"the ground is {Mathf.Abs(height) * 100f:0} cm {(height > 0f ? "higher" : "lower")}", null, () => Below(X, Z).position += Vector3.up * height);
            }
            yield return Parked(false);
            yield return Changed("the hill is 10 degrees flatter", null, () => { Transform hill = Below(X, Z); hill.RotateAround(new Vector3(X, 5f, Z), Vector3.right, 10f); });
            yield return Parked(false);
            yield return Changed("the hill is icy now", null, () => Below(X, Z).GetComponent<SurfaceZone>().surface = UnityEngine.Object.FindFirstObjectByType<TestTrack>().grounds.Copy().Get("ice"), false);

            yield return Parked(false);
            Vector3 stood = _body.position;
            yield return Changed("a rock lies where the truck stood", null, () =>
            {
                var rock = new GameObject("Rock").AddComponent<BoxCollider>(); // a build has only the kinds of collider the game uses
                rock.transform.position = stood;
                rock.size = Vector3.one * 2f;
            }, true, 13f, 2f);

            Fresh();
            yield return Restart();
            _run.GiveUp();
            _setup.SetLogs(0);
            yield return HangOnHill();
            yield return Changed("the winch post is gone, on the 35 degree hill", d => d.Vehicles[0].Winch.AnchorX += 3f, null, false);
            Fresh();
        }
    }
}
#endif
