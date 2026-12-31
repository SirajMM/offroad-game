using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial, off in every game: what blows, loads and heat break, and how the truck drives then. The rules are in <see cref="DamageModel"/>, docs/plans/damage.md. Springs count
    /// for today's wheels only: with <see cref="GivingTyres"/>, on solid axles or not, they neither break nor do anything. Tyres break there too, by how far they are pressed in.
    /// </summary>
    public partial class TruckController
    {
        /// <summary>Null while the trial is off. Whole, the truck drives the same to the bit as without.</summary>
        public DamageModel Damage { get; private set; }

        private bool EngineBroken => Damage != null && Damage.EngineGives <= 0f;

        /// <summary>Lets it take damage from now on, beginning with this, or with false makes it whole and unbreakable as ever.</summary>
        public void LetBreak(bool on, TruckHarm harm = default)
        {
            Damage = on ? new DamageModel(powertrain, tyre, _wheels.Length, designMass / _wheels.Length * Mathx.Gravity) { Harm = harm, SpringsBreak = !_giving } : null;
            _powertrain.EngineGives = _powertrain.ClutchHolds = 1f;
            foreach (Wheel w in _wheels) w.Own = null;
        }

        /// <summary>The engine takes in water as it turns now. Harm only while the trial is on.</summary>
        public void Swallow() => Damage?.Drown(_powertrain.Rpm);

        private TyreConfig TyreOf(int wheel) => _wheels[wheel].Own ?? tyre;

        private void FeelDamage()
        {
            _powertrain.EngineGives = Damage.EngineGives;
            _powertrain.ClutchHolds = Damage.ClutchHolds;
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].Own = Damage.Flat(i);
                if (axles[i / 2].steer != 0f) _steerAngle[i] += Damage.Bent(i);
            }
        }
    }
}
