using System;
using Offroad.Core;

/// <summary>
/// Milestone A6, switched off in the game: does a tyre that gives way feel the ground right, does it stand still on edges, does its force jump, does it make
/// energy? One wheel carries a sixth of the loaded truck, held by the tread of the game, 100 times a second, with the same order of steps as the game.
/// </summary>
internal static partial class Program
{
    private readonly struct Shape : IGround
    {
        private readonly Func<float, float, float> _height;
        public Shape(Func<float, float, float> height) => _height = height;
        public float Height(float x, float z) => _height(x, z);
    }

    private class OneWheel
    {
        public static readonly VehicleSpec Truck = VehicleTests.Heavy;
        public static readonly float Share = Truck.DesignMass / 6f, Usual = Share * Mathx.Gravity;
        public static float Rate = TyreGive.TreadRate(Truck.Tyre, Share);
        public static readonly SuspensionConfig Spring = SuspensionPreset.All[0].Suspension;
        private readonly TyreContact _contact = new TyreContact(Truck.Tyre.Radius, Truck.Tyre.Width, 5, 9);
        public readonly GivingWheel Given = new GivingWheel();
        public readonly Wheel Tread = new Wheel { Grounded = true, Surface = On.Rock };
        public readonly Shape Ground;
        public float X, Y, Z, VX, VY, VZ; // the body; Y is where the hub hangs free
        public bool Free;                 // no tread and no dampers: nothing may take or give energy
        public float Force, SlopeLong, SlopeLat, Stop;
        public float Lost;                // J, taken by the ends of the travel
        public TyreTouch Now;

        public OneWheel(Func<float, float, float> ground, float x, float z)
        {
            Ground = new Shape(ground);
            X = x;
            Z = z;
        }

        public float Hub => Y + Given.Compression;
        public TyreTouch Look() => _contact.Find(Ground, new WheelPose { X = X, Y = Hub, Z = Z, HeadZ = 1f });

        /// <summary>Puts it down near balance, still.</summary>
        public OneWheel Stand(float hub)
        {
            float pressed = (Share - TyreGive.WheelMass) * Mathx.Gravity / SuspensionModel.SpringRate(Spring, Share);
            Given.Place(pressed, 0f);
            Y = hub - pressed;
            for (int i = 0; i < 3; i++) Y += Look().Lift;
            Y -= TyreGive.AtLoad;
            return this;
        }

        public void Step(float dt)
        {
            float speed = Given.Speed;
            Stop = Given.Move(VY, Spring.Travel * 1.3f, dt);
            if (Stop != 0f) Lost += 0.5f * TyreGive.WheelMass * (VY - speed) * (VY - speed) * (1f - TyreGive.WheelMass / (Share - TyreGive.WheelMass)); // both go on together after it
            TyreTouch t = Now = Look();
            (SlopeLong, SlopeLat) = (t.SlopeLong, t.SlopeLat);
            float closing = SlopeLong * VZ + SlopeLat * VX - Given.Speed;
            Force = Free ? Rate * t.Volume : TyreGive.Push(Rate, t.Volume, closing);
            float spring = Free ? SuspensionModel.SpringRate(Spring, Share) * Given.Compression : SuspensionModel.Force(Spring, Share, Given.Compression, Given.Pressing);
            float up = Force, pushX = -Force * SlopeLat, pushZ = -Force * SlopeLong;
            Tread.Grounded = Force > 0f;
            if (!Free)
            {
                float along = 1f / MathF.Sqrt(1f + SlopeLong * SlopeLong), across = 1f / MathF.Sqrt(1f + SlopeLat * SlopeLat);
                Tread.Load = Force * MathF.Sqrt(1f + SlopeLong * SlopeLong + SlopeLat * SlopeLat);
                Tread.VelLong = (VZ + Given.Speed * SlopeLong) * along;
                Tread.VelLat = (VX + Given.Speed * SlopeLat) * across;
                float forward = 0f, side = 0f;
                for (int i = 0; i < 4; i++) { TyreModel.Step(Truck.Tyre, Tread, dt / 4f); forward += Tread.StepLong / 4f; side += Tread.StepLat / 4f; }
                pushZ += forward * along;
                pushX += side * across;
                up += forward * along * SlopeLong + side * across * SlopeLat;
                pushX += TyreGive.Side(t.WallLeft, -VX) - TyreGive.Side(t.WallRight, VX);
            }
            Given.Drive(up, ref spring, Free ? 0f : SuspensionModel.DamperRate(Spring, Share, Given.Pressing), 1f, dt);
            VX += pushX / Share * dt;
            VZ += pushZ / Share * dt;
            VY += ((spring - Stop) * TyreGive.WithoutWheels(Share, 1) / Share - Mathx.Gravity) * dt; // as the game does it
            X += VX * dt;
            Y += VY * dt;
            Z += VZ * dt;
        }

