using System;
using System.Linq;
using Offroad.Core;

/// <summary>
/// On tyres that give way, Unity moves one body with one weight and one middle, and the wheels have a weight and a way of their own. Does all of it together still go where nothing but what pulls from outside would bring it?
/// Truck and trailer in free fall on one cable, in all three directions, stepped as Unity steps a body. docs/results/2027-01-02-computer-giving-body.md.
/// </summary>
internal static class GivingBodyTests
{
    private const float G = Mathx.Gravity;

    internal enum On { Wheels, Axles, Pair }

    private static Point3 Turned(Point3 v, Point3 q, float w)
    {
        Point3 t = Point3.Cross(q, v) * 2f;
        return v + t * w + Point3.Cross(q, t);
    }

    private static float Size(Point3 v) => MathF.Sqrt(Point3.Dot(v, v));

    /// <summary>Truck or trailer in the air: a body as Unity has it, and its wheels.</summary>
    internal class Thing
    {
        public readonly float Mass;
        public readonly Point3 Hook;
        public readonly GivingBody Body = new GivingBody();
        public Point3 Place, Speed, Spin; // of Unity's middle, in the axes of the world
        public Point3 Turn;
        public float W = 1f;
        /// <summary>Without what <see cref="GivingBody"/> does: Unity's middle is that of the body alone, and only what acts along the springs is made larger.</summary>
        public bool Before;
        /// <summary>The wheels hear that it turns, D62.</summary>
        public bool Hears = true;

        private const float Damping = 0.05f; // as both have it in the game
        private readonly Point3[] _mounts;
        private readonly SuspensionConfig _s;
        private readonly float _sprung, _half, _pressed, _swing; // m; how far the rocker of the trailer lets a wheel hang below the end of its spring
        private readonly float[] _spring, _stop;
        private readonly GivingWheel[] _given;
        private readonly SolidAxle[] _beams;
        private readonly int _pair = -1;
        private readonly Inertia _plain;
        private Point3 _middle, _force, _turn, _lifts; // the middle, what acts, and the turn by what acts along the springs, in the axes of the body

        private Thing(float mass, float design, Point3 middle, AxleSpec[] axles, BoxSpec[] boxes, SuspensionConfig s, Point3 hook, On on, float swing = 0f)
        {
            (Mass, _s, Hook, _half, _swing) = (mass, s, hook, 0.5f * axles[0].TrackWidth, swing);
            _mounts = axles.SelectMany(a => new[] { new Point3(-0.5f * a.TrackWidth, a.MountHeight, a.Z), new Point3(0.5f * a.TrackWidth, a.MountHeight, a.Z) }).ToArray();
            int n = _mounts.Length;
            _sprung = design / n;
            (_spring, _stop) = (new float[n], new float[n]);
            _pressed = (mass - n * TyreGive.WheelMass) / n * G / SuspensionModel.SpringRate(s, _sprung);
            Point3[] hubs = _mounts.Select(m => m - new Point3(0f, s.Travel - _pressed, 0f)).ToArray();
            Body.Set(mass, middle, hubs);
            // As Unity does it: the weight shared out evenly over the boxes, round the middle it is told.
            float volume = boxes.Sum(b => b.Size.X * b.Size.Y * b.Size.Z);
            foreach (BoxSpec b in boxes)
            {
                float m = mass * b.Size.X * b.Size.Y * b.Size.Z / volume;
                Point3 r = b.Centre - Body.Alone;
                _plain.XX += m * ((b.Size.Y * b.Size.Y + b.Size.Z * b.Size.Z) / 12f + r.Y * r.Y + r.Z * r.Z);
                _plain.YY += m * ((b.Size.X * b.Size.X + b.Size.Z * b.Size.Z) / 12f + r.X * r.X + r.Z * r.Z);
                _plain.ZZ += m * ((b.Size.X * b.Size.X + b.Size.Y * b.Size.Y) / 12f + r.X * r.X + r.Y * r.Y);
                _plain.YZ -= m * r.Y * r.Z;
            }
            Body.SetTurning(_plain, hubs);
            _given = on == On.Wheels ? _mounts.Select(_ => new GivingWheel()).ToArray() : null;
            _beams = on == On.Wheels ? null : axles.Select(_ => new SolidAxle()).ToArray();
            if (on == On.Pair) _pair = AxlePair.First(axles);
        }

