using System;
using Offroad.Core;

/// <summary>
/// Step R1 of the plan for recovery: truck and trailer on one winch cable, docs/plans/winch-moving.md. Seen from above, each is a body that moves and turns, stepped as Unity does it: first the
/// speed, then the place. There is no ground here but where a test says so, so nothing hides a pull that swings up.
/// </summary>
internal static class TwoOnACableTests
{
    private const float Dt = 0.01f;

    private static readonly WinchConfig Motor = VehicleTests.Heavy.Winch.Motor;

    private class Thing
    {
        public float Mass, Inertia, Turn, HookZ; // Turn is 0 along z; the hook lies ahead of the middle of the mass
        public double X, Z, Vx, Vz, Spin;
        private (double X, double Z) Arm => (HookZ * Math.Sin(Turn), HookZ * Math.Cos(Turn));
        public (double X, double Z) Hook { get { var a = Arm; return (X + a.X, Z + a.Z); } }
        public (double X, double Z) HookSpeed { get { var a = Arm; return (Vx + Spin * a.Z, Vz - Spin * a.X); } }
        /// <summary>How easily its hook gives way along this line, 1/kg.</summary>
        public double Gives(double x, double z) { var a = Arm; double lever = a.Z * x - a.X * z; return 1.0 / Mass + lever * lever / Inertia; }
        public void Pull(double fx, double fz) { var a = Arm; Vx += fx / Mass * Dt; Vz += fz / Mass * Dt; Spin += (a.Z * fx - a.X * fz) / Inertia * Dt; }
        public void Move() { X += Vx * Dt; Z += Vz * Dt; Turn += (float)(Spin * Dt); }
        public double Energy => 0.5 * Mass * (Vx * Vx + Vz * Vz) + 0.5 * Inertia * Spin * Spin;
        /// <summary>Round the origin.</summary>
        public double Whirl => Mass * (Z * Vx - X * Vz) + Inertia * Spin;
    }

    /// <summary>Of its boxes, filled evenly with its weight, as Unity works it out, round the middle of its mass.</summary>
    private static float Inertia(BoxSpec[] boxes, float mass, float middle)
    {
        float volume = 0f, sum = 0f;
        foreach (BoxSpec b in boxes)
        {
            float v = b.Size.X * b.Size.Y * b.Size.Z, away = b.Centre.Z - middle;
            volume += v;
            sum += v * ((b.Size.X * b.Size.X + b.Size.Z * b.Size.Z) / 12f + away * away);
        }
        return mass * sum / volume;
    }

    private static Thing Truck(float load, float turn)
    {
        VehicleSpec s = VehicleTests.Heavy;
        float mass = s.KerbMass + load;
        return new Thing { Mass = mass, Inertia = Inertia(s.Boxes, mass, s.CentreOfMass.Z), HookZ = s.Winch.Fairlead.Z - s.CentreOfMass.Z, Turn = turn * MathF.PI / 180f };
    }

    private static Thing Trailer(float load, float turn)
    {
        TrailerSpec s = TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
        float mass = s.KerbMass + load;
        return new Thing { Mass = mass, Inertia = Inertia(s.Boxes, mass, s.CentreOfMass.Z), HookZ = s.Eye.Z - s.CentreOfMass.Z, Turn = (180f + turn) * MathF.PI / 180f, Z = 25.0 };
    }

    private enum Way { Today, Even, Between }

    private struct Ride
    {
        /// <summary>How far the pull of a tight cable goes up and at once down again, or the other way, from one step to the next, N. Largest after the first second. A loose cable that is caught does not count, nor the moment in which the drum is stopped.</summary>
        public float Flutter;
        /// <summary>Times a tight cable was loose for less than 0.05 s and caught again: the pull threw them at each other.</summary>
        public int Bounces;
        public float Most, Last, Speed;
        /// <summary>Energy that came from nowhere, J; how far the middle of both moved, m; and what turning came from nowhere, as a share of what a body has.</summary>
        public double Gift, Drift, Whirl;
        public double Lightest;
    }

