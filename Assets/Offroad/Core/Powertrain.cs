using System;

namespace Offroad.Core
{
    public enum GearMode { Auto, Low, High, Neutral }

    [Serializable]
    public class PowertrainConfig
    {
        // Engine: full-throttle torque, N m, at evenly spaced speeds from 0 to MaxRpm. Turning speeds in turns a minute, inertia in kg m².
        public float[] TorqueCurve;
        public float IdleRpm;
        public float MaxRpm;
        public float EngineInertia;
        /// <summary>Engine drag with the throttle closed, N m, at zero and at maximum speed.</summary>
        public float DragAtZero;
        public float DragAtMax;

        // Automatic clutch: the most it carries, N m, and where it begins and ends to grip.
        public float ClutchTorque;
        public float ClutchStartRpm;
        public float ClutchFullRpm;

        // Gearbox: engine turns for each turn behind it, from low to high; times in s.
        public float[] Gears;
        public float ReverseGear;
        public float FinalDrive;
        public float LowRange;
        public float Efficiency;
        public float ShiftTime;
        public float ShiftCooldown;
        public float UpshiftRpm;
        public float DownshiftRpm;

        // Brakes, N m for each wheel.
        public float BrakeTorque;
        public float HandbrakeTorque;
        /// <summary>Hold the truck when it is stopped and no pedal is pressed.</summary>
        public bool AutoHold;

        /// <summary>Parts a physics step is cut into for tyres and drivetrain.</summary>
        public int Substeps;

        // Not kept by Unity, on purpose, so no truck has one until the owner agrees: docs/plans/differentials.md. It has to be said: when the editor loads the code anew it keeps
        // private fields too, and makes something empty out of nothing.
        /// <summary>Other differentials than the truck always had. Null, as in every truck today: all open, all locked by the driver.</summary>
        [field: NonSerialized] public DrivelineSpec Driveline { get; set; }

        public PowertrainConfig Copy()
        {
            var copy = (PowertrainConfig)MemberwiseClone();
            copy.TorqueCurve = (float[])TorqueCurve.Clone();
            copy.Gears = (float[])Gears.Clone();
            copy.Driveline = Driveline?.Copy();
            return copy;
        }
    }

    [Serializable]
    public class AxleDrive
    {
        /// <summary>Driven all the time. Other axles are driven only with all-wheel drive on.</summary>
        public bool AlwaysDriven;
        /// <summary>The parking brake works on this axle.</summary>
        public bool Handbrake;

        public AxleDrive Copy() => (AxleDrive)MemberwiseClone();
    }

    public struct DriverInput
    {
        /// <summary>-1 back .. 1 forward. Against the direction of travel it brakes.</summary>
        public float Drive;
        public bool Handbrake;
        public bool AllWheelDrive;
        public bool DiffLock;
        public GearMode Mode;
        /// <summary>The forward gear the driver holds, 1 is the lowest. 0: the gearbox chooses by itself. Counts in <see cref="GearMode.Auto"/> only.</summary>
        public int Hold;
        /// <summary>Out of gear and off the brakes while no pedal is pressed, for being pulled by a winch.</summary>
        public bool FreeRoll;

        /// <summary>The same with what cannot be made harmless. Whoever takes a command checks it; nobody has to trust who sends it.</summary>
        public DriverInput Checked()
        {
            DriverInput checkedInput = this;
            checkedInput.Drive = Mathx.Command(Drive);
            if (Mode < GearMode.Auto || Mode > GearMode.Neutral) checkedInput.Mode = GearMode.Auto;
            if (Hold < 0) checkedInput.Hold = 0;
            return checkedInput;
        }
    }

    /// <summary>Engine, clutch, gearbox, differentials and brakes, stepped together with the tyres.</summary>
    public class Powertrain
    {
        private const float DirectionChangeSpeed = 0.6f;
        private const float HoldSpeed = 0.4f;
        // Of stalling, all judgement; no source was found that could be read.
        private const float StallShare = 0.5f;  // of idle: slower than this the engine no longer runs by itself
        private const float StartTime = 1f;     // s of the starter
        private const float Cranking = 0.3f;    // of idle, while the starter turns it
        private const float Patience = 3f;      // s that a driver lets the clutch slip to get going, before the foot comes off it
        private const float LetIn = 1f;         // s from there until it is closed, whatever the engine makes of it