        public static Thing Truck(float load, On on, int preset = 0)
        {
            VehicleSpec v = VehicleTests.Heavy;
            float mass = v.KerbMass + load;
            return new Thing(mass, v.DesignMass, (v.CentreOfMass * v.KerbMass + v.Bed.Load * load) * (1f / mass), v.Axles, v.Boxes, SuspensionPreset.All[preset].Suspension, v.Winch.Fairlead, on);
        }

        public static Thing Trailer(float load)
        {
            TrailerSpec t = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
            float mass = t.KerbMass + load;
            return new Thing(mass, t.DesignMass, (t.CentreOfMass * t.KerbMass + t.Load * load) * (1f / mass), t.Axles.Select(z => new AxleSpec { Z = z, TrackWidth = t.TrackWidth, MountHeight = t.MountHeight }).ToArray(), t.Boxes, t.Suspension, t.Eye, On.Wheels, t.RockerSwing);
        }

        /// <summary>As Unity works it out from the boxes.</summary>
        public Inertia Plain => _plain;
        private SolidAxle Partner(int a) => _pair < 0 || a < _pair ? null : _beams[2 * _pair + 1 - a];
        private Inertia Turns => Before ? _plain : Body.Turns;
        private float Up(int i) => _given != null ? _given[i].Compression : _beams[i / 2].Compression;
        private float Higher => Enumerable.Range(0, _mounts.Length).Sum(i => Up(i) - _swing - _pressed);
        private float Pressing => Enumerable.Range(0, _mounts.Length).Sum(i => _given != null ? _given[i].Pressing : _beams[i / 2].Pressing);

        public Point3 Out(Point3 v) => Turned(v, Turn, W);
        private Point3 In(Point3 v) => Turned(v, Turn * -1f, W);
        public Point3 At(Point3 place) => Place + Out(place - _middle);
        public Point3 SpeedAt(Point3 place) => Speed + Point3.Cross(Spin, Out(place - _middle));
        /// <summary>Where the middle of body and wheels really is: the body alone and each wheel in its place, without asking <see cref="GivingBody.Whole"/>.</summary>
        public Point3 Whole
        {
            get
            {
                Point3 sum = At(Body.Alone) * (Mass - _mounts.Length * TyreGive.WheelMass);
                for (int i = 0; i < _mounts.Length; i++) sum += At(Hub(i, Up(i))) * TyreGive.WheelMass;
                return sum * (1f / Mass);
            }
        }

        /// <summary>Stands it in the air, its wheels hanging; or its springs pressed this far, m, and already going and turning.</summary>
        public void Begin(Point3 origin, float yaw, float pressed = 0f, Point3 speed = default, Point3 spin = default)
        {
            if (pressed > 0f) pressed += _swing;
            (Turn, W) = (new Point3(0f, MathF.Sin(0.5f * yaw), 0f), MathF.Cos(0.5f * yaw));
            _middle = Before ? Body.Alone : Body.Middle((pressed - _swing - _pressed) * _mounts.Length);
            (Place, Speed, Spin) = (origin + Out(_middle), speed, spin);
            for (int i = 0; i < _mounts.Length && _given != null; i++) _given[i].Place(pressed, Along(i));
            for (int a = 0; _beams != null && a < _beams.Length; a++) _beams[a].Place(pressed, 0f, 0.5f * (Along(2 * a) + Along(2 * a + 1)), (Along(2 * a + 1) - Along(2 * a)) / (2f * _half));
        }

        /// <summary>Of body and wheels together, kg m/s. What a wheel gains because the springs turned with the last step it hears only in the next one; it is counted here.</summary>
        public Point3 Momentum(float dt)
        {
            Point3 spin = In(Spin), level = new Point3(0f, 1f, 0f);
            float pressing = 0f;
            for (int i = 0; i < _mounts.Length; i++)
            {
                Point3 hub = _given != null ? Hub(i, Up(i)) : (Hub(i / 2 * 2, Up(i)) + Hub(i / 2 * 2 + 1, Up(i))) * 0.5f;
                pressing += (_given != null ? _given[i].Speed : _beams[i / 2].Speed) + TyreGive.Turned(In(SpeedAt(hub)), spin, level, dt) - In(SpeedAt(hub)).Y;
            }
            return (Speed + Out(Point3.Cross(spin, Body.Whole(0f) - Body.Middle(0f)))) * Mass + Out(level) * (pressing * TyreGive.WheelMass);
        }

