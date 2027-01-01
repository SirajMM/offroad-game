using System;

namespace Offroad.Core
{
    /// <summary>
    /// Stands next to the simulation and turns what it reads after each physics step into <see cref="TruckSound"/>: how loud each wheel is, how fast
    /// teeth meet, and what has just struck. It remembers the step before, and gives nothing back. Belongs to the thread of the physics.
    /// </summary>
    public class TruckEar
    {
        private const float UsualLoad = 20000f; // N on a wheel, at which the levels are meant; judgement

        private readonly PowertrainConfig _c;
        private readonly GearTeeth _teeth;
        private readonly float _mostTorque, _mostPull;
        private readonly SpringEar _springs = new SpringEar();
        private TruckState _truck;
        private TruckSound _s;
        private Blow _clunk, _out, _in, _cargo;
        private float _dt, _share, _torque, _sinceClunk = 10f, _length = -1f, _lengthBefore, _shareBefore, _pull, _cableWork, _sinceCargo = 10f;
        private int _side, _gear;
        private GearMode _mode;
        private bool _shifting, _reversing, _began, _hooked;

        // Of an engine that can stall. How long it takes to run evenly after the starter, and to get from the speed of the starter to its own, s; judgement. The simulation does the second in one step.
        private const float CatchTime = 1.1f, RiseTime = 0.55f;
        private Blow _halt, _starter;
        private float _catching, _starterRpm;
        private bool _off, _starts, _turned;
        private float _runsDown;

        /// <param name="mostPull">Of the winch, N.</param>
        public TruckEar(PowertrainConfig config, float mostPull)
        {
            _c = config;
            _teeth = new GearTeeth(config);
            _mostPull = mostPull;
            foreach (float torque in config.TorqueCurve) _mostTorque = MathF.Max(_mostTorque, torque);
        }

        /// <summary>On trial: the engine may be dragged down below its idle speed, <see cref="Powertrain.CanStall"/>. Else it is heard as it always was.</summary>
        public bool CanStall { get; set; }
        /// <summary>The engine has breathed water. The simulation lets it turn at idle and give nothing then; it is heard running down, by its own drag, and standing.</summary>
        public bool Drowned { get; set; }
        /// <summary>Neither engine nor starter turns.</summary>
        public bool Silent => _off && !_turned;

        /// <summary>On trial: mud is heard flying against the mudguards, and water at the wheels if somebody tells of it by <see cref="Water"/>.</summary>
        public bool Place { get; set; }

        /// <summary>On trial: what belongs to recovering and carrying is heard too, see <see cref="HaulSound"/>.</summary>
        public bool Haul
        {
            get => _haul != null;
            set { if (value != Haul) _haul = value ? new HaulEar() : null; }
        }
        private HaulEar _haul;

        /// <summary>First in each step. Then every wheel in its order, winch and cargo if there are any, and <see cref="End"/>.</summary>
        public void Begin(in TruckState truck, int wheels, float dt)
        {
            _truck = truck;
            _dt = dt;
            _share = 1f / Math.Max(1, wheels);
            _springs.Begin();
            _hooked = false;
            _s = TruckSound.Of(truck, _mostTorque);
            if (Drowned || CanStall || truck.Stalled || _off || _catching > 0f) Engine(Drowned ? Under(truck) : truck);
            Drivetrain(truck);
        }

        private TruckState Under(TruckState truck)
        {
            _runsDown = MathF.Max(0f, (_off ? _runsDown : truck.EngineRpm) - _c.DragAtZero / _c.EngineInertia * Mathx.RadPerSecToRpm * _dt);
            if (!(_runsDown < 10000f)) _runsDown = 0f;
            (truck.Stalled, truck.Starting, truck.EngineRpm, truck.EngineLoad) = (true, false, _runsDown, 0f);
            (_s.EngineRpm, _s.EngineLoad) = (_runsDown, 0f);
            return truck;
        }

