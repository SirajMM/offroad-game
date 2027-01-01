using System;
using System.Linq;
using Offroad.Core;

/// <summary>
/// D58: on tyres that give way the winch cable pulls at a body that Unity moves as heavier than what its springs carry. Does a cable that pulls up or down take as much off the wheels, or press as much on them, as it pulls?
/// Seen from the side, without Unity: a body that goes forward, up and nods, on wheels with a weight of their own, held on firm ground by its brakes. Stepped as Unity does it: first the speed, then the place, with what <see cref="GivingBody"/> gives it.
/// </summary>
internal static class GivingCableTests
{
    private const float Dt = 0.01f, G = Mathx.Gravity;

    /// <summary>What a body gets of the cable: the pull alone; what is missing along its springs as well; and with the cable knowing it.</summary>
    private enum Way { Pull, Full, Known }

    private readonly struct Level : IGround { public float Height(float x, float z) => 0f; }

    internal class Rig
    {
        public readonly float Mass;
        public readonly GivingBody Body = new GivingBody();
        /// <summary>What the wheels carry, and what the small wheel under the drawbar does, N.</summary>
        public float Wheels, Small;
        public float X, Y, Nod, Vx, Vy, Spin;

        private readonly float _mountY, _sprung, _rate, _pressed, _hookX, _hookY, _footX, _footY;
        private float _middleX, _middleY; // Unity's middle on the truck; it goes up and down with the wheels
        private readonly float[] _axles, _spring, _stop, _hubX, _hubY, _held, _load, _gets, _across;
        private readonly bool _small;
        private float _smallX;
        private readonly SuspensionConfig _s;
        private readonly TyreConfig _tyre;
        private readonly GivingWheel[] _given;
        private readonly TyreContact _contact;
        private Point3 _force, _turned, _own, _ownTurn; // what acts in the axes of the truck, and what Unity's body gets as it is

        /// <summary>s; and how many times as stiff as it is the tyre is.</summary>
        public float Dt = GivingCableTests.Dt, Stiffer = 1f;
        /// <summary>As until now under the trailer: what the ground pushes along the springs acts in the middle of the wheel, not where the tyre touches.</summary>
        public static bool AtHub;
        /// <summary>As before 2 January 2027: one middle for two weights, docs/results/2027-01-02-computer-giving-body.md.</summary>
        public static bool Old;
        /// <summary>m; the rocker between the two axles of the trailer lets a wheel hang this far below the end of its spring.</summary>
        public float Swing;
        /// <summary>m/s²: what pulls it down on its road.</summary>
        public float Weighs = G;
        private readonly Inertia _plain;
        private Inertia Turning => Old ? _plain : Body.Turns;

        private Rig(float mass, float design, float atX, float atY, float[] axles, float mountY, Point3 hook, SuspensionConfig s, TyreConfig tyre, float length, BoxSpec leg)
        {
            int n = axles.Length * 2;
            (Mass, _axles, _mountY, _s, _tyre, _sprung) = (mass, axles, mountY, s, tyre, design / n);
            _rate = TyreGive.TreadRate(tyre, _sprung);
            _contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
            _pressed = (mass / n - TyreGive.WheelMass) * G / SuspensionModel.SpringRate(s, _sprung);
            Point3[] hubs = axles.SelectMany(z => new[] { new Point3(-1f, mountY - s.Travel + _pressed, z), new Point3(1f, mountY - s.Travel + _pressed, z) }).ToArray();
            Body.Set(mass, new Point3(0f, atY, atX), hubs);
            float inertia = mass * (length * length + 1.8f * 1.8f) / 12f;
            _plain = new Inertia { XX = inertia, YY = inertia, ZZ = inertia };
            Body.SetTurning(_plain, hubs);
            (_middleX, _middleY) = (Body.Middle(0f).Z, Old ? Body.Alone.Y : Body.Middle(0f).Y);
            (_hookX, _hookY) = (hook.Z, hook.Y);
            _small = leg != null;
            if (_small) (_footX, _footY) = (leg.Centre.Z, leg.Centre.Y - 0.5f * leg.Size.Y);
            (_spring, _stop, _hubX, _held, _load) = (new float[axles.Length], new float[axles.Length], new float[axles.Length], new float[axles.Length], new float[axles.Length]);
            (_hubY, _gets, _across) = (new float[axles.Length], new float[axles.Length], new float[axles.Length]);
            _given = axles.Select(_ => new GivingWheel()).ToArray();
            foreach (GivingWheel g in _given) g.Place(_pressed, 0f);
            Y = tyre.Radius + s.Travel - _pressed - mountY + _middleY - 0.02f;
            for (int a = 0; a < axles.Length; a++) _held[a] = axles[a] - _middleX;
        }

