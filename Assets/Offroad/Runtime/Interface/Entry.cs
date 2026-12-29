using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>One line of a menu: a sign, a large word and, if there is something to say, a small line below it.</summary>
    public class Entry
    {
        private readonly Image _icon;
        private readonly TMP_Text _word;
        private readonly TMP_Text[] _notes;
        private readonly bool _main;

        public readonly Press Press;

        /// <param name="main">The one bright entry of its page.</param>
        /// <param name="notes">Lines below the word; those of the bright one are filled in later.</param>
        public Entry(Transform parent, Shape shape, string word, bool main, params string[] notes)
        {
            _main = main;
            Press = Press.Make(parent, word, main ? PressLook.Main : PressLook.Calm);
            _icon = Ui.Draw(Press.transform, shape, Look.Text);
            _word = Ui.Head(Press.transform, word, Look.Word, Look.Text);
            _notes = new TMP_Text[notes.Length];
            for (int i = 0; i < notes.Length; i++) _notes[i] = Ui.Fitting(Ui.Write(Press.transform, notes[i], Look.Small, main ? Look.OnSignal : Look.Quiet));
            Press.Marks(_icon, _word);
        }

        public string Word { set => _word.text = value; }
        public void Note(int number, string text) => _notes[number].text = text;

        private int Lines { get { int n = 0; foreach (TMP_Text note in _notes) if (note.text.Length > 0) n++; return n; } }

        public float High(float text) => Mathf.Max(Look.Touch, (_main ? 18f : 14f) + (_main ? 26f : 22f) * text + Lines * 17f * text);

        /// <returns>Its lower edge.</returns>
        public float Arrange(float x, float y, float width, float text)
        {
            float high = High(text), icon = _main ? 30f : 24f, column = _main ? 58f : 48f, line = (_main ? 26f : 22f) * text, small = 17f * text;
            Ui.At(Press.Rect, x, y, width, high);
            float top = (high - line - Lines * small) * 0.5f;
            Ui.At(_icon, (column - icon) * 0.5f + 2f, _main ? (high - icon) * 0.5f : top + (line - icon) * 0.5f + Lines * small * 0.35f, icon, icon);
            _word.fontSize = (_main ? 22f : Look.Word) * text;
            Ui.At(_word, column, top, width - column - 8f, line);
            int n = 0;
            foreach (TMP_Text note in _notes)
            {
                bool on = note.text.Length > 0;
                if (note.gameObject.activeSelf != on) note.gameObject.SetActive(on);
                if (!on) continue;
                Ui.Size(note, Look.Small * text);
                Ui.At(note, column, top + line + n++ * small, width - column - 12f, small);
            }
            return y + high;
        }
    }
}
