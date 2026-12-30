using System;
using Offroad.Core;

/// <summary>What each wheel does while the truck brakes, with and without grip that depends on load (A8): docs/plans/tyres.md.</summary>
internal static partial class Program
{
    private struct Braking { public float Way; public float[] Load, Grip, Force, Locked; }

    /// <param name="tied">All-wheel drive: the transfer case ties the axles together.</param>
    private static Braking Brake(float speed, Surface surface, bool loaded, bool tied, Action<TyreConfig> tyre)
    {
        var truck = new Balance(surface, loaded, 0f, tyre) { V = speed, Input = new DriverInput { Drive = -1f, AllWheelDrive = tied } };
        foreach (Wheel w in truck.Wheels) w.AngularSpeed = speed / truck.Spec.Tyre.Radius;
        var b = new Braking { Load = new float[3], Grip = new float[3], Force = new float[3], Locked = new float[3] };
        int steps = 0;
        truck.Run(120f, t =>
        {
            if (steps++ == 0) return false; // nothing happened yet
            for (int a = 0; a < 3; a++)
            {
                Wheel w = truck.Wheels[a * 2];
                b.Load[a] += w.Load;
                b.Grip[a] += GripOf(surface, w.Load, truck.Spec.Tyre) * w.Load;
                b.Force[a] -= w.ForceLong;
                if (w.AngularSpeed * truck.Spec.Tyre.Radius < 0.1f * truck.V) b.Locked[a]++;
            }
            return t.V < 0.6f;
        });
        steps--;
        b.Way = truck.X;
        foreach (float[] sum in new[] { b.Load, b.Grip, b.Force, b.Locked }) for (int a = 0; a < 3; a++) sum[a] /= steps;
        return b;
    }

    private static void BrakingWheelsTests()
    {
        VehicleSpec v = VehicleTests.Heavy;
        float most = v.Powertrain.BrakeTorque / v.Tyre.Radius;
        Console.WriteLine($"WHEELS  one wheel of each axle, front to back, mean over the stop on gravel, kN: load, what its grip can give, what it brakes with; share of the time locked. The brake alone gives {most / 1000f:0.0}");
        Braking Row(bool loaded, float kmh, bool tied, bool on)
        {
            Braking b = Brake(kmh / 3.6f, On.Gravel, loaded, tied, on ? SwitchOn(LoadedWheel) : null);
            string row = "";
            for (int a = 0; a < 3; a++) row += $" | {b.Load[a] / 1000f:0.0} {b.Grip[a] / 1000f:0.0} {b.Force[a] / 1000f:0.0} {b.Locked[a] * 100f:0} %";
            Console.WriteLine($"WHEELS  {(loaded ? "12.4" : "9.5")} t, {kmh:0} km/h, {(tied ? "all-wheel" : "rear")} drive, by load {(on ? "on " : "off")} {b.Way:0.00} m{row}");
            return b;
        }
        bool shorter = true, longer = true, front = true, same = true, empty = true;
        string told = "";
        foreach (float kmh in new[] { 30f, 50f })
        {
            Braking free = Row(true, kmh, false, false), freeOn = Row(true, kmh, false, true), tied = Row(true, kmh, true, false), tiedOn = Row(true, kmh, true, true);
            shorter &= freeOn.Way < free.Way;
            longer &= tiedOn.Way > tied.Way;
            // With rear drive the front wheels roll to the end, in both cases with what the brake gives: they lose nothing. The locked ones behind gain.
            // From 30 km/h part of the stop is over before the weight has come forward, and until then the front ones can lock too.
            if (kmh > 40f) front &= free.Locked[0] == 0f && freeOn.Locked[0] == 0f && MathF.Abs(freeOn.Force[0] / free.Force[0] - 1f) < 0.01f && freeOn.Force[1] > free.Force[1] && freeOn.Force[2] > free.Force[2];
            // Tied together the light axles pull the front one into locking, and there it has less grip than before.
            same &= tied.Locked[0] > 0.8f && tiedOn.Locked[0] > 0.8f && tied.Force[0] - tiedOn.Force[0] > tiedOn.Force[1] + tiedOn.Force[2] - tied.Force[1] - tied.Force[2];
            foreach (bool drive in new[] { false, true }) empty &= Row(false, kmh, drive, true).Way < Row(false, kmh, drive, false).Way;
            told += $"{kmh:0} km/h: rear drive {free.Way:0.00} to {freeOn.Way:0.00} m, all-wheel drive {tied.Way:0.00} to {tiedOn.Way:0.00}; ";
        }
        Check("LOAD the loaded truck stops shorter by it with rear drive and longer with all-wheel drive, at any speed", shorter && longer, told);
        Check("LOAD because from 50 km/h the front wheels lock only when the axles are tied together", front && same, "");
        Check("LOAD the empty truck stops shorter either way", empty, "");
    }
}
