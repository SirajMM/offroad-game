#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Fuel that weighs and can run out, on trial, docs/plans/engine-stall.md: the setting, the weight on each wheel against <see cref="WeightByHand"/>, and an engine that dies of an empty tank on the
    /// road and on a hill. The rules by themselves are tested without Unity, in FuelTests; what a saved game does in "save-fuel".
    /// </summary>
    internal static class FuelCheck
    {
        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();
        private static TruckController _truck;
        private static Rigidbody _body;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var trials = Object.FindFirstObjectByType<DriveTrials>();
            var track = Object.FindFirstObjectByType<TestTrack>();
            VehicleSpec v = track.vehicle.Copy();
            Time.timeScale = 5f;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            float kerb = _body.mass;
            Vector3 middle = _body.centerOfMass;

            // The setting: off, one that counts, one that weighs.
            bool off = trials.Tank == null && _truck.Fuel == null;
            Options.Set(Option.FuelTank, 1);
            trials.Burned = FuelTank.Usual;
            yield return Go(new DriverInput { Drive = 1f }, 3f);
            check.Report("a tank that counts changes nothing, not even an empty one", off && trials.Tank != null && _truck.Fuel == null && _body.mass == kerb && _body.centerOfMass == middle && !_truck.State.Stalled && _truck.Speed > 1f, $"{_body.mass:0.0} kg, {_truck.Speed * 3.6f:0} km/h");
            trials.Burned = 0f;
            Options.Set(Option.FuelTank, 2);
            check.Report("a full one weighs what the truck always weighed", _truck.Fuel == trials.Tank && _body.mass == kerb && _body.centerOfMass == middle, $"{_body.mass:0.0} kg");

            // Weight on each wheel, level, with 300, 150 and nothing left, empty and with a cargo.
            var bed = Object.FindFirstObjectByType<CargoBed>();
            bed.slides = false;
            string told = "";
            bool right = true;
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.transform.position = new Vector3(0f, 200f, -3f);
            plate.transform.localScale = new Vector3(40f, 1f, 40f);
            plate.AddComponent<SurfaceZone>().surface = track.grounds.Copy().Get("asphalt");
            Physics.SyncTransforms();
            foreach (int cargo in new[] { -1, 3 })
            {
                Cargo c = cargo < 0 ? null : track.cargo.Copy().All[cargo];
                if (c != null) bed.Show(c, 1f); else bed.Clear();
                foreach (float used in new[] { 0f, 150f, 299.9f })
                {
                    trials.Burned = used;
                    _truck.MoveTo(new Vector3(0f, 200.6f, -3f), 0f);
                    yield return Go(new DriverInput { Handbrake = true, Mode = GearMode.Neutral }, 5f);
                    float gone = trials.Tank.Gone, worst = 0f;
                    var hand = new WeightByHand(v, _truck.suspension, c?.Mass ?? 0f, c?.Height ?? 0f, false, gone);
                    string row = "";
                    for (int i = 0; i < _truck.WheelCount; i++)
                    {
                        worst = Mathf.Max(worst, Mathf.Abs(_truck.Wheels[i].Load / (float)hand.Load[i] - 1f));
                        row += $" {_truck.Wheels[i].Load / 1000f:0.00}/{hand.Load[i] / 1000.0:0.00}";
                    }
                    right &= worst < 0.01f && Mathf.Abs(_body.mass - (kerb + (c?.Mass ?? 0f) - gone)) < 0.01f;
                    told += $"{c?.Id ?? "empty"}, {gone:0} kg gone, at most {worst * 100f:0.0} % off, kN in the game/by hand:{row}; ";
                }
            }
            check.Report("what is burned is missing on each wheel as worked out", right, told);
            bed.Clear();
            bed.slides = null;
            Object.Destroy(plate);

            // It runs dry on the way, on the flat with the truck's own gears.
            trials.Burned = 0f;
            yield return Place(new Vector3(-50f, 0.3f, -20f));
            yield return Go(new DriverInput { Drive = 1f, AllWheelDrive = true }, 5f);
            float speed = _truck.Speed, before = trials.Tank.Used;
            trials.Burned = FuelTank.Usual - 0.004f; // the pedal is down: this is gone within a second
            Vector3 from = _body.position;
            float dry = 0f, stands = 0f;
            for (; stands < 90f && (!_truck.State.Stalled || Mathf.Abs(_truck.Speed) > 0.05f); stands += Time.fixedDeltaTime)
            {
                yield return Go(new DriverInput { Drive = 1f, AllWheelDrive = true }, 0.01f);
                if (!trials.Tank.Empty) dry = stands;
            }
            yield return null;
            yield return null;
            check.Report("on the road the tank runs dry, the engine dies, the truck rolls to a stop, and the player is told", before > 0f && dry > 0f && dry < 5f && _truck.State.Stalled && _truck.State.FuelRate == 0f && stands < 60f && Notice.Now == Texts.TankEmpty,
                $"dry after {dry:0.0} s at {speed * 3.6f:0} km/h, stands after {stands:0.0} s and {Vector3.Distance(from, _body.position):0} m");
            check.TakePicture("fuel-1-dry", _truck.transform.position + new Vector3(-9f, 3f, -5f), _truck.transform.position + Vector3.up);
            bool never = true, turned = false;
            for (int n = 0; n < 2; n++)
            {
                yield return Go(new DriverInput { AllWheelDrive = true }, 1f);
                for (int i = 0; i < 200; i++)
                {
                    yield return Go(new DriverInput { Drive = 1f, AllWheelDrive = true }, 0.01f);
                    never &= _truck.State.Stalled;
                    turned |= _truck.State.Starting;
                }
            }
            // Setting it down starts an engine; not this one.
            _truck.Recover();
            yield return Go(new DriverInput(), 5f);
            check.Report("the starter turns it in vain, and to put the truck back does not help", never && turned && _truck.State.Stalled, "");

            // On the hill of 25 degrees the brake holds it, as after a stall.
            trials.Burned = 0f;
            yield return Place(new Vector3(34f, 0.3f, 4f));
            for (int i = 0; i < 2500 && _truck.transform.position.y < 3f; i++) yield return Go(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 0.01f);
            float high = _truck.transform.position.y;
            trials.Burned = FuelTank.Usual;
            yield return Go(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 10f);
            float held = _truck.transform.position.y;
            yield return Go(new DriverInput { AllWheelDrive = true }, 5f);
            check.Report("dry on the hill it stands and does not run away", high > 2.9f && _truck.State.Stalled && held > high - 1f && Mathf.Abs(_truck.transform.position.y - held) < 0.1f, $"at a height of {high:0.0} m, then {held:0.0}, 5 s later {_truck.transform.position.y:0.00}");

            // Out of it by the setting: the engine runs again, and the truck weighs what it did.
            Options.Set(Option.FuelTank, 0);
            yield return Go(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 5f);
            check.Report("switched off it runs again and weighs as ever", _truck.Fuel == null && !_truck.State.Stalled && _body.mass == kerb && _truck.transform.position.y > held + 0.5f, $"{_truck.transform.position.y - held:0.0} m higher, {_body.mass:0.0} kg");
            Time.timeScale = 1f;
        }

        private static IEnumerator Place(Vector3 at)
        {
            _truck.MoveTo(at, 0f);
            yield return Go(new DriverInput { Handbrake = true }, 3f);
        }

        private static IEnumerator Go(DriverInput input, float seconds)
        {
            for (float s = 0f; s < seconds - 1e-4f; s += Time.fixedDeltaTime)
            {
                _truck.Input = input;
                _truck.SteerInput = 0f;
                yield return Next;
            }
        }
    }
}
#endif
