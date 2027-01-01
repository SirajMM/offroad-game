#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The trailer on trial: coupled, pulled, turned, braked, pushed back and set down, against figures worked out by hand.</summary>
    internal static class TrailerCheck
    {
        private const float G = 9.81f;
        private static TruckController _truck;
        private static TrailerController _trailer;
        private static float _widestGap, _mostTilt;
        private static uint _way; // where it was and what its wheels carried in every step, to the bit

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = UnityEngine.Object.FindFirstObjectByType<TruckController>();
            UnityEngine.Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var look = UnityEngine.Object.FindFirstObjectByType<TestTrack>().look;
            // One step for each picture, however long that takes. Unity takes the joint of a trailer that is let go away only at the end of the picture; until then it holds nothing, but it is counted with, and that shows in the last
            // bits of a speed. With several steps in a picture the number at the end depended on how many the computer happened to put into that one.
            Time.timeScale = 1f;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            int pictures = Application.targetFrameRate;
            Application.targetFrameRate = -1; // as many pictures as it can: nobody looks, and each is only 10 ms of driving
            _way = 2166136261;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            _trailer = TrailerBuilder.Build(TrailerSpec.Cargo(_truck.tyre), look, _truck.defaultSurface);
            _trailer.Match(_truck); // with "giving-" or "soil-" before the name its wheels follow
            Transform t = _truck.transform, r = _trailer.transform;
            TrailerSpec spec = _trailer.spec;

            // On its leg.
            _truck.MoveTo(new Vector3(-50f, 0.3f, 100f), 0f);
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 2f);
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.25f);
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 3f);
            Vector3 stood = r.position;
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 10f);
            check.Report("stands on its wheels and its leg", Down() == 4 && Vector3.Distance(stood, r.position) < 0.005f && Tilt(r) < 3f, $"{Down()} wheels, moved {Vector3.Distance(stood, r.position) * 1000f:0.0} mm in 10 s, tilt {Tilt(r):0.0}");
            check.TakePicture("trailer-1-alone", r.position + new Vector3(7f, 2.6f, 4f), r.position + new Vector3(0f, 0.5f, 1.5f));

            // Hooked up, empty and loaded.
            float gap = Vector3.Distance(_trailer.Eye, t.TransformPoint(TrailerBuilder.Hitch)), jerk = 0f;
            bool hooked = _trailer.Couple(_truck, TrailerBuilder.Hitch);
            Vector3 before = _trailer.Body.linearVelocity;
            for (int i = 0; i < 400; i++)
            {
                yield return Drive(new DriverInput { Handbrake = true }, 0f, Time.fixedDeltaTime);
                jerk = Mathf.Max(jerk, (_trailer.Body.linearVelocity - before).magnitude / Time.fixedDeltaTime);
                before = _trailer.Body.linearVelocity;
            }
            check.Report("ring and hook close without a jerk", hooked && _trailer.Locked && _trailer.Gap < 0.01f && jerk < 5f, $"{gap * 100f:0} cm closed to {_trailer.Gap * 1000f:0.0} mm, at most {jerk / G:0.00} g");
            foreach (float load in new[] { 0f, spec.MostLoad })
            {
                _trailer.SetLoad(load);
                yield return Drive(new DriverInput { FreeRoll = true }, 0f, 6f); // off the brakes, so that the tyres do not push against each other
                float on = 0f, weight = (_truck.GetComponent<Rigidbody>().mass + _trailer.Body.mass) * G, hitch = Mathf.Abs(_trailer.CouplingForce.y), wanted = spec.HitchLoad(load);
                foreach (Wheel w in _truck.Wheels) on += w.Load;
                foreach (Wheel w in _trailer.Wheels) on += w.Load;
                check.Report("and presses on the truck, not up", _trailer.PullOnTruck.y < 0f, $"{_trailer.PullOnTruck.y:0} N");
                check.Report($"the hitch carries its share, {load:0} kg on it", Mathf.Abs(hitch / wanted - 1f) < 0.10f && Mathf.Abs(on / weight - 1f) < 0.01f, $"{hitch:0} N, worked out {wanted:0} N; all wheels carry {on / weight:P1} of the weight");
            }

            // Pulled along the flat: what goes through the hitch against mass times acceleration and rolling resistance.
            yield return Hitched(-50f, -28f);
            _widestGap = _mostTilt = 0f;
            yield return Drive(new DriverInput { Drive = 1f }, 0f, 5f);
            float pulled = 0f, needed = 0f, v = Along(r);
            const int steps = 300;
            for (int i = 0; i < steps; i++)
            {
                yield return Drive(new DriverInput { Drive = 1f }, 0f, Time.fixedDeltaTime);
                pulled += Vector3.Dot(_trailer.CouplingForce, r.forward) / steps;
                foreach (Wheel w in _trailer.Wheels) needed += TyreModel.RollingTorque(spec.Tyre, w) / spec.Tyre.Radius / steps;
            }
            float spinning = 4f * spec.Tyre.Inertia / (spec.Tyre.Radius * spec.Tyre.Radius);
            needed += (_trailer.Body.mass + spinning) * (Along(r) - v) / (steps * Time.fixedDeltaTime);
            check.Report("the hitch pulls with what the trailer needs", Mathf.Abs(Mathf.Abs(pulled) / needed - 1f) < 0.05f, $"{pulled:0} N, worked out {needed:0} N at {Along(r) * 3.6f:0} km/h");
            check.TakePicture("trailer-2-pulled", t.position + new Vector3(9f, 3f, 5f), (t.position + r.position) * 0.5f + Vector3.up * 0.6f);

            // Braked, loaded: the trailer brakes along and stays in line.
            for (float clock = 0f; _truck.Speed * 3.6f < 40f && clock < 40f; clock += 0.1f) yield return Drive(new DriverInput { Drive = 1f }, 0f, 0.1f);
            float speed = _truck.Speed, folded = 0f;
            Vector3 from = t.position;
            for (float clock = 0f; _truck.Speed > 0.3f && clock < 15f; clock += 0.02f) { yield return Drive(new DriverInput { Drive = -1f }, 0f, 0.02f); folded = Mathf.Max(folded, Mathf.Abs(Fold())); }
            float stop = Vector3.Distance(from, t.position), best = speed * speed / (2f * 0.70f * G), worst = speed * speed / (2f * 0.51f * G) * 1.15f + speed * spec.BrakeDelay;
            check.Report("stops with the trailer loaded, and in line", _trailer.Locked && speed * 3.6f >= 39f && stop > best * 0.95f && stop < worst && folded < 5f, $"{stop:0.0} m from {speed * 3.6f:0} km/h, published grip gives {best:0}-{worst:0} m, folded {folded:0.0} degrees");

            // Round and round at walking pace: how much further in the trailer runs, against the geometry of the drawbar.
            foreach (float side in new[] { 1f, -1f })
            {
                yield return Hitched(-38f, 150f);
                yield return Circle(side, 40f, null, null);
                float[] hook = new float[2], axle = new float[2];
                yield return Circle(side, 30f, hook, axle);
                float rh = hook[0] / Mathf.Max(hook[1], 0.01f), ra = axle[0] / Mathf.Max(axle[1], 0.01f), wanted = Mathf.Sqrt(Mathf.Max(0f, rh * rh - spec.Eye.Z * spec.Eye.Z));
                check.Report("the trailer cuts the corner to the " + (side > 0f ? "right" : "left"), _trailer.Locked && hook[1] > 1f && Mathf.Abs(ra - wanted) < 0.35f, $"hook on {rh:0.00} m, axles on {ra:0.00} m, worked out {wanted:0.00} m, folded {Fold():0} degrees");
                if (side > 0f) check.TakePicture("trailer-3-turn", t.position + new Vector3(9f, 9f, -9f), r.position + Vector3.up * 0.5f);
            }

            // Pushed back with the wheels turned it folds until the bodies touch, and holds.
            yield return Hitched(-45f, 150f);
            // Set down somewhere else while it is coupled: the ring comes out, and nothing is flung about.
            _truck.MoveTo(t.position + new Vector3(20f, 0.3f, 0f), 0f);
            float flung = 0f;
            for (int i = 0; i < 200; i++) { yield return Drive(new DriverInput { Handbrake = true }, 0f, Time.fixedDeltaTime); flung = Mathf.Max(flung, _trailer.Body.linearVelocity.magnitude); }
            check.Report("comes off without a jerk when the truck is set down elsewhere", !_trailer.Coupled && flung < 1f, $"at most {flung:0.00} m/s");
            yield return Hitched(-45f, 150f);
            _widestGap = _mostTilt = 0f;
            for (float clock = 0f; clock < 25f; clock += 0.1f) yield return Drive(new DriverInput { Drive = -Mathf.Clamp01(1.2f + _truck.Speed), Mode = GearMode.Low }, 0.6f, 0.1f);
            float fold = Mathf.Abs(Fold());
            check.Report("folds when it is pushed back, until the bodies touch", _trailer.Locked && Mathf.Abs(fold - 93f) < 4f && _mostTilt < 15f && _widestGap < 0.05f, $"{fold:0} degrees, where the drawbar meets the corner of the frame by the measures: 93; the hook held within {_widestGap * 1000f:0} mm, tilt {_mostTilt:0}");
            check.TakePicture("trailer-4-folded", t.position + new Vector3(2f, 10f, -12f), r.position + Vector3.up * 0.5f);
            for (float clock = 0f; clock < 30f; clock += 0.1f) yield return Drive(new DriverInput { Drive = Mathf.Clamp01((2.5f - _truck.Speed) * 1.5f), Mode = GearMode.Low }, 0f, 0.1f);
            check.Report("and comes straight again when it is pulled", _trailer.Locked && Mathf.Abs(Fold()) < 8f, $"{Fold():0.0} degrees");

            // Up the 15 degree hill, held there, and down again. The hill is 9.6 m wide.
            yield return Hitched(20f, 13f);
            _widestGap = _mostTilt = 0f;
            var climb = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
            for (float clock = 0f; r.position.z < 32f && clock < 60f; clock += 0.1f) yield return Drive(climb, 0f, 0.1f);
            float reached = r.position.y;
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 2f);
            Vector3 held = r.position;
            check.TakePicture("trailer-5-hill", r.position + new Vector3(10f, 2f, -3f), r.position + new Vector3(0f, 1f, 2f));
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 8f);
            check.Report("climbs 15 degrees with the full load and is held there", _trailer.Locked && reached > 2f && Vector3.Distance(held, r.position) < 0.05f, $"trailer at {reached:0.0} m height, slid {Vector3.Distance(held, r.position) * 1000f:0} mm in 8 s, pull {_trailer.CouplingForce.magnitude / 1000f:0} kN");
            yield return Drive(climb, 0f, 25f);
            check.Report("over the top without coming off", _trailer.Locked && _widestGap < 0.05f && t.position.z > 85f, $"z {t.position.z:0}, hook within {_widestGap * 1000f:0} mm, tilt {_mostTilt:0}");

            // Set down on the flat; the truck drives away alone.
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 4f);
            _trailer.Uncouple();
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 2f);
            Vector3 left = r.position;
            float was = t.position.z;
            yield return Drive(new DriverInput { Drive = 1f }, 0f, 5f);
            check.Report("stays where it is set down", !_trailer.Coupled && Vector3.Distance(left, r.position) < 0.03f && t.position.z > was + 5f && Tilt(r) < 6f, $"trailer moved {Vector3.Distance(left, r.position) * 1000f:0} mm, truck {t.position.z - was:0} m, tilt {Tilt(r):0.0}");
            Time.captureDeltaTime = 0f;
            Application.targetFrameRate = pictures;
            Debug.Log($"DRIVECHECK the way of the trailer to the bit: {_way:x8}"); // the same before and after a change that must not change it
            Time.timeScale = 1f;
        }

        /// <summary>Truck and trailer coupled and at rest, heading north.</summary>
        private static IEnumerator Hitched(float x, float z)
        {
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 20f); // out of the way
            _truck.MoveTo(new Vector3(x, 0.3f, z), 0f); // it is let fall a little
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 2f);
            _trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 2f);
            _trailer.Couple(_truck, TrailerBuilder.Hitch);
            yield return Drive(new DriverInput { Handbrake = true }, 0f, 2f);
        }

        /// <summary>Drives a circle at walking pace; adds way and turn of the hook and of the middle of the trailer's axles.</summary>
        private static IEnumerator Circle(float side, float seconds, float[] hook, float[] axle)
        {
            Transform t = _truck.transform, r = _trailer.transform;
            for (float clock = 0f; clock < seconds; clock += 0.1f)
            {
                Vector3 h = t.TransformPoint(TrailerBuilder.Hitch), a = r.position;
                float th = t.eulerAngles.y, ta = r.eulerAngles.y;
                yield return Drive(new DriverInput { Drive = Mathf.Clamp01((1.6f - _truck.Speed) * 1.5f), Mode = GearMode.Low }, side * 0.7f, 0.1f);
                if (hook == null) continue;
                hook[0] += Vector3.Distance(h, t.TransformPoint(TrailerBuilder.Hitch));
                hook[1] += Mathf.Abs(Mathf.DeltaAngle(th, t.eulerAngles.y)) * Mathf.Deg2Rad;
                axle[0] += Vector3.Distance(a, r.position);
                axle[1] += Mathf.Abs(Mathf.DeltaAngle(ta, r.eulerAngles.y)) * Mathf.Deg2Rad;
            }
        }

        private static IEnumerator Drive(DriverInput input, float steer, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float s = 0f; s < seconds - 1e-4f; s += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = steer;
                yield return step;
                if (_trailer == null) continue;
                if (_trailer.Locked) _widestGap = Mathf.Max(_widestGap, _trailer.Gap);
                _mostTilt = Mathf.Max(_mostTilt, Tilt(_trailer.transform));
                Count(_trailer.Body.position);
                Count(_trailer.Body.linearVelocity);
                foreach (Wheel w in _trailer.Wheels) Count(new Vector3(w.Load, w.Sink, w.AngularSpeed));
            }
        }

        private static void Count(Vector3 v)
        {
            for (int i = 0; i < 3; i++) _way = (_way ^ (uint)BitConverter.SingleToInt32Bits(v[i])) * 16777619;
        }

        private static int Down() { int down = 0; foreach (Wheel w in _trailer.Wheels) if (w.Grounded) down++; return down; }
        private static float Tilt(Transform t) => Vector3.Angle(Vector3.up, t.up);
        private static float Along(Transform t) => Vector3.Dot(_trailer.Body.linearVelocity, t.forward);
        private static float Fold() => Mathf.DeltaAngle(_truck.transform.eulerAngles.y, _trailer.transform.eulerAngles.y);
    }
}
#endif
