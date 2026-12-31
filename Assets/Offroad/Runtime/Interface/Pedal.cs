using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>A pedal that knows how far it is pressed: the higher the thumb, the further. The plate goes down with it.</summary>
    public class Pedal
    {
        // Where on the pedal it begins and where it is pressed right down, 0 to 1 from the bottom. A thumb that lands in the middle
        // gives a good half. Set by judgement.
        private const float None = -0.12f, Full = 0.8f;

        private readonly HoldArea _area;
        private readonly RectTransform _plate, _level;
        private readonly Image _plateImage;
        private readonly TMP_Text _name;
        private float _shown = -1f;
        private Fader _soft;

        public Pedal(Transform parent, string name, Sprite picture, string text)
        {
            Image touch = Ui.Draw(parent, Shape.Fill, Look.Nothing, name); // the whole field takes the thumb, also beside the plate
            touch.raycastTarget = true;
            _area = touch.gameObject.AddComponent<HoldArea>();
            Transform moving = Ui.Apart("Moving", touch.transform);
            _plateImage = Ui.Draw(moving, Shape.Fill, Color.white, "Plate");
            _plateImage.sprite = picture;
            _plate = _plateImage.rectTransform;
            _level = Ui.Draw(moving, Shape.Fill, Look.Signal, "Level").rectTransform;
            _name = Ui.Head(touch.transform, text, Look.Small, Look.Text, TextAlignmentOptions.Capline);
        }

        public HoldArea Area => _area;

        /// <summary>0 to 1.</summary>
        public float Pressed => _area.Held ? Mathf.Clamp01(Mathf.InverseLerp(None, Full, _area.At.y)) : 0f;

        public void Arrange(float x, float y, float width, float height, float text)
        {
            const float label = 16f;
            Ui.At(_area.Rect, x, y, width, height);
            float plate = height - label - 2f;
            _plate.anchorMin = _plate.anchorMax = new Vector2(0f, 1f);
            _plate.pivot = new Vector2(0.5f, 0f); // it turns about its lower end
            _plate.anchoredPosition = new Vector2(width * 0.5f, -plate);
            _plate.sizeDelta = new Vector2(width, plate);
            Ui.At(_level, width + 3f, 0f, 3f, plate);
            _level.pivot = new Vector2(0f, 0f);
            _level.anchoredPosition = new Vector2(width + 3f, -plate);
            Ui.At(_name, -10f, height - label, width + 20f, label);
            _name.fontSize = Look.Small * Mathf.Min(text, 1.15f);
            _shown = -1f;
        }

        /// <summary>Whether its word is there. For the calm display.</summary>
        public void Worded(bool on, float seconds) => (_soft ??= new Fader(_name.rectTransform)).Show(on, seconds);

        /// <summary>Draws it pressed this far, by a thumb or a key.</summary>
        public void Show(float pressed)
        {
            if (Mathf.Abs(pressed - _shown) < 0.004f) return;
            _shown = pressed;
            _plate.localScale = new Vector3(1f - 0.03f * pressed, 1f - 0.11f * pressed, 1f);
            float shade = 0.86f - 0.22f * pressed;
            _plateImage.color = new Color(shade, shade, shade, 0.94f);
            _level.localScale = new Vector3(1f, pressed, 1f);
        }
    }
}