        public static Rig Truck(float load)
        {
            VehicleSpec v = VehicleTests.Heavy;
            float mass = v.KerbMass + load;
            return new Rig(mass, v.DesignMass, (v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * load) / mass, (v.CentreOfMass.Y * v.KerbMass + v.Bed.Load.Y * load) / mass, v.Axles.Select(a => a.Z).ToArray(), v.Axles[0].MountHeight, v.Winch.Fairlead,
                SuspensionPreset.All[0].Suspension, v.Tyre, 7.6f, null);
        }

        public static Rig Trailer(float load, bool small = true)
        {
            TrailerSpec t = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
            float mass = t.KerbMass + load;
            return new Rig(mass, t.DesignMass, (t.CentreOfMass.Z * t.KerbMass + t.Load.Z * load) / mass, (t.CentreOfMass.Y * t.KerbMass + t.Load.Y * load) / mass, t.Axles, t.MountHeight, t.Eye, t.Suspension, t.Tyre, 5.4f, small ? t.Leg : null);
        }

        private (float X, float Y) Out(float x, float y) => (x * MathF.Cos(Nod) - y * MathF.Sin(Nod), x * MathF.Sin(Nod) + y * MathF.Cos(Nod));
        private (float X, float Y) Up => (-MathF.Sin(Nod), MathF.Cos(Nod));
        /// <summary>From the middle of the body, m.</summary>
        public (float X, float Y) Hook => Out(_hookX - _middleX, _hookY - _middleY);
        public (float X, float Y) HookSpeed { get { var h = Hook; return (Vx - Spin * h.Y, Vy + Spin * h.X); } }

        /// <summary>A push in the axes of the world, in those of the truck: nothing to the side.</summary>
        private Point3 In(float x, float y) => new Point3(0f, y * MathF.Cos(Nod) - x * MathF.Sin(Nod), x * MathF.Cos(Nod) + y * MathF.Sin(Nod));

        private void Push(float fx, float fy, float x, float y)
        {
            _force += In(fx, fy);
            _turned += Point3.Cross(In(x, y), In(fx, fy));
        }

        private Point3 _lifts;
        private Point3 OldTurn() => _turned + _lifts * (Body.Heavier - 1f);
        /// <summary>Parked with its brakes closed on a road that goes down behind it, set down along the road and still.</summary>
        public void Park(float steep, float swing)
        {
            (_down, Weighs, Swing) = (G * MathF.Sin(steep), G * MathF.Cos(steep), swing);
            foreach (GivingWheel g in _given) g.Place(_pressed + swing, 0f);
        }
        /// <summary>Where it was built from: Unity's place of it, m.</summary>
        public (float X, float Y) Origin { get { var o = Out(-_middleX, -_middleY); return (X + o.X, Y + o.Y); } }

        private void Own(Point3 force, Point3 turn) { _own += force; _ownTurn += turn; }

        /// <summary>The cable, as the winch does it; or only Unity's own pull at the hook.</summary>
        /// <param name="lighter">What goes across the springs turns it only as if it weighed all of what Unity moves, as until D61.</param>
        public void Cable(float fx, float fy, bool full, bool lighter = false)
        {
            Point3 at = In(Hook.X, Hook.Y), pull = In(fx, fy);
            (Point3 force, Point3 turn) = full ? Body.Pulls(pull, at) : (pull, Point3.Cross(at, pull));
            if (lighter) turn += Lighter(at, pull);
            Own(force, turn);
        }

        private Point3 Lighter(Point3 at, Point3 pull) => Point3.Cross(at, new Point3(0f, 0f, pull.Z)) * (1f - Body.Heavier);

        /// <summary>It hangs on a hook that stands still in the world, on a road that goes down this steeply behind it, m/s², with its brakes open. The joint is as Unity's: it gives whatever keeps the ring there, and <see cref="Carries"/> is what the game makes of it, a step late.</summary>
        public void Hang(float down, bool lighter) => (_hangs, _down, _lighter, _ringX, _ringY) = (true, down, lighter, X + Hook.X, Y + Hook.Y);
        private bool _hangs, _lighter;
        private float _down, _ringX, _ringY;
        /// <summary>What the joint gives the ring, N, and what of it the game counts.</summary>
        public (float X, float Y) Joint, Carries;

