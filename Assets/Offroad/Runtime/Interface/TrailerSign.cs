using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>On trial: the sign for the trailer on a map, while it does not hang on the hook. Yellow with the cargo of a job on it, else quiet.</summary>
    public class TrailerSign
    {
        private readonly DeliveryRun _run;
        private readonly RectTransform _disc;
        private readonly Image _ring, _icon;
        private readonly float _size;

        public TrailerSign(DeliveryRun run, Transform parent, float size)
        {
            _run = run;
            _size = size;
            Image disc = Ui.Draw(parent, Shape.Disc, Look.Ground, "Trailer sign");
            _disc = disc.rectTransform;
            _ring = Ui.Draw(_disc, Shape.Ring, Look.Text);
            _icon = Ui.Draw(_disc, Shape.HookUp, Look.Text);
            Ui.Middle(_icon.rectTransform, size * 0.5f, size * 0.5f, size * 0.62f, size * 0.62f);
            _disc.gameObject.SetActive(false);
        }

        public bool Shown { get; private set; }
        /// <summary>The cargo of the job lies on it.</summary>
        public bool Loaded { get; private set; }
        /// <summary>m on the land.</summary>
        public Vector2 At { get; private set; }

        /// <summary>Looks where the trailer is. True when that is not what the sign says; then it has to be put there.</summary>
        public bool Changed()
        {
            TrailerUse use = _run.trailer;
            bool shown = use != null && use.Alone, loaded = shown && _run.LeftBehind;
            Vector2 at = At;
            if (shown)
            {
                Vector3 p = use.Trailer.transform.position;
                at = new Vector2(p.x, p.z);
            }
            if (shown == Shown && loaded == Loaded && (at - At).sqrMagnitude < 0.5f * 0.5f) return false;
            if (shown != Shown) _disc.gameObject.SetActive(shown);
            if (loaded != Loaded) _ring.color = _icon.color = loaded ? Look.Signal : Look.Text;
            (Shown, Loaded, At) = (shown, loaded, at);
            return true;
        }

        /// <param name="middle">Points from the top left of what it lies on.</param>
        public void Put(Vector2 middle) => Ui.Middle(_disc, middle.x, middle.y, _size, _size);
    }
}
