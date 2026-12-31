using System;

namespace Offroad.Core
{
    /// <summary>What the hand shall feel now.</summary>
    public enum Touch { None, Light, Middle, Hard }

    /// <summary>
    /// Decides from the copy of the truck's state what is worth a vibration: blows of the body, the winch at its limit, wheels that spin on the spot. Seldom, because what
    /// vibrates all the time is not felt any more. It gives nothing back to the simulation. All limits are judgement, nobody has held a phone with it yet.
    /// </summary>
    public class TouchEar
    {
        public const float Gap = 0.18f;           // s at least between any two
        public const int MostInWindow = 5;        // and no more than this many
        public const float Window = 3f;           // in so many seconds, except for hard blows
        private const float Calm = 0.45f;         // s after a blow in which a weaker one is not told
        private const float BlowMiddle = 0.3f, BlowHard = 0.65f; // of a spring at its stop, 0 to 1
        private const float KnockMiddle = 0.35f, KnockHard = 1f; // m/s lost or gained in one step of 0.01 s; tyres manage 0.1
        private const float SpinSpeed = 2.5f, SpinAfter = 0.4f, SpinEvery = 0.6f, SpinSeldom = 2f, SpinLong = 3f; // m/s, then s
        private const float PullFull = 0.92f, PullLess = 0.75f, PullEvery = 1.5f; // of the most the winch can, s

        private readonly SpringEar _springs = new SpringEar();
        private readonly float[] _told = new float[MostInWindow]; // s since each of the last ones
        private float _dt, _since = 10f, _speed, _knock, _winch, _pull, _spins, _spinTold, _pullTold;
        private int _next, _stops, _spinning;
        private Touch _last;
        private bool _began, _full;

        public TouchEar() => Array.Fill(_told, 100f);

        public void Begin(in TruckState truck, float dt)
        {
            _dt = dt;
            _springs.Begin();
            _spinning = 0;
            // Exactly 0: it was set down somewhere, or has stood before. No blow stops a truck to the last bit.
            _knock = _began && truck.Speed != 0f ? MathF.Abs(truck.Speed - _speed) * 0.01f / dt : 0f;
            _speed = truck.Speed;
            _began = true;
            _winch = 0f;
        }

        public void Add(in WheelState wheel, SuspensionConfig springs)
        {
            _springs.Add(wheel, springs, _dt);
            if (wheel.Grounded && MathF.Abs(wheel.TreadSpeed) - MathF.Abs(wheel.GroundSpeed) > SpinSpeed) _spinning++;
        }

        /// <param name="share">Of the most it can pull. Not called while it is not hooked.</param>
        public void Winch(float share) => _winch = share >= 0f ? MathF.Min(share, 1f) : 0f;

        public Touch End()
        {
            _springs.End();
            _since += _dt;
            for (int i = 0; i < _told.Length; i++) _told[i] += _dt;

            Touch now = Touch.None;
            if (_springs.Stop.Count != _stops) now = Of(_springs.Stop.Strength, BlowMiddle, BlowHard);
            _stops = _springs.Stop.Count;
            now = Most(now, Of(_knock, KnockMiddle, KnockHard));

            // The pull jumps from step to step while the winch reels; its mean is what moves the truck.
            _pull += (_winch - _pull) * MathF.Min(1f, _dt / 0.15f);
            _pullTold += _dt;
            if (_full && _pull < PullLess) _full = false;
            else if (!_full && _pull > PullFull) { _full = true; now = Most(now, Touch.Middle); _pullTold = 0f; }
            else if (_full && _pullTold >= PullEvery) { now = Most(now, Touch.Light); _pullTold = 0f; }

            _spins = _spinning >= 2 ? _spins + _dt : MathF.Max(0f, MathF.Min(_spins, SpinAfter) - _dt); // one wheel in the air is nothing the driver feels
            _spinTold += _dt;
            if (_spins >= SpinAfter && _spinTold >= (_spins < SpinLong ? SpinEvery : SpinSeldom)) { now = Most(now, Touch.Light); _spinTold = 0f; }

            if (now == Touch.None || _since < Gap || (_since < Calm && now < _last)) return Touch.None;
            if (now != Touch.Hard && _told[_next] < Window) return Touch.None; // the oldest of the last ones is still too near
            _told[_next] = 0f;
            _next = (_next + 1) % _told.Length;
            _since = 0f;
            return _last = now;
        }

        private static Touch Of(float value, float middle, float hard) => value >= hard ? Touch.Hard : value >= middle ? Touch.Middle : Touch.None;
        private static Touch Most(Touch a, Touch b) => a > b ? a : b;
    }
}