        /// <summary>Pushes each wheel up or down by up to so much, m: no truck stands evenly on real ground.</summary>
        public void Shake(Random dice, float by)
        {
            float Any() => by * (2f * (float)dice.NextDouble() - 1f);
            for (int i = 0; i < _mounts.Length && _given != null; i++) _given[i].Place(MathF.Max(0f, Up(i) + Any()), Along(i));
            for (int a = 0; _beams != null && a < _beams.Length; a++) _beams[a].Place(MathF.Max(0f, _beams[a].Compression + Any()), Any(), _beams[a].Speed, _beams[a].LeanSpeed);
            Point3 next = Body.Middle(Higher);
            Place += Out(next - _middle);
            _middle = next;
        }

        /// <summary>Its wheels go up and down by themselves, each with up to so much, m/s, while the body rests: lifted off the ground while it still rocked.</summary>
        public void Rock(Random dice, float by)
        {
            float Any() => by * (2f * (float)dice.NextDouble() - 1f);
            for (int i = 0; i < _mounts.Length && _given != null; i++) _given[i].Place(Up(i), Any());
            for (int a = 0; _beams != null && a < _beams.Length; a++) _beams[a].Place(_beams[a].Compression, _beams[a].Lean, Any(), Any());
        }

        private Point3 Hub(int i, float up) => _mounts[i] - new Point3(0f, _s.Travel + _swing - up, 0f);
        private float Along(int i) => In(SpeedAt(_mounts[i])).Y;

        /// <summary>A cable pulls at the hook.</summary>
        public void Pull(Point3 pull) => Push(In(pull), Hook - _middle);

        private void Push(Point3 force, Point3 at)
        {
            _force += force;
            _turn += Point3.Cross(at, force);
            _lifts += Point3.Cross(at, new Point3(0f, force.Y, 0f));
        }

        /// <summary>What this pull at a place on it makes of the speed there, m/s for each N s: as Unity's own joint does it, or with what <see cref="GivingBody.Pulls"/> says. In the axes of the world.</summary>
        public Point3 Answers(Point3 pull, Point3 place, bool full)
        {
            Point3 at = place - _middle, own = In(pull);
            (Point3 force, Point3 turn) = full ? Body.Pulls(own, at) : (own, Point3.Cross(at, own));
            return Out(force * (1f / Mass) + Point3.Cross(Turns.Speeds(turn), at));
        }

        /// <summary>Stands it anywhere, turned anyhow.</summary>
        public void Stand(Point3 by, float w) => (Turn, W) = (by, w);

        public float Gives(Point3 along)
        {
            Point3 at = Hook - _middle;
            along = In(along);
            if (!Before) return Body.Gives(at, along);
            Point3 force = along + new Point3(0f, (Body.Heavier - 1f) * along.Y, 0f);
            return Point3.Dot(force * (1f / Mass) + Point3.Cross(Turns.Speeds(Point3.Cross(at, force)), at), along);
        }

        /// <summary>Springs and bars of wheels that move alone, in the air; under the trailer with the rocker between them, as <see cref="GivingRocker"/> has it.</summary>
        private void Springs(float upright, float dt)
        {
            var pushed = new float[_mounts.Length];
            var free = new bool[2];
            for (int i = 0; i < _mounts.Length; i++)
            {
                pushed[i] = Up(i) - _swing;
                _spring[i] = _swing > 0f ? 0f : SuspensionModel.Force(_s, _sprung, pushed[i], _given[i].Pressing);
            }
            for (int i = 0; i < 2 && _swing > 0f; i++)
            {
                float speed, behind;
                (pushed[i], pushed[i + 2], speed, behind, free[i]) = GivingRocker.Pushed(_given[i], _given[i + 2], _swing);
                _spring[i] = SuspensionModel.Force(_s, _sprung, pushed[i], speed);
                _spring[i + 2] = SuspensionModel.Force(_s, _sprung, pushed[i + 2], behind);
            }
            for (int l = 0; l < _mounts.Length; l += 2)
            {
                float bar = SuspensionModel.AntiRollForce(_s, _sprung, pushed[l], pushed[l + 1]);
                (_spring[l], _spring[l + 1]) = (MathF.Max(0f, _spring[l] + bar), MathF.Max(0f, _spring[l + 1] - bar));
            }
            float Damps(float speed) => SuspensionModel.DamperRate(_s, _sprung, speed);
            for (int i = 0; i < 2 && _swing > 0f; i++)
            {
                GivingWheel a = _given[i], b = _given[i + 2];
                float mean = 0.5f * (a.Pressing + b.Pressing);
                GivingRocker.Drive(a, b, 0f, 0f, ref _spring[i], ref _spring[i + 2], Damps(free[i] ? mean : a.Pressing), Damps(free[i] ? mean : b.Pressing), free[i], upright, dt);
            }
            for (int i = 0; i < _mounts.Length; i++)
            {
                if (_swing == 0f) _given[i].Drive(0f, ref _spring[i], Damps(_given[i].Pressing), upright, dt);
                Push(new Point3(0f, _spring[i] - _stop[i], 0f), _mounts[i] - _middle);
            }
        }

