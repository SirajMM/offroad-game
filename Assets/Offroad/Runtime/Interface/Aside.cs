using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// Moves the picture to the left while a page is written at its right, so the truck is seen beside it and not under it. The camera
    /// stays where it is and looks where it looked; only what it draws is shifted.
    /// </summary>
    public class Aside
    {
        private const float Speed = 1.1f; // of the screen's width in a second

        private readonly Camera _view;
        private float _now;

        public Aside(Camera view) => _view = view;

        /// <summary>By how much, as a share of the width of the screen.</summary>
        public float Wanted { get; set; }

        public void Step(float seconds)
        {
            if (_now == Wanted) return;
            Set(Options.Is(Option.LessMovement) ? Wanted : Mathf.MoveTowards(_now, Wanted, Speed * seconds));
        }

        /// <summary>At once, for another shape of the screen or none at all.</summary>
        public void Set(float shift)
        {
            _now = shift;
            _view.ResetProjectionMatrix();
            if (shift == 0f) return;
            Matrix4x4 m = _view.projectionMatrix;
            m.m02 += shift * 2f; // the picture goes from -1 to 1
            _view.projectionMatrix = m;
        }
    }
}
