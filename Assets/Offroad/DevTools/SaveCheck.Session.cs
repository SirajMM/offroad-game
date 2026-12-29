#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// A played session by script, written down line by line: what each step did, how often the parts told of a change, how often it
    /// was saved, and the file at the end. Every picture stands for the same time, so two runs give the same text.
    /// </summary>
    internal partial class SaveCheck
    {
        private readonly StringBuilder _lines = new StringBuilder();
        private int _changes, _closings;

        private IEnumerator Session()
        {
            string first = null;
            for (int n = 0; n < 2; n++)
            {
                _lines.Clear();
                yield return Played();
                if (n == 0)
                {
                    first = _lines.ToString();
                    File.WriteAllText(Path.Combine(_folder, "../session.txt"), first);
                }
                else _check.Report("the same session gives the same again", _lines.ToString() == first, Difference(first, _lines.ToString()));
            }
        }

        private IEnumerator Played()
        {
            Fresh();
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0.1f; // each picture stands for ten physics steps, however long it takes
            yield return Again(true);
            yield return Note("a new game");

            _map.Toggle();
            yield return Note("map opened");
            _guide.Progress.Choose(1);
            _map.Toggle();
            yield return Note("route 2 chosen, map closed");
            _map.OpenJobs();
            yield return Note("jobs opened");
            _map.OpenJobs();
            yield return Note("jobs again: closed");
            _map.Toggle();
            _map.OpenJobs();
            yield return Note("jobs again from the open map, which was at the jobs: closed");

            _guide.GoTo(0);
            yield return Settle(3f);
            yield return Note("at the start of route 1");
            yield return Drive(new DriverInput { Drive = 0.5f, AllWheelDrive = true, Mode = GearMode.Low }, 6f);
            yield return Drive(new DriverInput { Handbrake = true }, 2f);
            yield return Note("driven a little");
            Route route = _guide.land.Routes[0];
            _truck.MoveTo(At(route, route.Length - 5f), 0f);
            yield return Settle(1f);
            yield return Note("put near its end: not driven, so not finished");
            _guide.GoTo(0);
            for (float at = 20f; at < route.Length; at += 20f)
            {
                _truck.MoveTo(At(route, at), 0f);
                yield return Settle(0.1f);
            }
            yield return Note("all along it");
            _guide.Progress.Choose(0);
            yield return Note("chosen again");

            _run.GiveUp();
            yield return Note("gave up nothing");
            yield return Load(0);
            yield return Note("loaded");
            _run.Take(_run.jobs.All[3]);
            yield return Note("another job while carrying");
            for (int i = 0; i < 12; i++) _run.Delivery.State.Step(0f, 0f, 3.4f, 0.01f);
            yield return Note("cargo damaged");
            _truck.Recover();
            _run.Towed();
            yield return Settle(4f);
            yield return Note("towed");
            _setup.Toggle();
            _setup.SetLogs(3);
            _setup.Use(SuspensionPreset.All[2]);
            yield return Note("setup open");
            _setup.Toggle();
            yield return Note("setup closed");
            _map.Toggle();
            _save.SendMessage("OnApplicationPause", true);
            _save.SendMessage("OnApplicationPause", false);
            yield return Note("left and back with the map open");
            _map.Toggle();
            Job job = _run.Delivery.Job;
            yield return Put(job.To.X, job.To.Z, 90f);
            _run.Handle();
            yield return Settle(5f);
            yield return Note("delivered");
            _run.Delivery.Dismiss();
            _map.OpenJobs();
            yield return Note("next job");
            _run.Take(_run.jobs.All[4]);
            _map.Toggle();
            yield return Settle(1f);
            yield return Note($"on the way, {_run.Way.Count} points, {Mathf.RoundToInt(_run.WayLength)} m");
            yield return Put(0f, 0f, 0f); // on the field, with trees in reach
            bool hooked = _winch.HookBest();
            yield return Note($"hooked {hooked} {_winch.Hooked}");
            _guide.GoTo(2);
            yield return Settle(4f);
            yield return Note($"to the start of route 3 while on the cable: hooked {_winch.Hooked}");
            yield return Put(_run.Delivery.Goal.X, _run.Delivery.Goal.Z, 90f);
            _run.Handle();
            yield return Settle(1f);
            _run.Take(_run.jobs.All[5]);
            yield return Note("another job while loading");
            yield return Settle(4f);
            _save.SaveNow();
            yield return Again(false);
            yield return Note("started again");
            _run.GiveUp();
            yield return Note("given up");
            _save.SaveNow();
            Line(File.ReadAllText(Main));
            Time.captureDeltaTime = 0f;
        }

        private Vector3 At(Route route, float along)
        {
            route.Sample(along, out float x, out _, out float z, out _, out _);
            return new Vector3(x, _guide.land.Height(x, z), z);
        }

        /// <summary>A restart after which the parts are listened to. Only what happens is saved, not that time passes.</summary>
        private IEnumerator Again(bool fresh)
        {
            if (fresh) _changes = _closings = 0;
            yield return Restart();
            _save.every = 1e6f;
            _run.Changed += () => _changes++;
            _setup.Closed += () => _closings++;
            Time.timeScale = 1f;
        }

        /// <summary>Stops the game, waits until what was asked for is on the disk, and writes a line.</summary>
        private IEnumerator Note(string what)
        {
            float speed = Time.timeScale;
            Time.timeScale = 0f;
            for (float until = Time.realtimeSinceStartup + 0.12f; Time.realtimeSinceStartup < until;) yield return null;
            Time.timeScale = speed;
            Delivery now = _run.Delivery;
            Vector3 p = _body.position;
            // How far the route is driven comes from the smoothed place in the picture, so it is only compared to the centimetre.
            string bits = "";
            foreach (float f in new[] { p.x, p.y, p.z, now.State?.Condition ?? 0f, now.Clock }) bits += " " + BitConverter.SingleToInt32Bits(f).ToString("x8");
            Line($"{what}: changed {_changes}, closed {_closings}, saved {_save.Writes}; {now.Money} from {now.Done}, {now.Job?.Id ?? "no job"} {now.Stage}, {_truck.load:0} kg, towed {now.Tows}; "
                + $"route {_guide.Progress.Chosen} {_guide.Progress.Driven:0.00} {_guide.Progress.Finished}; open {_map.Open} {_setup.Open}, time {Time.timeScale};{bits}; listeners {Listeners(_run, "Changed")} {Listeners(_setup, "Closed")}");
        }

        private void Line(string text) => _lines.Append(text).Append('\n');

        /// <summary>How many listen to an event, without those of this test.</summary>
        private static int Listeners(object part, string name)
        {
            var all = (Delegate)part.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(part);
            int count = 0;
            if (all != null) foreach (Delegate one in all.GetInvocationList()) if (one.Method.DeclaringType.Assembly != typeof(SaveCheck).Assembly) count++;
            return count;
        }
    }
}
#endif
