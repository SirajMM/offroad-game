using System;

namespace Offroad.Core
{
    /// <summary>
    /// What is heard of recovering and carrying, besides <see cref="DrivingSound"/>: cable, logs, play in the drivetrain, springs. On trial; without the trial all of it is 0 and nobody plays it.
    /// </summary>
    public struct HaulSound
    {
        /// <summary>How much the motor of the winch lets cable out, and how hard the brake of the drum rubs while cable goes out under load, 0 to 1.</summary>
        public float LetOut, Drag;
        /// <summary>How much logs rub on each other and on the stakes, and how much loaded springs do while they move, 0 to 1.</summary>
        public float Logs, Springs;
        /// <summary>The cable comes under load, and loses it; a log meets a stake or the next one; the play is taken up when the load comes back; axles are joined or let go.</summary>
        public Blow Taut, Slack, Log, TakeUp, Lock;

        internal void Check()
        {
            Keep(ref LetOut);
            Keep(ref Drag);
            Keep(ref Logs);
            Keep(ref Springs);
        }

        private static void Keep(ref float value) => value = value > 0f ? MathF.Min(value, 1f) : 0f; // also when it is not a number
    }

    /// <summary>
    /// Hears in the state of the truck what belongs to recovering and carrying. It only compares what the simulation says with what it said a step before. Where something strikes and how hard are measured values; from
    /// which value on it can be heard is judgement. Belongs to the thread of the physics.
    /// </summary>
    internal class HaulEar
    {
        private const int MostWheels = 16;
        private const float UsualLoad = 20000f; // N on a wheel, as in TruckEar
        private const float Settles = 0.1f;     // s, in which the reading of the cable evens out its pull

        private const float Across = 0.15f;     // g; less than that logs under their lashings do not go over to the other side

        private HaulSound _s;
        private float _dt;

        private bool _began, _diffLock, _allWheels;
        private float _idle = 10f, _sinceTake = 10f;
        private int _pulled;

        private readonly float[] _pushed = new float[MostWheels], _moves = new float[MostWheels];
        private int _wheel;

        private bool _hooked, _was, _loose;
        private float _length, _lengthBefore, _pull, _least, _peak, _jump, _sinceCable = 10f;
        private int _rising, _falls;

        private bool _carried, _knows, _lifted;
        private float _side, _ahead, _down, _rubs, _sinceHit, _sinceShift;
        private int _leans, _ends;

        public HaulEar() => Array.Fill(_pushed, -1f);

        /// <param name="torque">On the clutch, as a share of the most the engine gives; below 0 the truck drives the engine.</param>
        public void Begin(in TruckState truck, float torque, float dt)
        {
            _dt = dt;
            _wheel = 0;
            _hooked = _carried = false;
            _s.LetOut = _s.Drag = _s.Logs = _s.Springs = 0f;

            // While nothing pulls, the shafts lie loose in their play. When the load comes back from the same side it is taken up; from the other side TruckEar hears it.
            float load = MathF.Abs(torque);
            _sinceTake += dt;
            if (load < 0.04f) _idle += dt;
            else if (load > 0.06f)
            {
                int side = torque > 0f ? 1 : -1;
                if (_began && _idle > 0.25f && _sinceTake > 0.4f && (side == _pulled || _pulled == 0))
                {
                    _s.TakeUp.Strike(0.15f + 0.55f * MathF.Min(1f, load)); // what it has reached in the first step; after a gear change that is often all the clutch can carry
                    _sinceTake = 0f;
                }
                _pulled = side;
                _idle = 0f;
            }
            if (_began && (truck.DiffLock != _diffLock || truck.AllWheelDrive != _allWheels)) _s.Lock.Strike(0.6f);
            _began = true;
            _diffLock = truck.DiffLock;
            _allWheels = truck.AllWheelDrive;
        }

        /// <summary>Leaves of a spring rub while it moves far and slowly. Trembling on gravel goes to and fro and adds up to nothing.</summary>
        public void Add(in WheelState wheel, SuspensionConfig springs)
        {
            if (_wheel >= MostWheels) return;
            int i = _wheel++;
            float now = wheel.Compression, before = _pushed[i];
            _pushed[i] = now >= 0f ? now : -1f;
            float speed = before >= 0f && now >= 0f && wheel.Grounded ? Mathx.Clamp((now - before) * springs.Travel / _dt, -3f, 3f) : 0f;
            _moves[i] = Small.Gone(_moves[i] + (speed - _moves[i]) * MathF.Min(1f, _dt / 0.12f));
            float load = Mathx.Clamp(wheel.Load / UsualLoad, 0f, 1.5f);
            if (wheel.Grounded && load > 0f) _s.Springs = MathF.Max(_s.Springs, Mathx.Clamp01((MathF.Abs(_moves[i]) - 0.05f) / 0.5f) * load);
        }

