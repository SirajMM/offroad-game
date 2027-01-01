using System;
using Offroad.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>What the player has in front of them.</summary>
    public enum Shown { Nothing, Loading, Menu, NewGame, Settings, Pause, Driving, Map, Setup, Receipt, Workshop, Places }

    /// <summary>
    /// The new interface as a whole: which page is open, whether time runs, and what each button does. It is the only part that knows
    /// all pages; they raise events. The parts of the prototype for the map and the truck setup still say whether they are open, so keys
    /// and saving work as before; they draw nothing while this is in use.
    /// </summary>
    [DefaultExecutionOrder(150)] // starts after the saved game was given back
    public class Screens : MonoBehaviour
    {
        // A truck that has just been set down falls and swings. Behind the loading page this is over sooner; the steps are the same.
        private const float Tremble = 8f; // points
        private const float SeeTheFall = 2.5f; // s in which the player sees the cargo go before it is said
        private const float SettleSpeed = 3f, SettleLeast = 1f, SettleMost = 5f, Still = 0.03f; // times, s, s, m/s

        public TruckController truck;
        public TruckInput input;
        public OldTouchControls oldControls;
        public RouteMap map;
        public RouteGuide guide;
        public DeliveryRun run;
        public DeliveryScreen receipt;
        public TruckSetup setup;
        public GameSave save;
        /// <summary>On trial; null in releases.</summary>
        [NonSerialized] public Garage garage;
        /// <summary>On trial, or null.</summary>
        [NonSerialized] public StuckTruck stuck;
        [NonSerialized] public LoadingPage loading;

        /// <summary>A new game was asked for: after loading the player is in the truck and not in the menu.</summary>
        private static bool _straightOn;
        /// <summary>The same after the truck got other parts: the player is in the garage again.</summary>
        private static bool _garageAgain;

        private ScreenArea _screen;
        private GameObject _root;
        private GameState _game;
        private MenuPage _menu;
        private NewGamePage _new;
        private SettingsPage _settings;
        private PausePage _pause;
        private PlacesPage _places;
        private MapPage _mapPage;
        private SetupPage _setupPage;
        private ReceiptPage _receiptPage;
        private GaragePage _garagePage;
        private Page[] _pages;
        private DrivingDisplay _drive;
        private TopLine _top;
        private MenuCamera _menuCamera;
        private Aside _aside;
        private TruckCamera _follow;
        private Shown _now = Shown.Nothing, _back = Shown.Pause;
        private string _tell;
        private float _tellUntil, _settled, _over;
        private bool _arrange;

        /// <summary>Leaves the game. A test puts something else here.</summary>
        public Action Quit = Application.Quit;

        public Shown Now => _now;
        /// <summary>The new interface is in use.</summary>
        public bool On => _root != null;

        // For the tests and for pictures.
        public ScreenArea Area => _screen;
        public DrivingDisplay Display => _drive;
        public MenuCamera Camera => _menuCamera;
        public NewGamePage NewGame => _new;
        public MenuPage MenuPage => _menu;
        public PausePage PausePage => _pause;
        public PlacesPage PlacesPage => _places;
        public MapPage MapPage => _mapPage;
        public SetupPage SetupPage => _setupPage;
        public ReceiptPage ReceiptPage => _receiptPage;
        public GaragePage GaragePage => _garagePage;
        public SettingsPage SettingsPage => _settings;
        public TopLine Top => _top;

        private void Start()
        {
            input.Back += Back;
            if (NewInterface.On) Open(NewInterface.OpensItself);
        }

        private void OnDestroy()
        {
            // The scene ends, and its parts with it. What outlives it is put back.
            if (input != null) input.Back -= Back;
            Options.Changed -= OptionsChanged; // also when the pages went first
            if (!On) return;
            Notice.ShownElsewhere = false;
            PhoneQuality.On = true;
            Time.timeScale = 1f;
        }

        /// <summary>Takes the place of the old interface.</summary>
        /// <param name="menu">Begins in the main menu, else in the truck.</param>
        public void Open(bool menu)
        {
            if (On) return;
            _root = new GameObject("Interface");
            SceneManager.MoveGameObjectToScene(_root, gameObject.scene);
            if (EventSystem.current == null)
            {
                var events = new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(_root.transform, false);
                events.GetComponent<EventSystem>().sendNavigationEvents = false; // the arrow keys drive
            }
            _screen = new ScreenArea(_root.transform);
            Steady();
            _game = new GameState(run, save);
            _drive = new DrivingDisplay(_screen, input, map, guide);
            _menu = new MenuPage(_screen, _game);
            _pause = new PausePage(_screen, _game);
            _new = new NewGamePage(_screen, _game);
            _settings = new SettingsPage(_screen);
            _mapPage = new MapPage(_screen, map, run, guide);
            _setupPage = new SetupPage(_screen, setup);
            _receiptPage = new ReceiptPage(_screen, run);
            _receiptPage.Remember();
            _places = new PlacesPage(_screen, _drive);
            _places.Closed += LeavePlaces;
            _settings.Places += Places;
            _settings.AreMoved = () => System.Array.Exists(_drive.Moves, m => m != Vector2.zero);
            _pages = new Page[] { _menu, _new, _settings, _pause, _mapPage, _setupPage, _receiptPage, _places };
            if (garage != null)
            {
                _garagePage = new GaragePage(_screen, garage);
                _garagePage.Back += () => Go(Shown.Menu);
                _garagePage.Fit += FitParts;
                _garagePage.Turned += degrees => _menuCamera.Turn(degrees);
                _pages = new Page[] { _menu, _new, _settings, _pause, _mapPage, _setupPage, _receiptPage, _places, _garagePage };
                _menu.HasGarage = () => Options.Is(Option.FitParts);
                _menu.Garage += OpenGarage;
            }
            _screen.Add("Top line", 80, out RectTransform top);
            _top = new TopLine(top);
            Camera view = UnityEngine.Camera.main;
            _follow = view.GetComponent<TruckCamera>();
            _menuCamera = view.GetComponent<MenuCamera>();
            if (_menuCamera == null) _menuCamera = MenuCamera.Add(view, truck.transform);
            _aside = new Aside(view);

            _menu.DriveOn += DriveOn;
            _menu.StartOver += () => Go(Shown.NewGame);
            _menu.Settings += () => OpenSettings(Shown.Menu);
            _menu.Quit += Leave;
            _new.Keep += () => Go(Shown.Menu);
            _new.Start += StartOver;
            _settings.Back += LeaveSettings;
            _settings.OldInterface += UseOld;
            _settings.Refuse = Refuse;
            _settings.Figure = option => option == Option.FuelTank && save.trials != null && save.trials.Tank != null ? string.Format(Texts.TankLeft, save.trials.Tank.Left, save.trials.Tank.Capacity) : null;
            _pause.DriveOn += DriveOn;
            _pause.Map += map.OpenJobs;
            _pause.Setup += setup.Toggle;
            _pause.Settings += () => OpenSettings(Shown.Pause);
            _pause.Leave += () => { save.SaveNow(); Go(Shown.Menu); };
            _drive.Pause += () => Go(Shown.Pause);
            _drive.Map += map.Toggle;
            _drive.Jobs += map.OpenJobs;
            _drive.Tell += Tell;
            if (input.trailer != null) input.trailer.Tell += Tell;
            if (stuck != null) stuck.Tell += Tell;
            _mapPage.Back += map.Toggle;
            _mapPage.Drive += () => { _back = Shown.Driving; map.Toggle(); };
            _mapPage.Tell += Tell;
            _setupPage.Back += setup.Toggle;
            _receiptPage.DriveOn += DriveOn;
            _receiptPage.NextJob += () => { DriveOn(); map.OpenJobs(); };
            map.Toggled += MapToggled;
            run.Changed += _receiptPage.Remember;
            Options.Changed += OptionsChanged;

            Old(false);
            input.Controls = _drive.Controls;
            Notice.ShownElsewhere = true;
            OptionsChanged();
            _drive.Arrange();
            if (menu) Load();
            else Go(Shown.Driving);
        }

        /// <summary>Gives the old interface back exactly as it was.</summary>
        public void Close()
        {
            if (!On) return;
            map.Toggled -= MapToggled;
            run.Changed -= _receiptPage.Remember;
            Options.Changed -= OptionsChanged;
            Destroy(_root);
            _root = null;
            if (_menuCamera != null) _menuCamera.End(false);
            if (_follow != null) _aside.Set(0f);
            if (_follow != null) _follow.enabled = true;
            if (loading != null) loading.Close();
            Notice.ShownElsewhere = false;
            PhoneQuality.On = true;
            input.Asleep = false;
            input.Controls = oldControls;
            Old(true);
            if (!map.Open) Time.timeScale = 1f;
            _now = Shown.Nothing;
        }

        /// <summary>What the prototype draws. Its parts go on working; they are only not seen.</summary>
        private void Old(bool on)
        {
            Pad.Covered = 0f;
            oldControls.enabled = receipt.enabled = map.enabled = setup.enabled = on;
        }

        /// <summary>A finger that trembles still presses: lists and the map move only once it went this far.</summary>
        private void Steady()
        {
            if (EventSystem.current != null) EventSystem.current.pixelDragThreshold = Mathf.RoundToInt(Tremble * _screen.Scale);
        }

        private void UseOld()
        {
            NewInterface.Use(false, true);
            Close();
        }

        private void Go(Shown next)
        {
            Shown before = _now;
            _now = next;
            _tell = null; // it was about the page that closes
            bool drives = next == Shown.Driving;
            _menu.Show(next == Shown.Menu);
            _new.Show(next == Shown.NewGame);
            _settings.Show(next == Shown.Settings);
            _pause.Show(next == Shown.Pause);
            if (next == Shown.Map && before != Shown.Map) _mapPage.Begin();
            _mapPage.Show(next == Shown.Map);
            _setupPage.Show(next == Shown.Setup);
            _receiptPage.Show(next == Shown.Receipt);
            if (_garagePage != null) _garagePage.Show(next == Shown.Workshop);
            _drive.Whole = next == Shown.Places;
            _drive.Open = drives || _drive.Whole;
            _places.Show(next == Shown.Places);
            input.Asleep = !drives && next != Shown.Map; // the keys of the map work on it as well
            if (!drives) input.LetGo(); // time stops with the last command still in the truck
            Time.timeScale = drives ? 1f : 0f;

            bool menu = next == Shown.Menu || next == Shown.NewGame || next == Shown.Workshop || ((next == Shown.Settings || next == Shown.Places) && _back == Shown.Menu), was = before == Shown.Menu || before == Shown.NewGame || before == Shown.Workshop || ((before == Shown.Settings || before == Shown.Places) && _back == Shown.Menu);
            if (next != Shown.Workshop) _menuCamera.Usual();
            if (menu && !was) _menuCamera.Begin();
            if (!menu && was) _menuCamera.End(drives && !Options.Is(Option.LessMovement));
            _follow.enabled = drives;
            if (drives) _game.Driven();
            _arrange = true;
        }

        private void DriveOn()
        {
            if (_now == Shown.Receipt) run.Delivery.Dismiss();
            Go(Shown.Driving);
        }

        private void OpenSettings(Shown from)
        {
            _back = from;
            Go(Shown.Settings);
        }

        private void LeaveSettings()
        {
            // The garage was switched on or off, and the truck is not the one it should be. While driving that waits for the next start.
            string why = null;
            if (_back == Shown.Menu && garage != null && garage.Stale)
            {
                why = garage.Renew();
                if (why == null) { BuildAgain(); return; }
            }
            Go(_back);
            if (why != null) Tell(why);
        }

        private void Places(int choice)
        {
            if (choice == 1) { Go(Shown.Places); return; }
            System.Array.Clear(_drive.Moves, 0, _drive.Moves.Length);
            _drive.Keep();
            _arrange = true;
        }

        private void LeavePlaces(bool keep)
        {
            if (keep) _drive.Keep();
            _drive.Arrange(); // from what is kept
            Go(Shown.Settings);
        }

        private void OpenGarage()
        {
            string why = null;
            if (garage.Stale)
            {
                why = garage.Renew();
                if (why == null) { _garageAgain = true; BuildAgain(); return; }
            }
            Go(Shown.Workshop);
            if (why != null) _garagePage.Say(why);
        }

        private void FitParts()
        {
            string why = garage.Fit(_garagePage.Wish);
            if (why != null) { _garagePage.Say(why); return; }
            _garageAgain = true;
            BuildAgain();
        }

        /// <summary>The whole place anew, from what was just saved.</summary>
        private void BuildAgain()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void Leave()
        {
            save.SaveNow();
            Quit();
        }

        private void StartOver()
        {
            string problem = save.StartOver();
            if (problem != null)
            {
                Go(Shown.Menu);
                Debug.LogWarning("No new game: " + problem);
                Tell(Texts.CannotStart);
                return;
            }
            _straightOn = true;
            BuildAgain();
        }

        private string Refuse(Option option, int choice)
        {
            if (option == Option.Trailer && choice == 0 && run.OnTrailer) return Texts.TrailerFull;
            bool large = guide.land.IsLarge;
            // Its cargo would lie on the truck the next time the other map is opened.
            if (option == Option.Trailer && choice == 0 && Options.Is(Option.Trailer) && save.CargoOnTrailerElsewhere()) return Texts.TrailerFullThere;
            // There is no forest all at once there, and the squares of the land have no heights for tyres that give way: each would be a ray.
            if (choice != 0 && large && (option == Option.NewForest || option == Option.NewTyres)) return Texts.OnUsualMap;
            if (option == Option.LargeMap && choice != 0 && !large && Options.Is(Option.NewTyres)) return Texts.NotWithTyres;
            if (option != Option.LargeMap || choice == Options.Get(option)) return null;
            string problem = save.Leave(); // before the other map begins
            if (problem == null) return null;
            Debug.LogWarning("The map stays: " + problem);
            return Texts.MapStays;
        }

        /// <summary>The back button, when no old page was open that it closed.</summary>
        private void Back()
        {
            if (!On)
            {
                // Only while the old interface can be compared with this one.
                if (!NewInterface.CanChange) return;
                NewInterface.Use(true, true);
                Open(false);
                Go(Shown.Pause);
                return;
            }
            if (_now == Shown.Driving) Go(Shown.Pause);
            else if (_now == Shown.Pause) DriveOn();
            else if (_now == Shown.Settings) LeaveSettings();
            else if (_now == Shown.Places) LeavePlaces(false);
            else if (_now == Shown.NewGame || _now == Shown.Workshop) Go(Shown.Menu);
            else if (_now == Shown.Receipt) DriveOn();
            else if (_now == Shown.Menu && Application.isMobilePlatform) Leave(); // as other apps do on their first page
        }

        private void MapToggled()
        {
            if (map.Open)
            {
                if (_now == Shown.Map) return;
                if (_now != Shown.Setup) _back = _now;
                Go(Shown.Map);
            }
            else if (_now == Shown.Map && _mapPage.Asks)
            {
                _mapPage.Keep(); // back, asked whether a job shall be given up, means no
                map.Toggle();
            }
            else if (_now == Shown.Map) Go(_back);
        }

        // Behind the loading page: the phone draws everything once, and a truck that was just set down comes to rest.
        private void Load()
        {
            Go(Shown.Loading);
            _settled = 0f;
            var warm = _follow.GetComponent<WarmUp>();
            if (warm != null) warm.enabled = false; // its work goes on; only its own page is not drawn over this one
            if (loading == null) Loaded();
        }

        private void Loaded()
        {
            if (loading != null) loading.Close();
            loading = null;
            OptionsChanged();
            Go(_straightOn ? Shown.Driving : _garageAgain && _garagePage != null ? Shown.Workshop : Shown.Menu);
            _straightOn = _garageAgain = false;
        }

        private void Settle()
        {
            if (!WarmUp.Done || (guide.stream != null && !guide.stream.Whole))
            {
                loading.Say(Texts.LoadPictures);
                return;
            }
            if (!save.Restored || _straightOn)
            {
                loading.Say(Texts.LoadStand);
                Time.timeScale = SettleSpeed;
                _settled += Time.deltaTime;
                if (_settled < SettleLeast || (Mathf.Abs(truck.State.Speed) > Still && _settled < SettleMost)) return;
            }
            Loaded();
        }

        private void Update()
        {
            if (!On) return;
            if (_now == Shown.Loading) { Settle(); return; }
            // Opened and closed by a key or a button; here only what follows from it.
            if ((_now == Shown.Driving || _now == Shown.Pause) && setup.Open) { _back = _now; Go(Shown.Setup); }
            else if (_now == Shown.Setup && !setup.Open) Go(_back);
            if (_now != Shown.Driving) return;
            Delivery.Receipt slip = run.Delivery.Last;
            _over = slip == null ? 0f : _over + Time.deltaTime;
            if (slip != null && (!slip.Lost || _over > SeeTheFall)) Go(Shown.Receipt);
        }

        private void LateUpdate()
        {
            if (!On) return;
            if (_screen.Changed()) { _arrange = true; Steady(); }
            if (_arrange) Arrange();
            float seconds = Time.unscaledDeltaTime;
            foreach (Page page in _pages) page.Step(seconds);
            _aside.Wanted = _now == Shown.Receipt ? (1f - _receiptPage.Free) * 0.5f : 0f; // the truck in the middle of what is free
            _aside.Step(seconds);
            _drive.InCab = _follow.Now == View.Cab ? _follow.transform : null;
            _drive.Show(_top.LowerEdge);
            if (_tell != null && Time.unscaledTime > _tellUntil) _tell = null;
            _top.Show(_now == Shown.Loading || _now == Shown.Map || _now == Shown.Setup || _now == Shown.Receipt || _now == Shown.Workshop || _now == Shown.Places ? null : _tell ?? Notice.Now, TopLine.RateOn && (_now == Shown.Driving || _now == Shown.Menu));
        }

        private void Arrange()
        {
            _arrange = false;
            _drive.Arrange();
            foreach (Page page in _pages) if (page.Open) page.Arrange();
            if (_now == Shown.Workshop) _menuCamera.Between(_garagePage.Middle, _garagePage.Share);
            float width = _screen.Size.x, text = Options.TextScale;
            bool drives = _now == Shown.Driving;
            Rect room = drives ? _drive.NoticeRoom : new Rect(width * 0.5f - 20f, 14f, Mathf.Min(420f, width * 0.5f - 90f), 60f);
            _top.Arrange(room, drives ? _drive.RateAt : new Vector2(width - 14f, 14f), text);
        }

        private void Tell(string text)
        {
            _tell = text.Length > 0 ? text : null;
            _tellUntil = Time.unscaledTime + 5f;
        }

        private void OptionsChanged()
        {
            if (Options.WantsLargeMap != guide.land.IsLarge && _now == Shown.Settings)
            {
                // The other map starts at its menu, with its own progress.
                Time.timeScale = 1f;
                SceneManager.LoadScene(gameObject.scene.buildIndex);
                return;
            }
            _arrange = true;
            PhoneQuality.On = _now != Shown.Loading && Options.Is(Option.AutoResolution);
        }

        // Fingers that were on the glass are gone, and nobody says so.
        private void OnApplicationFocus(bool focused)
        {
            if (!On || focused) return;
            _drive.LetGo();
            input.LetGo();
        }

        private void OnApplicationPause(bool paused)
        {
            if (On && paused && _now == Shown.Driving) Go(Shown.Pause);
        }
    }
}
