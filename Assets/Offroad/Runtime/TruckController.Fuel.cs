using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial, off in every game: fuel that weighs something and can run out. The weight of the truck counts with a full tank, so with one it drives the same to the bit as ever;
    /// what is burned is taken off where the tank sits. docs/plans/engine-stall.md.
    /// </summary>
    public partial class TruckController
    {
        private static readonly Vector3 TankPlace = new Vector3(FuelTank.Place.X, FuelTank.Place.Y, FuelTank.Place.Z);

        /// <summary>The tank this truck feels: what is gone from it no longer weighs, and an empty one stops the engine. Null, as in every game today: its fuel weighs the same for ever.</summary>
        public FuelTank Fuel
        {
            get => _fuel;
            set
            {
                _fuel = value;
                FeelFuel();
            }
        }
        private FuelTank _fuel;
        private float _fuelGone; // kg, already taken off its weight

        /// <summary>Takes over at once what is in the tank. While driving every step does.</summary>
        public void FeelFuel()
        {
            _powertrain.Dry = _fuel != null && _fuel.Empty;
            float gone = _fuel != null ? _fuel.Gone : 0f;
            if (gone == _fuelGone) return;
            _fuelGone = gone;
            SetLoad(load);
        }
    }
}
