using System;
using System.Linq;
using Offroad.Core;

/// <summary>
/// D58: on tyres that give way the winch cable pulls at a body that Unity moves as heavier than what its springs carry. Does a cable that pulls up or down take as much off the wheels, or press as much on them, as it pulls?
/// Seen from the side, without Unity: a body that goes forward, up and nods, on wheels with a weight of their own, held on firm ground by its brakes. Stepped as Unity does it: first the speed, then the place.
/// </summary>
internal static class GivingCableTests
{
    private const float Dt = 0.01f, G = Mathx.Gravity;

    /// <summary>What a body gets of the cable: the pull alone; what is missing along its springs as well; and with the cable knowing it.</summary>
    private enum Way { Pull, Full, Known }

    private readonly struct Level : IGround { public float Height(float x, float z) => 0f; }

    internal class Rig
    {
        public readonly float Mass, Heavier, HookX, HookY;
        /// <summary>What the wheels carry, and what the small wheel under the drawbar does, N.</summary>
        public float Wheels, Small;
        public float X, Y, Nod, Vx, Vy, Spin;

        private readonly float _inertia, _middleX, _middleY, _mountY, _sprung, _rate, _footX, _footY;
        private readonly float[] _axles, _spring, _stop, _hubX, _held, _load;
        private readonly bool _small;
        private readonly SuspensionConfig _s;
        private readonly TyreConfig _tyre;
        private readonly GivingWheel[] _given;
        private readonly TyreContact _contact;
        private float _fx, _fy, _turn;

        /// <summary>s; and how many times as stiff as it is the tyre is.</summary>
        public float Dt = GivingCableTests.Dt, Stiffer = 1f;
        /// <summary>The wheels hear that it nods, D62. Off, they are as before.</summary>
        public bool Hears = true;

