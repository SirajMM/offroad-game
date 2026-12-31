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

            // The rear wheels run behind the front ones: the same water, the same speed, with all wheels as if each were alone.
            yield return Set(0f, Vector3.zero);
            yield return Reach(5f);
            _pool.level = 0.76f;
            yield return Drive(idle, 0.3f);
            float real = -Vector3.Dot(_wet.Drag - _wet.Carried, _truck.transform.forward), v = _truck.Speed, alone = 0f;
            foreach (WetPart part in _wet.parts)
            {
                bool wheel = part.Name == "Wheel";
                float y = _truck.transform.TransformPoint(new Vector3(part.Centre.X, part.Centre.Y, part.Centre.Z)).y - (wheel ? _truck.suspension.Travel * (1f - _truck.WheelState(0).Compression) : 0f);
                alone -= Wading.Drag(part, Wading.Under(_pool.level - y, part.Size.Y * 0.5f), new Point3(0f, 0f, v), 1e9f, 0.01f).Z;
            }
            check.Report("in the wake of the front wheels the water holds the truck back less than each part alone", real < 0.85f * alone && real > 0.2f * alone, $"{real / 1000f:0.0} kN at {v:0.0} m/s, each alone {alone / 1000f:0.0}");

            // Set down in water it is not kicked, though its speed changes at once. It falls the last bit on land too.
            var fastest = new float[2];
            for (int k = 0; k < 2; k++)
            {
                yield return Set(k * 1.2f, Vector3.zero);
                _body.linearVelocity = _truck.transform.forward * 8f;
                yield return Drive(idle, 0.5f);
                _truck.MoveTo(new Vector3(-50f, 0.3f, -20f), 0f);
                string trace = "";
                for (int i = 0; i < 100; i++)
                {
                    yield return Drive(new DriverInput { Handbrake = true }, 0.01f);
                    fastest[k] = Mathf.Max(fastest[k], _body.linearVelocity.magnitude);
                    if (i < 6 || i % 10 == 0) trace += $"[{i} v {_body.linearVelocity} y {_body.position.y:0.00} on {On() / 1000f:0} lift {_wet.Lift / 1000f:0} carried {_wet.Carried / 1000f}] ";
                }
                Debug.Log($"SETDOWN {k} {trace}");
            }
            check.Report("set down in the water from full speed it gets no kick", fastest[1] < fastest[0] + 0.05f, $"at most {fastest[1]:0.00} m/s, on land {fastest[0]:0.00}");

            // What it costs: the same truck standing on land and in the water, whole physics steps of the editor.
            var cost = new double[2];
            for (int k = 0; k < 2; k++)
            {
                yield return Set(k * 1.2f, Vector3.zero);
                _wet.Spent = 0;
                yield return Drive(new DriverInput { Handbrake = true }, 5f);
                cost[k] = _wet.Spent * 1e6 / System.Diagnostics.Stopwatch.Frequency / 500.0;
            }
            check.Report("a step of the water is small beside one of the truck", cost[1] < 100.0, $"{cost[0]:0.0} µs on land, {cost[1]:0.0} in 1.2 m, in the editor on this computer");

            // The cab fills.
            yield return Set(1.9f, Vector3.zero);
            float early = _wet.Lift;
            yield return Drive(new DriverInput { Handbrake = true }, 100f);
            check.Report("standing in deep water the cab fills and the truck gets heavier on its wheels", _wet.Lift < early - 500f && _wet.parts[3].Filled > 0.1f, $"lifted {early / 9.81f:0} kg, after 100 s {_wet.Lift / 9.81f:0} kg; the cab is {_wet.parts[3].Filled * 100f:0} % full");
            _wet.parts[3].Filled = 0f;

            // The same water with the air taken from beside the roof, and what the usual intake does to an engine that can break.
            foreach (bool raised in new[] { true, false })
            {
                _wet.Engine.Dry();
                Point3 at = raised ? Wading.RaisedIntake : Wading.UsualIntake;
                _wet.intake = new Vector3(at.X, at.Y, at.Z);
                yield return Set(0f, Vector3.zero);
                _truck.LetBreak(true);
                _pool.level = 1.9f;
                yield return Drive(new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true }, 3f);
                float harm = _truck.Damage.Engine;
                check.Report(raised ? "with a raised intake the engine runs on in 1.9 m" : "with the usual one it stops, and with damage on trial its engine is harmed", raised ? !_truck.EngineDead && harm == 0f : _truck.EngineDead && harm > 0f, $"intake {_truck.transform.TransformPoint(_wet.intake).y:0.0} m up, {_truck.Speed * 3.6f:0} km/h, engine broken {harm * 100f:0} %");
                _truck.LetBreak(false);
            }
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