        private void HangOn(Point3 force, Point3 turn)
        {
            Point3 at = In(Hook.X, Hook.Y), known = In(Carries.X, Carries.Y);
            (Point3 f, Point3 t) = Body.Pulls(known, at);
            if (_lighter) t += Lighter(at, known);
            force += f - known;
            turn += t - Point3.Cross(at, known);
            Own(f - known, t - Point3.Cross(at, known));
            // How fast the ring would go without the joint, and what one newton forward and one up change about it.
            (float X, float Y) Goes(Point3 by, Point3 round)
            {
                (float X, float Y) v = Out(by.Z, by.Y), h = Hook;
                float spin = -Body.Turns.Speeds(round).X * Dt;
                return (v.X / Mass * Dt - spin * h.Y, v.Y / Mass * Dt + spin * h.X);
            }
            var free = Goes(force, turn);
            var (x, y) = (Goes(In(1f, 0f), Point3.Cross(at, In(1f, 0f))), Goes(In(0f, 1f), Point3.Cross(at, In(0f, 1f))));
            float wantX = -0.2f / Dt * (X + Hook.X - _ringX) - HookSpeed.X - free.X + _down * Dt, wantY = -0.2f / Dt * (Y + Hook.Y - _ringY) - HookSpeed.Y - free.Y + G * Dt, whole = x.X * y.Y - y.X * x.Y;
            Joint = ((wantX * y.Y - y.X * wantY) / whole, (x.X * wantY - wantX * x.Y) / whole);
            Point3 joint = In(Joint.X, Joint.Y);
            Own(joint, Point3.Cross(at, joint));
            Carries = (GivingHook.Carries(Carries.X, Joint.X, Body.Heavier), GivingHook.Carries(Carries.Y, Joint.Y, Body.Heavier));
        }

        /// <summary>As the winch asks it, 1/kg; or as if the cable pulled at Unity's body alone.</summary>
        public float Gives(float x, float y, bool known)
        {
            Point3 at = In(Hook.X, Hook.Y), along = In(x, y), turn = Point3.Cross(at, along);
            return known ? Body.Gives(at, along) : 1f / Mass + Point3.Dot(turn, Body.Turns.Speeds(turn));
        }

