#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The trials of <see cref="DriveTrials"/> in the real game: off until asked for, each alone, and off again. What they are worth in figures is tested without
    /// Unity, in TyreLoadTests and StallTests.
    /// </summary>
    internal static class DriveTrialsCheck
    {
        private static TruckController _truck;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var trials = Object.FindFirstObjectByType<DriveTrials>();
            var trailer = Object.FindFirstObjectByType<TrailerUse>();
            Time.timeScale = 5f;
            string keys = Options.Keys;
            Options.Keys = "TrialsTest.";
            Options.Forget();
            bool Off() => trials != null && _truck.tyre.LoadLoss == 0f && _truck.tyre.ReferenceLoad == 0f && !_truck.CanStall && !_truck.SteadySinking && trials.Tank == null;
            check.Report("nothing of it is on until somebody asks", Off(), "");
            if (trials == null || trailer == null) yield break;

            // Grip by load, for the truck and for a trailer that is there already or comes later.
            _truck.SetLoad(3200f);
            float full = 0f, fullOn = 0f, empty = 0f, emptyOn = 0f;
            yield return Stop(d => full = d);
            Options.Set(Option.LoadGrip, 1);
            bool truckOn = _truck.tyre.LoadLoss == TyreModel.PublishedLoss && _truck.tyre.ReferenceLoad == TyreModel.ComparedLoad;
            yield return Stop(d => fullOn = d);
            _truck.SetLoad(0f);
            yield return Stop(d => emptyOn = d);
            Options.Set(Option.Trailer, 1);
            yield return null;
            bool later = trailer.Trailer != null && trailer.Trailer.spec.Tyre.LoadLoss == TyreModel.PublishedLoss;
            Options.Set(Option.LoadGrip, 0);
            bool trailerOff = trailer.Trailer != null && trailer.Trailer.spec.Tyre.LoadLoss == 0f;
            Options.Set(Option.LoadGrip, 1);
            bool already = trailer.Trailer != null && trailer.Trailer.spec.Tyre.LoadLoss == TyreModel.PublishedLoss;
            Options.Set(Option.LoadGrip, 0);
            Options.Set(Option.Trailer, 0);
            yield return Stop(d => empty = d);
            check.Report("grip by load: the setting reaches truck and trailer, whichever comes first, and leaves them again", truckOn && later && trailerOff && already && Off(), $"{truckOn} {later} {trailerOff} {already}");
            check.Report("the light truck gains by it on gravel, the loaded one hardly changes", emptyOn < empty && Mathf.Abs(fullOn / full - 1f) < 0.05f && fullOn != full,
                $"from 30 km/h, empty {empty:0.00} m, with it {emptyOn:0.00}; loaded {full:0.00} m, with it {fullOn:0.00}");

            // Stalling, on the hill of 25 degrees, 47 %. Loaded, the second gear is worth 33 %; the first carries it up.
            _truck.SetLoad(3200f);
            float reached = 0f;
            bool stalled = false;
            var second = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Hold = 2 };
            yield return Climb(second, (h, s) => (reached, stalled) = (h, s));
            check.Report("today no gear stalls the engine", !stalled, $"in second {reached:0.0} m up the hill");
            Options.Set(Option.GearsByHand, 1);
            bool byHand = !_truck.CanStall;
            Options.Set(Option.GearsByHand, 2);
            yield return Climb(second, (h, s) => (reached, stalled) = (h, s));
            check.Report("with the trial the second gear dies on the hill, and the player is told", byHand && stalled && _truck.State.EngineLoad == 0f && Notice.Now == Texts.EngineStalled, $"{reached:0.0} m up, {_truck.State.EngineRpm:0} rpm");
            check.TakePicture("trials-1-stalled", _truck.transform.position + new Vector3(-9f, 3f, -5f), _truck.transform.position + Vector3.up);
            Vector3 stood = _truck.transform.position;
            yield return Drive(new DriverInput { AllWheelDrive = true, Hold = 1 }, 3f);
            float rolled = (_truck.transform.position - stood).magnitude, high = _truck.transform.position.y;
            bool waits = _truck.State.Stalled;
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Hold = 1 }, 8f);
            check.Report("let go it stands there; pressed again in first it starts and climbs on", waits && rolled < 1f && !_truck.State.Stalled && _truck.transform.position.y > high + 1f, $"moved {rolled * 100f:0} cm, then {_truck.transform.position.y - high:0.0} m higher");

            // Starting off on that hill in third, with nothing to carry it up.
            _truck.MoveTo(new Vector3(34f, 0.3f, 14f), 0f);
            yield return Drive(new DriverInput { AllWheelDrive = true, Hold = 1 }, 1f);
            for (int i = 0; i < 1500 && _truck.transform.position.y < 3f; i++) yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Hold = 1 }, 0.01f);
            for (int i = 0; i < 300 && _truck.Speed > 0.3f; i++) yield return Drive(new DriverInput { Drive = -1f, AllWheelDrive = true, Hold = 1 }, 0.01f);
            yield return Drive(new DriverInput { Handbrake = true, AllWheelDrive = true, Hold = 3 }, 2f);
            Vector3 stands = _truck.transform.position;
            float slips = 0f;
            for (; slips < 20f && !_truck.State.Stalled; slips += Time.fixedDeltaTime) yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Hold = 3 }, 0.01f);
            check.Report("starting off on it in third, the clutch does not slip for ever: the engine stalls", stands.y > 2f && _truck.State.Stalled && slips > 2f && slips < 12f, $"at a height of {stands.y:0.0} m, after {slips:0.0} s, moved {(_truck.transform.position - stands).magnitude:0.0} m");
            Options.Set(Option.GearsByHand, 0);
            Options.Set(Option.SteadySinking, 1);
            bool steady = _truck.SteadySinking;
            Options.Set(Option.SteadySinking, 0);
            check.Report("steady sinking follows its setting", steady && !_truck.SteadySinking, "");

            // The tank.
            Options.Set(Option.FuelTank, 1);
            FuelTank tank = trials.Tank;
            float before = tank != null ? tank.Used : -1f, sum = 0f;
            _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            for (int i = 0; i < 1000; i++)
            {
                yield return Drive(new DriverInput { Drive = 1f }, 0.01f);
                sum += _truck.State.FuelRate * Time.fixedDeltaTime / 3600f;
            }
            float used = tank != null ? tank.Used - before : 0f;
            check.Report("the tank counts what the engine burns", tank != null && used > 0.001f && Mathf.Abs(used / sum - 1f) < 0.02f, $"{used:0.0000} l in 10 s, added up here {sum:0.0000}");
            Options.Set(Option.FuelTank, 0);
            check.Report("and everything can be switched off again", Off(), "");
            Options.Forget();
            Options.Keys = keys;
            Time.timeScale = 1f;
        }

        /// <summary>How far it takes from 30 km/h to standing, m.</summary>
        private static IEnumerator Stop(System.Action<float> found)
        {
            _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            for (int i = 0; i < 4000 && _truck.Speed * 3.6f < 30f; i++) yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true }, 0.01f);
            float way = 0f, had = _truck.Speed;
            for (int i = 0; i < 1500 && _truck.Speed > 0.05f; i++)
            {
                yield return Drive(new DriverInput { Drive = -1f, AllWheelDrive = true }, 0.01f);
                way += _truck.Speed * Time.fixedDeltaTime;
            }
            found(way * (30f / 3.6f) * (30f / 3.6f) / (had * had)); // the last step before was a hair too fast, not always by the same
        }

        private static IEnumerator Climb(DriverInput input, System.Action<float, bool> found)
        {
            _truck.MoveTo(new Vector3(34f, 0.3f, 4f), 0f);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            float highest = 0f;
            for (int i = 0; i < 2500 && !_truck.State.Stalled && _truck.transform.position.z < 42f; i++)
            {
                yield return Drive(input, 0.01f);
                highest = Mathf.Max(highest, _truck.transform.position.y);
            }
            found(highest, _truck.State.Stalled);
            yield return null;
            yield return null;
        }

        private static IEnumerator Drive(DriverInput input, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float s = 0f; s < seconds - 1e-4f; s += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = 0f;
                yield return step;
            }
        }
    }
}
#endif