        public void Step(float dt)
        {
            Point3 spin = In(Spin), level = new Point3(0f, 1f, 0f);
            float upright = In(level).Y, most = _s.Travel * 1.3f;
            float Gains(Point3 hub) => !Hears ? 0f : TyreGive.Turned(In(SpeedAt(hub)), spin, level, dt);
            for (int i = 0; i < _mounts.Length && _given != null; i++)
            {
                _given[i].Turn(Gains(Hub(i, _given[i].Compression)));
                _stop[i] = _given[i].Move(Along(i), (_s.Travel + _swing) * 1.3f, dt);
            }
            if (_given != null) Springs(upright, dt);
            for (int a = 0; _beams != null && a < _beams.Length; a++)
            {
                float left = Along(2 * a), right = Along(2 * a + 1);
                _beams[a].Turn(Gains((_mounts[2 * a] + _mounts[2 * a + 1]) * 0.5f - new Point3(0f, _s.Travel - _beams[a].Compression, 0f)));
                _beams[a].Move(0.5f * (left + right), (right - left) / (2f * _half), most, dt);
            }
            for (int a = 0; _beams != null && a < _beams.Length; a++)
            {
                SolidAxle x = _beams[a], y = Partner(a);
                const float half = AxleBeam.HalfSprings;
                float Takes(float side) => y == null ? SuspensionModel.Force(_s, _sprung, x.At(side), x.PressingAt(side)) : AxlePair.Spring(_s, _sprung, x.At(side), y.At(side), x.PressingAt(side));
                float left = Takes(-half), right = Takes(half);
                float bar = x.Drive(0f, 0f, ref left, ref right, SuspensionModel.DamperRate(_s, _sprung, x.PressingAt(-half)), SuspensionModel.DamperRate(_s, _sprung, x.PressingAt(half)), y == null ? AxleBeam.Bar(_s, _sprung, _half) : AxlePair.OwnBar(_s, _sprung, _half),
                    AxleBeam.BarDamper(_s, _sprung, _half), y == null ? 0f : AxlePair.SharedBar(_s, _sprung, _half, x.Lean, y.Lean), upright, dt);
                (left, right) = (left - x.StopLeft, right - x.StopRight);
                Push(new Point3(0f, left + right, 0f), (_mounts[2 * a] + _mounts[2 * a + 1]) * 0.5f - _middle);
                var leans = new Point3(0f, 0f, half * (right - left) + bar - x.StopLean);
                _turn += leans;
                _lifts += leans;
            }
            Point3 force, turn;
            if (Before)
            {
                force = new Point3(_force.X, _force.Y * Body.Heavier, _force.Z);
                turn = _turn + _lifts * (Body.Heavier - 1f);
            }
            else
            {
                (force, turn) = Body.Feels(_force, _turn);
                force += Body.Keeps(spin, Damping, Pressing, Higher);
            }
            Speed += Out(force) * (dt / Mass) - new Point3(0f, G * dt, 0f);
            Spin = Out((spin + Turns.Speeds(turn) * dt) * (1f - Damping * dt));
            Place += Speed * dt;
            float size = Size(Spin), sin = size > 0f ? MathF.Sin(0.5f * size * dt) / size : 0f, cos = MathF.Cos(0.5f * size * dt);
            Point3 by = Spin * sin;
            (Turn, W) = (by * W + Turn * cos + Point3.Cross(by, Turn), W * cos - Point3.Dot(Turn, by));
            _force = _turn = _lifts = default;
            if (Before) return;
            // Unity's middle follows the wheels, and keeps its speed.
            Point3 next = Body.Middle(Higher);
            Place += Out(next - _middle);
            _middle = next;
        }
    }