        public void Step()
        {
            (float X, float Y) up = Up;
            bool free = false;
            Wheels = 0f;
            float pressing = 0f, higher = 0f;
            for (int a = 0; a < _axles.Length; a++)
            {
                GivingWheel g = _given[a];
                var mount = Out(_axles[a] - _middleX, _mountY - _middleY);
                var middle = Out(_axles[a] - _middleX, _mountY - _middleY - _s.Travel - Swing + g.Compression);
                g.Turn(TyreGive.Turned(new Point3(Vx - Spin * middle.Y, Vy + Spin * middle.X, 0f), new Point3(0f, 0f, Spin), new Point3(up.X, up.Y, 0f), Dt));
                _stop[a] = g.Move((Vx - Spin * mount.Y) * up.X + (Vy + Spin * mount.X) * up.Y, _s.Travel * 1.3f, Dt);
                var hub = Out(_axles[a] - _middleX, _mountY - _middleY - _s.Travel - Swing + g.Compression);
                _hubX[a] = X + hub.X;
                TyreTouch touch = _contact.Find(new Level(), new WheelPose { Y = Y + hub.Y, HeadX = 0f, HeadZ = 1f });
                float vy = Vy + Spin * hub.X + up.Y * g.Pressing, load = TyreGive.Push(_rate * Stiffer, touch.Volume, -vy);
                _load[a] = load;
                Wheels += 2f * load;
                // The brakes hold it in its place, as far as firm ground can. The stiffness is that of this test: where it stands does not matter.
                float grip = _hangs ? 0f : Math.Clamp(-300000f * (_hubX[a] - _held[a]) - 20000f * (Vx - Spin * (hub.Y - _tyre.Radius)), -0.8f * load, 0.8f * load);
                _spring[a] = SuspensionModel.Force(_s, _sprung, g.Compression, g.Pressing);
                g.Turn((-_down * up.X + (G - Weighs) * up.Y) * Dt);
                _gets[a] = load * up.Y + grip * up.X;
                _across[a] = grip * up.Y - load * up.X;
                _hubY[a] = hub.Y;
            }
            if (Swing > 0f)
            {
                GivingWheel f = _given[0], b = _given[1];
                float fast, behind, pushed, rear, mean = 0.5f * (f.Pressing + b.Pressing);
                (pushed, rear, fast, behind, free) = GivingRocker.Pushed(f, b, Swing);
                _spring[0] = SuspensionModel.Force(_s, _sprung, pushed, fast);
                _spring[1] = SuspensionModel.Force(_s, _sprung, rear, behind);
                GivingRocker.Drive(f, b, _gets[0], _gets[1], ref _spring[0], ref _spring[1], SuspensionModel.DamperRate(_s, _sprung, free ? mean : f.Pressing), SuspensionModel.DamperRate(_s, _sprung, free ? mean : b.Pressing), free, up.Y, Dt);
            }
            for (int a = 0; a < _axles.Length; a++)
            {
                GivingWheel g = _given[a];
                float hubX = _hubX[a] - X, hubY = _hubY[a];
                if (Swing == 0f) g.Drive(_gets[a], ref _spring[a], SuspensionModel.DamperRate(_s, _sprung, g.Pressing), up.Y, Dt);
                // As TruckController.PushBody: what goes across the springs at the ground, along them what the springs give.
                float across = 2f * _across[a], along = 2f * (_spring[a] - _stop[a]);
                Push(up.Y * across, -up.X * across, hubX, -Y);
                if (Old) _ownTurn += Point3.Cross(In(0f, -Y - hubY), In(up.Y * across, -up.X * across)) * (Body.Heavier - 1f);
                Push(up.X * along, up.Y * along, hubX, hubY);
                _lifts += Point3.Cross(In(hubX, hubY), In(up.X * along, up.Y * along));
                float carried = 2f * _gets[a];
                if (!AtHub) _turned += Point3.Cross(In(0f, -Y - hubY), In(up.X * carried, up.Y * carried));
                pressing += 2f * g.Pressing;
                higher += 2f * (g.Compression - Swing - _pressed);
            }
            Small = 0f;
            if (_small)
            {
                var foot = Out(_footX - _middleX, _footY - _middleY);
                float low = -(Y + foot.Y);
                if (low > 0f) Small = MathF.Max(0f, 2e6f * low - 60000f * (Vy + Spin * foot.X));
                Own(In(0f, Small), Point3.Cross(In(foot.X, foot.Y), In(0f, Small))); // a part of Unity's body: it holds up all of that, see JockeyWheel.Heavier
                Small /= Body.Heavier;
                _smallX = X + foot.X;
            }
            (Point3 force, Point3 turn) = Old ? (new Point3(0f, _force.Y * Body.Heavier, _force.Z), OldTurn()) : Body.Feels(_force, _turned);
            Point3 keeps = Old ? default : Body.Keeps(new Point3(-Spin, 0f, 0f), 0f, pressing, higher);
            if (_hangs) HangOn(force + _own + keeps, turn + _ownTurn);
            force += _own + keeps;
            (float X, float Y) goes = Out(force.Z, force.Y);
            Vx += (goes.X / Mass - _down) * Dt;
            Vy += (goes.Y / Mass - Weighs) * Dt;
            Spin -= Turning.Speeds(turn + _ownTurn).X * Dt; // x is to the right: round it the nose goes down
            X += Vx * Dt;
            Y += Vy * Dt;
            Nod += Spin * Dt;
            _force = _turned = _own = _ownTurn = default;
            if (Old) { _lifts = default; return; }
            float next = Body.Middle(higher).Y;
            (float X, float Y) follows = Out(0f, next - _middleY);
            (X, Y, _middleY) = (X + follows.X, Y + follows.Y, next);
        }

        /// <summary>What nods the truck, N m round the place on the ground below its middle: what its wheels carry in front and behind, against its weight where it lies.</summary>
        public float Nods
        {
            get
            {
                float sum = 0f, lies = (Mass - 2f * _axles.Length * TyreGive.WheelMass) * (X + Out(0f, Body.Alone.Y - _middleY).X);
                for (int a = 0; a < _axles.Length; a++) { sum += 2f * _load[a] * _hubX[a]; lies += 2f * TyreGive.WheelMass * _hubX[a]; }
                return sum + Small * _smallX - lies * G;
            }
        }

