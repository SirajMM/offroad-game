using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>Asks once more before something is lost. It covers the page, so nothing else can be touched meanwhile.</summary>
    public class AskPanel
    {
        private readonly RectTransform _whole;
        private readonly Image _plate, _line;
        private readonly TMP_Text _title, _text;
        private readonly WordButton _no, _yes;

        public event Action Yes, No;

        /// <param name="no">The bright button: everything stays as it is.</param>
        public AskPanel(Transform parent, string title, string no, string yes)
        {
            Image dim = Ui.Draw(parent, Shape.Fill, Look.Dim, "Question");
            dim.raycastTarget = true;
            _whole = dim.rectTransform;
            _plate = Ui.Draw(_whole, Shape.Panel, Look.Ground, "Question plate");
            Ui.Draw(_plate.transform, Shape.Edge, Look.StrongBorder);
            _line = Ui.Draw(_plate.transform, Shape.Fill, Look.Danger, "Line");
            _title = Ui.Fitting(Ui.Head(_plate.transform, title, 24f, Look.Text));
            _text = Ui.Write(_plate.transform, "", Look.Body, Look.Text, TextAlignmentOptions.TopLeft);
            _text.textWrappingMode = TextWrappingModes.Normal;
            _yes = new WordButton(_plate.transform, yes, PressLook.Danger);
            _no = new WordButton(_plate.transform, no, PressLook.Main);
            _yes.Press.Pressed += () => { Close(); Yes?.Invoke(); };
            _no.Press.Pressed += () => { Close(); No?.Invoke(); };
            Close();
        }

        public bool Open => _whole.gameObject.activeSelf;

        public void Ask(string text)
        {
            _text.text = text;
            _whole.gameObject.SetActive(true);
        }

        public void Close() => _whole.gameObject.SetActive(false);

        /// <param name="beyond">What lies outside the safe area: it is darkened as well.</param>
        public void Arrange(Vector2 size, Vector4 beyond, float text)
        {
            Ui.At(_whole, -beyond.x, -beyond.y, size.x + beyond.x + beyond.z, size.y + beyond.y + beyond.w);
            float wide = Mathf.Min(size.x - 48f, 430f * Mathf.Lerp(1f, text, 0.6f)), inside = wide - 48f;
            _text.fontSize = Look.Body * text;
            float words = _text.GetPreferredValues(_text.text, inside, 0f).y, high = 24f + 34f + 10f + words + 20f + 50f + 22f;
            Ui.At(_plate, beyond.x + (size.x - wide) * 0.5f, beyond.y + (size.y - high) * 0.5f, wide, high);
            Ui.At(_line, 24f, 20f, 36f, 3f);
            Ui.Size(_title, 24f * Mathf.Min(text, 1.15f));
            Ui.At(_title, 24f, 28f, inside, 34f);
            Ui.At(_text, 24f, 68f, inside, words);
            float half = (inside - 10f) * 0.5f, y = 68f + words + 20f;
            _yes.Arrange(24f, y, half, 50f, text);
            _no.Arrange(24f + half + 10f, y, half, 50f, text);
        }
    }
}
