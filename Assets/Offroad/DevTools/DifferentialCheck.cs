#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The kinds of differential of docs/plans/differentials.md beside each other, driven: cross ruts that lift wheels, a slope with ice under one side, and a bend on asphalt.
    /// What each does by itself is worked out without Unity, in DifferentialTests.
    /// </summary>
    internal static class DifferentialCheck
    {
        private static TruckController _truck;
        private static Rigidbody _body;
        private static readonly List<GameObject> Things = new List<GameObject>();

        private static readonly string[] Names = { "today", "open", "plates", "sensing", "locked" };

        private static DrivelineSpec Kind(string name)
        {
            int axles = _truck.axles.Length;
            switch (name)
            {
                case "open": return DrivelineSpec.Of(new DifferentialSpec(), axles);
                case "plates": return DrivelineSpec.Of(DrivelineSpec.UsualPlates, axles);
                case "sensing": return DrivelineSpec.Of(DrivelineSpec.UsualSensing, axles);
                case "locked": return DrivelineSpec.Of(new DifferentialSpec { Kind = DifferentialKind.Locked }, axles);
                default: return null;
            }
        }

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f;
            GroundList grounds = Object.FindFirstObjectByType<TestTrack>().grounds.Copy();

            bool off = _truck.Differentials == null;
            Options.Set(Option.Differentials, 1);
            bool plates = _truck.Differentials != null && _truck.Differentials.Middle == null && _truck.Differentials.Axles[0].Kind == DifferentialKind.Plates;
            Options.Set(Option.Differentials, 2);
            bool sensing = _truck.Differentials != null && _truck.Differentials.Middle != null && _truck.Differentials.Rear.Kind == DifferentialKind.Sensing;
            Options.Set(Option.Differentials, 0);
            check.Report("other differentials are off until asked for, follow their setting, and go again", off && plates && sensing && _truck.Differentials == null, $"{off} {plates} {sensing}");

            // Cross ruts: blocks left and right in turn, so high that wheels leave the ground.
            for (int i = 0; i < 8; i++) Block(new Vector3(-50f + (i % 2 == 0 ? -1.05f : 1.05f), 0.02f, 60f + i * 2.65f), new Vector3(1.2f, 1f, 1.2f), Quaternion.identity, grounds.Get("rock"));
            var far = new float[Names.Length];
            string told = "";
            for (int k = 0; k < Names.Length; k++)
            {
                _truck.Differentials = Kind(Names[k]);
                yield return Place(new Vector3(-50f, 0.3f, 54f));
                float from = _truck.transform.position.z, spun = 0f;
                int air = 0;
                for (int i = 0; i < 1500; i++)
                {
                    yield return Step(new DriverInput { Drive = 0.35f, Mode = GearMode.Low }, 0f);
                    for (int w = 0; w < 6; w++)
                    {
                        WheelState wheel = _truck.WheelState(w);
                        if (!wheel.Grounded) air++;
                        if (w > 1) spun = Mathf.Max(spun, Mathf.Abs(wheel.TreadSpeed - _truck.Speed));
                    }
                }
                far[k] = _truck.transform.position.z - from;
                told += $"{Names[k]} {far[k]:0.0} m, a wheel up to {spun:0.0} m/s too fast, in the air {air / 15f / 6f:0} %; ";
                if (k == 2) check.TakePicture("differentials-1-cross-ruts", _truck.transform.position + new Vector3(-8f, 2.5f, 6f), _truck.transform.position);
            }
            check.Report("over cross ruts with rear drive the kinds that hold a spinning wheel get further than open ones", far[1] < far[4] && far[2] > far[1] - 0.1f && far[3] > far[1] - 0.1f && Mathf.Abs(far[1] - far[0]) < 0.5f, told);
            Clear();

            // A slope of 20 %, ice on the left.
            Quaternion tilt = Quaternion.Euler(-Mathf.Atan(0.20f) * Mathf.Rad2Deg, 0f, 0f);
            Block(new Vector3(-52f, 3f, 80f), new Vector3(4f, 1f, 60f), tilt, grounds.Get("ice"));
            Block(new Vector3(-48f, 3f, 80f), new Vector3(4f, 1f, 60f), tilt, grounds.Get("gravel"));
            told = "";
            bool left = true;
            for (int k = 0; k < Names.Length; k++)
            {
                _truck.Differentials = Kind(Names[k]);
                yield return OnSlope(tilt);
                for (int w = 0; w < 6; w++) left &= _truck.Wheels[w].Surface.Grip < 0.2f == (w % 2 == 0);
                float from = _truck.transform.position.z;
                for (int i = 0; i < 1000; i++) yield return Step(new DriverInput { Drive = 0.6f, AllWheelDrive = true, Mode = GearMode.Low }, Straight());
                far[k] = _truck.transform.position.z - from;
                told += $"{Names[k]} {far[k]:0.0} m; ";
            }
            check.Report("up 20 % with ice under the left wheels plates and torque sensing help, open does not get away", left && far[0] < 1f && far[1] < 1f && far[2] > far[1] + 0.5f && far[4] > 5f, told + "all-wheel drive, 10 s");
            Clear();

            // A bend on asphalt, wheels turned fully. The transfer case is what differs most here.
            Block(new Vector3(-45f, -0.42f, 130f), new Vector3(44f, 1f, 50f), Quaternion.identity, grounds.Get("asphalt"));
            var circle = new float[4];
            var pushes = new float[4];
            string[] ways = { "today, rear drive", "today, all-wheel drive", "middle differential, always all wheels", "middle differential locked by the switch" };
            told = "";
            for (int k = 0; k < 4; k++)
            {
                _truck.Differentials = k < 2 ? null : DrivelineSpec.Of(new DifferentialSpec(), _truck.axles.Length, new DifferentialSpec());
                yield return Place(new Vector3(-52f, 0.4f, 124f));
                float turned = 0f, went = 0f, drags = 0f;
                for (int i = 0; i < 1600; i++)
                {
                    yield return Step(new DriverInput { Drive = Mathf.Clamp((2f - _truck.Speed) * 0.8f, 0f, 1f), AllWheelDrive = k == 1 || k == 3, Mode = GearMode.Low }, 1f);
                    if (i < 800) continue;
                    turned += Mathf.Abs(_body.angularVelocity.y) * 0.01f;
                    went += _body.linearVelocity.magnitude * 0.01f;
                    for (int w = 0; w < 6; w++) { WheelState wheel = _truck.WheelState(w); drags += Mathf.Abs(wheel.ForceLong * (wheel.TreadSpeed - wheel.GroundSpeed)) * 0.01f; }
                }
                circle[k] = went / turned;
                pushes[k] = drags / went;
                told += $"{ways[k]}: {circle[k]:0.00} m, {pushes[k]:0} N lost along the wheels; ";
            }
            check.Report("in a bend on asphalt a middle differential turns as easily as rear drive, a rigid transfer case drags", Mathf.Abs(circle[2] / circle[0] - 1f) < 0.05f && pushes[2] < 0.3f * pushes[1] && Mathf.Abs(pushes[3] / pushes[1] - 1f) < 0.1f, told + "circle of the middle of the truck");
            Clear();
            _truck.Differentials = null;

            // Standing on that slope with every kind: nothing creeps, nothing trembles.
            Block(new Vector3(-52f, 3f, 80f), new Vector3(4f, 1f, 60f), tilt, grounds.Get("wet-earth"));
            Block(new Vector3(-48f, 3f, 80f), new Vector3(4f, 1f, 60f), tilt, grounds.Get("gravel"));
            told = "";
            bool still = true;
            foreach (string name in Names)
            {
                _truck.Differentials = Kind(name);
                yield return OnSlope(tilt);
                Vector3 stood = _body.position;
                float jump = 0f, last = _truck.WheelState(3).ForceLong;
                for (int i = 0; i < 500; i++)
                {
                    yield return Step(new DriverInput { AllWheelDrive = true, Mode = GearMode.Low }, 0f);
                    float now = _truck.WheelState(3).ForceLong;
                    jump = Mathf.Max(jump, Mathf.Abs(now - last));
                    last = now;
                }
                float moved = Vector3.Distance(stood, _body.position);
                told += $"{name} {moved * 1000f:0.0} mm, {jump:0} N from step to step; ";
                still &= moved < 0.02f && jump < 200f;
            }
            check.Report("standing on 20 % for 5 s nothing creeps or trembles", still, told);
            Clear();
            _truck.Differentials = null;
            Time.timeScale = 1f;
        }

        private static IEnumerator Place(Vector3 at)
        {
            _truck.MoveTo(at, 0f);
            for (int i = 0; i < 300; i++) yield return Step(new DriverInput { Handbrake = true }, 0f);
        }

        /// <summary>In the middle of the tilted blocks, between ice and ground, held by the hand brake until it stands.</summary>
        private static IEnumerator OnSlope(Quaternion tilt)
        {
            _truck.MoveTo(new Vector3(-50f, 0f, 72f), 0f);
            Vector3 top = new Vector3(-50f, 3f, 80f) + tilt * new Vector3(0f, 0.5f, -8f); // further down the field is higher than the blocks
            _body.position = _truck.transform.position = top + Vector3.up * 1.1f;
            _body.rotation = _truck.transform.rotation = tilt;
            Physics.SyncTransforms();
            for (int i = 0; i < 400; i++) yield return Step(new DriverInput { Handbrake = true, AllWheelDrive = true, DiffLock = true }, 0f);
        }

        /// <summary>A driver who keeps it straight, or the side that pulls would turn it off the slope.</summary>
        private static float Straight() => Mathf.Clamp(-Mathf.DeltaAngle(0f, _truck.transform.eulerAngles.y) * 0.15f - (_truck.transform.position.x + 50f) * 0.3f, -1f, 1f);

        private static void Block(Vector3 at, Vector3 size, Quaternion turn, Surface surface)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.SetPositionAndRotation(at, turn);
            block.transform.localScale = size;
            block.AddComponent<SurfaceZone>().surface = surface;
            Things.Add(block);
        }

        private static void Clear()
        {
            foreach (GameObject thing in Things) { thing.SetActive(false); Object.Destroy(thing); }
            Things.Clear();
        }

        private static readonly WaitForFixedUpdate Next = new WaitForFixedUpdate();

        private static IEnumerator Step(DriverInput input, float steer)
        {
            _truck.Input = input;
            _truck.SteerInput = steer;
            yield return Next;
        }
    }
}
#endif
