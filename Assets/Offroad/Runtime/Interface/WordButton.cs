using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>A button that is one word. When it cannot be used it gets a lock and another word.</summary>
    public class WordButton
    {
        private readonly TMP_Text _word;
        private readonly Image _lock;
        private string _usual;
        private float _wide, _high, _size;

        public readonly Press Press;

        public WordButton(Transform parent, string word, PressLook look)
        {
            _usual = word;
            Press = Press.Make(parent, word, look);
            _word = Ui.Fitting(Ui.Head(Press.transform, word, Look.Word, look.Mark, TextAlignmentOptions.Capline));
            _lock = Ui.Draw(Press.transform, Shape.Lock, Look.Quiet);
            _lock.gameObject.SetActive(false);
            Press.Marks(_word, _lock);
        }

        public bool Shown { set => Press.gameObject.SetActive(value); }

        /// <summary>How wide it has to be for its longer word.</summary>
        public static float Wide(float text) => 150f * Mathf.Min(text, 1.2f);

        /// <summary>Another word for the same button.</summary>
        public void Say(string word)
        {
            _usual = word;
            if (!Press.Shut) _word.text = word;
        }

        /// <param name="instead">What it says while it is closed, or null when it can be used.</param>
        public void Close(string instead)
        {
            Press.Shut = instead != null;
            _word.text = instead ?? _usual;
            _lock.gameObject.SetActive(instead != null);
            Lay();
        }

        public void Arrange(float x, float y, float width, float height, float text)
        {
            Ui.At(Press.Rect, x, y, width, height);
            _wide = width;
            _high = height;
            _size = Look.Word * Mathf.Min(text, 1.15f);
            Lay();
        }

        private void Lay()
        {
            float left = Press.Shut ? 30f : 8f, size = Press.Shut ? _size * 0.84f : _size;
            Ui.Size(_word, size);
            Ui.At(_word, left, 0f, _wide - left - 8f, _high);
            Ui.At(_lock, 10f, (_high - 18f) * 0.5f, 18f, 18f);
        }
    }
}
