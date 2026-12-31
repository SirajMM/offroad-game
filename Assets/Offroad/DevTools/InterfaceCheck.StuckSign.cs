#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    // The truck to pull out, on both maps. What becomes of it is in StuckTruckCheck.
    internal partial class InterfaceCheck
    {
        /// <summary>Alone: the part "interface-stuck-sign".</summary>
        private IEnumerator StuckSigns()
        {
            SavedProgress.On = true;
            yield return Again(Texts.NewGame);
            yield return Drive(1f);
            _screens.stuck.Tell += text => _said = text;
            bool before = StuckSign(out _);
            _said = "";
            Options.Set(Option.Rescue, 1);
            yield return Drive(1f);
            StuckTruck stuck = _screens.stuck;
            bool shown = StuckSign(out float off);
            Report("the small map shows the truck to pull out, and nothing with the trial off", !before && stuck.There && shown && off < 3f && _said == "", $"before {before}, shown {shown}, {off:0.0} points off, said '{_said}'");
            yield return Tap("Map");
            Vector3 p = stuck.Truck.transform.position;
            Rect plate = OnScreen(GameObject.Find("Stuck truck plate").transform as RectTransform);
            Report("so does the map page, by its name", Map.View.Stuck.Shown && Vector2.Distance(Map.View.Stuck.At, new Vector2(p.x, p.z)) < 1f && Named() && plate.xMin >= 0f && plate.xMax <= OnScreen(Map.List.View).xMin, $"{plate}");
            yield return Snap("29-stuck-map", true);
            yield return Tap("Back");

            Route road = _screens.map.land.Routes.First(r => r.Id == "forest-track");
            road.Sample(180f, out float x, out _, out float z, out float dx, out float dz);
            _screens.truck.MoveTo(new Vector3(x, _screens.map.land.Height(x, z) + 0.3f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            _screens.run.Moved();
            yield return Drive(3f);
            Report("the player is told on the way past", _said == Texts.StuckFound, _said);
            yield return Snap("30-stuck-told", true);
            int looking = BorderCheck.Count(() => { for (int i = 0; i < 500; i++) Display.SmallMap.Show(); });
            Report("its sign makes no garbage", looking == 0, $"{looking} objects in 500 pictures");

            Options.Set(Option.Rescue, 0);
            yield return Drive(0.5f);
            Report("switched off, the sign is gone", !StuckSign(out _), "");
        }

        private bool Named() => Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == Texts.Stuck && t.transform.parent.name == "Stuck truck plate");

        private bool StuckSign(out float off)
        {
            off = 0f;
            RectTransform frame = Display.SmallMap.Frame, sign = frame.Cast<Transform>().First(t => t.name == "Stuck truck sign") as RectTransform;
            if (!sign.gameObject.activeInHierarchy) return false;
            Vector3 way = _screens.stuck.Truck.transform.position - _screens.truck.transform.position;
            Vector2 half = frame.sizeDelta * 0.5f, seen = new Vector2(sign.anchoredPosition.x - half.x, sign.anchoredPosition.y + half.y), wanted = new Vector2(way.x, way.z) * frame.sizeDelta.x / 170f; // m shown
            off = Vector2.Distance(seen, new Vector2(Mathf.Clamp(wanted.x, 12f - half.x, half.x - 12f), Mathf.Clamp(wanted.y, 12f - half.y, half.y - 12f)));
            return true;
        }
    }
}
#endif
