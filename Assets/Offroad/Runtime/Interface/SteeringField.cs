using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>The field for the steering thumb: a button for each side, or a slider that follows the thumb. A wheel in it shows what is steered.</summary>
    public class SteeringField
    {
        // Full steering in a third of a second by buttons, as in the prototype; the slider only takes the jerk out. By judgement.
        private const float ByButtons = 3f, BySlider = 9f;
        private const float WheelTurn = 110f; // degrees the drawn wheel turns

        private readonly RectTransform _field, _wheel;
        private readonly Image _face, _edge, _leftMark, _rightMark;
        private readonly HoldArea _left, _right, _slide;
        private float _steer, _shown = 10f, _middle, _travel, _high;
        private bool _slider;

        public SteeringField(Transform parent)
        {
            _face = Ui.Draw(parent, Shape.Disc, Look.Glass, "Steering");
            _field = _face.rectTransform;
            _edge = Ui.Draw(_field, Shape.Ring, Look.StrongBorder);
            _leftMark = Ui.Draw(_field, Shape.Left, Look.Text);
            _rightMark = Ui.Draw(_field, Shape.Right, Look.Text);
            _wheel = Ui.Draw(Ui.Apart("Moving", _field), Shape.BigWheel, Look.Quiet).rectTransform;
            _left = Area("Steer left");
            _right = Area("Steer right");
            _slide = Area("Slide");
        }

        private HoldArea Area(string name)
        {
            Image touch = Ui.Draw(_field, Shape.Fill, Look.Nothing, name);
            touch.raycastTarget = true;
            return touch.gameObject.AddComponent<HoldArea>();
        }

        public RectTransform Field => _field;
        public HoldArea Left => _left;
        public HoldArea Right => _right;
        public HoldArea Slide => _slide;

        public void Arrange(float x, float y, float width, float height, bool slider)
        {
            _slider = slider;
            Ui.At(_field, x, y, width, height);
            Ui.Round(_face, height * 0.5f);
            Ui.Round(_edge, height * 0.5f);
            _left.gameObject.SetActive(!slider);
            _right.gameObject.SetActive(!slider);
            _slide.gameObject.SetActive(slider);
            Ui.At(_left.Rect, 0f, 0f, width * 0.5f, height);
            Ui.At(_right.Rect, width * 0.5f, 0f, width * 0.5f, height);
            Ui.At(_slide.Rect, 0f, 0f, width, height);
            float mark = height * 0.34f;
            Ui.Middle(_leftMark.rectTransform, height * 0.32f, height * 0.5f, mark, mark);
            Ui.Middle(_rightMark.rectTransform, width - height * 0.32f, height * 0.5f, mark, mark);
            _middle = width * 0.5f;
            _travel = width * 0.5f - height * 0.42f;
            _high = height * 0.5f;
            float wheel = height * (slider ? 0.72f : 0.52f);
            Ui.Middle(_wheel, _middle, _high, wheel, wheel);
            _shown = 10f;
        }

        /// <summary>-1 left to 1 right. Call it once in each frame.</summary>
        public float Step(float seconds)
        {
            float wanted = 0f, rate = ByButtons;
            if (_slider)
            {
                if (_slide.Held) wanted = Mathf.Clamp((_slide.At.x * _middle * 2f - _middle) / _travel, -1f, 1f);
                rate = BySlider;
            }
            else
            {
                if (_left.Held) wanted -= 1f;
                if (_right.Held) wanted += 1f;
            }
            return _steer = Mathf.MoveTowards(_steer, wanted, rate * seconds);
        }

        public void LetGo()
        {
            _left.LetGo();
            _right.LetGo();
            _slide.LetGo();
            _steer = 0f;
        }

        /// <summary>Turns the drawn wheel, by a thumb or a key.</summary>
        public void Show(float steer)
        {
            if (Mathf.Abs(steer - _shown) < 0.002f) return;
            _shown = steer;
            _wheel.localRotation = Quaternion.Euler(0f, 0f, -steer * WheelTurn);
            if (_slider) _wheel.anchoredPosition = new Vector2(_middle + steer * _travel, -_high);
            _leftMark.color = steer < -0.05f ? Look.Signal : Look.Text;
            _rightMark.color = steer > 0.05f ? Look.Signal : Look.Text;
        }
    }
}
