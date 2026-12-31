using System;

namespace Offroad.Core
{
    public enum DifferentialKind
    {
        /// <summary>Both sides get the same torque, whatever they turn.</summary>
        Open,
        /// <summary>Both sides turn alike, whatever torque that takes.</summary>
        Locked,
        /// <summary>Limited slip: friction plates, pressed by a spring and, through ramps, by the torque that goes through.</summary>
        Plates,
        /// <summary>Torque sensing: gears that rub in their housing. The slower side gets up to a fixed number of times what the faster one gets.</summary>
        Sensing,
    }

    /// <summary>One differential as data: between two wheels, between axles, or in the transfer case.</summary>
    [Serializable]
    public class DifferentialSpec
    {
        public DifferentialKind Kind;
        /// <summary>Plates only: what the spring holds with no torque at all, as a difference between both sides, N m at the wheels.</summary>
        public float Preload;
        /// <summary>Plates only: how much more the slower side may get, as a share of the torque that goes through, while driving and while the engine brakes. What the angles of the ramps decide.</summary>
        public float OnDrive, OnOverrun;
        /// <summary>Torque sensing only: how many times the torque of the faster side the slower one may get.</summary>
        public float Bias;
        /// <summary>The driver's switch does not lock it.</summary>
        public bool NoLock;

        public DifferentialSpec Copy() => (DifferentialSpec)MemberwiseClone();

        /// <summary>The largest difference of torque between both sides that its friction can hold, N m.</summary>
        /// <param name="through">Torque that goes in, N m; negative while the engine brakes.</param>
        public float Holds(float through) => Kind switch
        {
            DifferentialKind.Locked => float.PositiveInfinity,
            DifferentialKind.Plates => Preload + (through >= 0f ? OnDrive : OnOverrun) * MathF.Abs(through),
            // High = bias x low and high + low = through, so high - low = through x (bias - 1) / (bias + 1).
            DifferentialKind.Sensing => (Bias - 1f) / (Bias + 1f) * MathF.Abs(through),
            _ => 0f,
        };

        internal void Problems(string name, Action<bool, string> need)
        {
            need(Kind >= DifferentialKind.Open && Kind <= DifferentialKind.Sensing, name + ".Kind");
            if (Kind == DifferentialKind.Plates)
            {
                need(Preload >= 0f && Preload < 100000f, name + ".Preload");
                need(OnDrive >= 0f && OnDrive < 1f && OnOverrun >= 0f && OnOverrun < 1f, name + ": OnDrive and OnOverrun from 0 to below 1");
            }
            if (Kind == DifferentialKind.Sensing) need(Bias >= 1f && Bias <= 20f, name + ".Bias: 1 to 20");
        }
    }

    /// <summary>
    /// The differentials of a truck, docs/plans/differentials.md. A truck without one, as every truck of the game today, has what <see cref="Powertrain"/> always had: all
    /// open, all locked by the driver's switch, and a transfer case that ties all axles together while all-wheel drive is on.
    /// </summary>
    [Serializable]
    public class DrivelineSpec
    {
        /// <summary>Between the wheels of each axle, from front to back.</summary>
        public DifferentialSpec[] Axles;
        /// <summary>Between the axles that are always driven.</summary>
        public DifferentialSpec Rear;
        /// <summary>
        /// In the transfer case, between the axles that are always driven and the others. With one, the others are driven all the time too, and the switch for all-wheel
        /// drive locks it. Null: they are driven only with that switch, and then tied to the rest.
        /// </summary>
        public DifferentialSpec Middle;
        /// <summary>With <see cref="Middle"/>: the share of the torque for the axles in front.</summary>
        public float FrontShare;

        public DrivelineSpec Copy()
        {
            var copy = (DrivelineSpec)MemberwiseClone();
            copy.Axles = Array.ConvertAll(Axles, a => a.Copy());
            copy.Rear = Rear.Copy();
            copy.Middle = Middle?.Copy();
            return copy;
        }

