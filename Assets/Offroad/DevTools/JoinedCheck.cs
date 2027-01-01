#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Trailer, loose cargo, a cable round a post and water at the same time, all on trial. Each has a test of its own; this one looks at what they do to each
    /// other. With "giving-", "axles-" or "ruts-" before its name it runs on the new tyres, the solid axles, or with ruts along the routes.
    /// </summary>
    internal static class JoinedCheck
    {
        private const float G = 9.81f;
        private static TruckController _truck;
        private static TrailerController _trailer;
        private static Rigidbody _body;
        private static float _gap, _tilt;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var look = Object.FindFirstObjectByType<TestTrack>().look;
            var bed = _truck.GetComponent<CargoBed>();
            Cargo stone = System.Array.Find(Object.FindFirstObjectByType<DeliveryRun>().jobs.All, j => j.Cargo.Kind == CargoKind.Stone).Cargo;
            Transform t = _truck.transform;
            Time.timeScale = 5f;
            var park = new DriverInput { Handbrake = true };
            var roll = new DriverInput { FreeRoll = true };
            bed.slides = true;
            bed.Show(stone, 1f);
            LooseLoad load = _truck.Loose;

            // The balance goes with the cargo, on whatever the truck stands.
            _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            yield return Drive(park, 3f);
            yield return Drive(roll, 4f);
            float before = Balance(out float on);
            load.Restore(0f, load.Front, 0f);
            _truck.LetSlide(load);
            yield return Drive(roll, 4f);
            float moved = Balance(out _) - before, wanted = _truck.load * load.Front / _body.mass;
            check.Report("cargo at the front board moves the balance as worked out", Mathf.Abs(moved - wanted) < 0.03f && Mathf.Abs(on / (_body.mass * G) - 1f) < 0.01f, $"{moved * 100f:0.0} cm, worked out {wanted * 100f:0.0} cm; the wheels carry {on / (_body.mass * G):P1}");

            // Hooked up, the trailer full.
            _trailer = TrailerBuilder.Build(TrailerSpec.Cargo(_truck.tyre), look, _truck.defaultSurface);
            _trailer.Match(_truck);
            _trailer.Ruts = _truck.Ruts;
            Transform r = _trailer.transform;
            _trailer.SetLoad(_trailer.spec.MostLoad);
            load.Restore(0f, 0f, 0f);
            _truck.LetSlide(load);
            yield return Hitched(new Vector3(-50f, 0.3f, -20f), 0f);
            yield return Drive(roll, 6f);
            float weight = (_body.mass + _trailer.Body.mass) * G, all = On(), hitch = Mathf.Abs(_trailer.CouplingForce.y), share = OnHook(), level = _trailer.spec.HitchLoad(_trailer.Load);
            check.Report("truck, cargo and trailer stand with their whole weight on the wheels", _trailer.Locked && Mathf.Abs(all / weight - 1f) < 0.01f && Mathf.Abs(hitch / share - 1f) < 0.05f, $"{all / weight:P1} of {weight / G / 1000f:0.0} t, hook {hitch:0} N, worked out {share:0} N as it stands, pulled along with {Vector3.ProjectOnPlane(_trailer.CouplingForce, Vector3.up).magnitude:0} N, {level:0} N if it stood level");

            // A full stop: the trailer pushes, the loose stone goes to the front board.
            _gap = _tilt = 0f;
            for (float clock = 0f; _truck.Speed * 3.6f < 30f && clock < 40f; clock += 0.1f) yield return Drive(new DriverInput { Drive = 1f }, 0.1f);
            float speed = _truck.Speed, fold = 0f;
            Vector3 from = t.position;
            for (float clock = 0f; _truck.Speed > 0.2f && clock < 15f; clock += 0.02f) { yield return Drive(new DriverInput { Drive = -1f }, 0.02f); fold = Mathf.Max(fold, Fold()); }
            check.Report("a full stop with both: in line, on the hook, the stone at the front board", speed * 3.6f > 29f && _trailer.Locked && fold < 6f && _gap < 0.05f && _tilt < 12f && load.Z == load.Front, $"{Vector3.Distance(from, t.position):0.0} m from {speed * 3.6f:0} km/h, folded {fold:0.0} degrees, hook within {_gap * 1000f:0} mm, stone {load.Z:0.00} m");

            // Pulled by a cable that comes to lie against a post, with everything behind it.
            var winch = _truck.GetComponent<Winch>();
            WinchAnchor far = WinchPathCheck.Post("Post to hook to", new Vector3(-46f, 0f, 10f)), beside = WinchPathCheck.Post("Post beside the way", new Vector3(-48.6f, 0f, -4f));
            yield return Hitched(new Vector3(-50f, 0.3f, -20f), 0f);
            winch.bends = true;
            bool hooked = winch.Hook(far);
            float jerk = 0f, last = 0f, longer = 0f, cable = winch.Length, most = 0f;
            int corners = 0;
            from = t.position;
            for (int i = 0; i < 3000 && beside.transform.position.z - winch.PullPoint.z > 2.5f; i++)
            {
                winch.Reel = 1f;
                _truck.Input = winch.Assist(new DriverInput());
                _truck.SteerInput = 0f;
                yield return new WaitForFixedUpdate();
                Watch();
                if (winch.Corners > corners)
                {
                    corners = winch.Corners;
                    jerk = Mathf.Abs(winch.Tension - last);
                }
                longer = Mathf.Max(longer, winch.Length - cable); // it is only pulled in, so it may give way under load but never jump
                cable = winch.Length;
                last = winch.Tension;
                most = Mathf.Max(most, last);
            }
            check.TakePicture("joined-1-winch", t.position + new Vector3(8f, 4f, 5f), (t.position + r.position) * 0.5f + Vector3.up);
            check.Report("the winch pulls truck, stone and trailer along a cable round a post", hooked && corners == 1 && _trailer.Locked && t.position.z - from.z > 5f, $"{t.position.z - from.z:0.0} m, up to {most / 1000f:0} kN, trailer within {_gap * 1000f:0} mm");
            check.Report("without a jump of pull or length when it touches", jerk < 3000f && longer < 0.02f, $"{jerk:0} N, {longer * 1000f:0.0} mm in one step");
            winch.Unhook();
            winch.bends = null;
            Object.Destroy(far.gameObject);
            Object.Destroy(beside.gameObject);

            // In water, both of them.
            var wet = _truck.gameObject.AddComponent<TruckInWater>();
            wet.parts = Wading.Parts(Object.FindFirstObjectByType<TestTrack>().vehicle.Copy());
            wet.intake = new Vector3(0.6f, 0.7f, 2.6f);
            var towed = _trailer.gameObject.AddComponent<TrailerInWater>();
            towed.parts = Wading.Parts(_trailer.spec);
            yield return Hitched(new Vector3(-50f, 0.3f, -20f), 0f);
            var pool = new GameObject("Water of the test").AddComponent<Waters>();
            pool.area = new Rect(-80f, -50f, 160f, 260f);
            pool.level = 0.76f;
            yield return Drive(roll, 6f);
            all = On();
            check.Report("in 0.76 m of water the wheels lose what it lifts", _trailer.Locked && Mathf.Abs(all + wet.Lift + towed.Lift - weight) < 0.01f * weight && wet.Lift > 0.05f * _body.mass * G && towed.Lift > 0.05f * _trailer.Body.mass * G, $"{all / G:0} kg on them, truck lifted by {wet.Lift / G:0} and trailer by {towed.Lift / G:0} of {weight / G:0} kg");
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true }, 12f);
            check.Report("and it wades on with the trailer", _trailer.Locked && _truck.Speed > 1f && !_truck.EngineDead && Fold() < 6f, $"{_truck.Speed * 3.6f:0} km/h after 12 s");
            check.TakePicture("joined-2-together", t.position + new Vector3(9f, 3f, 4f), (t.position + r.position) * 0.5f + Vector3.up * 0.6f);
            Object.DestroyImmediate(pool.gameObject);
            Object.DestroyImmediate(wet);
            Object.DestroyImmediate(towed);

            if (_truck.Ruts != null) yield return Ruts(check);
            check.Report("nothing was thrown about", !float.IsNaN(t.position.x) && !float.IsNaN(r.position.x) && t.up.y > 0.9f && r.up.y > 0.9f, $"upright {t.up.y:0.00} and {r.up.y:0.00}");
            Object.Destroy(_trailer.gameObject);
            bed.Clear();
            bed.slides = null;
            Time.timeScale = 1f;
        }

        /// <summary>The wheels of the trailer press the land as those of the truck do.</summary>
        private static IEnumerator Ruts(DriveCheck check)
        {
            Route forest = System.Array.Find(Object.FindFirstObjectByType<RouteGuide>().land.Routes, x => x.Id == "forest-track");
            forest.Sample(40f, out float x, out float y, out float z, out float dx, out float dz);
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 20f);
            yield return Hitched(new Vector3(x, y + 0.4f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            yield return Drive(new DriverInput { Drive = 0.6f, AllWheelDrive = true, Mode = GearMode.Low }, 3f);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            float apart = 0f, deepest = 0f;
            int soft = 0;
            for (int i = 0; i < _trailer.Wheels.Count; i++)
            {
                Wheel w = _trailer.Wheels[i];
                if (!w.Grounded || w.Surface.SinkDepth <= 0f) continue;
                Vector3 under = _trailer.Under(i);
                float rut = _truck.Ruts.Depth(under.x, under.z);
                soft++;
                apart = Mathf.Max(apart, w.Sink - rut); // the truck has rolled there first and may have pressed deeper
                deepest = Mathf.Max(deepest, rut);
            }
            check.Report("the trailer stands in ruts at least as deep as it sank", soft > 0 && deepest > 0.01f && apart < 0.01f, $"{soft} wheels on soft ground, ruts up to {deepest * 100f:0.0} cm, at most {apart * 1000f:0.0} mm missing");
        }

        private static IEnumerator Hitched(Vector3 at, float yaw)
        {
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 30f); // out of the way
            _truck.MoveTo(at, yaw);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(new DriverInput { Handbrake = true }, 2f);
            _trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            _gap = _tilt = 0f;
        }

        private static IEnumerator Drive(DriverInput input, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float s = 0f; s < seconds - 1e-4f; s += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = 0f;
                yield return step;
                if (_trailer != null) Watch();
            }
        }

        private static void Watch()
        {
            if (_trailer.Locked) _gap = Mathf.Max(_gap, _trailer.Gap);
            _tilt = Mathf.Max(_tilt, Vector3.Angle(Vector3.up, _trailer.transform.up));
        }

        private static float Fold() => Mathf.Abs(Mathf.DeltaAngle(_truck.transform.eulerAngles.y, _trailer.transform.eulerAngles.y));

        /// <summary>What the trailer has to lay on the hook, N, from where its weight is, how it stands and how the hook pulls along: both axles carry the same.</summary>
        private static float OnHook()
        {
            Transform r = _trailer.transform;
            Vector3 ahead = Vector3.ProjectOnPlane(r.forward, Vector3.up).normalized, stands = Vector3.zero;
            for (int i = 0; i < _trailer.Wheels.Count; i++) stands += _trailer.Under(i) / _trailer.Wheels.Count;
            Vector3 eye = _trailer.Eye - stands;
            return (_trailer.Body.mass * G * Vector3.Dot(_trailer.Body.worldCenterOfMass - stands, ahead) + Vector3.Dot(_trailer.CouplingForce, ahead) * eye.y) / Vector3.Dot(eye, ahead);
        }

        private static float On()
        {
            float on = 0f;
            foreach (Wheel w in _truck.Wheels) on += w.Load;
            foreach (Wheel w in _trailer.Wheels) on += w.Load;
            return on;
        }

        /// <summary>Where along the truck its weight is, from what its wheels carry, m.</summary>
        private static float Balance(out float on)
        {
            float moment = 0f;
            on = 0f;
            for (int i = 0; i < _truck.Wheels.Count; i++) { on += _truck.Wheels[i].Load; moment += _truck.Wheels[i].Load * _truck.axles[i / 2].z; }
            return moment / on;
        }
    }
}
#endif
