#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Saving;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "big-map": the large map on trial as a player meets it. Chosen in the settings, driven with pedals and wheel from the depot to the far camp, left and
    /// started again half way, delivered and paid; then back to the usual map, whose progress nobody touched, and once more to the large one, also after a save
    /// that was cut off. Pages are used with made-up fingers. docs/plans/large-map-play.md.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private int _steps, _bare;
        private float _lowest, _held;

        private WorldStream Stream => _screens.guide.stream;
        private Land Ground => _screens.guide.land;
        private string FileOf(string name) => new SaveFile(SavedProgress.Folder, name).Main;

        private IEnumerator BigMap()
        {
            (bool tyres, bool ruts) = (TyreTrial.Wanted, RouteRuts.Wanted);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            SavedProgress.On = true;
            int errors = 0;
            string first = "";
            void Listen(string text, string trace, LogType type) { if (type == LogType.Log || type == LogType.Warning) return; if (errors++ == 0) first = text; }
            Application.logMessageReceived += Listen;

            // The usual map, with something on it that can get lost.
            yield return Load();
            Options.Set(Option.LessMovement, 1);
            yield return Use(_width, _height, _edge);
            Report("big map: the game begins on the usual map", !Ground.IsLarge && Stream == null && _screens.input.trailer != null, Ground.Id);
            yield return Tap(Texts.NewGame);
            _screens.run.SetProgress(1230, 3, id => id == "fuel-drill" ? 640 : 0);
            Job old = Work.jobs.All.First(j => j.Id == "logs-depot");
            Work.Take(old);
            yield return Roll(old.From, 0.6f, 8f);
            yield return Costs("the usual map", old.From);
            Vector3 left = _screens.truck.transform.position;
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            string usual = File.ReadAllText(FileOf("progress"));

            // Over to the large one, by the line in the settings.
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialPlace);
            yield return Photo("big-map-0-settings");
            yield return Held();
            float before = _held;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            yield return Change(1);
            double seconds = clock.Elapsed.TotalSeconds;
            yield return Held();
            Report("big map: chosen in the settings, the game starts anew on the large map, at its menu", Ground.IsLarge && Stream != null && _screens.Now == Shown.Menu && Button(Texts.Continue) == null && Work.Delivery.Money == 0,
                $"{Ground.Id}, {_screens.Now}, {seconds:0.0} s from the finger to the menu, {_held:0} MB in use, {before:0} on the usual map, {Stream.Pieces} squares with {Stream.Vertices / 1000} thousand points");
            Report("big map: the usual progress is untouched on the disk", File.ReadAllText(FileOf("progress")) == usual, "");
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialPlace);
            yield return Tap(Texts.ForestLook + " NEW");
            bool forest = Options.Is(Option.NewForest);
            yield return Tap(Texts.TrialLoad);
            yield return Tap(Texts.Trailer + " " + Texts.TrailerChoices[1]);
            Report("big map: what needs all of the land at once is refused with a word", !forest && !Options.Is(Option.Trailer), "");
            yield return Tap("Back");
            yield return Tap(Texts.NewGame);
            yield return Drive(1f, 2f);

            clock.Restart();
            Land.CreateWide(Object.FindFirstObjectByType<TestTrack>().grounds.Copy());
            seconds = clock.Elapsed.TotalSeconds;
            clock.Restart();
            new MapPicture(Ground).Free();
            Report("big map: what loading takes is known", true, $"numbers of the land {seconds:0.0} s, picture of the map {clock.Elapsed.TotalSeconds:0.0} s");

            // The depot.
            Job job = Work.jobs.All[0];
            Vector3 at = _screens.truck.transform.position;
            Report("big map: the truck stands at the depot, on the ground", job.From.Near(at.x, at.z) && Mathf.Abs(_screens.truck.Speed) < 0.05f && Stands(), $"at {at:0.0}");
            yield return Photo("big-map-1-depot");
            yield return Tap("Job");
            yield return Pick(Map.List, job.Name);
            yield return Photo("big-map-2-map");
            string says = Says(Map);
            yield return Tap(Texts.TakeJob);
            Report("big map: its one job is in the list, with its pay", Work.jobs.All.Length == 1 && Work.Delivery.Job == job && Has(says, Say.Money(job.Pay)), $"{job.Name}, {job.Pay} and {job.Bonus}, {job.Distance:0} m");
            yield return Tap("Load");
            yield return Drive(6f, 4f);
            Report("big map: loaded at the depot", Work.Delivery.Stage == Stage.Carrying && Mathf.Abs(_screens.truck.load - job.Cargo.Mass) < 1f, $"{_screens.truck.load:0} kg");

            // On the way: ground at every step, the cost, and the truck put back on its wheels.
            _steps = _bare = 0;
            _lowest = float.MaxValue;
            yield return Roll(job.To, 0.3f, 8f);
            yield return Costs("the large map", job.To);
            yield return Garbage();
            yield return Roll(job.To, 0.35f, 8f);
            yield return Photo("big-map-3-on-the-way");
            at = _screens.truck.transform.position;
            _screens.input.Recover();
            yield return Drive(4f, 2f);
            Report("big map: put back on its wheels it stands on the road", Stands() && (_screens.truck.transform.position - at).magnitude < 3f && Work.Delivery.Tows == 1, $"{(_screens.truck.transform.position - at).magnitude:0.0} m away");

            // Left and started again.
            Vector3 place = _screens.truck.transform.position;
            float condition = Work.Delivery.State.Condition;
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            yield return Load();
            yield return Use(_width, _height, _edge);
            float ready = Stream.LastReady;
            yield return Tap(Texts.Continue);
            yield return Drive(2f, 4f);
            float moved = (_screens.truck.transform.position - place).magnitude;
            Report("big map: after leaving and starting again, truck, job and cargo are as they were", Ground.IsLarge && moved < 0.05f && Stands() && Work.Delivery.Job?.Id == job.Id && Work.Delivery.Stage == Stage.Carrying && Mathf.Abs(Work.Delivery.State.Condition - condition) < 0.02f,
                $"{moved * 100f:0.0} cm moved, {place:0}, ground there in {ready:0} ms");
            job = Work.jobs.All[0];

            // The rest of the way, and the pay.
            yield return Roll(job.To, 1f, 8f);
            Report("big map: there was ground under the truck all the way", _bare == 0 && _steps > 5000 && _lowest > 0f, $"{_steps} steps, {_bare} without ground, its middle at least {_lowest:0.0} m above the land");
            yield return Photo("big-map-4-goal");
            yield return Tap("Load");
            yield return Drive(6f, 4f);
            for (int i = 0; i < 3; i++) yield return null;
            Delivery.Receipt slip = Work.Delivery.Last;
            bool paid = slip != null && !slip.Lost && slip.Pay == Mathf.RoundToInt(job.Pay * slip.Condition) && slip.Tow == Mathf.RoundToInt(job.Pay * Delivery.TowShare) && slip.Total == slip.Pay + slip.Bonus - slip.Tow;
            Report("big map: delivered and paid as the job says", paid && _screens.Now == Shown.Receipt && Work.Delivery.Money == slip.Total,
                slip == null ? $"no receipt, {Work.Delivery.Stage}" : $"{slip.Total}: {slip.Pay} for {slip.Condition * 100f:0} % whole, {slip.Bonus} for being on time, {slip.Tow} less for the help");
            if (_screens.Now == Shown.Receipt) yield return Tap(Texts.DriveOn);
            int money = Work.Delivery.Money;

            // To the start of a road, far from here, and back.
            foreach (int road in new[] { Ground.Routes.Length - 1, 1 })
            {
                bool went = _screens.guide.GoTo(road);
                float held = Stream.LastReady;
                yield return Drive(3f, 2f);
                at = _screens.truck.transform.position;
                Report($"big map: put at the start of {Ground.Routes[road].Name} it stands on the ground", went && Stands() && Ground.At(at.x, at.z).Route == road, $"at {at:0}, ground there in {held:0} ms");
            }
            Vector3 last = _screens.truck.transform.position;
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);

            // Back to the usual map.
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialPlace);
            Report("big map: a whole visit has not changed a letter of the usual progress", File.ReadAllText(FileOf("progress")) == usual, $"{usual.Length} letters");
            clock.Restart();
            yield return Change(0);
            seconds = clock.Elapsed.TotalSeconds;
            Report("big map: back on the usual map", !Ground.IsLarge && Stream == null && _screens.Now == Shown.Menu && Button(Texts.Continue) != null, $"{Ground.Id}, {seconds:0.0} s from the finger to the menu");
            Same("its progress is as it was left", left, old);
            _screens.save.SaveNow();
            usual = File.ReadAllText(FileOf("progress"));
            string large = File.ReadAllText(FileOf("progress-large-map"));

            // The save of the large map was cut off while it was written, and lies there in half beside the one before it.
            string half = large.Substring(0, large.Length / 2);
            File.WriteAllText(new SaveFile(SavedProgress.Folder, "progress-large-map").Unfinished, half);
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialPlace);
            yield return Change(1);
            yield return Tap(Texts.Continue);
            yield return Drive(1f);
            Report("big map: after a save that was cut off the last whole one counts", Work.Delivery.Money == money && Stands() && (_screens.truck.transform.position - last).magnitude < 0.05f, $"{Work.Delivery.Money}, {(_screens.truck.transform.position - last).magnitude * 100f:0.0} cm away");
            Report("big map: and the usual one is still untouched", File.ReadAllText(FileOf("progress")) == usual, "");

            // The same the other way round.
            yield return Tap("Pause");
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialPlace);
            File.WriteAllText(new SaveFile(SavedProgress.Folder, "progress").Unfinished, usual.Substring(0, usual.Length / 2));
            yield return Change(0);
            Same("after a cut-off save too, reached from a drive on the large map", left, old);

            Application.logMessageReceived -= Listen;
            Report("big map: no error in all of it", errors == 0, errors == 0 ? "" : $"{errors}, the first: {first}");
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }

        /// <summary>What coming and going squares leave behind: the squares follow a traveller along the road or stay, by turns, while the truck and time stand still.</summary>
        private IEnumerator Garbage()
        {
            const float speed = 20f, turn = 4f; // m/s, s
            Route way = Ground.Routes[Ground.Routes.Length - 1];
            var eye = new GameObject("Traveller").transform;
            Transform truck = Stream.follow;
            Time.timeScale = 0f;
            way.Sample(400f, out float x, out _, out float z, out _, out _);
            eye.position = new Vector3(x, 0f, z);
            Stream.follow = eye;
            Stream.Finish();
            Stream.ForgetWorst();
            double still = 0.0, moving = 0.0;
            int stills = 0, movings = 0;
            float along = 400f;
            using (ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
                for (int i = 0; i < 8; i++)
                {
                    bool moves = i % 2 == 1;
                    for (float until = Time.realtimeSinceStartup + turn; Time.realtimeSinceStartup < until;)
                    {
                        if (moves)
                        {
                            along += speed * Time.unscaledDeltaTime;
                            way.Sample(along, out x, out _, out z, out _, out _);
                            eye.position = new Vector3(x, 0f, z);
                        }
                        yield return null;
                        if (moves) { moving += garbage.LastValue; movings++; } else { still += garbage.LastValue; stills++; }
                    }
                    while (Stream.Open > 0) yield return null;
                }
            double more = (moving - still / stills * movings) / 1024.0;
            Report("big map: what coming and going squares leave behind is known", movings > 50 && Stream.Made > 20, $"{more / (along - 400f) * 100.0:0} KB of garbage for each 100 m, over {along - 400f:0} m at {speed * 3.6f:0} km/h, {Stream.Made} squares; {still / stills / 1024.0:0.0} KB in each picture without them; longest handing over {Stream.Worst:0.0} ms");
            Stream.follow = truck;
            Stream.Finish();
            Object.Destroy(eye.gameObject);
            Time.timeScale = 1f;
        }

        private void Same(string what, Vector3 place, Job job)
        {
            float away = (_screens.truck.transform.position - place).magnitude;
            Report("big map: " + what, Work.Delivery.Money == 1230 && Work.Delivery.Done == 3 && Work.Best(Array.FindIndex(Work.jobs.All, j => j.Id == "fuel-drill")) == 640 && Work.Delivery.Job?.Id == job.Id && away < 0.05f,
                $"{Work.Delivery.Money}, {Work.Delivery.Done} done, job {Work.Delivery.Job?.Id}, {away * 100f:0.0} cm away");
        }

        private IEnumerator Held()
        {
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
            yield return null;
            _held = Profiler.GetTotalAllocatedMemoryLong() / 1048576f;
        }

        /// <summary>A picture from the driver's usual camera. The streamed trees are ordered for the picture that comes next, so for this one they are ordered once more.</summary>
        private IEnumerator Photo(string name)
        {
            float time = Time.timeScale;
            Time.timeScale = 0f;
            yield return Wait(0.5f);
            if (Stream != null) Stream.forest.Draw();
            _screen.Snap(name);
            Time.timeScale = time;
        }

        /// <summary>Presses the line for the map, and waits until the game is there again.</summary>
        private IEnumerator Change(int map)
        {
            Screens before = _screens;
            Press press = Button(Texts.LargeMap + " " + Texts.MapChoices[map]);
            if (press == null) { Report("there is a line for the map", false, ""); yield break; }
            yield return Tap(press.Rect);
            for (float until = Time.realtimeSinceStartup + 5f; before != null && Time.realtimeSinceStartup < until;) yield return null; // the old scene goes
            Report($"the line for the map starts the game anew, {Texts.MapChoices[map]}", before == null, "");
            if (before != null) yield break;
            yield return Loaded(null);
            yield return Use(_width, _height, _edge);
        }

        /// <summary>The wheels are on the ground of the land and the truck stands upright.</summary>
        private bool Stands()
        {
            Vector3 p = _screens.truck.transform.position;
            float high = p.y - Ground.Height(p.x, p.z);
            return Under(p) && high > 0.3f && high < 2.5f && _screens.truck.transform.up.y > 0.8f;
        }

        private bool Under(Vector3 p)
        {
            int count = Physics.RaycastNonAlloc(p + Vector3.up * 3f, Vector3.down, Hits, 12f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Hits[i].rigidbody == null && Hits[i].collider.TryGetComponent(out MeshCollider _) || Hits[i].rigidbody == null && Hits[i].collider is BoxCollider) return true;
            return false;
        }

        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        private JobPilot Pilot(Stop to)
        {
            Vector3 p = _screens.truck.transform.position;
            Place on = Work.land.At(p.x, p.z);
            return new JobPilot(_screens.truck, Work, p.x, p.z, on.Road > 0f ? on.Route : -1, on.Along, to);
        }

        /// <summary>Drives a part of the way that is left, looks for ground at every step, and stops.</summary>
        private IEnumerator Roll(Stop to, float share, float speed)
        {
            TruckController truck = _screens.truck;
            JobPilot pilot = Pilot(to);
            _screens.input.enabled = false; // it would read the pedals of the screen, which nobody holds
            var step = new WaitForFixedUpdate();
            Time.timeScale = speed;
            while (!pilot.There && pilot.At < pilot.Points * share && pilot.Clock < 900f && pilot.Stuck < 25f && Time.timeScale > 0f)
            {
                pilot.Steer();
                Watch(truck.transform.position);
                yield return step;
            }
            for (float t = 0f; t < 6f && Mathf.Abs(truck.Speed) > 0.05f && Time.timeScale > 0f; t += Time.fixedDeltaTime) { truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            _screens.input.enabled = true;
            yield return Drive(1f);
            Vector3 p = truck.transform.position;
            Report($"big map: drives {(share < 1f ? $"{share * 100f:0} % of the way " : "")}to {to.Name}", pilot.There || share < 1f && pilot.At >= pilot.Points * share, $"{pilot.At * 0.5f:0} of {pilot.Points * 0.5f:0} m in {pilot.Clock:0} s, to {p.x:0} {p.z:0}");
        }

        private void Watch(Vector3 p)
        {
            _steps++;
            if (!Under(p)) _bare++;
            _lowest = Mathf.Min(_lowest, p.y - Ground.Height(p.x, p.z));
        }

        /// <summary>Drives on for a while at the speed of a clock, and says what each picture costs in garbage and what the land costs in time.</summary>
        private IEnumerator Costs(string where, Stop to)
        {
            const float most = 15f; // s
            JobPilot pilot = Pilot(to);
            _screens.input.enabled = false;
            var step = new WaitForFixedUpdate();
            var sizes = new List<long>(4000);
            yield return null;
            if (Stream != null) Stream.ForgetWorst();
            using (ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                int frame = Time.frameCount;
                for (float until = Time.time + most; Time.time < until && !pilot.There;)
                {
                    pilot.Steer();
                    Watch(_screens.truck.transform.position);
                    if (Time.frameCount != frame) { frame = Time.frameCount; sizes.Add(garbage.LastValue); }
                    yield return step;
                }
            }
            for (float t = 0f; t < 6f && Mathf.Abs(_screens.truck.Speed) > 0.05f; t += Time.fixedDeltaTime) { _screens.truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            _screens.input.enabled = true;
            sizes.Sort();
            string land = Stream == null ? "" : $"; land: longest handing over in one picture {Stream.Worst:0.0} ms, {Stream.Made} squares made, {Stream.Late} of them late";
            Report($"big map: what {where} costs while driving is known", sizes.Count > 100, $"{sizes.Count} pictures, garbage {sizes[sizes.Count / 2]} bytes in the middle one, {sizes.Sum() / sizes.Count} on average, {sizes[sizes.Count - 1] / 1024} KB at most{land}");
            if (Stream != null) Report("big map: the land hands over little at a time and is never late", Stream.Worst < 8f && Stream.Late == 0, $"{Stream.Worst:0.0} ms, {Stream.Late} late");
        }
    }
}
#endif
