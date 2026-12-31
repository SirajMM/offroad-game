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
}
