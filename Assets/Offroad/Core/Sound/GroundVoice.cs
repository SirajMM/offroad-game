using System;

namespace Offroad.Core
{
    /// <summary>
    /// Tyres on their ground. One noise is split into four bands; each ground has its own share of them, its own unrest, and its own small
    /// things that are struck one by one: stones, clods, bubbles, crystals. Everything is thrown by dice at each moment, nothing is played
    /// twice. All shares are judgement. Belongs to the sound thread.
    /// </summary>
    internal class GroundVoice
    {
        private const float LugSpace = 0.21f; // m between two lugs of the tread; judgement
        private const float Surely = 1e9f;
        private const int Grains = 8;
        private readonly float _rate, _even, _beat, _soon, _k1, _k2, _k3;
        private readonly int _block;
        private readonly Grain[] _grains = new Grain[Grains];
        private Grain _scrub;
        private Dice _dice;
        private GroundLevels _roll, _slide;
        private Glide _g1, _g2, _g3, _g4, _hum, _rub;
        private float _low1, _low, _mid1, _mid, _high1, _high, _crunch, _slow, _suck, _suckGoal, _judder, _lug, _lugLoud = 0.7f, _lugLength = 1f;
        private int _left, _next;
        private bool _awake, _ringing;

        public GroundVoice(float rate, uint seed = 362436069)
        {
            _dice = new Dice(seed);
            _rate = rate;
            _even = MathF.Sqrt(rate / 48000f); // the same noise in each band whatever the sample rate is
            _block = Math.Max(8, (int)(rate / 1500f));
            _beat = _block / rate;
            _soon = 1f - MathF.Exp(-_beat / 0.020f);
            float Band(float hertz) => 1f - MathF.Exp(-2f * MathF.PI * hertz / rate);
            _k1 = Band(150f);
            _k2 = Band(700f);
            _k3 = Band(2500f);
        }

        public float Next(in TruckSound s)
        {
            if (--_left < 0) Care(s);
            if (!_awake) return 0f;
            float noise = _dice.Next() * _even;
            _low1 += (noise - _low1) * _k1; _low += (_low1 - _low) * _k1; // twice, so that the bands stay apart
            _mid1 += (noise - _mid1) * _k2; _mid += (_mid1 - _mid) * _k2;
            _high1 += (noise - _high1) * _k3; _high += (_high1 - _high) * _k3;
            // The factors make the bands equally strong before the shares count.
            float sound = _low * 25f * _g1.Next() + (_mid - _low) * 13f * _g2.Next() + (_high - _mid) * 7f * _g3.Next() + (noise - _high) * 1.8f * _g4.Next() + _hum.Next();
            if (_scrub.Busy) sound += _scrub.Next(noise * _rub.Next());
            if (_ringing) for (int i = 0; i < Grains; i++) if (_grains[i].Busy) sound += _grains[i].Next();
            return sound;
        }

        private void Care(in TruckSound s)
        {
            _left = _block - 1;
            _roll.Follow(s.Driving.Roll, _soon);
            _slide.Follow(s.Driving.Slide, _soon);
            _ringing = false;
            for (int i = 0; i < Grains; i++) { _grains[i].Care(_beat); _ringing |= _grains[i].Busy; }
            _awake = _ringing || _roll.Sum + _slide.Sum > 1e-4f || _g1.Value > 1e-5f;
            if (!_awake)
            {
                _low1 = _low = _mid1 = _mid = _high1 = _high = 0f;
                _g1.Stay(0f); _g2.Stay(0f); _g3.Stay(0f); _g4.Stay(0f); _hum.Stay(0f); _rub.Stay(0f);
                _scrub = default;
                return;
            }

            float tread = s.Driving.Tread;
            bool newLug = Unrest(tread, s.Slip);
            float crunch = 0.4f + _crunch, slow = 1f + 0.3f * Mathx.Clamp(_slow, -1f, 1f), wet = 0.3f + _suck;
            float lug = 4f * _lug * (1f - _lug) * _lugLoud; // each lug presses once, no two equally hard

            float a = _roll.Gravel, b = _slide.Gravel;
            float g1 = 0.035f * a + 0.035f * b, g2 = (0.035f * a + 0.06f * b) * crunch, g3 = (0.075f * a + 0.15f * b) * crunch, g4 = (0.035f * a + 0.09f * b) * crunch;
            // More stones when it goes faster, not only louder ones.
            Throw(s.Loose * (tread * 28f + s.Slip * 30f), 900f, 4800f, 0.0009f, 0.0013f, 0.085f * Each(a) + 0.13f * Each(b), 0f);

            a = _roll.Earth; b = _slide.Earth;
            g1 += (0.16f * a + 0.07f * b) * (0.6f + 0.6f * lug) * slow;
            g2 += (0.035f * a + 0.09f * b) * slow;
            g3 += 0.003f * a + 0.075f * b * crunch;
            g4 += 0.010f * b * crunch;
            Throw(a * 40f + b * 45f, 190f, 640f, 0.006f, 0.006f, 0.06f * Each(a) + 0.075f * Each(b), 0f);

            a = _roll.Sand; b = _slide.Sand;
            g1 += 0.02f * a + 0.02f * b;
            g2 += 0.012f * a + 0.03f * b;
            g3 += (0.06f * a + 0.12f * b) * slow;
            g4 += (0.10f * a + 0.19f * b) * slow * (0.8f + 0.3f * lug);

            a = _roll.Snow; b = _slide.Snow;
            g1 += 0.012f * a + 0.012f * b;
            g2 += (0.07f * a + 0.12f * b) * crunch * slow;
            g3 += (0.06f * a + 0.12f * b) * crunch;
            g4 += 0.008f * (a + b);
            // Snow packs together in small jerks: dry, short, nearly equally loud.
            Throw(a * 150f + b * 50f, 520f, 1250f, 0.0025f, 0.0025f, 0.10f * Each(a) + 0.05f * Each(b), 0f, 0.6f);

            a = _roll.Mud; b = _slide.Mud;
            g1 += (0.08f * a + 0.075f * b) * wet;
            g2 += (0.10f * a + 0.095f * b * (0.4f + lug)) * wet;
            g3 += 0.004f * a + 0.016f * b * lug * wet;
            g4 += 0.002f * b * lug;
            float deep = 1f / (1f + 1.5f * s.Sink); // big holes close with a lower sound
            Throw(a * 12f + b * 30f, 170f * deep, 620f * deep, 0.014f, 0.020f, 0.085f * Each(a) + 0.10f * Each(b), 7f);

            a = _roll.Hard; b = _slide.Hard;
            g1 += (0.08f * a + 0.05f * b) * (0.5f + lug);
            g2 += 0.15f * a * lug + 0.12f * b;
            g3 += 0.12f * a * lug + 0.08f * b;
            if (newLug) Throw(Surely, 650f, 1500f, 0.0020f, 0.0020f, 0.60f * Each(a), 0f, 0.5f); // each lug slaps on hard ground
            Throw(a * 4f, 1400f, 3000f, 0.0008f, 0.0006f, 0.26f * Each(a), 0f);
            Rub(b, s.Slip);

            _g1.To(g1, _block); _g2.To(g2, _block); _g3.To(g3, _block); _g4.To(g4, _block);
            _hum.To(Wave.Sine(_lug) * _lugLoud * 0.045f * MathF.Min(1f, tread / 14f) * (1f - MathF.Min(1f, s.Soft)) * MathF.Min(1f, _roll.Sum), _block);
        }

