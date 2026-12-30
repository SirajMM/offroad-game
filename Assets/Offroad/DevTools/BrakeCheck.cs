#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// What each wheel does while the truck stops on gravel, with grip that depends on load (A8) and without it, with rear drive and with all-wheel drive. The
    /// same without the swing of the springs is worked out without Unity, in BrakingWheelsTests. docs/plans/tyres.md.
    /// </summary>
    internal static class BrakeCheck
    {
        private static TruckController _truck;
        private static float _way;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;
            Debug.Log($"DRIVECHECK brakes, one wheel of each axle, front to back, mean over the stop, kN: load, what its grip can give, what it brakes with; share of the time locked. The brake alone gives {_truck.powertrain.BrakeTorque / _truck.tyre.Radius / 1000f:0.0}");
            bool rear = true, all = true, light = true;
            string told = "";
            foreach (float load in new[] { 2900f, 0f }) // 12.4 t, as worked out, and empty
                foreach (float kmh in new[] { 30f, 50f })
                    foreach (bool tied in new[] { false, true })
                    {
                        _truck.SetLoad(load);
                        var way = new float[2];
                        for (int on = 0; on < 2; on++)
                        {
                            _truck.tyre.LoadLoss = on == 1 ? TyreModel.PublishedLoss : 0f;
                            _truck.tyre.ReferenceLoad = on == 1 ? TyreModel.ComparedLoad : 0f;
                            yield return Stop(kmh, tied, on == 1);
                            way[on] = _way;
                        }
                        told += $"{(load > 0f ? "loaded" : "empty")} {kmh:0} km/h {(tied ? "all-wheel" : "rear")} {way[0]:0.00} to {way[1]:0.00} m; ";
                        if (load <= 0f) light &= way[1] < way[0];
                        else if (tied) all &= way[1] > way[0];
                        else rear &= way[1] < way[0];
                    }
            _truck.tyre.LoadLoss = _truck.tyre.ReferenceLoad = 0f;
            _truck.SetLoad(0f);
            check.Report("grip by load: loaded it stops shorter with rear drive and longer with all-wheel drive, empty shorter either way", rear && all && light, told);
            Time.timeScale = 1f;
        }

        private static IEnumerator Stop(float kmh, bool tied, bool on)
        {
            var step = new WaitForFixedUpdate();
            void Give(float drive, bool hand = false)
            {
                _truck.Input = new DriverInput { Drive = drive, Handbrake = hand, AllWheelDrive = tied };
                _truck.SteerInput = 0f;
            }
            _truck.MoveTo(new Vector3(-60f, 0.3f, -40f), 0f);
            for (int i = 0; i < 300; i++) { Give(0f, true); yield return step; }
            for (int i = 0; i < 5000 && _truck.Speed * 3.6f < kmh; i++) { Give(1f); yield return step; }
            float had = _truck.Speed;
            _way = 0f;
            float[] load = new float[3], grip = new float[3], force = new float[3], locked = new float[3];
            int steps = 0;
            for (; steps < 2000 && _truck.Speed > 0.6f; steps++)
            {
                Give(-1f);
                yield return step;
                _way += _truck.Speed * Time.fixedDeltaTime;
                for (int i = 0; i < 6; i++)
                {
                    Wheel w = _truck.Wheels[i];
                    load[i / 2] += w.Load * 0.5f;
                    grip[i / 2] += w.Surface.Grip * TyreModel.LoadFactor(_truck.tyre, w) * w.Load * 0.5f;
                    force[i / 2] -= w.ForceLong * 0.5f;
                    if (w.AngularSpeed * _truck.tyre.Radius < 0.1f * _truck.Speed) locked[i / 2] += 0.5f;
                }
            }
            _way *= kmh / 3.6f * (kmh / 3.6f) / (had * had); // the last step before was a hair too fast
            string row = "";
            for (int a = 0; a < 3; a++) row += $" | {load[a] / steps / 1000f:0.0} {grip[a] / steps / 1000f:0.0} {force[a] / steps / 1000f:0.0} {locked[a] / steps * 100f:0} %";
            Debug.Log($"DRIVECHECK brakes {_truck.load:0} kg, {kmh:0} km/h, {(tied ? "all-wheel" : "rear")} drive, by load {(on ? "on" : "off")}: {_way:0.00} m{row}");
        }
    }
}
#endif
