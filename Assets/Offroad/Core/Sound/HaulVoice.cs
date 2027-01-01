using System;

namespace Offroad.Core
{
    /// <summary>
    /// Plays <see cref="HaulSound"/>: steel cable, logs, leaves of a spring, teeth that take up their play. Wood and springs creak as they do: they stick and let go many times a second, and each time what they are
    /// fixed to rings. All pitches, times and loudnesses are judgement. Belongs to the sound thread; asleep it costs a comparison.
    /// </summary>
    internal class HaulVoice
    {
        private const float DrumRadius = 0.085f; // m, as the drum is drawn
        private readonly float _rate, _dt, _beat, _soon;
        private readonly int _block;
        private readonly KnockBody _taut = new KnockBody(new[] { 112f, 305f, 930f }, new[] { 0.034f, 0.026f, 0.030f }, new[] { 0.60f, 0.55f, 0.40f }, 0.0016f);
        private readonly KnockBody _slack = new KnockBody(new[] { 96f, 255f, 1240f }, new[] { 0.020f, 0.014f, 0.012f }, new[] { 0.45f, 0.50f, 0.32f }, 0.0020f, 0.5f);
        private readonly KnockBody _takeUp = new KnockBody(new[] { 74f, 172f, 455f }, new[] { 0.032f, 0.018f, 0.008f }, new[] { 0.46f, 0.42f, 0.28f }, 0.0036f);
        private readonly KnockBody _lock = new KnockBody(new[] { 205f, 560f, 1180f }, new[] { 0.014f, 0.008f, 0.005f }, new[] { 0.24f, 0.17f, 0.08f }, 0.0018f, 0.3f);
        // Logs are not equally thick. By turns, so that one may still ring when the next is hit.
        private readonly KnockBody[] _logs =
        {
            new KnockBody(new[] { 148f, 372f, 815f }, new[] { 0.021f, 0.013f, 0.007f }, new[] { 0.65f, 1.10f, 0.75f }, 0.0014f, 0.5f),
            new KnockBody(new[] { 181f, 438f, 960f }, new[] { 0.018f, 0.012f, 0.006f }, new[] { 0.60f, 1.10f, 0.75f }, 0.0012f, 0.4f),
            new KnockBody(new[] { 124f, 318f, 700f }, new[] { 0.024f, 0.014f, 0.008f }, new[] { 0.70f, 1.10f, 0.75f }, 0.0016f, 0.5f),
        };
        private readonly Creak[] _wood = new Creak[2], _leaves = new Creak[2];
        private Dice _dice = new Dice(1597334677);
        private Ring _shoe;
        private Glide _rub;
        private float _turn, _perSample;
        private int _left, _next, _tauts, _slacks, _knocks, _takes, _locks;
        private bool _awake, _knows;

        public HaulVoice(float rate)
        {
            _rate = rate;
            _dt = 1f / rate;
            _block = Math.Max(8, (int)(rate / 1500f));
            _beat = _block / rate;
            _soon = 1f - MathF.Exp(-_beat / 0.040f);
            _shoe = Ring.Tuned(780f, 0.0022f, rate);
        }

        /// <summary>What struck while nobody listened is over.</summary>
        public void Forget() => _knows = false;

        public float Next(in TruckSound s)
        {
            if (--_left < 0) Care(s);
            if (!_awake) return 0f;
            float sound = 0f;
            if (_taut.Busy) sound += _taut.Next();
            if (_slack.Busy) sound += _slack.Next();
            if (_takeUp.Busy) sound += _takeUp.Next();
            if (_lock.Busy) sound += _lock.Next();
            for (int i = 0; i < _logs.Length; i++) if (_logs[i].Busy) sound += _logs[i].Next();
            for (int i = 0; i < _wood.Length; i++)
            {
                if (_wood[i].Busy) sound += _wood[i].Next(_dt, ref _dice);
                if (_leaves[i].Busy) sound += _leaves[i].Next(_dt, ref _dice);
            }
            float rub = _rub.Next();
            if (rub > 0f)
            {
                _turn += _perSample;
                if (_turn >= 1f) _turn -= 1f;
                sound += _shoe.Next(_dice.Next()) * rub * (0.65f + 0.35f * Wave.Sine(_turn)); // no drum is quite round
            }
            return sound;
        }

