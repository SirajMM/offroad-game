using System;

namespace Offroad.Core
{
    /// <summary>
    /// The sound of a trailer: its tyres, the ring that knocks in the hook, boards and chains that jump when it is empty, its springs at their ends. It has a place of its own behind the truck. Pitches are
    /// judgement. Belongs to the sound thread, makes no garbage, and costs nearly nothing while it stands.
    /// </summary>
    public class TrailerVoice
    {
        private const float FadeTime = 0.12f, DoorTime = 0.10f; // s, as the truck has them
        private const int Boards = 6;
        private readonly float _rate, _dt, _beat;
        private readonly int _block;
        private readonly GroundVoice _ground;
        private readonly Grain[] _boards = new Grain[Boards];
        private readonly KnockBody _hitch = new KnockBody(new[] { 172f, 447f, 1190f }, new[] { 0.026f, 0.017f, 0.009f }, new[] { 0.40f, 0.34f, 0.20f }, 0.0016f, 0.30f);
        private readonly KnockBody _stop = new KnockBody(new[] { 66f, 141f, 360f }, new[] { 0.040f, 0.024f, 0.010f }, new[] { 0.62f, 0.42f, 0.18f }, 0.0050f);
        private readonly KnockBody _droop = new KnockBody(new[] { 118f, 310f, 800f }, new[] { 0.020f, 0.012f, 0.007f }, new[] { 0.26f, 0.18f, 0.09f }, 0.0026f, 0.35f);
        private Dice _dice = new Dice(2463534242);
        private int _left, _next, _hitches, _stops, _droops;
        private bool _knows, _strikes, _rattles;
        private float _heard, _in, _dull;

        public TrailerVoice(float rate)
        {
            _rate = rate;
            _dt = 1f / rate;
            _block = Math.Max(8, (int)(rate / 1500f));
            _beat = _block / rate;
            _ground = new GroundVoice(rate, 1099087573);
        }

        /// <summary>1 while the ear is in the cab of the truck.</summary>
        public float Inside { get; set; }

        /// <summary>The next sample, between -1 and 1. Fades while the game stands still, and costs nothing then.</summary>
        public float Next(in TrailerSound s, bool runs = true)
        {
            _heard = Mathx.Clamp01(_heard + (runs ? _dt : -_dt) / FadeTime);
            if (_heard <= 0f) { _knows = false; return 0f; }
            if (_in != Inside) _in = Mathx.MoveTowards(_in, Mathx.Clamp01(Inside), _dt / DoorTime);
            if (--_left < 0) Care(s);
            float all = _ground.Next(s.Wheels);
            if (_strikes)
            {
                if (_hitch.Busy) all += _hitch.Next();
                if (_stop.Busy) all += _stop.Next();
                if (_droop.Busy) all += _droop.Next();
            }
            if (_rattles) for (int i = 0; i < Boards; i++) if (_boards[i].Busy) all += _boards[i].Next();
            if (all == 0f && MathF.Abs(_dull) < 1e-9f) { _dull = 0f; return 0f; }
            _dull += (all - _dull) * MathF.Min(1f, 2f * MathF.PI * 650f * _dt);
            if (_in > 0f) all = Mathx.Lerp(all, _dull * 0.7f, _in); // through the back wall of the cab
            return MathF.Tanh(all * 0.85f) * _heard * _heard * (3f - 2f * _heard);
        }

        private void Care(in TrailerSound s)
        {
            _left = _block - 1;
            if (!_knows)
            {
                (_hitches, _stops, _droops) = (s.Hitch.Count, s.Wheels.Driving.Stop.Count, s.Wheels.Driving.Droop.Count);
                _knows = true;
            }
            if (KnockVoice.New(s.Hitch, ref _hitches)) _hitch.Strike(s.Hitch.Strength, _rate, ref _dice);
            if (KnockVoice.New(s.Wheels.Driving.Stop, ref _stops)) _stop.Strike(s.Wheels.Driving.Stop.Strength, _rate, ref _dice);
            if (KnockVoice.New(s.Wheels.Driving.Droop, ref _droops)) _droop.Strike(s.Wheels.Driving.Droop.Strength, _rate, ref _dice);
            _hitch.Care(_beat, _rate, ref _dice);
            _stop.Care(_beat, _rate, ref _dice);
            _droop.Care(_beat, _rate, ref _dice);
            _strikes = _hitch.Busy || _stop.Busy || _droop.Busy;

            float rattle = s.Rattle > 0f ? MathF.Min(1f, s.Rattle) : 0f;
            if (rattle > 0f && _dice.Share() < (6f + 34f * rattle) * _beat)
            {
                // Planks clap low and dry; one in four is a chain or a pin, high and thin.
                float size = _dice.Share(), loud = (0.35f + 0.65f * rattle) * (0.25f + 0.75f * size * size);
                bool chain = _dice.Share() < 0.25f;
                int wait = (int)(_dice.Share() * _block);
                _next = (_next + 1) % Boards;
                _boards[_next].Strike(chain ? 2300f + 1900f * _dice.Share() : 210f + 330f * _dice.Share(), chain ? 0.006f : 0.011f, (chain ? 0.10f : 0.42f) * loud, _rate, wait);
                _next = (_next + 1) % Boards;
                if (!chain) _boards[_next].Strike(780f + 700f * _dice.Share(), 0.004f, 0.27f * loud, _rate, wait);
            }
            _rattles = false;
            for (int i = 0; i < Boards; i++) { _boards[i].Care(_beat); _rattles |= _boards[i].Busy; }
        }
    }
}
