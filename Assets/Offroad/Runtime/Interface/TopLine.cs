using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>Over every page: what the game has to tell the player, and the frame rate in development builds.</summary>
    public class TopLine
    {
        private readonly Image _plate, _sign, _ratePlate;
        private readonly TMP_Text _text, _rate;
        private string _shown = "";
        private float _x, _y, _width, _scale = 1f, _since;
        private int _frames, _shownRate = -1;
        private bool _counts;

        public TopLine(RectTransform inside)
        {
            _plate = Ui.Plate(inside, Look.Panel, "Notice");
            _sign = Ui.Draw(_plate.transform, Shape.Warning, Look.Signal);
            _text = Ui.Write(_plate.transform, "", Look.Body, Look.Text);
            _text.textWrappingMode = TextWrappingModes.Normal;
            _plate.gameObject.SetActive(false);
            _ratePlate = Ui.Draw(Ui.Apart("Rate", inside), Shape.Panel, Look.Panel, "Rate plate");
            _rate = Ui.Head(_ratePlate.transform, "", 11f, Look.Text, TextAlignmentOptions.Capline);
            _rate.characterSpacing = 2f;
            Ui.Reserve(_rate, "0000 FPS");
            _ratePlate.gameObject.SetActive(false);
        }

        /// <summary>The frame rate is for those who build the game, and only when they ask for it.</summary>
        public static bool RateOn => NewInterface.CanChange && Options.Is(Option.FrameRate);

        /// <summary>Of the notice, points from the top; 0 while there is none.</summary>
        public float LowerEdge => _shown == null || _shown.Length == 0 ? 0f : _y + _plate.rectTransform.sizeDelta.y;
        public const float RateWide = 50f; // points at the usual size of text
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
            Ui.At(_ratePlate, rate.x - RateWide * text, rate.y, RateWide * text, 18f * text);
            Ui.At(_rate, 0f, 0f, RateWide * text, 18f * text);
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
            float now = Time.unscaledTime;
            if (rate != _counts)
            {
                _counts = rate;
                _ratePlate.gameObject.SetActive(false); // until something was counted
                _shownRate = -1;
                _since = now;
                _frames = 0;
            }
            if (!rate) return;
            _frames++;
            if (now - _since < 0.5f) return;
            int shown = Mathf.RoundToInt(_frames / (now - _since));
            _since = now;
            _frames = 0;
            if (shown == _shownRate) return;
            if (_shownRate < 0) _ratePlate.gameObject.SetActive(true);
            _shownRate = shown;
            _rate.SetText(Texts.FramesPerSecond, shown);
        }
    }
}