        private void Care(in TruckSound sound)
        {
            _left = _block - 1;
            ref readonly HaulSound s = ref sound.Driving.Haul;
            if (!_knows)
            {
                (_tauts, _slacks, _knocks, _takes, _locks) = (s.Taut.Count, s.Slack.Count, s.Log.Count, s.TakeUp.Count, s.Lock.Count);
                _knows = true;
            }
            if (KnockVoice.New(s.Taut, ref _tauts)) _taut.Strike(s.Taut.Strength, _rate, ref _dice);
            if (KnockVoice.New(s.Slack, ref _slacks)) _slack.Strike(s.Slack.Strength, _rate, ref _dice);
            if (KnockVoice.New(s.TakeUp, ref _takes)) _takeUp.Strike(s.TakeUp.Strength, _rate, ref _dice);
            if (KnockVoice.New(s.Lock, ref _locks)) _lock.Strike(s.Lock.Strength, _rate, ref _dice);
            if (KnockVoice.New(s.Log, ref _knocks))
            {
                _next = (_next + 1) % _logs.Length;
                _logs[_next].Strike(s.Log.Strength, _rate, ref _dice);
            }
            bool busy = _taut.Busy || _slack.Busy || _takeUp.Busy || _lock.Busy;
            if (busy)
            {
                _taut.Care(_beat, _rate, ref _dice);
                _slack.Care(_beat, _rate, ref _dice);
                _takeUp.Care(_beat, _rate, ref _dice);
                _lock.Care(_beat, _rate, ref _dice);
            }
            for (int i = 0; i < _logs.Length; i++) { _logs[i].Care(_beat, _rate, ref _dice); busy |= _logs[i].Busy; }

            // Bark on bark is slow and deep, steel on steel quicker and higher.
            if (s.Logs > 0.02f && _dice.Share() < (1f + 6f * s.Logs) * _beat) Begin(_wood, 16f, 46f, 330f, 760f, 0.30f * s.Logs);
            if (s.Springs > 0.02f && _dice.Share() < (1f + 5f * s.Springs) * _beat) Begin(_leaves, 34f, 85f, 560f, 1150f, 0.16f * s.Springs);
            for (int i = 0; i < _wood.Length; i++)
            {
                _wood[i].Care(_beat);
                _leaves[i].Care(_beat);
                busy |= _wood[i].Busy || _leaves[i].Busy;
            }

            float was = _rub.Value, goal = was + (1.7f * s.Drag - was) * _soon;
            _perSample = sound.WinchSpeed / (2f * MathF.PI * DrumRadius) * _dt;
            if (goal < 1e-5f) { if (was > 0f) _shoe.Rest(); _rub.Stay(0f); }
            else _rub.To(goal, _block);
            _awake = busy || goal >= 1e-5f;
        }

        private void Begin(Creak[] of, float slow, float fast, float low, float high, float loud)
        {
            for (int i = 0; i < of.Length; i++)
            {
                if (of[i].Busy) continue;
                float size = _dice.Share();
                of[i].Begin(slow + (fast - slow) * _dice.Share(), 0.12f + 0.3f * _dice.Share(), low + (high - low) * _dice.Share(), loud * (0.35f + 0.65f * size), _rate, 0.5f * _dice.Next());
                return;
            }
        }

        /// <summary>Two things that stick to each other and let go, again and again, for a moment.</summary>
        private struct Creak
        {
            private Grain _low, _high;
            private float _pulses, _bends, _at, _step, _phase, _pushLow, _pushHigh;
            public bool Busy;

            /// <param name="pulses">How often a second they let go.</param>
            /// <param name="bends">How much faster that gets until the end, as a share.</param>
            public void Begin(float pulses, float seconds, float hertz, float loud, float rate, float bends)
            {
                (_pulses, _bends, _at, _step, _phase) = (pulses, bends, 0f, 1f / (seconds * rate), 0f);
                float above = MathF.Min(hertz * 2.35f, rate * 0.4f);
                _low.Strike(hertz, 0.0055f, 0f, rate, -1);
                _high.Strike(above, 0.0028f, 0f, rate, -1);
                _pushLow = loud * MathF.Sin(2f * MathF.PI * hertz / rate);
                _pushHigh = 0.4f * loud * MathF.Sin(2f * MathF.PI * above / rate);
                Busy = true;
            }

            public float Next(float dt, ref Dice dice)
            {
                float push = 0f;
                if (_at < 1f)
                {
                    _at += _step;
                    _phase += _pulses * (1f + _bends * _at) * dt;
                    if (_phase >= 1f)
                    {
                        _phase -= 1f - 0.25f * dice.Share(); // no two are equally far apart
                        push = 4f * _at * (1f - _at) * (0.75f + 0.25f * dice.Next());
                        if (push < 0f) push = 0f;
                    }
                }
                return _low.Next(push * _pushLow) + _high.Next(push * _pushHigh);
            }

            public void Care(float seconds)
            {
                if (!Busy || _at < 1f) return;
                _low.Care(seconds);
                _high.Care(seconds);
                Busy = _low.Busy || _high.Busy;
            }
        }
    }
}