        private readonly PowertrainConfig _c;
        private readonly TyreConfig _tyre;
        private readonly AxleDrive[] _axles;
        private readonly bool[] _driven;

        private float _engineSpeed; // rad/s
        private float _shiftTimer;
        private float _cooldown;
        private int _drivenAxles;
        private float _starter; // s until it runs
        private bool _canStall, _closed, _footOff;
        private float _slipping; // s since the pedal was pressed, while the clutch is not closed

        /// <summary>
        /// On trial, docs/plans/engine-stall.md. In a gear the driver holds, the clutch stays closed once it is, as long as the pedal is pressed: a truck that
        /// gets too slow for its gear then drags the engine down below its idle speed until it stops. Nor does it slip for ever: who starts off in a gear that is too
        /// high for the hill lets it in after a few seconds, and stalls. Without it the clutch always opens in time.
        /// </summary>
        public bool CanStall
        {
            get => _canStall;
            set
            {
                _canStall = value;
                if (!value && Stalled && !_dry) Reset(Gear); // nobody would know how to start it then
            }
        }

        /// <summary>
        /// On trial, docs/plans/engine-stall.md: no fuel comes any more. The engine burns nothing and gives nothing; its own drag, or the truck through the clutch, turns it down until it stops as a stalled one
        /// does, whatever gear it is in. The starter then turns it, but it does not catch.
        /// </summary>
        public bool Dry
        {
            get => _dry;
            set
            {
                _dry = value;
                if (!value && Stalled && !CanStall) Reset(Gear); // it stopped for want of fuel, and stalls by nothing else
            }
        }
        private bool _dry;

        /// <summary>On trial, docs/plans/differentials.md: the differentials this truck drives with, from <see cref="PowertrainConfig.Driveline"/>. Null: the ones it always had. Can be changed while driving.</summary>
        public Driveline Driveline { get; private set; }
        public void Use(DrivelineSpec line) => Driveline = line != null ? new Driveline(line, _axles) : null;

        /// <summary>The engine has stopped. The pedal let go and pressed again starts it.</summary>
        public bool Stalled { get; private set; }
        /// <summary>The starter turns it.</summary>
        public bool Starting => _starter > 0f;

        /// <summary>On trial, docs/plans/bending-tyres.md: the tyres bend to the side, <see cref="BendingTyre"/>.</summary>
        public bool TyresBend { get; set; }

        /// <summary>Of its torque that a damaged engine still gives, and of what a worn clutch still carries, 0 to 1. Whole today: <see cref="DamageModel"/>.</summary>
        public float EngineGives { get; set; } = 1f;
        public float ClutchHolds { get; set; } = 1f;

        /// <summary>0-based forward gear.</summary>
        public int Gear { get; private set; }
        public bool Reversing { get; private set; }
        public bool Shifting => _shiftTimer > 0f;
        public float Rpm => _engineSpeed * Mathx.RadPerSecToRpm;
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float ClutchLoad { get; private set; }
        /// <summary>How much faster the engine turns than the gearbox, turns a minute.</summary>
        public float ClutchSlip { get; private set; }
        /// <summary>How much of what it could give the engine gives, 0 to 1, with what holds it at idle.</summary>
        public float EngineLoad { get; private set; }
        public GearMode Mode { get; private set; }

        public string GearLabel => TruckState.Label(Mode, Reversing, Gear + 1);

        public Powertrain(PowertrainConfig config, TyreConfig tyre, AxleDrive[] axles)
        {
            _c = config;
            _tyre = tyre;
            _axles = axles;
            _driven = new bool[axles.Length];
            Use(config.Driveline);
            Reset();
        }

        public void Reset()
        {
            _engineSpeed = _c.IdleRpm * Mathx.RpmToRadPerSec;
            _shiftTimer = _cooldown = 0f;
            Gear = 0;
            Reversing = false;
            Stalled = _closed = _footOff = false;
            _starter = _slipping = 0f;
        }

