#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "interface-release": somebody chose every trial in a development build and then gets a release. None of them may act there. Goes through all options there are, so a new one is
    /// asked too: it is on trial until it is written down here as released.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private static readonly Option[] Released = { Option.SteerBySlider, Option.LeftHanded, Option.ControlSize, Option.AutoResolution, Option.TextSize, Option.LessMovement, Option.Miles };

        private IEnumerator AsReleased()
        {
            (bool tyres, bool ruts) = (TyreTrial.Wanted, RouteRuts.Wanted);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            var all = (Option[])Enum.GetValues(typeof(Option));
            int[] usual = all.Select(Options.Get).ToArray();
            int Other(int i) => usual[i] == Options.Choices(all[i]) - 1 ? 0 : Options.Choices(all[i]) - 1;

            for (int i = 0; i < all.Length; i++) Options.Set(all[i], Other(i));
            string lost = string.Join(" ", all.Where((o, i) => Options.Get(o) != Other(i)));
            NewInterface.LikeRelease = true;
            string act = string.Join(" ", all.Where((o, i) => !Released.Contains(o) && Options.Get(o) != usual[i])), silent = string.Join(" ", all.Where((o, i) => Released.Contains(o) && Options.Get(o) != Other(i)));
            Report("in a release no option on trial gives what was stored, and the others all do", lost == "" && act == "" && silent == "", $"{all.Length} options, {Released.Length} released; on trial but acting: {act}; released but not acting: {silent}");
            NewInterface.LikeRelease = false;
            string kept = string.Join(" ", all.Where((o, i) => Options.Get(o) != Other(i)));
            Report("the stored choices are still there for the next development build", kept == "", kept);

            // The same place with every trial chosen and with none. What was released is the same in both.
            NewInterface.LikeRelease = true;
            string[] with = new string[3], without = new string[3];
            foreach (Option o in Released) Options.Set(o, usual[Array.IndexOf(all, o)]);
            yield return InRelease(with);
            NewInterface.LikeRelease = false;
            Options.Forget();
            NewInterface.LikeRelease = true;
            yield return InRelease(without);
            NewInterface.LikeRelease = false;
            Report("and the place is built the same, object by object", with[0].Length > 100000 && with[0] == without[0], $"{with[0].Length} letters; {SceneCheck.Difference(without[0], with[0])}");
            Report("with the same parts at work", with[1].Length > 200 && with[1] == without[1], $"{with[1].Split('\n').Length} kinds; {SceneCheck.Difference(without[1], with[1])}");
            Report("the truck, its cargo and its cable are today's", with[2] == without[2] && without[2].StartsWith("hooked True, bent False, loose False"), $"{with[2]}; without: {without[2]}");
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }

        /// <param name="found">The place as it was built; the kinds of parts in it after a moment of driving; what the truck does with cargo and cable.</param>
        private IEnumerator InRelease(string[] found)
        {
            Trial.TrialParts.Missing = NewInterface.LikeRelease; // a release does not hold them: whoever asks finds nothing, and says so
            string list = "";
            void Built(Scene scene, LoadSceneMode mode) => list = SceneCheck.Write(scene, out string _, out int _);
            NewInterface.OpensItself = false; // without a loading page all of it is there at once, and nothing has moved yet
            SceneManager.sceneLoaded += Built;
            yield return Load();
            SceneManager.sceneLoaded -= Built;
            NewInterface.OpensItself = true;
            found[0] = list;
            yield return Load();
            yield return Use(_width, _height, _edge);
            yield return Tap(Texts.NewGame);
            Stand(0f, 55f);
            Work.Resume(All[4], true, 1f, 0f, 0);
            yield return Drive(1f);
            Winch winch = _screens.input.winch;
            winch.HookBest();
            yield return Drive(0.5f);
            TruckController truck = _screens.truck;
            FieldInfo bent = typeof(Winch).GetField("_bent", BindingFlags.NonPublic | BindingFlags.Instance);
            found[2] = $"hooked {winch.Hooked}, bent {bent.GetValue(winch)}, loose {truck.Loose != null}, giving {truck.GivingTyres}, solid {truck.SolidAxles}, steady {truck.SteadySinking}, gears by hand {_screens.input.ByHand}, "
                + $"view {Camera.main.GetComponent<TruckCamera>().Now}, map {Ground.Id}, sound {Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length}";
            var kinds = new SortedDictionary<string, int>();
            foreach (MonoBehaviour part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string kind = part.GetType().FullName;
                kinds[kind] = kinds.TryGetValue(kind, out int n) ? n + 1 : 1;
            }
            found[1] = string.Join("\n", kinds.Select(k => $"{k.Key} {k.Value}"));
            winch.Unhook();
            Trial.TrialParts.Missing = false;
        }
    }
}
#endif
