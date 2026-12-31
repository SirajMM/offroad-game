#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
    /// <summary>
    /// "interface-calm": the calm driving display, on trial. That it is off by default and leaves nothing behind; what goes on the way and comes back standing, in mud, in the cab, damaged; that nothing is
    /// said twice; that no finger finds less than with the display of today; every shape of the display; no garbage. docs/plans/driving-display.md.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private WhatMatters Calm => Display.Calm;
        private bool WaysOut => _screens.Display.Cable.Stowed.Press.isActiveAndEnabled && Button(Texts.Recover) != null;
        private bool Strip => Display.Dash.Plate.gameObject.activeInHierarchy;
        private bool WheelsShown => Display.Dash.WheelPlate.gameObject.activeInHierarchy;

        private IEnumerator CalmOne()
        {
            (bool tyres, bool ruts) = (TyreTrial.Wanted, RouteRuts.Wanted);
            TyreTrial.Wanted = RouteRuts.Wanted = true;
            PlayerPrefs.DeleteKey(TyreTrial.Starting);
            yield return Again(Texts.NewGame);
            Stand(0f, 150f); // firm, and far from everything
            yield return Drive(3f, 3f);
            Report("calm display: off until somebody chooses it", !WhatMatters.On, "");

            Time.timeScale = 0f; // no number changes meanwhile
            yield return Wait(0.5f);
            // The bars of engine and loads move only by a step one can see, and exactly to their place when the page is arranged. So it is arranged before both looks at it.
            Options.Set(Option.TextSize, 1);
            yield return null;
            Options.Set(Option.TextSize, 0);
            for (int i = 0; i < 3; i++) yield return null;
            List<string> before = Everything();
            Options.Set(Option.CalmDisplay, 1);
            yield return Wait(0.6f);
            List<string> calm = Everything();
            Options.Set(Option.CalmDisplay, 0);
            for (int i = 0; i < 3; i++) yield return null;
            List<string> after = Everything();
            Time.timeScale = 1f;
            string other = string.Join(" | ", before.Except(after).Concat(after.Except(before)).Take(4));
            Report("calm display: switched off again, today's is there as it was", other == "" && before.Count == after.Count && !before.SequenceEqual(calm), $"{before.Count} pieces, {before.Except(calm).Count()} others in the calm one; {other}");

            Work.Resume(All[4], true, 0.94f, 61f, 0);
            yield return Drive(0.5f);
            Report("calm display: today some things stand there twice", Twice(out string twice), twice);
            Options.Set(Option.CalmDisplay, 1);
            yield return Drive(1f);
            Report("calm display: nothing stands there twice", !Twice(out twice), twice);

            yield return OnTheWay();
            yield return AlwaysBack();
            yield return LitByTheTruck();
            yield return InMud();
            yield return AtTheDials();
            yield return Broken();
            NothingMade();
            yield return CalmInEveryShape();
            Options.Set(Option.CalmDisplay, 0);
            (TyreTrial.Wanted, RouteRuts.Wanted) = (tyres, ruts);
        }

        /// <summary>All that is drawn while driving: what, where, in which colour. Without the numbers that change by themselves.</summary>
        private List<string> Everything()
        {
            Canvas.ForceUpdateCanvases();
            return Object.FindObjectsByType<Graphic>(FindObjectsSortMode.InstanceID).Where(g => g.isActiveAndEnabled && g.GetComponentInParent<RectMask2D>() == null && !g.transform.IsChildOf(Display.Marks.Goal))
                .Select(g => $"{g.name} {(g is Image i && i.sprite != null ? i.sprite.rect.ToString() : "")} {OnScreen(g.rectTransform)} {g.enabled} {g.canvasRenderer.GetInheritedAlpha():0.00} {g.raycastTarget} {g.raycastPadding}").OrderBy(s => s).ToList();
        }

        /// <summary>A word or a distance that can be read in two places at the same time.</summary>
        private bool Twice(out string what)
        {
            var read = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t => t.isActiveAndEnabled && t.text.Length > 0 && t.canvasRenderer.GetInheritedAlpha() > 0.01f).Select(t => t.text)
                .Where(t => t == Texts.AllWheel || t == Texts.DiffLock || t == Texts.ParkBrake || t == Texts.Auto || t.EndsWith(" m")).GroupBy(t => t).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            what = string.Join(", ", read);
            return read.Count > 0;
        }

        private IEnumerator OnTheWay()
        {
            if (_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            if (!_screens.input.Switches.AllWheelDrive) _screens.input.SwitchAllWheel();
            bool standing = WaysOut && Reads(Texts.ParkBrake) && Reads(Texts.Drive);
            Vector2 winch = At(Display.Cable.Stowed.Press.Rect);
            bool mine = Controls.Owns(winch);
            var gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.8f));
            yield return Drive(6f);
            float speed = _screens.truck.Speed;
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            var events = UnityEngine.EventSystems.EventSystem.current;
            events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events) { position = winch }, hits);
            bool gone = !WaysOut && hits.Count == 0 && !Controls.Owns(winch), words = !Reads(Texts.ParkBrake) && !Reads(Texts.Drive) && Reads(Texts.AllWheel);
            bool switches = new[] { Texts.AllWheel, Texts.DiffLock, Texts.ParkBrake, Texts.Auto }.All(n => Button(n) != null);
            Report("calm display: on the way the ways out are gone and leave the camera their place, all switches stay", standing && mine && gone && switches && Strip && !WheelsShown, $"{speed * 3.6f:0} km/h, there while standing {standing}, gone {gone}, switches {switches}, wheels {WheelsShown}");
            Report("calm display: on the way only what is on has its word", words, "");
            Options.Set(Option.TextSize, 1);
            yield return Drive(0.6f);
            Report("calm display: with larger letters the words stay", Reads(Texts.ParkBrake) && Reads(Texts.Drive), $"{_screens.truck.Speed * 3.6f:0} km/h");
            Options.Set(Option.TextSize, 0);
            gas.Up();
            var brake = new MadeUpFinger(1).Down(At(Controls.Brake.Area.Rect, 0.5f, 0.8f));
            for (float t = 0f; t < 12f && _screens.truck.Speed > 0.3f; t += Time.deltaTime) yield return null;
            brake.Up();
            _screens.input.SwitchParkBrake();
            yield return Drive(1.5f);
            Report("calm display: once it stands they are back", WaysOut && Reads(Texts.ParkBrake), $"{_screens.truck.Speed:0.00} m/s");

            // Its places are chosen standing or not: there everything has to be seen.
            _screens.input.SwitchParkBrake();
            gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.8f));
            yield return Drive(6f);
            gas.Up();
            bool rolls = Calm.Rolling && !WaysOut;
            yield return OpenPlaces();
            Report("calm display: where the places of the buttons are chosen all of them are there", rolls && _screens.Now == Shown.Places && Display.Cable.Stowed.Press.isActiveAndEnabled && WheelsShown && Strip, $"rolled {rolls}, {_screens.Now}");
            _screens.gameObject.SendMessage("Back");
            yield return null;
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
        }

        /// <summary>
        /// The one thing this display must never do: leave a player without the winch and the way back onto the wheels who needs them. Each time they are gone first, because the truck rolls.
        /// </summary>
        private IEnumerator AlwaysBack()
        {
            TruckController truck = _screens.truck;
            string went = "";
            bool all = true;
            void Note(string when, bool gone, string more)
            {
                bool back = WaysOut && Button(Texts.UseWinch) != null && Touched(Button(Texts.UseWinch)) == Texts.UseWinch && Touched(Button(Texts.Recover)) == Texts.Recover;
                all &= gone && back;
                went += $"{when}: gone while it rolled {gone}, both there for a finger {back}, {more}; ";
            }

            // The game lets go of every finger when its window is left, as it should. Then this test would drive no more, so it says when that happened.
            int left = 0;
            void Focus(bool on) { if (!on) left++; }
            Application.focusChanged += Focus;
            string started = "";

            // After a stop.
            MadeUpFinger pedal = null;
            IEnumerator Roll(float z, float yaw)
            {
                truck.MoveTo(new Vector3(0f, _screens.run.land.Height(0f, z), z), yaw);
                _screens.run.Moved();
                if (_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
                if (_screens.input.Switches.AllWheelDrive) _screens.input.SwitchAllWheel();
                yield return Drive(2f);
                pedal = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.95f));
                string on = pedal.On == null ? "nothing" : pedal.On.name;
                for (float t = 0f; t < 15f && WaysOut; t += Time.deltaTime) yield return null;
                started += $"finger on {on}, pedal {Controls.Drive.Pressed:0.00}, {truck.Speed:0.0} m/s, upright {truck.transform.up.y:0.00}, brake {truck.Input.Handbrake}, {truck.State.EngineRpm:0} rpm, {_screens.Now}, window left {left} times; ";
            }
            yield return Roll(150f, 0f);
            bool rolled = !WaysOut;
            pedal.Up();
            pedal = new MadeUpFinger(1).Down(At(Controls.Brake.Area.Rect, 0.5f, 0.8f));
            for (float t = 0f; t < 15f && truck.Speed > 0.3f; t += Time.deltaTime) yield return null;
            pedal.Up();
            _screens.input.SwitchParkBrake();
            yield return Drive(1.5f);
            Note("after a stop", rolled, $"{truck.Speed:0.00} m/s");

            // On its side, and it still slides.
            yield return Roll(150f, 0f);
            rolled = !WaysOut;
            pedal.Up();
            Rigidbody body = truck.GetComponent<Rigidbody>();
            truck.transform.SetPositionAndRotation(truck.transform.position + Vector3.up * 1.2f, Quaternion.Euler(0f, 0f, 88f));
            body.position = truck.transform.position;
            body.rotation = truck.transform.rotation;
            body.linearVelocity = truck.transform.forward * 4f;
            yield return Drive(0.4f);
            Note("on its side", rolled, $"{truck.Speed:0.0} m/s, upright {truck.transform.up.y:0.00}");
            _screens.input.Recover();
            yield return Drive(3f);

            // Out of the drive into the deep mud, with the pedal down all the time. It begins at z 90; with a longer run the truck sometimes comes through, and through the next one as well.
            yield return Roll(102f, 180f);
            rolled = !WaysOut;
            for (float t = 0f, still = 0f; t < 90f && still < 2f; t += Time.deltaTime)
            {
                Time.timeScale = 2f;
                still = Mathf.Abs(truck.Speed) < 0.3f ? still + Time.deltaTime : 0f;
                yield return null;
            }
            Time.timeScale = 1f;
            yield return Drive(0.3f);
            float spins = Enumerable.Range(0, truck.WheelCount).Max(i => Mathf.Abs(truck.WheelState(i).SlipSpeed));
            float deep = Enumerable.Range(0, truck.WheelCount).Max(i => truck.WheelState(i).Sink);
            bool stuck = spins > 1f && Mathf.Abs(truck.Speed) < 0.5f && deep > WhatMatters.Deep;
            all &= stuck;
            Note("stuck with the pedal down", rolled, $"stuck {stuck}, {truck.Speed:0.00} m/s, a wheel spins with {spins:0.0} m/s");
            started += $"at the end pedal {Controls.Drive.Pressed:0.00}, asked for {truck.Input.Drive:0.00}, brake {truck.Input.Handbrake}, {truck.State.EngineRpm:0} rpm, gear {truck.State.GearLabel}, {deep * 100f:0} cm deep at z {truck.transform.position.z:0.0}, {_screens.Now}, cargo {Work.Delivery.Stage}, window left {left} times; ";
            pedal.Up();
            Report("calm display: whoever needs the winch or the way back onto the wheels has both, stuck with spinning wheels, on its side and after a stop", all, all ? went : went + "started: " + started);
            Application.focusChanged -= Focus;
        }

        private bool Lit(string name) { Press press = Button(name); return press != null && press.Lit; }

        /// <summary>The lamps of today's strip say what the truck has on. The calm display has none, so its buttons have to, whoever switched it on.</summary>
        private IEnumerator LitByTheTruck()
        {
            TruckController truck = _screens.truck;
            string[] names = { Texts.AllWheel, Texts.DiffLock, Texts.ParkBrake };
            if (_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            if (_screens.input.Switches.AllWheelDrive) _screens.input.SwitchAllWheel();
            bool off = !_screens.input.Switches.AllWheelDrive && !_screens.input.Switches.DiffLock && !_screens.input.Switches.Handbrake;
            string wrong = "", today = "", words = "";
            Stand(0f, 150f);
            yield return Drive(2f);
            // Past the switches, one after the other and all together.
            _screens.input.enabled = false;
            for (int by = 0; by < 8; by++)
            {
                truck.Input = new DriverInput { AllWheelDrive = (by & 1) != 0, DiffLock = (by & 2) != 0, Handbrake = (by & 4) != 0 };
                yield return Drive(0.2f);
                for (int i = 0; i < 3; i++) if (Lit(names[i]) != ((by & 1 << i) != 0)) wrong += $"{names[i]} at {by}; ";
                Options.Set(Option.CalmDisplay, 0);
                yield return Drive(0.1f);
                for (int i = 0; i < 3; i++) if (Lit(names[i])) today += $"{names[i]} at {by}; ";
                Options.Set(Option.CalmDisplay, 1);
                yield return Drive(0.1f);
            }
            // On the way what is on has its word, the brake not among it.
            truck.Input = new DriverInput { Drive = 0.8f, AllWheelDrive = true, DiffLock = true };
            yield return Drive(6f);
            bool rolled = Calm.Rolling && Reads(Texts.AllWheel) && Reads(Texts.DiffLock) && !Reads(Texts.ParkBrake);
            words = $"{truck.Speed * 3.6f:0} km/h, {Reads(Texts.AllWheel)} {Reads(Texts.DiffLock)} {Reads(Texts.ParkBrake)}";
            _screens.input.enabled = true;
            Report("calm display: what the truck has on is lit, also when it did not come from the switch", off && wrong == "" && rolled, $"switches off {off}; wrong: {wrong} on the way: {words}");
            Report("calm display: today's buttons still say only what is switched", today == "", today);

            // The winch holds the brake by itself, nobody touched PARK.
            Stand(0f, 57f);
            yield return Drive(2f);
            Winch winch = _screens.input.winch;
            winch.HookBest();
            yield return Drive(0.5f);
            bool hooked = winch.Hooked, before = Lit(Texts.ParkBrake);
            var pull = new MadeUpFinger(3).Down(At(Display.Cable.PullIn.Rect));
            float held = 0f, most = 0f, took = 0f;
            bool lit = true;
            for (; took < 150f && held < 0.5f; took += Time.deltaTime)
            {
                Time.timeScale = 3f;
                yield return null;
                held = truck.State.Handbrake && winch.Reel > 0f && !_screens.input.Switches.Handbrake ? held + Time.deltaTime : 0f;
                most = Mathf.Max(most, held);
                if (held > 0.2f) lit &= Lit(Texts.ParkBrake) && Reads(Texts.ParkBrake);
            }
            Time.timeScale = 1f;
            float length = winch.Length;
            pull.Up();
            yield return Drive(0.5f);
            bool after = Lit(Texts.ParkBrake);
            Report("calm display: PARK is lit while the winch pulls and holds the brake", hooked && !before && most >= 0.5f && lit && !after, $"hooked {hooked}, lit before {before}, the brake held for {most:0.0} s after {took:0} s at {length:0.0} m of cable, lit {lit}, afterwards {after}");
            winch.Unhook();
        }

        private IEnumerator InMud()
        {
            Stand(0f, 150f);
            yield return Drive(6f, 2f);
            bool firm = !WheelsShown;
            Stand(0f, 57f);
            var gas = new MadeUpFinger(1).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.9f));
            yield return Drive(6f, 3f);
            yield return Drive(0.5f);
            bool mud = WheelsShown, ways = WaysOut;
            float deep = Enumerable.Range(0, _screens.truck.WheelCount).Max(i => _screens.truck.WheelState(i).Sink);
            gas.Up();
            yield return Drive(6f);
            bool stays = WheelsShown;
            Stand(0f, 150f);
            yield return Drive(2f);
            bool still = WheelsShown;
            yield return Drive(4f);
            Report("calm display: the wheels are shown while they sink, a while longer, and not on firm ground", firm && mud && stays && still && !WheelsShown, $"firm {firm}, {deep * 100f:0} cm deep {mud}, standing there {stays}, 2 s after {still}, 6 s after {WheelsShown}");
            Report("calm display: stuck, the ways out are there, though the wheels spin", ways, "");
        }

        private IEnumerator AtTheDials()
        {
            Options.Set(Option.NewTruck, 1);
            yield return Drive(0.5f);
            bool outside = Strip;
            Options.Set(Option.View, (int)View.Cab);
            yield return Drive(1.5f);
            bool cab = SitsInCab && !Strip && Calm.Dials;
            Options.Set(Option.Miles, 1);
            yield return Drive(0.5f);
            bool miles = Strip;
            Options.Set(Option.Miles, 0);
            Options.Set(Option.TextSize, 1);
            yield return Drive(0.5f);
            bool letters = Strip;
            Options.Set(Option.TextSize, 0);
            yield return Drive(0.5f);
            bool again = !Strip;
            Options.Set(Option.View, 0);
            yield return Drive(0.5f);
            Report("calm display: in the cab the dials are enough, unless they cannot be read", outside && cab && miles && letters && again && Strip, $"outside {outside}, cab without the strip {cab}, with it in miles {miles}, with larger letters {letters}, outside again {Strip}");
            Options.Set(Option.NewTruck, 0);
        }

        private IEnumerator Broken()
        {
            Options.Set(Option.Damage, 1);
            yield return Drive(0.5f);
            TruckController truck = _screens.truck;
            string sign = "34 %";
            float narrow = Display.Dash.Plate.rect.width;
            bool Told() => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.isActiveAndEnabled && t.text == sign);
            bool whole = !Told();
            Vector2 steering = At(Controls.Steering.Left.Rect);
            TruckHarm harm = truck.Damage.Harm;
            harm.Engine = 0.34f;
            truck.Damage.Harm = harm;
            yield return Drive(0.5f);
            bool told = Told() && Display.Dash.Plate.rect.width > narrow, still = At(Controls.Steering.Left.Rect) == steering;
            truck.Damage.Repair();
            yield return Drive(0.5f);
            Report("calm display: what is broken is told as long as it is", whole && told && still && !Told() && Display.Dash.Plate.rect.width == narrow, $"nothing broken {whole}, told {told}, steering stays {still}, after the repair told {Told()}");
            Options.Set(Option.Damage, 0);
            yield return Drive(0.5f);
        }

        private void NothingMade()
        {
            object kept = null;
            Display.Show(0f);
            int made = BorderCheck.Count(() => { for (int i = 0; i < 400; i++) { Calm.See(0.01f, null); Display.Show(0f); } });
            var soft = new Fader(Ui.Child("Test", Display.Dash.Plate.parent));
            int faded = BorderCheck.Count(() => { for (int i = 0; i < 400; i++) soft.Show(i / 40 % 2 == 0, 0.01f); });
            int counted = BorderCheck.Count(() => { for (int i = 0; i < 400; i++) kept = new object(); });
            Report("calm display: no garbage", made == 0 && faded == 0 && counted >= 400 && kept != null, $"{made} objects in 400 pictures, {faded} by coming and going, the counter sees {counted} of 400 made on purpose");
        }

        /// <summary>What lies under a plate of the dash, though it stands on it: drawn before it, on the same canvas.</summary>
        private string Covered(string when)
        {
            string under = "";
            foreach (RectTransform plate in new[] { Display.Dash.Plate, Display.Dash.WheelPlate })
            {
                Graphic drawn = plate.GetComponent<Graphic>();
                if (!drawn.isActiveAndEnabled) continue;
                foreach (Graphic g in drawn.canvas.GetComponentsInChildren<Graphic>()) // in the order in which they are drawn
                {
                    if (g == drawn) break;
                    if (g.canvas == drawn.canvas && g.enabled && OnScreen(plate).Contains(OnScreen(g.rectTransform).center)) under += $"{when}: {g.name} under {plate.name}; ";
                }
            }
            return under;
        }

        /// <summary>Every shape there is, with everything on the screen at once; and next to today's nothing that takes a finger may be smaller.</summary>
        private IEnumerator CalmInEveryShape()
        {
            _wrong.Clear();
            _looked = 0;
            int compared = 0;
            string smaller = "", covered = "";
            Work.Resume(All[4], true, 0.94f, 61f, 0);
            Stand(0f, 55f);
            yield return Drive(3f, 4f);
            Report("calm display: the shapes are looked at with all of it there", WheelsShown && Strip && WaysOut, "");
            foreach (int by in new[] { 0, 2 })
            {
                Options.Set(Option.SteerBySlider, by);
                foreach ((int w, int h, int edge) in Sizes)
                {
                    yield return Use(w, h, edge);
                    yield return DrivingShapes($"{(SteerBy)by} {w}x{h}");
                    _screens.input.winch.Unhook();
                    foreach (int gears in new[] { 0, 1 })
                    for (int text = 0; text < 3; text++)
                    for (int size = 0; size < 3; size++)
                    {
                        Options.Set(Option.GearsByHand, gears);
                        Options.Set(Option.TextSize, text);
                        Options.Set(Option.ControlSize, size);
                        Options.Set(Option.LeftHanded, (text + size) % 2);
                        Options.Set(Option.CalmDisplay, 0);
                        yield return null;
                        Dictionary<string, Vector2> today = Touches();
                        covered += Covered($"today {w}x{h}, text {text}");
                        Options.Set(Option.CalmDisplay, 1);
                        yield return null;
                        Dictionary<string, Vector2> now = Touches();
                        covered += Covered($"calm {w}x{h}, text {text}");
                        compared += today.Count;
                        foreach (var one in today)
                            if (!now.TryGetValue(one.Key, out Vector2 its) || its.x < one.Value.x - 0.6f || its.y < one.Value.y - 0.6f) smaller += $"{w}x{h}, text {text}, controls {size}: {one.Key} {one.Value} was, {(now.ContainsKey(one.Key) ? now[one.Key].ToString() : "nothing")} is; ";
                    }
                    Options.Set(Option.ControlSize, 1);
                    Options.Set(Option.LeftHanded, 0);
                    Options.Set(Option.FrameRate, 0);
                    Options.Set(Option.GearsByHand, 0);
                    Options.Set(Option.TextSize, 0);
                }
            }
            Options.Set(Option.SteerBySlider, 0);
            Report("calm display: nothing overlaps, is cut off or lies outside the safe area", _wrong.Count == 0, $"{_looked} pages on {Sizes.Length} screens, {_wrong.Count} wrong: {string.Join("; ", _wrong.Take(12))}");
            Report("calm display: with either display nothing of the dash lies under its plates", covered == "", covered.Substring(0, Mathf.Min(600, covered.Length)));
            Report("calm display: nothing that takes a finger is smaller than today", smaller == "" && compared > 500, $"{compared} compared; {smaller.Substring(0, Mathf.Min(600, smaller.Length))}");
            yield return Use(_width, _height, _edge);
        }

        /// <summary>How large everything is that takes a finger, points.</summary>
        private Dictionary<string, Vector2> Touches()
        {
            var all = new Dictionary<string, Vector2>();
            foreach (Image g in _screens.Display.Dash.Plate.root.GetComponentsInChildren<Image>())
            {
                if (!g.isActiveAndEnabled || !g.raycastTarget || g.canvas == null) continue;
                Vector4 more = g.raycastPadding;
                Vector2 size = g.rectTransform.rect.size - new Vector2(more.x + more.z, more.y + more.w);
                if (size.x > 600f) continue; // what covers the page
                all[g.transform.parent.name + "/" + g.name] = size;
            }
            return all;
        }
    }
}
#endif
