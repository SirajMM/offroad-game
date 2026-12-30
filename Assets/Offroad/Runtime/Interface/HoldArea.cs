using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Offroad
{
    /// <summary>
    /// A place that acts while fingers are on it, several at a time. A finger that slides off lets go and has to be lifted before it
    /// counts again; so does every finger when a page opens or the game loses the screen.
    /// </summary>
    public class HoldArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        private const float Beside = 22f; // points a thumb may go over the edge while it holds

        private struct Finger { public int Id; public Vector2 At; public bool Holds; }

        private readonly List<Finger> _fingers = new List<Finger>(4);
        private Camera _through;

        /// <summary>A finger holds until it is lifted, wherever it goes. Else it lets go when it slides off.</summary>
        public bool UntilLifted { get; set; }

        public RectTransform Rect => (RectTransform)transform;
        public bool Held { get; private set; }
        /// <summary>Where the last finger is, 0 to 1 from the bottom left. Only means something while it is held.</summary>
        public Vector2 At { get; private set; }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            Forget(e.pointerId);
            _fingers.Add(new Finger { Id = e.pointerId, At = e.position, Holds = true });
            _through = e.pressEventCamera;
            Feel();
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false; // a pedal answers to the first millimetre

        public void OnDrag(PointerEventData e)
        {
            for (int i = 0; i < _fingers.Count; i++)
            {
                Finger f = _fingers[i];
                if (f.Id != e.pointerId) continue;
                f.At = e.position;
                f.Holds &= UntilLifted || Reaches(f.At);
                _fingers[i] = f;
                Feel();
                return;
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            Forget(e.pointerId);
            Feel();
        }

        /// <summary>As if every finger had been lifted.</summary>
        public void LetGo()
        {
            for (int i = 0; i < _fingers.Count; i++)
            {
                Finger f = _fingers[i];
                f.Holds = false;
                _fingers[i] = f;
            }
            Feel();
        }

        /// <summary>A finger that began here is at this place now, on the area or not: it is not one that turns the camera.</summary>
        public bool Follows(Vector2 screen)
        {
            for (int i = 0; i < _fingers.Count; i++) if ((_fingers[i].At - screen).sqrMagnitude < 4f) return true;
            return false;
        }

        private void OnDisable()
        {
            _fingers.Clear();
            Held = false;
        }

        private void Forget(int id)
        {
            for (int i = _fingers.Count - 1; i >= 0; i--) if (_fingers[i].Id == id) _fingers.RemoveAt(i);
        }

        private bool Reaches(Vector2 screen)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, screen, _through, out Vector2 p)) return false;
            Rect r = Rect.rect;
            return p.x > r.xMin - Beside && p.x < r.xMax + Beside && p.y > r.yMin - Beside && p.y < r.yMax + Beside;
        }

        private void Feel()
        {
            Held = false;
            for (int i = 0; i < _fingers.Count; i++)
            {
                if (!_fingers[i].Holds) continue;
                Held = true;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, _fingers[i].At, _through, out Vector2 p)) continue;
                Rect r = Rect.rect;
                At = new Vector2(Mathf.Clamp01((p.x - r.xMin) / r.width), Mathf.Clamp01((p.y - r.yMin) / r.height));
            }
        }
    }
}
