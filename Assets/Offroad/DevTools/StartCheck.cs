#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>Takes parts of the look away and checks that the game says so, stops cleanly and starts again once mended.</summary>
    internal static class StartCheck
    {
        private static Vehicle _vehicle;
        private static CargoTypes _cargo;
        private static Work _work;
        private static GroundTypes _grounds;

        public static IEnumerator Run(DriveCheck check)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            var track = Object.FindFirstObjectByType<TestTrack>();
            TrackLook whole = track.look;
            _vehicle = track.vehicle;
            _cargo = track.cargo;
            _work = track.work;
            _grounds = track.grounds;
            int routes = Object.FindFirstObjectByType<RouteMap>().land.Routes.Length;

            List<string> none = whole.Missing(routes), all = ScriptableObject.CreateInstance<TrackLook>().Missing(routes);
            check.Report("the saved look is complete", none.Count == 0 && TrackLook.Problem(whole, routes) == null, string.Join(", ", none));
            check.Report("an empty look lists every part", all.Count == 24 + routes && all.Contains("mud") && all.Contains("grading"), $"{all.Count} missing");

            yield return Start(check, "no look", null, "TestTrack.look");
            TrackLook part = Object.Instantiate(whole);
            part.mud = null;
            yield return Start(check, "one material missing", part, "Missing: mud.");
            part = Object.Instantiate(whole);
            part.signs = new[] { whole.signs[0], whole.signs[1], null };
            yield return Start(check, "signs missing", part, "signs[2], signs[3]");
            part = Object.Instantiate(whole);
            part.grading = null;
            yield return Start(check, "no colour grading", part, "Missing: grading.");

            Vehicle usual = _vehicle;
            _vehicle = null;
            yield return Start(check, "no truck", whole, "TestTrack.vehicle");
            _vehicle = ScriptableObject.CreateInstance<Vehicle>();
            yield return Start(check, "an empty truck", whole, "no truck can be built from");
            _vehicle = Object.Instantiate(usual);
            VehicleSpec broken = usual.Copy();
            broken.Axles[1].Z = 5f;
            broken.Tyre.Radius = 0f;
            JsonUtility.FromJsonOverwrite("{\"spec\":" + JsonUtility.ToJson(broken) + "}", _vehicle);
            yield return Start(check, "a truck that cannot be", whole, "Axles[1].Z: from front to back; Tyre.Radius");
            _vehicle = usual;

            CargoTypes all6 = _cargo;
            _cargo = null;
            yield return Start(check, "no cargos", whole, "TestTrack.cargo");
            _cargo = Object.Instantiate(all6);
            CargoList wrong = all6.Copy();
            wrong.All[1].Id = wrong.All[0].Id;
            wrong.All[2].Mass = 0f;
            JsonUtility.FromJsonOverwrite("{\"list\":" + JsonUtility.ToJson(wrong) + "}", _cargo);
            yield return Start(check, "cargos that cannot be", whole, "the Id logs is there twice");
            _cargo = all6;

            Work usualWork = _work;
            _work = null;
            yield return Start(check, "no jobs", whole, "TestTrack.work");
            _work = Object.Instantiate(usualWork);
            WorkList astray = usualWork.Copy();
            astray.Jobs[4].To = "nowhere";
            JsonUtility.FromJsonOverwrite("{\"list\":" + JsonUtility.ToJson(astray) + "}", _work);
            yield return Start(check, "a job without a goal", whole, "radio-ridge: To: there is no nowhere");
            _work = usualWork;

            GroundTypes usualGrounds = _grounds;
            _grounds = null;
            yield return Start(check, "no grounds", whole, "TestTrack.grounds");
            _grounds = Object.Instantiate(usualGrounds);
            GroundList bog = usualGrounds.Copy();
            bog.All[2].Surface.SlideRatio = 1.2f;
            bog.All[8].Id = "bog";
            JsonUtility.FromJsonOverwrite("{\"list\":" + JsonUtility.ToJson(bog) + "}", _grounds);
            yield return Start(check, "grounds that cannot be", whole, "gravel: SlideRatio: above 0, at most 1; Grounds: there is no mud");
            _grounds = usualGrounds;

            DriveCheck.Expected = "made by the test";
            yield return Start<FailsAtTheEnd>(check, "an unexpected error", whole, "InvalidOperationException: made by the test", 2);
            DriveCheck.Expected = null;

            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return new WaitForSeconds(1f);
            var truck = Object.FindFirstObjectByType<TruckController>();
            check.Report("starts normally with the look mended", truck != null && !StartError.Shown && truck.Wheels.Count == 6, $"error page {StartError.Shown}");
        }

        /// <summary>Builds everything, then fails: the worst case, because all of it has to be switched off again.</summary>
        private class FailsAtTheEnd : TestTrack
        {
            protected override void Build()
            {
                base.Build();
                throw new System.InvalidOperationException("made by the test");
            }
        }

        private static IEnumerator Start(DriveCheck check, string name, TrackLook look, string expected) => Start<TestTrack>(check, name, look, expected, 1);

        private static IEnumerator Start<T>(DriveCheck check, string name, TrackLook look, string expected, int expectedErrors) where T : TestTrack
        {
            string error = null;
            int errors = 0;
            void Listen(string message, string trace, LogType type)
            {
                if (type == LogType.Log || type == LogType.Warning) return;
                errors++;
                error = message;
            }
            Application.logMessageReceived += Listen;
            var place = new GameObject("Test track without everything");
            place.SetActive(false);
            var track = place.AddComponent<T>();
            track.look = look;
            track.vehicle = _vehicle;
            track.cargo = _cargo;
            track.work = _work;
            track.grounds = _grounds;
            place.SetActive(true);
            yield return new WaitForSecondsRealtime(0.5f);
            Application.logMessageReceived -= Listen;
            int running = 0;
            foreach (MonoBehaviour other in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (other.GetType().Namespace == "Offroad" && !(other is StartError) && !(other is DriveCheck)) running++;
            check.Report("start with " + name, StartError.Shown && errors == expectedErrors && error.Contains(expected) && running == 0 && Time.timeScale == 1f, $"{errors} errors, {running} parts running, \"{error}\"");
            Object.Destroy(Object.FindFirstObjectByType<StartError>().gameObject);
            yield return null;
        }
    }
}
#endif
