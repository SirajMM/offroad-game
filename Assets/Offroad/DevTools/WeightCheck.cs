#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// A13: every cargo of the game on the truck and on the trailer, standing on a table that is tilted until they tip. Weight on each wheel and the angle are held against
    /// <see cref="WeightByHand"/>, which knows nothing of the physics engine.
    /// </summary>
    internal static class WeightCheck
    {
        private const float Turn = 1f; // degrees a second
        private static readonly Vector3 Middle = new Vector3(0f, 200f, -3f);

        private static TruckController _truck;
        private static float _angle;
        private static float[] _level;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            var bed = Object.FindFirstObjectByType<CargoBed>();
            bed.slides = false; // where it is loaded, there it stays
            var track = Object.FindFirstObjectByType<TestTrack>();
            VehicleSpec v = track.vehicle.Copy();
            Cargo[] all = track.cargo.Copy().All;

            string told = "";
            bool weights = true, angles = true;
            for (int i = -1; i < all.Length; i++)
            {
                Cargo c = i < 0 ? null : all[i];
                if (c != null) bed.Show(c, 1f); else bed.Clear();
                yield return Tilt(_truck.Wheels, null, _truck.GetComponent<Rigidbody>());
                var hand = new WeightByHand(v, _truck.suspension, c?.Mass ?? 0f, c?.Height ?? 0f, _truck.PairedAxles && _truck.SolidAxles);
                // On solid axles by its own calculation: the one above knows neither their weight nor tyres that give way.
                var axles = _truck.GivingTyres && _truck.SolidAxles ? new AxlesByHand(v, _truck.suspension, c?.Mass ?? 0f, c?.Height ?? 0f, _truck.PairedAxles, null, _truck.BendingTyres ? Aside(_truck.tyre.Pressure) : 0.0) : null;
                Compare("truck", c, axles?.Load ?? hand.Load, axles != null ? (Func<double>)axles.Tips : hand.Tips, ref weights, ref angles, ref told);
            }
            check.Report("every cargo presses on each wheel of the truck as worked out", weights, told);
            check.Report("and the truck tips where it was worked out", angles, "within 1.5 degrees");

            bed.Clear();
            TrailerController trailer = TrailerBuilder.Build(TrailerSpec.Cargo(_truck.tyre), track.look, _truck.defaultSurface);
            TrailerBed on = TrailerBed.Of(trailer, bed);
            float hook = (float)new WeightByHand(v, _truck.suspension, 0f, 0f).HeightOf(new Point3(TrailerBuilder.Hitch.x, TrailerBuilder.Hitch.y, TrailerBuilder.Hitch.z));
            (told, weights, angles) = ("", true, true);
            for (int i = -1; i < all.Length; i++)
            {
                Cargo c = i < 0 ? null : all[i];
                if (c != null && c.Mass > trailer.spec.MostLoad) continue; // it is not offered for the trailer
                if (c != null) on.Show(c, 1f); else on.Clear();
                yield return Tilt(trailer.Wheels, trailer, trailer.Body);
                var hand = new WeightByHand(trailer.spec, c?.Mass ?? 0f, c != null ? TrailerBed.Middle(trailer.spec, c).y : 0f, hook);
                Compare("trailer", c, hand.Load, hand.Tips, ref weights, ref angles, ref told);
            }
            check.Report("every cargo presses on each wheel of the trailer as worked out", weights, told);
            check.Report("and the trailer tips where it was worked out, the truck held", angles, "within 1.5 degrees");
            Object.Destroy(trailer.gameObject);
            bed.slides = null;
            Time.timeScale = 1f;
        }

        // Measured at 3 bar, and with the air as up and down: written out here once more, so that a mistake in the game does not agree with itself.
        private static double Aside(double bar) => 223100.0 * (314.0 + 94.0 * bar) / (314.0 + 94.0 * 3.0);

        private static void Compare(string what, Cargo c, double[] load, Func<double> tipsAt, ref bool weights, ref bool angles, ref string told)
        {
            string row = "";
            float off = 0f;
            for (int i = 0; i < _level.Length; i++)
            {
                off = Mathf.Max(off, Mathf.Abs(_level[i] / (float)load[i] - 1f));
                row += $" {_level[i] / 1000f:0.0}/{load[i] / 1000.0:0.0}";
            }
            float tips = (float)tipsAt();
            weights &= off < 0.03f;
            angles &= Mathf.Abs(_angle - tips) < 1.5f;
            string name = c != null ? c.Id : "empty";
            Debug.Log($"DRIVECHECK weights {what}, {name}, {c?.Mass ?? 0f:0} kg: kN in the game/by hand{row}; tips at {_angle:0.0}/{tips:0.0} degrees, {Mathf.Tan(_angle * Mathf.Deg2Rad):0.000}/{Mathf.Tan(tips * Mathf.Deg2Rad):0.000} g");
            told += $"{name} at most {off * 100f:0.0} % off, {_angle:0.0}/{tips:0.0} degrees; ";
        }

        /// <summary>Weight on the wheels while it is level, then the angle at which those above are lifted.</summary>
        private static IEnumerator Tilt(IReadOnlyList<Wheel> wheels, TrailerController trailer, Rigidbody body)
        {
            var step = new WaitForFixedUpdate();
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.transform.position = Middle;
            table.transform.localScale = new Vector3(40f, 1f, 40f);
            table.AddComponent<SurfaceZone>().surface = new Surface(2f, 1f, 0.01f, 0f); // so that it tips before it slides
            var plate = table.AddComponent<Rigidbody>();
            plate.isKinematic = true;
            Physics.SyncTransforms();
            var held = new DriverInput { Handbrake = true };
            if (trailer != null && trailer.Coupled) trailer.Uncouple();
            _truck.MoveTo(Middle + new Vector3(0f, 0.6f, 4f), 0f);
            for (int i = 0; i < 300; i++) { _truck.Input = held; yield return step; }
            FixedJoint hold = null;
            if (trailer != null)
            {
                trailer.StandBehind(_truck, TrailerBuilder.Hitch, 0.1f);
                for (int i = 0; i < 200; i++) { _truck.Input = held; yield return step; }
                trailer.Couple(_truck, TrailerBuilder.Hitch);
                for (int i = 0; i < 600; i++) { _truck.Input = new DriverInput { FreeRoll = true }; yield return step; }
                // The truck is not asked here: it would lean and tip by itself.
                hold = _truck.gameObject.AddComponent<FixedJoint>();
                hold.connectedBody = plate;
                for (int i = 0; i < 100; i++) { _truck.Input = held; yield return step; }
            }
            _level = new float[wheels.Count];
            for (int i = 0; i < 100; i++)
            {
                _truck.Input = held;
                yield return step;
                for (int w = 0; w < wheels.Count; w++) _level[w] += wheels[w].Load / 100f;
            }
            float above = 0f;
            for (_angle = 0f; _angle < 60f; _angle += Turn * Time.fixedDeltaTime)
            {
                // The left side goes up, turning about a line in its surface. The tyres take the ground as standing still: turned about its own middle the surface would also
                // slide to the side, the wheels would hold against that, and push the ring of a trailer down the slope.
                Quaternion turn = Quaternion.Euler(0f, 0f, -_angle);
                plate.MoveRotation(turn);
                plate.MovePosition(Middle + 0.5f * Vector3.up - turn * (0.5f * Vector3.up));
                _truck.Input = held;
                yield return step;
                above = 0f;
                for (int w = 0; w < wheels.Count; w += 2) above += wheels[w].Load;
                if (trailer != null && (above < WeightByHand.Lifted || Mathf.Abs(_angle - 20f) < Turn * Time.fixedDeltaTime * 0.5f))
                {
                    // In the axes of the table: how it leans, turns and is held by the hook.
                    Transform t = trailer.transform;
                    Quaternion flat = Quaternion.Inverse(plate.rotation);
                    Vector3 up = flat * t.up, ahead = flat * t.forward, held2 = flat * trailer.CouplingForce, ring = flat * (trailer.Eye - plate.position), truckUp = flat * _truck.transform.up;
                    string at = "";
                    for (int w = 0; w < wheels.Count; w++) at += $" {wheels[w].Load / 1000f:0.0} aside {wheels[w].ForceLat / 1000f:0.0}";
                    Debug.Log($"DRIVECHECK weights, trailer at {_angle:0.0} degrees: leans {Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg:0.00}, turned {Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg:0.00}, nose up {Mathf.Asin(ahead.y) * Mathf.Rad2Deg:0.00}, hook gives {held2 / 1000f} kN, ring at {ring}, truck leans {Mathf.Atan2(truckUp.x, truckUp.y) * Mathf.Rad2Deg:0.00}, wheels{at}");
                }
                if (above < WeightByHand.Lifted) break;
            }
            if (hold != null) Object.Destroy(hold);
            if (trailer != null) trailer.Uncouple();
            yield return step;
            Object.Destroy(table);
            yield return null;
        }
    }
}
#endif
