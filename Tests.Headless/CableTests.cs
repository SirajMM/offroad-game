using System;
using System.Collections.Generic;
using Offroad.Core;

/// <summary>The way of the winch cable round trunks, on trial.</summary>
internal static partial class Program
{
    private static void CableTests()
    {
        var path = new CablePath();
        var one = new[] { new Post(0f, 0f, 0.3f) };

        // Hook 10 m north, truck goes from the south-west round to the east: a quarter turn round the post, worked out by hand.
        path.Hook(0.3f, 10f, 0.5f, -10f);
        path.Move(0.5f, -10f, one);
        Check("a cable beside a post is straight", path.Count == 0 && Math.Abs(path.Length - MathF.Sqrt(0.04f + 400f)) < 1e-3f, $"{path.Length:0.000} m");
        path.Hook(0.3f, 10f, 0.4f, -10f);
        path.Move(-10f, -0.3f, one);
        float worked = 10f + 0.3f * MathF.PI / 2f + 10f;
        Check("round a corner it is as long as worked out", path.Count == 1 && Math.Abs(path.Length - worked) < 2e-3f && Math.Abs(path.Around - MathF.PI / 2f) < 1e-3f, $"{path.Length:0.000} m, by hand {worked:0.000}, {path.Around * 57.29578f:0.0} degrees");
        Check("it pulls the truck towards the post, not towards the hook", path.TowardsX > 0.999f && Math.Abs(path.TowardsZ) < 1e-3f, $"{path.TowardsX:0.000}, {path.TowardsZ:0.000}");
        path.Move(0.4f, -10f, one);
        Check("back again it comes off", path.Count == 0 && Math.Abs(path.Length - 20f) < 1e-2f, $"{path.Length:0.000} m");

        for (int lap = 0; lap <= 72; lap++) { float a = -MathF.PI / 2f - lap * MathF.PI * 2f / 36f; path.Move(MathF.Cos(a) * 8f, MathF.Sin(a) * 8f, one); }
        float[] kept = path.Keep();
        var again = new CablePath();
        again.Hook(0.3f, 10f, MathF.Cos(-MathF.PI / 2f) * 8f, MathF.Sin(-MathF.PI / 2f) * 8f);
        bool lies = again.Lay(kept, one);
        Check("kept and laid again it goes round as often", lies && again.Count == 1 && Math.Abs(again.Around - path.Around) < 1e-2f && Math.Abs(again.Length - path.Length) < 1e-2f, $"{again.Length:0.000} and {path.Length:0.000} m");
        Check("without the post it is not laid", !again.Lay(kept, new[] { new Post(1f, 0f, 0.3f) }) && again.Count == 0, "");
        Check("two laps round a post count as two", path.Count == 1 && path.Around > 4f * MathF.PI - 0.2f && path.Around < 4f * MathF.PI + 0.2f, $"{path.Around * 57.29578f:0} degrees, {path.Length:0.0} m");
        for (int lap = 72; lap >= 0; lap--) { float a = -MathF.PI / 2f - lap * MathF.PI * 2f / 36f; path.Move(MathF.Cos(a) * 8f, MathF.Sin(a) * 8f, one); }
        path.Move(0.5f, -10f, one);
        Check("and come off again one after the other", path.Count == 0, $"{path.Around:0.000}");

        // At random through a wood.
        var random = new Random(8);
        var wood = new List<Post>();
        while (wood.Count < 60)
        {
            var p = new Post((float)random.NextDouble() * 40f - 20f, (float)random.NextDouble() * 40f - 20f, 0.15f + (float)random.NextDouble() * 0.3f);
            bool free = p.X * p.X + p.Z * p.Z > 4f;
            foreach (Post o in wood) free &= (o.X - p.X) * (o.X - p.X) + (o.Z - p.Z) * (o.Z - p.Z) > 4f;
            if (free) wood.Add(p);
        }
        path.Hook(0f, 0f, 1f, 0f);
        float x = 1f, z = 0f, heading = 0f, jump = 0f, inside = 0f, off = 0f;
        int most = 0;
        var points = new List<(float X, float Z)>();
        for (int i = 0; i < 40000; i++)
        {
            heading += (float)(random.NextDouble() - 0.5) * 0.5f;
            float nx = x + MathF.Cos(heading) * 0.05f, nz = z + MathF.Sin(heading) * 0.05f;
            bool blocked = MathF.Abs(nx) > 18f || MathF.Abs(nz) > 18f;
            foreach (Post p in wood) blocked |= (p.X - nx) * (p.X - nx) + (p.Z - nz) * (p.Z - nz) < (p.Radius + 0.1f) * (p.Radius + 0.1f);
            if (blocked) { heading += 1.3f; continue; }
            float before = path.Length;
            path.Move(nx, nz, wood);
            (x, z) = (nx, nz);
            jump = MathF.Max(jump, MathF.Abs(path.Length - before) - 0.05f); // it can never change by more than the truck moved
            most = Math.Max(most, path.Count);
            if (path.Length > 200f) path.Hook(0f, 0f, 1f, 0f + (x = 1f) * 0f + (z = 0f));
            if (i % 20 != 0) continue;
            path.Points(points);
            float drawn = 0f;
            for (int k = 1; k < points.Count; k++)
            {
                float ax = points[k - 1].X, az = points[k - 1].Z, dx = points[k].X - ax, dz = points[k].Z - az, l2 = dx * dx + dz * dz;
                drawn += MathF.Sqrt(l2);
                foreach (Post p in wood)
                {
                    float t = l2 > 0f ? Mathx.Clamp01(((p.X - ax) * dx + (p.Z - az) * dz) / l2) : 0f, ex = ax + dx * t - p.X, ez = az + dz * t - p.Z;
                    inside = MathF.Max(inside, p.Radius - MathF.Sqrt(ex * ex + ez * ez));
                }
            }
            off = MathF.Max(off, MathF.Abs(drawn - path.Length));
        }
        Check("in a wood its length never jumps", jump < 2e-3f, $"at most {jump * 1000f:0.00} mm more than the truck moved, up to {most} trunks at once");
        Check("it never runs through a trunk", inside < 0.01f, $"at most {inside * 1000f:0.0} mm");
        Check("it is drawn as long as it is", off < 0.05f, $"at most {off * 1000f:0} mm");
        path.Move(float.NaN, 0f, wood);
        Check("nonsense does not move it", path.Length == path.Length, "");

        // The same truck on the same cable, with the motor as it is today and with motor and pull worked out together.
        WinchConfig motor = VehicleTests.Heavy.Winch.Motor;
        foreach (float slope in new[] { 0f, 20f, 35f })
        {
            var swing = new float[2];
            var mean = new float[2];
            var way = new float[2];
            for (int even = 0; even < 2; even++)
            {
                var rig = new Rig(On.Gravel, slope) { Input = new DriverInput { Handbrake = true } }.Run(0.5f).HookTo(35f);
                rig.Input = default;
                rig.Reel = 1f;
                rig.Winch.Even = even == 1;
                rig.Run(6f);
                float at = rig.X, before = rig.Winch.Tension;
                for (int i = 0; i < 500; i++)
                {
                    rig.Run(Rig.Dt);
                    swing[even] = MathF.Max(swing[even], MathF.Abs(rig.Winch.Tension - before));
                    before = rig.Winch.Tension;
                    mean[even] += before / 500f;
                }
                way[even] = rig.X - at;
            }
            float curve = motor.LineSpeed * (1f - mean[1] / motor.MaxPull) * 5f;
            if (slope == 0f) Check("rolling ahead and caught again by the cable, the jerk is no more than half of today's", swing[1] < 0.5f * swing[0], $"{swing[1] / 1000f:0} and {swing[0] / 1000f:0} kN");
            else Check($"worked out together, motor and pull are even on {slope:0} degrees, and as fast as the motor can", swing[1] < 100f && MathF.Abs(mean[1] / mean[0] - 1f) < 0.02f && MathF.Abs(way[1] / curve - 1f) < 0.02f,
                $"pull changes by up to {swing[0]:0} N in a step today, {swing[1]:0} N together; {mean[0] / 1000f:0.0} and {mean[1] / 1000f:0.0} kN; {way[0]:0.00} and {way[1]:0.00} m in 5 s, by the motor's own curve {curve:0.00}");
        }
        var stalled = new WinchModel(VehicleTests.Heavy.Winch.Motor) { Even = true };
        stalled.Hook(20f);
        for (int i = 0; i < 3000; i++) stalled.Step(20f, 0f, 1f, Rig.Dt);
        Check("and it stalls at the same limit", MathF.Abs(stalled.Tension / VehicleTests.Heavy.Winch.Motor.MaxPull - 1f) < 0.02f, $"{stalled.Tension / 1000f:0.0} kN");

        float worst = 0f;
        var table = new[] { 20000f, 18173f, 16663f, 15361f, 14254f };
        for (int i = 0; i < table.Length; i++) worst = MathF.Max(worst, MathF.Abs(20000f * DrumPull.Share(i + 1) / table[i] - 1f));
        Check("the pull by layers fits the published table", worst < 0.0025f, $"at most {worst * 100f:0.00} % off");
        Check("cable out means fewer layers", DrumPull.Layer(0f, 40f, 5) == 5 && DrumPull.Layer(40f, 40f, 5) == 1 && DrumPull.Layer(20f, 40f, 5) == 3, "");
    }
}