        /// <summary>How high the middle of body and wheels is, m.</summary>
        public float WholeY { get { float higher = 0f; foreach (GivingWheel g in _given) higher += 2f * (g.Compression - Swing - _pressed); Point3 w = Body.Whole(higher); return Y + Out(w.Z - _middleX, w.Y - _middleY).Y; } }

        /// <summary>Of the first axle, both wheels, N.</summary>
        public float Front => 2f * _load[0];
    }

    /// <summary>A steady pull at the hook; how much the ground carries less than the whole weight, as a share of how hard the cable pulls up; and the first axle.</summary>
    private static (float Share, float Front, bool Still) Hang(Func<Rig> make, float pull, float steep, bool full)
    {
        Rig rig = make();
        float a = steep * MathF.PI / 180f, off = 0f, front = 0f;
        for (int i = 0; i < 1500; i++)
        {
            rig.Cable(pull * MathF.Cos(a) * MathF.Min(1f, i * 0.005f), pull * MathF.Sin(a) * MathF.Min(1f, i * 0.005f), full);
            rig.Step();
            if (i < 1400) continue;
            off += (rig.Mass * G - rig.Wheels - rig.Small) / 100f;
            front += rig.Front / 100f;
        }
        return (off / (pull * MathF.Sin(a)), front, MathF.Abs(rig.Vy) + MathF.Abs(rig.Vx) + MathF.Abs(rig.Spin) < 0.005f);
    }

    /// <summary>Two of them on one cable that is wound in, the second one lower or higher; both hold on. How far the pull goes up and at once down again between steps, N, and the most of it.</summary>
    private static (float Flutter, float Most, bool Lost) Two(Rig a, Rig b, float steep, Way way)
    {
        WinchConfig motor = VehicleTests.Heavy.Winch.Motor;
        var cable = new CableBetween(motor);
        // The second looks back at the first: its x runs the other way.
        float far = 12f * MathF.Cos(steep * MathF.PI / 180f), high = 12f * MathF.Sin(steep * MathF.PI / 180f), before = 0f, last = 0f, earlier = 0f, flutter = 0f, most = 0f;
        float startY = a.Hook.Y + a.Y - b.Hook.Y - b.Y, apartX = far + a.Hook.X + b.Hook.X;
        for (int i = 0; i < 400; i++)
        {
            (float X, float Y) p = a.Hook, q = b.Hook, v = a.HookSpeed, u = b.HookSpeed;
            float x = apartX - b.X - q.X - a.X - p.X, y = high + startY + b.Y + q.Y - a.Y - p.Y, d = MathF.Sqrt(x * x + y * y);
            (x, y) = (x / d, y / d);
            if (i == 0) cable.Hook(d);
            bool known = way == Way.Known, full = way != Way.Pull;
            cable.Step(d, (-u.X - v.X) * x + (u.Y - v.Y) * y, 1f, a.Gives(x, y, known) + b.Gives(x, -y, known), Dt);
            float t = cable.Model.Tension, step = t - before;
            if (i > 50 && step * last < 0f && t > 0f && before > 0f && earlier > 0f) flutter = MathF.Max(flutter, MathF.Min(MathF.Abs(step), MathF.Abs(last)));
            (earlier, before, last) = (before, t, step);
            most = MathF.Max(most, t);
            a.Cable(t * x, t * y, full);
            b.Cable(t * x, -t * y, full); // in its own x
            a.Step();
            b.Step();
        }
        return (flutter, most, float.IsNaN(before) || float.IsNaN(a.Y + b.Y));
    }

    /// <summary>A steady pull at the hook: what the wheels give against nodding, and what the pull asks for, N m; and whether it stands still in the end.</summary>
    private static (float Gives, float Asks, float Front, bool Still) Nod(Func<Rig> make, float pull, float steep, bool full, bool lighter)
    {
        Rig rig = make();
        float a = steep * MathF.PI / 180f, fx = pull * MathF.Cos(a), fy = pull * MathF.Sin(a), gives = 0f, asks = 0f, front = 0f;
        for (int i = 0; i < 6000; i++) // the full trailer nods for a long time
        {
            float grows = MathF.Min(1f, i * 0.005f);
            rig.Cable(fx * grows, fy * grows, full, lighter);
            rig.Step();
            if (i < 5900) continue;
            gives += rig.Nods / 100f;
            asks += ((rig.Y + rig.Hook.Y) * fx - (rig.X + rig.Hook.X) * fy) / 100f;
            front += rig.Front / 100f;
        }
        return (gives, asks, front, MathF.Abs(rig.Vy) + MathF.Abs(rig.Vx) + MathF.Abs(rig.Spin) < 0.005f);
    }

