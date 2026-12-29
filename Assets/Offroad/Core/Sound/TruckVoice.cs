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
        public float Exhaust = 1f, Knock = 1f, Intake = 1f, Turbo = 1f, Gears = 1f, Ground = 1f, Winch = 1f;
        /// <summary>1 outside, 0 inside the cab: how much of the high tones arrives.</summary>
        public float Open = 1f;
    }

    /// <summary>
    /// The sound of the truck, worked out sample by sample from <see cref="TruckSound"/>: six cylinders that push gas through an exhaust,
    /// knock on a block that rings, breathe through a turbocharger; gears, tyres on the ground, brake air, winch. No recordings. Belongs to
    /// the sound thread: it shares nothing, calls nothing of Unity and makes no garbage.
    /// </summary>
    public class TruckVoice
    {
        private const int Cylinders = 6, PipeRoom = 2048;
        private const float FadeTime = 0.12f; // s
        private static readonly int[] Order = { 0, 4, 2, 5, 1, 3 }; // 1-5-3-6-2-4, usual for six in a row
        private readonly VoiceConfig _c;
        private readonly float _rate, _dt;
        private uint _random = 2463534242;
        private double _crank;
        private int _fired = -1;
        private readonly float[] _strength = new float[Cylinders], _cycle = new float[Cylinders], _late = new float[Cylinders];
        private readonly float[] _pipe = new float[PipeRoom];
        private readonly Ring[] _block = new Ring[8], _box = new Ring[4];
        private Ring _stone1, _stone2, _mud1, _mud2, _air1, _suck;
        private int _pipeAt;
        private float _pipeEnd, _knock, _knockNoise, _load, _boost, _turbinePhase, _gearPhase, _axlePhase, _winchPhase, _treadPhase, _airLeft, _bubble, _bubbleGoal, _hiss, _low, _low2, _dc, _wander, _open;
        private float _stone;
        private bool _braked;
        private float _heard; // 0 silent, 1 as loud as it is

        /// <summary>A tuned resonance: rings after a knock and dies away.</summary>
        private struct Ring
        {
            private float _a, _b, _gain, _y1, _y2;
            public static Ring Tuned(float hertz, float seconds, float rate)
            {
                float r = MathF.Exp(-1f / (seconds * rate)), w = 2f * MathF.PI * hertz / rate;
                return new Ring { _a = 2f * r * MathF.Cos(w), _b = -r * r, _gain = (1f - r) * MathF.Sqrt(1f - 2f * r * MathF.Cos(2f * w) + r * r) };
            }
            public float Next(float x)
            {
                float y = _gain * x + _a * _y1 + _b * _y2;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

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
            _stone1 = Ring.Tuned(1700f, 0.0016f, rate);
            _stone2 = Ring.Tuned(3900f, 0.0008f, rate);
            _mud1 = Ring.Tuned(150f, 0.006f, rate);
            _mud2 = Ring.Tuned(580f, 0.0025f, rate);
            _air1 = Ring.Tuned(3100f, 0.0006f, rate);
            _suck = Ring.Tuned(165f, 0.004f, rate);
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
            return _heard > 0f ? Next(s) * _heard * _heard * (3f - 2f * _heard) : 0f;
        }

        /// <summary>The next sample, between -1 and 1.</summary>
        public float Next(in TruckSound s)
        {
            float noise = Noise();
            _wander += (Noise() * 40f - _wander) * 3f * _dt;
            float turns = MathF.Max(0f, s.EngineRpm) / 60f, fast = MathF.Min(1f, turns / 40f);
            float share = MathF.Max(-1f, MathF.Min(1f, _wander));
            _load += (Mathx.Clamp01(s.EngineLoad) - _load) * 12f * _dt; // fuel follows, not at once
            float load = 0.14f + 0.86f * _load;

            _crank += turns * (1f + _c.Hunting * share * (1f - fast)) * _dt;
            if (_crank >= 2.0) _crank -= 2.0;
            int slot = (int)(_crank * 3.0) % Cylinders;
            if (slot != _fired)
            {
                _fired = slot;
                int cylinder = Order[slot];
                _cycle[slot] = _strength[cylinder] * (1f + _c.Restless * Noise());
                // Late, hard burning at idle gives the nail of a diesel; under load the pressure rises more softly but higher.
                _knock = _cycle[slot] * (0.62f + 0.38f * load) * (1.25f - 0.5f * fast);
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

            // Teeth of the gearbox and of the axles, as loud as what they carry.
            float shaft = s.WheelTurns * 6.5f;
            _gearPhase += s.GearboxRpm / 60f * 19f * _dt;
            _gearPhase -= MathF.Floor(_gearPhase);
            _axlePhase += shaft * 11f * _dt;
            _axlePhase -= MathF.Floor(_axlePhase);
            float gears = (MathF.Sin(2f * MathF.PI * _gearPhase) + 0.45f * MathF.Sin(4f * MathF.PI * _gearPhase) + 0.2f * MathF.Sin(6f * MathF.PI * _gearPhase)) * 0.026f * (0.12f + s.Carried) * MathF.Min(1f, s.GearboxRpm / 500f)
                + MathF.Sin(2f * MathF.PI * _axlePhase) * 0.022f * (0.15f + s.Carried) * MathF.Min(1f, shaft / 8f);

            float all = exhaust * 0.66f * _c.Exhaust + block * 0.50f * _c.Knock + intake * 0.5f * _c.Intake + turbo * _c.Turbo + gears * _c.Gears;
            all += Ground(s, noise) * 0.30f * _c.Ground + Winch(s, noise) * _c.Winch;

            if (_braked && !s.Braked) _airLeft = 1f;
            _braked = s.Braked;
            _airLeft *= MathF.Exp(-_dt / 0.20f);
            all += _air1.Next(noise) * 1.6f * _airLeft;

            _dc += (all - _dc) * 2f * MathF.PI * 24f * _dt; // nothing below what a speaker can do
            all -= _dc;
            _open += (all - _open) * MathF.Min(1f, 2f * MathF.PI * 650f * _dt);
            all = Mathx.Lerp(_open * 0.8f, all, _c.Open);
            return MathF.Tanh(all * 0.85f);
        }

        /// <summary>Stones hit one by one, mud smacks and sucks, the tread hums on hard ground.</summary>
        private float Ground(in TruckSound s, float noise)
        {
            float speed = MathF.Abs(s.Speed), rolling = speed + 0.7f * s.Slip, sound = 0f;
            if (s.Loose > 0f)
            {
                _stone = (Noise() * 0.5f + 0.5f) < rolling * 230f * _dt * s.Loose ? Noise() * (0.35f + 0.65f * MathF.Min(1f, rolling / 8f)) : 0f;
                sound += _stone1.Next(_stone * 22f) + _stone2.Next(_stone * 20f) * 0.6f;
                sound += _hiss * 0.10f * MathF.Min(1f, rolling / 14f) * s.Loose;
            }
            if (s.Soft > 0f)
            {
                if ((Noise() * 0.5f + 0.5f) < (3f + 10f * MathF.Min(1f, s.Slip / 4f)) * _dt) _bubbleGoal = Noise() * 0.5f + 0.5f;
                _bubble += (_bubbleGoal - _bubble) * 40f * _dt;
                _bubbleGoal *= 1f - 9f * _dt;
                float wet = MathF.Min(1f, rolling / 5f) * s.Soft * (0.25f + _bubble) * (0.6f + 2f * s.Sink);
                sound += (_mud1.Next(noise) * 32f + _mud2.Next(noise) * 9f) * wet;
            }
            _treadPhase += speed / 0.21f * _dt;
            _treadPhase -= MathF.Floor(_treadPhase);
            return sound + MathF.Sin(2f * MathF.PI * _treadPhase) * 0.035f * MathF.Min(1f, speed / 12f) * (1f - MathF.Min(1f, s.Soft));
        }

        /// <summary>Its motor sinks in pitch the harder it pulls.</summary>
        private float Winch(in TruckSound s, float noise)
        {
            float reel = MathF.Min(1f, MathF.Abs(s.WinchSpeed) / 0.1f);
            if (reel <= 0f) return 0f;
            _winchPhase += (520f - 270f * s.WinchPull) * _dt;
            _winchPhase -= MathF.Floor(_winchPhase);
            return reel * ((2f * _winchPhase - 1f) * 0.045f + noise * 0.012f) * (0.6f + 0.6f * s.WinchPull);
        }
    }
}
