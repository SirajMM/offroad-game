using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Runs the delivery jobs in the game: what the cargo feels, loading, the way to the goal and the money.</summary>
    public class DeliveryRun : MonoBehaviour
    {
        public TruckController truck;
        public CargoBed bed;
        public Land land;
        public Jobs jobs;
        /// <summary>Null in releases, while the trailer is on trial.</summary>
        public TrailerUse trailer;
        /// <summary>On trial: with a trailer on the hook the cargo goes onto it. Third choice of its line in the settings, or a test. docs/plans/trailer-delivery.md.</summary>
        public static bool ToTrailer { get => _toTrailer || Options.Get(Option.Trailer) == 2; set => _toTrailer = value; }
        private static bool _toTrailer;
        /// <summary>The cargo of this job lies on the trailer, or is being put there.</summary>
        public bool OnTrailer { get; private set; }

        public readonly Delivery Delivery = new Delivery();
        /// <summary>Where the way leads: to the goal, or first to the trailer that was left behind with the cargo. Null without a job.</summary>
        public Stop Next => LeftBehind && _left != null ? _left : Delivery.Goal;
        /// <summary>The way there, from the truck. Two lists take turns: another one than before means that it was worked out anew. Do not keep it.</summary>
        public List<Jobs.Way> Way { get; private set; }
        public float WayLength { get; private set; }
        /// <summary>A job was taken, went a stage further or ended, or the truck was put back up.</summary>
        public event Action Changed;

        private Rigidbody _body;
        private TrailerController _towed; // the one that was there in the last step
        private Vector3 _velocity, _earlier; // one step ago, and two
        private float _quiet, _nextLook;
        private Stop _left; // the trailer that was left behind with the cargo
        private int[] _best;
        private List<Jobs.Way> _way = new List<Jobs.Way>(), _spare = new List<Jobs.Way>();

        private void Start()
        {
            _body = truck.GetComponent<Rigidbody>();
            _best = new int[jobs.All.Length];
        }

        /// <summary>What was earned before.</summary>
        /// <param name="best">The best pay for a job, by its ID.</param>
        public void SetProgress(int money, int done, Func<string, int> best)
        {
            Delivery.Money = money;
            Delivery.Done = done;
            for (int i = 0; i < _best.Length; i++) _best[i] = best(jobs.All[i].Id);
        }

        /// <summary>Goes on with a job from an earlier session, with the cargo back on the bed. Without a job there is none.</summary>
        /// <param name="onTrailer">It lies on the trailer, which may be set down later than this.</param>
        public void Resume(Job job, bool loaded, float condition, float clock, int tows, bool onTrailer = false)
        {
            if (Delivery.HasCargo || Delivery.Stage == Stage.Loading) Empty();
            Way = null;
            if (job == null) { Delivery.GiveUp(); return; }
            Delivery.Resume(job, loaded, condition, clock, tows);
            OnTrailer = loaded && onTrailer;
            if (loaded) Show(job.Cargo, 1f);
            Moved(0.5f);
        }

        public int Best(int job) => _best == null ? 0 : _best[job];

        public void Take(Job job)
        {
            if (!Delivery.Take(job)) return;
            bed.Clear();
            _nextLook = 0f;
            Changed?.Invoke();
        }

        public void GiveUp()
        {
            if (Delivery.HasCargo || Delivery.Stage == Stage.Loading) Empty(); // also what was put there so far
            Delivery.GiveUp();
            Way = null;
            Changed?.Invoke();
        }

        /// <summary>The truck was put back on its wheels.</summary>
        public void Towed()
        {
            Delivery.Towed();
            Moved();
            Changed?.Invoke();
        }

        /// <summary>The truck was moved by hand; the cargo must not feel that.</summary>
        /// <param name="quiet">Seconds; the usual ones are for a truck set down from above.</param>
        public void Moved(float quiet = 2.5f)
        {
            _quiet = quiet;
            Delivery.State?.Settle();
            bed.MakeRoom();
            _nextLook = 0f;
        }

        public bool CanHandle
        {
            get
            {
                (Vector3 at, float speed) = Carrier(ByTrailer);
                return Delivery.CanHandle(at.x, at.z, speed);
            }
        }

        /// <summary>The trailer carries the cargo of this job, or would if it were loaded now.</summary>
        public bool ByTrailer => Delivery.HasCargo || Delivery.Stage == Stage.Loading ? OnTrailer : Suits(Delivery.Job);

        /// <summary>The cargo lies on a trailer that does not hang on the hook.</summary>
        public bool LeftBehind => Delivery.HasCargo && OnTrailer && (Trailer == null || !Trailer.Locked);

        /// <summary>What carries the cargo is at the goal, whether it stands still or not.</summary>
        public bool CarrierThere
        {
            get
            {
                (Vector3 at, float _) = Carrier(ByTrailer);
                return Delivery.Goal != null && Delivery.Goal.Near(at.x, at.z);
            }
        }

        public void Handle()
        {
            if (!CanHandle) return;
            if (!Delivery.HasCargo) OnTrailer = Suits(Delivery.Job);
            (Vector3 at, float speed) = Carrier(OnTrailer);
            Delivery.Handle(at.x, at.z, speed);
        }

        // The trailer, on trial. What carries the cargo has to stand at the place, and a trailer only counts on the hook.

        private TrailerController Trailer => trailer != null ? trailer.Trailer : null;

        /// <summary>Whether this job would be loaded onto the trailer now.</summary>
        public bool Suits(Job job) => Hooked && job != null && job.With(land, Trailer.spec.MostLoad) == Towing.Can;

        /// <summary>There is a trailer, and it takes the cargo of jobs.</summary>
        public bool TrailerForJobs => ToTrailer && Trailer != null;

        private bool Hooked => TrailerForJobs && Trailer.Locked;

        /// <summary>Why the job under way goes onto the truck though the trailer is there; Can when it does not.</summary>
        public Towing Against => Hooked && Delivery.Job != null && !OnTrailer ? Delivery.Job.With(land, Trailer.spec.MostLoad) : Towing.Can;

        /// <summary>The same for any job, before it is taken. Can when there is no trailer for jobs.</summary>
        public Towing Hinders(Job job) => TrailerForJobs ? job.With(land, Trailer.spec.MostLoad) : Towing.Can;

        /// <summary>Where that which carries the cargo is, and how fast. Without its truck a trailer counts as driven off.</summary>
        private (Vector3 At, float Speed) Carrier(bool towed)
            => !towed ? (truck.transform.position, truck.Speed) : Trailer != null && Trailer.Locked ? (Trailer.transform.position, truck.Speed) : (truck.transform.position, float.PositiveInfinity);

        private void Show(Cargo cargo, float part)
        {
            if (!OnTrailer) bed.Show(cargo, part);
            else if (Trailer != null) TrailerBed.Of(Trailer, bed).Show(cargo, part); // otherwise when it is there, see Follow
        }

        private void Empty(bool spills = false)
        {
            if (!OnTrailer) { if (spills) bed.Spill(); else bed.Clear(); return; }
            OnTrailer = false;
            if (Trailer == null) return;
            TrailerBed on = TrailerBed.Of(Trailer, bed);
            if (spills) on.Spill(); else on.Clear();
        }

        /// <summary>The trailer comes after the truck at a start, and goes and comes with its setting.</summary>
        private void Follow()
        {
            TrailerController now = Trailer;
            if (now == _towed) return;
            _towed = now;
            if (now == null) return;
            now.PlacedByHand += () =>
            {
                if (!OnTrailer || !Delivery.HasCargo) return;
                Show(Delivery.Job.Cargo, 1f);
                Moved();
            };
            if (!OnTrailer || !Delivery.HasCargo) return;
            Show(Delivery.Job.Cargo, 1f);
            Moved(0.5f);
        }

        private void FixedUpdate()
        {
            Follow();
            bool towed = OnTrailer && _towed != null;
            Transform t = towed ? _towed.transform : truck.transform;
            Vector3 velocity = towed ? _towed.Body.GetPointVelocity(t.TransformPoint(TrailerBed.Middle(_towed.spec, Delivery.Job.Cargo))) : _body.GetPointVelocity(t.TransformPoint(truck.loadPosition));
            _quiet -= Time.fixedDeltaTime;
            if (_quiet <= 0f && Delivery.State != null && towed == OnTrailer) // a trailer that is not there feels nothing
            {
                // What lies on the bed feels gravity less the truck's own acceleration there.
                // On the trailer over two steps: rolling down sand with a load it trembles from side to side with every step, up to 1 g
                // to and fro, which is the arithmetic and no knock. docs/technical-debt.md, D33.
                Vector3 change = towed ? (velocity - _earlier) * 0.5f : velocity - _velocity;
                Vector3 felt = (Physics.gravity - change / Time.fixedDeltaTime) / Mathx.Gravity;
                LooseLoad loose = towed ? null : truck.Loose;
                Delivery.State.Step(Vector3.Dot(felt, t.forward), Vector3.Dot(felt, t.right), -Vector3.Dot(felt, t.up), Time.fixedDeltaTime, loose != null && loose.Sliding);
                if (loose != null) Delivery.State.Knock(loose.Knock); // each step has its own, 0 when there was none
            }
            _earlier = _velocity;
            _velocity = velocity;

            Stage before = Delivery.Stage;
            Job job = Delivery.Job;
            (Vector3 at, float speed) = Carrier(OnTrailer);
            Delivery.Step(at.x, at.z, speed, Time.fixedDeltaTime);
            if (Delivery.Stage == Stage.Loading) Show(job.Cargo, Delivery.Progress);
            else if (Delivery.Stage == Stage.Unloading) Show(job.Cargo, 1f - Delivery.Progress);
            if (Delivery.Stage == before) return;

            _nextLook = 0f;
            if (Delivery.Stage == Stage.Carrying) Show(job.Cargo, 1f); // loaded, or drove off while unloading
            if (Delivery.Stage == Stage.ToPickup) Empty();             // drove off while loading
            if (Delivery.Stage == Stage.Free && Delivery.Last != null)
            {
                Empty(Delivery.Last.Lost);
                Way = null;
                int index = Array.IndexOf(jobs.All, job);
                _best[index] = Mathf.Max(_best[index], Delivery.Last.Total);
            }
            Changed?.Invoke();
        }

        private void Update()
        {
            if (Delivery.Goal == null || Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + 0.5f;
            Vector3 p = truck.transform.position;
            Place place = land.At(p.x, p.z);
            (int route, float along) = place.Road > 0f ? (place.Route, place.Along) : (-1, place.Along);
            // Far from the field, the way begins at the nearest road.
            if (route < 0 && land.IsLarge && !land.OnField(p.x, p.z)) (route, along) = land.NearestRoad(p.x, p.z);
            (_way, _spare) = (_spare, _way);
            LookForTrailer();
            jobs.Path(p.x, p.z, route, along, Next, _way, place.Road > 0f ? Ahead(land.Routes[route], along) : 0);
            Way = _way;
            WayLength = Jobs.Length(_way);
        }

        /// <summary>A trailer that stands still is looked up once, so that this makes no garbage while it stands.</summary>
        private void LookForTrailer()
        {
            if (!LeftBehind || Trailer == null) { _left = null; return; }
            Vector3 at = Trailer.transform.position;
            if (_left == null || Mathf.Abs(_left.X - at.x) + Mathf.Abs(_left.Z - at.z) > 1f) _left = new Stop(Texts.Trailer, at.x, at.z, land);
        }

        /// <summary>With a trailer on the hook nobody turns round on a road: 1 when it looks along the road, -1 when against it, 0 without one.</summary>
        private int Ahead(Route road, float along)
        {
            if (Trailer == null || !Trailer.Locked) return 0;
            road.Sample(along, out _, out _, out _, out float dx, out float dz);
            Vector3 forward = truck.transform.forward;
            return forward.x * dx + forward.z * dz > 0f ? 1 : -1;
        }
    }
}
