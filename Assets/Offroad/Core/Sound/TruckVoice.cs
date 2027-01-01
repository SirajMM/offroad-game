using System;

namespace Offroad.Core
{
    /// <summary>How a six-cylinder diesel differs from another: the numbers a sound designer turns. All of them are judgement.</summary>
    public class VoiceConfig
    {
        /// <summary>How differently the cylinders pull, and how much each ignition differs from the one before, as a share.</summary>
        public float Uneven = 0.09f, Restless = 0.07f;
        /// <summary>How much later the pulse of the farthest cylinder reaches the pipe, s: the pipes from the cylinders are not equally long.</summary>
        public float FarCylinder = 0.0016f;
        /// <summary>From the engine to the end of the exhaust and back, s, and how much of a wave comes back.</summary>
        public float PipeTime = 0.0112f, PipeReturn = 0.46f;
        /// <summary>How the engine wanders around its idle speed, as a share.</summary>
        public float Hunting = 0.012f;
        public float Exhaust = 1f, Knock = 1f, Intake = 1f, Turbo = 1f, Air = 1f, Gears = 1f, Ground = 1f, Winch = 1f, Blows = 1f, Haul = 1f;
        /// <summary>1 outside, 0 inside the cab: how much of the high tones arrives.</summary>
        public float Open = 1f;
        /// <summary>The room inside the cab, m, across, up and along: it sings with the tones that fit between its walls. The size of the cab that can hit something, less its walls.</summary>
        public float CabWidth = 1.9f, CabHeight = 1.7f, CabLength = 1.4f;

        /// <summary>How it is heard from the driver's seat: less of the high tones and of the ground, more of what comes through the frame.</summary>
        public static VoiceConfig Cab() => new VoiceConfig { Open = 0f, Knock = 0.7f, Gears = 1.6f, Ground = 0.7f, Blows = 1.2f, Haul = 1.1f };

        /// <summary>The engine without anything else, to compare.</summary>
        public static VoiceConfig EngineOnly() => new VoiceConfig { Air = 0f, Gears = 0f, Ground = 0f, Winch = 0f, Blows = 0f, Haul = 0f };
    }

    /// <summary>
    /// The sound of the truck, worked out sample by sample from <see cref="TruckSound"/>: six cylinders that push gas through an exhaust,
    /// knock on a block that rings, breathe through a turbocharger. Gears, ground, winch and blows have a voice of their own and are added
    /// here. No recordings. Belongs to the sound thread: it shares nothing, calls nothing of Unity and makes no garbage.
    /// </summary>
    public class TruckVoice
    {
        private const int Cylinders = 6, PipeRoom = 2048;
        private const float FadeTime = 0.12f; // s
        private static readonly int[] Order = { 0, 4, 2, 5, 1, 3 }; // 1-5-3-6-2-4, usual for six in a row
        private const float RoomLoud = 0.9f; // judgement
        private const float DoorTime = 0.10f; // s, from outside into the cab and back
        private readonly VoiceConfig _c, _cab = VoiceConfig.Cab();
        private float _in;
        private readonly float _rate, _dt;
        private uint _random = 2463534242;
        private double _crank;
        private int _fired = -1;
        private readonly float[] _strength = new float[Cylinders], _cycle = new float[Cylinders], _late = new float[Cylinders];
        private readonly float[] _pipe = new float[PipeRoom];
        private readonly Ring[] _block = new Ring[8], _box = new Ring[4], _room = new Ring[5];
        private const float Air = 343f; // m/s, the speed of sound
        private readonly GearVoice _gears;
        private readonly GroundVoice _ground;
        private readonly WinchVoice _winch;
        private readonly KnockVoice _blows;
        private readonly StallVoice _stall;
        private readonly WetVoice _wet;
        private readonly HaulVoice _haul;
        private Ring _air1, _suck;
        private int _pipeAt;
        private float _pipeEnd, _knock, _knockNoise, _load, _boost, _turbinePhase, _airLeft, _hiss, _low, _low2, _dc, _wander, _open;
        private bool _braked;
        private float _still; // s since a dead engine came to rest
        private const float Fading = 1f, Silent = 1.4f; // s from there until the last hiss goes, and is gone
        private float _heard; // 0 silent, 1 as loud as it is

