using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Offroad.Core;

/// <summary>The borders around the simulation: commands are checked where they arrive, and who only shows something only reads the copy.</summary>
internal static class BorderTests
{
    // Who may touch the moving parts and the body. Everybody else reads TruckController.State.
    private static readonly string[] Simulation = { "TruckController", "TruckController.Giving", "TruckController.Axles", "GivingWeight", "TruckController.Driverless", "TrailerController", "TrailerController.Giving", "InWater", "Winch", "VehicleBuilder" };
    // Reads the parts themselves, because it has to put them back exactly.
    private static readonly string[] Saves = { "GameSave" };

    public static void Run(Action<string, bool, string> check, [CallerFilePath] string here = "")
    {
        var wild = new DriverInput { Drive = float.NaN, Mode = (GearMode)77, DiffLock = true }.Checked();
        check("a command that is not a number is none", wild.Drive == 0f && wild.Mode == GearMode.Auto && wild.DiffLock, $"{wild.Drive}, {wild.Mode}");
        check("a command out of range stops at the end", new DriverInput { Drive = 1e30f }.Checked().Drive == 1f && new DriverInput { Drive = float.NegativeInfinity }.Checked().Drive == -1f, "");
        bool same = true;
        for (int i = -100; i <= 100; i++) same &= new DriverInput { Drive = i / 100f, Mode = (GearMode)((i + 100) % 4) }.Checked().Equals(new DriverInput { Drive = i / 100f, Mode = (GearMode)((i + 100) % 4) });
        check("a sensible command passes unchanged", same, "");

        var labels = new[] { (GearMode.Auto, false, 3, "3"), (GearMode.Auto, true, 1, "R"), (GearMode.Low, true, 1, "RL"), (GearMode.Low, false, 1, "L"), (GearMode.High, false, 2, "H"), (GearMode.Neutral, true, 1, "N") };
        check("the gear is shown as a driver reads it", labels.All(l => new TruckState { Mode = l.Item1, Reversing = l.Item2, Gear = l.Item3 }.GearLabel == l.Item4), "");

        string folder = Path.Combine(Path.GetDirectoryName(here), "../Assets/Offroad/Runtime");
        var code = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).ToDictionary(Path.GetFileNameWithoutExtension, f => Regex.Replace(File.ReadAllText(f), @"//[^\n]*", ""));
        string[] Who(string pattern, string[] allowed) => code.Where(c => !allowed.Contains(c.Key) && Regex.IsMatch(c.Value, pattern)).Select(c => c.Key).OrderBy(n => n).ToArray();

        string[] parts = Who(@"\.(Wheels|Powertrain)\b", Simulation.Concat(Saves).ToArray());
        check("who shows something reads the copy, not the moving parts", parts.Length == 0, string.Join(", ", parts));
        // The bed gives cargo that falls off a body of its own; the truck's it only reads.
        string[] pushes = Who(@"\.Add(Relative)?(Force|Torque)|\.(linearVelocity|angularVelocity|mass|centerOfMass|inertiaTensor)\s*[-+*/]?=[^=]", Simulation.Append("CargoBed").ToArray());
        string bed = code["CargoBed"];
        int start = bed.IndexOf("AddComponent<Rigidbody>");
        if (start < 0 || Regex.IsMatch(bed.Substring(0, start), @"\.(mass|linearVelocity)\s*=[^=]")) pushes = pushes.Append("CargoBed").ToArray();
        check("only the simulation pushes the truck", pushes.Length == 0, string.Join(", ", pushes));
        check("the search finds something at all", Who(@"\.State\b", Array.Empty<string>()).Length > 1 && Simulation.All(code.ContainsKey), "");
    }
}