    /// <param name="back">Pulls both apart at the middle of their masses, N: what a slope or mud asks for, without any damping of its own.</param>
    /// <param name="way">Today's winch, the same with motor and pull worked out together, or the cable between two.</param>
    /// <param name="holds">s after which the drum stands still and only holds.</param>
    private static Ride Pull(Thing truck, Thing trailer, float back, Way way, float seconds = 4f, float holds = 99f)
    {
        var between = new CableBetween(Motor);
        var plain = new WinchModel(Motor) { Even = way == Way.Even };
        bool cured = way == Way.Between;
        WinchModel winch = cured ? between.Model : plain;
        var ride = new Ride { Lightest = 1e9 };
        double drum = 0.0, given = 0.0, whole = truck.Mass + trailer.Mass, middleX = (truck.Mass * truck.X + trailer.Mass * trailer.X) / whole, middleZ = (truck.Mass * truck.Z + trailer.Mass * trailer.Z) / whole, turned = 0.0, whirl = truck.Whirl + trailer.Whirl;
        float before = 0f, last = 0f, earlier = 0f;
        int loose = 99;
        for (int i = 0; i < seconds / Dt; i++)
        {
            (double X, double Z) a = truck.Hook, b = trailer.Hook, va = truck.HookSpeed, vb = trailer.HookSpeed;
            double dx = b.X - a.X, dz = b.Z - a.Z, far = Math.Sqrt(dx * dx + dz * dz);
            (dx, dz) = (dx / far, dz / far);
            if (i == 0) winch.Hook((float)far);
            double gives = truck.Gives(dx, dz) + trailer.Gives(dx, dz);
            ride.Lightest = Math.Min(ride.Lightest, 1.0 / gives);
            float apart = (float)((vb.X - va.X) * dx + (vb.Z - va.Z) * dz);
            float reel = i * Dt < holds ? 1f : 0f;
            if (cured) between.Step((float)far, apart, reel, (float)gives, Dt); else plain.Step((float)far, apart, reel, Dt);
            float t = winch.Tension, step = t - before;
            bool judged = i > 100 && Math.Abs(i * Dt - holds) > 0.1;
            if (judged && t > 0f && loose > 0 && loose <= 5) ride.Bounces++;
            loose = t > 0f ? 0 : loose + 1;
            if (judged && step * last < 0f && t > 0f && before > 0f && earlier > 0f) ride.Flutter = MathF.Max(ride.Flutter, MathF.Min(MathF.Abs(step), MathF.Abs(last)));
            (earlier, before, last) = (before, t, step);
            ride.Most = MathF.Max(ride.Most, t);
            truck.Pull(t * dx, t * dz);
            trailer.Pull(-t * dx, -t * dz);
            // Pulled apart along the line between their middles: equal and opposite as well, so it moves and turns the two together as little as the cable may.
            double mx = trailer.X - truck.X, mz = trailer.Z - truck.Z, m = Math.Sqrt(mx * mx + mz * mz);
            (mx, mz) = (mx / m, mz / m);
            truck.Vx -= back * mx / truck.Mass * Dt; truck.Vz -= back * mz / truck.Mass * Dt;
            trailer.Vx += back * mx / trailer.Mass * Dt; trailer.Vz += back * mz / trailer.Mass * Dt;
            truck.Move();
            trailer.Move();
            given += back * ((trailer.Vx - truck.Vx) * mx + (trailer.Vz - truck.Vz) * mz) * Dt;
            drum -= t * winch.LineRate * Dt;
            ride.Gift = Math.Max(ride.Gift, truck.Energy + trailer.Energy - drum - given);
            turned = Math.Max(turned, Math.Abs(truck.Whirl + trailer.Whirl - whirl));
        }
        double endX = (truck.Mass * truck.X + trailer.Mass * trailer.X) / whole - middleX, endZ = (truck.Mass * truck.Z + trailer.Mass * trailer.Z) / whole - middleZ;
        ride.Drift = Math.Sqrt(endX * endX + endZ * endZ);
        ride.Whirl = turned / (truck.Mass * 25.0);
        ride.Last = before;
        ride.Speed = -winch.LineRate;
        return ride;
    }

