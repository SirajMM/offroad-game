using System;

namespace Offroad.Core
{
    /// <summary>How hard something is to turn, kg m²: a matrix that is the same on both sides of its diagonal.</summary>
    public struct Inertia
    {
        public float XX, YY, ZZ, XY, XZ, YZ;

        /// <param name="own">Round its own three axes, and <paramref name="turn"/> with <paramref name="w"/> the turn that leads to them, as a quaternion.</param>
        public static Inertia Of(Point3 own, Point3 turn, float w)
        {
            Point3 x = Turn(new Point3(1f, 0f, 0f), turn, w), y = Turn(new Point3(0f, 1f, 0f), turn, w), z = Turn(new Point3(0f, 0f, 1f), turn, w);
            float Sum(float a, float b, float c, float d, float e, float f) => own.X * a * b + own.Y * c * d + own.Z * e * f;
            return new Inertia
            {
                XX = Sum(x.X, x.X, y.X, y.X, z.X, z.X), YY = Sum(x.Y, x.Y, y.Y, y.Y, z.Y, z.Y), ZZ = Sum(x.Z, x.Z, y.Z, y.Z, z.Z, z.Z),
                XY = Sum(x.X, x.Y, y.X, y.Y, z.X, z.Y), XZ = Sum(x.X, x.Z, y.X, y.Z, z.X, z.Z), YZ = Sum(x.Y, x.Z, y.Y, y.Z, z.Y, z.Z),
            };
        }

        private static Point3 Turn(Point3 v, Point3 q, float w)
        {
            Point3 t = Point3.Cross(q, v) * 2f;
            return v + t * w + Point3.Cross(q, t);
        }

        /// <summary>The way back: its own axes, each as near as can be to the one it is named after.</summary>
        public (Point3 Own, Point3 Turn, float W) Axes()
        {
            Span<double> a = stackalloc double[9] { XX, XY, XZ, XY, YY, YZ, XZ, YZ, ZZ };
            Point3 turn = default;
            float w = 1f;
            // Jacobi: turn away what is beside the diagonal, the three places one after the other. Each turn is at most 45 degrees.
            for (int n = 0; n < 24; n++)
            {
                int p = n % 3 == 2 ? 1 : 0, q = n % 3 == 0 ? 1 : 2, r = 3 - p - q;
                double beside = a[3 * p + q];
                if (Math.Abs(beside) < 1e-9 * (a[0] + a[4] + a[8])) continue;
                double theta = 0.5 * (a[3 * q + q] - a[3 * p + p]) / beside, t = (theta < 0 ? -1 : 1) / (Math.Abs(theta) + Math.Sqrt(theta * theta + 1)), c = 1 / Math.Sqrt(t * t + 1), s = t * c;
                double pr = a[3 * p + r], qr = a[3 * q + r];
                a[3 * p + p] -= t * beside;
                a[3 * q + q] += t * beside;
                a[3 * p + q] = a[3 * q + p] = 0;
                a[3 * p + r] = a[3 * r + p] = c * pr - s * qr;
                a[3 * q + r] = a[3 * r + q] = s * pr + c * qr;
                // The same as a turn round the third axis; x to z goes the other way round y.
                double half = 0.5 * Math.Atan(t) * (p == 0 && q == 2 ? 1 : -1);
                float sin = (float)Math.Sin(half), cos = (float)Math.Cos(half);
                Point3 by = r == 0 ? new Point3(sin, 0f, 0f) : r == 1 ? new Point3(0f, sin, 0f) : new Point3(0f, 0f, sin);
                (turn, w) = (by * w + turn * cos + Point3.Cross(turn, by), w * cos - Point3.Dot(turn, by));
            }
            return (new Point3((float)a[0], (float)a[4], (float)a[8]), turn, w);
        }

        /// <summary>How fast a turn of this size changes the turning, rad/s².</summary>
        public Point3 Speeds(Point3 torque)
        {
            float a = YY * ZZ - YZ * YZ, b = XZ * YZ - XY * ZZ, c = XY * YZ - XZ * YY, whole = XX * a + XY * b + XZ * c;
            return new Point3(a * torque.X + b * torque.Y + c * torque.Z, b * torque.X + (XX * ZZ - XZ * XZ) * torque.Y + (XY * XZ - XX * YZ) * torque.Z,
                c * torque.X + (XY * XZ - XX * YZ) * torque.Y + (XX * YY - XY * XY) * torque.Z) * (1f / whole);
        }
    }

    /// <summary>
    /// Truck or trailer as the one body Unity moves, while its wheels move along the springs by themselves. Across the springs the wheels go with the body, and where they are, not where its middle is; along the springs the body goes
    /// alone. Unity knows one weight and one middle for every direction. So its middle is put over that of the body, at the height of that of body and wheels together; it is made harder to turn; and what acts is given to it so
    /// that it moves as both would. docs/plans/tyre-contact.md, "One body for two weights".
    /// All in the axes of the truck: x right, y along the springs, z ahead.
    /// </summary>
    public class GivingBody
    {
        /// <summary>By how much Unity's body is heavier along the springs than what they carry, <see cref="TyreGive.WithoutWheels"/>.</summary>
        public float Heavier { get; private set; } = 1f;
        /// <summary>How hard Unity's body has to be to turn round <see cref="Middle"/>.</summary>
        public Inertia Turns { get; private set; }

        private float _mass, _height;
        private int _count;
        private Point3 _body, _out; // the middle of the body alone, and from there to that of body and wheels, level