        private Rig(float mass, float design, float atX, float atY, float[] axles, float mountY, Point3 hook, SuspensionConfig s, TyreConfig tyre, float length, BoxSpec leg)
        {
            int n = axles.Length * 2;
            (Mass, _axles, _mountY, _s, _tyre, _sprung) = (mass, axles, mountY, s, tyre, design / n);
            float body = mass - n * TyreGive.WheelMass;
            Heavier = TyreGive.WithoutWheels(mass, n);
            _rate = TyreGive.TreadRate(tyre, _sprung);
            _contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
            float pressed = body / n * G / SuspensionModel.SpringRate(s, _sprung);
            _middleX = (atX * mass - 2f * TyreGive.WheelMass * axles.Sum()) / body;
            _middleY = (atY * mass - n * TyreGive.WheelMass * (mountY - s.Travel + pressed)) / body;
            _inertia = mass * (length * length + 1.8f * 1.8f) / 12f;
            (HookX, HookY) = (hook.Z - _middleX, hook.Y - _middleY);
            _small = leg != null;
            if (_small) (_footX, _footY) = (leg.Centre.Z - _middleX, leg.Centre.Y - 0.5f * leg.Size.Y - _middleY);
            (_spring, _stop, _hubX, _held, _load) = (new float[axles.Length], new float[axles.Length], new float[axles.Length], new float[axles.Length], new float[axles.Length]);
            _given = axles.Select(_ => new GivingWheel()).ToArray();
            foreach (GivingWheel g in _given) g.Place(pressed, 0f);
            Y = tyre.Radius + s.Travel - pressed - mountY + _middleY - 0.02f;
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
        public (float X, float Y) Hook => Out(HookX, HookY);
        public (float X, float Y) HookSpeed { get { var h = Hook; return (Vx - Spin * h.Y, Vy + Spin * h.X); } }

        private void Push(float fx, float fy, float x, float y) { _fx += fx; _fy += fy; _turn += x * fy - y * fx; }

        /// <summary>The cable, as Winch.PullAt does it.</summary>
        public void Cable(float fx, float fy, bool full)
        {
            var h = Hook;
            Push(fx, fy, h.X, h.Y);
            if (!full) return;
            float more = GivingHook.Missing(fx * Up.X + fy * Up.Y, Heavier);
            Push(Up.X * more, Up.Y * more, h.X, h.Y);
        }

        /// <summary>As Winch.Gives does it, 1/kg.</summary>
        public float Gives(float x, float y, bool known)
        {
            var h = Hook;
            float turn = h.X * y - h.Y * x, lift = h.X * Up.Y - h.Y * Up.X, part = x * Up.X + y * Up.Y, gives = 1f / Mass + turn * turn / _inertia;
            return known ? GivingHook.Gives(gives, part, part / Mass + turn * lift / _inertia, Heavier) : gives;
        }

        public void Step()
        {
            (float X, float Y) up = Up;
            Wheels = 0f;
            for (int a = 0; a < _axles.Length; a++)
            {
                GivingWheel g = _given[a];
                var mount = Out(_axles[a] - _middleX, _mountY - _middleY);
                var middle = Out(_axles[a] - _middleX, _mountY - _middleY - _s.Travel + g.Compression);
                if (Hears) g.Turn(TyreGive.Turned(new Point3(Vx - Spin * middle.Y, Vy + Spin * middle.X, 0f), new Point3(0f, 0f, Spin), new Point3(up.X, up.Y, 0f), Dt));
                _stop[a] = g.Move((Vx - Spin * mount.Y) * up.X + (Vy + Spin * mount.X) * up.Y, _s.Travel * 1.3f, Dt);
                var hub = Out(_axles[a] - _middleX, _mountY - _middleY - _s.Travel + g.Compression);
                _hubX[a] = X + hub.X;
                TyreTouch touch = Y + hub.Y > 3f ? default : _contact.Find(new Level(), new WheelPose { Y = Y + hub.Y, HeadX = 0f, HeadZ = 1f });
                float vy = Vy + Spin * hub.X + up.Y * g.Pressing, load = TyreGive.Push(_rate * Stiffer, touch.Volume, -vy);
                _load[a] = load;
                Wheels += 2f * load;
                // The brakes hold it in its place, as far as firm ground can. The stiffness is that of this test: where it stands does not matter.
                float grip = Math.Clamp(-300000f * (_hubX[a] - _held[a]) - 20000f * (Vx - Spin * (hub.Y - _tyre.Radius)), -0.8f * load, 0.8f * load);
                _spring[a] = SuspensionModel.Force(_s, _sprung, g.Compression, g.Pressing);
                g.Drive(load * up.Y + grip * up.X, ref _spring[a], SuspensionModel.DamperRate(_s, _sprung, g.Pressing), up.Y, Dt);
                // As TruckController.Shared: what goes across the springs at the ground, less what the wheel keeps, at its hub.
                float across = 2f * (grip * up.Y - load * up.X) * Heavier, along = 2f * (_spring[a] - _stop[a]) * Heavier, keeps = across * (1f / Heavier - 1f);
                Push(up.Y * across, -up.X * across, hub.X, -Y);
                Push(up.X * along, up.Y * along, hub.X, hub.Y);
                Push(up.Y * keeps, -up.X * keeps, hub.X, hub.Y);
            }
            Small = 0f;
            if (_small)
            {
                var foot = Out(_footX, _footY);
                float low = -(Y + foot.Y);
                if (low > 0f) Small = MathF.Max(0f, 2e6f * low - 60000f * (Vy + Spin * foot.X));
                Push(0f, Small, foot.X, foot.Y); // a part of Unity's body: it holds up all of that, see JockeyWheel.Heavier
                Small /= Heavier;
            }
            Vx += _fx / Mass * Dt;
            Vy += (_fy / Mass - G) * Dt;
            Spin += _turn / _inertia * Dt;
            X += Vx * Dt;
            Y += Vy * Dt;
            Nod += Spin * Dt;
            _fx = _fy = _turn = 0f;
        }

        /// <summary>What nods the truck, N m round the place on the ground below its middle: what its wheels carry in front and behind, against its weight where it lies.</summary>
        public float Nods
        {
            get
            {
                float sum = 0f, lies = (Mass - 2f * _axles.Length * TyreGive.WheelMass) * X;
                for (int a = 0; a < _axles.Length; a++) { sum += 2f * _load[a] * _hubX[a]; lies += 2f * TyreGive.WheelMass * _hubX[a]; }
                return sum - lies * G;
            }
        }

        /// <summary>Where the middle of body and wheels is, times the mass, kg m: for what goes along the springs the wheels count where they are, for the rest in the middle of the body, as Unity moves them.</summary>
        public (float X, float Y) Middle
        {
            get
            {
                float pressed = 0f;
                foreach (GivingWheel g in _given) pressed += 2f * TyreGive.WheelMass * g.Compression;
                return (X * Mass + Up.X * pressed, Y * Mass + Up.Y * pressed);
            }
        }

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

    /// <summary>docs/technical-debt.md, D61: what a pull asks for where it does not go along the springs.</summary>
    public static void Table()
    {
        Console.WriteLine("load kg | cable up, degrees | pull | what the wheels give against nodding, kN m | what the pull asks for | first axle, kN");
        foreach (float load in new[] { 0f, 4600f })
            foreach (float steep in new[] { -30f, 0f, 30f })
                foreach (bool full in new[] { false, true })
                {
                    Rig rig = Rig.Truck(load);
                    float a = steep * MathF.PI / 180f, fx = 40000f * MathF.Cos(a), fy = 40000f * MathF.Sin(a);
                    for (int i = 0; i < 1500; i++)
                    {
                        float grows = MathF.Min(1f, i * 0.005f);
                        rig.Cable(fx * grows, fy * grows, full);
                        rig.Step();
                    }
                    Console.WriteLine($"{load:0} | {steep:0} | {(full ? "in full along the springs" : "as it was")} | {rig.Nods / 1000f:0.0} | {((rig.Y + rig.Hook.Y) * fx - (rig.X + rig.Hook.X) * fy) / 1000f:0.0} | {rig.Front / 1000f:0.0}");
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
            check($"giving tyres: a cable takes off the ground all that it pulls up, and presses down all that it pulls down: {name}", still && worst < 0.01f && without < 0.95f, $"{1f / make().Heavier:0.000} expected without what is added;{line}");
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