    /// <returns>How far the middle of both is from where the same steps of free fall bring it after 3 s, m; the most the cable pulled, N; and how fast they turn in the end, rad/s.</returns>
    internal static (float Off, float Most, float Spins) Fall(float load, float yaw, float higher, On on, bool before, float dt, bool cable = true, bool hears = true)
    {
        Thing a = Thing.Truck(0f, on), b = Thing.Trailer(load);
        a.Before = b.Before = before;
        a.Hears = b.Hears = hears;
        a.Begin(new Point3(0f, 20f, 0f), 0f);
        b.Begin(new Point3(0f, 20f + higher, 20f), yaw * MathF.PI / 180f);
        var winch = new CableBetween(VehicleTests.Heavy.Winch.Motor);
        Point3 Middle() => (a.Whole * a.Mass + b.Whole * b.Mass) * (1f / (a.Mass + b.Mass));
        Point3 from = Middle();
        float falls = 0f, drop = 0f, most = 0f;
        int steps = (int)MathF.Round(3f / dt);
        for (int i = 0; i < steps; i++)
        {
            Point3 way = b.At(b.Hook) - a.At(a.Hook);
            float far = Size(way);
            way *= 1f / far;
            if (i == 0) winch.Hook(far);
            if (cable) winch.Step(far, Point3.Dot(b.SpeedAt(b.Hook) - a.SpeedAt(a.Hook), way), 1f, a.Gives(way) + b.Gives(way), dt);
            float t = cable ? winch.Model.Tension : 0f;
            most = MathF.Max(most, t);
            a.Pull(way * t);
            b.Pull(way * -t);
            a.Step(dt);
            b.Step(dt);
            falls -= G * dt;
            drop += falls * dt;
        }
        return (Size(Middle() - from - new Point3(0f, drop, 0f)), most, MathF.Max(Size(a.Spin), Size(b.Spin)));
    }

    /// <summary>One alone, thrown while it turns in all directions and its pressed springs let go. Nothing pulls: its middle goes straight on. The same as <see cref="Fall"/>, after a second, m.</summary>
    internal static float Thrown(Func<Thing> make, bool before, float dt)
    {
        Thing a = make();
        a.Before = before;
        a.Begin(default, 0f, 0.15f, default, new Point3(0.7f, 0.5f, 0.6f));
        // At first the wheels go with the body, as one piece: so fast goes its middle.
        Point3 from = a.Whole, speed = a.Speed + Point3.Cross(a.Spin, from - a.Place);
        float falls = 0f, drop = 0f;
        int steps = (int)MathF.Round(1f / dt);
        for (int i = 0; i < steps; i++)
        {
            a.Step(dt);
            falls -= G * dt;
            drop += falls * dt;
        }
        return Size(a.Whole - from - speed - new Point3(0f, drop, 0f));
    }

