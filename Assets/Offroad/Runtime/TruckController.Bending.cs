using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>Tyres that bend to the side, and the load that goes with them. Switched off; docs/plans/bending-tyres.md.</summary>
    public partial class TruckController
    {
        private bool _bending;

        /// <summary>
        /// Milestone A9, for tests and trials only, until the owner agrees to it. Does something only together with <see cref="GivingTyres"/>: today's wheel does not know how far it is pressed in. Changed
        /// while the truck is there, it sets the wheels down anew.
        /// </summary>
        public bool BendingTyres
        {
            get => _bending;
            set
            {
                if (_bending == value) return;
                _bending = value;
                if (_given == null) return;
                _powertrain.TyresBend = value;
                Rest();
                Record();
            }
        }

        /// <summary>Whether they bend now.</summary>
        private bool Bends => _bending && _given != null;

        /// <summary>What a standing wheel gives with its tyre stretched as it is, N, along it and to its right.</summary>
        private (float Long, float Lat) Standing(int i) => Bends ? BendingTyre.Standing(TyreOf(i), _wheels[i]) : TyreModel.Standing(TyreOf(i), _wheels[i]);

        /// <summary>Where the ground carries a wheel that it pushes to the side, N to the right. The rim has moved off the rubber that stands on the ground, so the load no longer comes up under its middle.</summary>
        private Vector3 Carried(int i, float side) => Bends ? _contacts[i].Point + _contacts[i].Right * BendingTyre.Aside(TyreOf(i).Pressure, side) : _contacts[i].Point;
    }
}
