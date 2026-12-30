using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>Truck parts as data. The parts here are made up for the tests; those of the game are in GaragePartsTests.</summary>
internal static partial class Program
{
    private static PartList MadeUpParts() => new PartList
    {
        All = new[]
        {
            new TruckPart { Id = "engine-strong", Name = "Strong engine", Slot = PartSlot.Engine, Price = 900, Weight = 60f, Needs = "gears-short", Changes = new[] { new PartChange { Value = PartValue.Torque, Factor = 1.2f }, new PartChange { Value = PartValue.Clutch, Factor = 1.2f } } },
            new TruckPart { Id = "engine-too-much", Name = "Too much", Slot = PartSlot.Engine, Price = 1, Changes = new[] { new PartChange { Value = PartValue.Torque, Factor = 9f } } },
            new TruckPart { Id = "gears-short", Name = "Short axles", Slot = PartSlot.Gears, Price = 500, Changes = new[] { new PartChange { Value = PartValue.FinalDrive, Factor = 1.25f } } },
            new TruckPart { Id = "gears-low", Name = "Lower range", Slot = PartSlot.Gears, Price = 300, Changes = new[] { new PartChange { Value = PartValue.LowRange, Factor = 1.3f } } },
            new TruckPart { Id = "winch-strong", Name = "Strong winch", Slot = PartSlot.Winch, Price = 400, Weight = 40f, Changes = new[] { new PartChange { Value = PartValue.WinchPull, Factor = 1.5f } } },
            new TruckPart { Id = "tyres-other", Name = "Tyres of another truck", Slot = PartSlot.Tyres, Price = 0, Fits = new[] { "light-4x4" }, Changes = new[] { new PartChange { Value = PartValue.TyreWidth, Factor = 1.2f } } },
        },
    };

    private static void PartsTests()
    {
        PartList list = MadeUpParts();
        Check("the made-up parts make sense", list.Problems().Count == 0, string.Join(", ", list.Problems()));
        var broken = new Action<PartList>[]
        {
            l => l.All[0].Id = "Engine 1", l => l.All[0].Id = "gears-low", l => l.All[0].Name = " ", l => l.All[0].Slot = (PartSlot)9, l => l.All[0].Price = -2, l => l.All[0].WeightSource = "a friend", l => l.All[0].Changes[0].Source = "http://no", l => l.All[0].Weight = float.NaN, l => l.All[0].Fits = null,
            l => l.All[0].Needs = "nothing", l => l.All[0].Needs = "engine-too-much", l => l.All[0].Changes = null, l => l.All[2].Changes = Array.Empty<PartChange>(), l => l.All[0].Changes[0] = null,
            l => l.All[0].Changes[0].Factor = float.NaN, l => l.All[0].Changes[0].Factor = 0f, l => l.All[0].Changes[0].Value = (PartValue)99, l => l.All[0].Changes[1].Value = PartValue.Torque, l => l.All = null, l => l.All[3] = null,
        };
        int missed = broken.Count(b => { PartList l = MadeUpParts(); b(l); return l.Problems().Count == 0; });
        Check("a list that cannot be is found", missed == 0, $"{broken.Length} ways, {missed} missed");

        List<string> Values(VehicleSpec v) { var all = new List<string>(); VehicleTests.Write(all, "", v); return all; }
        VehicleSpec factory = VehicleTests.Heavy;
        List<string> usual = Values(factory);
        var shop = new Workshop(list, factory);
        Check("without parts it is the truck of the factory", Values(shop.Build()).SequenceEqual(usual), $"{usual.Count} values");

        int money = 1000;
        Check("money is what decides, and says what is missing", shop.Buy("engine-strong", ref money) == null && money == 100 && shop.Buy("gears-short", ref money) == "$400 short" && money == 100 && shop.Buy("engine-strong", ref money) != null
            && shop.Buy("nonsense", ref money) != null && money == 100, $"${money} left");
        Check("a part that needs another waits for it", shop.Fit("engine-strong") == "it needs the Short axles" && shop.In(PartSlot.Engine) == null, shop.Fit("engine-strong"));
        money = 10000;
        foreach (string id in new[] { "gears-short", "gears-low", "winch-strong", "tyres-other", "engine-too-much" }) shop.Buy(id, ref money);
        Check("what is not owned or does not fit is not fitted", new Workshop(list, factory).Fit("gears-low") != null && shop.Fit("tyres-other") == "it does not fit this truck", "");
        Check("nor is what no truck could be built with", shop.Fit("engine-too-much") != null && shop.In(PartSlot.Engine) == null && Values(shop.Build()).SequenceEqual(usual), shop.Fit("engine-too-much"));

        bool fitted = shop.Fit("gears-short") == null && shop.Fit("engine-strong") == null && shop.Fit("winch-strong") == null;
        VehicleSpec built = shop.Build();
        string[] changed = Values(built).Except(usual).Select(l => l.Split('=')[0].Trim()).ToArray();
        int curve = factory.Powertrain.TorqueCurve.Count(t => t != 0f);
        Check("each part changes its own values and no others", fitted && changed.Length == curve + 6 && built.KerbMass == factory.KerbMass + 100f && built.Problems().Count == 0, $"{changed.Length} values: {string.Join(", ", changed.Where(c => !c.Contains("Torque")))} and torque");
        Check("the factory's description stays as it is", Values(factory).SequenceEqual(usual), "");
        Check("what another part needs stays on", shop.TakeOff(PartSlot.Gears) == "the Strong engine needs it" && shop.Fit("gears-low") != null && shop.In(PartSlot.Gears) == "gears-short", "");

        var other = new Workshop(list, factory);
        List<string> lost = other.Restore(shop.Owned.Reverse(), shop.Fitted.Reverse());
        Check("a saved truck comes back the same, in whatever order it is read", lost.Count == 0 && Values(other.Build()).SequenceEqual(Values(built)), string.Join(", ", lost));
        lost = other.Restore(new[] { "gears-low", "gone", null }, new[] { "gone", "gears-low", "winch-strong", null });
        Check("parts that are no more are left out and named", other.In(PartSlot.Gears) == "gears-low" && lost.Contains("gone") && lost.Contains("winch-strong") && !other.Owns("winch-strong"), string.Join(", ", lost));

        for (int i = 0; i < 50; i++) { shop.Fit("engine-strong"); shop.TakeOff(PartSlot.Engine); }
        bool off = new[] { PartSlot.Engine, PartSlot.Gears, PartSlot.Winch, PartSlot.Tyres }.All(s => shop.TakeOff(s) == null);
        Check("with all of them off again it is the truck of the factory, after 50 changes too", off && Values(shop.Build()).SequenceEqual(usual), "");

        // And the driving follows, by the simulation and by nothing else.
        float Fast(string part)
        {
            var w = new Workshop(list, factory);
            int purse = 9999;
            w.Buy(part, ref purse);
            w.Fit(part);
            var rig = new Rig(new Surface(0.85f, 0.7f, 0.012f, 0f));
            rig.Config.FinalDrive = w.Build().Powertrain.FinalDrive;
            rig.Input.Drive = 1f;
            rig.Run(120f);
            return rig.V;
        }
        float normal = Fast("winch-strong"), shorter = Fast("gears-short");
        Check("shorter axles make it slower at the top, by as much as they are shorter", Math.Abs(normal / shorter - 1.25f) < 0.04f, $"{normal * 3.6f:0} and {shorter * 3.6f:0} km/h, {normal / shorter:0.00} times");
    }
}