        /// <summary>While the cable is hooked.</summary>
        /// <param name="length">m of cable that is out.</param>
        /// <param name="pull">Evened out, as a share of the strongest of the motor; a single step says nothing.</param>
        /// <param name="reel">1 reels in, -1 lets out, 0 holds.</param>
        public void Cable(float length, float pull, float reel)
        {
            if (!(pull >= 0f)) pull = 0f;
            pull = MathF.Min(pull, 1.5f);
            if (!(length >= 0f && length < 1000f)) length = 0f;
            reel = Mathx.Command(reel);
            _hooked = true;
            _sinceCable += _dt;
            if (!_was)
            {
                (_length, _lengthBefore, _pull, _least, _peak) = (length, length, pull, pull, pull);
                _loose = pull < 0.03f; // one from a saved game is tight already
                _rising = _falls = 0;
            }
            float goes = (length - _lengthBefore) / (2f * _dt), step = (pull - _pull) * Settles / _dt; // the second: how far the pull still has to go
            _lengthBefore = _length;
            _length = length;
            _pull = pull;

            if (reel < 0f) _s.LetOut = -reel;
            // Cable goes out: against the brake by the pull, or because the brake slips, which it does only under the heaviest load.
            if (goes > 0.01f) _s.Drag = Mathx.Clamp01(goes / 0.5f) * Mathx.Clamp01(reel < 0f ? pull * 1.5f : 0.5f + 0.5f * pull);

            if (_loose)
            {
                _least = MathF.Min(_least, pull);
                if (_rising == 0 && pull > _least + 0.03f) (_rising, _jump) = (3, 0f);
                if (_rising == 0) return;
                _jump = MathF.Max(_jump, step);
                if (--_rising > 0) return;
                // Taken up gently it makes no blow; then it only creaks.
                if (_jump > 0.04f && _sinceCable > 0.3f) { _s.Taut.Strike(0.1f + 0.9f * MathF.Min(1f, _jump)); _sinceCable = 0f; }
                _loose = false;
                _peak = pull;
                return;
            }
            _peak = MathF.Max(pull, _peak - _peak * _dt / 1f);
            // Where the pull goes to counts, and for 0.1 s: when the motor stops, the truck rolls on into its cable for 0.06 s and then hangs on it again.
            _falls = pull + step < 0.02f + 0.05f * _peak && _peak > 0.06f ? _falls + 1 : 0;
            if (_falls >= 10) Falls();
            else if (pull < 0.015f) (_loose, _least) = (true, pull); // let go gently
        }

        private void Falls()
        {
            if (_sinceCable > 0.15f) { _s.Slack.Strike(0.15f + 0.85f * MathF.Min(1f, _peak)); _sinceCable = 0f; }
            (_loose, _least, _rising, _falls) = (true, _pull, 0, 0);
        }

        /// <summary>Logs between their stakes, lashed: what they feel in g, as in <see cref="CargoState"/>.</summary>
        /// <param name="strain">Above 1 the lashings give way.</param>
        /// <param name="lashed">False while <see cref="Slides"/> tells how they move.</param>
        public void Logs(float side, float ahead, float down, float strain, bool lashed)
        {
            if (!(MathF.Abs(side) < 20f) || !(MathF.Abs(ahead) < 20f) || !(MathF.Abs(down) < 20f)) return;
            _carried = true;
            _sinceHit += _dt;
            _sinceShift += _dt;
            if (!_knows)
            {
                (_side, _ahead, _down, _rubs, _lifted) = (side, ahead, down, 0f, false);
                (_leans, _ends) = (Way(side, 0), Way(ahead, 0));
                _knows = true;
            }
            float x = (side - _side) / _dt, z = (ahead - _ahead) / _dt, y = (down - _down) / _dt, moves = MathF.Sqrt(x * x + y * y + z * z); // g a second
            (_side, _ahead, _down) = (side, ahead, down);
            _rubs = Small.Gone(_rubs + (moves - _rubs) * MathF.Min(1f, _dt / 0.1f));
            float leans = Mathx.Clamp01(MathF.Sqrt(side * side + ahead * ahead) / CargoState.SideRear);
            _s.Logs = MathF.Max(_s.Logs, Mathx.Clamp01((_rubs - 0.2f) / 3f) * (0.3f + 0.7f * leans));

            // They press against the stakes of the other side, or the boards of the other end.
            float hit = Leans(side, x, ref _leans);
            hit = MathF.Max(hit, Leans(ahead, z, ref _ends));
            // They were thrown up, and land.
            if (down < 0.6f) _lifted = true;
            else if (_lifted && down > 1.1f)
            {
                hit = MathF.Max(hit, 0.2f + 0.8f * Mathx.Clamp01(y / 15f));
                _lifted = false;
            }
            if (lashed && strain > 1f && _sinceShift > 0.35f)
            {
                hit = MathF.Max(hit, 0.35f + MathF.Min(1f, strain - 1f));
                _sinceShift = 0f;
            }
            if (!(hit > 0f) || _sinceHit < 0.2f) return; // more than five a second are one noise, and that is the rubbing
            _s.Log.Strike(hit);
            _sinceHit = 0f;
        }

        private static int Way(float push, int before) => push > Across ? 1 : push < -Across ? -1 : before;

        private static float Leans(float push, float quick, ref int leans)
        {
            int now = Way(push, leans);
            if (now == leans) return 0f;
            bool other = leans != 0;
            leans = now;
            if (!other) return 0f;
            return 0.1f + 0.9f * Mathx.Clamp01(MathF.Abs(quick) / 5f);
        }

        /// <summary>A load that is loose on the bed, on trial.</summary>
        /// <param name="knock">How fast it met a side of the bed in this step, m/s.</param>
        /// <param name="speed">How fast it slides, m/s.</param>
        public void Slides(float knock, float speed)
        {
            if (knock > 0.05f) _s.Log.Strike(0.15f + 0.85f * MathF.Min(1f, knock / CargoState.SafeKnock));
            if (speed > 0f) _s.Logs = MathF.Max(_s.Logs, Mathx.Clamp01(speed / 0.5f));
        }

        public HaulSound End()
        {
            if (_was && !_hooked && _pull > 0.05f) _s.Slack.Strike(0.15f + 0.85f * MathF.Min(1f, _pull)); // taken off while it was tight, or the last of it ran off the drum
            _was = _hooked;
            if (!_carried) _knows = false;
            return _s;
        }
    }
}
