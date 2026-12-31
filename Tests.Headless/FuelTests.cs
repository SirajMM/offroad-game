using System;
using System.Linq;
using Offroad.Core;

/// <summary>Fuel that weighs something and can run out, on trial and switched off: docs/plans/engine-stall.md. The part "fuel" of the game tests holds the driven truck against the same figures.</summary>
internal static partial class Program
{
    /// <summary>On the flat or on a slope, going this fast, with a tank that is empty from now on. Runs until the engine stands.</summary>
    private static (Balance Truck, float After) RunDry(float speed, DriverInput input, float slope = 0f, bool canStall = false)
    {
        var truck = new Balance(On.Gravel, true, slope) { V = speed, Input = input };
        foreach (Wheel w in truck.Wheels) w.AngularSpeed = speed / truck.Spec.Tyre.Radius;
        truck.Powertrain.CanStall = canStall;
        truck.Run(6f);
        truck.Powertrain.Dry = true;
        float from = truck.V, after = 0f;
        for (; after < 120f && !truck.Powertrain.Stalled; after += Balance.Dt) truck.Run(Balance.Dt);
        return (truck, from >= 0f ? after : -after);
    }

    private static void FuelFelt(Action<string, bool, string> check)
    {
        VehicleSpec v = VehicleTests.Heavy;
        PowertrainConfig c = v.Powertrain;

        // Its weight, in the steps of a saved game.
        var tank = new FuelTank();
        bool full = tank.Gone == 0f && !tank.Empty, steps = true;
        for (int i = 0; i <= 3000; i++)
        {
            tank.Used = i * 0.1f + 0.03f;
            float saved = (float)Math.Round(tank.Used * 10f) / 10f, weighs = tank.Gone; // as GameSave writes it
            tank.Used = saved;
            steps &= tank.Gone == weighs && MathF.Abs(weighs - tank.Used * FuelUse.Density) < 0.05f;
        }
        check("fuel weighs the same after it was saved, and a full tank takes nothing off", full && steps && tank.Empty && MathF.Abs(tank.Gone - 250.5f) < 0.1f, $"a whole tank is {tank.Gone:0.0} kg");

        // What an empty tank does to the wheels and to tipping, by hand.
        string told = "";
        bool less = true, aside = true;
        foreach ((string name, float load) in new[] { ("empty", 0f), ("with its logs", v.DesignMass - v.KerbMass) })
        {
            var was = new Offroad.WeightByHand(v, SuspensionPreset.All[0].Suspension, load, v.Bed.Load.Y);
            var now = new Offroad.WeightByHand(v, SuspensionPreset.All[0].Suspension, load, v.Bed.Load.Y, false, tank.Gone);
            double lost = was.Load.Sum() - now.Load.Sum();
            less &= Math.Abs(lost / (tank.Gone * Mathx.Gravity) - 1.0) < 1e-3 && was.Load.Zip(now.Load, (a, b) => b < a).Where((_, i) => i % 2 == 1).All(x => x);
            aside &= Math.Abs(was.Load[0] - was.Load[1]) < 1.0 && now.Load[0] > now.Load[1];
            told += $"{name}: {string.Join(" ", was.Load.Select(l => (l / 1000.0).ToString("0.00")))} kN with a full tank, {string.Join(" ", now.Load.Select(l => (l / 1000.0).ToString("0.00")))} without; tips to the right at {was.Tips():0.0} and {now.Tips():0.0} degrees; ";
        }
        check("an empty tank takes its weight off the wheels, most on its own side", less && aside, told);

        // Out of fuel in every gear, on the flat and on hills, with the engine that stalls and without: it stops, soon, and nothing is burned any more.
        bool stops = true, silent = true, stands = true, tries = true, again = true;
        told = "";
        foreach ((string name, float speed, DriverInput input, float slope) in new[]
        {
            ("flat out", 15f, new DriverInput { Drive = 1f }, 0f), ("pedal up at 54 km/h", 15f, new DriverInput(), 0f), ("in neutral", 0f, new DriverInput { Mode = GearMode.Neutral }, 0f), ("standing", 0f, new DriverInput(), 0f),
            ("low range up 20 %", 1f, new DriverInput { Drive = 1f, AllWheelDrive = true, Mode = GearMode.Low }, 0.2f), ("up 20 %", 4f, new DriverInput { Drive = 1f, AllWheelDrive = true }, 0.2f),
            ("backwards", 0f, new DriverInput { Drive = -1f }, 0f), ("third held", 5f, new DriverInput { Drive = 1f, Hold = 3 }, 0f),
        })
            foreach (bool canStall in new[] { false, true })
            {
                (Balance truck, float after) = RunDry(speed, input, slope, canStall);
                Powertrain p = truck.Powertrain;
                float at = truck.V, most = 0f, from = truck.X;
                stops &= p.Stalled && MathF.Abs(after) < 60f;
                if (!canStall) told += $"{name}: stands after {MathF.Abs(after):0.0} s at {at * 3.6f:0} km/h; ";
                for (int i = 0; i < 6000; i++) { truck.Run(Balance.Dt); most = MathF.Max(most, FuelUse.Rate(c, p.EngineTorque(p.Rpm), p.Rpm, p.EngineLoad)); }
                silent &= most == 0f && p.EngineLoad == 0f && p.Stalled;
                stands &= input.Mode == GearMode.Neutral || MathF.Abs(truck.V) < 0.05f;
                // The starter turns it, for a second, as often as somebody tries.
                for (int n = 0; n < 3; n++)
                {
                    truck.Input = new DriverInput { AllWheelDrive = true };
                    truck.Run(1f);
                    truck.Input = new DriverInput { Drive = 1f, AllWheelDrive = true };
                    int turning = 0;
                    for (int i = 0; i < 300; i++) { truck.Run(Balance.Dt); if (p.Starting) turning++; tries &= p.Stalled; }
                    tries &= turning > 95 && turning < 105 && p.EngineLoad == 0f;
                }
                // Fuel again: with an engine that can stall by the pedal, else at once, for nobody would know how.
                truck.Input = new DriverInput { AllWheelDrive = true };
                truck.Run(1f);
                p.Dry = false;
                again &= p.Stalled == canStall;
                truck.Input = new DriverInput { Drive = 1f, AllWheelDrive = true };
                truck.Run(12f);
                again &= !p.Stalled && p.Rpm > c.IdleRpm * 0.8f && truck.V > 0.5f;
            }
        check("without fuel the engine dies in every gear, on the flat and on a hill", stops, told);
        check("it burns and gives nothing any more, and the truck comes to a stand and stays there", silent && stands, "");
        check("the starter turns it for a second each time, and it does not catch", tries, "");
        check("with fuel again it runs", again, "by the pedal where engines stall, else by itself");

        // How far it rolls from 54 km/h, 12.4 t on gravel. By hand: in neutral only rolling and air slow it down; in gear the engine's drag comes on top, and no brake.
        float Rolls(bool dry, DriverInput input)
        {
            var truck = new Balance(On.Gravel) { V = 15f, Input = input };
            foreach (Wheel w in truck.Wheels) w.AngularSpeed = 15f / truck.Spec.Tyre.Radius;
            truck.Powertrain.Dry = dry;
            return truck.Run(400f, t => t.V < 0.5f).X;
        }
        float mass = v.DesignMass, rolling = RollingOf(On.Gravel, v.Tyre.Pressure) * mass * Mathx.Gravity, air = 0.6f * v.DragArea;
        float byHand = mass / (2f * air) * MathF.Log((rolling + air * 225f) / (rolling + air * 0.25f)), free = Rolls(true, new DriverInput { Mode = GearMode.Neutral }), inGear = Rolls(true, new DriverInput { Drive = 1f }), foot = Rolls(false, new DriverInput()), brakes = Rolls(false, new DriverInput { Drive = -1f });
        check("out of fuel it rolls on, in gear held back by the dead engine and by no brake", MathF.Abs(free / byHand - 1f) < 0.1f && inGear < 0.9f * free && inGear > 5f * brakes && MathF.Abs(inGear / foot - 1f) < 0.1f,
            $"from 54 km/h in neutral {free:0} m, by hand {byHand:0}; in gear {inGear:0}, with fuel and the pedal up {foot:0}; braked {brakes:0}");

        // As long as there is fuel it is the same truck to the bit, whatever the tank is told.
        var a = new Balance(On.Gravel, true, 0.05f);
        var b = new Balance(On.Gravel, true, 0.05f);
        bool same = true;
        var random = new Random(11);
        for (int i = 0; i < 6000; i++)
        {
            if (i % 150 == 0) a.Input = b.Input = new DriverInput { Drive = (float)random.NextDouble() * 2f - 1f, AllWheelDrive = random.Next(2) == 0, DiffLock = random.Next(3) == 0, Mode = (GearMode)random.Next(4) };
            b.Powertrain.Dry = false;
            a.Run(Balance.Dt);
            b.Run(Balance.Dt);
            same &= a.V == b.V && a.Powertrain.Rpm == b.Powertrain.Rpm;
        }
        check("with fuel in the tank no bit changes", same, $"{a.X:0.0} m");

        // How much the consumption in the reference list depends on what is driven.
        told = "";
        foreach (float kmh in new[] { 40f, 50f, 60f, 70f, 80f }) { float each = LitresFor(On.Asphalt, kmh, 0f, out _, out string how); told += $"{kmh:0} km/h {each:0.0} l ({how}); "; }
        Console.WriteLine("FUEL  for 100 km at a steady speed, 12.4 t on asphalt: " + told);
        told = "";
        foreach (float way in new[] { 500f, 1000f, 2000f, 5000f }) { float each = LitresFor(On.Asphalt, 60f, way, out float mean, out _); told += $"every {way:0} m {each:0.0} l, {mean:0} km/h on average; "; }
        Console.WriteLine("FUEL  up to 60 km/h with a stop: " + told);
    }

