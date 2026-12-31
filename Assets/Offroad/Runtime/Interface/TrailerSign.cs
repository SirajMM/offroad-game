using System;
using UnityEngine;
using UnityEngine.UI;

namespace Offroad
{
    /// <summary>
    /// On trial: a sign on a map for something that stands about: the trailer while it does not hang on the hook, yellow with the cargo of a job on it, else quiet; and the truck to pull out,
    /// until it is free.
    /// </summary>
    public class TrailerSign
    {
        private readonly Func<(bool Shown, bool Loaded, Vector3 At)> _now;
        private readonly RectTransform _disc;
        private readonly Image _ring, _icon;
        private readonly float _size;

        public static TrailerSign OfTrailer(DeliveryRun run, Transform parent, float size) => new TrailerSign(() =>
        {
            TrailerUse use = run.trailer;
            return use != null && use.Alone ? (true, run.LeftBehind, use.Trailer.transform.position) : default;
        }, parent, size, Shape.HookUp, "Trailer sign");

        public static TrailerSign OfStuck(RouteMap map, Transform parent, float size) => new TrailerSign(() =>
        {
            StuckTruck stuck = map.stuck;
            return stuck != null && stuck.There && !stuck.Free ? (true, false, stuck.Truck.transform.position) : default;
        }, parent, size, Shape.Hook, "Stuck truck sign");

        private TrailerSign(Func<(bool, bool, Vector3)> now, Transform parent, float size, Shape icon, string name)
        {
            _now = now;
            _size = size;
            Image disc = Ui.Draw(parent, Shape.Disc, Look.Ground, name);
            _disc = disc.rectTransform;
            _ring = Ui.Draw(_disc, Shape.Ring, Look.Text);
            _icon = Ui.Draw(_disc, icon, Look.Text);
            Ui.Middle(_icon.rectTransform, size * 0.5f, size * 0.5f, size * 0.62f, size * 0.62f);
            _disc.gameObject.SetActive(false);
        }

        public bool Shown { get; private set; }
        /// <summary>The cargo of the job lies on it.</summary>
        public bool Loaded { get; private set; }
        /// <summary>m on the land.</summary>
        public Vector2 At { get; private set; }

        /// <summary>Looks where it is. True when that is not what the sign says; then it has to be put there.</summary>
        public bool Changed()
        {
            (bool shown, bool loaded, Vector3 p) = _now();
            Vector2 at = shown ? new Vector2(p.x, p.z) : At;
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
