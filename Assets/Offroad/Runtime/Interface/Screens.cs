using System;
using Offroad.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>What the player has in front of them.</summary>
    public enum Shown { Nothing, Loading, Menu, NewGame, Settings, Pause, Driving, Map, Setup }

    /// <summary>
    /// The new interface as a whole: which page is open, whether time runs, and what each button does. It is the only part that knows
    /// all pages; they raise events. Map, truck setup and receipt are still the pages of the prototype, opened from here.
    /// </summary>
    [DefaultExecutionOrder(150)] // starts after the saved game was given back
    public class Screens : MonoBehaviour
    {
        // A truck that has just been set down falls and swings. Behind the loading page this is over sooner; the steps are the same.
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
        [NonSerialized] public LoadingPage loading;

        /// <summary>A new game was asked for: after loading the player is in the truck and not in the menu.</summary>
        private static bool _straightOn;

        private ScreenArea _screen;
        private GameObject _root;
        private GameState _game;
        private MenuPage _menu;
        private NewGamePage _new;
        private SettingsPage _settings;
        private PausePage _pause;
        private DrivingDisplay _drive;
        private TopLine _top;
        private MenuCamera _menuCamera;
        private TruckCamera _follow;
        private Shown _now = Shown.Nothing, _back = Shown.Pause;
        private string _tell;
        private float _tellUntil, _settled;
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
            if (!On) return;
            Options.Changed -= OptionsChanged;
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
            _game = new GameState(run, save);
            _drive = new DrivingDisplay(_screen, input, map, guide);
            _menu = new MenuPage(_screen, _game);
            _pause = new PausePage(_screen, _game);
            _new = new NewGamePage(_screen, _game);
            _settings = new SettingsPage(_screen);
            _screen.Add("Top line", 80, out RectTransform top);
            _top = new TopLine(top);
            Camera view = UnityEngine.Camera.main;
            _follow = view.GetComponent<TruckCamera>();
            _menuCamera = view.GetComponent<MenuCamera>();
            if (_menuCamera == null) _menuCamera = MenuCamera.Add(view, truck.transform);

            _menu.DriveOn += DriveOn;
            _menu.StartOver += () => Go(Shown.NewGame);
            _menu.Settings += () => OpenSettings(Shown.Menu);
            _menu.Quit += Leave;
            _new.Keep += () => Go(Shown.Menu);
            _new.Start += StartOver;
            _settings.Back += () => Go(_back);
            _settings.OldInterface += UseOld;
            _pause.DriveOn += DriveOn;
            _pause.Map += map.Toggle;
            _pause.Setup += setup.Toggle;
            _pause.Settings += () => OpenSettings(Shown.Pause);
            _pause.Leave += () => { save.SaveNow(); Go(Shown.Menu); };
            _drive.Pause += () => Go(Shown.Pause);
            _drive.Map += map.Toggle;
            _drive.Jobs += map.OpenJobs;
            _drive.Tell += Tell;
            map.Toggled += MapToggled;
            Options.Changed += OptionsChanged;

            oldControls.enabled = false;
            input.Controls = _drive.Controls;
            receipt.OnlyReceipt = true;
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
            Options.Changed -= OptionsChanged;
            Destroy(_root);
            _root = null;
            if (_menuCamera != null) _menuCamera.End(false);
            if (_follow != null) _follow.enabled = true;
            if (loading != null) loading.Close();
            Notice.ShownElsewhere = false;
            PhoneQuality.On = true;
            Pad.Covered = 0f;
            input.Asleep = false;
            input.Controls = oldControls;
            receipt.OnlyReceipt = false;
            oldControls.enabled = receipt.enabled = map.enabled = setup.enabled = true;
            if (!map.Open) Time.timeScale = 1f;
            _now = Shown.Nothing;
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
            bool drives = next == Shown.Driving, old = next == Shown.Map || next == Shown.Setup;
            _menu.Show(next == Shown.Menu);
            _new.Show(next == Shown.NewGame);
            _settings.Show(next == Shown.Settings);
            _pause.Show(next == Shown.Pause);
            _drive.Open = drives || (next == Shown.Setup && _back == Shown.Driving);
            _drive.Quiet = next == Shown.Setup;
            input.Asleep = !drives && !old;
            if (!drives) input.LetGo(); // the map stops time with the last command still in the truck
            // The map stops time by itself.
            if (next != Shown.Map) Time.timeScale = drives || (next == Shown.Setup && _back == Shown.Driving) ? 1f : 0f;
            map.enabled = next == Shown.Map;
            setup.enabled = next == Shown.Setup;
            if (next != Shown.Setup) Pad.Covered = 0f;

            bool menu = next == Shown.Menu || next == Shown.NewGame || (next == Shown.Settings && _back == Shown.Menu), was = before == Shown.Menu || before == Shown.NewGame || (before == Shown.Settings && _back == Shown.Menu);
            if (menu && !was) _menuCamera.Begin();
            if (!menu && was) _menuCamera.End(drives && !Options.Is(Option.LessMovement));
            _follow.enabled = drives || old;
            if (drives) _game.Driven();
            _arrange = true;
        }

        private void DriveOn() => Go(Shown.Driving);

        private void OpenSettings(Shown from)
        {
            _back = from;
            Go(Shown.Settings);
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
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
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
            else if (_now == Shown.Settings) Go(_back);
            else if (_now == Shown.NewGame) Go(Shown.Menu);
            else if (_now == Shown.Menu && Application.isMobilePlatform) Leave(); // as other apps do on their first page
        }

        private void MapToggled()
        {
            if (map.Open)
            {
                if (_now != Shown.Map) _back = _now == Shown.Setup ? _back : _now;
                Go(Shown.Map);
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
            Go(_straightOn ? Shown.Driving : Shown.Menu);
            _straightOn = false;
        }

        private void Settle()
        {
            if (!WarmUp.Done)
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
            // The keys of the old pages work as before; here only what follows from them.
            if (_now == Shown.Driving && setup.Open) { _back = Shown.Driving; Go(Shown.Setup); }
            else if (_now == Shown.Pause && setup.Open) { _back = Shown.Pause; Go(Shown.Setup); }
            else if (_now == Shown.Setup && !setup.Open) Go(_back);
            bool slip = _now == Shown.Driving && run.Delivery.Last != null;
            if (receipt.enabled != slip) receipt.enabled = slip;
        }

        private void LateUpdate()
        {
            if (!On) return;
            if (_screen.Changed()) _arrange = true;
            if (_arrange) Arrange();
            float seconds = Time.unscaledDeltaTime;
            _menu.Step(seconds);
            _new.Step(seconds);
            _settings.Step(seconds);
            _pause.Step(seconds);
            _drive.Show(_top.LowerEdge);
            if (_tell != null && Time.unscaledTime > _tellUntil) _tell = null;
            _top.Show(_now == Shown.Loading || _now == Shown.Map || _now == Shown.Setup ? null : _tell ?? Notice.Now, TopLine.RateOn && (_now == Shown.Driving || _now == Shown.Menu));
        }

        private void Arrange()
        {
            _arrange = false;
            _drive.Arrange();
            foreach (Page page in new Page[] { _menu, _new, _settings, _pause }) if (page.Open) page.Arrange();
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