    /// <summary>
    /// As the game does it: on springs pressed unevenly they fall for half a second, then the cable pulls. Where the wheels come to their stops, one before the other, nothing may be lost: how much the momentum of one of them changes in a step on
    /// top of its weight and the pull, at most, N s; and where the middle of both ends, m.
    /// </summary>
    /// <param name="rocks">So fast the wheels of the truck still go when it is lifted off the ground, m/s. "Off" counts with the momentum they have then, "FromRest" as if they had none.</param>
    internal static (float Lost, float Off, float FromRest) Kept(float load, float yaw, float higher, On on, Random dice, float rocks = 0f, bool before = false, bool hears = true)
    {
        const float dt = 0.01f;
        Thing a = Thing.Truck(0f, on), b = Thing.Trailer(load);
        a.Before = b.Before = before;
        a.Hears = b.Hears = hears;
        a.Begin(new Point3(0f, 20f, 0f), 0f, 0.15f);
        b.Begin(new Point3(0f, 20f + higher, 20f), yaw * MathF.PI / 180f);
        a.Shake(dice, 0.05f);
        b.Shake(dice, 0.05f);
        if (rocks > 0f) a.Rock(dice, rocks);
        Point3 had = a.Momentum(dt) * (1f / (a.Mass + b.Mass));
        for (int i = 0; i < 50; i++) { a.Step(dt); b.Step(dt); }
        var winch = new CableBetween(VehicleTests.Heavy.Winch.Motor);
        Point3 Middle() => (a.Whole * a.Mass + b.Whole * b.Mass) * (1f / (a.Mass + b.Mass));
        Point3 from = Middle(), weight = new Point3(0f, -G * dt, 0f);
        float falls = -G * 50 * dt, drop = 0f, lost = 0f;
        for (int i = 0; i < 300; i++)
        {
            Point3 way = b.At(b.Hook) - a.At(a.Hook);
            float far = Size(way);
            way *= 1f / far;
            if (i == 0) winch.Hook(far);
            winch.Step(far, Point3.Dot(b.SpeedAt(b.Hook) - a.SpeedAt(a.Hook), way), 1f, a.Gives(way) + b.Gives(way), dt);
            Point3 pull = way * winch.Model.Tension, first = a.Momentum(dt), second = b.Momentum(dt);
            a.Pull(pull);
            b.Pull(pull * -1f);
            a.Step(dt);
            b.Step(dt);
            lost = MathF.Max(lost, MathF.Max(Size(a.Momentum(dt) - first - weight * a.Mass - pull * dt), Size(b.Momentum(dt) - second - weight * b.Mass + pull * dt)));
            falls -= G * dt;
            drop += falls * dt;
        }
        Point3 off = Middle() - from - new Point3(0f, drop, 0f);
        return (lost, Size(off - had * (300 * dt)), Size(off));
    }

    public static void Table()
    {
        Console.WriteLine("how hard to turn, t m2: nod, to the side, lean, as Unity works it out | with the wheels where they are | Unity's middle lower by, m | the middle of all ahead of it, m");
        foreach (Thing t in new[] { Thing.Truck(0f, On.Wheels), Thing.Truck(4600f, On.Wheels), Thing.Trailer(0f), Thing.Trailer(4536f) })
        {
            (Point3 a, _, _) = t.Plain.Axes();
            (Point3 b, _, _) = t.Body.Turns.Axes();
            Console.WriteLine($"{t.Mass:0} kg | {a.X / 1000f:0.0} {a.Y / 1000f:0.0} {a.Z / 1000f:0.0} | {b.X / 1000f:0.0} {b.Y / 1000f:0.0} {b.Z / 1000f:0.0} | {t.Body.Alone.Y - t.Body.Middle(0f).Y:0.000} | {t.Body.Whole(0f).Z - t.Body.Alone.Z:0.000}");
        }
        Console.WriteLine("on | trailer kg | turned | higher, m | off, mm: before | now | 5 ms | 2.5 ms | 1 ms | pull, kN | spin");
        foreach (On on in new[] { On.Wheels, On.Axles, On.Pair })
            foreach (float load in new[] { 0f, 4536f })
                foreach (var (yaw, higher) in new[] { (180f, 0f), (250f, 0f), (180f, 12f), (180f, -12f), (250f, 12f), (250f, -12f) })
                {
                    float Off(bool before, float dt) => Fall(load, yaw, higher, on, before, dt).Off * 1000f;
                    var now = Fall(load, yaw, higher, on, false, 0.01f);
                    if (higher == 0f && yaw == 180f) Console.WriteLine($"thrown, {on}: {Thrown(() => Thing.Truck(load, on), true, 0.01f) * 1000f:0.0} {string.Join(" ", new[] { 0.01f, 0.005f, 0.0025f }.Select(dt => $"{Thrown(() => Thing.Truck(load, on), false, dt) * 1000f:0.00}"))}; trailer {Thrown(() => Thing.Trailer(load), true, 0.01f) * 1000f:0.0} {string.Join(" ", new[] { 0.01f, 0.005f, 0.0025f }.Select(dt => $"{Thrown(() => Thing.Trailer(load), false, dt) * 1000f:0.00}"))}");
                    Console.WriteLine($"{on} | {load:0} | {yaw - 180f:0} | {higher:0} | {Off(true, 0.01f):0.0} | {now.Off * 1000f:0.00} | {Off(false, 0.005f):0.00} | {Off(false, 0.0025f):0.00} | {Off(false, 0.001f):0.00} | {now.Most / 1000f:0} | {now.Spins:0.00}");
                }
    }

