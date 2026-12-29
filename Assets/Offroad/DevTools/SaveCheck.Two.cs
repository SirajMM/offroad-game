#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// A truck that exists only here, with two axles and everything else different too. It has to drive, carry, pull and come back after
    /// a restart although no line of the game knows it. Its values are made up for the test and are no real truck's.
    /// </summary>
    internal partial class SaveCheck
    {
        private const string TwoAxles = "test-4x4";

        private static VehicleSpec Other() => new VehicleSpec
        {
            Id = TwoAxles, Name = "Test 4x4",
            KerbMass = 5200f, DesignMass = 7600f, CentreOfMass = new Point3(0.04f, 0.30f, 0.45f), DragArea = 5f, RollAssist = 0.08f,
            Steering = new SteeringSpec { LowSpeedAngle = 32f, HighSpeedAngle = 9f, HighSpeed = 20f, Rate = 60f },
            Axles = new[]
            {
                new AxleSpec { Z = 2.2f, MountHeight = 0.05f, TrackWidth = 1.95f, Steer = 1f, Drive = new AxleDrive { AlwaysDriven = false, Handbrake = false } },
                new AxleSpec { Z = -1.7f, MountHeight = 0.08f, TrackWidth = 1.80f, Steer = -0.15f, Drive = new AxleDrive { AlwaysDriven = true, Handbrake = true } },
            },
            Boxes = new[]
            {
                new BoxSpec { Centre = new Point3(0f, 0.25f, 0f), Size = new Point3(1.0f, 0.30f, 6.2f) },
                new BoxSpec { Centre = new Point3(0f, 1.30f, 1.6f), Size = new Point3(1.9f, 1.70f, 2.2f) },
                new BoxSpec { Centre = new Point3(0f, 1.00f, -1.4f), Size = new Point3(2.2f, 0.60f, 3.0f) },
            },
            Tyre = new TyreConfig
            {
                Radius = 0.48f, Width = 0.34f, Pressure = 3.0f, Inertia = 15f, Stiffness = 160000f, Damping = 6000f, RelaxationLength = 0.4f, SlideSpeed = 3f,
                SinkResistance = 0.5f, RutRelief = 0.5f, DigRate = 0.06f,
            },
            Powertrain = new PowertrainConfig
            {
                TorqueCurve = new[] { 220f, 400f, 480f, 460f, 380f, 220f }, IdleRpm = 750f, MaxRpm = 2900f, EngineInertia = 1.4f, DragAtZero = 25f, DragAtMax = 130f,
                ClutchTorque = 950f, ClutchStartRpm = 820f, ClutchFullRpm = 1200f, Gears = new[] { 6.4f, 3.8f, 2.4f, 1.6f, 1.15f, 0.85f }, ReverseGear = 6f, FinalDrive = 5.6f,
                LowRange = 2f, Efficiency = 0.9f, ShiftTime = 0.3f, ShiftCooldown = 0.8f, UpshiftRpm = 2400f, DownshiftRpm = 1100f, BrakeTorque = 6500f, HandbrakeTorque = 15000f,
                AutoHold = true, Substeps = 4,
            },
            Winch = new WinchSpec
            {
                Motor = new WinchConfig { MaxPull = 60000f, MaxHold = 80000f, LineSpeed = 1f, SlackSpeed = 2.5f, LetOutSpeed = 1f, MaxLength = 30f, MinLength = 2.5f, Stiffness = 180000f, Damping = 60000f },
                Fairlead = new Point3(0f, 0.55f, 3.3f), DrumTop = new Point3(0f, 0.6f, 3.1f), MaxAngle = 60f,
            },
            Bed = new BedSpec { Load = new Point3(0f, 1.05f, -1.3f), LogMass = 260f },
        };

        private IEnumerator Two()
        {
            // The scene names the asset, and no other can take its place from here. So the asset in memory gets other values for a while;
            // the file on the disk is not touched.
            Vehicle asset = Object.FindFirstObjectByType<TestTrack>().vehicle;
            string heavy = JsonUtility.ToJson(asset), heavyId = asset.Copy().Id;
            Earn(500);
            yield return Restart();
            VehicleSpec other = Other();
            _check.Report("the test truck is a truck", other.Problems().Count == 0, string.Join("; ", other.Problems()));
            JsonUtility.FromJsonOverwrite("{\"spec\":" + JsonUtility.ToJson(other) + "}", asset);
            string lent = JsonUtility.ToJson(asset);
            yield return Restart();

            _check.Report("progress made with another truck: the money stays, this one stands at the start", _run.Delivery.Money == 500 && _truck.type == TwoAxles && Mathf.Abs(_body.position.x) < 0.5f && Mathf.Abs(_body.position.z + 20f) < 0.5f, $"{_run.Delivery.Money}, at {_body.position.x:0.0} {_body.position.z:0.0}");
            string wanted = VehicleCheck.Values(other), built = VehicleCheck.Values(_truck);
            other.Tyre.Pressure = _truck.tyre.Pressure; // the player's setup
            _run.GiveUp(); _setup.SetLogs(0);
            _check.Report("it is built with every value of its description", VehicleCheck.Values(other) == VehicleCheck.Values(_truck) && _truck.Wheels.Count == 4 && wanted.Length > 1000, $"{built.Split('\n').Length - 1} values, {_truck.Wheels.Count} wheels, {_body.mass / 1000f:0.0} t");

            yield return Put(-60f, -40f, 0f);
            float carried = 0f, most = 0f, sprung = 0f;
            for (int i = 0; i < _truck.Wheels.Count; i++) { carried += _truck.Wheels[i].Load; most = Mathf.Max(most, _truck.Wheels[i].Load); sprung = Mathf.Max(sprung, _truck.Compression(i)); }
            float weight = _body.mass * Mathx.Gravity;
            _check.Report("its four wheels carry it", Down() == 4 && Mathf.Abs(carried / weight - 1f) < 0.02f && most < weight * 0.4f && sprung < 0.8f, $"{carried / 1000f:0.0} of {weight / 1000f:0.0} kN, the heaviest {most / 1000f:0.0} kN, springs {sprung * 100f:0} % in");

            Vector3 from = _body.position;
            float fastest = 0f;
            for (int i = 0; i < 12; i++) { yield return Drive(new DriverInput { Drive = 1f, Mode = GearMode.Auto }, 1f); fastest = Mathf.Max(fastest, _truck.Speed); }
            float way = (_body.position - from).magnitude;
            yield return Drive(new DriverInput { Drive = -1f, Mode = GearMode.Auto }, 0.5f);
            for (int i = 0; i < 20 && _truck.Speed > 0.7f; i++) yield return Drive(new DriverInput { Drive = -1f, Mode = GearMode.Auto }, 0.25f);
            bool stopped = _truck.Speed < 0.8f;
            _check.Report("it drives off and stops", way > 40f && fastest > 8f && stopped && Vector3.Angle(_truck.transform.up, Vector3.up) < 5f, $"{way:0} m in 12 s, {fastest * 3.6f:0} km/h");

            yield return Put(-60f, -40f, 0f);
            float yaw = _truck.transform.eulerAngles.y;
            var step = new WaitForFixedUpdate();
            _input.enabled = false;
            for (float t = 0f; t < 4f; t += Time.fixedDeltaTime) { _truck.Input = new DriverInput { Drive = 0.4f, Mode = GearMode.Auto }; _truck.SteerInput = 1f; yield return step; }
            _input.enabled = true;
            float turned = Mathf.DeltaAngle(yaw, _truck.transform.eulerAngles.y);
            _check.Report("it steers to the right with both axles", turned > 15f, $"{turned:0} degrees in 4 s");

            yield return Put(34f, 13f, 0f, 3f);
            float foot = _body.position.y;
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low }, 14f);
            _check.Report("it climbs the 25 degree hill with all wheels", _body.position.y > foot + 4f, $"{_body.position.y - foot:0.0} m up");

            yield return Load(0);
            _check.Report("cargo adds its weight to this truck", Mathf.Abs(_body.mass - other.KerbMass - _run.Delivery.Job.Cargo.Mass) < 1f && Mathf.Abs(_truck.loadPosition.z - other.Bed.Load.Z) < 1e-4f, $"{_body.mass / 1000f:0.0} t");
            yield return Put(34f, 30f, 0f, 6f, true);
            yield return Same("two axles, on the 25 degree hill, with cargo");
            _run.GiveUp(); _setup.SetLogs(0);
            _save.SaveNow();
            yield return Restart(); // the clock of a job that was given up stays until the next one
            yield return Put(-20f, 50f, 15f);
            yield return Same("two axles, on the rocks");
            yield return HangOnHill();
            _check.Report("its own winch holds it on the 35 degree hill", _winch.Hooked && _winch.config.MaxPull == 60000f && _winch.Tension > 20000f && _winch.Tension < 80000f, $"{_winch.Tension / 1000f:0} kN");
            yield return Same("two axles, hanging on the winch on the 35 degree hill");

            string type = null;
            _save.SaveNow();
            Edit(d => type = d.Vehicles[0].Type + ", " + d.Vehicles[0].Id + ", " + d.Vehicles.Count);
            _check.Report("the file names its kind", type == TwoAxles + ", truck-1, 1", type);
            _setup.Use(SuspensionPreset.All[2]);
            _truck.suspension.Travel = 0.31f; _truck.tyre.Pressure = 1.1f; _truck.powertrain.Gears[0] = 9f; _truck.axles[0].drive.Handbrake = true; _winch.config.MaxPull = 1f;
            _check.Report("playing with a truck never changes its description", JsonUtility.ToJson(asset) == lent, "");

            JsonUtility.FromJsonOverwrite(heavy, asset);
            yield return Restart();
            _check.Report("the usual truck is back, whole", _truck.type == heavyId && _truck.Wheels.Count == 6 && JsonUtility.ToJson(asset) == heavy, _truck.type);
        }

        private void Earn(int money)
        {
            _run.SetProgress(money, 1, _ => 0);
            _save.SaveNow();
        }
    }
}
#endif
