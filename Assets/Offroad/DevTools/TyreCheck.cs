#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Diagnostics;
using Offroad.Core;
using UnityEngine.Profiling;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// The tyres that give way, <see cref="TruckController.GivingTyres"/>, in the real game: weight, standing still where it is uneven, garbage, and what a step
    /// costs beside the wheels of today. How they drive is tested by all other parts with "giving-" before their name.
    /// </summary>
    internal static class TyreCheck
    {
        /// <param name="solid">On solid axles too, <see cref="TruckController.SolidAxles"/>.</param>
        public static IEnumerator Run(DriveCheck check, bool solid = false)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Time.timeScale = 5f; // more steps in a second, each as long as always
            truck.SolidAxles = solid;
            string made = solid ? "on solid axles" : "giving way";
            var clock = truck.gameObject.AddComponent<StepStart>();
            truck.gameObject.AddComponent<StepEnd>().start = clock;
            check.Report("the tyres of the game are as they were: switched off", !truck.GivingTyres, "");

            string keys = Options.Keys;
            Options.Keys = "TyreTest.";
            Options.Forget();
            Options.Set(Option.NewTyres, 1);
            TyreTrial trial = TyreTrial.Add(truck.gameObject, truck, Object.FindFirstObjectByType<TestTrack>().look);
            check.Report("the tyres are chosen at once, before a saved game is given back", truck.GivingTyres, "");
            Options.Set(Option.NewTyres, 0);
            yield return null;
            yield return null;
            bool before = truck.GivingTyres;
            Options.Set(Option.NewTyres, 1);
            bool chosen = truck.GivingTyres;
            Options.Set(Option.NewTyres, 0);
            check.Report("the setting changes the tyres, and they are today's until somebody asks", !before && chosen && !truck.GivingTyres, $"{before}, {chosen}, {truck.GivingTyres}");
            Object.DestroyImmediate(trial);
            Options.Forget();
            Options.Keys = keys;

            // The first steps of a run pay for the compiler, so both ways are driven once before anything is measured.
            var places = new (string Name, float X, float Z, float Yaw)[]
            {
                ("on gravel", -45f, -20f, 0f), ("over logs", -20f, -3f, 0f), ("over rocks", -20f, 38f, 0f), ("over bumps", -20f, 80f, 0f), ("in mud", 0f, 10f, 0f),
            };
            yield return Drive(truck, clock, places[2], 2f, false);
            truck.GivingTyres = true;
            yield return Drive(truck, clock, places[2], 2f, false);
            foreach (var place in places)
            {
                string line = $"DRIVECHECK tyres {place.Name}: ";
                for (int way = 0; way < 2; way++)
                {
                    truck.GivingTyres = way == 1;
                    yield return Drive(truck, clock, place, 8f, true);
                    line += $"{(way == 0 ? "today" : " | " + made)} {clock.Mean * 1000f:0} µs a step, most {clock.Most * 1000f:0}, {clock.Made} objects made, {truck.transform.position.z - place.Z:0} m far";
                    if (way == 1) check.Report($"tyres that give way make no garbage {place.Name}", clock.Made < 8, $"{clock.Made} objects in {clock.Steps} steps; a list that grows for things never met before is allowed");
                }
                Debug.Log(line);
            }

            truck.GivingTyres = true;
            foreach (float load in new[] { 0f, 9500f })
            {
                truck.SetLoad(load);
                truck.MoveTo(new Vector3(-45f, 0.1f, -20f), 0f);
                yield return Wait(truck, 5f);
                float carried = 0f, weight = truck.GetComponent<Rigidbody>().mass * Mathx.Gravity;
                for (int i = 0; i < truck.WheelCount; i++) carried += truck.WheelState(i).Load;
                check.Report($"the wheels carry the weight, {load:0} kg on the bed", Mathf.Abs(carried / weight - 1f) < 0.005f, $"{carried / 1000f:0.0} of {weight / 1000f:0.0} kN");
            }
            truck.SetLoad(0f);

            // Somewhere on logs, rocks and bumps, turned any way: after a while nothing may move any more.
            var random = new System.Random(3);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            int rests = 0, fell = 0;
            const int spots = 24;
            string moving = "";
            for (int n = 0; n < spots; n++)
            {
                float z = n % 3 == 0 ? R(6f, 28f) : n % 3 == 1 ? R(44f, 70f) : R(86f, 98f);
                truck.MoveTo(new Vector3(R(-22f, -18f), 0.6f, z), R(0f, 360f));
                yield return Wait(truck, 10f);
                // Set down half on the edge of a high one it may tip over. Then it does not stand; how it comes to lie is asked below.
                if (truck.transform.up.y < 0.3f) { fell++; continue; }
                Vector3 at = truck.transform.position;
                Quaternion turned = truck.transform.rotation;
                yield return Wait(truck, 1f);
                float moved = Vector3.Distance(at, truck.transform.position) * 1000f, turn = Quaternion.Angle(turned, truck.transform.rotation);
                if (moved < 1f && turn < 0.05f) rests++;
                else moving += $" {n}: {moved:0.0} mm, {turn:0.00} degrees;";
            }
            check.Report("the truck stands still on logs, rocks and bumps", rests + fell == spots && fell <= 1, $"{rests} of {spots} places, tipped over at {fell}{moving}");
            // Tipped over, the truck has to come to lie. Today's is told beside it: dropped on its roof edge, it sometimes stands up again.
            foreach (float lean in new[] { 60f, 75f, 95f, -70f, -110f })
            {
                string line = "";
                bool still = true;
                for (int way = 0; way < 2; way++)
                {
                    truck.GivingTyres = way == 1;
                    truck.MoveTo(new Vector3(-45f, 0.1f, -20f), 0f);
                    var body = truck.GetComponent<Rigidbody>();
                    // Clear of the ground, half the width and the height of the cab as they lie; from inside the ground Unity would throw it out.
                    body.position += Vector3.up * (0.2f + 1.5f * Mathf.Abs(Mathf.Sin(lean * Mathf.Deg2Rad)) + 3.2f * Mathf.Max(0f, -Mathf.Cos(lean * Mathf.Deg2Rad)));
                    body.rotation = Quaternion.Euler(0f, 0f, lean);
                    yield return Wait(truck, 8f);
                    float after = 8f;
                    string speeds = "";
                    while (after < 24f && !(body.linearVelocity.magnitude < 0.02f && body.angularVelocity.magnitude < 0.02f))
                    {
                        speeds += $" {body.linearVelocity.magnitude:0.000}";
                        yield return Wait(truck, 2f);
                        after += 2f;
                    }
                    line += speeds.Length > 0 ? $"[{after:0} s:{speeds}]" : "";
                    line += $"{(way == 0 ? "today" : ", " + made)} {body.linearVelocity.magnitude:0.000} m/s, up {truck.transform.up.y:0.00}";
                    if (way == 1) still = truck.transform.up.y < 0.3f && body.linearVelocity.magnitude < 0.02f && body.angularVelocity.magnitude < 0.02f;
                }
                check.Report($"dropped leaning over by {lean:0} degrees, it stays down and comes to rest", still, line);
            }

            // The player changes the tyres in the settings, wherever the truck is: nothing may jump. The ground moves it too, so the same drive without a change is beside it.
            foreach (var place in places)
            {
                var jump = new float[2];
                var tilt = new float[2];
                const int window = 20, changes = 4, earlier = 50;
                for (int way = 0; way < 2; way++)
                {
                    truck.GivingTyres = false;
                    // Without a change every 0.2 s of the same stretch counts, from half a second earlier: a bump must not fall between the moments looked at.
                    yield return Drive(truck, clock, place, way == 0 ? 3.5f : 4f, false);
                    var body = truck.GetComponent<Rigidbody>();
                    int steps = window * changes + (way == 0 ? earlier * 2 : 0);
                    var speeds = new float[steps + 1];
                    var ups = new Vector3[steps + 1];
                    (speeds[0], ups[0]) = (body.linearVelocity.y, truck.transform.up);
                    for (int n = 1; n <= steps; n++)
                    {
                        if (way == 1 && (n - 1) % window == 0) truck.GivingTyres = !truck.GivingTyres;
                        yield return new WaitForFixedUpdate();
                        (speeds[n], ups[n]) = (body.linearVelocity.y, truck.transform.up);
                        for (int from = way == 1 ? (n - 1) / window * window : Mathf.Max(0, n - window); from < n; from = way == 1 ? n : from + 1)
                        {
                            jump[way] = Mathf.Max(jump[way], Mathf.Abs(speeds[n] - speeds[from]));
                            tilt[way] = Mathf.Max(tilt[way], Vector3.Angle(ups[from], ups[n]));
                        }
                    }
                }
                check.Report($"changing the tyres while driving {place.Name} throws nothing", jump[1] < jump[0] + 0.5f && tilt[1] < tilt[0] + 2f,
                    $"speed up or down changes by {jump[1]:0.00} m/s, tilt by {tilt[1]:0.0} degrees in 0.2 s; without a change by {jump[0]:0.00} and {tilt[0]:0.0}");
            }

            truck.GivingTyres = false;
            truck.MoveTo(new Vector3(-45f, 0.1f, -20f), 0f);
            yield return Wait(truck, 4f);
            Time.timeScale = 1f;
            check.Report("switched off again, it stands as before", truck.WheelState(0).Grounded && Mathf.Abs(truck.Speed) < 0.01f, $"height {truck.transform.position.y:0.00} m");
        }

        private static IEnumerator Drive(TruckController truck, StepStart clock, (string Name, float X, float Z, float Yaw) place, float seconds, bool measured)
        {
            truck.MoveTo(new Vector3(place.X, 0.1f, place.Z), place.Yaw);
            yield return Wait(truck, 3f);
            clock.Clear();
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                truck.Input = new DriverInput { Drive = Mathf.Clamp01((4f - truck.Speed) * 0.6f), AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low };
                yield return step;
            }
            clock.Freeze(measured);
        }

        private static IEnumerator Wait(TruckController truck, float seconds)
        {
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
                yield return step;
            }
        }
    }

    /// <summary>Just before the truck in a physics step.</summary>
    [DefaultExecutionOrder(-1)]
    internal class StepStart : MonoBehaviour
    {
        public readonly Stopwatch Clock = new Stopwatch();
        public float Mean, Most;
        public int Steps;
        public int Made;
        private double _sum;
        private Recorder _garbage; // Unity's own; the counter of .NET stays at 0 in Unity whatever is made
        private bool _on;

        private void FixedUpdate()
        {
            if (_on) Begin();
        }

        private void Begin()
        {
            _garbage.FilterToCurrentThread(); // each time: reading the number in End takes the filter off again
            _garbage.enabled = true;
            Clock.Restart();
        }

        private static object _keep;

        /// <summary>Does it count what a step makes, and only that? In each of two steps one object is made here and many on another thread meanwhile.</summary>
        public int Counts(int others)
        {
            Clear();
            for (int i = 0; i < 2; i++)
            {
                int stage = 0;
                var other = new System.Threading.Thread(() =>
                {
                    while (System.Threading.Volatile.Read(ref stage) == 0) { }
                    for (int n = 0; n < others; n++) _keep = new byte[64];
                    System.Threading.Volatile.Write(ref stage, 2);
                });
                other.Start();
                Begin();
                System.Threading.Volatile.Write(ref stage, 1);
                while (System.Threading.Volatile.Read(ref stage) != 2) { }
                _keep = new byte[64];
                End();
                other.Join();
            }
            int made = Made;
            Clear();
            _on = false;
            return made;
        }

        public void End()
        {
            if (!_on) return;
            float ms = (float)Clock.Elapsed.TotalMilliseconds;
            _garbage.enabled = false;
            _garbage.CollectFromAllThreads();
            Made += _garbage.sampleBlockCount;
            _sum += ms;
            Steps++;
            Most = Mathf.Max(Most, ms);
        }

        public void Clear()
        {
            _sum = 0;
            Steps = 0;
            Most = 0f;
            Made = 0;
            _garbage = Recorder.Get("GC.Alloc");
            _garbage.enabled = false;
            _garbage.FilterToCurrentThread();
            _on = true;
        }

        public void Freeze(bool measured)
        {
            _on = false;
            if (measured) Mean = (float)(_sum / Steps);
        }
    }

    /// <summary>Just after it, and after the winch, which does nothing here.</summary>
    [DefaultExecutionOrder(1)]
    internal class StepEnd : MonoBehaviour
    {
        public StepStart start;
        private void FixedUpdate() => start.End();
    }
}
#endif
