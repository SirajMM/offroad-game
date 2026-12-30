using System;
using System.Collections.Generic;
using Offroad.Core;

/// <summary>An engine that stalls in a gear the driver holds, and the tank that only counts. Both on trial and switched off: docs/plans/engine-stall.md.</summary>
internal static partial class Program
{
    /// <summary>The loaded truck comes to a slope in a gear it holds, with the pedal down: at 2200 turns a minute, or at the speed that is given.</summary>
    private static Balance Up(float slope, int gear, bool canStall, float seconds, float speed = 0f, GearMode mode = GearMode.Auto)
    {
        if (speed <= 0f) speed = InGear(2200f, Math.Max(1, gear));
        var truck = new Balance(On.Gravel, true, slope) { V = speed, Input = new DriverInput { Drive = 1f, AllWheelDrive = true, Hold = gear, Mode = mode } };
        foreach (Wheel w in truck.Wheels) w.AngularSpeed = speed / truck.Spec.Tyre.Radius;
        truck.Powertrain.CanStall = canStall;
        return truck.Run(seconds, t => t.Powertrain.Stalled);
    }

    /// <summary>From standing, held by its brakes until the pedal goes down. When it dies, s, or -1 when it still runs after a minute; and the speed it got to, m/s.</summary>
    private static (float After, float Speed) StartOff(float slope, int gear, bool canStall, float pedal)
    {
        var truck = new Balance(On.Gravel, true, slope) { Input = new DriverInput { AllWheelDrive = true, Hold = gear } };
        truck.Powertrain.CanStall = canStall;
        truck.Run(3f);
        truck.Input.Drive = pedal;
        for (int i = 0; i < 6000; i++)
        {
            truck.Run(Balance.Dt);
            if (truck.Powertrain.Stalled) return (i * Balance.Dt, truck.V);
        }
        return (-1f, truck.V);
    }

    private static float InGear(float rpm, int gear)
    {
        PowertrainConfig c = VehicleTests.Heavy.Powertrain;
        return rpm / (c.Gears[gear - 1] * c.FinalDrive * Mathx.RadPerSecToRpm) * VehicleTests.Heavy.Tyre.Radius;
    }

