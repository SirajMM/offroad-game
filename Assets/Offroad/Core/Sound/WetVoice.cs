using System;

namespace Offroad.Core
{
    /// <summary>Wheels in water, and clods of mud that hit the mudguards. On trial with the sounds of the place. All shares are judgement. Belongs to the sound thread.</summary>
    internal class WetVoice
    {
        private const int Grains = 6;
        private readonly float _rate, _even, _beat, _soon, _k1, _k2;
        private readonly int _block;
        private readonly Grain[] _grains = new Grain[Grains];
        private Dice _dice = new Dice(1181783497);
        private Glide _loud, _foam;
        private float _low, _high, _swell = 0.5f, _swellGoal = 0.5f, _water, _clods;
        private int _left, _next;
        private bool _awake, _ringing;

        public WetVoice(float rate)
        {
            _rate = rate;
            _even = MathF.Sqrt(rate / 48000f);
            _block = Math.Max(8, (int)(rate / 1500f));
            _beat = _block / rate;
            _soon = 1f - MathF.Exp(-_beat / 0.050f);
            _k1 = 1f - MathF.Exp(-2f * MathF.PI * 330f / rate);
            _k2 = 1f - MathF.Exp(-2f * MathF.PI * 1900f / rate);
        }

        public float Next(in DrivingSound s)
        {
            if (--_left < 0) Care(s);
            if (!_awake) return 0f;
            float sound = 0f, loud = _loud.Next(), foam = _foam.Next();
            if (loud > 0f)
            {
                float noise = _dice.Next() * _even;
                _low += (noise - _low) * _k1;
                _high += (noise - _high) * _k2;
                sound = (_high - _low) * loud + (noise - _high) * foam; // the wash, and the spray over it
            }
            if (_ringing) for (int i = 0; i < Grains; i++) if (_grains[i].Busy) sound += _grains[i].Next();
            return sound;
        }

        private void Care(in DrivingSound s)
        {
            _left = _block - 1;
            _water += (s.Water - _water) * _soon;
            _clods += (s.Clods - _clods) * _soon;
            if (_water < 1e-4f) _water = 0f;
            if (_clods < 1e-3f) _clods = 0f;
            _ringing = false;
            for (int i = 0; i < Grains; i++) { _grains[i].Care(_beat); _ringing |= _grains[i].Busy; }
            // Waves at the wheels, a few in a second, no two alike.
            if (_dice.Share() < 5f * _beat) _swellGoal = 0.25f + _dice.Share();
            _swell += (_swellGoal - _swell) * MathF.Min(1f, _beat / 0.09f);
            if (_water <= 0f && _loud.Value < 1e-5f) { _loud.Stay(0f); _foam.Stay(0f); _low = _high = 0f; }
            else { _loud.To(0.42f * _water * _swell, _block); _foam.To(0.035f * _water * _water * _swell, _block); }
            // Air that was taken down comes up again and rises in pitch; clods land dull and short.
            if (_water > 0f && _dice.Share() < 34f * _water * _beat) Throw(380f, 1500f, 0.012f, 0.055f * MathF.Sqrt(_water), 9f);
            if (_clods > 0f && _dice.Share() < (4f + 20f * _clods) * _beat) Throw(120f, 420f, 0.007f, 0.24f * _clods, 0f);
            _awake = _ringing || _loud.Value > 0f || _water > 0f || _clods > 0f;
        }

        private void Throw(float low, float high, float seconds, float loud, float rise)
        {
            float size = _dice.Share();
            _next = (_next + 1) % Grains;
            _grains[_next].Strike(low * MathF.Exp(MathF.Log(high / low) * (1f - size)), seconds * (0.6f + 0.8f * size), loud * (0.15f + 0.85f * size * size), _rate, (int)(_dice.Share() * _block), rise * _dice.Share());
            _ringing = true;
        }
    }
}
