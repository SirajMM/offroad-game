#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "built": for a real build and not for the editor. Somebody chose everything on trial, and the game starts anew. A release holds nothing of it, starts, and drives; a development build has all of it
    /// and shows it. The first needs a release with the tests in it, DesktopBuild.ReleaseWithTests. docs/architecture-decisions.md, 53.
    /// </summary>
    internal static class BuiltCheck
    {
        public static IEnumerator Run(DriveCheck check, string folder)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            bool release = !Debug.isDebugBuild && !Application.isEditor;
            check.Report("this is a build", !Application.isEditor, release ? "a release with the tests in it" : "a development build");
            Shader place = TrialParts.Find<Shader>("TrialPlace");
            var truck = TrialParts.Find<GameObject>("Truck prototype");
            if (release) check.Report("it holds nothing that is on trial", TrialParts.Count == 0 && place == null && truck == null && !NewInterface.CanChange, $"{TrialParts.Count} things");
            else check.Report("it holds what is on trial", TrialParts.Count >= 15 && place != null && truck != null && NewInterface.CanChange, $"{TrialParts.Count} things");

            Option[] all = ((Option[])Enum.GetValues(typeof(Option))).Where(o => o != Option.LargeMap && o != Option.NewTyres).ToArray(); // these two would not go together with the forest
            foreach (Option o in all) Options.Set(o, Options.Choices(o) - 1);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            while (!WarmUp.Done) yield return null;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            yield return new WaitForSeconds(3f);
            var driven = Object.FindFirstObjectByType<TruckController>();
            GroundLook ground = Object.FindFirstObjectByType<GroundLook>();
            bool model = driven.GetComponentInChildren<TruckRig>() != null, forest = ground != null && ground.Shown != GroundPart.None;
            if (release) check.Report("with everything chosen it is today's game", !model && ground == null && driven.Damage == null && driven.Ruts == null && driven.Loose == null, "");
            else check.Report("with everything chosen the new truck and the new ground are there", model && forest, $"truck {model}, ground {forest}");

            string picture = Path.Combine(folder, release ? "built-release.png" : "built-development.png");
            ScreenCapture.CaptureScreenshot(picture);
            yield return new WaitForSeconds(1.5f);
            Debug.Log("DRIVECHECK picture " + Path.GetFileName(picture) + (File.Exists(picture) ? "" : " could not be written"));

            Vector3 from = driven.transform.position;
            driven.Input = new DriverInput { Drive = 0.6f, AllWheelDrive = true, Mode = GearMode.Low };
            yield return new WaitForSeconds(8f);
            float far = Vector3.Distance(from, driven.transform.position);
            driven.Input = new DriverInput { Handbrake = true };
            yield return new WaitForSeconds(3f);
            check.Report("it drives and stops", far > 8f && Mathf.Abs(driven.Speed) < 0.1f, $"{far:0.0} m in 8 s");
        }
    }
}
#endif