    private static void Stalling(Action<string, bool, string> check)
    {
        PowertrainConfig c = VehicleTests.Heavy.Powertrain;
        TyreConfig tyre = VehicleTests.Heavy.Tyre;

        // The steepest slope on which the strongest pull of the engine still beats weight and rolling, worked out by hand for each gear.
        bool right = true;
        string told = "";
        float torque = 0f;
        for (int i = 0; i < c.TorqueCurve.Length; i++) torque = MathF.Max(torque, c.TorqueCurve[i]);
        float strongest = c.MaxRpm * Array.IndexOf(c.TorqueCurve, torque) / (c.TorqueCurve.Length - 1), rolling = RollingOf(On.Gravel, tyre.Pressure);
        for (int gear = 2; gear <= 5; gear++)
        {
            float pull = torque * c.Gears[gear - 1] * c.FinalDrive * c.Efficiency / tyre.Radius / (VehicleTests.Heavy.DesignMass * Mathx.Gravity);
            float air = InGear(strongest, gear);
            pull -= 0.6f * VehicleTests.Heavy.DragArea * air * air / (VehicleTests.Heavy.DesignMass * Mathx.Gravity);
            float worked = MathF.Tan(MathF.Asin(pull) - rolling * MathF.Cos(MathF.Asin(pull)));
            float least = 0f; // the first of these slopes on which it dies
            for (float slope = worked * 0.5f; slope < worked * 1.5f; slope += 0.001f) if (Up(slope, gear, true, 300f).Powertrain.Stalled) { least = slope; break; }
            right &= MathF.Abs(least / worked - 1f) < 0.08f;
            told += $"gear {gear} from {least * 100f:0.0} %, worked out {worked * 100f:0.0}; ";
        }
        check("a held gear stalls the engine where the slope pulls harder than it can", right, told);

        Balance dead = Up(0.20f, 4, true, 90f), never = Up(0.20f, 4, false, 90f), low = Up(0.20f, 1, true, 30f, 1.5f), itself = Up(0.20f, 0, true, 90f), range = Up(0.20f, 4, true, 30f, 1f, GearMode.Low);
        check("without the trial, in a low enough gear, in low range and with the truck's own gears it keeps running", dead.Powertrain.Stalled && !never.Powertrain.Stalled && never.Powertrain.Rpm > c.IdleRpm && !low.Powertrain.Stalled && !itself.Powertrain.Stalled && !range.Powertrain.Stalled && low.V > 1f && itself.V > 0.5f,
            $"gear 1 goes {low.V * 3.6f:0.0} km/h, by itself {itself.V * 3.6f:0.0}; gear 4 without the trial {never.Powertrain.Rpm:0} rpm");

        // Dead means dead, for as long as the pedal stays down; and it does not run away backwards.
        dead.Run(20f);
        float fuel = FuelUse.Rate(c, dead.Powertrain.EngineTorque(dead.Powertrain.Rpm), dead.Powertrain.Rpm, dead.Powertrain.EngineLoad);
        check("a stalled engine gives nothing, burns nothing and waits for the foot to leave the pedal", dead.Powertrain.Stalled && dead.Powertrain.EngineLoad == 0f && fuel == 0f && dead.Powertrain.ClutchLoad <= c.DragAtMax + 1f, $"{dead.Powertrain.Rpm:0} rpm, clutch {dead.Powertrain.ClutchLoad:0} N m");

        // Foot off, a lower gear, pedal down again.
        dead.Input.Drive = 0f;
        dead.Run(3f);
        bool held = dead.Powertrain.Stalled && MathF.Abs(dead.V) < 0.02f;
        float from = dead.X, time = 0f;
        dead.Input = new DriverInput { Drive = 1f, AllWheelDrive = true, Hold = 1 };
        while (dead.Powertrain.Stalled && time < 5f) { dead.Run(Balance.Dt); time += Balance.Dt; }
        float back = from - dead.X;
        dead.Run(15f);
        check("let go it stands; pressed again the starter runs, holds it meanwhile, and it drives on in the lower gear", held && time > 0.9f && time < 1.2f && back < 0.05f && dead.V > 1f && !dead.Powertrain.Stalled, $"started after {time:0.00} s, rolled back {back * 100f:0.0} cm, then {dead.V * 3.6f:0.0} km/h");

        // Starting off from standing on a hill: the clutch is let in after a few seconds, whatever comes of it.
        string starts = "";
        bool lets = true;
        foreach (float slope in new[] { 0f, 0.05f, 0.10f, 0.20f, 0.30f })
        {
            starts += $"{slope * 100f:0} %:";
            for (int gear = 1; gear <= 5; gear++)
            {
                (float after, float speed) = StartOff(slope, gear, true, 1f);
                (float never60, float creeps) = StartOff(slope, gear, false, 1f);
                starts += after > 0f ? $" {gear} dies after {after:0.0} s" : $" {gear} goes";
                // Nobody slips it for longer than the driver's patience: it goes or it dies. Where it rolls back it brakes in between, which takes longer. Without the trial it never dies.
                lets &= never60 < 0f && (after > 0f ? after < 8f : speed > 0.9f * creeps && speed > 1f);
                if (gear == 1) lets &= after < 0f;
            }
            starts += "; ";
        }
        check("who starts off in too high a gear on a hill stalls within a few seconds, in a low enough one it goes", lets && StartOff(0.20f, 4, true, 1f).After > 0f && StartOff(0.30f, 2, true, 1f).After > 0f && StartOff(0.05f, 2, true, 1f).After < 0f, starts);
        bool gentle = true;
        foreach (float pedal in new[] { 0.05f, 0.2f, 0.5f }) foreach (float slope in new[] { 0f, 0.10f, 0.20f }) gentle &= StartOff(slope, 1, true, pedal).After < 0f;
        check("a light foot does not stall it in first gear, up to 20 %", gentle, "");

        // Braking to a stop and starting off in any gear: the driver uses the clutch.
        bool polite = true;
        string each = "";
        for (int gear = 1; gear <= 5; gear++)
        {
            var truck = new Balance(On.Asphalt) { Input = new DriverInput { Drive = 1f, Hold = gear } };
            truck.Powertrain.CanStall = true;
            truck.Run(20f);
            truck.Input.Drive = -1f;
            truck.Run(20f, t => t.V < 0.7f);
            truck.Input.Drive = 0f;
            truck.Run(10f);
            each += $"{gear}: {truck.Powertrain.Rpm:0} rpm {truck.V:0.00} m/s; ";
            polite &= truck.Powertrain.Stalled == (gear == 5) && MathF.Abs(truck.V) < 0.1f;
        }
        check("starting off and braking to a stop on the flat stalls it in top gear only, loaded with 12.4 t", polite, each);

        // Switched off, and with it on as long as it does not stall and the truck changes gear itself: the same bits as without any of it.
        var a = new Balance(On.Gravel, true, 0.05f);
        var b = new Balance(On.Gravel, true, 0.05f);
        b.Powertrain.CanStall = true;
        bool same = true;
        var random = new Random(10);
        for (int i = 0; i < 6000; i++)
        {
            if (i % 150 == 0) a.Input = b.Input = new DriverInput { Drive = (float)random.NextDouble() * 2f - 1f, AllWheelDrive = random.Next(2) == 0, DiffLock = random.Next(3) == 0, Mode = (GearMode)random.Next(4) };
            a.Run(Balance.Dt);
            b.Run(Balance.Dt);
            same &= a.V == b.V && a.Powertrain.Rpm == b.Powertrain.Rpm;
        }
        check("with the truck's own gears the trial changes no bit", same, $"{a.X:0.0} m");
        var off = Up(0.20f, 4, true, 90f);
        off.Powertrain.CanStall = false;
        bool runs = !off.Powertrain.Stalled && off.Powertrain.Rpm > 0f;
        var again = Up(0.20f, 4, true, 90f);
        again.Powertrain.Reset();
        check("switching the trial off or putting the truck back starts the engine", runs && !again.Powertrain.Stalled && again.Powertrain.Rpm > 0f, "");
    }

