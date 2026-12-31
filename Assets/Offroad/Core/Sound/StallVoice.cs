using System;

namespace Offroad.Core
{
    /// <summary>
    /// What is heard only of an engine that is dragged down, dies and is started again: the crank that nearly stands still before each ignition, frame and sheet metal that shake with it, and the
    /// starter motor. On trial with the engine that can stall, docs/plans/engine-stall.md; an engine that runs never wakes it. All strengths are judgement. Belongs to the sound thread.
    /// </summary>
    internal class StallVoice
    {
        /// <summary>Teeth round the flywheel; judgement, as many as such rings usually have.</summary>
        public const int RingTeeth = 132;
        private const float MostSwing = 0.50f, StarterSwing = 0.07f, FadeTime = 0.025f, RunDown = 0.16f; // shares of the speed; s
        private readonly float _rate, _dt;
        private readonly Grain[] _shakes = new Grain[4];
        private Dice _dice = new Dice(1597334677);
        private float _spin, _hertz, _phase, _brush;
        private int _care;

        public StallVoice(float rate)
        {
            _rate = rate;
            _dt = 1f / rate;
        }

        /// <summary>
        /// How fast the crank turns now against its mean. Each piston has to be pressed up against the air above it: at 2000 turns nobody feels that, below idle speed the engine hesitates before every
        /// ignition. The mean over one ignition stays what the simulation says.
        /// </summary>
        /// <param name="phase">0 at an ignition, 1 at the next.</param>
        public static float Speed(in TruckSound s, float phase)
        {
            float swing = MathF.Max(MostSwing * s.Labour, StarterSwing * s.Starter);
            return swing <= 0f ? 1f : (1f - swing * Wave.Sine(Wave.Turn(phase + 0.25f))) / MathF.Sqrt(1f - swing * swing);
        }

        /// <summary>An ignition. Returns how strong it is: evenly 1 for an engine that runs well.</summary>
        public float Fire(in TruckSound s)
        {
            float strong = 1f;
            if (s.Labour > 0f) strong += 0.55f * s.Labour * _dice.Next();
            if (s.Catch > 0f) strong += s.Catch * (0.75f * _dice.Next() - 0.15f); // cold cylinders: one bangs, the next one misses
            strong = MathF.Max(0.05f, strong);
            float shakes = s.Labour * strong + 0.45f * s.Catch * strong + 0.12f * s.Starter;
            if (shakes < 0.01f) return strong;
            _shakes[0].Strike(49f + 3f * _dice.Next(), 0.028f, 0.19f * shakes, _rate);
            _shakes[1].Strike(103f + 7f * _dice.Next(), 0.015f, 0.15f * shakes, _rate);
            _shakes[2].Strike(236f + 20f * _dice.Next(), 0.008f, 0.070f * shakes, _rate);
            _shakes[3].Strike(640f + 90f * _dice.Next(), 0.005f, 0.030f * shakes * shakes, _rate, (int)(0.004f * _rate)); // loose metal answers a moment later
            _care = 0;
            return strong;
        }

        /// <param name="turns">Of the crank in a second, now.</param>
        public float Next(in TruckSound s, float turns, float phase)
        {
            float sound = 0f;
            if (_care >= 0)
            {
                bool busy = false;
                for (int i = 0; i < _shakes.Length; i++) if (_shakes[i].Busy) { sound += _shakes[i].Next(); busy = true; }
                if (++_care >= 256) { for (int i = 0; i < _shakes.Length; i++) _shakes[i].Care(_care * _dt); _care = 0; }
                if (!busy) _care = -1;
            }
            _spin = Mathx.MoveTowards(_spin, s.Starter > 0.5f ? 1f : 0f, _dt / (s.Starter > 0.5f ? FadeTime : 3f * FadeTime));
            if (_spin <= 0f) { _hertz = 0f; return sound; }
            // Its small wheel turns the ring of the flywheel, so it sings with the crank. Pulled out again it runs down by itself.
            if (s.Starter > 0.5f) _hertz = turns * RingTeeth; else _hertz -= _hertz * _dt / RunDown;
            _phase = Wave.Turn(_phase + _hertz * _dt);
            _brush += (_dice.Next() - _brush) * 0.35f;
            float works = 0.75f + 0.25f * Wave.Sine(Wave.Turn(phase + 0.25f)); // hardest just before a piston is over its top
            float tone = Wave.Sine(_phase) + 0.60f * Wave.Sine(Wave.Turn(2f * _phase)) + 0.35f * Wave.Sine(Wave.Turn(3f * _phase)) + 0.18f * Wave.Sine(Wave.Turn(4f * _phase));
            return sound + (tone * 0.13f + _brush * 0.08f) * works * _spin * _spin * (3f - 2f * _spin);
        }

        /// <summary>Nothing rings and no starter turns.</summary>
        public bool Quiet => _spin <= 0f && _care < 0;
    }
}
