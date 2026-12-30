using System;
using UnityEngine;

namespace Offroad
{
    /// <summary>The main menu, at the left of the player's own truck.</summary>
    public class MenuPage : Page
    {
        private readonly GameState _game;
        private readonly Wordmark _name;
        private readonly Entry _continue, _begin, _new, _garage, _settings, _quit;
        private readonly Shade _side, _low;

        public event Action DriveOn, StartOver, Garage, Settings, Quit;
        /// <summary>Whether there is a garage to go to. On trial, so only with its setting on.</summary>
        public Func<bool> HasGarage;

        public MenuPage(ScreenArea screen, GameState game) : base(screen, "Main menu", 20)
        {
            _game = game;
            Color dark = Look.Ground;
            dark.a = 0.94f;
            _side = Shade.Make(Whole, dark, new Vector2(0.12f, 0f), new Vector2(0.68f, 0f));
            dark.a = 0.5f;
            _low = Shade.Make(Whole, dark, Vector2.zero, new Vector2(0f, 0.3f));
            _name = new Wordmark(Inside);
            _continue = new Entry(Inside, Shape.Play, Texts.Continue, true, "", "");
            _begin = new Entry(Inside, Shape.Play, Texts.NewGame, true, Texts.StartNote);
            _new = new Entry(Inside, Shape.Flag, Texts.NewGame, false, Texts.NewGameNote);
            _garage = new Entry(Inside, Shape.Wrench, Texts.GarageTitle, false, Texts.GarageNote);
            _garage.Press.gameObject.SetActive(false);
            _garage.Press.Pressed += () => Garage?.Invoke();
            _settings = new Entry(Inside, Shape.Gear, Texts.Settings, false, Texts.SettingsNote);
            _quit = new Entry(Inside, Shape.Leave, Texts.Quit, false, Texts.QuitNote);
            _continue.Press.Pressed += () => DriveOn?.Invoke();
            _begin.Press.Pressed += () => DriveOn?.Invoke();
            _new.Press.Pressed += () => StartOver?.Invoke();
            _settings.Press.Pressed += () => Settings?.Invoke();
            _quit.Press.Pressed += () => Quit?.Invoke();
        }

        protected override void Fill()
        {
            bool goOn = _game.HasProgress;
            _continue.Press.gameObject.SetActive(goOn);
            _new.Press.gameObject.SetActive(goOn);
            _begin.Press.gameObject.SetActive(!goOn);
            _garage.Press.gameObject.SetActive(HasGarage != null && HasGarage());
            _continue.Note(0, _game.JobLine);
            _continue.Note(1, _game.Place + "  ·  " + Say.Money(_game.Money));
            _quit.Note(0, _game.Saving ? Texts.QuitNote : Texts.QuitUnsaved);
            Arrange();
        }

        public override void Arrange()
        {
            float text = Options.TextScale, x = Area.IsTablet ? 56f : 32f, wide = Mathf.Min(272f * Mathf.Lerp(1f, text, 0.6f), Area.Size.x * 0.46f), high = Area.Size.y;
            bool goOn = _game.HasProgress, garage = _garage.Press.gameObject.activeSelf;
            Entry main = goOn ? _continue : _begin;
            // One more entry with large letters is more than a phone is high; then the least needed lines go.
            bool tight = garage && text > 1.01f && !Area.IsTablet;
            _new.Note(0, tight ? "" : Texts.NewGameNote);
            _garage.Note(0, tight ? "" : Texts.GarageNote);
            _settings.Note(0, tight ? "" : Texts.SettingsNote);
            float all = 78f + 18f + main.High(text) + 8f + (goOn ? _new.High(text) : 0f) + (garage ? _garage.High(text) : 0f) + _settings.High(text) + _quit.High(text), y = Area.IsTablet ? high * 0.2f : Mathf.Max(10f, (high - all) * 0.45f);
            y = _name.Arrange(x + 2f, y, wide + 60f) + 18f;
            y = main.Arrange(x, y, wide, text) + 8f;
            if (goOn) y = _new.Arrange(x, y, wide, text);
            if (garage) y = _garage.Arrange(x, y, wide, text);
            y = _settings.Arrange(x, y, wide, text);
            _quit.Arrange(x, y, wide, text);
        }
    }
}
