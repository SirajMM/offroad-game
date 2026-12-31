using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Offroad
{
    /// <summary>
    /// The place of the steering wheel on the screen. The first finger on it holds the wheel until it is lifted, also when it slides off: nobody looks at their thumb while driving. Others change nothing.
    /// </summary>
    public class WheelGrip : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        private const int Nobody = int.MinValue;
        private struct Finger { public int Id; public Vector2 At; }

        private readonly List<Finger> _fingers = new List<Finger>(4);
        private readonly SteeringWheel _wheel = new SteeringWheel();
        private int _holds = Nobody;

        public RectTransform Rect => (RectTransform)transform;
        public SteeringWheel Wheel => _wheel;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            Forget(e.pointerId);
            _fingers.Add(new Finger { Id = e.pointerId, At = e.position });
            if (_holds != Nobody || !Place(e, out Vector2 at)) return;
            _holds = e.pointerId;
            _wheel.Take(at.x, at.y);
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnDrag(PointerEventData e)
        {
            for (int i = 0; i < _fingers.Count; i++) if (_fingers[i].Id == e.pointerId) _fingers[i] = new Finger { Id = e.pointerId, At = e.position };
            if (e.pointerId == _holds && Place(e, out Vector2 at)) _wheel.Move(at.x, at.y);
        }

        /// <summary>Lifted, or taken away by the phone.</summary>
        public void OnPointerUp(PointerEventData e)
        {
            Forget(e.pointerId);
            if (e.pointerId != _holds) return;
            _holds = Nobody;
            _wheel.Release();
        }

        /// <summary>As if every finger had been lifted, and straight on.</summary>
        public void LetGo()
        {
            _holds = Nobody;
            _wheel.Reset();
        }

        /// <summary>A finger that began here is at this place now, on the wheel or not: it is not one that turns the camera.</summary>
        public bool Follows(Vector2 screen)
        {
            for (int i = 0; i < _fingers.Count; i++) if ((_fingers[i].At - screen).sqrMagnitude < 4f) return true;
            return false;
        }

        private void OnDisable()
        {
            _fingers.Clear();
            LetGo();
        }

        private void Forget(int id)
        {
            for (int i = _fingers.Count - 1; i >= 0; i--) if (_fingers[i].Id == id) _fingers.RemoveAt(i);
        }

        private bool Place(PointerEventData e, out Vector2 at)
        {
            bool found = RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, e.position, e.pressEventCamera, out at);
            at = (at - Rect.rect.center) / Mathf.Max(1f, Rect.rect.width * 0.5f);
            return found;
        }
    }
}
