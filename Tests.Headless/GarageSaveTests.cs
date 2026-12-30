using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Offroad.Saving;

/// <summary>Fitted parts in a saved game, and reading them before the game is there without touching a file.</summary>
internal static partial class Program
{
    private static void GarageSaveTests()
    {
        var fields = new JsonSerializerOptions { IncludeFields = true };
        SaveData old = JsonSerializer.Deserialize<SaveData>("{\"Version\":1,\"Vehicles\":[{\"Id\":\"truck-1\"},{\"Id\":\"truck-2\",\"Parts\":null},{\"Id\":\"truck-3\",\"Parts\":[\"winch-133\",null,\"\"]}]}", fields);
        SaveRepair.Run(old);
        Check("a save from before the garage has the truck of the factory", old.Vehicles[0].Parts.Length == 0 && old.Vehicles[0].FuelUsed == 0f && old.Vehicles[1].Parts.Length == 0 && old.Vehicles[2].Parts.SequenceEqual(new[] { "winch-133" }), "");

        string folder = Path.Combine(Path.GetTempPath(), "offroad-garage-" + Guid.NewGuid().ToString("N"));
        SaveState Judge(string text) => text.StartsWith("newer") ? SaveState.Newer : text.StartsWith("bad") ? SaveState.Damaged : SaveState.Good;
        // Looked at first, then read as the game does: both have to find the same, and looking has to leave every file as it was.
        bool Alike(string name, Action<SaveFile> make, string expected)
        {
            Directory.CreateDirectory(folder);
            var file = new SaveFile(folder, "progress");
            file.Read(Judge);
            make(file);
            string All() => string.Join("|", Directory.GetFiles(folder).OrderBy(f => f, StringComparer.Ordinal).Select(f => Path.GetFileName(f) + Convert.ToBase64String(File.ReadAllBytes(f)) + File.GetLastWriteTimeUtc(f).Ticks));
            string before = All(), seen = new SaveFile(folder, "progress").Newest(Judge), after = All();
            SaveReading read = new SaveFile(folder, "progress").Read(Judge);
            bool good = before == after && seen == expected && (read.MayWrite ? read.Text == seen : seen == null);
            Directory.Delete(folder, true);
            if (!good) Console.WriteLine($"      {name}: {seen ?? "nothing"}, then {read.Text ?? "nothing"}, files {(before == after ? "untouched" : "CHANGED")}");
            return good;
        }
        void Two(SaveFile f) { f.Write("one"); f.Write("two"); }
        var ways = new (string Name, Action<SaveFile> Make, string Expected)[]
        {
            ("none", f => { }, null), ("two saves", Two, "two"),
            ("the last one damaged", f => { Two(f); File.AppendAllText(f.Main, "x"); }, "one"),
            ("stopped before the end", f => { Two(f); File.Move(f.Main, f.Unfinished); }, "two"),
            ("all damaged", f => { Two(f); File.WriteAllText(f.Main, "?"); File.WriteAllText(f.Backup, "?"); }, null),
            ("from a newer game", f => { f.Write("one"); f.Write("newer"); }, null),
        };
        int right = ways.Count(w => Alike(w.Name, w.Make, w.Expected));
        Check("looking into the save finds what reading finds, and changes no file", right == ways.Length, $"{right} of {ways.Length} ways");
    }
}
