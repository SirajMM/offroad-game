using UnityEngine;

namespace Offroad
{
    /// <summary>Lets pieces of a page come and go softly. What goes takes no finger any more; what is gone costs nothing.</summary>
    public class Fader
    {
        private readonly GameObject[] _pieces;
        private readonly CanvasGroup[] _groups;
        private float _seen = 1f;

        public Fader(params RectTransform[] pieces)
        {
            _pieces = new GameObject[pieces.Length];
            _groups = new CanvasGroup[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                _pieces[i] = pieces[i].gameObject;
                _groups[i] = _pieces[i].AddComponent<CanvasGroup>();
            }
        }

        /// <summary>Once in each frame.</summary>
        /// <param name="seconds">Since the last one.</param>
        public void Show(bool wanted, float seconds)
        {
            float seen = Options.Is(Option.LessMovement) ? wanted ? 1f : 0f : Mathf.MoveTowards(_seen, wanted ? 1f : 0f, seconds / Look.Fade);
            if (seen == _seen && _groups[0].blocksRaycasts == wanted) return;
            _seen = seen;
            for (int i = 0; i < _pieces.Length; i++)
            {
                _groups[i].alpha = seen;
                _groups[i].blocksRaycasts = wanted;
                if (_pieces[i].activeSelf != seen > 0f) _pieces[i].SetActive(seen > 0f);
            }
        }
    }
}
