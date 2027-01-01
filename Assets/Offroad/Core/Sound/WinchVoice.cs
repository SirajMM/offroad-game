using System;

namespace Offroad.Core
{
    /// <summary>
    /// The winch: a motor whose pitch follows the speed of the drum, so it sinks the harder it pulls and only growls when it can no more; and a
    /// cable that creaks on the drum while its pull changes. Belongs to the sound thread.
    /// </summary>
    internal class WinchVoice
    {
        private const float Standing = 48f, PerSpeed = 390f, Highest = 780f; // Hz, Hz for each m/s of cable, Hz; judgement
        private readonly float _rate, _dt, _beat, _soon;
        private readonly int _block;
        private readonly Grain[] _creaks = new Grain[4];
        private Dice _dice = new Dice(77465321);
        private Glide _loud;
        private float _phase, _hertz, _rough, _rattle, _mean;
        private int _left, _next;
        private bool _awake, _creaking;

        public WinchVoice(float rate)
        {
            _rate = rate;
            _dt = 1f / rate;
            _block = Math.Max(8, (int)(rate / 1500f));
            _beat = _block / rate;
            _soon = 1f - MathF.Exp(-_beat / 0.060f); // a motor does not start or stop at once
        }

        public float Next(in TruckSound s)
        {
            if (--_left < 0) Care(s);
            if (!_awake) return 0f;
            float sound = 0f, loud = _loud.Next();
            if (loud > 0f)
            {
                _phase += _hertz * _dt;
                if (_phase >= 1f) _phase -= 1f;
                _rattle += (_dice.Next() - _rattle) * 0.25f;
                float tone = Wave.Sine(_phase) + 0.55f * Wave.Sine(Wave.Turn(2f * _phase)) + 0.35f * Wave.Sine(Wave.Turn(3f * _phase)) + 0.2f * Wave.Sine(Wave.Turn(5f * _phase));
                sound = (tone * (1f + 0.25f * _rough) + _rattle * 0.8f) * loud;
            }
            if (_creaking) for (int i = 0; i < _creaks.Length; i++) if (_creaks[i].Busy) sound += _creaks[i].Next();
            return sound;
        }

        private void Care(in TruckSound s)
        {
            _left = _block - 1;
            float on = s.Driving.WinchReel, was = _loud.Value;
            float hertz = MathF.Min(Highest, Standing + PerSpeed * s.WinchSpeed), goal = was + (0.055f * on * (0.45f + 0.75f * s.WinchPull) - was) * _soon;
            float lets = s.Driving.Haul.LetOut;
            if (lets > 0f)
            {
                // Letting out, the load helps the motor instead of holding it back: lighter, and no louder when the cable pulls. What holds the load then is the brake, see HaulVoice.
                hertz *= 1f - 0.15f * lets;
                goal = was + (0.055f * on * (0.45f + 0.75f * s.WinchPull * (1f - lets)) - was) * _soon;
            }
            _hertz = was < 1e-5f ? Standing : on > 0f ? _hertz + (hertz - _hertz) * _soon : _hertz * (1f - 0.5f * _soon); // runs down when switched off
            _rough += (_dice.Next() * 3f - _rough) * MathF.Min(1f, _beat / 0.02f);
            if (goal < 1e-6f) _loud.Stay(0f); else _loud.To(goal, _block);

            // The cable settles on the drum whenever its pull changes, higher the tighter it is. A steady pull is quiet.
            _mean += (s.WinchPull - _mean) * _soon;
            _mean = Small.Gone(_mean);
            float work = MathF.Min(1f, s.Driving.CableWork / 0.5f) + 0.25f * MathF.Min(1f, s.WinchSpeed);
            if (_mean > 0.08f && work > 0.01f && _dice.Share() < 16f * work * _mean * _beat)
            {
                float pitch = (260f + 620f * _mean) * (0.8f + 0.5f * _dice.Share()), size = _dice.Share();
                _next = (_next + 1) & 3;
                _creaks[_next].Strike(pitch, 0.006f + 0.012f * _dice.Share(), 0.21f * _mean * (0.2f + 0.8f * size * size), _rate, (int)(_dice.Share() * _block), 1.5f * _dice.Next());
            }
            _creaking = false;
            for (int i = 0; i < _creaks.Length; i++) { _creaks[i].Care(_beat); _creaking |= _creaks[i].Busy; }
            _awake = _creaking || goal >= 1e-6f;
        }
    }
}
