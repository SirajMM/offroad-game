using System;
using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>The game stands still: what there is to do at the left, the job under way at the right.</summary>
    public class PausePage : Page
    {
        private readonly GameState _game;
        private readonly TMP_Text _title, _place, _job, _way, _whole, _wholeWord, _time, _timeWord, _pay, _payWord, _note;
        private readonly Image _line, _plate, _box, _clock, _road, _coin, _rule;
        private readonly Entry _drive, _map, _setup, _settings, _leave;

        public event Action DriveOn, Map, Setup, Settings, Leave;

        public PausePage(ScreenArea screen, GameState game) : base(screen, "Pause", 20)
        {
            _game = game;
            Image dim = Ui.Draw(Whole, Shape.Fill, new Color(Look.Dim.r, Look.Dim.g, Look.Dim.b, 0.62f), "Dim");
            dim.raycastTarget = true;
            Shade.Make(Whole, new Color(Look.Ground.r, Look.Ground.g, Look.Ground.b, 0.88f), new Vector2(0.14f, 0f), new Vector2(0.66f, 0f));
            _line = Ui.Draw(Inside, Shape.Fill, Look.Signal, "Line");
            _title = Ui.Head(Inside, Texts.Paused, Look.Title, Look.Text);
            _place = Ui.Write(Inside, "", Look.Body, Look.Quiet);
            _drive = new Entry(Inside, Shape.Play, Texts.DriveOn, true);
            _map = new Entry(Inside, Shape.Map, Texts.MapAndJobs, false);
            _setup = new Entry(Inside, Shape.Wrench, Texts.SetUpTruck, false);
            _settings = new Entry(Inside, Shape.Gear, Texts.Settings, false);
            _leave = new Entry(Inside, Shape.Leave, Texts.Leave, false);
            _drive.Press.Pressed += () => DriveOn?.Invoke();
            _map.Press.Pressed += () => Map?.Invoke();
            _setup.Press.Pressed += () => Setup?.Invoke();
            _settings.Press.Pressed += () => Settings?.Invoke();
            _leave.Press.Pressed += () => Leave?.Invoke();

            _plate = Ui.Plate(Inside, Look.Panel, "Job");
            Transform on = _plate.transform;
            _job = Ui.Fitting(Ui.Head(on, "", 20f, Look.Text));
            _road = Ui.Draw(on, Shape.Road, Look.Quiet);
            _way = Ui.Fitting(Ui.Write(on, "", Look.Body, Look.Quiet));
            _rule = Ui.Draw(on, Shape.Fill, Look.Border, "Rule");
            _box = Ui.Draw(on, Shape.Box, Look.Quiet);
            _whole = Ui.Head(on, "", 22f, Look.Text);
            _wholeWord = Ui.Fitting(Ui.Head(on, Texts.CargoWhole, 11f, Look.Quiet));
            _clock = Ui.Draw(on, Shape.Clock, Look.Quiet);
            _time = Ui.Head(on, "", 22f, Look.Text);
            _timeWord = Ui.Fitting(Ui.Head(on, Texts.TimeLeft, 11f, Look.Quiet));
            _coin = Ui.Draw(on, Shape.Flag, Look.Signal);
            _pay = Ui.Head(on, "", 22f, Look.Signal);
            _payWord = Ui.Fitting(Ui.Head(on, "", 11f, Look.Quiet));
            _note = Ui.Write(on, Texts.NoJobNote, Look.Body, Look.Quiet, TextAlignmentOptions.TopLeft);
            _note.textWrappingMode = TextWrappingModes.Normal;
        }

        protected override void Fill()
        {
            _place.text = _game.Place + "  ·  " + string.Format(Texts.Money, _game.Money);
            Delivery now = _game.Delivery;
            Job job = now.Job;
            _job.text = job != null ? job.Name : Texts.NoJob;
            foreach (Graphic g in new Graphic[] { _road, _way, _box, _whole, _wholeWord, _clock, _time, _timeWord, _coin, _pay, _payWord }) g.gameObject.SetActive(job != null);
            _note.gameObject.SetActive(job == null);
            if (job != null)
            {
                _way.text = string.Format(Texts.FromTo, job.From.Name, job.To.Name);
                _whole.text = now.HasCargo ? string.Format(Texts.Percent, Mathf.FloorToInt(now.State.Condition * 100f + 0.01f)) : "–";
                _wholeWord.text = now.HasCargo ? Texts.CargoWhole : Texts.StillToLoad;
                int left = now.HasCargo ? Mathf.Max(0, (int)now.TimeLeft) : Mathf.RoundToInt(job.Par);
                _time.text = left > 0 ? string.Format(Texts.Time, left / 60, left % 60) : Texts.Late;
                _pay.text = string.Format(Texts.Money, job.Pay);
                _payWord.text = string.Format(Texts.Pay, job.Bonus);
            }
            Arrange();
        }

        public override void Arrange()
        {
            float text = Options.TextScale, x = Area.IsTablet ? 56f : 32f, width = Area.Size.x, high = Area.Size.y, wide = Mathf.Min(280f * Mathf.Lerp(1f, text, 0.8f), width * 0.44f);
            Entry[] entries = { _drive, _map, _setup, _settings, _leave };
            float all = 12f + 36f + 22f * text + 14f + 6f;
            foreach (Entry entry in entries) all += entry.High(text);
            float y = Mathf.Max(8f, (high - all) * 0.45f);
            Ui.At(_line, x + 2f, y, 36f, 3f);
            _title.fontSize = Look.Title;
            Ui.At(_title, x + 1f, y + 12f, wide, 36f);
            _place.fontSize = Look.Body * text;
            Ui.At(_place, x + 2f, y + 48f, width * 0.5f, 22f * text);
            y += 12f + 36f + 22f * text + 14f;
            for (int i = 0; i < entries.Length; i++) y = entries[i].Arrange(x, y, wide, text) + (i == 0 ? 6f : 0f);

            bool job = _way.gameObject.activeSelf;
            float left = Mathf.Max(x + wide + 40f, width - 420f * Mathf.Lerp(1f, text, 0.5f) - x), panel = width - x - left, inside = panel - 40f, row = 46f * Mathf.Lerp(1f, text, 0.8f);
            y = 18f;
            Ui.Size(_job, 20f * Mathf.Min(text, 1.15f));
            Ui.At(_job, 20f, y, inside, 28f);
            y += 34f;
            if (!job)
            {
                _note.fontSize = Look.Body * text;
                float need = _note.GetPreferredValues(Texts.NoJobNote, inside, 0f).y;
                Ui.At(_note, 20f, y, inside, need);
                Ui.At(_rule, 20f, y - 4f, inside, 0f);
                Place(left, panel, y + need + 20f);
                return;
            }
            Ui.Size(_way, Look.Body * text);
            Ui.At(_road, 20f, y, 20f, 20f);
            Ui.At(_way, 48f, y - 1f, inside - 28f, 22f);
            y += 34f;
            Ui.At(_rule, 20f, y, inside, 1f);
            y += 14f;
            Value(_box, _whole, _wholeWord, y, inside, row, text);
            Value(_clock, _time, _timeWord, y + row, inside, row, text);
            Value(_coin, _pay, _payWord, y + row * 2f, inside, row, text);
            Place(left, panel, y + row * 3f + 8f);
        }

        private void Place(float left, float wide, float high) => Ui.At(_plate, left, Area.IsTablet ? Area.Size.y * 0.3f : Mathf.Max(10f, (Area.Size.y - high) * 0.5f), wide, high);

        private static void Value(Image icon, TMP_Text value, TMP_Text word, float y, float inside, float row, float text)
        {
            float size = Mathf.Min(text, 1.15f), column = 98f * size;
            Ui.At(icon, 20f, y + (row - 26f) * 0.5f, 26f, 26f);
            value.fontSize = 22f * size;
            Ui.Size(word, 11f * text);
            Ui.At(value, 58f, y, column, row);
            Ui.At(word, 58f + column, y, inside - 38f - column, row);
        }
    }
}
