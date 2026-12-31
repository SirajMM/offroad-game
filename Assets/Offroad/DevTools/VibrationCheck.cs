#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>"vibration": when the hand would feel something while the real truck drives. The phone itself is left out; the pattern alone is held by TouchTests.</summary>
    internal static class VibrationCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            while (!WarmUp.Done) yield return null;
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var land = Object.FindFirstObjectByType<RouteGuide>().land;
            var it = Object.FindFirstObjectByType<PhoneTouch>();
            check.Report("the truck can be felt", it != null, "");
            if (it == null) yield break;
            string keys = Options.Keys;
            Options.Keys = "VibrationTest.";
            Options.Forget();
            var told = new List<(float At, Core.Touch What)>();
            it.Instead = what => told.Add((Time.fixedTime, what));
            string Said() => $"{told.Count(t => t.What == Core.Touch.Hard)} hard, {told.Count(t => t.What == Core.Touch.Middle)} middle, {told.Count(t => t.What == Core.Touch.Light)} light";
            var step = new WaitForFixedUpdate();
            IEnumerator Drive(DriverInput how, float seconds)
            {
                for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) { truck.Input = how; truck.SteerInput = 0f; yield return step; }
            }
            IEnumerator Put(float x, float z, float up)
            {
                truck.MoveTo(new Vector3(x, land.Height(x, z) + up, z), 0f);
                yield return null;
            }
            var stand = new DriverInput { Handbrake = true, Mode = GearMode.Auto };
            var go = new DriverInput { Drive = 1f, Mode = GearMode.Auto };

            yield return Put(-60f, -40f, 0f);
            yield return Drive(stand, 3f);
            told.Clear();
            yield return Put(-60f, -40f, 1.6f);
            yield return Drive(stand, 3f);
            check.Report("nothing is felt until somebody asks", told.Count == 0, Said());

            Options.Set(Option.Vibration, 1);
            yield return Drive(stand, 5f);
            check.Report("a truck that stands is not felt", told.Count == 0, Said());
            yield return Put(-60f, -40f, 1.6f);
            yield return Drive(stand, 3f);
            check.Report("dropped from above, it is a blow", told.Count >= 1 && told.Count <= 4 && told.Max(t => t.What) >= Core.Touch.Middle, Said());

            yield return Put(-60f, -40f, 0f);
            yield return Drive(stand, 3f);
            told.Clear();
            yield return Drive(new DriverInput { Drive = 0.5f, Mode = GearMode.Auto, AllWheelDrive = true }, 8f);
            check.Report("plain driving is not felt", told.Count <= 1, $"{Said()} in 8 s, {truck.State.Speed * 3.6f:0} km/h at the end");

            yield return Put(0f, 57f, 0f);
            yield return Drive(stand, 3f);
            told.Clear();
            yield return Drive(go, 12f);
            float nearest = told.Zip(told.Skip(1), (a, b) => b.At - a.At).DefaultIfEmpty(9f).Min();
            check.Report("stuck with spinning wheels it is felt, now and then", told.Count >= 3 && told.Count <= 20 && nearest >= TouchEar.Gap - 0.011f, $"{Said()} in 12 s, never closer than {nearest:0.00} s");
            Options.Forget();
            Options.Keys = keys;
            it.Instead = null;
        }
    }
}
#endif