        /// <summary>An engine that is dragged down, dies, stands, is started.</summary>
        private void Engine(in TruckState truck)
        {
            float rpm = truck.EngineRpm;
            if (!(rpm >= 0f && rpm < 10000f)) rpm = 0f;
            if (truck.Stalled)
            {
                _s.Dead = 1f;
                if (truck.Starting != _starts) _starter.Strike(truck.Starting ? 0.9f : 0.5f);
                if (truck.Starting) { _s.Starter = 1f; _starterRpm = rpm; }
                // It falls back against the last piston it could not get over.
                if (_turned && rpm < 40f && !truck.Starting) _halt.Strike(0.9f);
                _catching = 0f;
            }
            else if (_off)
            {
                if (_starts) _starter.Strike(0.5f);
                _catching = CatchTime;
            }
            _turned = rpm >= 40f;
            _starts = truck.Stalled && truck.Starting;
            _off = truck.Stalled;
            if (_catching > 0f)
            {
                _s.Catch = _catching / CatchTime;
                float t = Mathx.Clamp01((CatchTime - _catching) / RiseTime);
                _s.EngineRpm = Mathx.Lerp(_starterRpm, _s.EngineRpm, t * t * (3f - 2f * t));
                _catching = MathF.Max(0f, _catching - _dt);
            }
            // The clutch is closed and the truck is slower than the engine can go: every ignition is felt. At idle the clutch is open and carries nothing.
            if (_off || !CanStall) return;
            _s.Labour = Mathx.Clamp01((1.12f * _c.IdleRpm - rpm) / (0.5f * _c.IdleRpm)) * Mathx.Clamp01(_s.Carried * 2.5f);
        }

        private void Drivetrain(in TruckState truck)
        {
            // All play lies on one side of the teeth while the engine pulls and on the other while it brakes. Between them it strikes.
            float torque = truck.ClutchTorque / _mostTorque * (truck.Reversing ? -1f : 1f);
            if (!(MathF.Abs(torque) < 10f)) torque = 0f;
            int side = torque > 0.04f ? 1 : torque < -0.04f ? -1 : _side;
            _sinceClunk += _dt;
            if (side != _side)
            {
                if (_side != 0 && _sinceClunk > 0.25f)
                {
                    // While the load trembles around zero the play never opens fully: quieter, or it would rattle.
                    _clunk.Strike((0.2f + 0.8f * MathF.Min(1f, MathF.Abs(torque - _torque))) * MathF.Min(1f, _sinceClunk / 1.5f));
                    _sinceClunk = 0f;
                }
                _side = side;
            }
            _haul?.Begin(truck, torque, _dt);
            if (_began)
            {
                if (truck.Shifting && !_shifting) _out.Strike(0.4f + 0.6f * MathF.Min(1f, MathF.Abs(_torque)));
                else if (!truck.Shifting && (_shifting || truck.Mode != _mode || truck.Reversing != _reversing || truck.Gear != _gear)) _in.Strike(0.7f);
            }
            _began = true;
            _torque = torque;
            _shifting = truck.Shifting;
            _reversing = truck.Reversing;
            _mode = truck.Mode;
            _gear = truck.Gear;
        }

        public void Add(in WheelState wheel, SuspensionConfig springs)
        {
            _s.Add(wheel, _share);
            _s.Driving.Tread += MathF.Abs(wheel.TreadSpeed) * _share;
            Press(ref _s.Driving, wheel, _share);
            _springs.Add(wheel, springs, _dt);
            _haul?.Add(wheel, springs);
            // The tread lets go of its mud by its own speed, and only a wheel that digs brings up enough of it.
            if (Place && wheel.Grounded && GroundLevels.Kind(wheel.Ground) == GroundKind.Mud) _s.Driving.Clods += Mathx.Clamp01((MathF.Abs(wheel.TreadSpeed) - 2f) / 8f) * Mathx.Clamp01(wheel.SlipSpeed / 3f) * _share * 1.5f;
        }

        /// <summary>A wheel that stands in water. After <see cref="Begin"/>.</summary>
        /// <param name="depth">From the bottom of the wheel to the surface, m.</param>
        /// <param name="speed">How fast the wheel goes through the water or turns in it, m/s.</param>
        public void Water(float depth, float speed)
        {
            speed = MathF.Abs(speed);
            if (Place && depth > 0f && speed < 1000f) _s.Driving.Water += Mathx.Clamp01(depth / 0.35f) * speed / (speed + 2.5f) * _share;
        }

        /// <summary>How loud a wheel is on its ground.</summary>
        internal static void Press(ref DrivingSound s, in WheelState wheel, float share)
        {
            if (!wheel.Grounded) return;
            GroundKind kind = GroundLevels.Kind(wheel.Ground);
            // Rolling is as fast as tread and ground go together; the rest slides. A tyre that grips creeps a little, that is not heard.
            float roll = MathF.Min(MathF.Abs(wheel.TreadSpeed), MathF.Sqrt(wheel.GroundSpeed * wheel.GroundSpeed + wheel.SideSpeed * wheel.SideSpeed));
            float slide = MathF.Max(0f, wheel.SlipSpeed - 0.2f), press = Mathx.Clamp(wheel.Load / UsualLoad, 0f, 2.5f);
            float deep = 0.75f + 0.75f * Mathx.Clamp01(wheel.Sink / 0.3f);
            float rolls = roll / (roll + 7f) * deep, slides = slide / (slide + 2.2f) * deep;
            // Squares, because noises of several wheels add up like that; so the load goes in by its root.
            s.Roll.Add(kind, press * rolls * rolls * share);
            s.Slide.Add(kind, press * slides * slides * share);
        }

