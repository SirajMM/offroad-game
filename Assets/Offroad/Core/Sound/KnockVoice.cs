using System;

namespace Offroad.Core
{
    /// <summary>
    /// What strikes once: the play in the drivetrain, gears going in, springs at their ends, cargo in its lashings. Each time a little
    /// different, because nothing hits the same spot twice. Pitches are judgement. Belongs to the sound thread.
    /// </summary>
    internal class KnockVoice
    {
        private readonly float _rate, _beat, _dt;
        private readonly int _block;
        private readonly KnockBody _clunk = new KnockBody(new[] { 92f, 215f, 610f }, new[] { 0.030f, 0.016f, 0.007f }, new[] { 0.55f, 0.40f, 0.20f }, 0.0030f);
        private readonly KnockBody _gear = new KnockBody(new[] { 260f, 690f, 1450f }, new[] { 0.012f, 0.007f, 0.004f }, new[] { 0.22f, 0.16f, 0.09f }, 0.0014f);
        private readonly KnockBody _stop = new KnockBody(new[] { 58f, 124f, 330f }, new[] { 0.045f, 0.026f, 0.010f }, new[] { 0.80f, 0.50f, 0.22f }, 0.0050f);
        private readonly KnockBody _droop = new KnockBody(new[] { 105f, 290f, 760f }, new[] { 0.022f, 0.013f, 0.008f }, new[] { 0.30f, 0.20f, 0.10f }, 0.0026f, 0.35f);
        private readonly KnockBody _cargo = new KnockBody(new[] { 135f, 340f, 880f }, new[] { 0.020f, 0.013f, 0.006f }, new[] { 0.45f, 0.38f, 0.18f }, 0.0022f, 0.45f);
        private readonly KnockBody _halt = new KnockBody(new[] { 41f, 88f, 205f }, new[] { 0.080f, 0.045f, 0.018f }, new[] { 0.42f, 0.34f, 0.18f }, 0.0070f, 0.45f);
        private readonly KnockBody _starter = new KnockBody(new[] { 310f, 870f, 2050f }, new[] { 0.010f, 0.006f, 0.003f }, new[] { 0.20f, 0.17f, 0.08f }, 0.0012f);
        private Dice _dice = new Dice(521288629);
        private Ring _air;
        private float _puff, _puffs;
        private int _left, _clunks, _outs, _ins, _stops, _droops, _cargos, _halts, _starters;
        private bool _awake, _knows;

        public KnockVoice(float rate)
        {
            _rate = rate;
            _dt = 1f / rate;
            _block = Math.Max(8, (int)(rate / 1500f));
            _beat = _block / rate;
            _air = Ring.Tuned(2400f, 0.0005f, rate);
        }

        /// <summary>What struck while nobody listened is over: it must not be made up for afterwards.</summary>
        public void Forget() => _knows = false;

        public float Next(in DrivingSound s)
        {
            if (--_left < 0) Care(s);
            if (!_awake) return 0f;
            float sound = 0f;
            if (_clunk.Busy) sound += _clunk.Next();
            if (_gear.Busy) sound += _gear.Next();
            if (_stop.Busy) sound += _stop.Next();
            if (_droop.Busy) sound += _droop.Next();
            if (_cargo.Busy) sound += _cargo.Next();
            if (_halt.Busy) sound += _halt.Next();
            if (_starter.Busy) sound += _starter.Next();
            if (_puffs > 0f || _puff > 0f)
            {
                _puff += (_puffs - _puff) * 250f * _dt;
                sound += _air.Next(_dice.Next()) * _puff;
            }
            return sound;
        }

        private void Care(in DrivingSound s)
        {
            _left = _block - 1;
            if (!_knows)
            {
                _clunks = s.Clunk.Count; _outs = s.GearOut.Count; _ins = s.GearIn.Count; _stops = s.Stop.Count; _droops = s.Droop.Count; _cargos = s.Cargo.Count; _halts = s.Halt.Count; _starters = s.Starter.Count;
                _knows = true;
            }
            if (New(s.Clunk, ref _clunks)) _clunk.Strike(s.Clunk.Strength, _rate, ref _dice);
            // The gears are changed by air: a short puff when one goes out, a click when the next one is in.
            if (New(s.GearOut, ref _outs)) { _gear.Strike(s.GearOut.Strength * 0.6f, _rate, ref _dice); _puffs = 0.30f; }
            if (New(s.GearIn, ref _ins)) _gear.Strike(s.GearIn.Strength, _rate, ref _dice);
            if (New(s.Stop, ref _stops)) _stop.Strike(s.Stop.Strength, _rate, ref _dice);
            if (New(s.Droop, ref _droops)) _droop.Strike(s.Droop.Strength, _rate, ref _dice);
            if (New(s.Cargo, ref _cargos)) _cargo.Strike(s.Cargo.Strength, _rate, ref _dice);
            if (New(s.Halt, ref _halts)) _halt.Strike(s.Halt.Strength, _rate, ref _dice);
            if (New(s.Starter, ref _starters)) _starter.Strike(s.Starter.Strength, _rate, ref _dice);
            _clunk.Care(_beat, _rate, ref _dice);
            _gear.Care(_beat, _rate, ref _dice);
            _stop.Care(_beat, _rate, ref _dice);
            _droop.Care(_beat, _rate, ref _dice);
            _cargo.Care(_beat, _rate, ref _dice);
            _halt.Care(_beat, _rate, ref _dice);
            _starter.Care(_beat, _rate, ref _dice);
            _puffs *= MathF.Exp(-_beat / 0.055f);
            if (_puffs < 1e-5f) _puffs = 0f;
            if (_puffs == 0f && _puff < 1e-5f) _puff = 0f;
            _awake = _clunk.Busy || _gear.Busy || _stop.Busy || _droop.Busy || _cargo.Busy || _halt.Busy || _starter.Busy || _puff > 0f || _puffs > 0f;
        }

        internal static bool New(in Blow blow, ref int seen)
        {
            if (blow.Count == seen) return false;
            seen = blow.Count;
            return blow.Strength > 0f;
        }
    }
}
