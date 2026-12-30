using System;

namespace Offroad.Core
{
    /// <summary>A tuned resonance: rings after a knock and dies away.</summary>
    internal struct Ring
    {
        private float _a, _b, _gain, _y1, _y2;

        public static Ring Tuned(float hertz, float seconds, float rate)
        {
            float r = MathF.Exp(-1f / (seconds * rate)), w = 2f * MathF.PI * hertz / rate;
            return new Ring { _a = 2f * r * MathF.Cos(w), _b = -r * r, _gain = (1f - r) * MathF.Sqrt(1f - 2f * r * MathF.Cos(2f * w) + r * r) };
        }

        public float Next(float x)
        {
            float y = _gain * x + _a * _y1 + _b * _y2;
            _y2 = _y1;
            _y1 = y;
            return y;
        }

        public void Rest() => _y1 = _y2 = 0f;
    }

    /// <summary>One small thing that is struck and rings: a stone, a bubble, a plate. Can be tuned anew while it rings, without a crack.</summary>
    internal struct Grain
    {
        private float _a, _b, _y1, _y2, _hit, _hertz, _rise, _r, _rate;
        private int _wait;
        public bool Busy;

        /// <param name="rise">How much higher it gets in a second, as a share: bubbles do, when they come up and shrink.</param>
        /// <param name="wait">Samples until it is struck.</param>
        public void Strike(float hertz, float seconds, float loud, float rate, int wait = 0, float rise = 0f)
        {
            _rate = rate;
            _hertz = MathF.Min(hertz, rate * 0.4f);
            _rise = rise;
            _r = MathF.Exp(-1f / (seconds * rate));
            _b = -_r * _r;
            Tune();
            _hit = loud * MathF.Sin(2f * MathF.PI * _hertz / rate); // so that it gets as loud as it was asked to
            _wait = wait;
            Busy = true;
        }

        private void Tune() => _a = 2f * _r * MathF.Cos(2f * MathF.PI * _hertz / _rate);

        /// <summary>Now and then: goes on rising, and falls asleep when nothing can be heard any more.</summary>
        public void Care(float seconds)
        {
            if (!Busy) return;
            if (_rise != 0f)
            {
                _hertz = MathF.Min(_hertz * (1f + _rise * seconds), _rate * 0.4f);
                Tune();
            }
            if (_wait >= 0 || MathF.Abs(_y1) + MathF.Abs(_y2) > 1e-6f) return;
            _y1 = _y2 = 0f; // numbers that get smaller for ever are slow to work with
            Busy = false;
        }

        public float Next(float push = 0f)
        {
            if (_wait >= 0 && _wait-- == 0) push += _hit;
            float y = push + _a * _y1 + _b * _y2;
            _y2 = _y1;
            _y1 = y;
            return y;
        }
    }

    /// <summary>Noise with a state of its own, so that no part changes what another one plays.</summary>
    internal struct Dice
    {
        private uint _state;

        public Dice(uint seed) => _state = seed;

        /// <summary>-1 to 1.</summary>
        public float Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (int)_state * (1f / 2147483648f);
        }

        /// <summary>0 to 1.</summary>
        public float Share() => Next() * 0.5f + 0.5f;
    }

    /// <summary>A value that is set now and then and glides there sample by sample.</summary>
    internal struct Glide
    {
        public float Value;
        private float _step;

        public void To(float goal, int samples)
        {
            if (goal == 0f) Value = Small.Gone(Value);
            _step = (goal - Value) / samples;
        }

        public float Next() => Value += _step;
        /// <summary>At the end of the way, so that rounding does not add up.</summary>
        public void Stay(float value) { Value = value; _step = 0f; }
    }

    internal static class Small
    {
        /// <summary>Numbers that get smaller for ever cost a processor many times as much as 0, and nobody hears them: far below what a sample can hold they are 0.</summary>
        public static float Gone(float value) => MathF.Abs(value) < 1e-12f ? 0f : value;
    }

    internal static class Wave
    {
        /// <summary>A sine for a phase from 0 to 1, by two parabolas; off by a thousandth.</summary>
        public static float Sine(float phase)
        {
            float x = 1f - 2f * phase, y = 4f * x * (1f - MathF.Abs(x));
            return y * (0.775f + 0.225f * MathF.Abs(y));
        }

        public static float Turn(float phase) => phase - MathF.Floor(phase);
    }
}
