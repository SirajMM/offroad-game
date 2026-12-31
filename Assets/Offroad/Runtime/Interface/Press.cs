using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>What a button looks like in each of its states.</summary>
    public struct PressLook
    {
        public Color Face, Edge, Mark, LitFace, LitEdge, LitMark;

        /// <summary>The one main thing to do on a page.</summary>
        public static readonly PressLook Main = new PressLook { Face = Look.Signal, Edge = Look.Nothing, Mark = Look.OnSignal, LitFace = Look.Signal, LitEdge = Look.Nothing, LitMark = Look.OnSignal };
        /// <summary>The others: only words, until they are touched.</summary>
        public static readonly PressLook Calm = new PressLook { Face = Look.Nothing, Edge = Look.Nothing, Mark = Look.Text, LitFace = Look.Panel, LitEdge = Look.Signal, LitMark = Look.Signal };
        public static readonly PressLook Plate = new PressLook { Face = Look.Panel, Edge = Look.Border, Mark = Look.Text, LitFace = Look.Signal, LitEdge = Look.Signal, LitMark = Look.OnSignal };

        /// <summary>An entry of a list; chosen it gets a bright edge.</summary>
        public static readonly PressLook Card = new PressLook { Face = Look.Card, Edge = Look.Nothing, Mark = Look.Text, LitFace = Look.Card, LitEdge = Look.Signal, LitMark = Look.Text };
        /// <summary>For what cannot be taken back.</summary>
        public static readonly PressLook Danger = new PressLook { Face = Look.DeepDanger, Edge = Look.Danger, Mark = Look.Text, LitFace = Look.DeepDanger, LitEdge = Look.Danger, LitMark = Look.Text };

        /// <summary>A round one over the picture, with a lamp of this colour.</summary>
        public static PressLook Lamp(Color lit) => new PressLook { Face = Look.Glass, Edge = Look.StrongBorder, Mark = Look.Text, LitFace = Look.Glass, LitEdge = lit, LitMark = lit };
    }

    /// <summary>
    /// A button for any finger, through Unity's event system. It answers when the finger is lifted on it, so a touch by mistake can be
    /// taken back by sliding off.
    /// </summary>
    public class Press : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        private Image _face, _edge;
        private Graphic[] _marks = Array.Empty<Graphic>();
        private PressLook _look;
        private bool _lit, _held, _shut;

        public event Action Pressed;
        /// <summary>Some button was pressed, for whoever makes it heard.</summary>
        public static event Action Any;

        public RectTransform Rect => (RectTransform)transform;
        public Image Face => _face;
        public Image Edge => _edge;

        /// <param name="round">A disc and not a plate.</param>
        public static Press Make(Transform parent, string name, PressLook look, bool round = false)
        {
            Image face = Ui.Draw(parent, round ? Shape.Disc : Shape.Panel, look.Face, name);
            face.raycastTarget = true;
            var press = face.gameObject.AddComponent<Press>();
            press._face = face;
            press._edge = Ui.Draw(face.transform, round ? Shape.Ring : Shape.Edge, look.Edge);
            press._look = look;
            return press;
        }

        /// <summary>What takes the colour of the button's words.</summary>
        public Press Marks(params Graphic[] marks)
        {
            _marks = marks;
            Paint();
            return this;
        }

        /// <summary>On, for a switch; chosen, for one of several.</summary>
        public bool Lit
        {
            get => _lit;
            set { if (_lit != value) { _lit = value; Paint(); } }
        }

        /// <summary>Cannot be used now, and looks like it. The page says why.</summary>
        public bool Shut
        {
            get => _shut;
            set { if (_shut != value) { _shut = value; Paint(); } }
        }

        private void Paint()
        {
            if (_shut)
            {
                _face.color = Look.Nothing;
                _edge.color = Look.Border;
                foreach (Graphic mark in _marks) mark.color = Look.Quiet;
                return;
            }
            Color face = _lit ? _look.LitFace : _look.Face;
            if (_held) face = face.a < 0.02f ? Look.Held : Color.Lerp(face, Color.white, face.a > 0.99f ? 0.3f : 0.06f);
            _face.color = face;
            _edge.color = _lit ? _look.LitEdge : _look.Edge;
            foreach (Graphic mark in _marks) mark.color = _lit ? _look.LitMark : _look.Mark;
        }

        public void OnPointerDown(PointerEventData e) => Hold(e.button == PointerEventData.InputButton.Left);
        public void OnPointerUp(PointerEventData e) => Hold(false);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || _shut) return;
            Any?.Invoke();
            Pressed?.Invoke();
        }

        private void Hold(bool held)
        {
            if (_held == held) return;
            _held = held;
            Paint();
        }

        private void OnDisable() => Hold(false); // a page that closes gets no word of the finger leaving
    }
}