        public TruckVoice(VoiceConfig config, float rate)
        {
            _c = config;
            _rate = rate;
            _dt = 1f / rate;
            for (int i = 0; i < Cylinders; i++)
            {
                _strength[i] = 1f + config.Uneven * Noise();
                _cycle[i] = _strength[i];
                _late[i] = config.FarCylinder * MathF.Abs(i - 2.5f) / 2.5f;
            }
            float[] block = { 290f, 465f, 720f, 1080f, 1520f, 2150f, 3050f, 4300f }, box = { 62f, 118f, 205f, 340f };
            for (int i = 0; i < block.Length; i++) _block[i] = Ring.Tuned(block[i], 0.010f / (1f + i * 0.55f), rate);
            for (int i = 0; i < box.Length; i++) _box[i] = Ring.Tuned(box[i], 0.014f / (1f + i * 0.6f), rate);
            // The standing waves of a box: across, up, along, and two that go slantwise.
            float across = 1f / config.CabWidth, up = 1f / config.CabHeight, along = 1f / config.CabLength;
            float[] waves = { across, up, along, MathF.Sqrt(across * across + along * along), MathF.Sqrt(across * across + up * up + along * along) };
            for (int i = 0; i < waves.Length; i++) _room[i] = Ring.Tuned(Air / 2f * waves[i], 0.018f, rate); // seats and lining swallow it soon
            _air1 = Ring.Tuned(3100f, 0.0006f, rate);
            _suck = Ring.Tuned(165f, 0.004f, rate);
            _gears = new GearVoice(rate);
            _ground = new GroundVoice(rate);
            _winch = new WinchVoice(rate);
            _blows = new KnockVoice(rate);
            _stall = new StallVoice(rate);
            _wet = new WetVoice(rate);
            _haul = new HaulVoice(rate);
        }

        private float Noise() // -1 to 1
        {
            _random ^= _random << 13;
            _random ^= _random >> 17;
            _random ^= _random << 5;
            return (int)_random * (1f / 2147483648f);
        }

        /// <summary>The same, but fades out while the game stands still behind a page, and back in after it. Costs nothing while it is silent.</summary>
        public float Next(in TruckSound s, bool runs)
        {
            _heard = Mathx.Clamp01(_heard + (runs ? _dt : -_dt) / FadeTime);
            if (_heard > 0f) return Next(s) * _heard * _heard * (3f - 2f * _heard);
            _blows.Forget();
            _haul.Forget();
            return 0f;
        }

        /// <summary>Where the ear is: 0 as this voice was set up, 1 on the driver's seat. Glides there, so that a change of the view does not crack.</summary>
        public float Inside { get; set; }

        private float Heard(float outside, float inside) => Mathx.Lerp(outside, inside, _in);

        /// <summary>The next sample, between -1 and 1.</summary>
        public float Next(in TruckSound s)
        {
            float noise = Noise();
            if (_in != Inside) _in = Mathx.MoveTowards(_in, Mathx.Clamp01(Inside), _dt / DoorTime);
            _still = s.Dead >= 1f && s.EngineRpm < 3f ? _still + _dt : 0f;
            float all = _still < Silent ? Engine(s, noise) : 0f;
            all += _gears.Next(s.Driving) * Heard(_c.Gears, _cab.Gears) + (_ground.Next(s) + _wet.Next(s.Driving)) * Heard(_c.Ground, _cab.Ground) + _winch.Next(s) * _c.Winch + _blows.Next(s.Driving) * Heard(_c.Blows, _cab.Blows);
            all += _haul.Next(s) * Heard(_c.Haul, _cab.Haul);

            if (_braked && !s.Braked) _airLeft = 1f;
            _braked = s.Braked;
            _airLeft = _airLeft > 1e-20f ? _airLeft * MathF.Exp(-_dt / 0.20f) : 0f;
            all += _air1.Next(noise) * 1.6f * _airLeft * _c.Air;

            if (all == 0f && MathF.Abs(_dc) + MathF.Abs(_open) < 1e-9f) { _dc = _open = 0f; return 0f; } // nothing at all moves: silence, and no work
            _dc += (all - _dc) * 2f * MathF.PI * 24f * _dt; // nothing below what a speaker can do
            all -= _dc;
            _open += (all - _open) * MathF.Min(1f, 2f * MathF.PI * 650f * _dt);
            float open = Heard(_c.Open, _cab.Open), room = _open * 0.8f, side = RoomLoud;
            if (open < 1f) for (int i = 0; i < _room.Length; i++, side = -side) room += _room[i].Next(_open) * side; // by turns, or they would take away what lies between them
            all = Mathx.Lerp(room, all, open);
            return MathF.Tanh(all * 0.85f);
        }

