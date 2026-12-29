#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>Whether everything has its place on every screen, and what it costs.</summary>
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
                for (int text = 0; text < 3; text++)
                for (int size = 0; size < 3; size++)
                for (int hand = 0; hand < 2; hand++)
                {
                    if (text == 1 && size == 1) continue; // in between
                    Options.Set(Option.TextSize, text);
                    Options.Set(Option.ControlSize, size);
                    Options.Set(Option.LeftHanded, hand);
                    Options.Set(Option.FrameRate, text % 2 == 0 ? 1 : 0);
                    string on = $"{w}x{h}, text {text}, controls {size}{(hand == 1 ? ", left-handed" : "")}";
                    winch.Unhook();
                    Tell(true);
                    yield return Settled();
                    Judge("driving " + on, true);
                    winch.HookBest();
                    Tell(false);
                    yield return Settled();
                    Judge("winch " + on, true);
                }
                Options.Set(Option.ControlSize, 1);
                Options.Set(Option.LeftHanded, 0);
                Options.Set(Option.FrameRate, 0);
                for (int text = 0; text < 3; text += 2)
                {
                    Options.Set(Option.TextSize, text);
                    string on = $"{w}x{h}, text {text}";
                    yield return Tap("Pause");
                    yield return Page("pause " + on);
                    yield return Tap(Texts.Settings);
                    foreach (string tab in new[] { Texts.Controls, Texts.Picture, Texts.Reading }) { yield return Tap(tab); yield return Page($"settings {tab} {on}"); }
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
            foreach (Graphic g in Object.FindObjectsByType<Graphic>(FindObjectsSortMode.None))
            {
                if (!g.isActiveAndEnabled) continue;
                if (g is TMP_Text text)
                {
                    if (string.IsNullOrEmpty(text.text)) continue;
                    text.ForceMeshUpdate();
                    if (text.textInfo.characterCount == 0) continue;
                    if (!Letters(text, out Bounds letters)) continue;
                    words.Add((text, OnScreen(text.rectTransform, letters)));
                    if (text.isTextTruncated && text.overflowMode != TextOverflowModes.Ellipsis) Wrong($"{name}: \"{text.text}\" is cut off");
                    if (text.overflowMode == TextOverflowModes.Ellipsis && text.isTextTruncated) Wrong($"{name}: \"{text.text}\" ends in dots");
                    continue;
                }
                if (!(g is Image image)) continue;
                Rect r = OnScreen(g.rectTransform);
                if (r.width > _screen.Width * 0.8f && r.height > _screen.Height * 0.8f) continue; // what darkens the picture
                bool plate = image.sprite == Look.Of(Shape.Panel) && g.color.a > 0.05f;
                if (!g.raycastTarget && !plate) continue;
                boxes.Add((g.rectTransform, r));
                if (g.raycastTarget && g.GetComponent<MonoBehaviour>() != null && (r.width < 47.5f * point || r.height < 47.5f * point)) Wrong($"{name}: {g.name} is only {r.width / point:0} x {r.height / point:0} points");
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

        /// <summary>
        /// Garbage and draw calls of whole frames, with the old interface, the new one and none. In the editor TextMesh Pro makes a string
        /// for its own window with every number, so there the numbers only count in a development build.
        /// </summary>
        private IEnumerator Cost()
        {
            _screens.run.Resume(_screens.run.jobs.All[4], true, 0.94f, 61f, 0);
            Stand(0f, 30f);
            yield return Drive(2f, 4f);
            var gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.5f));
            bool made = _screen.Pages != null;
            if (made) _screen.Pages.enabled = true; // in the game the pages are drawn in every frame
            yield return Measure("driving, new interface");
            float garbage = _garbage;
            gas.Up();
            Time.timeScale = 0f; // the same picture with and without
            yield return Measure("standing, new interface");
            _screens.Display.Open = false;
            yield return Measure("standing, no interface");
            _screens.Display.Open = true;
            Time.timeScale = 1f;
            for (int i = 0; i < 3; i++) yield return null; // drawn once, before a finger can find it
            yield return Tap("Pause");
            yield return Wait(0.4f);
            yield return Measure("pause");
            float still = _garbage;
            yield return Tap(Texts.Leave);
            yield return Wait(0.4f);
            yield return Measure("main menu");
            float menu = _garbage;
            yield return Tap(Texts.Continue);
            yield return Wait(1.2f);
            _screens.Display.Open = false;
            _screens.Top.Plate.root.gameObject.SetActive(false);
            yield return Measure("driving, all pages closed");
            _screens.Top.Plate.root.gameObject.SetActive(true);
            _screen.Leave();
            _screens.Close();
            yield return Measure("driving, old interface");
            // Neither of them, nor Unity's event system: what the game itself makes.
            var old = new MonoBehaviour[] { _screens.oldControls, _screens.map, _screens.setup, _screens.receipt };
            foreach (MonoBehaviour part in old) part.enabled = false;
            yield return Measure("driving, no interface of any kind");
            float none = _garbage;
            foreach (MonoBehaviour part in old) part.enabled = true;
            _screens.Open(false);
            yield return null;
            if (made) yield return Use(_width, _height, _edge);
#if UNITY_EDITOR
            Report("garbage of the pages, in the editor only to be told", true, $"KB a frame: driving {garbage:0.0}, pause {still:0.0}, menu {menu:0.0}, nothing {none:0.0}");
#else
            Report("the new interface adds no garbage while driving and in the menus", garbage <= none + 0.05f && still <= none + 0.05f && menu <= none + 0.05f, $"KB a frame: driving {garbage:0.00}, pause {still:0.00}, menu {menu:0.00}, without any interface {none:0.00}");
#endif
        }

        private float _garbage;

        private IEnumerator Measure(string what)
        {
            using var garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            using var passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            var bytes = new List<long>(600);
            double drawn = 0, batched = 0, set = 0;
            for (int i = 0; i < 8; i++) yield return null;
            float until = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < until && bytes.Count < 600)
            {
                yield return null;
                bytes.Add(garbage.LastValue);
                drawn += calls.LastValue;
                batched += batches.LastValue;
                set += passes.LastValue;
            }
            bytes.Sort();
            _garbage = bytes[bytes.Count / 2] / 1024f;
            Debug.Log($"DRIVECHECK cost {what}: {bytes.Count} frames, garbage KB a frame: median {_garbage:0.00}, mean {bytes.Average() / 1024.0:0.00}, worst {bytes[bytes.Count - 1] / 1024f:0.0} | draw calls {drawn / bytes.Count:0}, batches {batched / bytes.Count:0}, set pass {set / bytes.Count:0}");
        }
    }
}
#endif