        public float EngineTorque(float rpm)
        {
            if (rpm >= _c.MaxRpm) return 0f; // limiter
            float t = Mathx.Clamp01(rpm / _c.MaxRpm) * (_c.TorqueCurve.Length - 1);
            int i = Math.Min((int)t, _c.TorqueCurve.Length - 2);
            return Mathx.Lerp(_c.TorqueCurve[i], _c.TorqueCurve[i + 1], t - i) * EngineGives;
        }

        /// <summary>Advances everything by <paramref name="dt"/> and leaves the tyre forces in the wheels.</summary>
        /// <param name="speed">Forward speed of the truck, m/s.</param>
        public void Step(Wheel[] wheels, DriverInput input, float speed, float dt)
        {
            bool free = input.FreeRoll && MathF.Abs(input.Drive) < 0.02f;
            Mode = free ? GearMode.Neutral : input.Mode;
            ReadPedals(input, speed);
            if (Stalled) Start(input, speed, dt);
            SelectAxles(input);
            UpdateGear(speed, dt, input.Hold);
            // The driver treads on the clutch when the foot leaves the pedal, to brake, and to change gear.
            bool held = CanStall && input.Hold > 0 && Mode == GearMode.Auto && !Reversing && !Shifting;
            if (!held || Throttle <= 0f) _closed = false;
            // Rolling back with the pedal down it brakes in between. That is still the same try.
            if (!held || input.Drive < 0.02f) _slipping = 0f;
            else if (Throttle > 0f && !_closed && !Stalled && (_slipping += dt) >= Patience + LetIn) _closed = true;

            float ratio = TotalRatio();
            float throttle = Shifting ? 0f : Throttle;

            for (int i = 0; i < wheels.Length; i++) wheels[i].ForceLong = wheels[i].ForceLat = 0f;

            int steps = Math.Max(1, _c.Substeps);
            float h = dt / steps;
            for (int s = 0; s < steps; s++)
            {
                SubStep(wheels, input, ratio, throttle, h);
                for (int i = 0; i < wheels.Length; i++)
                {
                    wheels[i].ForceLong += (wheels[i].StepLong + wheels[i].StepGround) / steps;
                    wheels[i].ForceLat += wheels[i].StepLat / steps;
                }
            }
        }

        private void ReadPedals(DriverInput input, float speed)
        {
            float drive = Mathx.Clamp(input.Drive, -1f, 1f);
            Throttle = 0f;
            Brake = 0f;

            if (MathF.Abs(drive) < 0.02f)
            {
                if (_c.AutoHold && !input.FreeRoll && MathF.Abs(speed) < HoldSpeed) Brake = 1f;
                return;
            }

            bool wantReverse = drive < 0f;
            bool against = wantReverse ? speed > DirectionChangeSpeed : speed < -DirectionChangeSpeed;
            if (against)
            {
                Brake = MathF.Abs(drive);
                return;
            }

            if (Reversing != wantReverse)
            {
                Reversing = wantReverse;
                Gear = 0;
                _shiftTimer = _c.ShiftTime;
            }
            Throttle = MathF.Abs(drive);
        }

        /// <summary>An engine that has stopped: waits for the pedal to be let go and pressed again, then the starter turns it, with the clutch open. Meanwhile the brake holds the truck.</summary>
        private void Start(DriverInput input, float speed, float dt)
        {
            bool pressed = MathF.Abs(input.Drive) >= 0.02f;
            _footOff |= !pressed;
            if (speed < HoldSpeed && !input.FreeRoll) Brake = 1f; // or it would roll back down with nobody to stop it
            if (_starter <= 0f)
            {
                if (_footOff && pressed) _starter = StartTime;
                return;
            }
            Throttle = 0f;
            _starter -= dt;
            _engineSpeed = MathF.Max(_engineSpeed, Cranking * _c.IdleRpm * Mathx.RpmToRadPerSec);
            if (_starter > 0f) return;
            if (_dry) (_starter, _footOff) = (0f, false); // the next try needs the pedal anew
            else Reset(Gear);
        }

        /// <summary>It runs again, in the gear it stopped in.</summary>
        private void Reset(int gear)
        {
            bool reversing = Reversing;
            Reset();
            (Gear, Reversing) = (gear, reversing);
        }