    public static void Run(Action<string, bool, string> check)
    {
        var flutter = new float[3];
        var bounces = new int[3];
        var worst = new string[3];
        double gift = 0.0, drift = 0.0, whirl = 0.0, lightest = 1e9;
        foreach (float load in new[] { 0f, 4536f })
        foreach (float bed in new[] { 0f, 2900f })
        foreach (float across in new[] { 0f, 30f, 60f, 90f })
        foreach (float aside in new[] { 0f, 75f })
        foreach (float back in new[] { 0f, 20000f, 60000f })
        foreach (float holds in new[] { 1.5f, 99f })
        foreach (Way way in new[] { Way.Today, Way.Even, Way.Between })
        {
            Ride ride = Pull(Truck(bed, aside), Trailer(load, across), back, way, 4f, holds);
            int k = (int)way;
            bounces[k] += ride.Bounces;
            if (ride.Flutter > flutter[k]) (flutter[k], worst[k]) = (ride.Flutter, $"trailer {(load > 0f ? 9.1f : 4.6f):0.0} t {across:0} degrees from its drawbar, truck {(bed > 0f ? 12.4f : 9.5f):0.0} t {aside:0} degrees, {back / 1000f:0} kN, {(holds < 9f ? "held" : "reeling")}");
            if (way != Way.Between) continue;
            gift = Math.Max(gift, ride.Gift);
            drift = Math.Max(drift, ride.Drift);
            whirl = Math.Max(whirl, ride.Whirl);
            lightest = Math.Min(lightest, ride.Lightest);
        }
        string Told(Way way) => $"{flutter[(int)way]:0} N, {bounces[(int)way]} bounces ({worst[(int)way]})";
        check("two on a cable: the pull does not swing up and nothing bounces, empty or loaded, straight or from the side", flutter[2] < 1000f && bounces[2] == 0, Told(Way.Between) + $"; the lightest pair gives way like {lightest:0} kg");
        check("two on a cable: the winch of the trees would, so this test can see it", flutter[0] > 5000f && flutter[1] > 2f * flutter[2], $"today {Told(Way.Today)}; motor and pull together {Told(Way.Even)}");
        check("two on a cable: the middle of both stays where it is, and they do not begin to turn together", drift < 1e-6 && whirl < 1e-6, $"{drift * 1e6:0.000} micrometres after 4 s; {whirl:0.0e+0}");
        check("two on a cable: they never have more energy than the drum gave", gift < 1.0, $"at most {gift:0.000} J more");

        // A steady pull: as fast as the motor's own curve says, and as strong as asked.
        foreach (float load in new[] { 0f, 4536f })
        {
            Ride steady = Pull(Truck(0f, 0f), Trailer(load, 0f), 40000f, Way.Between, 8f);
            float curve = Motor.LineSpeed * (1f - 40000f / Motor.MaxPull);
            check($"two on a cable: a steady 40 kN {(load > 0f ? "loaded" : "empty")} is 40 kN, at the speed of the motor's curve", MathF.Abs(steady.Last / 40000f - 1f) < 0.01f && MathF.Abs(steady.Speed / curve - 1f) < 0.01f, $"{steady.Last / 1000f:0.00} kN, {steady.Speed:0.000} m/s, by the curve {curve:0.000}");
        }

        Holds(check);
        Brakes(check);
    }