        /// <summary>J. What is in the tyre is added up from very many points, not by the contact itself.</summary>
        public float Energy() => 0.5f * Share * (VX * VX + VZ * VZ) + 0.5f * (Share - TyreGive.WheelMass) * VY * VY + (Share - TyreGive.WheelMass) * Mathx.Gravity * Y + 0.5f * SuspensionModel.SpringRate(Spring, Share) * Given.Compression * Given.Compression
            + 0.5f * TyreGive.WheelMass * Given.Speed * Given.Speed + TyreGive.WheelMass * Mathx.Gravity * Hub + 0.5f * Rate * Dense(Ground, new WheelPose { X = X, Y = Hub, Z = Z, HeadZ = 1f }).Squares;
    }

    /// <summary>What <see cref="TyreContact"/> should find, added up over very many points. For an upright wheel without walls.</summary>
    private static (float Volume, float Slope, float Squares) Dense(Shape ground, WheelPose p, int across = 21, int round = 301)
    {
        float radius = OneWheel.Truck.Tyre.Radius, width = OneWheel.Truck.Tyre.Width, volume = 0f, slope = 0f, squares = 0f, bit = width / across * 2f * 0.866f * radius / round;
        for (int i = 0; i < round; i++)
        {
            float s = 0.866f * radius * (2f * (i + 0.5f) / round - 1f), c = MathF.Sqrt(radius * radius - s * s);
            for (int j = 0; j < across; j++)
            {
                float depth = ground.Height(p.X + width * ((j + 0.5f) / across - 0.5f), p.Z + s) - p.Y + c;
                if (depth <= 0f) continue;
                volume += depth * bit;
                slope += depth * bit * s / c;
                squares += depth * depth * bit;
            }
        }
        return (volume, volume > 0f ? slope / volume : 0f, squares);
    }

    /// <summary>Lets it settle with the brake on: how far force (share of the load) and place (mm) go up and down in the second after.</summary>
    private static (bool Rests, float Force, float Place, float Load) Settle(Func<float, float, float> ground, float x, float z, float hub, float seconds)
    {
        var w = new OneWheel(ground, x, z).Stand(hub);
        w.Y += 0.02f; // not quite in balance, so that it has something to calm down from
        float low = 1e9f, high = -1e9f, left = 1e9f, right = -1e9f, down = 1e9f, up = -1e9f, back = 1e9f, front = -1e9f;
        int settle = (int)MathF.Round(seconds * 100f);
        for (int i = 0; i < settle + 100; i++)
        {
            w.Step(0.01f);
            if (!(MathF.Abs(w.Hub) < 1e3f)) return (false, 99f, 9999f, 0f);
            if (i < settle) continue;
            (low, high) = (MathF.Min(low, w.Force), MathF.Max(high, w.Force));
            (left, right) = (MathF.Min(left, w.X), MathF.Max(right, w.X));
            (down, up) = (MathF.Min(down, w.Hub), MathF.Max(up, w.Hub));
            (back, front) = (MathF.Min(back, w.Z), MathF.Max(front, w.Z));
        }
        float force = (high - low) / OneWheel.Usual, place = 1000f * MathF.Max(right - left, MathF.Max(up - down, front - back));
        return (force < 0.01f && place < 0.1f, force, place, w.Force);
    }

