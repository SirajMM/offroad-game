using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// On trial, off in every game: the wheels of the truck sink together with what their springs answer, as those of the trailer do. Without it the damper answers one
    /// step late, and from about 3 m/s in loose sand and deep mud the wheels press hard and lightly in turn with every step. docs/plans/steady-sinking.md.
    /// </summary>
    public partial class TruckController
    {
        /// <summary>
        /// Off, the truck drives as it always did, to the bit. Counts for today's wheels only, not with <see cref="GivingTyres"/>. In measured soils,
        /// <see cref="SoilGrounds"/>, it is always done, whatever this says. May be changed while driving.
        /// </summary>
        public bool SteadySinking
        {
            get => _steady;
            set
            {
                _steady = value;
                Solves();
            }
        }

        private bool _steady, _solves; // asked for; and needed, for that or for a measured soil

        private void Solves()
        {
            bool now = _steady || _soilGrounds != null;
            if (now && !_solves) ForgetSinking();
            _solves = now;
        }

        private float[] _pushedIn, _still, _answer, _sank; // a step ago, m; what would press if it sank no further, N; how much less for each metre it does, N/m; how far it did last, m

        private void MakeSinking(int count)
        {
            _pushedIn = new float[count];
            _still = new float[count];
            _answer = new float[count];
            _sank = new float[count];
        }

        private void ForgetSinking()
        {
            if (_sank != null) System.Array.Clear(_sank, 0, _sank.Length);
        }

        private void BeforeSinking() => System.Array.Copy(_compression, _pushedIn, _compression.Length);

        /// <summary>What the springs would give without the part of their speed that came from the wheel itself sinking.</summary>
        private void AskSprings(float sprungMass, float dt)
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                float alone = (_compression[i] - _pushedIn[i] + _sank[i]) / dt;
                _still[i] = _wheels[i].Grounded ? SuspensionModel.Force(suspension, sprungMass, _compression[i], alone) : 0f;
                _answer[i] = SuspensionModel.Answer(suspension, sprungMass, _compression[i], alone, dt);
            }
            WheelOnGround.AntiRoll(suspension, sprungMass, _wheels, _compression, _still);
        }

        private void SinkSteadily(int i, float dt)
        {
            Wheel w = _wheels[i];
            float before = w.Sink;
            if (w.Soil != null && w.Grounded) SoilSinking.Step(TyreOf(i), w, dt, _still[i], _answer[i]);
            else if (_steady) TyreModel.StepSink(TyreOf(i), w, _kerbMass / _wheels.Length * Mathx.Gravity, dt, _still[i], _answer[i]);
            else TyreModel.StepSink(TyreOf(i), w, _kerbMass / _wheels.Length * Mathx.Gravity, dt);
            _sank[i] = w.Sink - before;
        }
    }
}
