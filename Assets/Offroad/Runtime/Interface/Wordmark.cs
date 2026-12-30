using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>The name of the game and the thin line that belongs to it.</summary>
    public class Wordmark
    {
        private readonly Image _line;
        private readonly TMP_Text _name, _place;

        public Wordmark(Transform parent)
        {
            _line = Ui.Draw(parent, Shape.Fill, Look.Signal, "Line");
            _name = Ui.Head(parent, Texts.Name, Look.Name, Look.Text);
            _place = Ui.Head(parent, Options.WantsLargeMap ? Texts.LargePlace : Texts.Place, Look.Small, Look.Quiet);
            _place.characterSpacing = Look.WideSpaced;
        }

        /// <returns>Its lower edge.</returns>
        public float Arrange(float x, float y, float width)
        {
            Ui.At(_line, x, y, 36f, 3f);
            Ui.At(_name, x - 1f, y + 12f, width, 46f);
            Ui.At(_place, x, y + 62f, width, 16f);
            return y + 78f;
        }
    }
}
