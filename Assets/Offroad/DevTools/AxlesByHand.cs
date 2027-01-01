#if UNITY_EDITOR || DEVELOPMENT_BUILD || !UNITY_5_3_OR_NEWER
using System;
using Offroad.Core;

namespace Offroad
{
    /// <summary>
    /// The same as <see cref="WeightByHand"/> for the truck on solid axles and tyres that give way: a body, and under it axles that have a weight of their own, do not lean with it, and stand on two
    /// tyres each. Every part has its own balance; nothing comes from the physics engine or from the code of the axles. docs/results/2026-12-31-computer-weight-and-tipping.md.
    /// </summary>
    internal sealed class AxlesByHand
    {
        private readonly VehicleSpec _v;
        private readonly SuspensionConfig _springs;
        private readonly double _k, _rate, _body, _cy, _cz;
        private readonly bool _paired;
        private readonly int _axles;
        private double[] _at; // height, roll and pitch of the body; then how far each axle is pushed up and how it leans under the body
        private double _tilt;

        /// <summary>N, at the last angle asked for; the wheels from front to back, left before right.</summary>
        public readonly double[] Load;
        /// <summary>How the body leans against the table, and how the first axle does, degrees, to the lower side.</summary>
        public double Lean => -_at[1] * 180.0 / Math.PI;
        public double AxleLean => -(_at[1] + _at[4]) * 180.0 / Math.PI;

        /// <param name="aside">Stiffness of one tyre to the side, N/m: the rim moves off the rubber on the ground, towards where the truck is pulled. 0: it does not.</param>
        /// <param name="harder">For trying what it does: tyres this much harder, by the tilt in rad. Null: as they are.</param>
        public AxlesByHand(VehicleSpec v, SuspensionConfig springs, float load, float height, bool paired = false, Func<double, double> harder = null, double aside = 0.0)
        {
            (_v, _springs, _paired, _axles, _harder, _aside) = (v, springs, paired, v.Axles.Length, harder, aside);
            double sprung = v.DesignMass / (_axles * 2), mass = v.KerbMass + load, axles = _axles * (double)AxleBeam.Mass;
            _k = SuspensionModel.SpringRate(springs, (float)sprung);
            _rate = TyreGive.TreadRate(v.Tyre, (float)sprung);
            _body = mass - axles;
            Load = new double[_axles * 2];
            // The truck as a whole has its middle where the description says; the axles are part of it, where they hang under a body that stands level.
            double pressed = _body / (_axles * 2) * Mathx.Gravity / _k, ay = 0.0, az = 0.0;
            foreach (AxleSpec a in v.Axles) { ay += (a.MountHeight - springs.Travel + pressed) * AxleBeam.Mass; az += a.Z * AxleBeam.Mass; }
            _cy = (v.CentreOfMass.Y * v.KerbMass + height * load - ay) / _body;
            _cz = (v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * load - az) / _body;
            _at = new double[3 + 2 * _axles];
            _at[0] = v.Tyre.Radius - 0.03 + springs.Travel - v.Axles[0].MountHeight - pressed;
            for (int a = 0; a < _axles; a++) _at[3 + 2 * a] = pressed;
            if (!Settle(0.0)) throw new InvalidOperationException("does not stand on level ground");
        }

        private readonly Func<double, double> _harder;
        private readonly double _aside;

        /// <inheritdoc cref="WeightByHand.Tips"/>
        public double Tips()
        {
            for (double tilt = 0.05; tilt < 80.0; tilt += 0.05)
            {
                if (!Settle(tilt)) return tilt;
                double above = 0.0;
                for (int i = 0; i < Load.Length; i += 2) above += Load[i];
                if (above < WeightByHand.Lifted) return tilt;
            }
            return 80.0;
        }

        /// <summary>Finds how it stands at this tilt, going on from the last one. False when it does not stand any more.</summary>
        public bool Settle(double degrees)
        {
            _tilt = degrees * Math.PI / 180.0;
            double[] at = (double[])_at.Clone();
            int n = at.Length;
            for (int pass = 0; pass < 200; pass++)
            {
                double[] left = Left(at);
                double worst = 0.0;
                foreach (double l in left) worst = Math.Max(worst, Math.Abs(l));
                if (worst < 0.01) { _at = at; return true; }
                var m = new double[n, n + 1];
                for (int k = 0; k < n; k++)
                {
                    const double d = 1e-7;
                    double was = at[k];
                    at[k] = was + d;
                    double[] other = Left(at);
                    at[k] = was;
                    for (int r = 0; r < n; r++) m[r, k] = (other[r] - left[r]) / d;
                }
                for (int r = 0; r < n; r++) m[r, n] = -left[r];
                if (!Solve(m, n)) return false;
                for (int k = 0; k < n; k++) at[k] += Math.Max(-0.01, Math.Min(0.01, m[k, n]));
                if (Math.Abs(at[1]) > 0.6) return false; // it lies on its side
            }
            return false;
        }

        private static bool Solve(double[,] m, int n)
        {
            for (int c = 0; c < n; c++)
            {
                int best = c;
                for (int r = c + 1; r < n; r++) if (Math.Abs(m[r, c]) > Math.Abs(m[best, c])) best = r;
                if (Math.Abs(m[best, c]) < 1e-6) return false;
                for (int k = c; k <= n; k++) (m[c, k], m[best, k]) = (m[best, k], m[c, k]);
                for (int r = 0; r < n; r++)
                {
                    if (r == c) continue;
                    double f = m[r, c] / m[c, c];
                    for (int k = c; k <= n; k++) m[r, k] -= f * m[c, k];
                }
            }
            for (int r = 0; r < n; r++) m[r, n] /= m[r, r];
            return true;
        }

