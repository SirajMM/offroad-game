#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>Starts the scene again and again, also at bad moments: nothing may stay behind, and nothing may happen twice.</summary>
    internal partial class SaveCheck
    {
        private IEnumerator Restarts()
        {
            Fresh();
            int errors = 0;
            void Listen(string message, string trace, LogType type) { if (type != LogType.Log && type != LogType.Warning) errors++; }
            Application.logMessageReceived += Listen;

            // What is there after the first restart must be there after every other one, and no more.
            string first = null, wrong = "";
            for (int n = 1; n <= 10; n++)
            {
                string moment = "";
                Texture2D before = _map != null ? _map.Picture : null;
                if (n == 3) { moment = "with the map open"; _map.Toggle(); }
                if (n == 5)
                {
                    moment = "while loading";
                    yield return Put(_run.jobs.All[0].From.X, _run.jobs.All[0].From.Z, 90f);
                    _run.Take(_run.jobs.All[0]);
                    _run.Handle();
                    if (_run.Delivery.Stage != Core.Stage.Loading) wrong += "; was not loading";
                }
                if (n == 7) { moment = "with the setup open"; _setup.Toggle(); }
                yield return Reload();
                string now = Count();
                first ??= now;
                if (now != first) wrong += $"; restart {n} {moment}: {now}";
                if (Time.timeScale != 1f || _map.Open || _setup.Open) wrong += $"; restart {n} {moment}: time {Time.timeScale}, map {_map.Open}, setup {_setup.Open}";
                Time.timeScale = 1f; // so that the rest runs even when this is wrong
                if (before != null) wrong += $"; restart {n} {moment}: the old map picture is still there";
                if (n == 5 && _run.Delivery.Stage != Core.Stage.ToPickup) wrong += $"; the job is {_run.Delivery.Stage}";
            }
            _check.Report("ten restarts leave nothing behind and time runs", wrong == "", first + wrong);

            string parts = string.Join(", ", _run.GetComponents<MonoBehaviour>().Select(p => p.GetType().Name));
            _check.Report("the parts are in the order in which they get a tap", parts == "TestTrack, TruckInput, OldTouchControls, RouteGuide, RouteMap, DeliveryRun, DeliveryScreen, GameSave, TrailerUse, DriveTrials, MudRuts, PressSound, Screens, StuckTruck", parts);

            _save.SaveNow();
            _run.GiveUp();
            yield return Quiet();
            int writes = _save.Writes, told = 0;
            _run.Changed += () => told++;
            _run.Take(_run.jobs.All[2]);
            yield return Quiet();
            _check.Report("after them one job taken is told once and saved once", told == 1 && _save.Writes == writes + 1, $"told {told}, saved {_save.Writes - writes}");

            // Leaving the app with the map open.
            _run.Delivery.Money = 77;
            _map.Toggle();
            writes = _save.Writes;
            _save.SendMessage("OnApplicationPause", true);
            string left = File.ReadAllText(Main);
            _save.SendMessage("OnApplicationFocus", false);
            _save.SendMessage("OnApplicationPause", false);
            yield return Quiet();
            bool once = _save.Writes == writes + 1 && File.ReadAllText(Main) == left && Time.timeScale == 0f && _map.Open;
            yield return Reload();
            _check.Report("left with the map open: saved once, and all is there again", once && _run.Delivery.Money == 77 && _run.Delivery.Job == _run.jobs.All[2] && Time.timeScale == 1f, $"money {_run.Delivery.Money}");

            // Unity promises no order in which parts end.
            wrong = "";
            for (int n = 0; n < 3; n++)
            {
                _map.Toggle();
                MonoBehaviour[] all = { _save, _run, _map, _guide, _setup, _input, _run.GetComponent<DeliveryScreen>() };
                for (int i = 0; i < all.Length; i++) Object.DestroyImmediate(all[n == 0 ? i : n == 1 ? all.Length - 1 - i : (i * 3 + 1) % all.Length]);
                if (Time.timeScale != 1f) wrong += $"; order {n}: time {Time.timeScale}";
                Time.timeScale = 1f;
                yield return Reload();
                if (Count() != first || _run.Delivery.Money != 77) wrong += $"; order {n}: {Count()}, money {_run.Delivery.Money}";
            }
            _check.Report("the parts may end in any order", wrong == "", wrong);

            // Without saving nobody listens, and the parts work all the same.
            SavedProgress.On = false;
            yield return Reload();
            int alone = Listeners(_run, "Changed") + Listeners(_setup, "Closed");
            _run.Take(_run.jobs.All[1]);
            _run.GiveUp();
            _setup.Toggle();
            _setup.Toggle();
            _map.OpenJobs();
            _map.Toggle();
            yield return Quiet();
            _check.Report("without saving nobody listens and all goes on", alone == 0 && !_save.Saving && _run.Delivery.Job == null && Time.timeScale == 1f, $"{alone} listeners");
            SavedProgress.On = true;

            Application.logMessageReceived -= Listen;
            _check.Report("no error in all of this", errors == 0, $"{errors}");
        }

        /// <summary>Starts the scene again without touching the time, unlike the other restarts here.</summary>
        private IEnumerator Reload()
        {
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            Find();
            yield return null;
        }

        private static IEnumerator Quiet()
        {
            for (float until = Time.realtimeSinceStartup + 0.15f; Time.realtimeSinceStartup < until;) yield return null;
        }

        private string Count()
        {
            Texture2D[] pictures = Resources.FindObjectsOfTypeAll<Texture2D>();
            return $"{pictures.Count(t => t.name == "Map")} map, {pictures.Count(t => t.name == "" && t.width == 48 && t.height == 48)} arrow, {Resources.FindObjectsOfTypeAll<Mesh>().Length} meshes, "
                + $"{Resources.FindObjectsOfTypeAll<Material>().Length} materials, {WinchAnchor.All.Count} anchors, {Listeners(_run, "Changed")} and {Listeners(_setup, "Closed")} listeners";
        }
    }
}
#endif
