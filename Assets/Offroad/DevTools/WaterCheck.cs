#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Water, on trial: a level of water over flat ground, still and flowing, against figures worked out by hand. It has no look.</summary>
    internal static class WaterCheck
    {
        private static TruckController _truck;
        private static TruckInWater _wet;
        private static Waters _pool;
        private static Rigidbody _body;

        public static IEnumerator Run(DriveCheck check)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            _truck.GetComponent<TruckSetup>().SetLogs(0);
            Time.timeScale = 5f;
            _wet = _truck.gameObject.AddComponent<TruckInWater>();
            _wet.parts = Wading.Parts(Object.FindFirstObjectByType<TestTrack>().vehicle.Copy());
            _wet.intake = new Vector3(0.6f, 0.7f, 2.6f); // under the bonnet, about 1.6 m above the ground
            _pool = new GameObject("Water of the test").AddComponent<Waters>();
            _pool.area = new Rect(-80f, -50f, 160f, 260f);
            var idle = new DriverInput { FreeRoll = true };

            float dry = 0f;
            foreach (float depth in new[] { 0f, 0.76f, 1.2f })
            {
                yield return Set(depth, Vector3.zero);
                yield return Drive(idle, 5f);
                float on = On();
                if (depth == 0f) { dry = on; continue; }
                check.Report($"{depth:0.00} m of still water takes weight off the wheels", Mathf.Abs(dry - on - _wet.Lift) < 0.01f * dry && _wet.Lift > 0.1f * dry, $"{on / 9.81f:0} of {dry / 9.81f:0} kg left on them, lifted {_wet.Lift / 9.81f:0} kg");
            }

            // Rolling out: water against the hand calculation, at the depth that is published for such trucks.
            yield return Set(0f, Vector3.zero);
            yield return Reach(7f);
            float first = _truck.Speed;
            yield return Drive(idle, 1f);
            float land = first - _truck.Speed;
            yield return Set(0f, Vector3.zero);
            yield return Reach(7f);
            _pool.level = 0.76f;
            yield return Drive(idle, 0.2f);
            first = _truck.Speed;
            float work = 0f;
            for (int i = 0; i < 100; i++) { yield return Drive(idle, 0.01f); work += -Vector3.Dot(_wet.Drag, _truck.transform.forward) * 0.01f; }
            float lost = first - _truck.Speed, wanted = work / _body.mass;
            check.Report("in 0.76 m it loses speed by what the water takes", lost > land * 2f && Mathf.Abs(lost - land - wanted) < 0.25f * wanted, $"{lost:0.00} m/s in the first second from {first:0.0} m/s, on land {land:0.00}; the water takes {wanted:0.00}");

            // How fast it gets through.
            foreach (float depth in new[] { 0f, 0.76f, 1.2f })
            {
                yield return Set(depth, Vector3.zero);
                yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true }, 12f);
                check.Report($"wades through {depth:0.00} m", _truck.Speed > 1f && !_truck.EngineDead, $"{_truck.Speed * 3.6f:0} km/h after 12 s, water holds back {_wet.Drag.magnitude / 1000f:0.0} kN");
            }

            // A stream from the side.
            foreach ((float speed, bool holds) in new[] { (1f, true), (5f, false) })
            {
                yield return Set(1.2f, new Vector3(speed, 0f, 0f));
                Vector3 stood = _truck.transform.position;
                yield return Drive(new DriverInput { Handbrake = true }, 10f);
                float away = Vector3.Distance(stood, _truck.transform.position), grip = On() * 0.62f;
                check.Report($"a stream of {speed:0} m/s from the side {(holds ? "does not move it" : "carries it away")}", holds ? away < 0.1f : away > 1f, $"{away:0.00} m in 10 s, pushes with {_wet.Drag.magnitude / 1000f:0.0} kN");
            }

            // Too deep: the engine stops.
            yield return Set(1.9f, Vector3.zero);
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true }, 5f);
            Vector3 stuck = _truck.transform.position;
            yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true }, 5f);
            check.Report("with its air intake under water the engine stops", _truck.EngineDead && Mathf.Abs(_truck.Speed) < 1.5f, $"intake {_truck.transform.TransformPoint(_wet.intake).y:0.00} m above the ground, {_truck.Speed:0.0} m/s, {On() / 9.81f:0} kg on the wheels");
            _wet.Engine.Dry();
            yield return Set(0f, Vector3.zero);
            yield return Drive(new DriverInput { Drive = 1f }, 4f);
            check.Report("dried it runs again", !_truck.EngineDead && _truck.Speed > 2f, $"{_truck.Speed * 3.6f:0} km/h");
            Object.Destroy(_pool.gameObject);
        }

        private static float On()
        {
            float on = 0f;
            foreach (Wheel w in _truck.Wheels) on += w.Load;
            return on;
        }

        private static IEnumerator Set(float depth, Vector3 current)
        {
            _pool.level = -1f;
            _pool.current = current;
            _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
            _pool.level = depth > 0f ? depth : -1f;
            yield return Drive(new DriverInput { Handbrake = true }, 3f);
        }

        private static IEnumerator Reach(float speed)
        {
            for (float clock = 0f; _truck.Speed < speed && clock < 30f; clock += 0.05f) yield return Drive(new DriverInput { Drive = 1f }, 0.05f);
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