        /// <summary>What is left over: of the body up, over to the side and over its nose; of each axle along the springs and over to the side.</summary>
        private double[] Left(double[] q)
        {
            // In the axes of the table: x down the slope along it, y straight out of it, z ahead.
            double h = q[0], cr = Math.Cos(q[1]), sr = Math.Sin(q[1]), cp = Math.Cos(q[2]), sp = Math.Sin(q[2]);
            (double X, double Y, double Z) At(double x, double y, double z) => (cr * x - sr * y, h + sr * cp * x + cr * cp * y - sp * z, sr * sp * x + cr * sp * y + cp * z);
            const double g = Mathx.Gravity;
            double down = g * Math.Cos(_tilt), aside = g * Math.Sin(_tilt), half = AxleBeam.HalfSprings;
            var left = new double[q.Length];
            var middle = At(0.0, _cy, _cz);
            left[0] = -_body * down;

            // Tyres first: what holds a truck against sliding is shared by weight, as with the same grip everywhere.
            double carried = 0.0;
            var places = new (double X, double Y, double Z)[_axles];
            var touch = new double[_axles * 2];
            for (int a = 0; a < _axles; a++)
            {
                AxleSpec s = _v.Axles[a];
                double pushed = q[3 + 2 * a], lean = q[4 + 2 * a], track = 0.5 * s.TrackWidth, own = s.MountHeight - _springs.Travel + pushed;
                places[a] = At(0.0, own, s.Z);
                double tilted = Math.Asin(sr * cp) + lean;
                for (int side = -1; side <= 1; side += 2)
                {
                    int i = 2 * a + (side < 0 ? 0 : 1);
                    var hub = At(side * track, own + side * track * lean, s.Z);
                    (Load[i], touch[i]) = Tyre(hub.Y, tilted);
                    touch[i] = hub.X + touch[i] * Math.Cos(tilted) + _v.Tyre.Radius * Math.Sin(tilted);
                    carried += Load[i];
                }
            }
            double hold = (_body + _axles * AxleBeam.Mass) * aside; // up the slope, on the ground
            if (_aside > 0.0 && carried > 0.0) for (int i = 0; i < touch.Length; i++) touch[i] -= hold * Load[i] / carried / _aside;
            for (int a = 0; a < _axles; a++)
            {
                double pushed = q[3 + 2 * a], lean = q[4 + 2 * a];
                var other = _paired && a >= _axles - 2 ? (q[3 + 2 * (2 * _axles - 3 - a)], q[4 + 2 * (2 * _axles - 3 - a)]) : (pushed, lean);
                double l = Spring(pushed - half * lean, other.Item1 - half * other.Item2), r = Spring(pushed + half * lean, other.Item1 + half * other.Item2);
                double halfTrack = 0.5 * _v.Axles[a].TrackWidth, all = 2.0 * _k * (halfTrack * halfTrack * (1.0 + 2.0 * _springs.AntiRoll) - half * half), mine = 4.0 * _k * halfTrack * halfTrack * _springs.AntiRoll;
                double turn = half * (r - l) + mine * lean + (all - mine) * 0.5 * (lean + other.Item2); // what turns the right side of the body up
                double spring = l + r;
                // The axle: its tyres, its weight, the springs; sideways the body leans on its middle.
                double byTyres = Load[2 * a] + Load[2 * a + 1], share = hold * (carried > 0.0 ? byTyres / carried : 0.0);
                var m = places[a];
                double fx = AxleBeam.Mass * aside - share, fy = byTyres - AxleBeam.Mass * down; // on the axle, and so what it hands on to the body
                left[3 + 2 * a] = fy * cr * cp - fx * sr - spring;
                double about = Load[2 * a] * (touch[2 * a] - m.X) + Load[2 * a + 1] * (touch[2 * a + 1] - m.X) - share * (m.Y - _v.RollAssist);
                left[4 + 2 * a] = about - turn;
                left[0] += fy;
                left[1] += turn + (m.X - middle.X) * fy - (m.Y - middle.Y) * fx;
                left[2] += (m.Z - middle.Z) * fy;
            }
            return left;
        }

        /// <summary>A tyre whose hub is this high above the table and that leans against it: what it carries, N, and how far beside its middle, m.</summary>
        private (double, double) Tyre(double hub, double tilted)
        {
            // Every slice of its width is a round disc cut by the table.
            const int slices = 40;
            double radius = _v.Tyre.Radius, width = _v.Tyre.Width, volume = 0.0, beside = 0.0;
            for (int n = 0; n < slices; n++)
            {
                double y = ((n + 0.5) / slices - 0.5) * width, into = radius - (hub + y * Math.Sin(tilted)) / Math.Cos(tilted);
                if (into <= 0.0) continue;
                double area = radius * radius * Math.Acos((radius - into) / radius) - (radius - into) * Math.Sqrt(2.0 * radius * into - into * into);
                volume += area * width / slices;
                beside += area * width / slices * y;
            }
            return volume > 0.0 ? (volume * _rate * (_harder?.Invoke(_tilt) ?? 1.0), beside / volume) : (0.0, 0.0);
        }

        private double Spring(double pushed, double other)
        {
            double pressed = Math.Max(0.0, 0.5 * (pushed + other)), zone = _springs.Travel * _springs.BumpStopZone, into = pushed - (_springs.Travel - zone);
            return pressed <= 0.0 ? 0.0 : _k * pressed + (into > 0.0 && zone > 0.0 ? 2.0 * _k * into * (into / zone) : 0.0);
        }
    }
}
#endif