        /// <summary>What wavers: quick for crumbs, slow for the ground itself, sucking for mud, and the lugs of the tread.</summary>
        private bool Unrest(float tread, float slip)
        {
            float jerk = _dice.Share();
            _crunch += (jerk * jerk * 1.8f - _crunch) * 0.35f;
            _slow += (_dice.Next() * 16f - _slow) * MathF.Min(1f, _beat / 0.15f);
            if (_dice.Share() < (3f + 10f * MathF.Min(1f, slip / 4f)) * _beat) _suckGoal = 0.3f + 1.1f * _dice.Share();
            _suck += (_suckGoal - _suck) * MathF.Min(1f, 35f * _beat);
            _suckGoal *= 1f - 8f * _beat;
            _lug += tread / LugSpace * _lugLength * _beat;
            if (_lug < 1f) return false;
            _lug = Wave.Turn(_lug);
            _lugLoud = 0.45f + 0.55f * _dice.Share();
            _lugLength = 1f + 0.10f * _dice.Next();
            return true;
        }

        /// <summary>How loud a single thing is. Slow wheels move fewer of them, but each one nearly as hard: that is the crunch of a slow truck.</summary>
        private static float Each(float loud) => MathF.Sqrt(loud);

        /// <summary>Strikes some small things by chance.</summary>
        /// <param name="often">Of them in a second; <see cref="Surely"/> strikes one now.</param>
        /// <param name="even">0: many small ones and few big ones. 1: all the same.</param>
        private void Throw(float often, float low, float high, float shortest, float more, float loud, float rise, float even = 0f)
        {
            if (often <= 0f || loud < 1e-4f || often < Surely && _dice.Share() >= MathF.Min(often, 420f) * _beat) return;
            float size = _dice.Share();
            float strength = loud * (even + (1f - even) * (0.12f + 0.88f * size * size * size));
            // Big ones are low. Between the lowest and the highest by octaves, as the ear counts.
            float place = Mathx.Clamp01(0.75f * _dice.Share() + 0.25f * (1f - size));
            _next = (_next + 1) & (Grains - 1);
            _grains[_next].Strike(low * MathF.Exp(MathF.Log(high / low) * place), shortest + more * _dice.Share(), strength, _rate, (int)(_dice.Share() * _block), rise * _dice.Share());
            _ringing = true;
        }

        /// <summary>Rubber that slides over rock groans, in jerks, and never holds a tone.</summary>
        private void Rub(float slides, float slip)
        {
            _judder += (_dice.Next() * 3f - _judder) * MathF.Min(1f, _beat / 0.008f);
            float loud = 0.012f * slides * (0.5f + 0.5f * Mathx.Clamp(_judder, -1f, 1f));
            _rub.To(loud, _block);
            if (loud < 1e-6f) { _scrub.Care(_beat); return; }
            _scrub.Strike(430f + 130f * _slow + 45f * MathF.Min(6f, slip), 0.0022f, 0f, _rate, -1);
        }
    }
}