        /// <summary>While the cable is hooked.</summary>
        /// <param name="length">m of cable that is out.</param>
        /// <param name="pull">N.</param>
        /// <param name="reel">1 reels in, -1 lets out, 0 holds.</param>
        public void Winch(float length, float pull, float reel)
        {
            float share = Mathx.Clamp01(pull / _mostPull), on = MathF.Abs(Mathx.Command(reel));
            if (!(share >= 0f)) share = 0f;
            if (!(length >= 0f && length < 1000f)) length = 0f;
            _hooked = true;
            if (_length < 0f) { _length = _lengthBefore = length; _shareBefore = _pull = share; } // just hooked: nothing has moved yet
            // While the winch reels, its pull in the simulation jumps up and down from one step to the next. The mean of two steps is what
            // moves the truck, and what can be heard.
            float speed = on == 0f ? 0f : MathF.Abs(length - _lengthBefore) / (2f * _dt), mean = 0.5f * (share + _shareBefore), was = _pull;
            _lengthBefore = _length;
            _length = length;
            _shareBefore = share;
            _pull += (mean - _pull) * MathF.Min(1f, _dt / 0.05f);
            _cableWork += (MathF.Min(MathF.Abs(_pull - was) / _dt, 5f) - _cableWork) * MathF.Min(1f, _dt / 0.1f);
            _s.WinchSpeed = speed;
            _s.WinchPull = _pull;
            _s.Driving.CableWork = _cableWork;
            _s.Driving.WinchReel = speed > 0.001f || _pull > 0.9f ? on : 0f; // all in: the motor stops. Too heavy: it hums and stands
        }

        /// <summary>After <see cref="Winch"/>, heard with <see cref="Haul"/> only.</summary>
        /// <param name="shown">Pull as it is shown, evened out, N.</param>
        public void Cable(float length, float shown, float reel) => _haul?.Cable(length, shown / _mostPull, reel);

        /// <summary>Logs on the bed, instead of <see cref="Cargo"/>. Heard with <see cref="Haul"/> only.</summary>
        /// <param name="loose">How they slide, on trial, or null: they are lashed.</param>
        public void Logs(CargoState logs, LooseLoad loose)
        {
            if (_haul == null) return;
            _haul.Logs(logs.Aside, logs.Ahead, logs.Pressed, logs.Strain, loose == null);
            if (loose != null) _haul.Slides(loose.Knock, MathF.Sqrt(loose.SpeedX * loose.SpeedX + loose.SpeedZ * loose.SpeedZ));
        }

        /// <param name="strain">From <see cref="CargoState.Strain"/>: above 1 the load moves in its lashings.</param>
        public void Cargo(float strain)
        {
            _sinceCargo += _dt;
            if (!(strain > 1f) || _sinceCargo < 0.35f) return;
            _cargo.Strike(0.35f + (strain - 1f));
            _sinceCargo = 0f;
        }

        /// <summary>A piece of cargo was put onto the bed or taken off it, kg. Heard with <see cref="Place"/> only.</summary>
        public void Handled(float mass)
        {
            if (!Place || !(mass > 1f)) return;
            _cargo.Strike(0.3f + MathF.Min(0.4f, mass / 2500f)); // by judgement
            _sinceCargo = 0f;
        }

        public TruckSound End()
        {
            _teeth.Hear(_truck, ref _s, _dt);
            _springs.End();
            _s.Driving.Roll = _s.Driving.Roll.Root();
            _s.Driving.Slide = _s.Driving.Slide.Root();
            _s.Driving.Clunk = _clunk;
            _s.Driving.GearOut = _out;
            _s.Driving.GearIn = _in;
            _s.Driving.Stop = _springs.Stop;
            _s.Driving.Droop = _springs.Droop;
            _s.Driving.Cargo = _cargo;
            _s.Driving.Halt = _halt;
            _s.Driving.Starter = _starter;
            if (_haul != null) _s.Driving.Haul = _haul.End();
            if (!_hooked) { _length = -1f; _pull = _cableWork = 0f; } // the next cable starts from new
            return _s.Checked();
        }
    }
}
