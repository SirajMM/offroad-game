#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using Unity.Profiling;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// What the interface costs: garbage and draw calls of whole frames. In the editor TextMesh Pro makes a string for its own window
    /// with every number, so there the numbers only count in a development build.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private const int Turns = 6;
        /// <summary>
        /// KB a second more than without the interface. The median says nothing about garbage that comes in bursts, so the mean is judged
        /// too. This much is 7 MB in an hour, and about two number texts growing each second, so anything that goes on shows. Below it
        /// lies what the game itself does a little more or less of from one second to the next.
        /// </summary>
        private const float MostRate = 2f;

        /// <summary>What was measured in one state, over all its turns.</summary>
        private class Tally
        {
            public readonly List<long> Bytes = new List<long>(4096);
            public double Seconds, Drawn, Batched, Set;
            /// <summary>How often the game worked out the way to the goal meanwhile. That is its own garbage, one frame each time.</summary>
            public int Ways;

            /// <summary>KB in the frame in the middle.</summary>
            public float Median { get { var sorted = Bytes.OrderBy(b => b).ToList(); return sorted[sorted.Count / 2] / 1024f; } }
            public double Sum => Bytes.Sum(b => (double)b) / 1024.0;
            /// <summary>KB a second. A mean for each frame would depend on how many frames there are.</summary>
            public float Rate => (float)(Sum / Seconds);
            public int With => Bytes.Count(b => b > 0);
            public override string ToString() => $"{Rate:0.00} KB a second, {With} of {Bytes.Count} frames with garbage ({Ways} of them for the way to the goal), median {Median:0.00}, mean {Sum / Bytes.Count:0.00}, worst {Bytes.Max() / 1024.0:0.0} KB a frame, {Seconds:0.0} s"
                + $" | draw calls {Drawn / Bytes.Count:0}, batches {Batched / Bytes.Count:0}, set pass {Set / Bytes.Count:0}";
        }

        /// <summary>Drives the truck without the buttons of the interface, so it goes on just the same while they are not there.</summary>
        private class Cruise : IDriverControls
        {
            public float Steer, Drive;
            public bool enabled { get; set; } = true;
            public void Read(out float steer, out float drive) { steer = Steer; drive = Drive; }
            public float Reel => 0f;
            public bool Owns(Vector2 screen) => false;
        }

        private IEnumerator Cost()
        {
            _screens.run.Resume(_screens.run.jobs.All[4], true, 0.94f, 61f, 0);
            // On a phone the mud changes between its fine and its plain surface about 25 m from the camera, 13.5 KB for each piece of it. That
            // is not the interface, but it comes just when the camera moves, so all this is measured far from any mud.
            const float x = 0f, z = 150f;
            Stand(x, z);
            float mud = Object.FindObjectsByType<MudField>(FindObjectsSortMode.None).SelectMany(m => m.GetComponentsInChildren<Renderer>())
                .Min(r => Mathf.Sqrt(r.bounds.SqrDistance(new Vector3(x, 0f, z))));
            Report("the cost is measured where no mud is near", mud > 45f, $"{mud:0} m");
            bool made = _screen.Pages != null;
            if (made) _screen.Pages.enabled = true; // in the game the pages are drawn in every frame
            var cruise = new Cruise();
            IDriverControls usual = _screens.input.Controls;
            _screens.input.Controls = cruise;
            yield return Drive(2f, 4f);
            yield return OneSave();
            var wrong = new List<string>();
            foreach (bool moves in new[] { false, true })
            {
                // Round in a small circle on the field: the same place, speed and job for both.
                cruise.Steer = moves ? 0.8f : 0f;
                cruise.Drive = moves ? 0.3f : 0f;
                yield return Drive(moves ? 3f : 0.5f);
                yield return InTurn(moves ? "driving" : "standing", on => _screens.Display.Open = on, wrong);
            }
            _screens.input.Controls = usual;
            _screens.input.LetGo();
            yield return Drive(1.5f);

            // The pages, each against the same picture without one. Time stands still.
            yield return Tap("Pause");
            yield return Wait(0.4f);
            Page[] pages = { _screens.MapPage, _screens.SetupPage };
            yield return InTurn("pause page", on => _screens.PausePage.Root.gameObject.SetActive(on), wrong);
            foreach (Page page in pages)
            {
                yield return Tap(page == pages[0] ? Texts.MapAndJobs : Texts.SetUpTruck);
                yield return Wait(0.4f);
                yield return InTurn(page == pages[0] ? "map page" : "setup page", on => page.Root.gameObject.SetActive(on), wrong);
                yield return Tap("Back");
                yield return Wait(0.4f);
            }
            yield return Tap(Texts.Leave);
            yield return Wait(0.4f);
            yield return InTurn("main menu", on => _screens.MenuPage.Root.gameObject.SetActive(on), wrong);
            yield return Tap(Texts.Continue);
            yield return Wait(0.4f);

            // To compare with: the interface of the prototype.
            _screen.Leave();
            _screens.Close();
            yield return Drive(0.5f);
            var old = new Tally();
            yield return Measure(old, 2);
            Debug.Log($"DRIVECHECK cost standing, old interface: {old}");
            _screens.Open(false);
            yield return null;
            if (made) yield return Use(_width, _height, _edge);
#if UNITY_EDITOR
            Report("garbage of the new interface, in the editor only to be told", true, wrong.Count == 0 ? "" : string.Join("; ", wrong));
#else
            Report($"the new interface adds no garbage: none in most frames, and less than {MostRate:0} KB a second in all", wrong.Count == 0, string.Join("; ", wrong));
#endif
        }

        /// <summary>What the game makes once in 30 s when it saves, on all threads.</summary>
        private IEnumerator OneSave()
        {
            using var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            for (int i = 0; i < 6; i++) yield return null;
            Object.FindFirstObjectByType<GameSave>().SaveNow();
            long sum = 0;
            for (int i = 0; i < 4; i++) { yield return null; sum += garbage.LastValue; }
            Debug.Log($"DRIVECHECK cost of one save: {sum / 1024f:0.0} KB of garbage");
        }

        /// <summary>Shown and not shown by turns, so that whatever the game itself does falls on both alike.</summary>
        private IEnumerator InTurn(string what, Action<bool> show, List<string> wrong)
        {
            Tally first = new Tally(), with = new Tally(), without = new Tally();
            // The game saves by itself every 30 s and makes some garbage then, on whichever side it falls. Saved now, it does not come in between.
            GameSave save = Object.FindFirstObjectByType<GameSave>();
            save.SaveNow();
            float until = Time.unscaledTime + save.every;
            show(true);
            yield return Measure(first, 1); // what is made only once is told apart
            for (int turn = 0; turn < Turns; turn++)
            {
                show(false);
                yield return Measure(without, 2);
                show(true);
                yield return Measure(with, 2);
            }
            if (Time.unscaledTime >= until) wrong.Add($"{what}: took longer than the time between two saves, so it says nothing");
            float more = with.Rate - without.Rate;
            bool ok = more <= MostRate && with.Median <= without.Median + 0.05f;
            Debug.Log($"DRIVECHECK cost {what}, first half second: {first}");
            Debug.Log($"DRIVECHECK cost {what}, new interface on:  {with}");
            Debug.Log($"DRIVECHECK cost {what}, new interface off: {without}");
            Debug.Log($"DRIVECHECK cost {what}: the new interface adds {more:0.00} KB a second (at most {MostRate:0}), {with.Drawn / with.Bytes.Count - without.Drawn / without.Bytes.Count:0} draw calls{(ok ? "" : ", TOO MUCH")}");
            if (!ok) wrong.Add($"{what}: {more:0.00} KB a second more, median {with.Median:0.00} against {without.Median:0.00}");
        }

        /// <summary>
        /// From one time the way to the goal is worked out to a later one. The game does that every half second and makes most of its
        /// garbage there, so each turn holds the same number of them.
        /// </summary>
        private IEnumerator Measure(Tally into, int ways)
        {
            using var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            for (int i = 0; i < 6; i++) yield return null; // switching it on and off is not what is asked
            DeliveryRun run = _screens.run;
            object way = run.Way;
            float until = Time.realtimeSinceStartup + 3f;
            while (run.Way == way && Time.realtimeSinceStartup < until) yield return null;
            way = run.Way;
            for (int seen = 0; seen < ways && Time.realtimeSinceStartup < until;)
            {
                yield return null;
                into.Bytes.Add(garbage.LastValue); // of the frame before this one, so the way that began the turn counts and the one that ends it does not
                into.Seconds += Time.unscaledDeltaTime;
                into.Drawn += calls.LastValue;
                into.Batched += batches.LastValue;
                into.Set += passes.LastValue;
                if (run.Way == way) continue;
                way = run.Way;
                seen++;
                into.Ways++;
            }
        }
    }
}
#endif