    /// <summary>A trailer whose ring hangs on a hook that stands still, its brakes open, on a road that goes down behind it. What the joint gives up and ahead and what the wheels carry has to hold it: how much nodding is left over, N m; the joint; and how far it goes up and at once down again between steps once the first second is over, N.</summary>
    private static (float Left, float X, float Y, float Flutter, bool Still) Towed(float load, float down, bool lighter)
    {
        Rig rig = Rig.Trailer(load, false);
        rig.Hang(down, lighter);
        float left = 0f, before = 0f, last = 0f, flutter = 0f;
        for (int i = 0; i < 3000; i++)
        {
            rig.Step();
            float step = rig.Joint.X - before;
            if (i > 100 && step * last < 0f) flutter = MathF.Max(flutter, MathF.Min(MathF.Abs(step), MathF.Abs(last)));
            (before, last) = (rig.Joint.X, step);
            if (i < 2900) continue;
            // Round the place on the ground below x = 0. What pulls it back down the road acts at the middle of body and wheels.
            left += (rig.Nods + (rig.X + rig.Hook.X) * rig.Joint.Y - (rig.Y + rig.Hook.Y) * rig.Joint.X + rig.Mass * down * rig.WholeY) / 100f;
        }
        return (left, rig.Joint.X, rig.Joint.Y, flutter, MathF.Abs(rig.Vy) + MathF.Abs(rig.Vx) + MathF.Abs(rig.Spin) < 0.005f);
    }

    /// <summary>docs/technical-debt.md, D61: what a pull asks for where it does not go along the springs.</summary>
    public static void Table()
    {
        Console.WriteLine("load kg | cable up, degrees | pull | what the wheels give against nodding, kN m | what the pull asks for | first axle, kN");
        foreach (float load in new[] { 0f, 4600f })
            foreach (float steep in new[] { -30f, 0f, 30f })
                foreach (var (name, full, lighter) in new[] { ("Unity's own", false, false), ("as until D61", true, true), ("now", true, false) })
                {
                    var n = Nod(() => Rig.Truck(load), 40000f, steep, full, lighter);
                    Console.WriteLine($"{load:0} | {steep:0} | {name} | {n.Gives / 1000f:0.0} | {n.Asks / 1000f:0.0} | {n.Front / 1000f:0.0}");
                }
        Console.WriteLine("trailer on a hook, kg | steep, m/s2 | nodding left over, kN m: until D61 | now | joint ahead, kN | joint up, kN: until D61 | now | flutter, N");
        foreach (float load in new[] { 0f, 4536f })
            foreach (float down in new[] { 0f, 1.7f, 3.4f })
            {
                var (was, now) = (Towed(load, down, true), Towed(load, down, false));
                Console.WriteLine($"{load:0} | {down:0.0} | {was.Left / 1000f:0.00} | {now.Left / 1000f:0.00} | {now.X / 1000f:0.0} | {was.Y / 1000f:0.00} | {now.Y / 1000f:0.00} | {was.Flutter:0} {now.Flutter:0} {was.Still} {now.Still}");
            }
    }

