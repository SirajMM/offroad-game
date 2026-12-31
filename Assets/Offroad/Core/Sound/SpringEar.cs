using System;

namespace Offroad.Core
{
    /// <summary>Hears springs reach their ends, on the truck and on what it tows. The hardest blow of a step counts for all wheels.</summary>
    internal class SpringEar
    {
        private const int MostWheels = 16;
        private readonly float[] _pushed = new float[MostWheels], _rested = new float[MostWheels];
        private float _hitStop, _hitDroop;
        private int _wheel;
        /// <summary>Struck since it listens, at the upper and at the lower end.</summary>
        public Blow Stop, Droop;

        public SpringEar() => Array.Fill(_pushed, -1f);

        public void Begin()
        {
            _wheel = 0;
            _hitStop = _hitDroop = 0f;
        }

        public void Add(in WheelState wheel, SuspensionConfig springs, float dt)
        {
            if (_wheel >= MostWheels) return;
            int i = _wheel++;
            float now = wheel.Compression, before = _pushed[i], stop = 1f - springs.BumpStopZone;
            _pushed[i] = now >= 0f ? now : -1f;
            _rested[i] += dt;
            if (!(before >= 0f && now >= 0f)) return;
            // The damper of the simulation does not know more than 3 m/s either: a ray that finds a rock jumps.
            float speed = Mathx.Clamp((now - before) * springs.Travel / dt, 0f, 3f);
            if (now >= stop && before < stop && speed > 0.15f) _hitStop = MathF.Max(_hitStop, speed / 2.5f);
            if (now >= 1f && before < 1f && speed > 0.15f) _hitStop = MathF.Max(_hitStop, 0.4f + speed / 2.5f); // through the rubber
            // The simulation lets a wheel drop in no time, so how far it dropped says how hard it lands in its strap, not how fast.
            if (!wheel.Grounded && before > 0.05f && _rested[i] > 0.4f)
            {
                _hitDroop = MathF.Max(_hitDroop, before);
                _rested[i] = 0f;
            }
        }

        public void End()
        {
            Stop.Strike(_hitStop);
            Droop.Strike(_hitDroop);
        }
    }
}
