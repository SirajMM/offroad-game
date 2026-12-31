using Offroad.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// The flat strip at the bottom: speed, engine, gear, what is switched on, and how each wheel stands. All of it as the last step
    /// of the simulation left it. What does not change stays on another canvas than what does.
    /// </summary>
    public class Dash
    {
        private const float High = 64f, Pad = 14f;
        // Turns of the engine near its limit, from where the bar warns. Share of the most it allows itself; by judgement.
        private const float NearLimit = 0.9f;
        private const float HarmWide = 48f;

        private readonly TruckController _truck;
        private readonly Image _plate, _wheelPlate;
        private readonly Image[] _lines = new Image[3];
        private readonly TMP_Text _unit, _speed, _gear, _mode;
        private readonly Image _track, _limit, _engine;
        private readonly Lamp _allWheel, _lock, _park;
        private readonly Wheels _wheels;
        private readonly Image _harm;
        private readonly TMP_Text _harmed;
        private readonly RectTransform[] _strip, _round; // all of the strip and of the wheels, on both canvases
        private Fader _stripSoft, _roundSoft;
        private bool _calm;
        private int _shownHarm = -1;
        private int _shownSpeed = -1;
        private string _shownGear;
        private GearMode _shownMode = (GearMode)(-1);
        private float _shownEngine = -1f;
        private bool _shownNear;

        /// <summary>A small light with a word, for something that is on or off.</summary>
        private class Lamp
        {
            private readonly Image _icon;
            private readonly TMP_Text _word;
            private readonly Color _on;
            private int _shown = -1;

            public Lamp(Transform parent, Shape shape, string word, Color on)
            {
                _on = on;
                _icon = Ui.Draw(parent, shape, Look.Quiet);
                _word = Ui.Head(parent, word, Look.Small, Look.Quiet, TextAlignmentOptions.Capline);
            }

            public void Arrange(float x, float y, float width, float text, bool words)
            {
                Ui.At(_icon, x + (width - 24f) * 0.5f, y + (words ? 10f : 20f), 24f, 24f);
                _icon.gameObject.SetActive(true);
                _word.gameObject.SetActive(words);
                _word.fontSize = 11f * text;
                Ui.At(_word, x - 4f, y + 38f, width + 8f, 16f);
            }

            public void Hide()
            {
                _icon.gameObject.SetActive(false);
                _word.gameObject.SetActive(false);
            }

            public void Show(bool on)
            {
                int now = on ? 1 : 0;
                if (_shown == now) return;
                _shown = now;
                Color off = Look.Quiet;
                off.a = 0.55f;
                _icon.color = on ? _on : off;
                _word.color = on ? _on : Look.Quiet;
            }
        }

        /// <summary>The wheels seen from above, the front to the right: how much of the weight each carries and how deep it has sunk.</summary>
        private class Wheels
        {
            private readonly TruckController _truck;
            private readonly RectTransform[] _fill;
            private readonly Image[] _fills, _edges;
            private readonly TMP_Text[] _sunk;
            private readonly TMP_Text _unit;
            private readonly int[] _shownSunk, _shownState;
            private readonly float[] _shownLoad;

            public Wheels(TruckController truck, Transform still, Transform moving)
            {
                _truck = truck;
                _unit = Ui.Write(still, Texts.Centimetres, 11f, Look.Quiet);
                int n = truck.WheelCount;
                _fill = new RectTransform[n];
                _fills = new Image[n];
                _edges = new Image[n];
                _sunk = new TMP_Text[n];
                _shownSunk = new int[n];
                _shownState = new int[n];
                _shownLoad = new float[n];
                for (int i = 0; i < n; i++)
                {
                    _fills[i] = Ui.Draw(moving, Shape.Fill, Look.Text, "Load");
                    _fill[i] = _fills[i].rectTransform;
                    _edges[i] = Ui.Draw(moving, Shape.Edge, Look.StrongBorder, "Wheel");
                    _sunk[i] = Ui.Head(moving, "", 12f, Look.Text);
                    _sunk[i].characterSpacing = 0f;
                    Ui.Reserve(_sunk[i], "000");
                }
            }

            public int Axles => _fill.Length / 2;
            private static float Column(float text) => 17f + 19f * text;
            public float Wide(float text) => Axles * Column(text) + 16f * text;
            public void Arrange(float x, float y, float text)
            {
                _unit.fontSize = 11f * text;
                Ui.At(_unit, x + Axles * Column(text) - 1f, y + 30f, 18f * text, 20f);
                for (int i = 0; i < _fill.Length; i++)
                {
                    // Index is axle * 2 + side; the first axle is the front one.
                    float left = x + (Axles - 1 - i / 2) * Column(text), top = y + i % 2 * 28f;
                    Ui.At(_edges[i], left, top, 13f, 24f);
                    Ui.At(_fills[i], left + 2f, top + 2f, 9f, 20f);
                    _fill[i].pivot = new Vector2(0f, 0f);
                    _fill[i].anchoredPosition = new Vector2(left + 2f, -(top + 22f));
                    _sunk[i].fontSize = 12f * text;
                    Ui.At(_sunk[i], left + 17f, top + 2f, 18f * text, 20f);
                    _shownSunk[i] = _shownState[i] = -1;
                    _shownLoad[i] = -1f;
                }
            }

            public void Show()
            {
                float all = 0f;
                for (int i = 0; i < _fill.Length; i++) all += _truck.WheelState(i).Load;
                for (int i = 0; i < _fill.Length; i++)
                {
                    ref readonly WheelState w = ref _truck.WheelState(i);
                    // Half full: it carries its even share. Full: twice that, or more.
                    float load = all > 1000f ? Mathf.Clamp01(w.Load / all * _fill.Length * 0.5f) : 0f;
                    if (Mathf.Abs(load - _shownLoad[i]) > 0.02f || (load == 0f && _shownLoad[i] != 0f))
                    {
                        _shownLoad[i] = load;
                        _fill[i].localScale = new Vector3(1f, load, 1f);
                    }
                    int sunk = Mathf.RoundToInt(w.Sink * 100f);
                    int state = w.Sink > WhatMatters.Deep ? 2 : WhatMatters.InTrouble(w) ? 1 : 0;
                    if (sunk != _shownSunk[i])
                    {
                        _shownSunk[i] = sunk;
                        _sunk[i].SetText("{0}", sunk);
                    }
                    if (state == _shownState[i]) continue;
                    _shownState[i] = state;
                    Color c = state == 2 ? Look.Danger : state == 1 ? Look.Signal : Look.Text;
                    _fills[i].color = c;
                    _edges[i].color = state == 0 ? Look.StrongBorder : c;
                    _sunk[i].color = state == 2 ? Look.Danger : sunk > 0 ? Look.Text : Look.Quiet;
                }
            }
        }

        public Dash(TruckController truck, Transform still, Transform moving)
        {
            _truck = truck;
            // Both plates below all that lies on them: in today's display the lamps can stand on the plate of the wheels, and the wheels on the one of the strip.
            RectTransform under = Ui.Child("Wheel plate", still);
            _strip = new[] { Ui.Child("Strip", still), Ui.Child("Strip values", moving) };
            _round = new[] { under, Ui.Child("Wheels", still), Ui.Child("Wheel values", moving) };
            _wheelPlate = Ui.Plate(_round[0], Look.Panel, "Wheels");
            (still, moving) = (_strip[0], _strip[1]);
            _plate = Ui.Plate(still, Look.Panel, "Dash");
            for (int i = 0; i < _lines.Length; i++) _lines[i] = Ui.Draw(still, Shape.Fill, Look.Border, "Line");
            _unit = Ui.Head(still, Texts.Km, 12f, Look.Quiet);
            _track = Ui.Draw(still, Shape.Fill, Look.Track, "Engine track");
            _limit = Ui.Draw(still, Shape.Fill, Look.Danger, "Engine limit");
            _allWheel = new Lamp(still, Shape.Axles, Texts.AllWheel, Look.Good);
            _lock = new Lamp(still, Shape.Lock, Texts.DiffLock, Look.Signal);
            _park = new Lamp(still, Shape.Park, Texts.ParkBrake, Look.Signal);
            _speed = Ui.Head(moving, "0", Look.Speed, Look.Text, TextAlignmentOptions.CaplineRight);
            _speed.characterSpacing = 0f;
            _engine = Ui.Draw(moving, Shape.Fill, Look.Signal, "Engine");
            _gear = Ui.Head(moving, "", Look.Gear, Look.Signal, TextAlignmentOptions.Capline);
            _gear.characterSpacing = 0f;
            _mode = Ui.Head(moving, "", 11f, Look.Quiet, TextAlignmentOptions.Capline);
            _wheels = new Wheels(truck, _round[1], _round[2]);
            _harm = Ui.Draw(moving, Shape.Warning, Look.Danger, "Harm");
            _harmed = Ui.Head(moving, "", 12f, Look.Danger, TextAlignmentOptions.Capline);
            _harmed.characterSpacing = 0f;
            Ui.Reserve(_harmed, "100 %");
            _harm.enabled = _harmed.enabled = false;
            Ui.Reserve(_speed, "0000");
            Ui.Reserve(_gear, "00");
            Ui.Reserve(_mode, Texts.Neutral);
        }

        public RectTransform Plate => _plate.rectTransform;
        public RectTransform WheelPlate => _wheelPlate.rectTransform;
        /// <summary>From the lower edge, points, up to where nothing of it stands.</summary>
        public float Top { get; private set; }

        // Widths of its parts, points.
        private const float SpeedWide = 66f;
        private static float UnitWide(float text) => 34f * text;
        private static float GearWide(float text) => 46f * Mathf.Min(text, 1.15f);
        private static float LampWide(float text, bool words) => words ? Mathf.Max(40f, 42f * text) : 32f;
        private static float First(float text) => Pad + SpeedWide + 6f + UnitWide(text) + Pad + GearWide(text) + 10f;
        private static float Lamps(float text, bool words) => LampWide(text, words) * 3f;
        private float WheelsWide(float text) => _wheels.Wide(text);

        /// <summary>The narrowest it can be: in two rows and without words at the lamps. The calm one is never wider and asks for the same, so that the buttons beside it are as large with either.</summary>
        public float Least(float text) => Mathf.Max(First(text), Lamps(text, false) + WheelsWide(text) + Pad * 3f);
        /// <summary>The calm strip: without lamps, because the switches themselves are lit, and with a sign once something is broken.</summary>
        public float Calm(float text) => First(text) + (Harmed ? HarmWide * text : 0f);
        /// <summary>The calm strip has a place for what is broken. Changed only right before it is arranged anew.</summary>
        public bool Harmed;
        /// <summary>All of it in one row.</summary>
        public float Usual(float text) => First(text) + Lamps(text, true) + WheelsWide(text) + Pad * 3f;

        /// <summary>How wide and high the plate is that takes what the strip has no room for. No width: there is room for all.</summary>
        public Vector2 Second(float room, float text)
        {
            if (WhatMatters.On) return new Vector2(WheelsWide(text) + Pad * 2f, High);
            if (Usual(text) <= room) return Vector2.zero;
            bool below = First(text) + Lamps(text, true) + Pad <= room, words = below || Lamps(text, true) + WheelsWide(text) + Pad * 3f <= room;
            return new Vector2((below ? 0f : Lamps(text, words) + Pad) + WheelsWide(text) + Pad * 2f, High);
        }

        /// <param name="middle">Where its middle should be, and how much room there is on both sides together.</param>
        /// <param name="second">Upper left corner for what the strip has no room for; null puts that right above it.</param>
        public void Arrange(float middle, float room, float bottom, float text, Vector2? second)
        {
            // Too narrow for one row: the wheels go onto a second plate, then the lamps with them, then the words of the lamps.
            _calm = WhatMatters.On;
            bool one = !_calm && Usual(text) <= room, below = _calm || one || First(text) + Lamps(text, true) + Pad <= room;
            bool words = below || Lamps(text, true) + WheelsWide(text) + Pad * 3f <= room;
            float width = _calm ? Calm(text) : one ? Usual(text) : First(text) + (below ? Lamps(text, true) + Pad : 0f), x = middle - width * 0.5f, y = bottom - High;
            Ui.At(_plate, x, y, width, High);

            float at = x + Pad, unit = UnitWide(text), gear = GearWide(text), bar = SpeedWide + 6f + unit - 4f;
            Ui.At(_speed, at, y + 6f, SpeedWide, 40f);
            _unit.fontSize = 12f * text;
            Ui.At(_unit, at + SpeedWide + 6f, y + 24f, unit, 18f);
            Ui.At(_track, at, y + High - 12f, bar, 4f);
            Ui.At(_engine, at, y + High - 12f, bar, 4f);
            Ui.At(_limit, at + bar * NearLimit, y + High - 14f, 2f, 8f);
            at += SpeedWide + 6f + unit + Pad * 0.5f;
            Line(0, at, y, true);
            at += Pad * 0.5f;
            Ui.At(_gear, at, y + (_calm ? 15f : 8f), gear, 34f);
            _mode.enabled = !_calm; // the button beside the pedals says it
            _mode.fontSize = 11f * text;
            Ui.At(_mode, at - 4f, y + 42f, gear + 8f, 16f);
            at += gear + 5f;
            Line(1, at, y, below && (!_calm || Harmed));
            at += 5f;
            _harm.enabled = _harmed.enabled = _calm && Harmed;
            _harmed.fontSize = 12f * text;
            Ui.At(_harm, at + (HarmWide * text - 5f - 22f) * 0.5f, y + 11f, 22f, 22f);
            Ui.At(_harmed, at, y + 37f, HarmWide * text - 5f, 18f);
            _shownHarm = -1;

            float other = Second(room, text).x;
            Vector2 corner = second ?? new Vector2(middle - other * 0.5f, y - High - 6f);
            _wheelPlate.gameObject.SetActive(!one);
            Top = one || second != null ? y : corner.y;
            if (!one)
            {
                Ui.At(_wheelPlate, corner.x, corner.y, other, High);
                if (!below) { at = corner.x + Pad; y = corner.y; }
            }
            float lamp = LampWide(text, words);
            if (_calm)
            {
                _allWheel.Hide();
                _lock.Hide();
                _park.Hide();
            }
            else
            {
                _allWheel.Arrange(at, y, lamp, text, words);
                _lock.Arrange(at + lamp, y, lamp, text, words);
                _park.Arrange(at + lamp * 2f, y, lamp, text, words);
            }
            at += lamp * 3f + Pad * 0.5f;
            Line(2, at, y, !_calm && (one || !below));
            if (one || !below) _wheels.Arrange(at + Pad * 0.5f, y + 6f, text);
            else _wheels.Arrange(corner.x + Pad, corner.y + 6f, text);

            _unit.text = Options.Is(Option.Miles) ? Texts.Mph : Texts.Km;
            _shownSpeed = -1;
            _shownEngine = -1f;
        }

        private void Line(int number, float x, float y, bool on)
        {
            _lines[number].gameObject.SetActive(on);
            Ui.At(_lines[number], x, y + 12f, 1f, High - 24f);
        }

        public void Show()
        {
            ref readonly TruckState now = ref _truck.State;
            int speed = Mathf.RoundToInt(Mathf.Abs(now.Speed) * Options.SpeedFactor);
            if (speed != _shownSpeed)
            {
                _shownSpeed = speed;
                _speed.SetText("{0}", speed);
            }
            float engine = Mathf.Clamp01(now.EngineRpm / Mathf.Max(1f, now.EngineMaxRpm));
            if (Mathf.Abs(engine - _shownEngine) > 0.004f)
            {
                _shownEngine = engine;
                _engine.rectTransform.localScale = new Vector3(engine, 1f, 1f);
                bool near = engine > NearLimit;
                if (near != _shownNear)
                {
                    _shownNear = near;
                    _engine.color = near ? Look.Danger : Look.Signal;
                }
            }
            string gear = now.GearLabel;
            if (!ReferenceEquals(gear, _shownGear))
            {
                _shownGear = gear;
                _gear.text = gear;
            }
            if (now.Mode != _shownMode)
            {
                _shownMode = now.Mode;
                _mode.text = ModeName(now.Mode);
            }
            _allWheel.Show(now.AllWheelDrive);
            _lock.Show(now.DiffLock);
            _park.Show(now.Handbrake);
            if (_wheelPlate.isActiveAndEnabled || !_calm) _wheels.Show();
        }

        /// <summary>For the calm display: what of it is there, and how much is broken.</summary>
        /// <param name="broken">0 to 1.</param>
        public void Soft(bool strip, bool wheels, float broken, float seconds)
        {
            (_stripSoft ??= new Fader(_strip)).Show(strip, seconds);
            (_roundSoft ??= new Fader(_round)).Show(wheels, seconds);
            int percent = Mathf.RoundToInt(broken * 100f);
            if (!_harmed.enabled || percent == _shownHarm) return;
            _shownHarm = percent;
            _harmed.SetText(Texts.Percent, percent);
        }

        public static string ModeName(GearMode mode) => mode == GearMode.Auto ? Texts.Auto : mode == GearMode.Low ? Texts.Low : mode == GearMode.High ? Texts.High : Texts.Neutral;
    }
}
