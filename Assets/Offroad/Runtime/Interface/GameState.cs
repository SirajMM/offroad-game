using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>What the pages say about the game, always worked out from the parts that hold it. Nothing is kept here.</summary>
    public class GameState
    {
        private readonly DeliveryRun _run;
        private readonly GameSave _save;
        private bool _driven;

        public GameState(DeliveryRun run, GameSave save)
        {
            _run = run;
            _save = save;
        }

        /// <summary>The player has been on the road since the game was opened.</summary>
        public void Driven() => _driven = true;

        /// <summary>There is something to go on with: from a saved game, or from before the menu was opened.</summary>
        public bool HasProgress => _driven || _save.Restored;
        public bool Saving => _save.Saving;
        public int Money => _run.Delivery.Money;
        public string Place => Whereabouts.Of(_run.truck.transform.position, _run.land, _run.jobs);
        public Delivery Delivery => _run.Delivery;

        public string JobLine => _run.Delivery.Job == null ? Texts.NoJob : _run.Delivery.Job.Name;

        /// <summary>What a new game takes away, one line each.</summary>
        public List<string> Lost()
        {
            Delivery now = _run.Delivery;
            var lost = new List<string>();
            if (now.Money != 0) lost.Add(string.Format(Texts.LostMoney, now.Money));
            if (now.Done > 0) lost.Add(now.Done == 1 ? Texts.LostJob : string.Format(Texts.LostJobs, now.Done));
            if (now.Job != null) lost.Add(string.Format(now.HasCargo ? Texts.LostCargo : Texts.LostUnderway, now.Job.Name));
            lost.Add(Texts.LostTruck);
            return lost;
        }
    }
}
