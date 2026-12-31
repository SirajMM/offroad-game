#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    // The garage on trial: what it shows, fitting with everything else safe, the next start, and driving with it. The part "garage".
    internal partial class InterfaceCheck
    {
        private const string Tyres = "tyres-395-85-r20", ShortAxles = "axles-7-49", StrongWinch = "winch-133";

        private string _drove = ""; // how the short drives went
        private Garage Workplace => _screens.garage;
        private TruckController Driven => _screens.truck;

        /// <summary>The parts in the newest save. Looks only.</summary>
        private string PartsOnDisk()
        {
            string text = new Saving.SaveFile(Saves, "progress").Newest(_ => Saving.SaveState.Good);
            return string.Join(" ", JsonUtility.FromJson<Saving.SaveData>(text).Vehicles[0].Parts);
        }

        private string FittedNow() => string.Join(" ", Workplace.Try().Fitted);
        private string PartName(string id) => Workplace.Parts.Find(id).Name;

        /// <summary>Every value but the tyre pressure: that is the player's setup, which the game writes into the truck's own tyre.</summary>
        private static string AsText(VehicleSpec spec)
        {
            VehicleSpec copy = spec.Copy();
            copy.Tyre.Pressure = 0f;
            return JsonUtility.ToJson(copy);
        }

        /// <summary>The first place where two descriptions differ, or nothing.</summary>
        private static string Differ(string a, string b)
        {
            if (a == b) return "";
            int at = 0;
            while (at < a.Length && at < b.Length && a[at] == b[at]) at++;
            int from = Mathf.Max(0, at - 30);
            return $"{a.Substring(from, Mathf.Min(60, a.Length - from))} and {b.Substring(from, Mathf.Min(60, b.Length - from))}";
        }

        /// <summary>Across the tyre as it is drawn, m.</summary>
        private float TyreSeen() => Driven.axles[0].leftVisual.GetComponentsInChildren<MeshFilter>().First(m => m.name == "Tyre").sharedMesh.bounds.size.y;

        /// <summary>From driving to the garage, as a player goes there.</summary>
        private IEnumerator ToGarage()
        {
            if (_screens.Now == Shown.Driving) yield return Tap("Pause");
            if (_screens.Now == Shown.Pause) yield return Tap(Texts.Leave);
            yield return Tap(Texts.GarageTitle);
            if (Find<LoadingPage>() != null) yield return Rebuilt();
        }

        private IEnumerator Rebuilt()
        {
            yield return Loaded(null);
            yield return Use(_width, _height, _edge);
            _use = Find<TrailerUse>();
        }

        private IEnumerator Out()
        {
            yield return Tap("Back");
            yield return Tap(Texts.Continue);
        }

        private IEnumerator Switch(int on)
        {
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialTruck);
            yield return Tap(Texts.FitParts + " " + Texts.OffOn[on]);
            yield return Tap("Back");
            for (int i = 0; i < 3; i++) yield return null;
            if (Find<LoadingPage>() != null) yield return Rebuilt();
        }

        /// <summary>Chooses these, one place after the other, and presses the button.</summary>
        private IEnumerator FitOnTruck(params (PartSlot Slot, string Id)[] parts)
        {
            foreach ((PartSlot slot, string id) in parts)
            {
                yield return Tap(Texts.GaragePlaces[(int)slot]);
                yield return Tap(id == null ? Texts.FactoryParts[(int)slot] : PartName(id));
            }
            Screens before = _screens;
            yield return Tap(_screens.GaragePage.FitButton.Rect);
            for (int i = 0; i < 5 && before != null; i++) yield return null;
            if (before == null) yield return Rebuilt();
        }

        private IEnumerator WithGarage()
        {
            SavedProgress.On = true;
            yield return Again(Texts.NewGame);
            Options.Set(Option.LessMovement, 1);
            yield return Drive(3f, 2f);
            string factory = AsText(Workplace.Factory);
            Report("with the trial off the truck is the factory's, and nothing of it is saved", AsText(Workplace.Truck) == factory && Driven.tyre.Radius == Workplace.Factory.Tyre.Radius && PartsOnDisk() == "", $"{Differ(AsText(Workplace.Truck), factory)}, on disk '{PartsOnDisk()}'");
            float small = TyreSeen(), low = 0f, ratio = 0f, high = 0f, shorter = 0f;
            yield return Measure((h, r) => (low, ratio) = (h, r));
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            bool none = Button(Texts.GarageTitle) == null;
            yield return Switch(1);
            Report("the menu has a garage only with the trial on", none && _screens.Now == Shown.Menu && Button(Texts.GarageTitle) != null, $"{_screens.Now}");
            yield return Snap("30-garage-menu", true);

            yield return Looking();
            yield return Choosing();

            // A job half way, set up by the player, on the road. All of it has to be there with the other parts.
            yield return Tap("Back");
            yield return Tap(Texts.Continue);
            Work.SetProgress(1240, 5, id => 0);
            Work.Take(All[4]);
            Work.Resume(All[4], true, 0.94f, 61f, 1);
            _screens.setup.Use(3, new SuspensionConfig { Travel = 0.41f, Frequency = 1.71f, BumpDamping = 0.33f, ReboundDamping = 0.51f, AntiRoll = 0.44f }, 1.9f);
            Stand(0f, 55f);
            if (!_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            yield return Drive(4f, 2f);
            Vector3 stood = Driven.transform.position;
            yield return ToGarage();
            float clock = Work.Delivery.Clock, whole = Work.Delivery.State.Condition; // time stands now
            yield return FitOnTruck((PartSlot.Tyres, Tyres), (PartSlot.Gears, ShortAxles), (PartSlot.Winch, StrongWinch));
            VehicleSpec with = Workplace.Truck;
            Report("fitted, the player is in the garage again and the truck has the parts", _screens.Now == Shown.Workshop && FittedNow() == $"{ShortAxles} {Tyres} {StrongWinch}" && PartsOnDisk() == FittedNow()
                && Mathf.Abs(Driven.tyre.Radius - 0.588f) < 0.001f && Mathf.Abs(Driven.powertrain.FinalDrive - 7.49f) < 0.001f && Driven.GetComponent<Winch>().config.MaxPull == with.Winch.Motor.MaxPull
                && Mathf.Abs(Driven.GetComponent<Rigidbody>().mass - with.KerbMass - All[4].Cargo.Mass) < 1f, $"{_screens.Now}, {FittedNow()}, {Driven.GetComponent<Rigidbody>().mass:0} kg");
            Report("larger tyres are drawn larger", Mathf.Abs(TyreSeen() - small - 2f * (with.Tyre.Radius - Workplace.Factory.Tyre.Radius)) < 0.01f, $"{small:0.000} and {TyreSeen():0.000} m across");
            Vector3 now = Driven.transform.position;
            SuspensionConfig s = Driven.suspension;
            Report("job, cargo, money and setup are as they were", Work.Delivery.Job == All[4] && Work.Delivery.Clock == clock && Work.Delivery.State.Condition == whole && Work.Delivery.Tows == 1 && Work.Delivery.Money == 1240
                && s.Travel == 0.41f && s.Frequency == 1.71f && Driven.tyre.Pressure == 1.9f && _screens.input.Switches.Handbrake, $"{Work.Delivery.Job?.Name}, {Work.Delivery.State.Condition:0.0000} whole, {whole:0.0000} before, {Work.Delivery.Clock:0.000} s, {clock:0.000} before, {Work.Delivery.Tows} tows, ${Work.Delivery.Money}, travel {s.Travel}, {s.Frequency} Hz, {Driven.tyre.Pressure} bar");
            Report("it stands where it stood, higher by what the tyres are larger", new Vector2(now.x - stood.x, now.z - stood.z).magnitude < 0.05f && Mathf.Abs(now.y - stood.y - 0.038f) < 0.03f, $"{(now.y - stood.y) * 100f:0.0} cm higher");
            yield return Snap("33-garage-fitted", true);
            yield return Out();
            yield return Quiet("back on the road");

            yield return Restarted();
            Report("after a restart the parts are there again", FittedNow() == $"{ShortAxles} {Tyres} {StrongWinch}" && Mathf.Abs(Driven.tyre.Radius - 0.588f) < 0.001f && Work.Delivery.Job == All[4], FittedNow());
            Work.GiveUp();
            _screens.setup.Use(SuspensionPreset.All[0]);
            yield return Measure((h, r) => (high, shorter) = (h, r));
            float expected = 7.49f / 6.5f * 0.55f / 0.588f;
            Report("the simulation drives with them: more turns of the engine for the same way", ratio > 0f && Mathf.Abs(shorter / ratio / expected - 1f) < 0.02f, $"{ratio:0.0} and {shorter:0.0} rad/m, {shorter / ratio:0.000} times, by the descriptions {expected:0.000}; {_drove}");
            Report("and it stands higher", high - low > 0.028f && high - low < 0.048f, $"{(high - low) * 100f:0.0} cm");
            yield return Snap("34-driving-with-parts", false);

            yield return Refusing();
            yield return Towing();
            yield return SwitchedOff(factory);
            yield return OnNewTruck();
            yield return GarageLayout();
            yield return StartedAnew(factory);
        }

        /// <summary>A new game begins with the factory's truck, also with the trial on.</summary>
        private IEnumerator StartedAnew(string factory)
        {
            string before = PartsOnDisk();
            yield return Tap("Back");
            yield return Tap(Texts.NewGame);
            Screens old = _screens;
            var finger = new MadeUpFinger(1).Down(At(_screens.NewGame.Hold.Area.Rect));
            for (float until = Time.realtimeSinceStartup + 6f; old != null && Time.realtimeSinceStartup < until;) yield return null;
            finger.Up();
            if (old == null) yield return Rebuilt();
            Report("a new game begins with the factory's truck", old == null && before == Tyres && Options.Is(Option.FitParts) && AsText(Workplace.Truck) == factory && PartsOnDisk() == "", $"before '{before}', then '{PartsOnDisk()}'; {Differ(AsText(Workplace.Truck), factory)}");
        }

        /// <summary>Height at rest, and turns of the engine for a metre of way in first gear, from a short drive on firm, flat ground with nothing on the bed.</summary>
        private IEnumerator Measure(Action<float, float> tell)
        {
            _screens.setup.SetLogs(0);
            Stand(-45f, -20f);
            if (!_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            yield return Drive(4f, 2f);
            float height = Driven.transform.position.y - _screens.run.land.Height(Driven.transform.position.x, Driven.transform.position.z);
            _screens.input.SwitchParkBrake();
            var gas = new MadeUpFinger(1).Down(At(_screens.Display.Controls.Drive.Area.Rect, 0.5f, 0.5f));
            var seen = new List<float>();
            var step = new WaitForFixedUpdate();
            float fastest = 0f;
            var slips = new List<float>();
            for (float until = Time.time + 9f; Time.time < until;)
            {
                yield return step;
                Powertrain p = Driven.Powertrain;
                float speed = Driven.Speed;
                fastest = Mathf.Max(fastest, speed);
                // The clutch swings a little around the speed of the wheels; it is closed when that is small. Half of the steps lie on either side.
                if (speed < 2f || p.Shifting || Mathf.Abs(p.ClutchSlip) > 0.08f * p.Rpm) continue;
                seen.Add(p.Rpm * Mathx.RpmToRadPerSec / speed / Driven.powertrain.Gears[p.Gear]);
                slips.Add(p.ClutchSlip / p.Rpm);
            }
            gas.Up();
            yield return null;
            _screens.input.SwitchParkBrake();
            yield return Drive(5f, 2f);
            seen.Sort();
            slips.Sort();
            _drove += $"{seen.Count} steps, up to {fastest:0.0} m/s, clutch {(slips.Count > 0 ? slips[slips.Count / 2] * 100f : 0f):0.0} % ahead; ";
            tell(height, seen.Count > 20 ? seen[seen.Count / 2] : 0f);
        }

        /// <summary>Nothing jumps, rolls or tips in the first seconds.</summary>
        private IEnumerator Quiet(string when)
        {
            var body = Driven.GetComponent<Rigidbody>();
            Vector3 at = body.position;
            float fastest = 0f;
            for (float until = Time.time + 3f; Time.time < until;)
            {
                fastest = Mathf.Max(fastest, body.linearVelocity.magnitude);
                yield return null;
            }
            Report(when + " it neither jumps nor rolls", fastest < 0.1f && Vector3.Distance(at, body.position) < 0.05f, $"up to {fastest:0.000} m/s, {Vector3.Distance(at, body.position) * 100f:0.0} cm");
        }

        private IEnumerator Looking()
        {
            yield return Tap(Texts.GarageTitle);
            Report("the garage opens over the menu, time stands", _screens.Now == Shown.Workshop && _screens.GaragePage.Open && Time.timeScale == 0f, $"{_screens.Now}");
            Transform eye = Camera.main.transform;
            Vector3 truck = Driven.transform.position;
            float Round() => Mathf.Atan2(eye.position.x - truck.x, eye.position.z - truck.z) * Mathf.Rad2Deg;
            float nearest = 99f, asideMost = 0f, before = Round(), turned = 0f;
            for (int i = 0; i < 8; i++)
            {
                float was = Round();
                Vector2 middle = new Vector2(_screens.GaragePage.Middle * _width, _height * 0.6f), way = new Vector2(_width * 0.055f, 0f);
                yield return Drag(middle - way, middle + way);
                yield return null;
                turned += Mathf.Abs(Mathf.DeltaAngle(was, Round()));
                nearest = Mathf.Min(nearest, Vector3.Distance(eye.position, truck));
                Vector3 at = Camera.main.WorldToViewportPoint(truck + Vector3.up * 0.55f);
                asideMost = Mathf.Max(asideMost, at.z > 0f ? Mathf.Abs(at.x - _screens.GaragePage.Middle) : 9f);
            }
            Report("a finger turns the truck round, and it stays between the lists", turned > 150f && nearest > 4.5f && asideMost < 0.03f, $"{turned:0} degrees, at least {nearest:0.0} m away, up to {asideMost * 100f:0.0} % of the width aside");
            yield return Tap("Back");
            yield return Tap(Texts.GarageTitle);
            Rect seen = Truck();
            float left = seen.xMin / _screen.Width, right = seen.xMax / _screen.Width, half = _screens.GaragePage.Share * 0.5f, centre = _screens.GaragePage.Middle;
            Report("the whole truck is seen between the lists", left > centre - half - 0.03f && right < centre + half + 0.03f, $"from {left:0.00} to {right:0.00}, free from {centre - half:0.00} to {centre + half:0.00}");
        }

        private bool Has(string text) => Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.isActiveAndEnabled && t.text.Contains(text));

        private IEnumerator Choosing()
        {
            GaragePage page = _screens.GaragePage;
            string all = "", money = "";
            for (int i = 0; i < Texts.GaragePlaces.Length; i++)
            {
                yield return Tap(Texts.GaragePlaces[i]);
                foreach (TruckFigure f in TruckFigures.Of((PartSlot)i))
                    if (!Has(Texts.FigureNames[(int)f]) || !Has(Say.Figure(f, TruckFigures.Get(Workplace.Factory, f)))) all += f + " ";
                if (Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.isActiveAndEnabled && t.transform.IsChildOf(page.Root) && t.text.Contains("$"))) money += Texts.GaragePlaces[i] + " ";
            }
            Report("each place says what the truck has there, and nothing has a price", all == "" && money == "" && page.FitButton.Shut, $"missing: {all}, money: {money}");

            yield return Tap(Texts.GaragePlaces[(int)PartSlot.Tyres]);
            yield return Tap(PartName(Tyres));
            VehicleSpec with = page.Wish.Build();
            Report("choosing shows the difference and leaves the truck alone", Has(Say.Figure(TruckFigure.TyreDiameter, 1.1f)) && Has(Say.Figure(TruckFigure.TyreDiameter, with.Tyre.Radius * 2f)) && Has(Say.Figure(TruckFigure.Weight, with.KerbMass))
                && !page.FitButton.Shut && Driven.tyre.Radius == Workplace.Factory.Tyre.Radius && PartsOnDisk() == "", page.Note);
            Report("a part with judged values is marked as a trial part", Has(Texts.TrialPart) && page.Note.Contains("judgement") && page.Note.Contains("inertia") && page.Note.Contains("weight"), page.Note);
            yield return Snap("31-garage-tyres", true);
            yield return Tap(Texts.GaragePlaces[(int)PartSlot.Gears]);
            yield return Tap(PartName(ShortAxles));
            Report("one that was read from a page is not", !Has(Texts.TrialPart) && Has(Texts.SourcedPart) && !page.Note.Contains("judgement"), page.Note);
            yield return Tap(Texts.GaragePlaces[(int)PartSlot.Winch]);
            yield return Tap(PartName(StrongWinch));
            yield return Snap("32-garage-winch", true);
            yield return Tap("Back");
            yield return Tap(Texts.GarageTitle);
            Report("left without fitting, nothing is chosen any more", !_screens.GaragePage.Wish.Fitted.Any() && _screens.GaragePage.FitButton.Shut && FittedNow() == "", "");
        }

        /// <summary>Where it cannot be done, the page says why, and asking the garage itself changes nothing either.</summary>
        private IEnumerator Refusing()
        {
            IEnumerator Refused(string what, string why)
            {
                yield return ToGarage();
                string before = PartsOnDisk();
                yield return Tap(Texts.GaragePlaces[(int)PartSlot.Winch]);
                yield return Tap(Texts.FactoryParts[(int)PartSlot.Winch]);
                string said = _screens.GaragePage.Note, asked = Workplace.Fit(_screens.GaragePage.Wish);
                Report($"{what}: not now, and why", said == why && asked == why && _screens.GaragePage.FitButton.Shut && PartsOnDisk() == before && before.Contains(StrongWinch), said);
                yield return Out();
            }

            Stand(0f, 55f);
            yield return Drive(3f, 2f);
            _screens.input.winch.HookBest();
            yield return Drive(1f);
            bool hooked = _screens.input.winch.Hooked;
            yield return Refused("with the winch hooked", Texts.GarageHooked);
            Report("the winch is still hooked after that", hooked && _screens.input.winch.Hooked, "");
            _screens.input.winch.Unhook();

            Stand(0f, -20f);
            if (_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            var gas = new MadeUpFinger(1).Down(At(_screens.Display.Controls.Drive.Area.Rect, 0.5f, 0.85f));
            yield return Drive(4f);
            yield return Tap("Pause");
            gas.Up();
            yield return Refused("while it rolls", Texts.GarageMoving);
            _screens.input.SwitchParkBrake();
            yield return Drive(4f, 2f);

            var body = Driven.GetComponent<Rigidbody>();
            body.position = Driven.transform.position = new Vector3(-30f, 1.8f, 100f);
            body.rotation = Driven.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            yield return Drive(5f, 2f);
            yield return Refused("on its side", Texts.GarageLies);
            _screens.input.Recover();
            yield return Drive(4f, 2f);
        }

        /// <summary>With a trailer on the hook: it stays on, and keeps the tyres it had.</summary>
        private IEnumerator Towing()
        {
            Options.Set(Option.Trailer, 1);
            Stand(0f, 55f);
            if (!_screens.input.Switches.Handbrake) _screens.input.SwitchParkBrake();
            yield return Drive(3f, 2f);
            _use.Trailer.StandBehind(Driven, TrailerBuilder.Hitch, 0.05f);
            yield return Drive(3f, 2f);
            _use.Press();
            yield return Drive(5f, 2f);
            bool before = _use.Trailer.Locked;
            float own = _use.Trailer.spec.Tyre.Radius;
            Vector3 place = _use.Trailer.transform.position;
            yield return ToGarage();
            yield return FitOnTruck((PartSlot.Tyres, null));
            Report("a trailer on the hook stays there while the truck gets other tyres", before && _use.Trailer != null && _use.Trailer.Locked && Vector3.Distance(place, _use.Trailer.transform.position) < 0.1f && FittedNow() == $"{ShortAxles} {StrongWinch}",
                $"{before}, then {_use.Trailer != null && _use.Trailer.Locked}, {(_use.Trailer != null ? Vector3.Distance(place, _use.Trailer.transform.position) * 100f : -1f):0.0} cm, {FittedNow()}");
            Report("the trailer has its own tyres, whatever is on the truck", own == Workplace.Factory.Tyre.Radius && _use.Trailer.spec.Tyre.Radius == own, $"{own:0.000} m");
            yield return Out();
            yield return Quiet("with the trailer");
            Report("and it is still on the hook", _use.Trailer.Locked, $"{_use.Away * 1000f:0} mm apart");
            _use.Press();
            Options.Set(Option.Trailer, 0);
            yield return Drive(1f);
        }

        /// <summary>The garage is switched on or off while the disk takes nothing: the place must not be built anew from the save before.</summary>
        private IEnumerator NotSaved(int on)
        {
            int before = Options.Get(Option.FitParts), money = Work.Delivery.Money + 70;
            string file = Path.Combine(Saves, "progress.save"), saved = File.ReadAllText(file), blocked = file + ".new";
            Work.SetProgress(money, 5, id => 0);
            Directory.CreateDirectory(blocked); // where the file should go: the disk refuses like one that is full
            Screens same = _screens;
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.TrialTruck);
            yield return Tap(Texts.FitParts + " " + Texts.OffOn[on]);
            yield return Tap("Back");
            for (int i = 0; i < 3; i++) yield return null;
            string told = same != null ? Shows(_screens.Top.Plate) : "", inside = "";
            bool stays = same != null && _screens.Now == Shown.Menu;
            if (stays && on == 1)
            {
                yield return Tap(Texts.GarageTitle);
                for (int i = 0; i < 3; i++) yield return null;
                stays = same != null && _screens.Now == Shown.Workshop;
                if (stays) { inside = _screens.GaragePage.Note; yield return Tap("Back"); }
            }
            Directory.Delete(blocked);
            if (same == null) yield return Rebuilt();
            Report($"garage switched {Texts.OffOn[on]} with a full disk: nothing is built anew, nothing lost, and the player is told", stays && told == Texts.GarageStays && (on == 0 || inside == Texts.GarageStays) && Work.Delivery.Money == money && File.ReadAllText(file) == saved,
                $"{(same == null ? "built anew" : _screens.Now.ToString())}, ${Work.Delivery.Money} of ${money}, told: {told}; in the garage: {inside}");
            Options.Set(Option.FitParts, before);
        }

        private IEnumerator SwitchedOff(string factory)
        {
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            string kept = PartsOnDisk();
            yield return NotSaved(0);
            yield return Switch(0);
            bool off = AsText(Workplace.Truck) == factory && Driven.powertrain.FinalDrive == Workplace.Factory.Powertrain.FinalDrive && Button(Texts.GarageTitle) == null;
            _screens.save.SaveNow();
            Report("switched off, the truck is the factory's to the last digit and the choice is kept", off && kept == $"{ShortAxles} {StrongWinch}" && PartsOnDisk() == kept, $"{PartsOnDisk()}; {Differ(AsText(Workplace.Truck), factory)}");
            yield return Tap(Texts.Continue);
            yield return Drive(1f);
            yield return Restarted();
            Report("also over a restart", AsText(Workplace.Truck) == factory && PartsOnDisk() == kept, $"{PartsOnDisk()}; {Differ(AsText(Workplace.Truck), factory)}");
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            yield return NotSaved(1);
            yield return Switch(1);
            Report("switched on again, the parts are back on it", FittedNow() == kept && Mathf.Abs(Driven.powertrain.FinalDrive - 7.49f) < 0.001f, FittedNow());

            // One that a later version no longer has.
            _screens.save.SaveNow();
            _screens.save.enabled = false;
            var file = new Saving.SaveFile(Saves, "progress");
            var data = JsonUtility.FromJson<Saving.SaveData>(file.Read(_ => Saving.SaveState.Good).Text);
            data.Vehicles[0].Parts = new[] { "sold-out", StrongWinch };
            file.Write(JsonUtility.ToJson(data));
            yield return Again(Texts.Continue);
            Report("a saved part that is no more is left out, the others stay", FittedNow() == StrongWinch && !Workplace.Stale, FittedNow());
            yield return ToGarage();
            yield return FitOnTruck((PartSlot.Winch, null), (PartSlot.Tyres, null));
            Report("with everything off again it is the factory's truck", AsText(Workplace.Truck) == factory && PartsOnDisk() == "", $"{FittedNow()}; {Differ(AsText(Workplace.Truck), factory)}");
        }

        /// <summary>The truck model on trial has wheels of its own.</summary>
        private IEnumerator OnNewTruck()
        {
            yield return FitOnTruck((PartSlot.Tyres, Tyres));
            Trial.TruckRig rig = Trial.TruckPrototype.Show(Driven, true);
            yield return null;
            float size = rig.wheels[0].localScale.y * 0.55f;
            Report("the new truck model has the larger tyres too", Mathf.Abs(size - Driven.tyre.Radius) < 0.001f && Mathf.Abs(rig.wheels[0].localScale.x * 0.40f - Driven.tyre.Width) < 0.001f, $"{size * 2f:0.000} m across");
            yield return Snap("35-garage-new-truck", true);
            Trial.TruckPrototype.Show(Driven, false);
        }

        private IEnumerator GarageLayout()
        {
            _wrong.Clear();
            int before = _looked;
            foreach ((int w, int h, int edge) in Sizes)
            {
                yield return Use(w, h, edge);
                for (int text = 0; text < 3; text++)
                {
                    Options.Set(Option.TextSize, text);
                    string on = $"{w}x{h}, text {text}";
                    foreach (PartSlot slot in (PartSlot[])Enum.GetValues(typeof(PartSlot)))
                    {
                        yield return Tap(Texts.GaragePlaces[(int)slot]);
                        yield return Page($"garage {slot} {on}");
                        TruckPart other = Workplace.Parts.All.FirstOrDefault(p => p.Slot == slot);
                        if (other == null) continue;
                        yield return Tap(other.Name);
                        yield return Page($"garage {slot} chosen {on}");
                        yield return Scroll(_screens.GaragePage.List, 1e6f);
                        yield return Page($"garage {slot} below {on}");
                    }
                    if (text == 2 && w == Sizes[0].w) yield return Snap("36-garage-largest-text", false);
                    yield return Use(w, h, edge);
                    yield return Tap("Back");
                    yield return Page("menu with a garage " + on);
                    yield return Tap(Texts.GarageTitle);
                }
            }
            Options.Set(Option.TextSize, 0);
            Report("nothing in the garage overlaps, is cut off or lies outside the safe area", _wrong.Count == 0, $"{_looked - before} pages on {Sizes.Length} screens, {_wrong.Count} wrong: {string.Join("; ", _wrong.Take(12))}");
        }
    }
}
#endif
