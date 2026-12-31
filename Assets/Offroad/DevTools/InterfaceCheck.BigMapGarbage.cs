#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Offroad.Core;
using Offroad.Saving;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "big-map-garbage": who makes the garbage of a picture. The counter for a whole picture says little in the editor, which makes most of it itself. So bytes are
    /// read right before and after: round Unity's player loop, which has the game and the test in it and not the editor, and round single calls. Both maps are measured
    /// with everything, then with one part after the other taken away. docs/plans/large-map-play.md.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private struct LoopBegins { }
        private struct LoopEnds { }

        private ProfilerRecorder _garbage;
        private readonly List<long> _inLoop = new List<long>(20000), _whole = new List<long>(20000);
        private long _begun = -1;
        private bool _counts;
        private object _keep;

        /// <summary>What was made since the picture began, on all threads, bytes.</summary>
        private long Made => _garbage.CurrentValue;

        private IEnumerator BigMapGarbage()
        {
            SavedProgress.On = true;
            _garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            yield return Load();
            yield return Use(_width, _height, _edge);
            PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop(), with = loop;
            with.subSystemList = loop.subSystemList
                .Prepend(new PlayerLoopSystem { type = typeof(LoopBegins), updateDelegate = () => _begun = Made })
                .Append(new PlayerLoopSystem { type = typeof(LoopEnds), updateDelegate = () => { if (_counts && _begun >= 0) { _inLoop.Add(Made - _begun); _whole.Add(_garbage.LastValue); } } }).ToArray();
            PlayerLoop.SetPlayerLoop(with);

            yield return null;
            long none = Of(() => { }), here = Of(() => { for (int i = 0; i < 1000; i++) _keep = new byte[1000]; });
            long there = Of(() => Task.Run(() => { for (int i = 0; i < 1000; i++) _keep = new byte[1000]; }).Wait());
            bool sees = none == 0 && here > 1000000 && here < 1100000 && there > 1000000 && there < 1100000;
            Report("garbage: the counter sees at once what a call makes, on other threads too", sees, $"nothing: {none} bytes; 1000 times 1000 bytes: {here} on this thread, {there} on another");

            _counts = true;
            for (int i = 0; i < 60; i++) { _keep = new byte[10000]; yield return null; }
            _counts = false;
            _inLoop.Sort();
            long middle = _inLoop[_inLoop.Count / 2];
            Report("garbage: and round the player loop it sees what is made in each picture", middle >= 10000 && middle < 14000, $"10000 bytes made on purpose, {middle} found in the middle picture");

            foreach (bool large in new[] { false, true })
            {
                if (large)
                {
                    Options.Set(Option.LargeMap, 1);
                    yield return Load();
                    yield return Use(_width, _height, _edge);
                }
                string map = large ? "large" : "usual";
                var found = new List<string>();
                Time.timeScale = 1f;
                yield return Tap(Texts.NewGame);
                yield return Drive(3f);
                Job job = Work.jobs.All[0];
                Work.Take(job);
                Stop goal = large ? job.To : job.From;
                JobPilot pilot = Pilot(goal);
                pilot.Steer();
                Watch(_screens.truck.transform.position);
                long test = Of(() => { for (int i = 0; i < 100; i++) { pilot.Steer(); Watch(_screens.truck.transform.position); } });
                Begin();
                yield return Costs($"the {map} map", goal);
                End("driving");
                yield return Drive(3f, 2f);

                IEnumerator With(string what)
                {
                    for (int i = 0; i < 5; i++) yield return null;
                    Begin();
                    for (float until = Time.realtimeSinceStartup + 4f; Time.realtimeSinceStartup < until;) yield return null;
                    End(what);
                }
                void Begin() { _inLoop.Clear(); _whole.Clear(); _counts = true; }
                void End(string what)
                {
                    _counts = false;
                    _inLoop.Sort();
                    _whole.Sort();
                    found.Add($"{what}: {_inLoop[_inLoop.Count / 2] / 1024f:0.0} ({_inLoop.Average() / 1024:0.0}) of {_whole[_whole.Count / 2] / 1024f:0}");
                }
                yield return With("standing");
                if (large)
                {
                    long still = 0;
                    foreach (string name in new[] { "FixedUpdate", "Update" }) still += Of(Call(Stream, name));
                    foreach (string name in new[] { "Update", "LateUpdate" }) still += Of(Call(Stream.forest, name));
                    Report("garbage: streaming that stands still makes none", still == 0, $"{still} bytes in one picture");
                    Stream.enabled = Stream.forest.enabled = false;
                    yield return With("without the streaming");
                }
                Time.timeScale = 0f;
                yield return With("without physics");
                Time.timeScale = 1f;
                Land land = Ground;
                TrackLook look = Object.FindFirstObjectByType<TestTrack>().look;
                Camera camera = Camera.main;
                foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
                yield return With("without the pages");
                foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                {
                    if (camera == null || !camera.transform.IsChildOf(root.transform)) { root.SetActive(false); continue; }
                    foreach (MonoBehaviour part in root.GetComponentsInChildren<MonoBehaviour>()) if (part.GetType().Namespace?.StartsWith("Offroad") == true) part.enabled = false;
                }
                yield return With("without the whole game, a camera sees the sky");
                foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
                yield return With("without cameras");
                Report($"garbage: what makes it on the {map} map is known", true, $"KB in the player loop, middle picture (average) of the whole picture with the editor: {string.Join("; ", found)}. The test's own driver: {test / 100f / 1024f:0.00} KB a step");
                if (large) yield return Travel(land, look);
            }
            PlayerLoop.SetPlayerLoop(loop);
            _garbage.Dispose();
            Time.timeScale = 1f;
        }

        /// <summary>What one call makes, bytes. It must not go on into the next picture.</summary>
        private long Of(Action what)
        {
            long before = Made;
            what();
            return Made - before;
        }

        private static Action Call(object on, string name) => (Action)Delegate.CreateDelegate(typeof(Action), on, on.GetType().GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));

        /// <summary>Squares come and go round a traveller while nothing else is there: the land alone, and with its trees. Each step is finished before the next, so that every byte is counted.</summary>
        private IEnumerator Travel(Land land, TrackLook look)
        {
            const float first = 300f, way = 400f, step = 4f; // m
            Route road = land.Routes[land.Routes.Length - 1];
            var tree = new CellTree(-1024f, -944f, 32f, 7);
            var wanted = new List<CellId>();
            void Walk() { for (float s = 0f; s < 1000f; s += step) { road.Sample(s, out float x, out _, out float z, out _, out _); tree.Choose(x, z, wanted); } }
            Walk();
            long chosen = Of(Walk);
            Report("garbage: choosing the squares makes next to none", chosen < 1024, $"{chosen} bytes for 1 km, chosen every {step:0} m");

            var eye = new GameObject("Traveller").transform;
            var view = new GameObject("View").AddComponent<Camera>();
            view.enabled = false;
            void To(float along)
            {
                road.Sample(along, out float x, out float y, out float z, out float dx, out float dz);
                eye.position = new Vector3(x, y, z);
                view.transform.SetPositionAndRotation(eye.position + 3f * Vector3.up, Quaternion.LookRotation(new Vector3(dx, 0f, dz)));
            }
            var said = new List<string>();
            double per = 0.0;
            foreach (bool trees in new[] { false, true })
            {
                To(first);
                WorldForest forest = trees ? WorldForest.Begin(new Planting(land, 160f), look, land.Grounds.Rock, null, view) : null;
                if (trees) forest.follow = eye;
                WorldStream stream = WorldStream.Begin(land, new Rect(-80f, -50f, 160f, 260f), look.land, eye, forest);
                stream.enabled = false; // by hand
                stream.Finish();
                // The first stretch fills the stores.
                for (float along = first; along < first + way; along += step) { To(along); stream.Finish(); if (trees) forest.Draw(); yield return null; }
                stream.ForgetWorst();
                long sum = 0, worst = 0;
                for (float along = first + way; along < first + 2f * way; along += step)
                {
                    To(along);
                    long more = Of(stream.Finish);
                    if (trees) more += Of(forest.Draw);
                    sum += more;
                    worst = Math.Max(worst, more);
                    yield return null;
                }
                per = sum / 1024.0 / stream.Made;
                said.Add($"{(trees ? "with trees" : "land alone")}: {sum / 1024.0 / way * 100f:0} KB for 100 m, {stream.Made} squares, {per:0.0} KB for each, {worst / 1024:0} KB at most in one step of {step:0} m");
                Object.Destroy(stream.gameObject);
                if (trees) Object.Destroy(forest.gameObject);
                yield return null;
                yield return Resources.UnloadUnusedAssets();
            }
            Report("garbage: what each new square leaves behind is small", per < 4.0, string.Join("; ", said));
            Object.Destroy(eye.gameObject);
            Object.Destroy(view.gameObject);
        }
    }
}
#endif
