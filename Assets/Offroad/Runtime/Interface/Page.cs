using UnityEngine;

namespace Offroad
{
    /// <summary>A page over the picture. Closed it is switched off and costs nothing. It comes and goes softly, or at once with less movement.</summary>
    public abstract class Page
    {
        private readonly Canvas _canvas;
        private readonly CanvasGroup _group;

        protected readonly ScreenArea Area;
        /// <summary>Behind the safe area: the whole screen, for what darkens the picture.</summary>
        protected readonly RectTransform Whole;
        protected readonly RectTransform Inside;

        protected Page(ScreenArea screen, string name, int order)
        {
            Area = screen;
            _canvas = screen.Add(name, order, out RectTransform inside);
            Inside = inside;
            Whole = Ui.Child("Whole", _canvas.transform);
            Whole.SetAsFirstSibling();
            _group = _canvas.gameObject.AddComponent<CanvasGroup>();
            _canvas.gameObject.SetActive(false);
        }

        public bool Open { get; private set; }
        /// <summary>For the tests: everything that belongs to it.</summary>
        public Transform Root => _canvas.transform;

        /// <param name="open">Opened again, it is filled with what is true now.</param>
        public void Show(bool open)
        {
            if (open)
            {
                Arrange();
                Fill();
                if (!Open) _group.alpha = Options.Is(Option.LessMovement) ? 1f : Mathf.Min(_group.alpha, 0.3f);
                _canvas.gameObject.SetActive(true);
            }
            Open = open;
            _group.blocksRaycasts = open; // what fades away does not take a finger any more
            if (!open && Options.Is(Option.LessMovement)) End();
        }

        /// <summary>Once in each frame, also while time stands still.</summary>
        public void Step(float seconds)
        {
            if (!_canvas.gameObject.activeSelf) return;
            float to = Open ? 1f : 0f;
            if (_group.alpha != to) _group.alpha = Mathf.MoveTowards(_group.alpha, to, seconds / Look.Fade);
            if (!Open && _group.alpha <= 0f) End();
            else if (Open) Tick();
        }

        /// <summary>No more fading: as it will be.</summary>
        public void Settle()
        {
            _group.alpha = Open ? 1f : 0f;
            if (!Open) End();
        }

        private void End()
        {
            _group.alpha = 0f;
            _canvas.gameObject.SetActive(false);
        }

        /// <summary>Puts everything in its place for this size of screen and text.</summary>
        public abstract void Arrange();
        /// <summary>Writes what the page says about the game.</summary>
        protected virtual void Fill() { }
        /// <summary>For what moves on the open page.</summary>
        protected virtual void Tick() { }
    }
}
