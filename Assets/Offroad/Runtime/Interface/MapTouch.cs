using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Offroad
{
    /// <summary>Fingers on the map. One moves it, two move it and make it larger or smaller, a short touch asks what is there. The wheel of a mouse works too.</summary>
    public class MapTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        private const float Wheel = 1.2f;        // times larger for one click of it
        private const float Closest = 40f;       // pixels between two fingers; closer they say nothing sure about the size

        private struct Finger { public int Id; public Vector2 At; }

        private readonly List<Finger> _fingers = new List<Finger>(4);
        private bool _short;

        /// <summary>What was at the first place shall be at the second one, and everything this many times larger. Pixels of the screen.</summary>
        public event Action<Vector2, Vector2, float> Moved;
        public event Action<Vector2> Touched;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            Forget(e.pointerId);
            _fingers.Add(new Finger { Id = e.pointerId, At = e.position });
            _short = _fingers.Count == 1;
        }

        // Unity says nothing until the finger has moved a little, so a short touch may tremble.
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = _fingers.Count < 2;

        public void OnDrag(PointerEventData e)
        {
            for (int i = 0; i < _fingers.Count; i++)
            {
                if (_fingers[i].Id != e.pointerId) continue;
                Vector2 from = _fingers[i].At;
                _fingers[i] = new Finger { Id = e.pointerId, At = e.position };
                _short = false;
                if (i > 1 || from == e.position) return; // a third finger rests
                if (_fingers.Count == 1) { Moved?.Invoke(from, e.position, 1f); return; }
                Vector2 other = _fingers[1 - i].At;
                float before = Vector2.Distance(from, other), after = Vector2.Distance(e.position, other);
                Moved?.Invoke((from + other) * 0.5f, (e.position + other) * 0.5f, before > Closest && after > Closest ? after / before : 1f);
                return;
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            bool one = _short && _fingers.Count == 1 && _fingers[0].Id == e.pointerId;
            Forget(e.pointerId);
            _short = false;
            if (one) Touched?.Invoke(e.position);
        }

        public void OnScroll(PointerEventData e)
        {
            if (e.scrollDelta.y != 0f) Moved?.Invoke(e.position, e.position, Mathf.Pow(Wheel, Mathf.Clamp(e.scrollDelta.y, -3f, 3f)));
        }

        private void OnDisable()
        {
            _fingers.Clear();
            _short = false;
        }

        private void Forget(int id)
        {
            for (int i = _fingers.Count - 1; i >= 0; i--) if (_fingers[i].Id == id) _fingers.RemoveAt(i);
        }
    }
}
