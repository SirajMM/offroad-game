#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>What each page and button does.</summary>
    internal partial class InterfaceCheck
    {
        private DrivingDisplay Display => _screens.Display;
        private DrivingControls Controls => _screens.Display.Controls;
        private string Saves => SavedProgress.Folder;

        private void Report(string name, bool ok, string detail = "") => _check.Report(name, ok, detail);

        /// <summary>Building step by step behind the page gives the same place as building it at once.</summary>
        private IEnumerator Loading()
        {
            string whole = null, wholeParts = null;
            void Built(Scene scene, LoadSceneMode mode) => whole = SceneCheck.Write(scene, out wholeParts, out _);
            NewInterface.OpensItself = false;
            NewInterface.Use(false, false);
            SceneManager.sceneLoaded += Built;
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            SceneManager.sceneLoaded -= Built;
            Report("with the old interface the place is built at once, as before", Find<LoadingPage>() == null && Find<Screens>() is Screens s && !s.On && Find<OldTouchControls>().enabled, "");

            SceneManager.sceneUnloaded += Begin;
            NewInterface.Use(true, false);
            NewInterface.OpensItself = true;
            var watch = new GameObject("Built watch").AddComponent<BuiltWatch>();
            Object.DontDestroyOnLoad(watch.gameObject);
            bool before = false;
            var said = new List<string>();
            yield return Load(page =>
            {
                before |= Find<TruckController>() == null;
                if (page.Step != "" && !said.Contains(page.Step)) said.Add(page.Step);
            });
            Report("the loading page is there before the place is", before && said.Count >= 7, string.Join(", ", said));
            string built = watch.List ?? "";
            SceneManager.sceneUnloaded -= Begin;
            Object.Destroy(watch.gameObject);
            Report("built step by step, everything is the same", built == whole, built == whole ? $"{built.Split('\n').Length} lines" : SceneCheck.Difference(whole, built));
            yield return Use(_width, _height, _edge);
            Report("then the menu is open and time stands still", _screens.Now == Shown.Menu && Time.timeScale == 0f, $"{_screens.Now}, time {Time.timeScale}");
        }

        private static void Begin(Scene scene) => SavedProgress.On = true;

        private IEnumerator Menu()
        {
            Report("without a saved game there is nothing to go on with", Button(Texts.Continue) == null && Button(Texts.NewGame) != null, "");
            Vector3 at = _screens.truck.transform.position;
            yield return Wait(0.5f);
            Report("the truck stands while the menu is open", (at - _screens.truck.transform.position).sqrMagnitude == 0f && _screens.input.OwnsScreenPoint(new Vector2(1200f, 600f)), "");
            Vector3 eye = Camera.main.transform.position;
            yield return Wait(0.5f);
            bool swings = Camera.main.transform.position != eye;
            Options.Set(Option.LessMovement, 1);
            yield return Wait(0.2f);
            eye = Camera.main.transform.position;
            yield return Wait(0.5f);
            Report("the camera swings, and stands with less movement", swings && Camera.main.transform.position == eye, "");
            Options.Set(Option.LessMovement, 0);
            yield return Tap(Texts.NewGame);
            Report("the first start drives off at once", _screens.Now == Shown.Driving && Time.timeScale == 1f && !_screens.input.Asleep, $"{_screens.Now}");

            _screens.run.SetProgress(1240, 3, id => id == _screens.run.jobs.All[0].Id ? 300 : 0);
            _screens.run.Take(_screens.run.jobs.All[1]);
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            string shown = Shows(Button(Texts.Continue));
            Report("leaving saves and shows the menu with the real job, place and money", _screens.Now == Shown.Menu && shown.Contains(_screens.run.jobs.All[1].Name) && shown.Contains("1240") && File.ReadAllText(Path.Combine(Saves, "progress.save")).Contains("1240"), shown);
            bool left = false;
            _screens.Quit = () => left = true;
            yield return Tap(Texts.Quit);
            Report("quit leaves the game", left, "");
            yield return Tap(Texts.Continue);
            Report("continue drives on", _screens.Now == Shown.Driving && Time.timeScale == 1f, "");
        }

        /// <summary>Where the wheels are drawn, seen from the truck.</summary>
        private Vector3[] WheelPlaces() => _screens.truck.axles.SelectMany(axle => new[] { axle.leftVisual, axle.rightVisual }).Select(wheel => wheel.localPosition).ToArray();

        private static string Shows(Component part) => part == null ? "nothing" : string.Join(" | ", part.GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));

        private IEnumerator Pausing()
        {
            yield return Tap("Pause");
            Vector3 at = _screens.truck.transform.position;
            yield return Wait(0.4f);
            Report("pause stops time and the truck", _screens.Now == Shown.Pause && Time.timeScale == 0f && _screens.truck.transform.position == at, "");
            yield return Tap(Texts.MapAndJobs);
            bool map = _screens.Now == Shown.Map && _screens.map.Open && _screens.MapPage.Open && _screens.MapPage.Jobs && NothingOld && Time.timeScale == 0f;
            _screens.map.Toggle();
            yield return null;
            Report("the map opens from it and leads back to it, with time still standing", map && _screens.Now == Shown.Pause && !_screens.MapPage.Open && Time.timeScale == 0f, $"{_screens.Now}, time {Time.timeScale}");
            yield return Tap(Texts.SetUpTruck);
            bool setup = _screens.Now == Shown.Setup && _screens.setup.Open && _screens.SetupPage.Open && NothingOld && Time.timeScale == 0f;
            _screens.setup.Toggle();
            yield return null;
            yield return null;
            Report("so does the truck setup", setup && _screens.Now == Shown.Pause && !_screens.SetupPage.Open, $"{_screens.Now}");
            yield return Tap(Texts.Settings);
            bool settings = _screens.Now == Shown.Settings;
            yield return Tap("Back");
            Report("and the settings", settings && _screens.Now == Shown.Pause, $"{_screens.Now}");
            yield return Tap(Texts.DriveOn);
            Report("drive on lets time run", _screens.Now == Shown.Driving && Time.timeScale == 1f, "");
            yield return Tap("Map");
            bool open = _screens.Now == Shown.Map;
            _screens.map.Toggle();
            yield return null;
            Report("the small map opens the large one and leads back to the truck", open && _screens.Now == Shown.Driving && Time.timeScale == 1f, $"{_screens.Now}");
            yield return Tap("Job");
            open = _screens.Now == Shown.Map;
            _screens.map.Toggle();
            yield return null;
            Report("the job card opens the jobs", open && _screens.Now == Shown.Driving, "");
            _screens.gameObject.SendMessage("OnApplicationPause", true);
            _screens.gameObject.SendMessage("OnApplicationPause", false);
            yield return null;
            Report("back from another app the game is paused", _screens.Now == Shown.Pause, $"{_screens.Now}");
            yield return Tap(Texts.DriveOn);
        }

        private IEnumerator Setting()
        {
            yield return Tap("Pause");
            yield return Tap(Texts.Settings);
            int wrong = 0, pressed = 0;
            var all = new (string tab, Option option, string name, string[] words)[]
            {
                (Texts.Controls, Option.SteerBySlider, Texts.Steering, Texts.SteeringChoices), (Texts.Controls, Option.LeftHanded, Texts.Hand, Texts.HandChoices), (Texts.Controls, Option.ControlSize, Texts.Size, Texts.SizeChoices),
                (Texts.Picture, Option.FrameRate, Texts.FrameRate, Texts.OffOn), (Texts.Controls, Option.Vibration, Texts.Vibration, Texts.OffOn), (Texts.TrialSound, Option.PlaceSound, Texts.PlaceSound, Texts.OffOn), (Texts.TrialSound, Option.SoundHaul, Texts.SoundHaul, Texts.OffOn), (Texts.TrialSound, Option.SoundWhole, Texts.SoundWhole, Texts.SoundChoices), (Texts.TrialSound, Option.SoundTruck, Texts.SoundTruck, Texts.SoundChoices), (Texts.TrialSound, Option.SoundAround, Texts.SoundAround, Texts.SoundChoices), (Texts.TrialSound, Option.SoundButtons, Texts.SoundButtons, Texts.SoundChoices), (Texts.TrialTruck, Option.NewTyres, Texts.Tyres, Texts.TyreChoices), (Texts.TrialTruck, Option.View, Texts.View, Texts.ViewChoices), (Texts.TrialTruck, Option.GearsByHand, Texts.Gears, Texts.GearChoices),
                (Texts.TrialTruck, Option.FitParts, Texts.FitParts, Texts.OffOn), (Texts.TrialLoad, Option.LoadGrip, Texts.LoadGrip, Texts.OffOn), (Texts.TrialLoad, Option.FuelTank, Texts.Tank, Texts.TankChoices), (Texts.TrialTruck, Option.NewTruck, Texts.TruckLook, Texts.InterfaceChoices), (Texts.TrialPlace, Option.DayTime, Texts.DayTime, Texts.TimeChoices), (Texts.TrialPlace, Option.Rain, Texts.Rain, Texts.OffOn), (Texts.TrialPlace, Option.NewForest, Texts.ForestLook, Texts.InterfaceChoices), (Texts.TrialPlace, Option.Ruts, Texts.Ruts, Texts.RutChoices), (Texts.TrialPlace, Option.KeepMud, Texts.KeepMud, Texts.KeepChoices), (Texts.TrialLoad, Option.Trailer, Texts.Trailer, Texts.TrailerChoices), (Texts.TrialLoad, Option.LooseCargo, Texts.LooseCargo, Texts.OffOn), (Texts.TrialLoad, Option.BentCable, Texts.BentCable, Texts.OffOn), (Texts.Reading, Option.TextSize, Texts.Letters, Texts.LetterChoices),
                (Texts.Reading, Option.LessMovement, Texts.Movement, Texts.MovementChoices), (Texts.Reading, Option.Miles, Texts.Units, Texts.UnitChoices), (Texts.Reading, Option.ClearView, Texts.Clear, Texts.ClearChoices),
            };
            string first = "";
            foreach (var row in all)
            {
                yield return Tap(row.tab);
                int usual = Options.Get(row.option);
                for (int i = row.words.Length - 1; i >= -1; i--)
                {
                    int choice = i < 0 ? usual : i;
                    yield return Tap(row.name + " " + row.words[choice]);
                    pressed++;
                    if (Options.Get(row.option) == choice && PlayerPrefs.GetInt(Options.Keys + row.option, -1) == choice || (choice == usual && Options.Get(row.option) == choice)) continue;
                    wrong++;
                    first += $"{row.option} {choice}, ";
                }
            }
            Report("every setting takes what is pressed and keeps it", wrong == 0, $"{pressed} presses, wrong: {first}");
            Options.Forget();
            Report("the frame rate is off until somebody asks for it", !TopLine.RateOn && !NewInterface.InReleases, "");
            Report("a setting that does nothing on a computer is not shown", Button(Texts.Resolution + " " + Texts.OffOn[0]) == null, "");
            PlayerPrefs.SetInt("InterfaceTest2.TextSize", 99);
            PlayerPrefs.SetInt("InterfaceTest2.ControlSize", -3);
            string keys = Options.Keys;
            Options.Keys = "InterfaceTest2.";
            Report("settings that cannot be are the usual ones", Options.Get(Option.TextSize) == 0 && Options.Get(Option.ControlSize) == 1, "");
            Options.Forget();
            Options.Keys = keys;
            yield return Tap("Back");
            yield return Tap(Texts.DriveOn);
            Options.Set(Option.Miles, 1);
            yield return null;
            bool miles = Shows(Display.Dash.Plate.parent).Contains(Texts.Mph);
            Options.Set(Option.Miles, 0);
            yield return null;
            Report("the strip shows the chosen unit", miles && Shows(Display.Dash.Plate.parent).Contains(Texts.Km), "");
        }

        private IEnumerator Fingers()
        {
            TruckController truck = _screens.truck;
            TruckInput input = _screens.input;
            Stand(0f, 55f);
            yield return Drive(2.5f, 4f);
            yield return Tap(Display.Cable.Stowed.Press.Rect);
            bool asked = Display.Marks.Choosing;
            yield return Tap(Display.Marks.HookButton(0).Rect);
            var winch = input.winch;
            Report("the winch asks what to hook to and takes it", asked && winch.Hooked && !Display.Marks.Choosing, $"{winch.Length:0} m");
            yield return null;
            yield return null;

            // Steering, both pedals' foot and the cable at once, and a free finger for the camera.
            var steer = new MadeUpFinger(1).Down(At(Controls.Steering.Right.Rect));
            var gas = new MadeUpFinger(2).Down(At(Controls.Drive.Area.Rect, 0.5f, 0.34f));
            var pull = new MadeUpFinger(3).Down(At(Display.Cable.PullIn.Rect));
            var free = At(Display.Dash.Plate) + new Vector2(0f, _height * 0.45f);
            new MadeUpFinger(4).Down(free);
            yield return Wait(0.6f);
            float half = input.Wanted;
            bool four = truck.SteerInput > 0.95f && half > 0.3f && half < 0.7f && winch.Reel > 0.9f && !input.OwnsScreenPoint(free);
            Report("three fingers drive, steer and pull while a fourth is free for the camera", four, $"steer {truck.SteerInput:0.00}, drive {half:0.00}, reel {winch.Reel:0.0}, camera {!input.OwnsScreenPoint(free)}");
            Report("the fingers on the controls do not turn the camera", input.OwnsScreenPoint(At(Controls.Drive.Area.Rect)) && input.OwnsScreenPoint(At(Controls.Steering.Right.Rect)) && input.OwnsScreenPoint(At(Display.Cable.PullIn.Rect)), "");
            gas.Move(At(Controls.Drive.Area.Rect, 0.5f, 0.95f));
            yield return null;
            yield return null;
            Report("the pedal knows how far it is pressed", input.Wanted == 1f, $"{half:0.00}, then {input.Wanted:0.00}");
            gas.Move(At(Controls.Drive.Area.Rect, 0.5f, 3f));
            yield return null;
            yield return null;
            bool off = input.Wanted == 0f;
            gas.Move(At(Controls.Drive.Area.Rect));
            yield return null;
            yield return null;
            Report("a finger that slid off lets go, and has to be lifted first", off && input.Wanted == 0f, $"{input.Wanted:0.00}");
            gas.Up();
            gas.Down(At(Controls.Drive.Area.Rect));
            yield return null;
            yield return null;
            bool again = input.Wanted > 0.4f;
            _screens.gameObject.SendMessage("OnApplicationFocus", false);
            bool let = truck.SteerInput == 0f && truck.Input.Drive == 0f && winch.Reel == 0f;
            yield return null;
            yield return null;
            Report("when the game loses the screen everything lets go", again && let && input.Wanted == 0f && winch.Reel == 0f && Mathf.Abs(truck.SteerInput) < 0.01f, $"{input.Wanted:0.00}, {winch.Reel:0.0}, {truck.SteerInput:0.00}");
            foreach (MadeUpFinger finger in new[] { steer, gas, pull }) finger.Up();
            steer.Down(At(Controls.Steering.Left.Rect));
            gas.Down(At(Controls.Drive.Area.Rect));
            yield return Wait(0.4f);
            float turned = truck.SteerInput, driven = truck.Input.Drive;
            _screens.map.Toggle();
            yield return null;
            bool stands = truck.Input.Drive == 0f && truck.SteerInput == 0f;
            _screens.map.Toggle();
            yield return null;
            yield return null;
            Report("a page that opens lets go as well", turned < -0.5f && driven > 0.4f && stands && input.Wanted == 0f, $"steer {turned:0.00}, drive {driven:0.00}, then {stands} and {input.Wanted:0.00}");
            steer.Up();
            gas.Up();
            yield return Tap(Display.Cable.Unhook.Rect);
            Report("unhook lets the cable go", !winch.Hooked, "");
            var brake = new MadeUpFinger(1).Down(At(Controls.Brake.Area.Rect, 0.5f, 0.9f));
            yield return null;
            yield return null;
            Report("the brake pedal brakes", input.Wanted < -0.9f, $"{input.Wanted:0.00}");
            brake.Up();
            Options.Set(Option.SteerBySlider, 1);
            yield return null;
            yield return null;
            var slide = new MadeUpFinger(1).Down(At(Controls.Steering.Slide.Rect, 0.7f));
            yield return Wait(0.4f);
            float some = truck.SteerInput;
            slide.Move(At(Controls.Steering.Slide.Rect, 0.02f));
            yield return Wait(0.5f);
            Report("the slider steers as far as the thumb goes", some > 0.2f && some < 0.95f && truck.SteerInput == -1f, $"{some:0.00}, {truck.SteerInput:0.00}");
            slide.Move(At(Controls.Steering.Slide.Rect, 0.3f, 3f));
            yield return Wait(0.4f);
            Report("the slider holds on when the thumb slides off it, until it is lifted", truck.SteerInput < -0.2f && truck.SteerInput > -0.95f, $"{truck.SteerInput:0.00}");
            slide.Up();
            Options.Set(Option.SteerBySlider, 0);
            yield return Wait(0.4f);
        }

        private IEnumerator Switches()
        {
            TruckInput input = _screens.input;
            DriverInput before = input.Switches;
            foreach (string name in new[] { Texts.AllWheel, Texts.DiffLock, Texts.ParkBrake }) yield return Tap(name);
            DriverInput after = input.Switches;
            yield return Wait(0.1f);
            Report("all-wheel drive, lock and parking brake switch, and the truck has them", after.AllWheelDrive != before.AllWheelDrive && after.DiffLock != before.DiffLock && after.Handbrake != before.Handbrake
                && _screens.truck.State.AllWheelDrive == after.AllWheelDrive && _screens.truck.State.DiffLock == after.DiffLock && _screens.truck.State.Handbrake == after.Handbrake, "");
            foreach (string name in new[] { Texts.AllWheel, Texts.DiffLock, Texts.ParkBrake }) yield return Tap(name);
            var modes = new List<GearMode>();
            for (int i = 0; i < 4; i++) { yield return Tap(Texts.Auto); modes.Add(input.Switches.Mode); }
            Report("the gear button goes through all modes", modes.SequenceEqual(new[] { GearMode.Low, GearMode.High, GearMode.Neutral, GearMode.Auto }), string.Join(", ", modes));

            // Gears by hand: two buttons more, and the truck takes what they say.
            bool none = Button(Texts.GearUp) == null;
            Options.Set(Option.GearsByHand, 1);
            yield return Wait(0.2f);
            // Forwards first: a truck that last went back stays in reverse until then, and there is nothing to change.
            var gas = new MadeUpFinger(1).Down(At(_screens.Display.Controls.Drive.Area.Rect, 0.5f, 0.6f));
            yield return Wait(0.6f);
            gas.Up();
            int began = input.Switches.Hold;
            string touched = Touched(Button(Texts.GearUp));
            yield return Tap(Texts.GearUp);
            yield return Wait(1.6f);
            int up = _screens.truck.State.Gear, wanted = input.Switches.Hold;
            yield return Tap(Texts.GearDown);
            yield return Wait(1.6f);
            Report("gears by hand go up and down one at a time", none && began == 1 && up == 2 && _screens.truck.State.Gear == 1, $"{began}, {up}, {_screens.truck.State.Gear}, asked for {wanted}, mode {input.Switches.Mode}, {_screens.truck.Powertrain.Mode}; the finger meets {touched}");
            Options.Set(Option.GearsByHand, 0);
            yield return Wait(0.2f);
            Report("and back to the truck's own choice", input.Switches.Hold == 0 && Button(Texts.GearUp) == null, "");

            // Recover: a touch is not enough.
            int tows = 0;
            void Towed() => tows++;
            _screens.run.Changed += Towed;
            RectTransform recover = Button(Texts.Recover).Rect;
            yield return Tap(recover);
            yield return Wait(0.2f);
            bool nothing = tows == 0 && _screens.Top.Plate.gameObject.activeSelf;
            var hold = new MadeUpFinger(1).Down(At(recover));
            // The button counts no frame as longer than 0.05 s, so neither does this: on a slow computer the clock alone would be too early.
            for (float held = 0f; held < 0.9f; held += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) yield return null;
            hold.Up();
            _screens.run.Changed -= Towed;
            Report("recover wants to be held, and says so", nothing && tows == 1, $"{tows}");

            // The job: load, drive nowhere, unload.
            DeliveryRun run = _screens.run;
            Job job = run.jobs.All[1];
            run.GiveUp();
            run.Take(job);
            Stand(job.From.X, job.From.Z);
            yield return Drive(4f, 4f);
            yield return Tap("Load");
            bool loading = run.Delivery.Stage == Stage.Loading;
            yield return Drive(6f, 4f);
            Report("the load button loads", loading && run.Delivery.Stage == Stage.Carrying, $"{run.Delivery.Stage}");
            Stand(job.To.X, job.To.Z);
            yield return Drive(4f, 4f);
            yield return Tap("Load");
            yield return Drive(6f, 4f);
            Report("and unloads; the receipt is shown", run.Delivery.Last != null && _screens.Now == Shown.Receipt && NothingOld && Time.timeScale == 0f, $"{run.Delivery.Stage}, {_screens.Now}");
            for (int i = 0; i < 3; i++) yield return null; // drawn once, before a finger can find it
            yield return Tap(Texts.DriveOn);
            Report("and goes when it is closed", run.Delivery.Last == null && _screens.Now == Shown.Driving && Time.timeScale == 1f, $"{_screens.Now}");
        }

        /// <summary>No part of the old interface draws anything.</summary>
        private bool NothingOld => !_screens.oldControls.enabled && !_screens.map.enabled && !_screens.setup.enabled && !_screens.receipt.enabled;

        private void Stand(float x, float z)
        {
            _screens.truck.MoveTo(new Vector3(x, _screens.run.land.Height(x, z), z), 0f);
            _screens.run.Moved();
        }

        /// <summary>
        /// A disk that takes nothing, at each of the three moments a new game writes. A folder stands where the file should go, which
        /// the disk refuses like one that is full or locked.
        /// </summary>
        private IEnumerator Refused(string file)
        {
            GameSave save = _screens.save;
            DeliveryRun run = _screens.run;
            string saved = File.ReadAllText(file), blocked = file + ".new";
            int Copies() => Directory.GetFiles(Saves, "progress-before*").Length;

            // Something changed since the last save, so the old game itself cannot be brought up to date.
            Job job = run.Delivery.Job;
            run.GiveUp();
            Directory.CreateDirectory(blocked);
            string first = save.StartOver();
            Directory.Delete(blocked);
            Report("a full disk, old game not saved yet: no new game, old save untouched", first != null && File.ReadAllText(file) == saved && Copies() == 0 && save.Saving, first ?? "it began");
            run.Take(job);
            save.SaveNow();
            saved = File.ReadAllText(file);

            // The copy cannot be written. Its name holds the second, so the next few are all taken.
            var taken = new List<string>();
            for (int s = 0; s < 5; s++) taken.Add(Path.Combine(Saves, $"progress-before-{DateTime.Now.AddSeconds(s):yyyy-MM-dd-HHmmss}.save"));
            foreach (string name in taken) Directory.CreateDirectory(name);
            string second = save.StartOver();
            foreach (string name in taken) Directory.Delete(name);
            Report("a full disk, no room for the copy: no new game, old save untouched", second != null && File.ReadAllText(file) == saved && Copies() == 0 && save.Saving, second ?? "it began");

            // The copy is there, the new game is not. This time by hand, to see what the player is told.
            yield return Tap(Texts.NewGame);
            Screens same = _screens;
            Directory.CreateDirectory(blocked);
            var finger = new MadeUpFinger(1).Down(At(_screens.NewGame.Hold.Area.Rect));
            float until = Time.realtimeSinceStartup + 6f;
            while (_screens.Now == Shown.NewGame && Time.realtimeSinceStartup < until) yield return null;
            finger.Up();
            Directory.Delete(blocked);
            yield return Wait(0.4f);
            Report("a full disk, the new game not written: back in the menu with the old one", same != null && _screens.Now == Shown.Menu && File.ReadAllText(file) == saved && Button(Texts.Continue) != null && Shows(_screens.Top.Plate) == Texts.CannotStart,
                $"{_screens.Now}, {Shows(Button(Texts.Continue))}, told: {Shows(_screens.Top.Plate)}");
            foreach (string copy in Directory.GetFiles(Saves, "progress-before*")) File.Delete(copy); // of this try; harmless in the game

            // And it is still the one that is saved.
            run.GiveUp();
            run.Take(run.jobs.All[1]);
            save.SaveNow();
            SaveData now = Content(file);
            Report("after that the old game is saved as before", now != null && now.Job.Id == run.jobs.All[1].Id && now.Player.Money == run.Delivery.Money, now == null ? "no whole save" : $"${now.Player.Money}, job \"{now.Job.Id}\"");
        }

        /// <summary>What a whole save holds, or null. Reads a copy, because reading puts files in order.</summary>
        private SaveData Content(string file)
        {
            string folder = Path.Combine(Saves, "read");
            Directory.CreateDirectory(folder);
            File.Copy(file, Path.Combine(folder, "one.save"), true);
            SaveReading found = new SaveFile(folder, "one").Read(_ => SaveState.Good);
            Directory.Delete(folder, true);
            return found.State == SaveState.Good ? JsonUtility.FromJson<SaveData>(found.Text) : null;
        }

        private IEnumerator StartingOver()
        {
            DeliveryRun run = _screens.run;
            run.GiveUp();
            run.Take(run.jobs.All[2]);
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
            string file = Path.Combine(Saves, "progress.save"), saved = File.ReadAllText(file);
            yield return Tap(Texts.NewGame);
            string says = Shows(_screens.NewGame.Root);
            bool all = says.Contains($"${run.Delivery.Money}") && says.Contains($"{run.Delivery.Done} jobs") && says.Contains(run.jobs.All[2].Name);
            Report("a new game says exactly what would be lost", _screens.Now == Shown.NewGame && all, says);
            RectTransform hold = _screens.NewGame.Hold.Area.Rect;
            yield return Tap(hold);
            yield return Wait(0.3f);
            var finger = new MadeUpFinger(1).Down(At(hold));
            yield return Wait(0.7f);
            finger.Move(At(hold, 0.5f, 5f));
            yield return Wait(1.2f);
            finger.Up();
            Report("a touch, or a finger that slides off, does not start it", _screens.Now == Shown.NewGame && File.ReadAllText(file) == saved && Directory.GetFiles(Saves, "progress-before*").Length == 0, "");
            yield return Tap(Texts.KeepOn);
            Report("keeping the game leads back", _screens.Now == Shown.Menu, "");
            yield return Refused(file);
            saved = File.ReadAllText(file);
            SaveData before = Content(file);
            yield return Tap(Texts.NewGame);
            Screens old = _screens;
            finger = new MadeUpFinger(1).Down(At(hold));
            float until = Time.realtimeSinceStartup + 6f;
            while (old != null && Time.realtimeSinceStartup < until) yield return null;
            _screen.Leave();
            yield return Loaded(null);
            string[] copies = Directory.GetFiles(Saves, "progress-before*");
            Report("held long enough it keeps the old game as a copy beside it", copies.Length == 1 && File.ReadAllText(copies[0]) == saved, copies.Length == 1 ? Path.GetFileName(copies[0]) : $"{copies.Length} copies");
            SaveData kept = copies.Length == 1 ? Content(copies[0]) : null, fresh = Content(file);
            Report("the copy is a whole save with the old money and job", kept != null && kept.Player.Money == before.Player.Money && kept.Player.Money > 0 && kept.Job.Id == before.Job.Id && kept.Job.Id != "",
                kept == null ? "" : $"${kept.Player.Money}, {kept.Player.JobsDone} done, job \"{kept.Job.Id}\"");
            Report("the new save has no money and no job", fresh != null && fresh.Player.Money == 0 && fresh.Player.JobsDone == 0 && fresh.Job.Id == "", fresh == null ? "no whole save" : $"${fresh.Player.Money}, job \"{fresh.Job.Id}\"");
            yield return Use(_width, _height, _edge);
            run = _screens.run;
            Report("and the new one begins in the truck, with nothing", _screens.Now == Shown.Driving && Time.timeScale == 1f && run.Delivery.Money == 0 && run.Delivery.Done == 0 && run.Delivery.Job == null, $"{_screens.Now}, ${run.Delivery.Money}");
            Vector3 at = _screens.truck.transform.position;
            Report("at the usual place, standing on its wheels", Mathf.Abs(at.x) < 1f && Mathf.Abs(at.z + 20f) < 1f && Mathf.Abs(_screens.truck.State.Speed) < 0.1f && _screens.truck.WheelState(0).Grounded, $"{at}, {_screens.truck.State.Speed:0.00} m/s");

            // The next start goes on with it.
            _screen.Leave();
            _screens.save.SaveNow();
            yield return Load();
            yield return Use(_width, _height, _edge);
            Report("the next start offers to go on with it", _screens.Now == Shown.Menu && Button(Texts.Continue) != null, Shows(Button(Texts.Continue)));
            Vector3[] still = WheelPlaces();
            yield return Tap(Texts.Continue);
            yield return Wait(1f);
            Vector3[] later = WheelPlaces();
            float off = still.Zip(later, (a, b) => Vector3.Distance(a, b)).Max();
            Report("behind the menu the truck of a saved game has its wheels on the ground", off < 0.01f, $"at most {off * 1000f:0.0} mm from where they are when time runs");
            yield return Tap("Pause");
            yield return Tap(Texts.Leave);
        }

        /// <summary>Old and new while playing.</summary>
        private IEnumerator Switching()
        {
            _screens.input.gameObject.SendMessage("OnApplicationPause", false);
            yield return Tap(Texts.Settings);
            yield return Tap(Texts.Picture);
            _screen.Leave();
            _screens.Close();
            yield return null;
            var parts = new MonoBehaviour[] { _screens.oldControls, _screens.map, _screens.setup, _screens.receipt, Find<TruckCamera>() };
            Report("the old interface comes back whole", !_screens.On && parts.All(p => p.enabled) && _screens.input.Controls == (IDriverControls)_screens.oldControls && !_screens.input.Asleep && Time.timeScale == 1f
                && Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Length == 0 && Mathf.Abs(Camera.main.fieldOfView - 60f) < 0.01f, "");
            _screens.Open(false);
            yield return null;
            Report("and the new one again", _screens.On && _screens.Now == Shown.Driving && !_screens.oldControls.enabled, "");
            yield return Use(_width, _height, _edge);
        }

        /// <summary>The truck drives the same to the bit under the new interface, with its buttons in use.</summary>
        private IEnumerator SameDrive()
        {
            _screen.Leave();
            var last = new string[2];
            for (int n = 0; n < 2; n++)
            {
                NewInterface.Use(n == 1, false);
                NewInterface.OpensItself = false;
                SavedProgress.On = false;
                TraceDriver driver = null;
                void Begin(Scene scene, LoadSceneMode mode)
                {
                    Find<TruckInput>().enabled = false;
                    driver = Find<TruckController>().gameObject.AddComponent<TraceDriver>();
                }
                SceneManager.sceneLoaded += Begin;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Begin;
                _screens = Find<Screens>();
                yield return null;
                if (n == 1) { yield return Use(_width, _height, _edge); Report("the new interface is on for it", _screens.On && _screens.Now == Shown.Driving, ""); }
                while (!driver.Done)
                {
                    if (Time.timeScale > 0f) Time.timeScale = 5f;
                    if (n == 1 && Time.frameCount % 40 == 0) { yield return Tap(Texts.AllWheel); yield return Tap(Controls.Drive.Area.Rect); yield return Tap(Controls.Steering.Left.Rect); }
                    yield return null;
                }
                last[n] = driver.Last;
            }
            Time.timeScale = 1f;
            Report("4,000 steps are the same to the bit with the new interface on and in use", last[0] == last[1], $"{last[0]}; {last[1]}");
        }
    }

    /// <summary>Writes the scene down in the moment the last step is done, before anything in it has started.</summary>
    [DefaultExecutionOrder(32001)] // right after the loading page, which builds
    internal class BuiltWatch : MonoBehaviour
    {
        public string List { get; private set; }

        private void LateUpdate()
        {
            var page = FindFirstObjectByType<LoadingPage>();
            if (List != null || page == null) return;
            // On phones mud that is far away is drawn with fewer triangles from the first picture on. The place built at once is
            // written down before its first picture, so here the mud has to wait as well.
            foreach (MudField mud in FindObjectsByType<MudField>(FindObjectsSortMode.None)) mud.enabled = page.Built;
            if (page.Built) List = SceneCheck.Write(page.gameObject.scene, out _, out _, page.gameObject);
        }
    }
}
#endif
