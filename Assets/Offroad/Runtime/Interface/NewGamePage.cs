using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>Asks before everything is lost: says what that is, and wants the button to be held.</summary>
    public class NewGamePage : Page
    {
        private const int Most = 4;

        private readonly GameState _game;
        private readonly Image _plate, _sign, _fill, _touch, _copyIcon;
        private readonly TMP_Text _title, _lost, _copy, _hold;
        private readonly TMP_Text[] _lines = new TMP_Text[Most];
        private readonly Image[] _marks = new Image[Most];
        private readonly Entry _keep;
        private readonly HoldPress _start;
        private int _shown;

        public event Action Keep, Start;

        public NewGamePage(ScreenArea screen, GameState game) : base(screen, "New game", 30)
        {
            _game = game;
            Image dim = Ui.Draw(Whole, Shape.Fill, Look.Dim, "Dim");
            dim.raycastTarget = true;
            _plate = Ui.Plate(Inside, Look.Panel, "Panel");
            Transform on = _plate.transform;
            _sign = Ui.Draw(on, Shape.Warning, Look.Danger);
            _title = Ui.Head(on, Texts.NewGameTitle, Look.Title, Look.Text);
            _lost = Ui.Write(on, Texts.Lost, Look.Body, Look.Quiet);
            for (int i = 0; i < Most; i++)
            {
                _marks[i] = Ui.Draw(on, Shape.Close, Look.Danger);
                _lines[i] = Ui.Fitting(Ui.Write(on, "", 15f, Look.Text));
            }
            _copyIcon = Ui.Draw(on, Shape.Check, Look.Good);
            _copy = Ui.Write(on, Texts.KeptCopy, Look.Small, Look.Quiet);
            _copy.textWrappingMode = TextWrappingModes.Normal;
            _keep = new Entry(on, Shape.Back, Texts.KeepOn, true);
            _keep.Press.Pressed += () => Keep?.Invoke();
            _touch = Ui.Draw(on, Shape.Panel, Look.Panel, Texts.Hold);
            _fill = Ui.Draw(_touch.transform, Shape.Fill, Look.DeepDanger, "Held");
            _fill.fillMethod = Image.FillMethod.Horizontal;
            Ui.Draw(_touch.transform, Shape.Edge, Look.Danger);
            _hold = Ui.Head(_touch.transform, Texts.Hold, Look.Word, Look.Text, TextAlignmentOptions.Capline);
            _start = HoldPress.Make(_touch, _fill, 1.4f);
            _start.Pressed += () => Start?.Invoke();
        }

        public HoldPress Hold => _start;

        protected override void Fill()
        {
            List<string> lost = _game.Lost();
            _shown = Mathf.Min(Most, lost.Count);
            for (int i = 0; i < Most; i++)
            {
                _lines[i].gameObject.SetActive(i < _shown);
                _marks[i].gameObject.SetActive(i < _shown);
                if (i < _shown) _lines[i].text = lost[i];
            }
            Arrange();
        }

        public override void Arrange()
        {
            float text = Options.TextScale, tight = Mathf.Lerp(1f, text, 0.75f), wide = Mathf.Min(560f * Mathf.Lerp(1f, text, 0.4f), Area.Size.x - 40f), inside = wide - 56f;
            float line = 22f * tight, copy = _copy.GetPreferredValues(Texts.KeptCopy, inside - 26f, 0f).y, y = 20f;
            Ui.Size(_title, Look.Title * Mathf.Min(1.1f, text));
            Ui.Size(_lost, Look.Body * tight);
            Ui.Size(_copy, Look.Small * tight);
            copy = _copy.GetPreferredValues(Texts.KeptCopy, inside - 26f, 0f).y;
            Ui.At(_sign, 28f, y + 2f, 32f, 32f);
            Ui.At(_title, 70f, y, inside - 42f, 36f);
            y += 46f;
            Ui.At(_lost, 28f, y, inside, line);
            y += line + 4f;
            for (int i = 0; i < _shown; i++)
            {
                Ui.At(_marks[i], 28f, y + (line - 14f) * 0.5f, 14f, 14f);
                Ui.Size(_lines[i], 15f * tight);
                Ui.At(_lines[i], 54f, y, inside - 26f, line);
                y += line + 2f;
            }
            y += 6f;
            Ui.At(_copyIcon, 26f, y, 18f, 18f);
            Ui.At(_copy, 54f, y, inside - 26f, copy);
            y += copy + 16f;
            float half = (inside - 12f) * 0.5f;
            _keep.Arrange(28f, y, half, Mathf.Min(1.1f, text) * 0.82f);
            float high = _keep.Press.Rect.sizeDelta.y;
            Ui.At(_touch, 28f + half + 12f, y, half, high);
            _hold.fontSize = Look.Word * Mathf.Min(1.1f, text);
            y += high + 22f;
            Ui.At(_plate, (Area.Size.x - wide) * 0.5f, Mathf.Max(6f, (Area.Size.y - y) * 0.5f), wide, y);
        }
    }
}