        private float Engine(in TruckSound s, float noise)
        {
            _wander += (Noise() * 40f - _wander) * 3f * _dt;
            float turns = MathF.Max(0f, s.EngineRpm) / 60f, fast = MathF.Min(1f, turns / 40f);
            float share = MathF.Max(-1f, MathF.Min(1f, _wander));
            _load += (Mathx.Clamp01(s.EngineLoad) - _load) * 12f * _dt; // fuel follows, not at once
            _load = Small.Gone(_load);
            float load = 0.14f + 0.86f * _load;

            float phase = Wave.Turn((float)_crank * 3f);
            turns *= StallVoice.Speed(s, phase);
            _crank += turns * (1f + _c.Hunting * share * (1f - fast)) * _dt;
            if (_crank >= 2.0) _crank -= 2.0;
            int slot = (int)(_crank * 3.0) % Cylinders;
            if (slot != _fired)
            {
                _fired = slot;
                int cylinder = Order[slot];
                _cycle[slot] = _strength[cylinder] * (1f + _c.Restless * Noise());
                if (s.Labour + s.Catch + s.Starter > 0f) _cycle[slot] *= _stall.Fire(s);
                // Late, hard burning at idle gives the nail of a diesel; under load the pressure rises more softly but higher.
                _knock = _cycle[slot] * (0.62f + 0.38f * load) * (1.25f - 0.5f * fast);
                if (s.Catch > 0f) _knock *= 1f - 0.35f * s.Catch; // a single piece that rings alone would crack
                if (s.Dead > 0f) _knock *= 1f - 0.9f * s.Dead; // only air is pressed together
            }

            // Exhaust: the valve opens against high pressure: a steep blow, then the piston pushes out the rest.
            float pulses = 0f;
            for (int i = 0; i < Cylinders; i++)
            {
                double opens = i / 3.0 + 0.40 + _late[Order[i]] * turns;
                if (opens >= 2.0) opens -= 2.0;
                float since = (float)(_crank - opens);
                if (since < 0f) since += 2f;
                if (since > 0.75f) continue;
                float x = since * 13f, y = since * 5f;
                pulses += _cycle[i] * (x * MathF.Exp(1f - x) * (0.35f + 0.65f * load) + 0.32f * y * MathF.Exp(1f - y));
            }
            float blow = pulses * (0.2f + 0.8f * load);
            blow += noise * pulses * pulses * 0.13f * load; // the gas tears at the valve
            if (s.Dead > 0f) blow *= 1f - s.Dead + s.Dead * 0.42f * MathF.Min(1f, turns); // no fire: it breathes out what it breathed in, and stands with a valve half open in silence
            int back = Math.Min(PipeRoom - 1, (int)(_c.PipeTime * _rate));
            float returned = _pipe[(_pipeAt - back + PipeRoom) & (PipeRoom - 1)];
            _pipeEnd += (returned - _pipeEnd) * 0.32f;
            float inPipe = blow - _c.PipeReturn * _pipeEnd;
            _pipe[_pipeAt] = inPipe;
            _pipeAt = (_pipeAt + 1) & (PipeRoom - 1);
            float cut = MathF.Min(1f, 2f * MathF.PI * (380f + 1300f * load * fast) * _dt);
            _low += (inPipe - _low) * cut;
            _low2 += (_low - _low2) * cut;
            float exhaust = _low2 * 0.45f;
            exhaust += _box[0].Next(_low) * 2.6f + _box[1].Next(_low) * 2.0f + _box[2].Next(_low) * 1.3f + _box[3].Next(_low) * 0.9f;
            exhaust = MathF.Tanh(exhaust * (0.8f + 0.7f * load)) * (0.75f + 0.35f * load); // a loaded exhaust barks

            // The block, struck by each ignition and by everything that has play in it.
            _knock *= MathF.Exp(-_dt / 0.0009f);
            _knockNoise += (noise - _knockNoise) * 0.6f;
            float hit = _knock * (0.55f + 0.75f * _knockNoise) + noise * 0.010f * fast, block = 0f;
            for (int i = 0; i < _block.Length; i++) block += _block[i].Next(hit) * (5.2f - 0.42f * i);

            // Breathing in: hollow, louder with speed. And the turbocharger behind it.
            _boost += (load * MathF.Min(1f, turns / 27f) - _boost) * (load > _boost ? 1.1f : 2.2f) * _dt;
            _hiss += (noise - _hiss) * 0.45f;
            float intake = _suck.Next(pulses * 0.25f + noise * 0.35f * fast) * 1.1f * fast;
            _turbinePhase += (1500f + 5200f * _boost) * _dt;
            _turbinePhase -= MathF.Floor(_turbinePhase);
            float turbo = MathF.Sin(2f * MathF.PI * _turbinePhase) * 0.010f * _boost * _boost + _hiss * 0.055f * _boost * (0.4f + 0.6f * fast);

            float all = exhaust * 0.66f * _c.Exhaust + block * 0.50f * Heard(_c.Knock, _cab.Knock) + intake * 0.5f * _c.Intake + turbo * _c.Turbo;
            all += _stall.Next(s, turns, phase) * Heard(1f, 1.3f);
            if (_still <= Fading) return all;
            if (_still + _dt >= Silent) Rest();
            return all * (Silent - _still) / (Silent - Fading);
        }

        /// <summary>Nothing is left in pipe and filters: the engine is started from rest, and numbers that get smaller for ever are slow to work with.</summary>
        private void Rest()
        {
            Array.Clear(_pipe, 0, PipeRoom);
            for (int i = 0; i < _block.Length; i++) _block[i].Rest();
            for (int i = 0; i < _box.Length; i++) _box[i].Rest();
            _suck.Rest();
            _pipeEnd = _knock = _knockNoise = _load = _boost = _hiss = _low = _low2 = 0f;
        }
    }
}
