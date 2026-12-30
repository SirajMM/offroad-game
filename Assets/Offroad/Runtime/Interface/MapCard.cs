using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>One job or one route in the list beside the map: its name, a line about it, and what counts at the right.</summary>
    public class MapCard
    {
        private readonly Image _tag, _sign;
        private readonly TMP_Text _number, _name, _line, _value, _note;

        public readonly Press Press;

        /// <param name="road">The route it is about, which gets the number and colour it has on the map; -1 for a job.</param>
        public MapCard(Transform parent, string name, int road)
        {
            Press = Press.Make(parent, name, PressLook.Card);
            Transform on = Press.transform;
            if (road >= 0)
            {
                _tag = Ui.Draw(on, Shape.Disc, RouteColors.Of(road), "Number");
                _number = Ui.Head(_tag.transform, (road + 1).ToString(), 14f, Look.OnSignal, TextAlignmentOptions.Capline);
                _number.characterSpacing = 0f;
            }
            _name = Ui.Fitting(Ui.Head(on, name, 16f, Look.Text));
            _name.characterSpacing = 2f;
            _line = Ui.Fitting(Ui.Write(on, "", Look.Small, Look.Quiet));
            _value = Ui.Head(on, "", 18f, Look.Text, TextAlignmentOptions.CaplineRight);
            _value.characterSpacing = 2f;
            _note = Ui.Fitting(Ui.Write(on, "", Look.Small, Look.Quiet, TextAlignmentOptions.Right));
            _sign = Ui.Draw(on, Shape.Lock, Look.Quiet, "Closed");
        }

        /// <param name="value">Large at the right, or nothing.</param>
        /// <param name="note">Small below it, or nothing.</param>
        /// <param name="bright">The note is about what goes on now.</param>
        /// <param name="closed">Cannot be taken now.</param>
        public void Fill(string line, string value, string note, bool bright, bool closed)
        {
            _line.text = line;
            _value.text = value;
            _value.color = closed ? Look.Quiet : Look.Text;
            _note.text = note;
            _note.color = bright ? Look.Signal : Look.Quiet;
            _sign.gameObject.SetActive(closed);
        }

        /// <summary>The line below the name is about something that is not so yet.</summary>
        public bool Bright { set => _line.color = value ? Look.Signal : Look.Quiet; }

        public static float High(float text) => Mathf.Max(52f, 16f + 40f * text);

        /// <returns>Its lower edge.</returns>
        public float Arrange(float y, float width, float text, float x = 0f)
        {
            float high = High(text), left = 14f, name = 22f * text, line = 18f * text, top = (high - name - line) * 0.5f;
            Ui.At(Press.Rect, x, y, width, high);
            if (_tag != null)
            {
                Ui.At(_tag, 12f, (high - 26f) * 0.5f, 26f, 26f);
                Ui.At(_number, 0f, 0f, 26f, 26f);
                left = 48f;
            }
            _value.fontSize = 18f * Mathf.Min(text, 1.15f);
            Ui.Size(_note, Look.Small * text);
            float value = _value.text.Length > 0 ? _value.GetPreferredValues(_value.text).x + 4f : 0f, note = _note.text.Length > 0 ? Mathf.Min(_note.GetPreferredValues(_note.text).x + 4f, width * 0.42f) : 0f;
            float right = width - 12f, sign = _sign.gameObject.activeSelf ? 22f : 0f;
            Ui.Size(_name, 16f * text);
            Ui.Size(_line, Look.Small * text);
            Ui.At(_value, right - value, top, value, name);
            Ui.At(_sign, right - value - sign, top + (name - 16f) * 0.5f, 16f, 16f);
            Ui.At(_note, right - note, top + name, note, line);
            Ui.At(_name, left, top, right - value - sign - 8f - left, name);
            Ui.At(_line, left, top + name, right - note - 8f - left, line);
            return y + high;
        }
    }
}
