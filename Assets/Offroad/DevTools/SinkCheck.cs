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
    /// What <see cref="TruckController.SteadySinking"/> changes in how the truck drives, today's way and the trial one after the other: at steady speeds and flat out over
    /// level sand and mud without humps or ruts, and up a slope of them. The routes and jobs are driven with "steady-" before the name of their part.
    /// docs/plans/steady-sinking.md.
    /// </summary>
    internal static class SinkCheck
    {
        private const float High = 200f, Long = 900f;
        private static TruckController _truck;
        private static GameObject _table;

        private struct Ride { public float Jump, Sink, Holds, Speed; }

        public static IEnumerator Run(DriveCheck check, bool climbs)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            check.Report("the truck sinks as it always did until somebody asks", !_truck.SteadySinking, "");
            Time.timeScale = 8f;
            Grounds grounds = Object.FindFirstObjectByType<RouteMap>().land.Grounds;
            _table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _table.transform.localScale = new Vector3(60f, 1f, Long);
            var zone = _table.AddComponent<SurfaceZone>();
            var setup = _truck.GetComponent<TruckSetup>();
            float worstBefore = 0f, worstAfter = 0f;
            int compared = 0, lower = 0;
            foreach ((string name, Surface on) in new[] { ("sand", grounds.Of(Ground.Sand)), ("mud", grounds.Mud), ("deep mud", grounds.DeepMud) })
                foreach (int preset in new[] { 0, 1, 3 })
                    foreach (float load in new[] { 0f, 3200f })
                    {
                        zone.surface = on;
                        setup.Use(SuspensionPreset.All[preset]);
                        _truck.SetLoad(load);
                        string what = $"{name}, {SuspensionPreset.All[preset].Name} {SuspensionPreset.All[preset].Pressure:0.0} bar, {load:0} kg";
                        if (climbs)
                        {
                            var steepest = new int[2];
                            for (int way = 0; way < 2; way++)
                            {
                                _truck.SteadySinking = way == 1;
                                yield return Steepest(s => steepest[way] = s);
                            }
                            compared++;
                            if (steepest[1] < steepest[0]) lower++;
                            Debug.Log($"DRIVECHECK sinking, steepest climb from standing, low range, all wheels locked, {what}: {steepest[0]} %, on trial {steepest[1]} %");
                            continue;
                        }
                        string told = "";
                        foreach (float pace in new[] { 1.5f, 3f, 4.5f, 6f, 99f })
                        {
                            var rides = new Ride[2];
                            for (int way = 0; way < 2; way++)
                            {
                                _truck.SteadySinking = way == 1;
                                yield return Over(pace, r => rides[way] = r);
                            }
                            Ride a = rides[0], b = rides[1];
                            told += $"{(pace > 50f ? "flat out" : $"{pace:0.0} m/s")}: reaches {a.Speed:0.0} {b.Speed:0.0} m/s, jumps {a.Jump / 1000f:0.0} {b.Jump / 1000f:0.0} kN, deep {a.Sink * 100f:0.0} {b.Sink * 100f:0.0} cm, holds {a.Holds * 100f:0.0} {b.Holds * 100f:0.0} %; ";
                            worstBefore = Mathf.Max(worstBefore, a.Jump);
                            worstAfter = Mathf.Max(worstAfter, b.Jump);
                            compared++;
                        }
                        Debug.Log($"DRIVECHECK sinking, {what}, today and on trial: {told}");
                    }
            _truck.SteadySinking = false;
            _truck.SetLoad(0f);
            Object.Destroy(_table);
            if (climbs) check.Report("the steepest climbs were found both ways", compared == 18, $"{lower} of {compared} are lower on trial");
            else check.Report("on level soft ground the wheels jump with every step today and not on trial", worstBefore > 20000f && worstAfter < 2000f, $"{worstBefore / 1000f:0.0} kN at worst, on trial {worstAfter / 1000f:0.0}, in {compared} drives each");
            Time.timeScale = 1f;
        }

        private static void Place(float slope)
        {
            Quaternion turn = Quaternion.Euler(-Mathf.Atan(slope) * Mathf.Rad2Deg, 0f, 0f);
            _table.transform.SetPositionAndRotation(new Vector3(0f, High + Long, 0f), turn);
            Physics.SyncTransforms();
            Vector3 start = _table.transform.position + turn * new Vector3(0f, 1.8f, -Long * 0.5f + 20f);
            _truck.MoveTo(start, 0f);
            var body = _truck.GetComponent<Rigidbody>();
            body.position = _truck.transform.position = start;
            body.rotation = _truck.transform.rotation = turn;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        private static void Give(float drive, bool low, bool hand = false)
        {
            _truck.Input = new DriverInput { Drive = drive, Handbrake = hand, AllWheelDrive = true, DiffLock = low, Mode = low ? GearMode.Low : GearMode.Auto };
            _truck.SteerInput = Mathf.Clamp(-_truck.transform.position.x * 0.05f - _truck.transform.forward.x, -0.5f, 0.5f);
        }

        /// <summary>At a steady pace, or as fast as it goes: means of the last seconds.</summary>
        private static IEnumerator Over(float pace, Action<Ride> found)
        {
            var step = new WaitForFixedUpdate();
            Place(0f);
            for (int i = 0; i < 300; i++) { Give(0f, false, true); yield return step; }
            int first = pace > 50f ? 3000 : 1000, last = first + 500, counted = 0;
            float all = 0f, was = 0f, before = 0f, tilt = 0f, tiltWas = 0f, tiltBefore = 0f;
            double jump = 0, sink = 0, holds = 0, speed = 0;
            for (int n = 0; n < last; n++)
            {
                Give(pace > 50f ? 1f : Mathf.Clamp(0.35f + (pace - _truck.Speed) * 0.8f, 0f, 1f), false);
                yield return step;
                (before, was, all) = (was, all, 0f);
                (tiltBefore, tiltWas, tilt) = (tiltWas, tilt, 0f);
                float deep = 0f, back = 0f;
                for (int i = 0; i < _truck.WheelCount; i++)
                {
                    Wheel w = _truck.Wheels[i];
                    all += w.Load;
                    tilt += i % 2 == 0 ? -w.Load : w.Load;
                    deep += w.Sink / _truck.WheelCount;
                    back += -w.PushBack + w.Surface.RollingResistance * w.Load;
                }
                if (n < first) continue;
                float up = (all - 2f * was + before) * 0.25f, side = (tilt - 2f * tiltWas + tiltBefore) * 0.25f;
                jump += (double)up * up + (double)side * side;
                sink += deep;
                holds += back;
                speed += _truck.Speed;
                counted++;
            }
            float weight = _truck.GetComponent<Rigidbody>().mass * Mathx.Gravity;
            found(new Ride { Jump = (float)Math.Sqrt(jump / counted), Sink = (float)(sink / counted), Holds = (float)(holds / counted / weight), Speed = (float)(speed / counted) });
        }

        /// <summary>The steepest slope, in whole percent, on which it gets 5 m further from standing within 20 s.</summary>
        private static IEnumerator Steepest(Action<int> found)
        {
            var step = new WaitForFixedUpdate();
            int low = 0, high = 80;
            while (high - low > 1)
            {
                int slope = (low + high) / 2;
                Place(slope / 100f);
                for (int i = 0; i < 200; i++) { Give(0f, true, true); yield return step; }
                Vector3 from = _truck.transform.position;
                float went = 0f;
                for (int i = 0; i < 2000 && went < 5f && went > -3f; i++)
                {
                    Give(1f, true);
                    yield return step;
                    went = Vector3.Dot(_truck.transform.position - from, _table.transform.forward);
                }
                if (went >= 5f) low = slope;
                else high = slope;
            }
            found(low);
        }
    }
}
#endif