    /// <summary>Litres for 100 km of the truck with its logs, 12.4 t, held at this speed; with a stop after each <paramref name="between"/> m unless that is 0.</summary>
    private static float LitresFor(Surface ground, float kmh, float between, out float mean, out string how)
    {
        float wanted = kmh / 3.6f, litres = 0f, begun = 0f, started = 0f, time = 0f;
        var truck = new Balance(ground);
        Powertrain p = truck.Powertrain;
        bool counts = false, stopping = false;
        how = "";
        for (int i = 0; i < 400000; i++)
        {
            if (!counts && truck.V > 0.98f * wanted) (counts, begun, started) = (true, truck.X, truck.X);
            if (between > 0f && truck.X - started > between) stopping = true;
            if (stopping && truck.V < 0.3f) (stopping, started) = (false, truck.X);
            truck.Input = new DriverInput { Drive = stopping ? -0.4f : Mathx.Clamp((wanted - truck.V) * 3f, 0f, 1f) };
            truck.Run(Balance.Dt);
            if (!counts) continue;
            time += Balance.Dt;
            litres += FuelUse.Rate(truck.Spec.Powertrain, p.EngineTorque(p.Rpm), p.Rpm, p.EngineLoad) * Balance.Dt / 3600f;
            if (truck.X - begun > 10000f && (between <= 0f || truck.X - started < 1f)) break;
        }
        mean = (truck.X - begun) / time * 3.6f;
        how = $"gear {p.Gear + 1}, {p.Rpm:0} rpm";
        return litres / (truck.X - begun) * 100000f;
    }
}
