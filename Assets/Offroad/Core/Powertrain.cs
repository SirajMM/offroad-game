using System;

namespace Offroad.Core
{
    public enum GearMode { Auto, Low, High, Neutral }

    [Serializable]
    public class PowertrainConfig
    {
        // Engine: full-throttle torque at evenly spaced speeds from 0 to MaxRpm.
        public float[] TorqueCurve = { 450f, 520f, 640f, 820f, 900f, 890f, 850f, 780f, 680f, 420f };
        public float IdleRpm = 700f;
        public float MaxRpm = 2600f;
        public float EngineInertia = 2.5f;
        /// <summary>Engine drag with the throttle closed, N m, at zero and at maximum speed.</summary>
        public float DragAtZero = 40f;
        public float DragAtMax = 220f;

        // Automatic clutch.
        public float ClutchTorque = 1700f;
        public float ClutchStartRpm = 760f;
        public float ClutchFullRpm = 1100f;

        // Gearbox.
        public float[] Gears = { 7.5f, 4.2f, 2.5f, 1.5f, 1.0f };
        public float ReverseGear = 7.0f;
        public float FinalDrive = 6.5f;
        public float LowRange = 2.2f;
        public float Efficiency = 0.90f;
        public float ShiftTime = 0.35f;
        public float ShiftCooldown = 0.9f;
        public float UpshiftRpm = 2200f;
        public float DownshiftRpm = 1000f;

        // Brakes, per wheel.
        public float BrakeTorque = 9000f;
        public float HandbrakeTorque = 13000f;
        /// <summary>Hold the truck when it is stopped and no pedal is pressed.</summary>
        public bool AutoHold = true;

        public int Substeps = 4;
    }

    [Serializable]
    public class AxleDrive
    {
        /// <summary>Driven all the time. Other axles are driven only with all-wheel drive on.</summary>
        public bool AlwaysDriven = true;
        public bool Handbrake = true;
    }

    public struct DriverInput
    {
        /// <summary>-1 back .. 1 forward. Against the direction of travel it brakes.</summary>
        public float Drive;
        public bool Handbrake;
        public bool AllWheelDrive;
        public bool DiffLock;
        public GearMode Mode;
        /// <summary>Out of gear and off the brakes while no pedal is pressed, for being pulled by a winch.</summary>
        public bool FreeRoll;
    }

    /// <summary>Engine, clutch, gearbox, differentials and brakes, stepped together with the tyres.</summary>
    public class Powertrain
    {
        private const float DirectionChangeSpeed = 0.6f;
        private const float HoldSpeed = 0.4f;

        private readonly PowertrainConfig _c;
        private readonly TyreConfig _tyre;
        private readonly AxleDrive[] _axles;
        private readonly bool[] _driven;

        private float _engineSpeed; // rad/s
        private float _shiftTimer;
        private float _cooldown;
        private int _drivenAxles;

        /// <summary>0-based forward gear.</summary>
        public int Gear { get; private set; }
        public bool Reversing { get; private set; }
        public bool Shifting => _shiftTimer > 0f;
        public float Rpm => _engineSpeed * Mathx.RadPerSecToRpm;
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public float ClutchLoad { get; private set; }
        public GearMode Mode { get; private set; }

        public string GearLabel
        {
            get
            {
                if (Mode == GearMode.Neutral) return "N";
                if (Reversing) return Mode == GearMode.Low ? "RL" : "R";
                if (Mode == GearMode.Low) return "L";
                if (Mode == GearMode.High) return "H";
                return (Gear + 1).ToString();
            }
        }

        public Powertrain(PowertrainConfig config, TyreConfig tyre, AxleDrive[] axles)
        {
            _c = config;
            _tyre = tyre;
            _axles = axles;
            _driven = new bool[axles.Length];
            Reset();
        }

        public void Reset()
        {
            _engineSpeed = _c.IdleRpm * Mathx.RpmToRadPerSec;
            _shiftTimer = _cooldown = 0f;
            Gear = 0;
            Reversing = false;
        }

        public float EngineTorque(float rpm)
        {
            if (rpm >= _c.MaxRpm) return 0f; // limiter
            float t = Mathx.Clamp01(rpm / _c.MaxRpm) * (_c.TorqueCurve.Length - 1);
            int i = Math.Min((int)t, _c.TorqueCurve.Length - 2);
            return Mathx.Lerp(_c.TorqueCurve[i], _c.TorqueCurve[i + 1], t - i);
        }

