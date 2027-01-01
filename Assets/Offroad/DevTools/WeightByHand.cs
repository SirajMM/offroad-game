#if UNITY_EDITOR || DEVELOPMENT_BUILD || !UNITY_5_3_OR_NEWER
using System;
using Offroad.Core;

namespace Offroad
{
    /// <summary>
    /// Weight on each wheel and tipping worked out by hand, for the truck and for the trailer: a stiff body on its springs, on a table whose left side goes up. Nothing of it comes
    /// from the physics engine, so it can be held against what the game does. Used by the tests with Unity and without it. docs/results/2026-12-31-computer-weight-and-tipping.md.
    /// </summary>
    internal sealed class WeightByHand
    {
        /// <summary>The wheels above carry less than this when it tips, N; as on the tilt table.</summary>
        public const float Lifted = 500f;

        // Wheels from front to back, left before right, as in the game.
        private readonly double[] _x, _y, _z;
        private readonly SuspensionConfig _springs;
        private readonly double _sprung, _radius, _assist, _swing, _mass, _cx, _cy, _cz;
        // Only a trailer: its ring and how high the hook holds it above the ground.
        private readonly bool _held, _paired;
        private readonly double _ringY, _ringZ, _hook;
        private readonly double[] _up, _pushed, _touch;

        /// <summary>N, at the last angle asked for.</summary>
        public readonly double[] Load;
        /// <summary>What presses on the hook, N, and how the body leans on its springs, degrees.</summary>
        public double OnHook { get; private set; }
        public double Lean { get; private set; }

        private double _height, _roll, _pitch, _tilt;

        private WeightByHand(int wheels, TyreConfig tyre, SuspensionConfig springs, double sprung, double mass)
        {
            (_x, _y, _z) = (new double[wheels], new double[wheels], new double[wheels]);
            (_up, _pushed, _touch, Load) = (new double[wheels], new double[wheels], new double[wheels], new double[wheels]);
            (_radius, _springs, _sprung, _mass) = (tyre.Radius, springs, sprung, mass);
        }

        /// <param name="height">Middle of the load above the origin of the truck, m.</param>
        /// <param name="paired">The last two axles share their springs, docs/plans/rear-axles.md.</param>
        /// <param name="gone">Fuel that is burned, kg, taken off where the tank sits, <see cref="FuelTank.Place"/>.</param>
        public WeightByHand(VehicleSpec v, SuspensionConfig springs, float load, float height, bool paired = false, float gone = 0f) : this(v.Axles.Length * 2, v.Tyre, springs, v.DesignMass / (v.Axles.Length * 2), v.KerbMass + load - gone)
        {
            for (int i = 0; i < _x.Length; i++)
            {
                AxleSpec a = v.Axles[i / 2];
                (_x[i], _y[i], _z[i]) = ((i % 2 == 0 ? -0.5 : 0.5) * a.TrackWidth, a.MountHeight, a.Z);
            }
            _assist = v.RollAssist;
            _paired = paired;
            _cx = (v.CentreOfMass.X * v.KerbMass - FuelTank.Place.X * gone) / _mass;
            _cy = (v.CentreOfMass.Y * v.KerbMass + height * load - FuelTank.Place.Y * gone) / _mass;
            _cz = (v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * load - FuelTank.Place.Z * gone) / _mass;
            Start();
        }

        /// <param name="hook">How high the hook holds the ring above the ground, m.</param>
        public WeightByHand(TrailerSpec t, float load, float height, float hook) : this(t.Axles.Length * 2, t.Tyre, t.Suspension, t.DesignMass / (t.Axles.Length * 2), t.KerbMass + load)
        {
            for (int i = 0; i < _x.Length; i++) (_x[i], _y[i], _z[i]) = ((i % 2 == 0 ? -0.5 : 0.5) * t.TrackWidth, t.MountHeight, t.Axles[i / 2]);
            _swing = t.Axles.Length == 2 ? t.RockerSwing : 0.0;
            _cy = (t.CentreOfMass.Y * t.KerbMass + height * load) / _mass;
            _cz = (t.CentreOfMass.Z * t.KerbMass + t.Load.Z * load) / _mass;
            (_held, _ringY, _ringZ, _hook) = (true, t.Eye.Y, t.Eye.Z, hook);
            Start();
        }