    private static void FuelInTank(Action<string, bool, string> check)
    {
        // One litre an hour for an hour, in steps of the simulation: a float of 300 l would not notice one of them.
        var tank = new FuelTank();
        for (int i = 0; i < 360000; i++) tank.Step(1f, 0.01f);
        check("the tank counts every small step", MathF.Abs(tank.Used - 1f) < 0.0001f && MathF.Abs(tank.Left - (FuelTank.Usual - 1f)) < 0.001f, $"{tank.Used:0.00000} l after an hour at 1 l/h");

        // What a loaded truck burns at 60 km/h, by the same reading as the display in the cab.
        var truck = new Balance(On.Asphalt);
        var used = new FuelTank();
        for (int i = 0; i < 30000; i++)
        {
            truck.Input = new DriverInput { Drive = Mathx.Clamp((60f / 3.6f - truck.V) * 0.5f, 0f, 1f) };
            truck.Run(Balance.Dt);
            Powertrain p = truck.Powertrain;
            used.Step(FuelUse.Rate(VehicleTests.Heavy.Powertrain, p.EngineTorque(p.Rpm), p.Rpm, p.EngineLoad), Balance.Dt);
        }
        float each = used.Used / truck.X * 100000f, sum = 0f;
        check("a steady drive adds up", each > 10f && each < 60f, $"{each:0.0} l for 100 km at 60 km/h with 12.4 t, so {FuelTank.Usual / each * 100f:0} km with a tank; no published figure to compare");

        var odd = new FuelTank(10f);
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -5f }) { odd.Step(bad, 0.01f); odd.Used = bad; sum += odd.Used; }
        bool clean = sum == 10f || sum == 0f;
        odd.Used = 9.9999f;
        for (int i = 0; i < 100; i++) odd.Step(1000f, 0.5f);
        check("an empty tank stays at nothing, and nonsense does not harm it", clean && odd.Left == 0f && odd.Used == 10f, "");
    }
}