        /// <summary>Advances everything by <paramref name="dt"/> and leaves the tyre forces in the wheels.</summary>
        /// <param name="speed">Forward speed of the truck, m/s.</param>
        public void Step(Wheel[] wheels, DriverInput input, float speed, float dt)
        {
            bool free = input.FreeRoll && MathF.Abs(input.Drive) < 0.02f;
            Mode = free ? GearMode.Neutral : input.Mode;
            ReadPedals(input, speed);
            SelectAxles(input);
            UpdateGear(speed, dt);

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

        private void SelectAxles(DriverInput input)
        {
            _drivenAxles = 0;
            for (int a = 0; a < _axles.Length; a++)
            {
                _driven[a] = _axles[a].AlwaysDriven || input.AllWheelDrive;
                if (_driven[a]) _drivenAxles++;
            }
        }

        private void UpdateGear(float speed, float dt)
        {
            _shiftTimer = MathF.Max(0f, _shiftTimer - dt);
            _cooldown = MathF.Max(0f, _cooldown - dt);
            if (Shifting || _cooldown > 0f || Reversing || Mode != GearMode.Auto) return;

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
            if (Mode == GearMode.Neutral || Shifting || _drivenAxles == 0) return 0f;
            float range = Mode == GearMode.Low ? _c.LowRange : 1f;
            if (Reversing) return -_c.ReverseGear * _c.FinalDrive * range;
            int gear = Mode == GearMode.Low ? 0 : Mode == GearMode.High ? _c.Gears.Length - 1 : Gear;
            return _c.Gears[gear] * _c.FinalDrive * range;
        }

        private void SubStep(Wheel[] wheels, DriverInput input, float ratio, float throttle, float h)
        {
            float clutch = 0f;
            float rpm = Rpm;
            int drivenWheels = _drivenAxles * 2;

            if (ratio != 0f)
            {
                float mean = 0f;
                for (int a = 0; a < _axles.Length; a++)
                    if (_driven[a]) mean += wheels[a * 2].AngularSpeed + wheels[a * 2 + 1].AngularSpeed;
                float shaft = mean / drivenWheels * ratio;

                // Torque that would match both sides within this substep, limited by what the clutch holds.
                float drivelineInertia = drivenWheels * _tyre.Inertia / (ratio * ratio);
                float sync = (_engineSpeed - shaft) / (h * (1f / _c.EngineInertia + 1f / drivelineInertia));
                // Either side turning fast enough engages it, so the engine also brakes the truck downhill.
                float clutchRpm = MathF.Max(rpm, shaft * Mathx.RadPerSecToRpm);
                float engage = Mathx.Clamp01((clutchRpm - _c.ClutchStartRpm) / (_c.ClutchFullRpm - _c.ClutchStartRpm));
                float capacity = _c.ClutchTorque * engage;
                clutch = Mathx.Clamp(sync, -capacity, capacity);
            }
            ClutchLoad = clutch;

            // Engine, with a governor that keeps it at idle.
            float governed = MathF.Max(throttle, Mathx.Clamp01((_c.IdleRpm + 50f - rpm) / 100f));
            float drag = Mathx.Lerp(_c.DragAtZero, _c.DragAtMax, rpm / _c.MaxRpm);
            float engine = EngineTorque(rpm) * governed - drag * (1f - governed);
            _engineSpeed = MathF.Max(0f, _engineSpeed + (engine - clutch) / _c.EngineInertia * h);

            float wheelTorque = drivenWheels > 0 ? clutch * ratio * _c.Efficiency / drivenWheels : 0f;
            for (int i = 0; i < wheels.Length; i++)
            {
                Wheel w = wheels[i];
                AxleDrive axle = _axles[i / 2];
                TyreModel.Step(_tyre, w, h);

                float torque = (_driven[i / 2] ? wheelTorque : 0f) - w.StepLong * _tyre.Radius;
                w.AngularSpeed += torque / _tyre.Inertia * h;

                // Brakes and rolling resistance can stop a wheel but never turn it backwards.
                float resist = Brake * _c.BrakeTorque + TyreModel.RollingTorque(_tyre, w);
                if (input.Handbrake && axle.Handbrake) resist += _c.HandbrakeTorque;
                w.AngularSpeed = Mathx.MoveTowards(w.AngularSpeed, 0f, resist / _tyre.Inertia * h);
            }

            Couple(wheels, input);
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
