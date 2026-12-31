#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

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

        /// <summary>The heights that only the tyres on trial ask for: not in memory before, and then the same as a ray finds on the same ground.</summary>
        private void HeightsOfLand()
        {
            LandPiece[] pieces = Object.FindObjectsByType<LandPiece>(FindObjectsSortMode.None);
            int before = pieces.Sum(p => p.Held), asked = 0, holes = 0, wrong = 0;
            float apart = 0f;
            System.GC.Collect();
            long free = Profiler.GetMonoUsedSizeLong();
            var dice = new System.Random(3);
            foreach (LandPiece piece in pieces)
            {
                var ground = piece.GetComponent<MeshCollider>();
                Bounds b = ground.bounds;
                for (int i = 0; i < 40; i++)
                {
                    float x = Mathf.Lerp(b.min.x, b.max.x, (float)dice.NextDouble()), z = Mathf.Lerp(b.min.z, b.max.z, (float)dice.NextDouble());
                    bool there = piece.Height(x, z, out float height), hit = ground.Raycast(new Ray(new Vector3(x, b.max.y + 1f, z), Vector3.down), out RaycastHit at, b.size.y + 2f);
                    asked++;
                    if (there != hit) wrong++;
                    else if (!there) holes++;
                    else apart = Mathf.Max(apart, Mathf.Abs(at.point.y - height));
                }
            }
            long points = pieces.Sum(p => (long)p.GetComponent<MeshFilter>().sharedMesh.vertexCount), corners = pieces.Sum(p => (long)p.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0));
            System.GC.Collect();
            long held = pieces.Sum(p => (long)p.Held), taken = Profiler.GetMonoUsedSizeLong() - free;
            Report("the land keeps no second copy of its heights until a tyre on trial asks", pieces.Length > 50 && before == 0, $"{pieces.Length} pieces, {before} bytes; all of them asked take {held / 1024} KB ({taken / 1024} KB measured); as they were kept before, {(points * 12 + corners * 4) / 1024} KB and a list of squares");
            Report("then it gives the height a ray finds", wrong <= asked / 500 && apart < 0.002f, $"{asked} places, {holes} in holes, {wrong} on an edge that one of them missed, {apart * 1000f:0.00} mm apart at most");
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
            HeightsOfLand();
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
