#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// The borders around the simulation. The copy that others read says in every step what the parts say; the truck drives the same
    /// with every reader switched off; and commands that make no sense do no harm.
    /// </summary>
    internal static class BorderCheck
    {
        public static IEnumerator Run(DriveCheck check)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            Time.timeScale = 5f;
            string with = null;
            for (int n = 0; n < 2; n++)
            {
                TraceDriver driver = null;
                BorderWatch watch = null;
                int off = 0;
                void Loaded(Scene scene, LoadSceneMode mode)
                {
                    var truck = Object.FindFirstObjectByType<TruckController>();
                    Object.FindFirstObjectByType<TruckInput>().enabled = false;
                    if (n == 1) off = SwitchOff();
                    driver = truck.gameObject.AddComponent<TraceDriver>();
                    watch = truck.gameObject.AddComponent<BorderWatch>();
                }
                SceneManager.sceneLoaded += Loaded;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                while (!driver.Done) yield return null;
                check.Report(n == 0 ? "what others read is what the parts say, in every step" : "also with nobody reading", watch.Steps > 3900 && watch.Wrong == null, $"{watch.Steps} steps, {watch.Wrong ?? "all equal"}");
                if (n == 0) with = driver.Text.ToString();
                else check.Report("the drive is the same to the bit with every reader switched off", off >= 9 && driver.Text.ToString() == with, $"{off} parts off, {driver.Last}");
            }
            Time.timeScale = 1f;
            check.Report("reading costs no garbage", Garbage(out int made, out int control), $"{made} objects made in 10,000 looks; {control} counted where 10,000 were made on purpose");
            yield return Wild(check);
        }

        /// <summary>Everything that shows, counts, plays or saves something. Not the workshop: it gives the truck its springs and its load.</summary>
        private static int SwitchOff()
        {
            int off = 0;
            foreach (MonoBehaviour part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (!(part is WheelEffects || part is TruckInput || part is OldTouchControls || part is TruckSoundSource || part is TruckCamera || part is RouteMap || part is RouteGuide || part is DeliveryRun || part is DeliveryScreen || part is GameSave)) continue;
                if (!(part is WheelEffects || part is TruckInput || part is TruckSoundSource || part is AirSoundSource || part is TruckCamera || part is RouteMap || part is RouteGuide || part is DeliveryRun || part is DeliveryScreen || part is GameSave)) continue;
                part.enabled = false;
                off++;
            }
            return off;
        }

        private static object _kept;

        // Counted by Unity itself: the counter of .NET stays at 0 in Unity whatever is made, and on Android it can even go down.
        // Something that does make garbage has to show too, or the count proves nothing.
        private static bool Garbage(out int made, out int control)
        {
            const int looks = 10000;
            var truck = Object.FindFirstObjectByType<TruckController>();
            float sum = 0f;
            int letters = 0;
            made = Count(() =>
            {
                for (int n = 0; n < looks; n++)
                {
                    ref readonly TruckState now = ref truck.State;
                    sum += now.Speed + now.EngineRpm;
                    letters += now.GearLabel.Length;
                    for (int i = 0; i < truck.WheelCount; i++) sum += truck.WheelState(i).Load;
                }
            });
            control = Count(() => { for (int n = 0; n < looks; n++) _kept = new object(); });
            return made == 0 && control >= looks && !float.IsNaN(sum) && letters > 0 && _kept != null;
        }

        /// <summary>How many objects this makes on this thread. Works in the editor and in development builds.</summary>
        private static int Count(Action what)
        {
            what(); // what only the first time makes does not count
            Recorder recorder = Recorder.Get("GC.Alloc");
            recorder.enabled = false; // it was on from the start; this empties it
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            what();
            recorder.enabled = false;
            recorder.CollectFromAllThreads();
            return recorder.sampleBlockCount;
        }

        private static IEnumerator Wild(DriveCheck check)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            var winch = truck.GetComponent<Winch>();
            var guide = Object.FindFirstObjectByType<RouteGuide>();
            var run = Object.FindFirstObjectByType<DeliveryRun>();
            var body = truck.GetComponent<Rigidbody>();
            float mass = body.mass;
            yield return new WaitForSeconds(1f);

            Vector3 from = body.position;
            float[] nonsense = { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 1e30f, -1e30f };
            foreach (float bad in nonsense)
            {
                truck.Input = new DriverInput { Drive = bad, Mode = (GearMode)77, Handbrake = true };
                truck.SteerInput = bad;
                winch.Reel = bad;
                yield return new WaitForSeconds(0.3f);
            }
            truck.Input = new DriverInput { Handbrake = true };
            truck.SteerInput = 0f;
            bool ok = truck.Input.Mode == GearMode.Auto && Finite(body.position) && Finite(body.linearVelocity) && !float.IsNaN(truck.State.EngineRpm);
            check.Report("pedals, wheel and gears that cannot be do no harm", ok && Vector3.Distance(from, body.position) < 3f, $"moved {Vector3.Distance(from, body.position):0.00} m, {truck.State.EngineRpm:0} turns a minute");

            truck.SetLoad(float.NaN);
            bool light = Mathf.Approximately(body.mass, mass - LoadOf(truck, mass));
            truck.SetLoad(-5000f);
            light &= truck.load == 0f;
            check.Report("a load that cannot be is none", light && body.mass > 1000f, $"{body.mass:0} kg");
            truck.SetLoad(0f);

            bool refused = !winch.Hook(null) && !winch.Hooked;
            WinchAnchor far = null;
            foreach (WinchAnchor anchor in WinchAnchor.All) if (Vector3.Distance(anchor.transform.position, body.position) > winch.config.MaxLength + 20f) { far = anchor; break; }
            refused &= far != null && !winch.Hook(far) && !winch.Hooked;
            check.Report("the winch does not take what is not there or out of reach", refused, far == null ? "nothing far away found" : $"{Vector3.Distance(far.transform.position, body.position):0} m away");

            from = body.position;
            bool stays = !guide.GoTo(-1) && !guide.GoTo(guide.land.Routes.Length);
            Job job = run.jobs.All[0];
            run.Resume(job, true, 1f, 10f, 0);
            stays &= run.Delivery.HasCargo && !guide.GoTo(0);
            check.Report("cargo has to be driven: no jump to the start of a route with it", stays && Vector3.Distance(from, body.position) < 0.5f, $"moved {Vector3.Distance(from, body.position):0.00} m");
            run.GiveUp();
            check.Report("without cargo it goes there", guide.GoTo(0) && Vector3.Distance(from, body.position) > 5f, $"moved {Vector3.Distance(from, body.position):0} m");
        }

        private static float LoadOf(TruckController truck, float massBefore) => massBefore - truck.GetComponent<Rigidbody>().mass;

        private static bool Finite(Vector3 v) => !float.IsNaN(v.x + v.y + v.z) && !float.IsInfinity(v.x + v.y + v.z);
    }

    /// <summary>After everybody else in each step: compares the copy with the parts.</summary>
    [DefaultExecutionOrder(1000)]
    internal class BorderWatch : MonoBehaviour
    {
        public int Steps { get; private set; }
        /// <summary>The first difference, or null.</summary>
        public string Wrong { get; private set; }

        private TruckController _truck;

        private void Awake() => _truck = GetComponent<TruckController>();

        private void FixedUpdate()
        {
            Steps++;
            if (Wrong != null) return;
            Powertrain p = _truck.Powertrain;
            ref readonly TruckState s = ref _truck.State;
            Same("speed", s.Speed, _truck.Speed);
            Same("engine speed", s.EngineRpm, p.Rpm);
            Same("throttle", s.Throttle, p.Throttle);
            Same("brake", s.Brake, p.Brake);
            Same("clutch", s.ClutchTorque, p.ClutchLoad);
            Same("gear", s.Gear, p.Gear + 1);
            if (s.GearLabel != p.GearLabel || s.Mode != p.Mode || s.Reversing != p.Reversing || s.Shifting != p.Shifting) Wrong ??= $"step {Steps}: gears";
            if (!(s.EngineLoad >= 0f && s.EngineLoad <= 1f)) Wrong ??= $"step {Steps}: engine load {s.EngineLoad}";
            Same("load on the bed", s.Load, _truck.load);
            Same("number of wheels", _truck.WheelCount, _truck.Wheels.Count);
            for (int i = 0; i < _truck.WheelCount; i++)
            {
                Wheel w = _truck.Wheels[i];
                ref readonly WheelState copy = ref _truck.WheelState(i);
                if (copy.Grounded != w.Grounded || copy.InMud != Mud(i)) Wrong ??= $"step {Steps}: contact of wheel {i}";
                Same("wheel load", copy.Load, w.Load);
                Same("turning", copy.TurnSpeed, w.AngularSpeed);
                Same("tread", copy.TreadSpeed, w.AngularSpeed * _truck.tyre.Radius);
                Same("over the ground", copy.GroundSpeed, w.VelLong);
                Same("sideways", copy.SideSpeed, w.VelLat);
                Same("slip", copy.SlipSpeed, w.SlipSpeed);
                Same("push along", copy.ForceLong, w.ForceLong);
                Same("push sideways", copy.ForceLat, w.ForceLat);
                Same("sinking", copy.Sink, w.Sink);
                Same("spring", copy.Compression, _truck.Compression(i));
                Same("grip", copy.Ground.Grip, w.Surface.Grip);
            }
        }

        private bool Mud(int wheel) { _truck.TryGetContact(wheel, out _, out _, out bool mud); return mud; }

        private void Same(string what, float copy, float part)
        {
            if (Wrong == null && BitConverter.SingleToInt32Bits(copy) != BitConverter.SingleToInt32Bits(part)) Wrong = $"step {Steps}: {what} {copy} instead of {part}";
        }
    }
}
#endif