    public static void Run(Action<string, bool, string> check)
    {
        foreach (var (name, make, pull) in new (string, Func<Rig>, float)[] { ("the empty truck", () => Rig.Truck(0f), 40000f), ("the full truck", () => Rig.Truck(4600f), 40000f), ("the empty trailer", () => Rig.Trailer(0f), 15000f), ("the full trailer", () => Rig.Trailer(4536f), 15000f) })
        {
            float worst = 0f, without = 0f;
            bool still = true;
            string line = "";
            foreach (float steep in new[] { -30f, -15f, 15f, 30f })
            {
                var old = Hang(make, pull, steep, false);
                var now = Hang(make, pull, steep, true);
                worst = MathF.Max(worst, MathF.Abs(now.Share - 1f));
                without = MathF.Max(without, old.Share);
                still &= now.Still && old.Still;
                line += $" {steep:0} degrees: {old.Share:0.000} before, {now.Share:0.000} now, first axle {old.Front / 1000f:0.0} and {now.Front / 1000f:0.0} kN;";
            }
            check($"giving tyres: a cable takes off the ground all that it pulls up, and presses down all that it pulls down: {name}", still && worst < 0.01f && without < 0.95f, $"{1f / make().Body.Heavier:0.000} expected without what is added;{line}");
        }
        // D61. What is asked for is worked out from the pull, its place and its direction alone; what the wheels give, from their loads.
        foreach (var (name, make, pull) in new (string, Func<Rig>, float)[] { ("the empty truck", () => Rig.Truck(0f), 40000f), ("the full truck", () => Rig.Truck(4600f), 40000f), ("the empty trailer", () => Rig.Trailer(0f, false), 15000f), ("the full trailer", () => Rig.Trailer(4536f, false), 15000f) })
        {
            float worst = 0f, most = 0f, lever = 0f;
            bool still = true;
            string line = "";
            // Without its small wheel, which would take a share of its own, a trailer tips over when its ring is pulled down.
            foreach (float steep in pull < 40000f ? new[] { 0f, 30f } : new[] { -30f, 0f, 30f })
            {
                var (was, now) = (Nod(make, pull, steep, true, true), Nod(make, pull, steep, true, false));
                (worst, most, lever) = (MathF.Max(worst, MathF.Abs(now.Gives - now.Asks)), MathF.Max(most, MathF.Abs(was.Gives - was.Asks)), MathF.Max(lever, MathF.Abs(now.Asks)));
                still &= was.Still && now.Still;
                line += $" {steep:0} degrees: {was.Gives / 1000f:0.0} before, {now.Gives / 1000f:0.0} now, should be {now.Asks / 1000f:0.0};";
            }
            check($"giving tyres: a cable nods by as much as its pull asks for, also a level one: {name}", still && worst < 0.002f * lever && most > worst * 3f, $"kN m, off by at most {worst / 1000f:0.00} now and {most / 1000f:0.00} before;{line}");
        }
        {
            float worst = 0f, flutter = 0f, least = float.MaxValue;
            bool still = true;
            string line = "";
            foreach (float load in new[] { 0f, 4536f })
                foreach (float down in new[] { 1.7f, 3.4f })
                {
                    var (was, now) = (Towed(load, down, true), Towed(load, down, false));
                    (worst, least, flutter) = (MathF.Max(worst, MathF.Abs(now.Left)), MathF.Min(least, MathF.Abs(was.Left)), MathF.Max(flutter, now.Flutter));
                    still &= now.Still;
                    line += $" {load:0} kg, {now.X / 1000f:0.0} kN ahead: {was.Y / 1000f:0.00} up before, {now.Y / 1000f:0.00} now, {was.Left / 1000f:0.00} and {now.Left / 1000f:0.00} kN m left over;";
                }
            check("giving tyres: a trailer towed up a slope hangs on its hook as it should, and that stays calm one step late", still && worst < 20f && least > 300f && flutter < 100f, $"up and down {flutter:0} N;{line}");
        }
        var worstOf = new float[3];
        var at = new string[3];
        bool lost = false;
        foreach (Way way in new[] { Way.Pull, Way.Full, Way.Known })
            foreach (float steep in new[] { -75f, -60f, -45f, -30f, -15f, 0f, 15f, 30f, 45f, 60f, 75f })
                foreach (int other in new[] { 0, 1, 2 })
                    foreach (float load in new[] { 0f, 4600f })
                    {
                        var r = Two(Rig.Truck(load), other == 0 ? Rig.Trailer(0f) : other == 1 ? Rig.Trailer(4536f) : Rig.Truck(0f), steep, way);
                        lost |= r.Lost;
                        if (r.Flutter > worstOf[(int)way]) (worstOf[(int)way], at[(int)way]) = (r.Flutter, $"{steep:0} degrees, {load:0} kg, to {(other == 0 ? "the empty trailer" : other == 1 ? "the full trailer" : "another truck")}");
                    }
        // The limit is the one of the part recover-trailer.
        check("giving tyres: the cable between two does not flutter with it, up to 75 degrees, because it knows how easily both ends give way", !lost && worstOf[2] < 1500f && worstOf[1] > worstOf[2],
            $"{worstOf[2]:0} N up and down ({at[2]}), {worstOf[1]:0} if it did not know ({at[1]}), {worstOf[0]:0} before");
    }
}