    public static void Run(Action<string, bool, string> check)
    {
        float worst = 0f, turns = 0f;
        var dice = new Random(7);
        float Any(float most) => most * (2f * (float)dice.NextDouble() - 1f);
        for (int i = 0; i < 500; i++)
        {
            Point3 by = new Point3(Any(0.3f), Any(0.3f), Any(0.3f)), own = new Point3(50000f + Any(20000f), 50000f + Any(20000f), 10000f + Any(5000f)), torque = new Point3(Any(1e5f), Any(1e5f), Any(1e5f));
            Inertia all = Inertia.Of(own, by, MathF.Sqrt(1f - Point3.Dot(by, by)));
            (Point3 found, Point3 turn, float w) = all.Axes();
            Inertia back = Inertia.Of(found, turn, w);
            worst = MathF.Max(worst, MathF.Max(MathF.Max(MathF.Abs(all.XX - back.XX), MathF.Abs(all.YY - back.YY)), MathF.Max(MathF.Abs(all.ZZ - back.ZZ), MathF.Max(MathF.Abs(all.XY - back.XY), MathF.Max(MathF.Abs(all.XZ - back.XZ), MathF.Abs(all.YZ - back.YZ))))) / 50000f);
            Point3 v = all.Speeds(torque), again = new Point3(all.XX * v.X + all.XY * v.Y + all.XZ * v.Z, all.XY * v.X + all.YY * v.Y + all.YZ * v.Z, all.XZ * v.X + all.YZ * v.Y + all.ZZ * v.Z);
            turns = MathF.Max(turns, Size(again - torque) / Size(torque));
        }
        check("giving tyres: how hard a body is to turn goes to the three numbers and the turn Unity wants, and back", worst < 1e-5f && turns < 1e-4f, $"off by {worst:0.0000000} of it; a turn by {turns:0.0000000}");

        // The joint of Unity's gives in every step what keeps both ends together, while what is missing is added for the pull known from the steps before. Does that go to where it belongs, from one side, however the two stand to each other?
        float grows = 0f, past = 0f, after = 0f;
        var hitch = new Point3(0f, 0.05f, -3.95f); // as TrailerBuilder has it
        for (int i = 0; i < 400; i++)
        {
            Thing a = Thing.Truck(i % 2 * 4600f, On.Wheels), b = Thing.Trailer(i / 2 % 2 * 4536f);
            a.Begin(default, 0f);
            b.Begin(default, 0f);
            foreach (Thing t in new[] { a, b }) { var by = new Point3(Any(0.2f), Any(0.45f), Any(0.2f)); t.Stand(by, MathF.Sqrt(1f - Point3.Dot(by, by))); }
            Point3 Both(Point3 pull, bool full) => a.Answers(pull, hitch, full) + b.Answers(pull, b.Hook, full);
            Point3 x = Both(new Point3(1f, 0f, 0f), false), y = Both(new Point3(0f, 1f, 0f), false), z = Both(new Point3(0f, 0f, 1f), false);
            var gives = new Inertia { XX = x.X, YY = y.Y, ZZ = z.Z, XY = x.Y, XZ = x.Z, YZ = y.Z };
            Point3 truth = new Point3(Any(20000f), Any(20000f), Any(20000f)), asked = Both(truth, true), known = default;
            float heavier = MathF.Max(a.Body.Heavier, b.Body.Heavier), before = Size(truth);
            for (int n = 0; n < 40; n++)
            {
                Point3 joint = gives.Speeds(asked - Both(known, true) + Both(known, false)), last = known;
                known = new Point3(GivingHook.Carries(known.X, joint.X, heavier), GivingHook.Carries(known.Y, joint.Y, heavier), GivingHook.Carries(known.Z, joint.Z, heavier));
                float left = Size(known - truth);
                grows = MathF.Max(grows, left / MathF.Max(before, 1f));
                past = MathF.Max(past, -Point3.Dot(known - truth, last - truth) / Point3.Dot(truth, truth));
                before = left;
                if (n == 19) after = MathF.Max(after, left / Size(truth));
            }
        }
        check("giving tyres: what is made up at the hook a step late comes to the pull itself, without swinging round it, however truck and trailer stand", grows < 1.001f && past < 1e-6f && after < 0.01f, $"400 ways to stand: in no step is more left than {grows:0.000} of what was left before, and after 0.2 s {after * 100f:0.000} %");

        foreach (On on in new[] { On.Wheels, On.Axles, On.Pair })
        {
            string name = on == On.Wheels ? "wheels that move alone" : on == On.Axles ? "solid axles" : "solid axles, the rear ones a pair";
            float off = 0f, least = float.MaxValue, most = 0f, alone = Fall(0f, 250f, 12f, on, false, 0.01f, false).Off, deaf = 0f;
            string at = "";
            foreach (float load in new[] { 0f, 4536f })
                foreach (var (yaw, higher) in new[] { (180f, 0f), (250f, 0f), (180f, 12f), (180f, -12f), (250f, 12f), (250f, -12f) })
                {
                    float now = Fall(load, yaw, higher, on, false, 0.01f).Off, before = Fall(load, yaw, higher, on, true, 0.01f).Off;
                    deaf = MathF.Max(deaf, Fall(load, yaw, higher, on, false, 0.01f, true, false).Off);
                    if (now > off) (off, at) = (now, $"trailer with {load:0} kg, turned {yaw - 180f:0} degrees, {higher:0} m higher");
                    (least, most) = (MathF.Min(least, before), MathF.Max(most, before));
                }
            check($"giving tyres: truck and trailer fall as if there were no cable between them, in all directions, {name}", off < 0.002f && least > 0.002f && deaf > 0.002f, $"at most {off * 1000f:0.00} mm off after 3 s ({at}), limit 2 as in the game; with one middle for two weights {least * 1000f:0} to {most * 1000f:0}, if the wheels did not hear that it turns up to {deaf * 1000f:0}; without a cable {alone * 1000f:0.00}");

            var drops = new Random(3);
            (float lost, float far) = (0f, 0f);
            for (int n = 0; n < 40; n++)
            {
                var k = Kept(n % 2 * 4536f, n / 2 % 2 == 0 ? 250f : 180f, n / 4 % 2 == 0 ? 12f : -12f, on, drops);
                (lost, far) = (MathF.Max(lost, k.Lost), MathF.Max(far, k.Off));
            }
            check($"giving tyres: no step takes or gives momentum on top of weight and cable, also where wheels come to their stops one before the other, {name}", lost < 1f && far < 0.002f, $"40 falls from uneven springs, at most {lost:0.00} N s in a step; the middle at most {far * 1000f:0.00} mm off");

            // The truck may still rock when it is lifted. What its wheels have then is no error, and counting it does not hide one.
            (float right, float rest, float still, float one) = (0f, 0f, float.MaxValue, float.MaxValue);
            foreach (float load in new[] { 0f, 4536f })
            {
                (float Off, float FromRest) At(bool before, bool hears) { var k = Kept(load, 250f, 12f, on, new Random(5), 0.02f, before, hears); return (k.Off * 1000f, k.FromRest * 1000f); }
                var now = At(false, true);
                (right, rest) = (MathF.Max(right, now.Off), MathF.Max(rest, now.FromRest));
                (still, one) = (MathF.Min(still, At(false, false).Off), MathF.Min(one, At(true, true).Off));
            }
            check($"giving tyres: the free fall counts with what the wheels have when the truck is lifted, and still finds wheels that do not hear a turn and one middle for two weights, {name}", right < 2f && rest > right && still > 2f && one > 2f,
                $"wheels with up to 20 mm/s, mm off: {right:0.00}, counted from rest {rest:0.00}, wheels that do not hear {still:0.0}, one middle {one:0.0}");

            // Without a cable, but with much more going on: the springs let go from 15 cm and it turns with 1 rad/s in all directions. What is left is the length of the step.
            bool good = true;
            string line = "";
            foreach (float load in new[] { 0f, 4536f })
                foreach (bool trailer in new[] { false, true })
                {
                    if (trailer && on != On.Wheels) continue;
                    float Off(bool before, float dt) => Thrown(() => trailer ? Thing.Trailer(load) : Thing.Truck(load, on), before, dt) * 1000f;
                    float now = Off(false, 0.01f), half = Off(false, 0.005f), was = Off(true, 0.01f);
                    good &= now / half > 1.7f && now / half < 2.4f && now < 0.2f * was;
                    line += $" {(trailer ? "trailer" : "truck")} with {load:0} kg {now:0.0}, half the step {half:0.0}, before {was:0};";
                }
            check($"giving tyres: thrown while it turns and its springs let go, the middle goes straight on, and half the step leaves half of what is left, {name}", good, $"mm after 1 s:{line}");
        }
    }
}
