using System;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>A button for what cannot be taken back: it has to be held until it is full. A short touch does nothing but tell so.</summary>
    [RequireComponent(typeof(HoldArea))]
    public class HoldPress : MonoBehaviour
    {
        private HoldArea _area;
        private Image _fill;
        private float _seconds, _held;
        private bool _was, _done;

        public event Action Pressed;
        /// <summary>Let go too early.</summary>
        public event Action TooShort;

        public HoldArea Area => _area;

        /// <param name="fill">Grows from empty to full while it is held.</param>
        public static HoldPress Make(Image touch, Image fill, float seconds)
        {
            touch.raycastTarget = true;
            touch.gameObject.AddComponent<HoldArea>();
            var press = touch.gameObject.AddComponent<HoldPress>();
            press._area = touch.GetComponent<HoldArea>();
            press._fill = fill;
            press._seconds = seconds;
            fill.type = Image.Type.Filled;
            press.Show(0f);
            return press;
        }

        private void Update()
        {
            bool held = _area.Held;
            if (!held && !_was) return;
            if (held && !_was) { _held = 0f; _done = false; }
            _was = held;
            if (held)
            {
                if (_done) return;
                // A frame that took long does not count for more than a short one: the finger has to be there while it is drawn.
                _held += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                Show(_held / _seconds);
                if (_held < _seconds) return;
                _done = true;
                Pressed?.Invoke();
                return;
            }
            Show(0f);
            if (!_done) TooShort?.Invoke();
        }

        private void OnDisable()
        {
            _was = false;
            if (_fill != null) Show(0f);
        }

        private void Show(float share) => _fill.fillAmount = Mathf.Clamp01(share);
    }
}
