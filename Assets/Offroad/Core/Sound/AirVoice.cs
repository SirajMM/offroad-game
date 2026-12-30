using System;

namespace Offroad.Core
{
    /// <summary>What the air around the ear does.</summary>
    public struct AirSound
    {
        /// <summary>How fast it goes past the ear, m/s: the wind and one's own speed.</summary>
        public float Wind;
        /// <summary>How much forest stands around, 0 to 1.</summary>
        public float Trees;
        /// <summary>1 on the driver's seat: the cab keeps most of it out.</summary>
        public float Inside;
        /// <summary>How hard it rains, 0 to 1.</summary>
        public float Rain;
        /// <summary>1 while the truck itself is silent, 0 else. The ear opens then, and hears what the engine covered.</summary>
        public float Quiet;

        /// <summary>Not a number, or out of range, is silent.</summary>
        internal AirSound Checked() => new AirSound { Wind = Wind > 0f ? MathF.Min(Wind, 40f) : 0f, Trees = Mathx.Clamp01(Trees > 0f ? Trees : 0f), Inside = Mathx.Clamp01(Inside > 0f ? Inside : 0f), Rain = Mathx.Clamp01(Rain > 0f ? Rain : 0f), Quiet = Mathx.Clamp01(Quiet > 0f ? Quiet : 0f) };
    }

    /// <summary>
    /// Wind and the forest in it, for two ears: noise that swells in gusts, lower and hollow in the open, high and soft in needles. The needles answer a gust a moment later, and not on both sides at
    /// once. All shares are judgement. It is for the ear only: no wind pushes the truck. Belongs to the sound thread and makes no garbage.
    /// </summary>
    public class AirVoice
    {
        private const float FadeTime = 0.4f; // s
        private const float Opened = 2f; // three times as loud, 9.5 dB; judgement
        private readonly float _dt, _even, _beat, _soon, _kNeedleLow, _kNeedleHigh;
        private readonly int _block;
        private Dice _dice = new Dice(521288629);
        private Side _left = new Side { Dice = new Dice(1812433253), Drops = new Dice(907633409) }, _right = new Side { Dice = new Dice(2736577883), Drops = new Dice(3141592653) };
        private float _gust, _gustGoal = 0.5f, _late, _heard, _wind, _trees, _inside, _rain, _quiet;
        private readonly float _dropChance, _ringTurn, _ringKeep;
        private int _wait;

        private struct Side
        {
            public Dice Dice, Drops;
            public Glide Open, Needles, Falling, Roof;
            public float Ring, Swing;
            public float Low1, Low2, High, Soft, Cut, Own;
        }

        public AirVoice(float rate)
        {
            _dt = 1f / rate;
            _even = MathF.Sqrt(rate / 48000f);
            _block = Math.Max(8, (int)(rate / 300f));
            _beat = _block / rate;
            _dropChance = 140f / rate; // drops a second that are heard one by one on the roof
            _ringTurn = 2f * MathF.Cos(2f * MathF.PI * 520f / rate);
            _ringKeep = MathF.Exp(-1f / (0.006f * rate)); // sheet metal with a lining: a dull tap
            _soon = 1f - MathF.Exp(-_beat / 0.25f);
            _kNeedleLow = 1f - MathF.Exp(-2f * MathF.PI * 1100f / rate);
            _kNeedleHigh = 1f - MathF.Exp(-2f * MathF.PI * MathF.Min(4200f, rate * 0.3f) / rate);
        }

        /// <summary>The next sample for each ear, between -1 and 1. Fades while the game stands still, and costs nothing then.</summary>
        public void Next(in AirSound air, bool runs, out float left, out float right)
        {
            _heard = Mathx.Clamp01(_heard + (runs ? _dt : -_dt) / FadeTime);
            left = right = 0f;
            if (_heard <= 0f) { _wait = 0; return; }
            if (--_wait < 0) Care(air.Checked());
            left = One(ref _left) * _heard;
            right = One(ref _right) * _heard;
        }

        private void Care(in AirSound air)
        {
            _wait = _block - 1;
            _wind += (air.Wind - _wind) * _soon;
            _trees += (air.Trees - _trees) * _soon;
            _rain += (air.Rain - _rain) * _soon;
            _inside += (air.Inside - _inside) * MathF.Min(1f, _beat / 0.06f);
            if (_quiet != air.Quiet) _quiet = Mathx.MoveTowards(_quiet, air.Quiet, _beat / (air.Quiet > _quiet ? 2.5f : 0.5f)); // s; an ear opens slowly and shuts quickly
            _trees = Small.Gone(_trees);
            _rain = Small.Gone(_rain);
            _inside = Small.Gone(_inside);
            _wind = Small.Gone(_wind);
            // A gust every few seconds, no two alike.
            if (_dice.Share() < _beat / 2.6f) _gustGoal = _dice.Share();
            _gust += (_gustGoal - _gust) * MathF.Min(1f, _beat / 0.9f);
            _late += (_gust - _late) * MathF.Min(1f, _beat / 0.7f);
            Care(ref _left);
            Care(ref _right);
        }

        private void Care(ref Side side)
        {
            side.Own += (side.Dice.Next() * 3f - side.Own) * MathF.Min(1f, _beat / 0.8f);
            float own = 1f + 0.25f * Mathx.Clamp(side.Own, -1f, 1f), blows = _wind * (0.45f + 0.9f * _gust) * own;
            // Loudness of wind at an ear grows about with the square of its speed; the ear is not blown through at 10 m/s, so it is held.
            float open = 0.26f * MathF.Min(1f, blows * blows / 220f) * (1f - 0.35f * _trees), needles = 0.050f * _trees * MathF.Min(1.4f, _wind * (0.35f + 1.1f * _late) * own / 6f);
            side.Cut = 1f - MathF.Exp(-2f * MathF.PI * (140f + 22f * MathF.Min(blows, 25f)) * (1f - 0.55f * _inside) * _dt);
            float ear = 1f + Opened * _quiet;
            side.Open.To(ear * open * (1f - 0.72f * _inside), _block);
            side.Needles.To(ear * needles * (1f - 0.985f * _inside), _block);
            side.Falling.To(0.10f * _rain * (1f - 0.93f * _inside) * (0.85f + 0.3f * _late), _block);
            side.Roof.To(0.045f * _rain * _inside, _block);
        }

        private float One(ref Side side)
        {
            float noise = side.Dice.Next() * _even;
            side.Low1 += (noise - side.Low1) * side.Cut;
            side.Low2 += (side.Low1 - side.Low2) * side.Cut;
            side.High += (noise - side.High) * _kNeedleHigh;
            side.Soft += (side.High - side.Soft) * _kNeedleLow;
            float heard = side.Low2 * 9f * side.Open.Next() + (side.High - side.Soft) * 3f * side.Needles.Next();
            float falling = side.Falling.Next(), roof = side.Roof.Next();
            if (_rain > 0.001f)
            {
                // On the ground thousands of drops are one hiss; on the roof one hears them singly.
                heard += (noise - side.High * 0.6f) * falling;
                float tap = side.Drops.Share() < _dropChance ? side.Drops.Next() : 0f;
                float ring = (side.Ring * _ringTurn - side.Swing * _ringKeep) * _ringKeep + tap;
                side.Swing = side.Ring;
                side.Ring = ring;
                heard += (ring * 0.45f + side.High * 0.25f) * roof;
            }
            return MathF.Tanh(heard);
        }
    }
}
