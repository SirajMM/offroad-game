#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>"interface-places": groups of buttons that are dragged elsewhere with made-up fingers, work there, are there after a restart, and never lie on each other whatever is stored.</summary>
    internal partial class InterfaceCheck
    {
        private static readonly string[] PlaceKeys = { "InterfaceTest.Places", "InterfaceTest.PlacesTablet" };

        private IEnumerator PlacesOfButtons()
        {
            foreach (string key in PlaceKeys) PlayerPrefs.DeleteKey(key);
            NumbersOfPlaces();
            yield return Load();
            yield return Use(_width, _height, _edge);
            yield return Tap(Texts.NewGame);
            Stand(0f, 55f);
            yield return Drive(1.5f, 4f);
            Report("places: the usual ones until somebody moves them", Display.Moves.All(m => m == Vector2.zero), "");
            Vector2 left = At(Controls.Steering.Left.Rect), drive = At(Controls.Drive.Area.Rect), pause = At(Button("Pause").Rect);

            yield return OpenPlaces();
            yield return Shot("places-1-open");
            float scale = _screens.Area.Scale;
            RectTransform steering = Handle(ButtonGroup.Steering), pedals = Handle(ButtonGroup.Pedals), winch = Handle(ButtonGroup.Winch);
            // The winch lies right above it: up there is no room before that is moved aside, and up, past the place of LOAD.
            yield return Drag(At(steering), At(steering) + new Vector2(0f, 24f) * scale);
            bool full = Display.Moves[0] == Vector2.zero;
            float aside = Display.Bounds((int)ButtonGroup.Winch).width + 16f;
            yield return Drag(At(winch), At(winch) + new Vector2(aside, 40f) * scale);
            yield return Drag(At(steering), At(steering) + new Vector2(0f, 24f) * scale);
            Vector2 moved = Display.Moves[0], beside = Display.Moves[(int)ButtonGroup.Winch];
            // On top of the other hand: red, and back again.
            var finger = new MadeUpFinger(0).Down(At(steering));
            yield return null;
            for (int i = 1; i <= 8; i++) { finger.Move(Vector2.Lerp(At(steering), At(pedals), i / 8f)); yield return null; }
            bool red = !Display.Free;
            yield return Shot("places-2-on-another");
            finger.Up();
            yield return null;
            bool back = Display.Moves[0] == moved && Display.Free;
            // Out of the page: the same.
            yield return Drag(At(pedals), At(pedals) + new Vector2(400f, -300f) * scale);
            Report("places: a group follows the finger, and goes back from another group and from outside the page", full && (moved - new Vector2(0f, -24f)).magnitude < 9f && (beside - new Vector2(aside, -40f)).magnitude < 9f && red && back && Display.Moves[1] == Vector2.zero, $"no room under the winch {full}, winch moved by {beside}, then moved by {moved}, on the pedals {(red ? "red" : "NOT red")}, then {Display.Moves[0]}, pedals {Display.Moves[1]}");
            yield return Shot("places-3-moved");
            yield return Tap(Texts.Done);
            Report("places: done leads back to the settings", _screens.Now == Shown.Settings && PlayerPrefs.HasKey(PlaceKeys[0]), $"{_screens.Now}, \"{PlayerPrefs.GetString(PlaceKeys[0])}\"");
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
            yield return Works("places: the buttons work where they are now", left, moved);
            yield return Shot("places-4-driving");

            yield return Load();
            yield return Use(_width, _height, _edge);
            yield return Tap(Button(Texts.Continue) != null ? Texts.Continue : Texts.NewGame);
            Stand(0f, 55f);
            yield return Drive(1.5f, 4f);
            yield return Works("places: after a restart too", left, moved);

            Options.Set(Option.LeftHanded, 1);
            yield return null;
            yield return null;
            Report("places: for the left hand it is the other way round", Mathf.Abs(Display.Moves[0].x + moved.x) < 0.5f && Display.Moves[0].y == moved.y && Display.Free, $"{Display.Moves[0]}");
            Options.Set(Option.LeftHanded, 0);

            // Dragged, but not kept.
            yield return OpenPlaces();
            yield return Drag(At(Handle(ButtonGroup.Steering)), At(Handle(ButtonGroup.Steering)) + new Vector2(0f, 40f) * scale);
            bool other = Display.Moves[0] != moved;
            _screens.gameObject.SendMessage("Back");
            yield return null;
            Report("places: the back key keeps nothing", other && _screens.Now == Shown.Settings && Display.Moves[0] == moved, $"{Display.Moves[0]}");
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);

            yield return PlacesInEveryShape();

            NewInterface.LikeRelease = true;
            Display.Arrange();
            Report("places: a release has the usual ones", Display.Moves.All(m => m == Vector2.zero), "");
            NewInterface.LikeRelease = false;
            yield return Tap("Pause");
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.Places + " " + Texts.PlacesChoices[0]);
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
            Report("places: the usual ones again, by one press", Display.Moves.All(m => m == Vector2.zero) && !PlayerPrefs.HasKey(PlaceKeys[0]) && (At(Controls.Steering.Left.Rect) - left).magnitude < 0.5f && (At(Controls.Drive.Area.Rect) - drive).magnitude < 0.5f && (At(Button("Pause").Rect) - pause).magnitude < 0.5f, "");
            foreach (string key in PlaceKeys) PlayerPrefs.DeleteKey(key);
        }

        private RectTransform Handle(ButtonGroup group) => (RectTransform)_screens.PlacesPage.Root.Find("Inside/Move " + group);

        private IEnumerator OpenPlaces()
        {
            yield return Tap("Pause");
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.Controls);
            yield return Tap(Texts.Places + " " + Texts.PlacesChoices[1]);
            yield return Wait(0.4f);
        }

        /// <summary>A thumb on the left button, a bit away from where it was: the wheels turn, and let go again.</summary>
        private IEnumerator Works(string what, Vector2 before, Vector2 moved)
        {
            Vector2 now = At(Controls.Steering.Left.Rect), wanted = before + new Vector2(moved.x, -moved.y) * _screens.Area.Scale;
            var finger = new MadeUpFinger(0).Down(now);
            yield return Drive(0.8f);
            float steer = _screens.truck.SteerInput;
            finger.Up();
            yield return Drive(0.8f);
            Report(what, (now - wanted).magnitude < 1.5f && steer < -0.5f && Mathf.Abs(_screens.truck.SteerInput) < 0.05f && _screens.Now == Shown.Driving, $"{(now - before).magnitude:0} pixels away, steers {steer:0.00}, then {_screens.truck.SteerInput:0.00}");
        }

        /// <summary>What was moved as far as it goes on one screen, on all the others and in every size: nothing may be hidden.</summary>
        private IEnumerator PlacesInEveryShape()
        {
            var random = new System.Random(3);
            int looked = 0, moved = 0;
            string wrong = "";
            foreach ((int w, int h, int edge) in Sizes)
            {
                yield return Use(w, h, edge);
                for (int i = 0; i < 24; i++)
                {
                    Options.Set(Option.TextSize, random.Next(3));
                    Options.Set(Option.ControlSize, random.Next(3));
                    Options.Set(Option.LeftHanded, random.Next(2));
                    Options.Set(Option.SteerBySlider, random.Next(3));
                    Options.Set(Option.GearsByHand, random.Next(2));
                    var shifts = new Vector2[MovedButtons.Groups];
                    for (int g = 0; g < shifts.Length; g++) if (random.Next(2) == 0) shifts[g] = new Vector2(random.Next(-40, 300), random.Next(-60, 200));
                    MovedButtons.Store(_screens.Area.IsTablet, shifts);
                    Display.Arrange();
                    looked++;
                    if (Display.Moves.Any(m => m != Vector2.zero)) moved++;
                    var page = new Rect(-0.5f, -0.5f, _screens.Area.Size.x + 1f, _screens.Area.Size.y + 1f);
                    for (int g = 0; g < MovedButtons.Groups; g++)
                    {
                        Rect at = Display.Bounds(g);
                        if (Display.Moves[g] != Vector2.zero && (at.xMin < page.xMin || at.yMin < page.yMin || at.xMax > page.xMax || at.yMax > page.yMax)) wrong += $"{(ButtonGroup)g} outside on {w}x{h}; ";
                    }
                    if (!Display.Free) wrong += $"hidden on {w}x{h}; ";
                }
                foreach (string key in PlaceKeys) PlayerPrefs.DeleteKey(key);
            }
            foreach (Option one in new[] { Option.TextSize, Option.ControlSize, Option.LeftHanded, Option.SteerBySlider, Option.GearsByHand }) Options.Set(one, one == Option.ControlSize ? 1 : 0);
            yield return Use(_width, _height, _edge);
            Display.Arrange();
            Report("places: on every screen, with every size and for both hands nothing is hidden", wrong == "" && moved > looked / 4, $"{looked} arrangements, {moved} of them moved; wrong: {wrong}");
        }

        private void NumbersOfPlaces()
        {
            var some = new[] { new Vector2(56f, 24f), Vector2.zero, new Vector2(-8f, 120f), new Vector2(0f, -16f) };
            bool same = MovedButtons.Read(MovedButtons.Write(some)).SequenceEqual(some);
            string[] bad = { "", "1", "2;1,1;1,1;1,1;1,1", "1;1,1;1,1;1,1", "1;1,1;1,1;1,1;1", "1;1,1;1,1;1,1;a,1", "1;1,1;1,1;1,1;99999,1", "1;1,1;1,1;1,1;1,-2147483648", "1;NaN,1;1,1;1,1;1,1", ";;;;", "1;1.5,1;1,1;1,1;1,1" };
            bool none = bad.All(b => MovedButtons.Read(b).All(v => v == Vector2.zero));

            // Made-up pages with made-up places that do not lie on each other.
            var random = new System.Random(11);
            int wrong = 0, whole = 0, tried = 4000;
            for (int i = 0; i < tried; i++)
            {
                var page = new Vector2(random.Next(500, 1200), random.Next(360, 800));
                var places = new List<Taken>();
                for (int k = 0; k < 40 && places.Count < 9; k++)
                {
                    var at = new Rect(random.Next(4, (int)page.x - 160), random.Next(4, (int)page.y - 110), random.Next(48, 150), random.Next(48, 100));
                    if (places.All(p => !p.Place.Overlaps(at))) places.Add(new Taken { Group = places.Count < 4 ? places.Count : places.Count == 4 ? 0 : Taken.Fixed, Place = at });
                }
                var moves = Enumerable.Range(0, 4).Select(_ => new Vector2(random.Next(-300, 300), random.Next(-200, 200))).ToArray();
                Vector2[] fit = MovedButtons.Fit(places, page, moves);
                if (fit.SequenceEqual(moves)) whole++;
                var now = places.Select(p => p.Group == Taken.Fixed ? p.Place : new Rect(p.Place.position + fit[p.Group], p.Place.size)).ToArray();
                for (int a = 0; a < now.Length; a++)
                {
                    if (now[a].xMin < 0f || now[a].yMin < 0f || now[a].xMax > page.x || now[a].yMax > page.y) wrong++;
                    for (int b = 0; b < a; b++) if (places[a].Group != places[b].Group && now[a].Overlaps(now[b])) wrong++;
                }
            }
            Report("places: what is stored comes back, what cannot be gives the usual ones, and nothing ever lies on another", same && none && wrong == 0, $"{tried} pages, {whole} as wished, {wrong} wrong");
        }
    }
}
#endif