        private void SelectAxles(DriverInput input)
        {
            _drivenAxles = 0;
            Driveline?.Select(input);
            for (int a = 0; a < _axles.Length; a++)
            {
                _driven[a] = Driveline != null ? Driveline.Driven(a) : _axles[a].AlwaysDriven || input.AllWheelDrive;
                if (_driven[a]) _drivenAxles++;
            }
        }

        private void UpdateGear(float speed, float dt, int hold)
        {
            _shiftTimer = MathF.Max(0f, _shiftTimer - dt);
            _cooldown = MathF.Max(0f, _cooldown - dt);
            if (Shifting || _cooldown > 0f || Reversing || Mode != GearMode.Auto) return;

            if (hold > 0)
            {
                // The driver's gear, or as near to it as the engine can be turned: further down as the truck gets slower. An engine that is too slow for its gear labours; it stalls only with <see cref="CanStall"/>.
                float shaft = MathF.Abs(speed) / _tyre.Radius * _c.FinalDrive * Mathx.RadPerSecToRpm;
                int wanted = Math.Min(hold, _c.Gears.Length) - 1;
                while (wanted < Gear && shaft * _c.Gears[wanted] > _c.MaxRpm) wanted++;
                if (wanted != Gear) ShiftTo(wanted);
                return;
            }

            // Uses the truck's own speed, so spinning wheels in mud do not cause an upshift.
            float groundRpm = MathF.Abs(speed) / _tyre.Radius * _c.Gears[Gear] * _c.FinalDrive * Mathx.RadPerSecToRpm;
            if (groundRpm > _c.UpshiftRpm && Gear < _c.Gears.Length - 1) ShiftTo(Gear + 1);
            else if (groundRpm < _c.DownshiftRpm && Gear > 0) ShiftTo(Gear - 1);
        }

        private void ShiftTo(int gear)
        {
            Gear = gear;
            _shiftTimer = _c.ShiftTime;
            _cooldown = _c.ShiftTime + _c.ShiftCooldown;
        }

        /// <summary>Engine turns per wheel turn. Negative in reverse, 0 when disconnected.</summary>
        private float TotalRatio()
        {
            if (Mode == GearMode.Neutral || Shifting || Starting || _drivenAxles == 0) return 0f;
            float range = Mode == GearMode.Low ? _c.LowRange : 1f;
            if (Reversing) return -_c.ReverseGear * _c.FinalDrive * range;
            int gear = Mode == GearMode.Low ? 0 : Mode == GearMode.High ? _c.Gears.Length - 1 : Gear;
            return _c.Gears[gear] * _c.FinalDrive * range;
        }

