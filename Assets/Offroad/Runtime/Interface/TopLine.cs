using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>Over every page: what the game has to tell the player, and the frame rate if they want to see it.</summary>
    public class TopLine
    {
        private readonly Image _plate, _sign;
        private readonly TMP_Text _text, _rate;
        private string _shown = "";
        private float _x, _y, _width, _scale = 1f, _since;
        private int _frames, _shownRate = -1;

        public TopLine(RectTransform inside)
        {
            _plate = Ui.Plate(inside, Look.Panel, "Notice");
            _sign = Ui.Draw(_plate.transform, Shape.Warning, Look.Signal);
            _text = Ui.Write(_plate.transform, "", Look.Body, Look.Text);
            _text.textWrappingMode = TextWrappingModes.Normal;
            _plate.gameObject.SetActive(false);
            _rate = Ui.Head(Ui.Apart("Rate", inside), "", 11f, Look.Text, TextAlignmentOptions.CaplineRight);
            _rate.characterSpacing = 2f;
        }

        public RectTransform Plate => _plate.rectTransform;
        public TMP_Text Rate => _rate;

        /// <param name="room">Where the notice may be; it is as high as its text needs.</param>
        /// <param name="rate">The right end of the frame rate.</param>
        public void Arrange(Rect room, Vector2 rate, float text)
        {
            _x = room.x;
            _y = room.y;
            _width = room.width;
            _scale = text;
            _rate.fontSize = 11f * text;
            Ui.At(_rate, rate.x - 60f * text, rate.y, 60f * text, 16f * text);
            Lay();
        }

        private void Lay()
        {
            _text.fontSize = Look.Body * _scale;
            float inside = _width - 34f - 14f, high = Mathf.Max(24f, _text.GetPreferredValues(_text.text, inside, 0f).y);
            Ui.At(_plate, _x, _y, _width, high + 18f);
            Ui.At(_sign, 9f, 9f + (high - 18f) * 0.5f, 18f, 18f);
            Ui.At(_text, 34f, 9f, inside, high);
        }

        /// <param name="notice">Or null.</param>
        public void Show(string notice, bool rate)
        {
            if (!ReferenceEquals(notice, _shown))
            {
                _shown = notice;
                _plate.gameObject.SetActive(notice != null);
                if (notice != null)
                {
                    _text.text = notice;
                    Lay();
                }
            }
            if (_rate.gameObject.activeSelf != rate) _rate.gameObject.SetActive(rate);
            if (!rate) return;
            _frames++;
            float now = Time.unscaledTime;
            if (now - _since < 0.5f) return;
            int shown = Mathf.RoundToInt(_frames / (now - _since));
            _since = now;
            _frames = 0;
            if (shown == _shownRate) return;
            _shownRate = shown;
            _rate.SetText(Texts.FramesPerSecond, shown);
        }
    }
}
