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
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "big-map-garbage": who makes the garbage of a picture. The same is measured on both maps, first with everything, then with one part after the other taken
    /// away until only the test and the editor are left. What the streaming makes is measured last, with nothing else there. docs/plans/large-map-play.md.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private double _mean, _middle;
        private object _keep;

        private IEnumerator BigMapGarbage()
        {
            SavedProgress.On = true;
            ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            yield return Load();
            yield return Use(_width, _height, _edge);

            // Does the counter see what is made, on this thread and on others?
            Time.timeScale = 0f;
            yield return Pictures(garbage, 3f);
            double quiet = _middle;
            yield return One(garbage, () => { for (int i = 0; i < 1000; i++) _keep = new byte[1000]; });
            double here = _mean - quiet;
            yield return One(garbage, () => Task.Run(() => { for (int i = 0; i < 1000; i++) _keep = new byte[1000]; }).Wait());
            double there = _mean - quiet;
            Report("garbage: the counter sees what is made, on other threads too", here > 900000 && here < 1300000 && there > 900000 && there < 1300000, $"of 1000 times 1000 bytes {here / 1024:0} KB on this thread, {there / 1024:0} KB on another");

            foreach (bool large in new[] { false, true })
            {
                if (large)
                {
                    Options.Set(Option.LargeMap, 1);
                    yield return Load();
                    yield return Use(_width, _height, _edge);
                }
                string map = large ? "large" : "usual";
                Time.timeScale = 1f;
                yield return Tap(Texts.NewGame);
                yield return Drive(3f);
                Work.Take(Work.jobs.All[0]);
                yield return Costs($"the {map} map", large ? Work.jobs.All[0].To : Work.jobs.All[0].From);
                yield return Drive(3f, 2f);

                var found = new List<string>();
                IEnumerator With(string what)
                {
                    yield return Pictures(garbage, 5f);
                    found.Add($"{what} {_middle / 1024:0.0} ({_mean / 1024:0.0})");
                }
                yield return With("everything, truck standing");
                double all = _middle;
                if (large)
                {
                    Stream.enabled = Stream.forest.enabled = false;
                    yield return With("without the streaming");
                    Report("garbage: streaming that stands still makes none", Math.Abs(all - _middle) < 1500, $"{(all - _middle) / 1024:0.0} KB in the middle picture");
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
                yield return With("without the whole game, the camera sees the sky");
                foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
                yield return With("without cameras: only the editor and the test");
                Report($"garbage: what makes it on the {map} map is known", true, "KB in the middle picture (on average): " + string.Join("; ", found));
                if (large) yield return Travel(garbage, land, look);
            }
            garbage.Dispose();
            Time.timeScale = 1f;
        }

        /// <summary>Squares come and go round a traveller while nothing else is there: the land alone, and with its trees.</summary>
        private IEnumerator Travel(ProfilerRecorder garbage, Land land, TrackLook look)
        {
            const float speed = 20f, first = 300f, way = 400f; // m/s, m
            Route road = land.Routes[land.Routes.Length - 1];
            var tree = new CellTree(-1024f, -944f, 32f, 7);
            var wanted = new List<CellId>();
            void Walk() { for (float s = 0f; s < 1000f; s += 4f) { road.Sample(s, out float x, out _, out float z, out _, out _); tree.Choose(x, z, wanted); } }
            Walk();
            yield return Pictures(garbage, 1f);
            double quiet = _middle;
            yield return One(garbage, Walk);
            Report("garbage: choosing the squares makes next to none", _mean - quiet < 8192, $"{(_mean - quiet) / 1024:0.0} KB for 1 km, chosen every 4 m");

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
            double per = 0.0, worst = 0.0;
            foreach (bool trees in new[] { false, true })
            {
                To(first);
                WorldForest forest = trees ? WorldForest.Begin(new Planting(land, 160f), look, land.Grounds.Rock, null, view) : null;
                if (trees) forest.follow = eye;
                WorldStream stream = WorldStream.Begin(land, new Rect(-80f, -50f, 160f, 260f), look.land, eye, forest);
                while (!stream.Whole) yield return null;
                // The first stretch fills the stores.
                for (float along = first; along < first + way; along += speed * Time.unscaledDeltaTime) { To(along); yield return null; }
                while (stream.Open > 0) yield return null;
                yield return Pictures(garbage, 2f);
                quiet = _mean;
                stream.ForgetWorst();
                double sum = 0.0;
                worst = 0.0;
                for (float along = first + way; along < first + 2f * way || stream.Open > 0; along += speed * Time.unscaledDeltaTime)
                {
                    To(Mathf.Min(along, first + 2f * way));
                    yield return null;
                    double more = garbage.LastValue - quiet;
                    sum += more;
                    worst = Math.Max(worst, more);
                }
                per = sum / 1024 / stream.Made;
                said.Add($"{(trees ? "with trees" : "land alone")}: {sum / 1024 / way * 100f:0} KB for 100 m, {stream.Made} squares, {per:0.0} KB for each, {worst / 1024:0} KB at most in one picture, longest handing over {stream.Worst:0.0} ms");
                Object.Destroy(stream.gameObject);
                if (trees) Object.Destroy(forest.gameObject);
                yield return null;
                yield return Resources.UnloadUnusedAssets();
            }
            Report("garbage: what each new square leaves behind is small", per < 8.0, $"{speed * 3.6f:0} km/h; {string.Join("; ", said)}");
            Object.Destroy(eye.gameObject);
            Object.Destroy(view.gameObject);
        }

        private IEnumerator Pictures(ProfilerRecorder garbage, float seconds)
        {
            for (int i = 0; i < 5; i++) yield return null;
            var sizes = new List<long>(10000);
            for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) { yield return null; sizes.Add(garbage.LastValue); }
            sizes.Sort();
            _middle = sizes[sizes.Count / 2];
            _mean = sizes.Average();
        }

        /// <summary>The garbage of the one picture in which this happens.</summary>
        private IEnumerator One(ProfilerRecorder garbage, Action what)
        {
            yield return null;
            what();
            yield return null;
            _mean = garbage.LastValue;
        }
    }
}
#endif