        // Another way through the differentials is told apart in few places, so that the usual one keeps every bit.
        private void SubStep(Wheel[] wheels, DriverInput input, float ratio, float throttle, float h)
        {
            float clutch = 0f;
            ClutchSlip = 0f;
            float rpm = Rpm;
            int drivenWheels = _drivenAxles * 2;

            if (ratio != 0f)
            {
                float mean = 0f;
                for (int a = 0; a < _axles.Length; a++)
                    if (_driven[a]) mean += wheels[a * 2].AngularSpeed + wheels[a * 2 + 1].AngularSpeed;
                float shaft = mean / drivenWheels * ratio;
                if (Driveline != null) shaft = Driveline.Speed(wheels) * ratio;
                ClutchSlip = (_engineSpeed - shaft) * Mathx.RadPerSecToRpm;

                // Torque that would match both sides within this substep, limited by what the clutch holds.
                float drivelineInertia = drivenWheels * _tyre.Inertia / (ratio * ratio);
                if (Driveline != null) drivelineInertia = Driveline.Inertia(_tyre.Inertia) / (ratio * ratio);
                float sync = (_engineSpeed - shaft) / (h * (1f / _c.EngineInertia + 1f / drivelineInertia));
                // Either side turning fast enough engages it, so the engine also brakes the truck downhill.
                float clutchRpm = MathF.Max(rpm, shaft * Mathx.RadPerSecToRpm);
                float engage = Mathx.Clamp01((clutchRpm - _c.ClutchStartRpm) / (_c.ClutchFullRpm - _c.ClutchStartRpm));
                if (_slipping > Patience && Throttle > 0f) engage = MathF.Max(engage, (_slipping - Patience) / LetIn);
                float capacity = _c.ClutchTorque * engage;
                // It no longer slips when it can carry all that keeps both sides in step. How much faster the engine then still turns is no measure: in a low gear and under load it is much.
                if (_slipping > 0f && Throttle > 0f && !Stalled && engage >= 1f && MathF.Abs(sync) <= capacity) _closed = true;
                if (_closed) capacity = _c.ClutchTorque;
                capacity *= ClutchHolds;
                // In gear with a dead engine its friction holds the truck, as far as it can.
                if (Stalled) capacity = _c.DragAtMax;
                clutch = Mathx.Clamp(sync, -capacity, capacity);
            }
            ClutchLoad = clutch;

            // Engine, with a governor that keeps it at idle.
            float governed = MathF.Max(throttle, Mathx.Clamp01((_c.IdleRpm + 50f - rpm) / 100f));
            if (Stalled || _dry) governed = 0f;
            EngineLoad = governed;
            float drag = Mathx.Lerp(_c.DragAtZero, _c.DragAtMax, rpm / _c.MaxRpm);
            float engine = EngineTorque(rpm) * governed - drag * (1f - governed);
            _engineSpeed = MathF.Max(0f, _engineSpeed + (engine - clutch) / _c.EngineInertia * h);
            if ((_closed || _dry && !Stalled) && Rpm < StallShare * _c.IdleRpm) (Stalled, _closed, _footOff) = (true, false, false);

            float wheelTorque = drivenWheels > 0 ? clutch * ratio * _c.Efficiency / drivenWheels : 0f, whole = clutch * ratio * _c.Efficiency;
            for (int i = 0; i < wheels.Length; i++)
            {
                Wheel w = wheels[i];
                AxleDrive axle = _axles[i / 2];
                TyreConfig its = w.Own ?? _tyre;
                if (TyresBend) BendingTyre.Step(its, w, h);
                else TyreModel.Step(its, w, h);
                if (Driveline != null) wheelTorque = whole * 0.5f * Driveline.Share(i / 2);

                float torque = (_driven[i / 2] ? wheelTorque : 0f) - w.StepLong * _tyre.Radius;
                w.AngularSpeed += torque / _tyre.Inertia * h;

                // Brakes and rolling resistance can stop a wheel but never turn it backwards.
                float resist = Brake * _c.BrakeTorque + (TyresBend ? BendingTyre.RollingTorque(its, w) : TyreModel.RollingTorque(its, w));
                if (input.Handbrake && axle.Handbrake) resist += _c.HandbrakeTorque;
                w.AngularSpeed = Mathx.MoveTowards(w.AngularSpeed, 0f, resist / _tyre.Inertia * h);
            }

            if (Driveline != null) Driveline.Couple(wheels, whole, _tyre.Inertia, h);
            else Couple(wheels, input);
        }

        /// <summary>Open differentials need nothing here; locked ones force equal speeds.</summary>
        private void Couple(Wheel[] wheels, DriverInput input)
        {
            if (input.DiffLock)
            {
                for (int a = 0; a < _axles.Length; a++)
                {
                    if (!_driven[a]) continue;
                    float mean = 0.5f * (wheels[a * 2].AngularSpeed + wheels[a * 2 + 1].AngularSpeed);
                    wheels[a * 2].AngularSpeed = wheels[a * 2 + 1].AngularSpeed = mean;
                }
            }

            // The transfer case ties the axles together with all-wheel drive or the lock on.
            if (_drivenAxles < 2 || !(input.AllWheelDrive || input.DiffLock)) return;
            float all = 0f;
            for (int a = 0; a < _axles.Length; a++)
                if (_driven[a]) all += 0.5f * (wheels[a * 2].AngularSpeed + wheels[a * 2 + 1].AngularSpeed);
            all /= _drivenAxles;
            for (int a = 0; a < _axles.Length; a++)
            {
                if (!_driven[a]) continue;
                float change = all - 0.5f * (wheels[a * 2].AngularSpeed + wheels[a * 2 + 1].AngularSpeed);
                wheels[a * 2].AngularSpeed += change;
                wheels[a * 2 + 1].AngularSpeed += change;
            }
        }
    }
}