    /// <summary>The real tyres of both: the truck level with its brakes on, the trailer on a slope, with its brakes on until the cable is tight, as in the game.</summary>
    private static void Holds(Action<string, bool, string> check)
    {
        foreach ((string name, Surface under, float slope, float load) in new[] { ("gravel", On.Gravel, 20f, 0f), ("gravel", On.Gravel, 30f, 4536f), ("ice", On.Ice, 20f, 0f), ("ice", On.Ice, 2f, 0f), ("mud", On.Mud, 15f, 0f), ("gravel", On.Gravel, 0f, 0f), ("gravel", On.Gravel, 3f, 0f), ("gravel", On.Gravel, 5f, 0f), ("gravel", On.Gravel, 10f, 4536f), ("mud", On.Mud, 35f, 4536f) })
        {
            VehicleSpec v = VehicleTests.Heavy;
            TrailerSpec t = TrailerSpec.Cargo(v.Tyre);
            var drivetrain = new Powertrain(v.Powertrain.Copy(), v.Tyre, Array.ConvertAll(v.Axles, a => a.Drive));
            var own = new Wheel[6];
            var its = new Wheel[4];
            for (int i = 0; i < 6; i++) own[i] = new Wheel { Surface = under, Grounded = true, Load = v.KerbMass * Mathx.Gravity / 6f };
            float mass = t.KerbMass + load, steep = slope * MathF.PI / 180f, weight = mass * Mathx.Gravity * MathF.Sin(steep);
            for (int i = 0; i < 4; i++) its[i] = new Wheel { Surface = On.Gravel, Grounded = true, Load = mass * Mathx.Gravity * MathF.Cos(steep) / 4f };
            var cable = new CableBetween(Motor);
            float far = 25f, x = 0f, z = far, vx = 0f, vz = 0f, moved = 0f, holds = 0f, longest = 0f, brake = 1f;
            cable.Hook(far);
            // Reeled in for 8 s, held for 1, let down for 4 and held for 2.
            float after = 0f, top = 0f, catches = 0f, speed = 0f;
            int slack = 0, caught = 0;
            bool loose = false;
            for (int i = 0; i < 1500; i++)
            {
                float reel = i < 800 ? 1f : i >= 900 && i < 1300 ? -1f : 0f;
                if (i == 800) (after, speed, top) = (x, vx, z);
                if (i == 900) (after, top) = (x, z);
                foreach (Wheel w in own) w.VelLong = vx;
                foreach (Wheel w in its) w.VelLong = vz;
                drivetrain.Step(own, cable.Assist(default, reel), vx, Dt);
                brake = Mathx.MoveTowards(brake, cable.Holds ? 0f : 1f, Dt / t.BrakeDelay);
                FreeWheels.Step(t.Tyre, its, brake * t.BrakeTorque, Dt, 4);
                cable.Step(z - x, vz - vx, reel, 1f / v.KerbMass + 1f / mass, Dt);
                float pull = cable.Model.Tension, back = weight, front = 0f;
                foreach (Wheel w in own) front += w.ForceLong;
                foreach (Wheel w in its) back += w.ForceLong;
                vx += (pull + front) / v.KerbMass * Dt;
                vz += (back - pull) / mass * Dt; // away from the truck is down the slope here
                x += vx * Dt;
                z += vz * Dt;
                holds = MathF.Max(holds, -front);
                if (i < 800) longest = MathF.Max(longest, pull);
                else if (i >= 900) catches = MathF.Max(catches, pull);
                if (i >= 900 && i < 1300 && pull <= 0f) slack++;
                if (i >= 900 && loose && pull > 0f) caught++;
                loose = pull <= 0f;
            }
            moved = x;
            // Wheels that slide keep back less than wheels that hold. Between the two the first jerk decides, so no case lies there.
            float grip = under.Grip * v.KerbMass * Mathx.Gravity, asks = weight + On.Gravel.RollingResistance * mass * Mathx.Gravity * MathF.Cos(steep);
            bool slides = asks > grip, clear = slides || asks < grip * under.SlideRatio;
            check($"two on a cable: on {name}, the trailer {mass / 1000f:0.0} t on {slope:0} degrees, the pulling truck {(slides ? "slides" : "holds")} as the calculation says", clear && (slides ? moved > 2f && speed > 0.5f : moved < 1f && speed < 0.02f && top < far - 2f),
                $"slope and rolling ask for {asks / 1000f:0.0} kN, grip {grip / 1000f:0.0} kN; truck moved {moved:0.00} m and goes {speed:0.00} m/s, trailer came {far - top:0.00} m, pull at most {longest / 1000f:0} kN");
            if (slides || slope > 0f && slope < 3f) continue;
            string down = $"{z - top:0.00} m in 4 s, then {vz:0.000} m/s; truck moved {x - after:0.00} m; caught {caught} times with up to {catches / 1000f:0} kN, loose for {slack / 100f:0.00} s";
            // Pulled up a gentle slope it rolls to rest above a loose cable. It follows the drum from there too, only later.
            if (slope == 0f) check("two on a cable: on level ground nothing rolls, and the drum waits instead of letting all of the cable out", MathF.Abs(z - top) < 0.05f && cable.Model.Length - (z - x) < 0.35f, $"{down}; {cable.Model.Length - (z - x):0.00} m loose");
            else if (slope < 6f) check($"two on a cable: and is let down {slope:0} degrees again, 4.6 t, with the drum waiting for it", z - top > 2f && z - top < 4.5f && MathF.Abs(vz) < 0.02f && MathF.Abs(x - after) < 0.2f, down);
            else check($"two on a cable: and is let down {slope:0} degrees again as fast as the drum turns, {mass / 1000f:0.0} t, on {name}", z - top > 3f && z - top < 4.5f && MathF.Abs(vz) < 0.02f && MathF.Abs(x - after) < 0.2f && caught <= 1, down);
        }
    }

    /// <summary>When the brakes of the trailer are let go: as the game has it, only on a tight cable or while the drum lets out, and on any cable that is nearly tight while the drum turns.</summary>
    private enum Rule { Game, Tight, Turning }

