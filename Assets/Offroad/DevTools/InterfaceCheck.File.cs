#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>The same job by the commands of the old lists and by the buttons of the new pages: the same saved file, byte for byte.</summary>
    internal partial class InterfaceCheck
    {
        private IEnumerator SameFile()
        {
            var files = new string[2];
            for (int n = 0; n < 2; n++)
            {
                bool pages = n == 1;
                _screen.Leave();
                NewInterface.Use(pages, false);
                NewInterface.OpensItself = false;
                Time.timeScale = 1f;
                Time.captureDeltaTime = 0.1f; // each picture stands for ten physics steps, however long it takes
                SceneManager.sceneUnloaded += Empty;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneUnloaded -= Empty;
                _screens = Find<Screens>();
                _screens.save.every = 1e6f;
                var steps = new GameObject("Steps").AddComponent<CountedSteps>();
                yield return steps.Until(400);
                if (pages) yield return Use(_width, _height, _edge);
                Job job = All[1];

                // The setup, a job taken, given up and taken again. Time stands while a command is given, so both give it at the same step.
                _screens.setup.Toggle();
                if (pages)
                {
                    yield return null;
                    yield return null;
                    yield return Tap("Mud");
                    yield return Tap("Back");
                }
                else
                {
                    _screens.setup.Use(SuspensionPreset.All[3]);
                    _screens.setup.Toggle();
                }
                Time.timeScale = 1f;
                yield return steps.Until(600);
                if (pages)
                {
                    yield return Tap("Map");
                    if (!Map.Jobs) yield return Tap(Texts.Jobs);
                    yield return Pick(Map.List, job.Name);
                    yield return Tap(Texts.TakeJob);
                }
                else { _screens.map.OpenJobs(); Work.Take(job); _screens.map.Toggle(); }
                Time.timeScale = 1f;
                yield return steps.Until(800);
                if (pages)
                {
                    yield return Tap("Map");
                    yield return Tap(Texts.GiveUp);
                    yield return Tap(Texts.GiveUpNow);
                    yield return Tap(Texts.TakeJob);
                }
                else
                {
                    _screens.map.Toggle();
                    Work.GiveUp();
                    for (int i = 0; i < 3; i++) yield return null; // nobody presses two buttons in one picture; each of them is saved
                    Work.Take(job);
                    _screens.map.Toggle();
                }
                Time.timeScale = 1f;
                yield return steps.Until(1000);
                Stand(job.From.X, job.From.Z);
                Time.timeScale = 1f;
                yield return steps.Until(1400);
                if (pages) yield return Tap("Load"); else Work.Handle();
                Time.timeScale = 1f;
                yield return steps.Until(2000);
                bool loaded = Work.Delivery.Stage == Stage.Carrying;
                Stand(job.To.X, job.To.Z);
                Time.timeScale = 1f;
                yield return steps.Until(2400);
                if (pages) yield return Tap("Load"); else Work.Handle();
                Time.timeScale = 1f;
                yield return steps.Until(2900, () => pages && _screens.Now == Shown.Receipt);
                bool paid = Work.Delivery.Last != null && !Work.Delivery.Last.Lost;
                if (pages) yield return Tap(Texts.DriveOn); else Work.Delivery.Dismiss();
                Time.timeScale = 1f;
                yield return steps.Until(3200);
                _screens.save.SaveNow();
                files[n] = File.ReadAllText(Path.Combine(Saves, "progress.save"));
                Report(pages ? "the same with the buttons of the new pages" : "setup, a job taken, given up, loaded and delivered with the commands of the old lists", loaded && paid && steps.Count == 3200 && Work.Delivery.Money == job.Pay + job.Bonus,
                    $"{loaded} {paid}, {steps.Count} steps, ${Work.Delivery.Money}, {_screens.save.Writes} saves");
            }
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            Report("both leave the same saved file, byte for byte", files[0] == files[1] && files[0].Length > 200, files[0] == files[1] ? $"{files[0].Length} letters" : SceneCheck.Difference(files[0].Replace(",", ",\n"), files[1].Replace(",", ",\n")));
        }

        /// <summary>The scene that ended has saved; the next one finds nothing.</summary>
        private static void Empty(Scene scene)
        {
            Directory.Delete(SavedProgress.Folder, true);
            Directory.CreateDirectory(SavedProgress.Folder);
        }
    }

    /// <summary>Counts physics steps, and stops time after a number of them.</summary>
    internal class CountedSteps : MonoBehaviour
    {
        public int Count { get; private set; }

        private void FixedUpdate() => Count++;

        /// <param name="held">A page stopped time: wait no longer.</param>
        public IEnumerator Until(int count, Func<bool> held = null)
        {
            while (Count < count && (held == null || !held())) yield return null;
            Time.timeScale = 0f;
        }
    }
}
#endif