    /// <summary>Stones 2 to 12 cm high, as caps of a ball, one in each square of 35 cm.</summary>
    private static float Stones(float x, float z)
    {
        const float square = 0.35f;
        float high = 0f;
        int cx = (int)MathF.Floor(x / square), cz = (int)MathF.Floor(z / square);
        for (int ix = cx - 1; ix <= cx + 1; ix++)
        for (int iz = cz - 1; iz <= cz + 1; iz++)
        {
            uint n = unchecked((uint)(ix * 374761393 + iz * 668265263));
            float Next() { unchecked { n = (n ^ (n >> 13)) * 1274126177u; n ^= n >> 16; } return (n & 0xffff) / 65535f; }
            float px = (ix + Next()) * square, pz = (iz + Next()) * square, up = 0.02f + 0.10f * Next(), r = 0.10f + 0.15f * Next(), q = 1f - ((x - px) * (x - px) + (z - pz) * (z - pz)) / (r * r);
            if (q > 0f) high = MathF.Max(high, up * MathF.Sqrt(q));
        }
        return high;
    }

    private static void TyreContactTests()
    {
        TyreConfig tyre = OneWheel.Truck.Tyre;
        var contact = new TyreContact(tyre.Radius, tyre.Width, 5, 9);
        float usual = OneWheel.Usual;

        // Slopes: the force has to stand straight on them, whatever way the wheel looks and leans.
        float turned = 0f, lifted = 0f;
        var random = new Random(5);
        for (int n = 0; n < 5000; n++)
        {
            float a = (float)random.NextDouble() * 0.6f - 0.3f, b = (float)random.NextDouble() * 0.6f - 0.3f, turn = (float)random.NextDouble() * 6.283f, lean = (float)random.NextDouble() * 0.3f - 0.15f;
            float hx = MathF.Sin(turn), hz = MathF.Cos(turn), ahead = a * hx + b * hz, side = a * hz - b * hx, steep = MathF.Sqrt(1f + a * a + b * b);
            var pose = new WheelPose { HeadX = hx, HeadZ = hz, Tilt = lean };
            // The round edge of a wheel that leans: how high its hub is over the slope when it only just touches.
            float up = MathF.Cos(lean) + side * MathF.Sin(lean), high = tyre.Radius * MathF.Sqrt(ahead * ahead + up * up) + 0.5f * tyre.Width * MathF.Abs(MathF.Sin(lean) - side * MathF.Cos(lean));
            pose.Y = high - 0.03f;
            TyreTouch t = contact.Find(new Shape((x, z) => a * x + b * z), pose);
            lifted = MathF.Max(lifted, MathF.Abs(t.Lift - 0.03f));
            float dot = (1f + t.SlopeLong * ahead + t.SlopeLat * side) / (steep * MathF.Sqrt(1f + t.SlopeLong * t.SlopeLong + t.SlopeLat * t.SlopeLat));
            turned = MathF.Max(turned, MathF.Acos(MathF.Min(1f, dot)) * 180f / MathF.PI);
        }
        Check("giving tyre: on 5000 slopes it touches where it should and pushes straight off them", lifted < 0.003f && turned < 1.5f, $"height off by at most {lifted * 1000f:0.0} mm, direction {turned:0.0} degrees");

        TyreTouch wall = contact.Find(new Shape((x, z) => x > 0.17f ? 0.25f : 0f), new WheelPose { Y = tyre.Radius - 0.03f, HeadZ = 1f });
        Check("giving tyre: a wall beside it pushes aside and carries nothing", MathF.Abs(wall.WallRight - 0.03f) < 0.004f && wall.WallLeft == 0f && MathF.Abs(wall.Lift - 0.03f) < 0.002f && wall.SlopeLat == 0f, $"{wall.WallRight * 100f:0.0} cm inside, lift {wall.Lift * 100f:0.0} cm");

        (string Name, Func<float, float, float> Ground, float X, float Z, float Hub)[] places =
        {
            ("half on a kerb of 10 cm", (x, z) => x >= 0f ? 0.10f : 0f, 0f, 0f, 0.65f),
            ("half on a kerb of 25 cm", (x, z) => x >= 0f ? 0.25f : 0f, 0f, 0f, 0.80f),
            ("on the edge of a step", (x, z) => z >= 0f ? 0.10f : 0f, 0f, -0.10f, 0.60f),
            ("on a round ridge", (x, z) => MathF.Max(0f, MathF.Sqrt(MathF.Max(0f, 0.09f - z * z)) - 0.15f), 0f, 0.01f, 0.70f),
            ("on a sharp ridge", (x, z) => MathF.Max(0f, 0.15f - MathF.Abs(z)), 0f, 0.01f, 0.70f),
            ("between two ridges", (x, z) => MathF.Max(0f, 0.15f - MathF.Abs(MathF.Abs(z) - 0.2f)), 0f, 0f, 0.60f),
            ("in a rut with walls", (x, z) => MathF.Abs(x) > 0.19f ? 0.25f : 0f, 0f, 0f, 0.55f),
            ("in a rut with banks", (x, z) => 1.3f * MathF.Max(0f, MathF.Abs(x) - 0.15f), 0.01f, 0f, 0.60f),
        };
        string shaking = "";
        foreach (var place in places)
        {
            var s = Settle(place.Ground, place.X, place.Z, place.Hub, 5f);
            if (!s.Rests) shaking += $"{place.Name}: {s.Force * 100f:0.0} %, {s.Place:0.00} mm; ";
        }
        Check("giving tyre: it stands still on kerbs, edges, ridges and in ruts", shaking == "", shaking == "" ? $"{places.Length} places" : shaking);
        int rests = 0;
        float worst = 0f;
        for (int n = 0; n < 200; n++)
        {
            var s = Settle(Stones, n * 0.377f, n * 0.733f, 0.75f, 5f);
            if (!s.Rests) s = Settle(Stones, n * 0.377f, n * 0.733f, 0.75f, 15f);
            if (s.Rests) rests++;
            worst = MathF.Max(worst, s.Place);
        }
        Check("giving tyre: it stands still anywhere on stones", rests == 200, $"{rests} of 200 places, most that still moves {worst:0.000} mm");
        // With the least air, on fewer places: softer springs swing slower and stay in further.
        float full = OneWheel.Rate, sat = 0f;
        TyreConfig flat = tyre.Copy();
        flat.Pressure = TyreConfig.LowestPressure;
        OneWheel.Rate = TyreGive.TreadRate(flat, OneWheel.Share);
        int soft = 0;
        for (int n = 0; n < 60; n++) if (Settle(Stones, n * 0.377f, n * 0.733f, 0.75f, 15f).Rests) soft++;
        {
            var w = new OneWheel((x, z) => 0f, 0f, 0f).Stand(tyre.Radius);
            for (int i = 0; i < 1000; i++) w.Step(0.01f);
            sat = tyre.Radius - w.Hub;
        }
        OneWheel.Rate = full;
        Check("giving tyre: with 1 bar it stands still on stones too", soft == 60, $"{soft} of 60 places");
        // The published line continued, 408 of 615 kN/m, over the same load.
        float byHand = usual / (600000f * 408f / 615f);
        Check("giving tyre: with 1 bar it goes in as much further as published stiffness says", MathF.Abs(sat / byHand - 1f) < 0.02f && MathF.Abs(TyreGive.Flattening(TyreConfig.RoadPressure) - TyreGive.AtLoad) < 1e-6f, $"{sat * 100f:0.0} cm, by hand {byHand * 100f:0.0}; {TyreGive.AtLoad * 100f:0.0} at road pressure");
        float least = 0f;
        foreach ((float bar, float stiff) in new[] { (4.3f, 706f), (8.5f, 1139f), (12.8f, 1506f) }) least = MathF.Max(least, MathF.Abs(TyreGive.Flattening(8.5f) / TyreGive.Flattening(bar) / (stiff / 1139f) - 1f));
        Check("giving tyre: its line meets the three published points", least < 0.05f, $"against each other at most {least * 100f:0.0} % off");
        float hard = TyreGive.Footprint(tyre, usual), wide = TyreGive.Footprint(flat, usual);
        Check("giving tyre: with less air the same load stands on more ground", wide > 1.2f * hard && wide < 1.4f * hard, $"{hard * 10000f:0} cm² at {tyre.Pressure:0.0} bar, {wide * 10000f:0} at 1.0");
        var level = Settle((x, z) => 0f, 0f, 0f, tyre.Radius, 5f);
        Check("giving tyre: standing it carries the weight", level.Rests && MathF.Abs(level.Load / usual - 1f) < 0.002f, $"{level.Load / 1000f:0.00} of {usual / 1000f:0.00} kN");

        foreach ((float speed, float most) in new[] { (0.1f, 0.12f), (1f, 0.40f), (5f, 0.80f) })
        {
            var w = new OneWheel(Stones, 0f, 0f) { VZ = speed }.Stand(tyre.Radius + 0.1f);
            w.Tread.AngularSpeed = speed / tyre.Radius;
            float last = 0f, jump = 0f;
            int steps = (int)(MathF.Min(20f, 40f / speed) * 100f);
            for (int i = 0; i < steps; i++)
            {
                w.Step(0.01f);
                if (i > 50) jump = MathF.Max(jump, MathF.Abs(w.Force - last) / usual);
                last = w.Force;
            }
            Check($"giving tyre: over stones at {speed} m/s its force does not jump", jump < most, $"most in one step {jump * 100f:0} % of the load, {w.Z:0} m far");
        }

        // Rolls freely up and down again. What is left over is made or lost by the contact.
        (string Name, Func<float, float, float> Ground)[] ways =
        {
            ("round bump", (x, z) => z > 0.8f && z < 2.8f ? 0.05f * (1f - MathF.Cos((z - 0.8f) * MathF.PI)) : 0f),
            ("sharp ridge", (x, z) => MathF.Max(0f, 0.10f - MathF.Abs(z - 1.5f))),
            ("kerb up and down", (x, z) => z > 1f && z < 2.5f ? 0.10f : 0f),
        };
        float fine = 0f, lost = 0f, mean = 0f;
        foreach (var way in ways)
            foreach (float dt in new[] { 0.0005f, 0.01f })
            {
                float sum = 0f;
                int runs = dt < 0.001f ? 4 : 30;
                for (int n = 0; n < runs; n++)
                {
                    float speed = 2f + 3f * ((n * 0.618f + 0.3f) % 1f);
                    var w = new OneWheel(way.Ground, 0f, -0.05f * n / runs) { Free = true, VZ = speed }.Stand(tyre.Radius);
                    float before = w.Energy();
                    for (int i = 0; i < 4.5f / speed / dt; i++) w.Step(dt);
                    float left = (w.Energy() - before) / (usual * 0.10f);
                    sum += left / runs;
                    if (dt < 0.001f && MathF.Abs(left) > MathF.Abs(fine)) (fine, lost) = (left, w.Lost / (usual * 0.10f));
                }
                if (dt > 0.001f) mean = MathF.Abs(sum) > MathF.Abs(mean) ? sum : mean;
            }
        Check("giving tyre: it makes no energy by itself", MathF.Abs(fine + lost) < 0.03f && MathF.Abs(mean) < 0.06f, $"share of lifting the load by 10 cm: at most {fine * 100f:+0.0;-0.0} % in fine steps, of which the end of the travel took {lost * 100f:0.0}, largest mean {mean * 100f:+0.0;-0.0} % at 10 ms");

        // Dropped: it hangs on the body in the air, then lands and stays.
        var drop = new OneWheel((x, z) => 0f, 0f, 0f) { Y = tyre.Radius + 0.5f };
        float gap = 0f;
        while (drop.Now.Volume <= 0f && drop.Y > -1f) { drop.Step(0.01f); if (drop.Now.Volume <= 0f) gap = MathF.Max(gap, drop.Given.Compression); }
        float hit = -drop.VY, highest = 0f;
        for (int i = 0; i < 600; i++) { drop.Step(0.01f); highest = MathF.Max(highest, drop.Force); }
        Check("giving tyre: in the air it hangs, after a fall of half a metre it stands", gap < 0.002f && MathF.Abs(hit - MathF.Sqrt(2f * Mathx.Gravity * 0.5f)) < 0.15f && MathF.Abs(drop.Force / usual - 1f) < 0.01f, $"hits at {hit:0.00} m/s, hanging {gap * 1000f:0.0} mm off, with at most {highest / usual:0.0} times the load, then {drop.Force / 1000f:0.0} kN");

        var stones = new Shape(Stones);
        contact.Find(stones, new WheelPose { Y = 0.6f, HeadZ = 1f });
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        int asked = 0;
        for (int n = 0; n < 6000; n++) asked += contact.Find(stones, new WheelPose { X = n * 0.01f, Y = 0.6f, HeadZ = 1f }).Queries;
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Check("giving tyre: asking the ground makes no garbage", bytes < 300, $"{bytes} bytes in 6000 contacts, {asked / 1000f:0} heights for six wheels");
    }
}
