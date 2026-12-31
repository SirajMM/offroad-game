using System;
using System.Collections.Generic;
using Offroad.Core;

/// <summary>Gears that the driver holds, on the truck of the reference data on a straight road.</summary>
internal static partial class Program
{
    private static void GearsByHand(Action<string, bool, string> check)
    {
        PowertrainConfig c = VehicleTests.Heavy.Powertrain;
        List<float> Drive(Func<int, int> hold, float drive, float seconds, out Balance truck)
        {
            var way = new List<float>();
            truck = new Balance(On.Gravel);
            for (int i = 0; i < seconds * 100f; i++)
            {
                truck.Input = new DriverInput { Drive = drive, AllWheelDrive = true, Hold = hold(i) };
                truck.Run(Balance.Dt);
                way.Add(truck.V);
                way.Add(truck.Powertrain.Rpm);
                way.Add(truck.Powertrain.Gear);
            }
            return way;
        }
        Balance held = null;
        List<float> itself = Drive(_ => 0, 1f, 20f, out Balance auto);
        Drive(_ => 2, 1f, 20f, out held);
        check("a gear that is held stays in, up to the limit of the engine", held.Powertrain.Gear == 1 && auto.Powertrain.Gear > 1 && held.Powertrain.Rpm <= c.MaxRpm * 1.02f && held.V < auto.V, $"gear 2: {held.V * 3.6f:0} km/h at {held.Powertrain.Rpm:0} rpm; by itself gear {auto.Powertrain.Gear + 1}, {auto.V * 3.6f:0} km/h");

        // At full speed the lowest gear is asked for: it must wait.
        float most = 0f, wentIn = -1f, alone = 0f;
        int each = 0;
        var fast = new Balance(On.Gravel);
        for (int i = 0; i < 9000; i++)
        {
            fast.Input = i < 5000 ? new DriverInput { Drive = 1f } : new DriverInput { Drive = 0f, Hold = 1 }; // foot off, no brake
            int before = fast.Powertrain.Gear;
            fast.Run(Balance.Dt);
            if (i < 5000) continue;
            most = MathF.Max(most, fast.Powertrain.Rpm);
            if (before != fast.Powertrain.Gear) each++;
            if (before != 0 && fast.Powertrain.Gear == 0) wentIn = fast.V;
        }
        var rolls = new Balance(On.Gravel);
        for (int i = 0; i < 9000; i++) { rolls.Input = i < 5000 ? new DriverInput { Drive = 1f } : new DriverInput(); rolls.Run(Balance.Dt); }
        alone = rolls.V;
        check("a low gear at speed goes in step by step, as the engine can take it, and brakes the truck", wentIn > 1f && each == 4 && most < c.MaxRpm * 1.05f && fast.V < 0.6f * alone,
            $"in at {wentIn * 3.6f:0.0} km/h, engine {most:0} rpm at most; after 40 s {fast.V * 3.6f:0} km/h, by itself {alone * 3.6f:0}");

        Drive(_ => 99, 1f, 10f, out Balance wild);
        check("a gear there is not becomes the highest, a negative one the gearbox's own", wild.Powertrain.Gear == c.Gears.Length - 1 && new DriverInput { Hold = -5 }.Checked().Hold == 0, "");
        List<float> neutral = Drive(_ => 0, 1f, 20f, out _);
        bool same = itself.Count == neutral.Count;
        for (int i = 0; same && i < itself.Count; i++) same = itself[i] == neutral[i];
        var low = new Balance(On.Gravel) { Input = new DriverInput { Drive = 1f, Mode = GearMode.Low, Hold = 5 } };
        low.Run(5f);
        check("in low range it means nothing", same && low.Powertrain.Gear == 0, "");
    }
}
