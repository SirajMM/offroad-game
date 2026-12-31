#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// The new interface: opens every page, presses its buttons with made-up fingers and looks whether what they say comes true. All on
    /// a saved game and on settings of its own. "interface-pages" is about map, jobs, routes, truck setup and receipt; "interface-look" only takes the pictures
    /// ("interface-look-pages" those of these pages alone); "interface-release" that no trial acts in a release; "interface-trials" what trials leave behind, hold and refuse; "interface-whole" is one delivery from the menu to the receipt; "interface-cost" measures on the real screen, for
    /// a development build.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private readonly DriveCheck _check;
        private readonly string _folder;
        private readonly MadeUpScreen _screen;
        private Screens _screens;
        private int _width = 2316, _height = 1080, _edge = 84;

        public InterfaceCheck(DriveCheck check, string folder)
        {
            _check = check;
            _folder = folder;
            _screen = new MadeUpScreen(folder);
        }

        public IEnumerator Run(string part)
        {
            Object.DontDestroyOnLoad(_check.gameObject);
            string saves = Path.Combine(_folder, "interface-saves");
            if (Directory.Exists(saves)) Directory.Delete(saves, true);
            Directory.CreateDirectory(saves);
            SavedProgress.Folder = saves;
            SavedProgress.OldKeys = "InterfaceTest.None.";
            SavedProgress.On = false; // until the page it is about: what runs now shall leave nothing there
            Options.Keys = "InterfaceTest.";
            Options.Forget();
            NewInterface.Use(true, false);
            NewInterface.OpensItself = true;
            if (part == "cost")
            {
                SavedProgress.On = true;
                yield return Load();
                yield return Tap(Texts.NewGame);
                yield return Cost();
            }
            else if (part == "pages") yield return NewPages();
            else if (part == "whole") yield return Whole();
            else if (part == "places") yield return PlacesOfButtons();
            else if (part == "slice") yield return Slice();
            else if (part == "today") yield return Today();
            else if (part == "moments") yield return Moments();
            else if (part == "slice-calm") yield return SliceCalm();
            else if (part == "calm") yield return CalmOne();
            else if (part == "logging") yield return Logging();
            else if (part == "settings") yield return SettingsWhole();
            else if (part == "release") yield return AsReleased();
            else if (part == "trials") yield return TrialsLeaveNothing();
            else if (part == "steer") yield return ThreeWaysToSteer();
            else if (part.StartsWith("view")) yield return MenuViews(part);
            else if (part == "big-map") yield return BigMap();
            else if (part == "big-map-garbage") yield return BigMapGarbage();
            else if (part == "driving")
            {
                yield return Load();
                yield return Use(_width, _height, _edge);
                yield return Tap(Texts.NewGame);
                yield return Switches();
                yield return Layout();
            }
            else if (part == "trailer") yield return WithTrailer();
            else if (part == "trailer-job") yield return TrailerJob();
            else if (part == "trailer-sign") yield return TrailerSigns();
            else if (part == "stuck-sign") yield return StuckSigns();
            else if (part == "garage") yield return WithGarage();
            else if (part == "look-pages") yield return PagePictures();
            else if (part != "look")
            {
                yield return Loading();
                yield return Menu();
                yield return Views();
                yield return Pausing();
                yield return Setting();
                yield return Fingers();
                yield return Switches();
                yield return Layout();
                yield return Cost();
                yield return StartingOver();
                yield return Switching();
                yield return SameDrive();
            }
            else
            {
                yield return Pictures();
                yield return PagePictures();
            }
            Options.Forget();
            Options.Keys = "Interface.";
            NewInterface.OpensItself = false;
            NewInterface.Use(false, false);
        }

        private T Find<T>() where T : Object => Object.FindFirstObjectByType<T>();

        /// <summary>Loads the scene and waits until the player could do something.</summary>
        private IEnumerator Load(Action<LoadingPage> meanwhile = null)
        {
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return Loaded(meanwhile);
        }

        private IEnumerator Loaded(Action<LoadingPage> meanwhile)
        {
            LoadingPage page;
            while ((page = Find<LoadingPage>()) != null)
            {
                meanwhile?.Invoke(page);
                yield return null;
            }
            _screens = Find<Screens>();
            for (int i = 0; i < 3; i++) yield return null;
        }

        private IEnumerator Use(int width, int height, int edge)
        {
            _screen.Use(_screens.Area, width, height, edge);
            for (int i = 0; i < 3; i++) yield return null;
        }

        /// <summary>The middle of something on the made-up screen, pixels.</summary>
        private Vector2 At(RectTransform piece, float x = 0.5f, float y = 0.5f)
        {
            Rect r = piece.rect;
            return RectTransformUtility.WorldToScreenPoint(_screen.Pages, piece.TransformPoint(new Vector3(Mathf.LerpUnclamped(r.xMin, r.xMax, x), Mathf.LerpUnclamped(r.yMin, r.yMax, y))));
        }

        // A page that fades away still has its buttons for some frames, but takes no finger: several pages have a "Back".
        private Press Button(string name) => Object.FindObjectsByType<Press>(FindObjectsSortMode.None).FirstOrDefault(p => p.name == name && !Fades(p));

        private static bool Fades(Press press)
        {
            var page = press.GetComponentInParent<CanvasGroup>();
            return page != null && !page.blocksRaycasts;
        }

        /// <summary>What a finger in the middle of this button meets first.</summary>
        private string Touched(Press press)
        {
            if (press == null) return "no button";
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            var events = UnityEngine.EventSystems.EventSystem.current;
            events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = At(press.Rect) }, hits);
            return hits.Count == 0 ? "nothing" : hits[0].gameObject.name;
        }

        private IEnumerator Tap(RectTransform piece)
        {
            Canvas.ForceUpdateCanvases();
            MadeUpFinger finger = new MadeUpFinger(0).Down(At(piece));
            yield return null;
            finger.Up();
            yield return null;
            yield return null;
        }

        /// <summary>A button of the page that is open, by its name.</summary>
        private IEnumerator Tap(string name)
        {
            Press press = Button(name);
            if (press == null) { _check.Report("there is a button " + name, false, ""); yield break; }
            if (_screens != null && _screens.Now == Shown.Settings) // a line or a group further down
                foreach (ScrollList list in new[] { _screens.SettingsPage.List, _screens.SettingsPage.Names }) if (press.transform.IsChildOf(list.View)) yield return Reach(list, press.Rect);
            yield return Tap(press.Rect);
        }

        private IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private IEnumerator Drive(float seconds, float speed = 1f)
        {
            float until = Time.time + seconds;
            while (Time.time < until && Time.timeScale > 0f) { Time.timeScale = speed; yield return null; }
            if (Time.timeScale > 0f) Time.timeScale = 1f; // else a page came and stopped it
        }
    }
}
#endif
