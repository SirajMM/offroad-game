using System;
using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// The workshop: ready-made settings and how far each spring is pressed at the left, every single setting at the right with what it
    /// changes. Numbers come from the simulation; how far a setting goes too.
    /// </summary>
    public class SetupPage : Page
    {
        private static readonly int Values = Texts.SetupNames.Length;
        private static readonly float[] Steps = { 10f, 20f, 100f, 100f, 100f, 100f }; // parts of one that a value moves in: 0.1 bar, 0.05 Hz, 1 cm, 1 %
        private const float Pressed = 0.8f; // of the way of a spring; beyond it, it is close to its stop

        private class Row
        {
            public TMP_Text Name, Note, Value;
            public Slide Slide;
            public Image Line;
        }

        private readonly TruckSetup _setup;
        private readonly Press _back;
        private readonly Image _arrow, _side;
        private readonly TMP_Text _title, _state, _springs;
        private readonly Press[] _ready;
        private readonly TMP_Text[] _readyWords;
        private readonly ScrollList _list;
        private readonly Row[] _rows; // the settings, then the load
        private readonly Image[] _tracks, _fills;
        private readonly float[] _shown;
        private readonly Rigidbody _body;
        private float _barHigh;

        public event Action Back;

        public SetupPage(ScreenArea screen, TruckSetup setup) : base(screen, "Setup", 30)
        {
            _setup = setup;
            _body = setup.truck.GetComponent<Rigidbody>();
            Image dim = Ui.Draw(Whole, Shape.Fill, Look.Shut, "Dim");
            dim.raycastTarget = true;
            _back = Press.Make(Inside, "Back", PressLook.Plate);
            _arrow = Ui.Draw(_back.transform, Shape.Back, Look.Text);
            _back.Marks(_arrow);
            _back.Pressed += () => Back?.Invoke();
            _title = Ui.Head(Inside, Texts.SetUpTruck, Look.Title, Look.Text);
            _state = Ui.Fitting(Ui.Write(Inside, "", Look.Body, Look.Quiet, TextAlignmentOptions.Right));
            _side = Ui.Draw(Inside, Shape.Fill, Look.Border, "Side");

            SuspensionPreset[] all = SuspensionPreset.All;
            _ready = new Press[all.Length];
            _readyWords = new TMP_Text[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                SuspensionPreset preset = all[i];
                _ready[i] = Press.Make(Inside, preset.Name, PressLook.Plate);
                _readyWords[i] = Ui.Fitting(Ui.Head(_ready[i].transform, preset.Name.ToUpperInvariant(), 15f, Look.Text, TextAlignmentOptions.Capline));
                _ready[i].Marks(_readyWords[i]);
                _ready[i].Pressed += () => { _setup.Use(preset); Fill(); };
            }
            _springs = Ui.Fitting(Ui.Head(Inside, Texts.SpringsInUse, 11f, Look.Quiet));
            int wheels = setup.truck.WheelCount;
            _tracks = new Image[wheels];
            _fills = new Image[wheels];
            _shown = new float[wheels];
            for (int i = 0; i < wheels; i++)
            {
                _tracks[i] = Ui.Draw(Inside, Shape.Fill, Look.Track, "Spring");
                _fills[i] = Ui.Draw(Inside, Shape.Fill, Look.Good, "Spring in use");
            }

            _list = new ScrollList(Inside, "Settings");
            _rows = new Row[Values + 1];
            for (int i = 0; i < _rows.Length; i++)
            {
                int row = i;
                bool load = i == Values;
                string name = load ? Texts.Logs : Texts.SetupNames[i];
                var r = _rows[i] = new Row { Name = Ui.Fitting(Ui.Write(_list.Inside, name, 16f, Look.Text)), Slide = Slide.Make(_list.Inside, name), Line = Ui.Draw(_list.Inside, Shape.Fill, Look.Border, "Line") };
                r.Note = Ui.Write(_list.Inside, load ? "" : Texts.SetupNotes[i], Look.Small, Look.Quiet, TextAlignmentOptions.TopLeft);
                r.Note.textWrappingMode = TextWrappingModes.Normal;
                r.Value = Ui.Fitting(Ui.Head(_list.Inside, "", Look.Word, Look.Text, TextAlignmentOptions.CaplineRight));
                r.Value.characterSpacing = 2f;
                if (load) r.Slide.Turned += Load;
                else r.Slide.Turned += share => Turn(row, share);
            }
        }

        // For the tests.
        public ScrollList List => _list;
        public Slide SlideOf(SetupValue value) => _rows[(int)value].Slide;
        public Slide LogSlide => _rows[Values].Slide;
        public string NoteOf(SetupValue value) => _rows[(int)value].Note.text;
        public string State => _state.text;

        private void Turn(int row, float share)
        {
            var value = (SetupValue)row;
            (float least, float most) = TruckSetup.Limits(value);
            float to = Mathf.Round(Mathf.Lerp(least, most, share) * Steps[row]) / Steps[row];
            if (to == _setup.Get(value)) return;
            _setup.Turn(value, to);
            Write();
        }

        private void Load(float share)
        {
            int logs = Mathf.RoundToInt(share * _setup.logs.Length);
            if (logs == _setup.Logs) return;
            _setup.SetLogs(logs);
            Write();
        }

        /// <summary>The preset this began from, when nothing was changed since.</summary>
        private bool ReadyMade(SuspensionPreset preset)
        {
            for (int i = 0; i < Values; i++) if (Mathf.Abs(_setup.Get((SetupValue)i) - Of(preset, (SetupValue)i)) > 0.0005f) return false;
            return true;
        }

        private static float Of(SuspensionPreset preset, SetupValue value)
        {
            SuspensionConfig s = preset.Suspension;
            switch (value)
            {
                case SetupValue.Pressure: return preset.Pressure;
                case SetupValue.Springs: return s.Frequency;
                case SetupValue.Travel: return s.Travel;
                case SetupValue.DampingUp: return s.BumpDamping;
                case SetupValue.DampingDown: return s.ReboundDamping;
                default: return s.AntiRoll;
            }
        }

        protected override void Fill()
        {
            for (int i = 0; i < _shown.Length; i++) _shown[i] = -1f;
            Write();
            Arrange(); // notes may need another line now
        }

        private void Write()
        {
            SuspensionPreset from = SuspensionPreset.All[Mathf.Clamp(_setup.Preset, 0, SuspensionPreset.All.Length - 1)];
            bool ready = ReadyMade(from);
            for (int i = 0; i < _ready.Length; i++) _ready[i].Lit = ready && SuspensionPreset.All[i] == from;
            _state.text = Say.With(ready ? Texts.ReadyMade : Texts.YourOwn, from.Name);
            for (int i = 0; i < Values; i++)
            {
                var value = (SetupValue)i;
                (float least, float most) = TruckSetup.Limits(value);
                float now = _setup.Get(value);
                Row row = _rows[i];
                row.Value.text = Say.With(Texts.SetupUnits[i], value == SetupValue.Pressure || value == SetupValue.Springs ? now : now * 100f);
                row.Slide.Show(Mathf.InverseLerp(least, most, now), Mathf.InverseLerp(least, most, Of(from, value)));
            }
            _rows[(int)SetupValue.Pressure].Note.text = Say.With(Texts.SetupNotes[(int)SetupValue.Pressure], Say.Percent(1f - Sinks()));
            _rows[(int)SetupValue.Springs].Note.text = Say.With(Texts.SetupNotes[(int)SetupValue.Springs], Say.Centimetres(Settles()));

            Row load = _rows[Values];
            Cargo cargo = _setup.Carrying;
            load.Slide.gameObject.SetActive(cargo == null);
            load.Name.text = cargo != null ? Texts.Cargo : Texts.Logs;
            load.Note.text = cargo != null ? Texts.CargoNote : Say.With(Texts.LogsNote, _setup.Logs, _setup.logs.Length);
            load.Value.text = cargo != null ? Say.Load(cargo) : Say.Tonnes(_setup.Logs * _setup.logMass);
            if (cargo == null) load.Slide.Show(_setup.Logs / (float)_setup.logs.Length, -1f);
        }

        /// <summary>How deep a wheel sinks into soft ground, as a share of what it does at road pressure.</summary>
        private float Sinks()
        {
            TyreConfig tyre = _setup.truck.tyre, road = tyre.Copy();
            road.Pressure = TyreConfig.RoadPressure;
            var soft = new Surface(1f, 1f, 0f, 0.01f); // so little that the size of the wheel does not matter
            return TyreModel.MostSink(tyre, soft) / TyreModel.MostSink(road, soft);
        }

        /// <summary>How far the springs give under the truck as heavy as it is now, m, standing level.</summary>
        private float Settles()
        {
            SuspensionConfig s = _setup.truck.suspension;
            return Mathf.Min(s.Travel, Mathx.Gravity * _body.mass / SuspensionModel.SpringRate(s, _setup.truck.designMass));
        }

        protected override void Tick()
        {
            for (int i = 0; i < _fills.Length; i++)
            {
                float used = Mathf.Clamp01(_setup.truck.WheelState(i).Compression);
                if (Mathf.Abs(used - _shown[i]) < 0.002f) continue;
                _shown[i] = used;
                _fills[i].color = used > Pressed ? Look.Danger : Look.Good;
                RectTransform track = _tracks[i].rectTransform;
                Ui.At(_fills[i], track.anchoredPosition.x, -track.anchoredPosition.y + _barHigh * (1f - used), track.sizeDelta.x, _barHigh * used);
            }
        }

        public override void Arrange()
        {
            float text = Options.TextScale, words = Mathf.Min(text, 1.15f), edge = Area.IsTablet ? 40f : 24f, side = (Area.IsTablet ? 210f : 160f) * words, y = edge * 0.75f, width = Area.Size.x, high = Area.Size.y;
            Ui.At(_back.Rect, edge, y, 48f, 48f);
            Ui.At(_arrow, 12f, 12f, 24f, 24f);
            _title.fontSize = Look.Title;
            float title = _title.GetPreferredValues(_title.text).x + 4f;
            Ui.At(_title, edge + 62f, y, title, 48f);
            Ui.Size(_state, Look.Body * text);
            Ui.At(_state, edge + 62f + title + 16f, y, width - edge * 2f - 62f - title - 16f, 48f);
            y += 62f;
            float top = y, gap = Area.IsTablet ? 8f : 5f, bottom = high - (Area.IsTablet ? edge : 14f);
            for (int i = 0; i < _ready.Length; i++, y += 48f + gap)
            {
                Ui.At(_ready[i].Rect, edge, y, side, 48f);
                Ui.Size(_readyWords[i], 15f * words);
                Ui.At(_readyWords[i], 6f, 0f, side - 12f, 48f);
            }

            // Two wheels of an axle stand close together, the front axle at the left.
            float line = 15f * words;
            y += Area.IsTablet ? 16f : 3f;
            Ui.Size(_springs, 11f * text);
            Ui.At(_springs, edge, y, side, line);
            y += line + 3f;
            _barHigh = Mathf.Min(Area.IsTablet ? 90f : 60f, bottom - y);
            int axles = Mathf.Max(1, _tracks.Length / 2);
            float axle = (side + 12f) / axles, bar = (axle - 12f - 3f) * 0.5f;
            for (int i = 0; i < _tracks.Length; i++)
            {
                Ui.At(_tracks[i], edge + i / 2 * axle + i % 2 * (bar + 3f), y, bar, _barHigh);
                _shown[i] = -1f;
            }

            float x = edge + side + 20f, inside = width - edge - x;
            Ui.At(_side, x - 10f, top, 1f, bottom - top);
            float room = inside - ScrollList.Side - 4f, value = 84f * words, name = Mathf.Min(270f * Mathf.Lerp(1f, text, 0.6f), room * 0.46f), slide = room - name - value - 20f;
            y = 0f;
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                bool cargo = i == Values && _setup.Carrying != null;
                float first = 21f * text;
                Ui.Size(row.Name, 16f * text);
                row.Note.fontSize = Look.Small * text;
                float note = row.Note.GetPreferredValues(row.Note.text, name - 4f, 0f).y, each = Mathf.Max(56f, first + note + 12f);
                Ui.At(row.Name, 4f, y + 4f, name - 4f, first);
                Ui.At(row.Note, 4f, y + 4f + first, name - 4f, note);
                Ui.Size(row.Value, (cargo ? 15f : Look.Word) * words);
                if (cargo) Ui.At(row.Value, name + 10f, y, room - name - 10f, each - 1f);
                else Ui.At(row.Value, room - value, y, value, each - 1f);
                row.Slide.Arrange(name + 10f, y + (each - 50f) * 0.5f, slide, 48f);
                Ui.At(row.Line, 0f, y + each - 1f, room, 1f);
                y += each;
            }
            _list.Arrange(x, top, inside, bottom - top, y);
        }
    }
}
