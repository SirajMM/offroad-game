using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// A value on a line. A finger takes the knob along, or touches the place it shall go to. A finger that goes up or down wants the
    /// list below and is handed on to it, so that nobody changes the truck by scrolling.
    /// </summary>
    public class Slide : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler
    {
        private const float Knob = 22f;

        private Image _track, _fill, _mark, _knob;
        private float _wide, _high, _share = -1f, _marked = -1f;
        private bool _mine;

        /// <summary>0 at the left to 1 at the right, wanted by a finger. What becomes of it is told by <see cref="Show"/>.</summary>
        public event Action<float> Turned;

        public RectTransform Rect => (RectTransform)transform;

        public static Slide Make(Transform parent, string name)
        {
            Image touch = Ui.Draw(parent, Shape.Fill, Look.Nothing, name);
            touch.raycastTarget = true;
            var slide = touch.gameObject.AddComponent<Slide>();
            slide._track = Ui.Draw(touch.transform, Shape.Fill, Look.Track, "Track");
            slide._fill = Ui.Draw(touch.transform, Shape.Fill, Look.Signal, "Value");
            slide._mark = Ui.Draw(touch.transform, Shape.Fill, Look.Quiet, "Ready-made");
            slide._mark.gameObject.SetActive(false);
            slide._knob = Ui.Draw(touch.transform, Shape.Disc, Look.Text, "Knob");
            return slide;
        }

        public void Arrange(float x, float y, float width, float height)
        {
            _wide = width;
            _high = height;
            Ui.At(Rect, x, y, width, height);
            Ui.At(_track, Knob * 0.5f, height * 0.5f - 2f, width - Knob, 4f);
            float share = _share, marked = _marked;
            _share = _marked = -1f;
            Show(Mathf.Max(0f, share), marked);
        }

        /// <param name="share">Where the value is, 0 to 1.</param>
        /// <param name="marked">Where the ready-made value is, or below 0 for none.</param>
        public void Show(float share, float marked)
        {
            float from = Knob * 0.5f, way = _wide - Knob;
            if (Mathf.Abs(share - _share) > 0.0005f)
            {
                _share = share;
                Ui.At(_fill, from, _high * 0.5f - 2f, way * share, 4f);
                Ui.Middle(_knob.rectTransform, from + way * share, _high * 0.5f, Knob, Knob);
            }
            if (marked == _marked) return;
            _marked = marked;
            _mark.gameObject.SetActive(marked >= 0f);
            Ui.At(_mark, from + way * Mathf.Max(0f, marked) - 1f, _high * 0.5f - 9f, 2f, 18f);
        }

        public void OnPointerDown(PointerEventData e) => _mine = false;
        public void OnPointerUp(PointerEventData e) => _mine = false;
        public void OnInitializePotentialDrag(PointerEventData e) => _mine = false;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && !e.dragging) Take(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            Vector2 way = e.position - e.pressPosition;
            _mine = e.button == PointerEventData.InputButton.Left && Mathf.Abs(way.x) >= Mathf.Abs(way.y);
            if (_mine) return;
            GameObject list = ExecuteEvents.GetEventHandler<IBeginDragHandler>(transform.parent.gameObject);
            if (list == null) return;
            e.pointerDrag = list;
            ExecuteEvents.Execute(list, e, ExecuteEvents.initializePotentialDrag);
            ExecuteEvents.Execute(list, e, ExecuteEvents.beginDragHandler);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_mine) Take(e);
        }

        private void Take(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, e.position, e.pressEventCamera, out Vector2 p)) return;
            Turned?.Invoke(Mathf.Clamp01((p.x - Rect.rect.xMin - Knob * 0.5f) / (_wide - Knob)));
        }
    }
}
