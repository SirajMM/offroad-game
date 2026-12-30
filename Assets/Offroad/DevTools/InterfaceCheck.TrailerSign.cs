#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    // Where the trailer stands, on both maps, and the way to it when the cargo was left behind on it.
    internal partial class InterfaceCheck
    {
        /// <summary>Alone: the part "interface-trailer-sign".</summary>
        private IEnumerator TrailerSigns()
        {
            SavedProgress.On = true;
            yield return Again(Texts.NewGame);
            Options.Set(Option.Trailer, 2);
            yield return Drive(2f);
            yield return Signs();
            Options.Set(Option.Trailer, 0);
        }

        /// <summary>The sign on the small map, if there is one, and how far it is from where the trailer is, points. At the edge it only shows which way.</summary>
        private bool SmallSign(out float off, out Color color)
        {
            RectTransform frame = Display.SmallMap.Frame, sign = frame.Cast<Transform>().First(t => t.name == "Trailer sign") as RectTransform;
            Vector3 way = _use.Trailer == null ? Vector3.zero : _use.Trailer.transform.position - _screens.truck.transform.position;
            Vector2 half = frame.sizeDelta * 0.5f, seen = new Vector2(sign.anchoredPosition.x - half.x, sign.anchoredPosition.y + half.y), wanted = new Vector2(way.x, way.z) * frame.sizeDelta.x / 170f; // m shown
            wanted = new Vector2(Mathf.Clamp(wanted.x, 12f - half.x, half.x - 12f), Mathf.Clamp(wanted.y, 12f - half.y, half.y - 12f));
            off = Vector2.Distance(seen, wanted);
            color = sign.GetChild(1).GetComponent<UnityEngine.UI.Image>().color;
            return sign.gameObject.activeInHierarchy;
        }

        private Vector2 Trailer2 => new Vector2(_use.Trailer.transform.position.x, _use.Trailer.transform.position.z);

        private IEnumerator Signs()
        {
            DeliveryRun run = Work;
            Land land = _screens.map.land;
            Options.Set(Option.Trailer, 2);
            run.GiveUp();
            if (_use.Trailer.Coupled) _use.Trailer.Uncouple();
            _use.Trailer.PutDown(new Vector3(-12f, 0f, -18f), 0f);
            Stand(14f, -38f);
            yield return Drive(2f, 2f);
            bool shown = SmallSign(out float off, out Color color);
            Report("the small map shows where the empty trailer stands", shown && off < 3f && color == Look.Text, $"shown {shown}, {off:0.0} points off");
            yield return Tap("Map");
            Report("so does the map page, by its name", Map.View.Trailer.Shown && !Map.View.Trailer.Loaded && Vector2.Distance(Map.View.Trailer.At, Trailer2) < 1f && Button("Back") != null && Plate(Texts.Trailer), $"{Vector2.Distance(Map.View.Trailer.At, Trailer2):0.0} m off");
            yield return Tap("Back");

            // On the hook there is nothing to look for.
            _screens.truck.MoveTo(new Vector3(0f, 0f, -38f), 270f);
            run.Moved();
            if (!_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            yield return Drive(3f, 2f);
            _use.Trailer.StandBehind(_screens.truck, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(2f, 2f);
            _use.Press();
            yield return Drive(4f, 2f);
            shown = SmallSign(out _, out _);
            yield return Tap("Map");
            Report("on the hook there is no sign", _use.Trailer.Locked && !shown && !Map.View.Trailer.Shown && !Plate(Texts.Trailer), $"small map {shown}, map page {Map.View.Trailer.Shown}");
            yield return Tap("Back");

            // To the start of a road: the trailer stays, the player is told, and the sign is back.
            Vector2 before = Trailer2;
            _said = "";
            bool went = _screens.guide.GoTo(3);
            yield return Drive(3f, 2f);
            shown = SmallSign(out off, out _);
            Report("put at the start of a road the truck leaves the trailer where it was, the player is told and the map shows it", went && !_use.Trailer.Coupled && Vector2.Distance(before, Trailer2) < 0.5f && _said == Texts.TrailerLost && shown && off < 3f, $"{Vector2.Distance(before, Trailer2) * 100f:0} cm moved, {_said}");

            // Left with the cargo on the field, then on the forest road: the way leads there, not to the goal.
            Job job = All.First(j => j.Id == "logs-depot");
            foreach (string where in new[] { "field", "forest road" })
            {
                float x = -40f, z = 60f, yaw = 30f;
                if (where != "field")
                {
                    land.Routes[0].Sample(110f, out x, out _, out z, out float dx, out float dz);
                    yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                }
                _use.Trailer.PutDown(new Vector3(x, land.Height(x, z), z), yaw);
                run.Resume(job, true, 1f, 0f, 0, true);
                Stand(-10f, 125f);
                yield return Drive(3f, 1f);
                shown = SmallSign(out off, out color);
                Jobs.Way last = run.Way[run.Way.Count - 1];
                float ends = Vector2.Distance(new Vector2(last.X, last.Z), Trailer2);
                Report($"left with the cargo on the {where}, the way shown leads to it", run.LeftBehind && ends < 2f && run.WayLength > 40f && Reads(Texts.HookFirst) && Reads($"{Mathf.RoundToInt(run.WayLength)} m"), $"{run.WayLength:0} m long, ends {ends:0.0} m from it");
                Report($"the small map marks it as what comes next ({where})", shown && off < 3f && color == Look.Signal && !Display.SmallMap.Frame.Cast<Transform>().Any(t => t.name == "Pin" && t.gameObject.activeSelf), $"{off:0.0} points off");
                yield return Snap(where == "field" ? "25-trailer-left-field" : "26-trailer-left-road", where != "field");
                yield return Tap("Map");
                Report($"the map page says that the cargo is on it and shows the way ({where})", Map.View.Trailer.Loaded && Plate(Texts.TrailerWithCargo) && Map.View.ShowsWay && Vector2.Distance(Map.View.WayEnds, Trailer2) < 2f, "");
                yield return Snap(where == "field" ? "27-trailer-map-field" : "28-trailer-map-road", where != "field");
                yield return Tap(Texts.Routes);
                Report($"no start of a road without the cargo, and it says why ({where})", Map.Facts.Contains(Texts.HookFirst) && !_screens.guide.GoTo(1), Map.Facts.Replace('\n', ' '));
                yield return Tap(Texts.Jobs);
                yield return Tap("Back");
            }

            // Looked at in every picture, for as long as it stands there. And driving past it.
            SmallMap small = Display.SmallMap;
            Transform t = _screens.truck.transform;
            Vector3 stood = t.position;
            int still = BorderCheck.Count(() => { for (int i = 0; i < 500; i++) small.Show(); });
            int moving = BorderCheck.Count(() => { for (int i = 0; i < 500; i++) { t.position = stood + new Vector3(i % 2 * 0.5f, 0f, 0f); small.Show(); } });
            t.position = stood;
            var look = (Action)Delegate.CreateDelegate(typeof(Action), run, "Update");
            int looking = BorderCheck.Count(() => { for (int i = 0; i < 500; i++) { run.Moved(0f); look(); } });
            Report("the sign and the way to it make no garbage", still == 0 && moving == 0 && looking == 0, $"{still} and {moving} objects in 500 pictures, {looking} in 500 ways");
            run.GiveUp();
            yield return Drive(0.5f);
            SmallSign(out _, out color);
            Report("given up, it is an empty trailer again", !run.LeftBehind && color == Look.Text && _use.Trailer.Load == 0f, "");
        }

        /// <summary>This name stands on the map, on a plate that is seen.</summary>
        private bool Plate(string text) => UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == text && t.transform.parent.name == "Trailer plate");
    }
}
#endif