    private struct Wound
    {
        public float First, Later, Before, Loosest, Slack; // N in the first second of pull and after it; m the trailer rolled before the cable was tight; m the cable hung loose after that, and at the end
        public int Closed, Early, Idle; // steps with the brakes wanted after the cable was tight once; with them let go before it was; and let go on a loose cable that is all wound in
        public bool Shut;  // they are wanted at the end
        public float Fastest; // m/s towards the winch
        public float Drum, Behind, Own; // m/s the drum turned at most, and once it had caught up with a trailer slower than itself; N of pull in a step that took up loose cable
    }

    /// <summary>The truck stands on its brakes, the trailer is on a slope away from it, on its wheels and its small wheel. The drum winds in for so long and then stands.</summary>
    /// <param name="hangs">m of loose cable at the start.</param>
    private static Wound Wind(float slope, float load, float hangs, float winds, float seconds, Rule rule)
    {
        VehicleSpec v = VehicleTests.Heavy;
        TrailerSpec t = TrailerSpec.Cargo(v.Tyre);
        float mass = t.KerbMass + load, steep = slope * MathF.PI / 180f, weight = mass * Mathx.Gravity * MathF.Sin(steep);
        // The small wheel carries its share, and takes 4 % of that on gravel: JockeyWheel.Resists.
        float front = mass * Mathx.Gravity * MathF.Cos(steep) * t.CentreOfMass.Z / t.Leg.Centre.Z, small = 0.04f * front;
        var its = new Wheel[4];
        for (int i = 0; i < 4; i++) its[i] = new Wheel { Surface = On.Gravel, Grounded = true, Load = (mass * Mathx.Gravity * MathF.Cos(steep) - front) / 4f };
        var cable = new CableBetween(Motor);
        float z = 25f, vz = 0f, brake = 1f;
        // First it comes to rest on its brakes: the tyres give way a little.
        for (int i = 0; i < 200; i++)
        {
            float back = weight;
            foreach (Wheel w in its) w.VelLong = vz;
            FreeWheels.Step(t.Tyre, its, t.BrakeTorque, Dt, 4);
            foreach (Wheel w in its) back += w.ForceLong;
            vz = Mathx.MoveTowards(vz + back / mass * Dt, 0f, small / mass * Dt);
            z += vz * Dt;
        }
        float stood = z;
        cable.Hook(z + hangs - 0.3f); // the winch itself starts with 30 cm
        var told = new Wound();
        int tight = -1;
        for (int i = 0; i < seconds / Dt; i++)
        {
            float reel = i * Dt < winds ? 1f : 0f;
            float slack = cable.Model.Length - z;
            bool open = rule == Rule.Game ? cable.Holds : cable.Model.Tension > 0f || rule == Rule.Turning && i > 0 && reel != 0f && slack < 0.35f;
            if (tight >= 0 && !open && i * Dt < winds) told.Closed++;
            if (tight < 0 && open) told.Early++;
            if (open && cable.Model.Tension <= 0f && cable.Model.Length <= Motor.MinLength) told.Idle++;
            told.Shut = !open;
            foreach (Wheel w in its) w.VelLong = vz;
            brake = Mathx.MoveTowards(brake, open ? 0f : 1f, Dt / t.BrakeDelay);
            FreeWheels.Step(t.Tyre, its, brake * t.BrakeTorque, Dt, 4);
            cable.Step(z, vz, reel, 1f / mass, Dt);
            float pull = cable.Model.Tension, back = weight;
            if (reel > 0f)
            {
                told.Drum = MathF.Max(told.Drum, -cable.Model.LineRate);
                if (slack > 1e-5f) told.Own = MathF.Max(told.Own, pull);
                if (tight >= 0 && slack < 1e-3f && vz < 0f && vz > -0.9f * Motor.LineSpeed) told.Behind = MathF.Max(told.Behind, -cable.Model.LineRate);
            }
            foreach (Wheel w in its) back += w.ForceLong;
            vz += (back - pull) / mass * Dt;
            vz = Mathx.MoveTowards(vz, 0f, small / mass * Dt);
            z += vz * Dt;
            told.Fastest = MathF.Max(told.Fastest, -vz);
            if (tight < 0 && pull > 0f) tight = i;
            if (tight < 0) told.Before = MathF.Max(told.Before, MathF.Abs(z - stood));
            else if (i < tight + 100) told.First = MathF.Max(told.First, pull);
            else
            {
                told.Later = MathF.Max(told.Later, pull);
                if (i * Dt < winds) told.Loosest = MathF.Max(told.Loosest, cable.Model.Length - z);
            }
            told.Slack = cable.Model.Length - z;
        }
        return told;
    }