        /// <param name="mass">The whole truck, kg, and <paramref name="middle"/> where its middle is with the wheels as they stand here.</param>
        /// <param name="wheels">The middle of each wheel.</param>
        public void Set(float mass, Point3 middle, Point3[] wheels)
        {
            Point3 sum = default;
            foreach (Point3 w in wheels) sum += w * TyreGive.WheelMass;
            _mass = mass;
            _count = wheels.Length;
            Heavier = TyreGive.WithoutWheels(mass, wheels.Length);
            _body = (middle * mass - sum) * (Heavier / mass);
            _out = new Point3(middle.X - _body.X, 0f, middle.Z - _body.Z);
            _height = middle.Y;
        }

        /// <summary>The middle of the body without wheels: round it Unity works out how hard the body is to turn.</summary>
        public Point3 Alone => _body;

        /// <param name="unity">What Unity worked out round <see cref="Alone"/>. As before, along the springs that counts for the body without its wheels, made as much heavier.</param>
        /// <param name="wheels">As in <see cref="Set"/>.</param>
        public void SetTurning(Inertia unity, Point3[] wheels)
        {
            float mass = _mass / Heavier, above = _body.Y - _height, xx = mass * above * above, zz = xx, yy = -_mass * Point3.Dot(_out, _out), xy = 0f, yz = 0f;
            foreach (Point3 w in wheels)
            {
                Point3 r = new Point3(w.X - _body.X, w.Y - _height, w.Z - _body.Z);
                xx += TyreGive.WheelMass * r.Y * r.Y;
                zz += TyreGive.WheelMass * r.Y * r.Y;
                yy += TyreGive.WheelMass * (r.X * r.X + r.Z * r.Z);
                xy -= TyreGive.WheelMass * r.X * r.Y;
                yz -= TyreGive.WheelMass * r.Y * r.Z;
            }
            Turns = new Inertia { XX = unity.XX + Heavier * xx, YY = unity.YY + Heavier * yy, ZZ = unity.ZZ + Heavier * zz, XY = unity.XY + Heavier * xy, XZ = unity.XZ, YZ = unity.YZ + Heavier * yz };
        }

        /// <summary>Where Unity's middle belongs. It goes up with the wheels, and nothing is pushed by that: Unity keeps the speed of the middle, as body and wheels together keep theirs.</summary>
        /// <param name="higher">How much higher all wheels together are than in <see cref="Set"/>, m.</param>
        public Point3 Middle(float higher) => new Point3(_body.X, _height + higher * (TyreGive.WheelMass / _mass), _body.Z);

        /// <summary>The middle of body and wheels together. Left alone it goes straight on, whatever the wheels do.</summary>
        public Point3 Whole(float higher) => Middle(higher) + _out;

        /// <summary>What Unity's body has to be given for what really acts, be it ground, springs or a cable.</summary>
        /// <param name="force">N, along the springs without what the wheels keep, and <paramref name="turn"/> round <see cref="Middle"/>, N m.</param>
        public (Point3 Force, Point3 Turn) Feels(Point3 force, Point3 turn)
        {
            var given = new Point3(turn.X, turn.Y - _out.Z * force.X + _out.X * force.Z, turn.Z) * Heavier;
            return (Given(force, given), given);
        }

        /// <summary>The same for a pull from outside at one place: the cable of a winch, the hook of a trailer.</summary>
        /// <param name="at">From <see cref="Middle"/>, m.</param>
        public (Point3 Force, Point3 Turn) Pulls(Point3 force, Point3 at)
        {
            // What goes across the springs turns it only as if it weighed all of what Unity moves: too little, docs/technical-debt.md, D61.
            var across = new Point3(force.X, 0f, force.Z);
            return Feels(force, Point3.Cross(at, force - across) + Point3.Cross(at, across) * (1f / Heavier));
        }

        /// <summary>The middle of body and wheels lies before or behind Unity's. When the body turns to the side, it has to be pulled along.</summary>
        private Point3 Given(Point3 force, Point3 turn)
        {
            float round = _mass * Turns.Speeds(turn).Y;
            return new Point3(force.X - round * _out.Z, force.Y * Heavier, force.Z + round * _out.X);
        }

        /// <summary>What it takes to keep body and wheels on their round ways while the body turns, N; and the wheels that move along the springs meanwhile. Nothing when it stands still.</summary>
        /// <param name="spin">How it turns, rad/s, and <paramref name="damping"/> the share of it that Unity takes away in a second.</param>
        /// <param name="pressing">How fast all wheels together go up against the body, m/s.</param>
        public Point3 Keeps(Point3 spin, float damping, float pressing, float higher)
        {
            float size = Point3.Dot(spin, spin), outward = Point3.Dot(spin, _out), moves = TyreGive.WheelMass * pressing, slows = -damping * spin.Y, above = _body.Y - Middle(higher).Y;
            return new Point3(-_mass * (spin.X * outward - size * _out.X + slows * _out.Z) + moves * spin.Z, _mass * above * (spin.X * spin.X + spin.Z * spin.Z), -_mass * (spin.Z * outward - size * _out.Z - slows * _out.X) - moves * spin.X);
        }

        /// <summary>How easily a place gives way to a cable, <see cref="Pulls"/>, 1/kg: its speed along the cable for each N s.</summary>
        /// <param name="at">From <see cref="Middle"/>, m.</param>
        public float Gives(Point3 at, Point3 along)
        {
            (Point3 force, Point3 turn) = Pulls(along, at);
            return Point3.Dot(force * (1f / _mass) + Point3.Cross(Turns.Speeds(turn), at), along);
        }
    }
}
