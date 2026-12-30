using System;

namespace Offroad.Core
{
    /// <summary>Three resonances struck by one short push. It begins and ends at zero, so there is no crack.</summary>
    internal class KnockBody
    {
        private readonly float[] _hertz, _seconds, _loud;
        private readonly float _push;
        private readonly Grain[] _rings = new Grain[3];
        private readonly float[] _share = new float[3];
        private float _strength, _at = 1f, _step, _again, _wait;
        public bool Busy;

        /// <param name="push">s the push lasts: long for rubber, short for steel.</param>
        /// <param name="again">How strongly it falls back a moment later, as a share.</param>
        public KnockBody(float[] hertz, float[] seconds, float[] loud, float push, float again = 0f)
        {
            _hertz = hertz;
            _seconds = seconds;
            _loud = loud;
            _push = push;
            _again = again;
        }

        public void Strike(float strength, float rate, ref Dice dice, bool first = true)
        {
            if (first && _again > 0f) _wait = 0.07f + 0.05f * dice.Share();
            _strength = strength * (0.9f + 0.1f * dice.Next());
            float push = _push * (1.3f - 0.5f * strength); // hard blows are short, that makes them bright
            _step = 1f / (push * rate);
            _at = 0f;
            for (int i = 0; i < 3; i++)
            {
                float hertz = _hertz[i] * (1f + 0.07f * dice.Next());
                _rings[i].Strike(hertz, _seconds[i], 0f, rate, -1);
                // As loud as asked for, however long the push is.
                _share[i] = _loud[i] * (0.85f + 0.15f * dice.Next()) * 2f * _step * MathF.Sin(2f * MathF.PI * hertz / rate);
            }
            Busy = true;
        }

        public void Care(float seconds, float rate, ref Dice dice)
        {
            if (!Busy) return;
            if (_wait > 0f && (_wait -= seconds) <= 0f) Strike(_strength * _again, rate, ref dice, false);
            if (_at < 1f) return; // they are still being pushed
            for (int i = 0; i < 3; i++) _rings[i].Care(seconds);
            Busy = _wait > 0f || _rings[0].Busy || _rings[1].Busy || _rings[2].Busy;
        }

        public float Next()
        {
            float push = 0f;
            if (_at < 1f)
            {
                push = 4f * _at * (1f - _at);
                push *= push * _strength;
                _at += _step;
            }
            return _rings[0].Next(push * _share[0]) + _rings[1].Next(push * _share[1]) + _rings[2].Next(push * _share[2]);
        }
    }
}
