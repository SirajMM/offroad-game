using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// A part of a page that may be longer than its place. A finger or the wheel of a mouse moves it, and a thin bar at its side says that
    /// there is more. When all of it fits it stands still.
    /// </summary>
    public class ScrollList
    {
        public const float Side = 9f; // points at the right that the bar needs

        private readonly ScrollRect _scroll;
        private readonly RectTransform _view, _inside;
        private readonly Image _bar;
        private float _wide, _high, _all;

        public ScrollList(Transform parent, string name)
        {
            Image view = Ui.Draw(parent, Shape.Fill, Look.Nothing, name);
            view.raycastTarget = true; // between the entries as well
            view.gameObject.AddComponent<RectMask2D>();
            _view = view.rectTransform;
            _inside = Ui.Child("Inside", _view);
            _bar = Ui.Draw(_view, Shape.Fill, Look.StrongBorder, "Bar");
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = _view;
            _scroll.content = _inside;
            _scroll.horizontal = false;
            _scroll.scrollSensitivity = 30f;
            _scroll.onValueChanged.AddListener(_ => Bar());
        }

        /// <summary>What it holds lies on this, from the top left.</summary>
        public Transform Inside => _inside;
        public RectTransform View => _view;
        /// <summary>Points hidden above, and the most there can be.</summary>
        public float At => _inside.anchoredPosition.y;
        public float Most => Mathf.Max(0f, _all - _high);

        /// <param name="all">How high everything in it is together.</param>
        public void Arrange(float x, float y, float width, float height, float all)
        {
            float at = At;
            _wide = width;
            _high = height;
            _all = all;
            Ui.At(_view, x, y, width, height);
            Ui.At(_inside, 0f, 0f, width, Mathf.Max(all, height));
            _scroll.vertical = Most > 0.5f;
            _scroll.movementType = Options.Is(Option.LessMovement) ? ScrollRect.MovementType.Clamped : ScrollRect.MovementType.Elastic;
            MoveTo(at);
        }

        /// <summary>Moves only as far as it takes to see this part whole, points from the top.</summary>
        public void Bring(float top, float height)
        {
            if (top < At) MoveTo(top);
            else if (top + height > At + _high) MoveTo(top + height - _high);
        }

        public void MoveTo(float at)
        {
            _scroll.StopMovement();
            _inside.anchoredPosition = new Vector2(0f, Mathf.Clamp(at, 0f, Most));
            Bar();
        }

        private void Bar()
        {
            bool more = Most > 0.5f;
            if (_bar.gameObject.activeSelf != more) _bar.gameObject.SetActive(more);
            if (!more) return;
            float high = Mathf.Max(24f, _high * _high / _all);
            Ui.At(_bar, _wide - 3f, Mathf.Clamp01(At / Most) * (_high - high), 3f, high);
        }
    }
}