        private void Start()
        {
            double each = _mass * Mathx.Gravity / _x.Length;
            _height = _radius + _springs.Travel - _y[0] - each / SuspensionModel.SpringRate(_springs, (float)_sprung);
            if (!Settle(0.0)) throw new InvalidOperationException("does not stand on level ground");
        }

        /// <summary>The left side goes up until it tips: at what angle, degrees.</summary>
        public double Tips()
        {
            double tilt = 0.0;
            while (tilt < 80.0)
            {
                tilt += 0.05;
                if (!Settle(tilt)) return tilt;
                double above = 0.0;
                for (int i = 0; i < Load.Length; i += 2) above += Load[i];
                if (above < Lifted) return tilt;
            }
            return tilt;
        }

        /// <summary>Finds how it stands at this tilt, going on from the last one. False when it does not stand any more.</summary>
        public bool Settle(double degrees)
        {
            _tilt = degrees * Math.PI / 180.0;
            double h = _height, roll = _roll, pitch = _pitch;
            var j = new double[3, 3];
            for (int pass = 0; pass < 60; pass++)
            {
                (double a, double b, double c) = Left(h, roll, pitch);
                if (Math.Abs(a) < 1e-3 && Math.Abs(b) < 1e-3 && Math.Abs(c) < 1e-3)
                {
                    (_height, _roll, _pitch) = (h, roll, pitch);
                    Lean = -roll * 180.0 / Math.PI;
                    return true;
                }
                const double d = 1e-7;
                for (int k = 0; k < 3; k++)
                {
                    (double p, double q, double r) = Left(h + (k == 0 ? d : 0.0), roll + (k == 1 ? d : 0.0), pitch + (k == 2 ? d : 0.0));
                    (j[0, k], j[1, k], j[2, k]) = ((p - a) / d, (q - b) / d, (r - c) / d);
                }
                double Of(int m, int n, int o) => j[0, m] * (j[1, n] * j[2, o] - j[1, o] * j[2, n]) - j[0, n] * (j[1, m] * j[2, o] - j[1, o] * j[2, m]) + j[0, o] * (j[1, m] * j[2, n] - j[1, n] * j[2, m]);
                double all = Of(0, 1, 2);
                if (!(Math.Abs(all) > 1e-6)) return false;
                double Instead(int k)
                {
                    var was = (j[0, k], j[1, k], j[2, k]);
                    (j[0, k], j[1, k], j[2, k]) = (-a, -b, -c);
                    double its = Of(0, 1, 2) / all;
                    (j[0, k], j[1, k], j[2, k]) = was;
                    return its;
                }
                double Step(double x, double most) => Math.Max(-most, Math.Min(most, x));
                (double dh, double droll, double dpitch) = (Instead(0), Instead(1), Instead(2));
                h += Step(dh, 0.05); roll += Step(droll, 0.03); pitch += Step(dpitch, 0.03);
                if (!(Math.Abs(roll) < 0.6)) return false; // it lies on its side
            }
            return false;
        }

