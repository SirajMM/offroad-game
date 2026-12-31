using System;
using Offroad.Core;
using Offroad.Saving;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The trailer in the game: whether there is one, what the driver can do with it now, and keeping it between sessions. On trial:
    /// switched on by a line in the settings of development builds. docs/plans/trailer.md.
    /// </summary>
    [DefaultExecutionOrder(110)] // after GameSave has set the truck down
    public class TrailerUse : MonoBehaviour
    {
        public enum Offer { None, Closer, HookUp, LetGo, StandUp }

        private const float Near = 8f, Slow = 0.3f, Safe = 2f; // m; m/s; degrees before it would tip
        private static readonly Vector3 Home = new Vector3(-12f, 0f, -18f); // beside where a new game starts

        public TruckController truck;
        public TrackLook look;
        /// <summary>The ground of the large map, on trial, which keeps some under the trailer; null where all of the land is there.</summary>
        [NonSerialized] public WorldStream stream;
        /// <summary>The tyres of the trailer, when they are not the same as the truck's. It has the pressure the truck has either way.</summary>
        public TyreConfig tyre;
        /// <summary>Null while the setting is off.</summary>
        public TrailerController Trailer { get; private set; }
        /// <summary>Something the player should know.</summary>
        public event Action<string> Tell;
        /// <summary>It was hooked up, let go, set upright or lost, and stands still again by now: worth saving. GameSave saves both at once.</summary>
        public event Action Settled;

        private TrailerSave _saved; // where it was before, while there is none here
        private float _settles = float.MaxValue;
        private bool _started;

        public static TrailerUse Add(GameObject game, TruckController truck, TrackLook look, WorldStream stream = null)
        {
            var use = game.AddComponent<TrailerUse>();
            use.truck = truck;
            use.look = look;
            use.stream = stream;
            return use;
        }

        /// <summary>What a coupled trailer does to the truck, N, in its axes. The truck is set down with it, before the trailer is there.</summary>
        public Vector3 Pull => Options.Is(Option.Trailer) && _saved != null && _saved.Coupled ? new Vector3(_saved.PullX, _saved.PullY, _saved.PullZ) : Vector3.zero;

        private void OnEnable() => Options.Changed += Follow;
        private void OnDisable() => Options.Changed -= Follow;

        private void Start()
        {
            _started = true;
            Follow();
        }

        private void Follow()
        {
            if (!_started || truck == null) return;
            bool on = Options.Is(Option.Trailer);
            if (on == (Trailer != null)) return;
            if (on)
            {
                TrailerSpec spec = TrailerSpec.Cargo(tyre ?? truck.tyre);
                spec.Tyre.Pressure = truck.tyre.Pressure;
                GripByLoad.Choose(spec.Tyre);
                Trailer = TrailerBuilder.Build(spec, look, truck.defaultSurface);
                Trailer.CameOff += Lost;
                if (NewInterface.CanChange) Trailer.LetWinch(); // docs/plans/winch-moving.md
                PutBack();
            }
            else
            {
                _saved = Trailer.Collect(truck);
                if (stream != null) stream.LetGo(Trailer.Body); // at once: in the menu there are no steps in which it would notice
                Destroy(Trailer.gameObject);
                Trailer = null;
                Settled?.Invoke();
            }
        }

        /// <summary>Has it stand where it was. Does nothing while there is none: then it is built later, when this part starts or the setting is switched on.</summary>
        public void PutBack()
        {
            if (Trailer == null) return;
            TrailerSave s = _saved;
            bool usable = TrailerSave.Usable(s);
            if (usable) Ground(s.Coupled ? truck.transform.TransformPoint(new Vector3(s.X, s.Y, s.Z)) : new Vector3(s.X, s.Y, s.Z));
            bool good = usable && Trailer.Restore(s, truck, TrailerBuilder.Hitch);
            if (!good)
            {
                if (s != null && s.Placed) Debug.LogWarning("Saved trailer: something is in its way now, so it stands at the start.");
                Ground(Home);
                Trailer.PutDown(Home, 0f);
            }
            _settles = 0f;
        }

        /// <summary>From here on there is ground under the trailer, first at this place and then wherever it is.</summary>
        private void Ground(Vector3 at)
        {
            if (stream != null) stream.Hold(Trailer.Body, at);
        }

        /// <summary>What the button does now.</summary>
        public Offer Now
        {
            get
            {
                if (Trailer == null) return Offer.None;
                if (Trailer.Coupled) return Offer.LetGo;
                float away = Away;
                if (away > Near) return Offer.None;
                if (Trailer.transform.up.y < 0.7f) return Offer.StandUp;
                if (away <= TrailerController.Reach) return Offer.HookUp;
                return Trailer.OnItsTail ? Offer.StandUp : Offer.Closer;
            }
        }

        /// <summary>It stands somewhere by itself. The maps show where.</summary>
        public bool Alone => Trailer != null && !Trailer.Coupled;

        /// <summary>From the hook to the ring, m.</summary>
        public float Away => Vector3.Distance(truck.transform.TransformPoint(TrailerBuilder.Hitch), Trailer.Eye);

        /// <summary>The driver presses the button.</summary>
        public void Press()
        {
            Offer now = Now;
            if (now == Offer.None) return;
            if (now == Offer.Closer) { Tell?.Invoke(string.Format(Texts.BackUp, Away.ToString("0.0"))); return; }
            if (Mathf.Abs(truck.State.Speed) > Slow) { Tell?.Invoke(Texts.StopFirst); return; }
            if (now == Offer.LetGo && Trailer.Locked && Trailer.NoseUp > Trailer.TipsAt - Safe) { Tell?.Invoke(Texts.TooSteep); return; }
            if (now == Offer.LetGo) Trailer.Uncouple();
            else if (now == Offer.StandUp || Trailer.OnItsTail) // also with its ring in reach: coming down from its tail while it is pulled in, its drawbar would hit the truck
            {
                if (Trailer.StandUp(truck, TrailerBuilder.Hitch)) now = Offer.HookUp; // now, for on a slope it would tip again before the driver could
                else if (Away <= TrailerController.Reach) now = Offer.StandUp;
                else { Tell?.Invoke(string.Format(Texts.TrailerUpAway, Away.ToString("0.0"))); _settles = Time.unscaledTime + 3f; return; }
            }
            else if (!Trailer.Couple(truck, TrailerBuilder.Hitch)) { Tell?.Invoke(Vector3.Angle(Trailer.transform.forward, truck.transform.forward) > TrailerController.Askew ? Texts.NotStraight : Texts.StopFirst); return; }
            Tell?.Invoke(now == Offer.LetGo ? Texts.TrailerOff : now == Offer.StandUp ? Texts.TrailerUp : Texts.TrailerOn);
            _settles = Time.unscaledTime + 3f; // when it hangs on the hook, or stands on its leg
        }

        private void Lost()
        {
            _settles = 0f;
            Tell?.Invoke(Texts.TrailerLost);
        }

        // Saving. GameSave keeps it in the file of the truck, so that both are of the same moment.

        /// <summary>What was saved. Before the truck is set down.</summary>
        public void Give(TrailerSave saved) => _saved = saved;

        /// <summary>What is worth keeping now; while the setting is off, what was there before.</summary>
        public TrailerSave Collect() => Trailer != null ? Trailer.Collect(truck) : _saved ?? new TrailerSave();

        /// <summary>Whether two states differ only by the trembling of a parked one. Then nothing has to be written.</summary>
        public static bool Alike(TrailerSave a, TrailerSave b)
        {
            if (a.Placed != b.Placed || a.Coupled != b.Coupled || a.Load != b.Load || a.Sink.Length != b.Sink.Length || a.Stretch.Length != b.Stretch.Length) return false;
            for (int i = 0; i < a.Sink.Length; i++) if (Mathf.Abs(a.Sink[i] - b.Sink[i]) > 0.005f) return false;
            return (new Vector3(a.X, a.Y, a.Z) - new Vector3(b.X, b.Y, b.Z)).sqrMagnitude < 0.01f * 0.01f && Quaternion.Angle(new Quaternion(a.TurnX, a.TurnY, a.TurnZ, a.TurnW), new Quaternion(b.TurnX, b.TurnY, b.TurnZ, b.TurnW)) < 0.2f
                && (new Vector3(a.PullX, a.PullY, a.PullZ) - new Vector3(b.PullX, b.PullY, b.PullZ)).sqrMagnitude < 100f * 100f;
        }

        private void LateUpdate()
        {
            if (Trailer != null)
            {
                Trailer.Ruts = truck.Ruts; // the player can switch them at any time
                Trailer.spec.Tyre.Pressure = truck.tyre.Pressure; // and let air out in the setup
            }
            if (Time.unscaledTime < _settles) return;
            _settles = float.MaxValue;
            Settled?.Invoke();
        }
    }
}
