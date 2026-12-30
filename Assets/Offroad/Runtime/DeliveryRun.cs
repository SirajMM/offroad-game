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

        public readonly Delivery Delivery = new Delivery();
        /// <summary>The way to the goal, from the truck. Two lists take turns: another one than before means that it was worked out anew. Do not keep it.</summary>
        public List<Jobs.Way> Way { get; private set; }
        public float WayLength { get; private set; }
        /// <summary>A job was taken, went a stage further or ended, or the truck was put back up.</summary>
        public event Action Changed;

        private Rigidbody _body;
        private Vector3 _velocity;
        private float _quiet, _nextLook;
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
        public void Resume(Job job, bool loaded, float condition, float clock, int tows)
        {
            if (Delivery.HasCargo || Delivery.Stage == Stage.Loading) bed.Clear();
            Way = null;
            if (job == null) { Delivery.GiveUp(); return; }
            Delivery.Resume(job, loaded, condition, clock, tows);
            if (loaded) bed.Show(job.Cargo, 1f);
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
            if (Delivery.HasCargo) bed.Clear();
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
            _nextLook = 0f;
        }

        public bool CanHandle => Delivery.CanHandle(truck.transform.position.x, truck.transform.position.z, truck.Speed);

        public void Handle() => Delivery.Handle(truck.transform.position.x, truck.transform.position.z, truck.Speed);

        private void FixedUpdate()
        {
            Transform t = truck.transform;
            Vector3 velocity = _body.GetPointVelocity(t.TransformPoint(truck.loadPosition));
            _quiet -= Time.fixedDeltaTime;
            if (_quiet <= 0f && Delivery.State != null)
            {
                // What lies on the bed feels gravity less the truck's own acceleration there.
                Vector3 felt = (Physics.gravity - (velocity - _velocity) / Time.fixedDeltaTime) / Mathx.Gravity;
                LooseLoad loose = truck.Loose;
                Delivery.State.Step(Vector3.Dot(felt, t.forward), Vector3.Dot(felt, t.right), -Vector3.Dot(felt, t.up), Time.fixedDeltaTime, loose != null && loose.Sliding);
                if (loose != null) Delivery.State.Knock(loose.Knock); // each step has its own, 0 when there was none
            }
            _velocity = velocity;

            Stage before = Delivery.Stage;
            Job job = Delivery.Job;
            Delivery.Step(t.position.x, t.position.z, truck.Speed, Time.fixedDeltaTime);
            if (Delivery.Stage == Stage.Loading) bed.Show(job.Cargo, Delivery.Progress);
            else if (Delivery.Stage == Stage.Unloading) bed.Show(job.Cargo, 1f - Delivery.Progress);
            if (Delivery.Stage == before) return;

            _nextLook = 0f;
            if (Delivery.Stage == Stage.Carrying) bed.Show(job.Cargo, 1f); // loaded, or drove off while unloading
            if (Delivery.Stage == Stage.ToPickup) bed.Clear();             // drove off while loading
            if (Delivery.Stage == Stage.Free && Delivery.Last != null)
            {
                if (Delivery.Last.Lost) bed.Spill(); else bed.Clear();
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
            (_way, _spare) = (_spare, _way);
            jobs.Path(p.x, p.z, place.Road > 0f ? place.Route : -1, place.Along, Delivery.Goal, _way);
            Way = _way;
            WayLength = Jobs.Length(_way);
        }
    }
}