    private static void Brakes(Action<string, bool, string> check)
    {
        foreach (float load in new[] { 0f, 4536f })
        {
            string what = load > 0f ? "loaded" : "empty";
            Wound now = Wind(0f, load, 0.3f, 10f, 10f, Rule.Game), old = Wind(0f, load, 0.3f, 10f, 10f, Rule.Tight);
            check($"two on a cable: wound in on the flat, the {what} trailer is not braked again and not torn off again", now.Closed == 0 && now.Later < 12000f, $"brakes wanted in {now.Closed} steps; first pull {now.First / 1000f:0} kN, later at most {now.Later / 1000f:0.0}; at most {now.Loosest * 100f:0.0} cm loose");
            check($"two on a cable: with brakes that open on a tight cable only it would be, {what}, so this test can see it", old.Closed > 50 && old.Later > 1.5f * now.Later, $"{old.Closed} steps, later up to {old.Later / 1000f:0} kN");
        }
        foreach (float slope in new[] { 12f, 20f })
        {
            Wound now = Wind(slope, 0f, 0.3f, 4f, 4f, Rule.Game), first = Wind(slope, 0f, 0.3f, 4f, 4f, Rule.Turning);
            check($"two on a cable: on {slope:0} degrees with 30 cm loose the brakes stay on until the cable is tight, and the trailer does not roll", now.Early == 0 && now.Before < 0.005f && now.First > 0f, $"let go {now.Early} steps too early; {now.Before * 100f:0.0} cm; pull up to {now.First / 1000f:0} kN");
            check($"two on a cable: if winding in opened the brakes they would not, on {slope:0} degrees, so this test can see it", first.Early > 5, $"{first.Early} steps too early; {first.Before * 100f:0.0} cm; pull up to {first.First / 1000f:0} kN");
        }
        foreach (float slope in new[] { 0f, -2f, -5f })
        {
            Wound follows = Wind(slope, 0f, 0.3f, 10f, 10f, Rule.Game);
            check($"two on a cable: taking up loose cable the drum does not pull, and following the hook it is no faster than without load, {MathF.Abs(slope):0} degrees down", follows.Own == 0f && follows.Behind > 0f && follows.Behind <= Motor.LineSpeed + 0.001f && follows.Drum <= Motor.SlackSpeed + 0.001f,
                $"{follows.Own:0} N; {follows.Behind:0.00} m/s, empty {Motor.LineSpeed:0.0}; at most {follows.Drum:0.00}, for loose cable {Motor.SlackSpeed:0.0}");
        }
        foreach (float slope in new[] { -5f, -12f })
        {
            Wound down = Wind(slope, 0f, 0.3f, 8f, 8f, Rule.Game), runs = Wind(slope, 0f, 0.3f, 8f, 8f, Rule.Turning);
            check($"two on a cable: rolling down {-slope:0} degrees towards the winch it is braked and does not run away", down.Fastest < 2f * Motor.LineSpeed, $"at most {down.Fastest:0.0} m/s, the empty drum {Motor.LineSpeed:0.0}; caught with up to {down.Later / 1000f:0} kN");
            check($"two on a cable: with brakes that only a loose cable closes it would, down {-slope:0} degrees, so this test can see it", runs.Fastest > 2f * Motor.LineSpeed, $"{runs.Fastest:0.0} m/s");
        }
        Wound near = Wind(0f, 4536f, 0.3f, 40f, 40f, Rule.Game);
        check("two on a cable: all wound in the brakes close, with the button still pressed", near.Shut && near.Idle == 0 && near.Slack > 0f, $"brakes wanted {near.Shut}, let go for {near.Idle} steps on the loose cable, {near.Slack * 100f:0.0} cm loose");
        Wound stood = Wind(0f, 0f, 0.3f, 3.5f, 6f, Rule.Game);
        check("two on a cable: when the drum stands and the cable is loose the brakes close", stood.Shut && stood.Slack > 0f, $"{stood.Slack * 100f:0.0} cm loose, brakes wanted {stood.Shut}");
    }
}
