using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>A round button over the picture with a sign in it and its word below. Lit while what it switches is on.</summary>
    public class RoundButton
    {
        public const float Word = 17f; // points under the button for the word, at the usual size of text

        private readonly Image _icon, _plate;
        private readonly TMP_Text _word;
        private Fader _soft;

        public readonly Press Press;

        /// <param name="turned">How far the sign is turned to the left, degrees.</param>
        public RoundButton(Transform parent, Shape shape, string word, Color lit, float turned = 0f)
        {
            Press = Press.Make(parent, word, PressLook.Lamp(lit), true);
            _icon = Ui.Draw(Press.transform, shape, Look.Text);
            _icon.rectTransform.localEulerAngles = new Vector3(0f, 0f, turned);
            _plate = Ui.Draw(parent, Shape.Panel, Look.Panel, word + " plate");
            _word = Ui.Head(_plate.transform, word, 11f, Look.Text, TextAlignmentOptions.Capline);
            _word.characterSpacing = 4f;
            Press.Marks(_icon, _word);
        }

        /// <summary>From the top of the button to the bottom of its word.</summary>
        public static float High(float size, float text) => size + 3f + Word * text;

        public void Arrange(float x, float y, float size, float text)
        {
            Ui.At(Press.Rect, x, y, size, size);
            Ui.Round(Press.Face, size * 0.5f);
            Ui.Round(Press.Edge, size * 0.5f);
            float icon = size * 0.5f;
            Ui.Middle(_icon.rectTransform, size * 0.5f, size * 0.5f, icon, icon);
            _word.fontSize = 11f * text;
            float wide = _word.GetPreferredValues(_word.text).x + 10f;
            Ui.At(_plate, x + (size - wide) * 0.5f, y + size + 3f, wide, Word * text);
        }

        public void Say(string word, float text)
        {
            if (_word.text == word) return;
            _word.text = word;
            Arrange(Press.Rect.anchoredPosition.x, -Press.Rect.anchoredPosition.y, Press.Rect.sizeDelta.x, text);
        }

        /// <summary>Whether its word is there; the sign alone is enough for who knows it. For the calm display.</summary>
        public void Worded(bool on, float seconds) => (_soft ??= new Fader(_plate.rectTransform)).Show(on, seconds);

        public void Draw(Shape shape) => _icon.sprite = Look.Of(shape);

        public bool Shown
        {
            set { Press.gameObject.SetActive(value); _plate.gameObject.SetActive(value); }
        }
    }
}