        /// <summary>What is left over with the body in this place: up and down (for a trailer the height of its ring), turning over to the side, turning over its nose.</summary>
        private (double, double, double) Left(double h, double roll, double pitch)
        {
            // In the axes of the table: x down the slope along it, y straight out of it, z ahead.
            double cr = Math.Cos(roll), sr = Math.Sin(roll), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
            (double X, double Y, double Z) At(double x, double y, double z) => (cr * x - sr * y, h + sr * cp * x + cr * cp * y - sp * z, sr * sp * x + cr * sp * y + cp * z);
            double upX = -sr, upY = cr * cp, upZ = cr * sp;
            int n = Load.Length;
            double k = SuspensionModel.SpringRate(_springs, (float)_sprung);
            for (int i = 0; i < n; i++)
            {
                double way = At(_x[i], _y[i], _z[i]).Y / upY; // from the top of its spring down to the table
                _touch[i] = way;
                _up[i] = _springs.Travel + _radius - way;
            }
            for (int i = 0; i < n; i++)
            {
                double swings = 0.0;
                if (_swing > 0.0) { int front = i % 2, rear = front + 2; swings = Math.Max(-_swing, Math.Min(_swing, 0.5 * (_up[rear] - _up[front]))) * (i < 2 ? 1.0 : -1.0); }
                _pushed[i] = Math.Max(0.0, _up[i] + swings);
                Load[i] = _up[i] > -_swing ? Spring(k, _pushed[i]) : 0.0;
            }
            // One pack for both, pressed by the mean: what one is pushed in further than the other goes half to each.
            if (_paired)
                for (int i = n - 4; i < n - 2; i++)
                {
                    double over = 0.5 * k * (_pushed[i + 2] - _pushed[i]);
                    if (_up[i] > 0.0 && _up[i + 2] > 0.0) (Load[i], Load[i + 2]) = (Load[i] + over, Load[i + 2] - over);
                }
            for (int l = 0; l < n; l += 2)
            {
                double bar = k * _springs.AntiRoll * (_pushed[l] - _pushed[l + 1]);
                if (_up[l] > -_swing) Load[l] = Math.Max(0.0, Load[l] + bar);
                if (_up[l + 1] > -_swing) Load[l + 1] = Math.Max(0.0, Load[l + 1] - bar);
            }

            double weight = _mass * Mathx.Gravity, down = weight * Math.Cos(_tilt), aside = weight * Math.Sin(_tilt);
            double carried = 0.0, side = 0.0, nose = 0.0;
            for (int i = 0; i < n; i++)
            {
                (double X, double Y, double Z) top = At(_x[i], _y[i], _z[i]);
                carried += Load[i];
                side += Load[i] * (top.X - upX * _touch[i]);
                nose += Load[i] * (top.Z - upZ * _touch[i]);
            }
            (double X, double Y, double Z) middle = At(_cx, _cy, _cz);
            double hold = -aside; // of the tyres against sliding down
            if (_held)
            {
                (double X, double Y, double Z) ring = At(0.0, _ringY, _ringZ);
                // Its wheels share alike through the rocker, so they hold in the middle between the axles; the rest of the push to the side is for the hook.
                double byHook = -aside * middle.Z / ring.Z, lift = down - carried;
                hold -= byHook;
                OnHook = lift;
                side += lift * ring.X - ring.Y * byHook;
                nose += lift * ring.Z;
                // The hook always keeps the balance up and down; instead the ring has to be at its height.
                return ((ring.Y - _hook) * 1e6, side - middle.X * down - middle.Y * aside - _assist * upY * hold, nose - middle.Z * down);
            }
            return (carried - down, side - middle.X * down - middle.Y * aside - _assist * upY * hold, nose - middle.Z * down);
        }

        /// <summary>Of a point of the body above the table, m.</summary>
        public double HeightOf(Point3 at) => _height + Math.Cos(_roll) * Math.Cos(_pitch) * at.Y - Math.Sin(_pitch) * at.Z;

        // As SuspensionModel.Force at rest, but finer than a float can say: without that the search does not end.
        private double Spring(double k, double pushed)
        {
            double zone = _springs.Travel * _springs.BumpStopZone, into = pushed - (_springs.Travel - zone);
            return k * pushed + (into > 0.0 && zone > 0.0 ? 2.0 * k * into * (into / zone) : 0.0);
        }
    }
}
#endif
