using System;

namespace Offroad.Core
{
    /// <summary>
    /// The whine of teeth: one tone for each place where teeth meet, at the pitch at which they do, as loud as what they carry. No teeth are
    /// cut equally well, so each tone wavers a little; an even one would tire the ear. Belongs to the sound thread.
    /// </summary>
    internal class GearVoice
    {
        private const int Meshes = 4;
        private readonly float _rate, _dt, _beat, _soon, _slow;
        private readonly int _block;
        private readonly float[] _phase = new float[Meshes], _hertz = new float[Meshes], _waver = new float[Meshes], _goal = new float[Meshes], _want = new float[Meshes];
        private readonly Glide[] _loud = new Glide[Meshes];
        private Dice _dice = new Dice(88675123);
        private int _left;
        private bool _awake;

        public GearVoice(float rate)
        {
            _rate = rate;
            _dt = 1f / rate;
            _block = Math.Max(8, (int)(rate / 1500f));
            _beat = _block / rate;
            _soon = 1f - MathF.Exp(-_beat / 0.010f);
            _slow = 1f - MathF.Exp(-_beat / 0.090f);
        }

        public float Next(in DrivingSound s)
        {
            if (--_left < 0) Care(s);
            if (!_awake) return 0f;
            float sound = 0f;
            for (int i = 0; i < Meshes; i++)
            {
                float loud = _loud[i].Next();
                if (loud <= 0f) continue;
                float p = _phase[i] + _hertz[i] * _dt;
                if (p >= 1f) p -= 1f;
                _phase[i] = p;
                float twice = p < 0.5f ? 2f * p : 2f * p - 1f;
                sound += (Wave.Sine(p) + 0.4f * Wave.Sine(twice)) * loud;
            }
            return sound;
        }

        private void Care(in DrivingSound s)
        {
            _left = _block - 1;
            _want[0] = s.InputTeeth; _goal[0] = 0.022f * (0.06f + s.GearboxLoad);
            _want[1] = s.PairTeeth; _goal[1] = 0.031f * (0.06f + s.GearboxLoad);
            _want[2] = s.TransferTeeth; _goal[2] = 0.017f * (0.06f + s.AxleLoad);
            _want[3] = s.AxleTeeth; _goal[3] = 0.036f * (0.08f + s.AxleLoad);
            _awake = false;
            for (int i = 0; i < Meshes; i++)
            {
                float hertz = _want[i], was = _loud[i].Value;
                // Slow teeth are felt, not heard; and what the sample rate cannot carry would come back as a wrong tone.
                float heard = Mathx.Clamp01((hertz - 15f) / 120f) * Mathx.Clamp01(3f - hertz * 6f / _rate);
                _hertz[i] = was < 1e-5f ? hertz : _hertz[i] + (hertz - _hertz[i]) * _soon;
                _waver[i] += (_dice.Next() * 11f - _waver[i]) * _slow;
                float goal = _goal[i] * heard * (1f + 0.35f * Mathx.Clamp(_waver[i], -1f, 1f));
                goal = was + (goal - was) * _soon;
                if (goal < 1e-6f) _loud[i].Stay(0f);
                else { _loud[i].To(goal, _block); _awake = true; }
            }
        }
    }
}