        /// <summary>What cannot be, told to <paramref name="need"/> as in <see cref="VehicleSpec.Problems()"/>.</summary>
        public void Problems(AxleDrive[] axles, Action<bool, string> need)
        {
            if (Axles == null || Rear == null || Axles.Length != axles.Length || Array.IndexOf(Axles, null) >= 0)
            {
                need(false, "Driveline: one differential for each axle, and Rear");
                return;
            }
            for (int a = 0; a < Axles.Length; a++) Axles[a].Problems($"Driveline.Axles[{a}]", need);
            Rear.Problems("Driveline.Rear", need);
            if (Middle == null) return;
            Middle.Problems("Driveline.Middle", need);
            need(FrontShare > 0f && FrontShare < 1f, "Driveline.FrontShare: between 0 and 1");
            need(Array.Exists(axles, a => !a.AlwaysDriven) && Array.Exists(axles, a => a.AlwaysDriven), "Driveline.Middle: needs an axle on each side");
        }

        // What the trial of it uses, with sources in docs/plans/differentials.md.
        /// <summary>40 % is a bias of 2.33, from a published table. The spring is set by judgement.</summary>
        public static DifferentialSpec UsualPlates => new DifferentialSpec { Kind = DifferentialKind.Plates, Preload = 1000f, OnDrive = 0.40f, OnOverrun = 0.40f };
        /// <summary>3 to 1, published.</summary>
        public static DifferentialSpec UsualSensing => new DifferentialSpec { Kind = DifferentialKind.Sensing, Bias = 3f };
        /// <summary>30 % in front, published for a 6x6 of this class.</summary>
        public const float UsualFrontShare = 0.30f;

        /// <summary>What a line in the settings of development builds chooses: 1 plates in every axle and the transfer case of today, 2 torque sensing and a middle differential. Else null, today's.</summary>
        public static DrivelineSpec OnTrial(int choice, int axles) => choice == 1 ? Of(UsualPlates, axles) : choice == 2 ? Of(UsualSensing, axles, new DifferentialSpec()) : null;

        /// <summary>The same kind in every axle and between the rear ones.</summary>
        public static DrivelineSpec Of(DifferentialSpec kind, int axles, DifferentialSpec middle = null)
        {
            var spec = new DrivelineSpec { Axles = new DifferentialSpec[axles], Rear = kind.Copy(), Middle = middle, FrontShare = middle != null ? UsualFrontShare : 0f };
            for (int a = 0; a < axles; a++) spec.Axles[a] = kind.Copy();
            return spec;
        }
    }

    /// <summary>
    /// Shares the torque of the gearbox out to the wheels through the differentials of a <see cref="DrivelineSpec"/>. Friction in a differential is worked out as the clutch is:
    /// the torque that would bring both sides to the same speed within this part of a step, but no more than the friction holds. So it can stop two sides from turning against each
    /// other and never turns them the other way: it takes energy or leaves it, and a standing truck stands still.
    /// The differences inside an axle, between the axles of a group and between the groups have nothing to do with each other as long as all wheels weigh the same, so one pass from
    /// the transfer case down to the wheels is exact.
    /// </summary>
    public class Driveline
    {
        public readonly DrivelineSpec Spec;
        private readonly AxleDrive[] _axles;
        private readonly bool[] _driven;
        private readonly float[] _share, _speed, _torque;
        private bool _tied, _locked;
        private int _front, _rear;

        /// <summary>N m that go into each axle after friction between the axles, in the last part of a step.</summary>
        public float Into(int axle) => _torque[axle];

        public Driveline(DrivelineSpec spec, AxleDrive[] axles)
        {
            Spec = spec;
            _axles = axles;
            _driven = new bool[axles.Length];
            _share = new float[axles.Length];
            _speed = new float[axles.Length];
            _torque = new float[axles.Length];
        }

        /// <summary>Which axles get torque with these switches, and how much of it.</summary>
        public void Select(DriverInput input)
        {
            _tied = input.AllWheelDrive;
            _locked = input.DiffLock;
            bool all = _tied || Spec.Middle != null;
            _front = _rear = 0;
            for (int a = 0; a < _axles.Length; a++)
            {
                _driven[a] = _axles[a].AlwaysDriven || all;
                if (_axles[a].AlwaysDriven) _rear++;
                else if (all) _front++;
            }
            for (int a = 0; a < _axles.Length; a++)
            {
                float share = Spec.Middle == null || _front == 0 ? 1f / (_front + _rear) : _axles[a].AlwaysDriven ? (1f - Spec.FrontShare) / _rear : Spec.FrontShare / _front;
                _share[a] = _driven[a] ? share : 0f;
            }
        }

