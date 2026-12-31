using System;
using System.Collections.Generic;
using System.Linq;
using Offroad.Core;

/// <summary>The parts the garage on trial offers: that each can be fitted, says what it changes and where that was read, and changes the driving.</summary>
internal static partial class Program
{
    private static readonly PartList GameParts = UnityAsset.Read<PartList>("Content/Parts", "list");

    private static void GaragePartsTests()
    {
        Refused("parts", GameParts.Copy, l => l.Problems(),
            ("no list", l => l.All = null, "empty"), ("a gap", l => l.All[1] = null, "Parts 2 of"), ("one twice", l => l.All[1].Id = l.All[0].Id, "is there twice"),
            ("a source that is no page", l => l.All[0].Changes[0].Source = "somebody said", "Source"), ("a price below nothing", l => l.All[0].Price = -5, "Price"));
        var shared = new List<string>();
        VehicleTests.Shared(GameParts, GameParts.Copy(), "", shared);
        Check("parts: a copy shares nothing", shared.Count == 0, string.Join(", ", shared));

        VehicleSpec factory = VehicleTests.Heavy;
        int money = 1000000;
        Check("parts: none has a price, and none can be bought", GameParts.All.All(p => p.Price == TruckPart.NoPrice && new Workshop(GameParts, factory).Buy(p.Id, ref money) == "it has no price yet") && money == 1000000, "");
        Check("parts: without the trial none can be fitted either", GameParts.All.All(p => new Workshop(GameParts, factory).Fit(p.Id) == "you do not have it"), "");

        // One by one, and all together: each can be built, and all it changes is something the garage shows.
        var wrong = new List<string>();
        var all = new Workshop(GameParts, factory, true);
        foreach (TruckPart part in GameParts.All)
        {
            var shop = new Workshop(GameParts, factory, true);
            string no = shop.Fit(part.Id) ?? all.Fit(part.Id);
            if (no != null) { wrong.Add($"{part.Id}: {no}"); continue; }
            VehicleSpec with = shop.Build();
            var shown = TruckFigures.Of(part.Slot).Where(f => TruckFigures.Get(with, f) != TruckFigures.Get(factory, f)).ToList();
            foreach (PartChange c in part.Changes)
                if (!(TruckFigures.Shows(c.Value) is TruckFigure f) || !shown.Contains(f)) wrong.Add($"{part.Id}: nobody is told about {c.Value}");
            if (part.Weight != 0f && !shown.Contains(TruckFigure.Weight)) wrong.Add($"{part.Id}: nobody is told about the weight");
        }
        Check("parts: each can be fitted, all together too, and all they change is shown", wrong.Count == 0 && all.Build().Problems().Count == 0 && !all.Owned.Any(), string.Join(", ", wrong));
        Check("parts: what was set by judgement is named as that", string.Join(" ", GameParts.All.Where(p => p.Judged).Select(p => p.Id)) == "tyres-395-85-r20 winch-133", string.Join(" ", GameParts.All.Where(p => p.Judged).Select(p => p.Id)));

        // What was read, in the units it was read in.
        VehicleSpec built = all.Build();
        Check("parts: the values are the ones that were read", Math.Abs(built.Tyre.Radius * 2f - 1.176f) < 0.001f && Math.Abs(built.Tyre.Width - 15.3f * 0.0254f) < 0.001f && Math.Abs(built.Powertrain.FinalDrive - 7.49f) < 0.001f
            && Math.Abs(built.Winch.Motor.MaxPull - 30000f * 4.448222f) < 200f, $"{built.Tyre.Radius * 2f:0.000} m, {built.Tyre.Width:0.000} m, {built.Powertrain.FinalDrive:0.00}, {built.Winch.Motor.MaxPull / 1000f:0.0} kN");
        Check("parts: the winch has the power it had", Math.Abs(built.Winch.Motor.MaxPull * built.Winch.Motor.LineSpeed / (factory.Winch.Motor.MaxPull * factory.Winch.Motor.LineSpeed) - 1f) < 0.005f, "");
        float gap = Enumerable.Range(1, built.Axles.Length - 1).Min(i => built.Axles[i - 1].Z - built.Axles[i].Z) - built.Tyre.Radius * 2f;
        Check("parts: the larger tyres do not touch each other", gap > 0.1f, $"{gap * 100f:0} cm between them");

        var tried = all.Copy();
        tried.TakeOff(PartSlot.Tyres);
        Check("trying something on a copy leaves the truck as it is", tried.In(PartSlot.Tyres) == null && all.In(PartSlot.Tyres) == "tyres-395-85-r20" && tried.In(PartSlot.Winch) == "winch-133", "");

        // And the simulation drives with it.
        float Fast(VehicleSpec v)
        {
            var rig = new Rig(new Surface(0.85f, 0.7f, 0.012f, 0f));
            rig.Config.FinalDrive = v.Powertrain.FinalDrive;
            rig.Input.Drive = 1f;
            return rig.Run(120f).V;
        }
        float usual = Fast(factory), shorter = Fast(built);
        Check("parts: the shorter axles are slower at the top", Math.Abs(usual / shorter - 7.49f / 6.5f) < 0.04f, $"{usual * 3.6f:0} and {shorter * 3.6f:0} km/h");

        // Hooked to something that does not give way: pulls until it stalls, and rests there.
        (float Most, float Shake) Stall(VehicleSpec v)
        {
            var winch = new WinchModel(v.Winch.Motor);
            winch.Hook(20f);
            float low = float.MaxValue, high = 0f;
            for (int i = 0; i < 2000; i++)
            {
                winch.Step(20f, 0f, 1f, 0.01f);
                if (i >= 1900) { low = MathF.Min(low, winch.Tension); high = MathF.Max(high, winch.Tension); }
            }
            return (high, high - low);
        }
        (float was, float shakes) = Stall(factory);
        (float now, float shakesNow) = Stall(built);
        Check("parts: the stronger winch pulls as much more as it says, and as evenly", Math.Abs(now / was - 1.3345f) < 0.02f && shakesNow <= shakes + 500f, $"{was / 1000f:0.0} and {now / 1000f:0.0} kN, {shakes:0} and {shakesNow:0} N up and down");
    }
}
