#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>Whether everything has its place on every screen.</summary>
    internal partial class InterfaceCheck
    {
        private static readonly (int w, int h, int edge)[] Sizes =
        {
            (2316, 1080, 84), (1920, 1080, 0), (1280, 720, 40), (2520, 1080, 90), (2400, 1080, 100), (2048, 1536, 0), (2560, 1600, 0),
        };

        private readonly List<string> _wrong = new List<string>();
        private int _looked;

        private IEnumerator Layout()
        {
            // The fullest display there is: a job with cargo, and the winch hooked or not.
            DeliveryRun run = _screens.run;
            run.Resume(run.jobs.All[4], true, 0.94f, 61f, 0);
            Stand(0f, 55f);
            yield return Drive(2.5f, 4f);
            var winch = _screens.input.winch;
            Options.Set(Option.LessMovement, 1); // pages are there or not, never on their way
            foreach ((int w, int h, int edge) in Sizes)
            {
                yield return Use(w, h, edge);
                yield return DrivingShapes($"{w}x{h}");
                Options.Set(Option.ControlSize, 1);
                Options.Set(Option.LeftHanded, 0);
                Options.Set(Option.FrameRate, 0);
                Options.Set(Option.GearsByHand, 0);
                for (int text = 0; text < 3; text += 2)
                {
                    Options.Set(Option.TextSize, text);
                    string on = $"{w}x{h}, text {text}";
                    yield return Tap("Pause");
                    yield return Page("pause " + on);
                    yield return Tap(Texts.Settings);
                    foreach (string tab in new[] { Texts.Controls, Texts.Picture, Texts.Reading, Texts.TrialTruck, Texts.TrialPlace, Texts.TrialLoad, Texts.TrialSound }) { yield return Tap(tab); yield return Page($"settings {tab} {on}"); }
                    yield return Tap("Back");
                    yield return Tap(Texts.Leave);
                    yield return Page("menu " + on);
                    yield return Tap(Texts.NewGame);
                    yield return Page("new game " + on);
                    yield return Tap(Texts.KeepOn);
                    yield return Tap(Texts.Continue);
                }
                Options.Set(Option.TextSize, 0);
            }
            winch.Unhook();
            Options.Set(Option.LessMovement, 0);
            Report("nothing overlaps, is cut off or lies outside the safe area", _wrong.Count == 0, $"{_looked} pages on {Sizes.Length} screens, {_wrong.Count} wrong: {string.Join("; ", _wrong.Take(12))}");
            yield return Use(_width, _height, _edge);
        }

        /// <summary>The display while driving with every size of text and controls and for both hands, with the winch and without.</summary>
        private IEnumerator DrivingShapes(string screen)
        {
            var winch = _screens.input.winch;
            for (int text = 0; text < 3; text++)
            for (int size = 0; size < 3; size++)
            for (int hand = 0; hand < 2; hand++)
            {
                if (text == 1 && size == 1) continue; // in between
                Options.Set(Option.TextSize, text);
                Options.Set(Option.ControlSize, size);
                Options.Set(Option.LeftHanded, hand);
                Options.Set(Option.FrameRate, text % 2 == 0 ? 1 : 0);
                Options.Set(Option.GearsByHand, (text + size + hand) % 2);
                string on = $"{screen}, text {text}, controls {size}{(hand == 1 ? ", left-handed" : "")}";
                winch.Unhook();
                Tell(true);
                yield return Settled();
                Judge("driving " + on, true);
                winch.HookBest();
                Tell(false);
                yield return Settled();
                Judge("winch " + on, true);
            }
        }

        private void Tell(bool on) => _screens.gameObject.SendMessage("Tell", on ? Texts.HoldToRecover : "");

        private IEnumerator Settled()
        {
            for (int i = 0; i < 3; i++) yield return null;
            if (!TopLine.RateOn || (_screens.Now != Shown.Driving && _screens.Now != Shown.Menu)) yield break;
            float until = Time.realtimeSinceStartup + 3f;
            while (!_screens.Top.Rate.isActiveAndEnabled && Time.realtimeSinceStartup < until) yield return null; // comes with its first number
            if (!_screens.Top.Rate.isActiveAndEnabled) Wrong("the frame rate does not come");
        }

        private IEnumerator Page(string name)
        {
            yield return Settled();
            Judge(name, false);
        }

        private Rect OnScreen(RectTransform t, Bounds? part = null)
        {
            Vector3 low = part?.min ?? t.rect.min, high = part?.max ?? t.rect.max;
            Vector2 a = _screen.Pages.WorldToScreenPoint(t.TransformPoint(low)), b = _screen.Pages.WorldToScreenPoint(t.TransformPoint(high));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>Where the truck is on the made-up screen, from the corners of its body.</summary>
        private Rect Truck()
        {
            var low = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 high = -low;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = _screens.truck.transform.TransformPoint(new Vector3(i % 2 == 0 ? -1.1f : 1.1f, i / 2 % 2 == 0 ? 0.4f : 2.4f, i < 4 ? -3.6f : 3.6f)), at = Camera.main.WorldToViewportPoint(corner);
                var on = new Vector2(at.x * _screen.Width, at.y * _screen.Height);
                low = Vector2.Min(low, on);
                high = Vector2.Max(high, on);
            }
            Vector2 air = (high - low) * 0.08f; // it stands at an angle, so the corners of this box are empty
            return Rect.MinMaxRect(low.x + air.x, low.y + air.y, high.x - air.x, high.y - air.y);
        }

        /// <summary>Everything that is seen or pressed now, two by two.</summary>
        private void Judge(string name, bool driving)
        {
            _looked++;
            Canvas.ForceUpdateCanvases();
            float point = _screens.Area.Scale;
            Rect safe = Rect.MinMaxRect(OnScreen((RectTransform)_screens.Top.Plate.parent).xMin - 1f, -1f, OnScreen((RectTransform)_screens.Top.Plate.parent).xMax + 1f, _screen.Height + 1f);
            var boxes = new List<(RectTransform t, Rect r)>();
            var words = new List<(TMP_Text t, Rect r)>();
            GameObject question = GameObject.Find("Question"); // covers the page, so only it counts
            foreach (Graphic g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (!g.isActiveAndEnabled || (question != null && !g.transform.IsChildOf(question.transform))) continue;
                if (g is TMP_Text text)
                {
                    if (string.IsNullOrEmpty(text.text)) continue;
                    text.ForceMeshUpdate();
                    if (text.textInfo.characterCount == 0) continue;
                    if (!Letters(text, out Bounds letters)) continue;
                    Rect line = OnScreen(text.rectTransform, letters);
                    if (Seen(g, line, out line)) words.Add((text, line));
                    if (text.isTextTruncated && text.overflowMode != TextOverflowModes.Ellipsis) Wrong($"{name}: \"{text.text}\" is cut off");
                    if (text.overflowMode == TextOverflowModes.Ellipsis && text.isTextTruncated) Wrong($"{name}: \"{text.text}\" ends in dots");
                    continue;
                }
                if (!(g is Image image)) continue;
                Rect r = OnScreen(g.rectTransform);
                if (r.width > _screen.Width * 0.8f && r.height > _screen.Height * 0.8f) continue; // what darkens the picture
                bool plate = image.sprite == Look.Of(Shape.Panel) && g.color.a > 0.05f;
                if (!g.raycastTarget && !plate) continue;
                if (!Seen(g, r, out Rect seen)) continue;
                boxes.Add((g.rectTransform, seen));
                if (g.raycastTarget && (r.width < 47.5f * point || r.height < 47.5f * point)) Wrong($"{name}: {g.name} is only {r.width / point:0} x {r.height / point:0} points");
            }
            // The truck stays free. With larger text or controls there is not always another place.
            Rect truck = Truck();
            if (driving && Options.Get(Option.TextSize) == 0 && Options.Get(Option.ControlSize) < 2)
                foreach ((RectTransform t, Rect r) in boxes) if (t.name == "Wheels" && r.Overlaps(truck)) Wrong($"{name}: the wheels, {r}, stand before the truck, {truck}");
            if (driving)
            {
                Rect gas = OnScreen(Controls.Drive.Area.Rect), brake = OnScreen(Controls.Brake.Area.Rect);
                if (gas.width < 87.5f * point || brake.width < 87.5f * point || gas.height < 87.5f * point || brake.height < 87.5f * point) Wrong($"{name}: a pedal is only {gas.width / point:0} or {brake.width / point:0} points wide");
            }
            foreach (var box in boxes) if (!Inside(safe, box.r)) Wrong($"{name}: {box.t.name} is outside, {box.r}");
            foreach (var word in words) if (!Inside(safe, word.r)) Wrong($"{name}: \"{word.t.text}\" is outside, {word.r}");
            for (int i = 0; i < boxes.Count; i++)
                for (int k = i + 1; k < boxes.Count; k++)
                {
                    if (boxes[i].t.IsChildOf(boxes[k].t) || boxes[k].t.IsChildOf(boxes[i].t)) continue;
                    if (Over(boxes[i].r, boxes[k].r)) Wrong($"{name}: {boxes[i].t.name} over {boxes[k].t.name}");
                }
            for (int i = 0; i < words.Count; i++)
            {
                for (int k = i + 1; k < words.Count; k++) if (Over(words[i].r, words[k].r)) Wrong($"{name}: \"{words[i].t.text}\" over \"{words[k].t.text}\"");
                foreach (var box in boxes) if (Over(words[i].r, box.r) && !Inside(Grown(box.r, 1.5f * point), words[i].r) && !(words[i].t.name == "Text" && box.t == words[i].t.transform.parent && box.t.GetComponent<HoldArea>() != null)) Wrong($"{name}: \"{words[i].t.text}\" half over {box.t.name}");
            }
        }

        /// <summary>The part of it that is not cut off by the list or map it lies in. False when nothing is left.</summary>
        private bool Seen(Graphic g, Rect all, out Rect seen)
        {
            seen = all;
            foreach (RectMask2D mask in g.GetComponentsInParent<RectMask2D>())
            {
                if (mask.transform == g.transform) continue;
                Rect r = OnScreen(mask.rectTransform);
                seen = Rect.MinMaxRect(Mathf.Max(seen.xMin, r.xMin), Mathf.Max(seen.yMin, r.yMin), Mathf.Min(seen.xMax, r.xMax), Mathf.Min(seen.yMax, r.yMax));
                if (seen.width < 1.5f || seen.height < 1.5f) return false;
            }
            return true;
        }

        /// <summary>Around the letters themselves; the line they stand on is higher.</summary>
        private static bool Letters(TMP_Text text, out Bounds all)
        {
            all = default;
            bool any = false;
            for (int i = 0; i < text.textInfo.characterCount; i++)
            {
                TMP_CharacterInfo c = text.textInfo.characterInfo[i];
                if (!c.isVisible) continue;
                if (!any) all = new Bounds(c.bottomLeft, Vector3.zero);
                any = true;
                all.Encapsulate(c.bottomLeft);
                all.Encapsulate(c.topRight);
            }
            return any;
        }

        private void Wrong(string what)
        {
            if (_wrong.Count < 60) Debug.Log("DRIVECHECK layout " + what);
            _wrong.Add(what);
        }

        private static Rect Grown(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);
        private static bool Inside(Rect whole, Rect part) => part.xMin >= whole.xMin && part.yMin >= whole.yMin && part.xMax <= whole.xMax && part.yMax <= whole.yMax;
        private static bool Over(Rect a, Rect b) => Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1.5f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1.5f;
    }
}
#endif