        public bool Driven(int axle) => _driven[axle];
        /// <summary>The share of the gearbox's torque that goes to this axle before friction, 0 to 1.</summary>
        public float Share(int axle) => _share[axle];

        /// <summary>How fast the shaft of the transfer case turns, in turns of a wheel: what is shared out as torque is shared the same way as speed, or energy would come from nowhere.</summary>
        public float Speed(Wheel[] wheels)
        {
            float speed = 0f;
            for (int a = 0; a < _axles.Length; a++) speed += _share[a] * 0.5f * (wheels[a * 2].AngularSpeed + wheels[a * 2 + 1].AngularSpeed);
            return speed;
        }

        /// <summary>What the wheels weigh against being turned faster from there, kg m².</summary>
        public float Inertia(float wheel)
        {
            float sum = 0f;
            for (int a = 0; a < _axles.Length; a++) sum += _share[a] * _share[a] / (2f * wheel);
            return 1f / sum;
        }

        /// <summary>Lets the friction work, after the wheels were turned by engine, road and brakes.</summary>
        /// <param name="torque">Of the gearbox, at the wheels, N m.</param>
        /// <param name="wheel">Inertia of one wheel, kg m².</param>
        public void Couple(Wheel[] wheels, float torque, float wheel, float h)
        {
            float axle = 2f * wheel, front = 0f, rear = 0f;
            for (int a = 0; a < _axles.Length; a++)
            {
                _speed[a] = 0.5f * (wheels[a * 2].AngularSpeed + wheels[a * 2 + 1].AngularSpeed);
                _torque[a] = torque * _share[a];
                if (!_driven[a]) continue;
                if (_axles[a].AlwaysDriven) rear += _speed[a] / _rear; else front += _speed[a] / _front;
            }

            // Between front and rear. Without a middle differential the transfer case has nothing that could give way.
            if (_front > 0 && _rear > 0)
            {
                bool rigid = _tied || Spec.Middle == null || (_locked && !Spec.Middle.NoLock);
                float ahead = _front * axle, behind = _rear * axle, moves = (rear - front) * ahead * behind / (ahead + behind) / h;
                if (!rigid) moves = Limited(moves, Spec.Middle.Holds(torque));
                for (int a = 0; a < _axles.Length; a++) if (_driven[a]) Give(a, _axles[a].AlwaysDriven ? -moves / _rear : moves / _front, axle, h);
                rear -= moves / behind * h;
            }

            // Between the axles at the back.
            if (_rear > 1)
            {
                float into = 0f, most = 0f;
                for (int a = 0; a < _axles.Length; a++)
                {
                    if (!_axles[a].AlwaysDriven) continue;
                    into += _torque[a];
                    most = MathF.Max(most, MathF.Abs(rear - _speed[a]) * axle / h);
                }
                bool rigid = _tied || (_locked && !Spec.Rear.NoLock);
                float part = most <= 0f ? 0f : rigid ? 1f : Limited(most, Spec.Rear.Holds(into)) / most;
                if (part > 0f) for (int a = 0; a < _axles.Length; a++) if (_axles[a].AlwaysDriven) Give(a, (rear - _speed[a]) * axle / h * part, axle, h);
            }

            // Between left and right.
            for (int a = 0; a < _axles.Length; a++)
            {
                if (!_driven[a]) continue;
                Wheel left = wheels[a * 2], right = wheels[a * 2 + 1];
                DifferentialSpec kind = Spec.Axles[a];
                float half = 0.5f * (left.AngularSpeed - right.AngularSpeed);
                if (_locked && !kind.NoLock) half = 0f;
                else if (kind.Kind != DifferentialKind.Open) half -= Limited(half * wheel / h, kind.Holds(_torque[a])) * h / wheel;
                left.AngularSpeed = _speed[a] + half;
                right.AngularSpeed = _speed[a] - half;
            }
        }

        private void Give(int axle, float torque, float inertia, float h)
        {
            _torque[axle] += torque;
            _speed[axle] += torque / inertia * h;
        }

        /// <summary>One side gets this and the other loses it, so it is half of the difference between them.</summary>
        private static float Limited(float moved, float holds) => Mathx.Clamp(moved, -0.5f * holds, 0.5f * holds);
    }
}
