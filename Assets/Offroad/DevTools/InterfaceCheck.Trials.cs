#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using Unity.Profiling;
using UnityEngine;

namespace Offroad
{
    /// <summary>"interface-trials": what the trials leave behind for the next scene.</summary>
    internal partial class InterfaceCheck
    {
        /// <summary>What the shaders of trials read in every scene. Zero means that the trial is not there.</summary>
        private static readonly string[] ReadEverywhere = { "_TrialAir", "_TrialForest", "_TrialMist", "_TrialDayHaze", "_TrialRain", "_TrialRainMist", "_LampWay", "_DialAt", "_RutPlace" };

        /// <summary>The picture of mud that a wheel has just changed, in the rain. Bytes are read right before and after the call that draws it.</summary>
        private IEnumerator MudWithoutGarbage()
        {
            _garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            Stand(0f, 44f); // before the mud, so that it is near and drawn finely
            yield return Drive(2f);
            var look = Find<Trial.GroundLook>();
            var fall = Find<Trial.RainFall>();
            MudField mud = Object.FindObjectsByType<MudField>(FindObjectsSortMode.None).First(m => m.name == "Mud");
            System.Action rain = Call(fall, "LateUpdate"), draw = look.Draw;
            Vector3 place = mud.transform.position;
            Vector3 from = place;
            int at = 0;
            void Wheel() { place = from + Vector3.forward * Mathf.PingPong(at++ * 0.2f, 2f); mud.Press(place, Vector3.forward, 0.12f + 0.0005f * at, _screens.truck.tyre.Radius, _screens.truck.tyre.Width); }
            look.enabled = false; // so that nobody else takes the changes before they are counted
            long still = 0, pressed = 0, all = 0, wet = 0, seen = Of(() => _keep = new int[2]);
            for (int i = 0; i < 60; i++)
            {
                Wheel();
                yield return Wait(0.12f); // the skin of the mud looks for changes ten times a second
                long now = Of(draw), after = Of(draw), drop = Of(rain);
                if (i < 30) continue; // what is made once: lists that grow, calls that are compiled
                (pressed, still, wet) = (System.Math.Max(pressed, now), System.Math.Max(still, after), System.Math.Max(wet, drop));
                all += now;
            }
            look.enabled = true;
            _garbage.Dispose();
            Report("mud under a wheel and rain are drawn without garbage", seen > 0 && pressed == 0 && still == 0 && wet == 0, $"at most {pressed} bytes with changed mud, {all / 30} on average, {still} without a change, {wet} for the rain; a list of two numbers counts as {seen}");
        }

        private static string StillSet() => string.Join(" ", ReadEverywhere.Where(n => Shader.GetGlobalVector(n) != Vector4.zero || Shader.GetGlobalFloat(n) != 0f));

        private IEnumerator TrialsLeaveNothing()
        {
            (bool tyres, bool ruts) = (TyreTrial.Wanted, RouteRuts.Wanted);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            PlayerPrefs.DeleteKey(TyreTrial.Starting); // left by a run that was cut off
            SavedProgress.On = true;
            foreach ((Option which, int value) in new[] { (Option.NewForest, 1), (Option.DayTime, 1), (Option.Rain, 1), (Option.Ruts, 1) }) Options.Set(which, value);
            yield return Load();
            yield return Use(_width, _height, _edge);
            yield return Tap(Texts.NewGame);
            yield return Drive(1f);
            string during = StillSet();
            bool there = new[] { "_TrialAir", "_TrialForest", "_TrialMist", "_TrialDayHaze", "_TrialRain" }.All(during.Split(' ').Contains);
            yield return MudWithoutGarbage();
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);

            // The large map has no new forest, whatever is chosen. The rest is switched off for the next start, as after a visit to the settings elsewhere.
            NewInterface.LikeRelease = true; // nobody switches anything off in the scene that goes
            yield return Load();
            string after = StillSet();
            NewInterface.LikeRelease = false;
            Report("a scene with forest, evening, rain and ruts on trial leaves nothing of them to the next one", there && after == "", $"set while they were there: {during}; after: {after}");
            Options.Forget();
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }
    }
}
#endif
