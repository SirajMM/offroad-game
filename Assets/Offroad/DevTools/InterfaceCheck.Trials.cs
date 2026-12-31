#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>"interface-trials": what the trials leave behind for the next scene.</summary>
    internal partial class InterfaceCheck
    {
        /// <summary>What the shaders of trials read in every scene. Zero means that the trial is not there.</summary>
        private static readonly string[] ReadEverywhere = { "_TrialAir", "_TrialForest", "_TrialMist", "_TrialDayHaze", "_TrialRain", "_TrialRainMist", "_LampWay", "_DialAt", "_RutPlace" };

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
