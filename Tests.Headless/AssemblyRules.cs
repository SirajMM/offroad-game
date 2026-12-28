using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>Reads the assembly definitions and sources: who may use what, and that test code stays out of the game.</summary>
internal static class AssemblyRules
{
    private static string _code;

    public static void Run(Action<string, bool, string> check, [CallerFilePath] string here = "")
    {
        _code = Path.Combine(Path.GetDirectoryName(here), "../Assets/Offroad");
        JsonElement core = Definition("Core"), saving = Definition("Saving"), runtime = Definition("Runtime"), tools = Definition("DevTools"), editor = Definition("Editor");

        check("Core uses no Unity and no other assembly", core.GetProperty("noEngineReferences").GetBoolean() && List(core, "references").Length == 0,
            string.Join(", ", List(core, "references")));
        string[] own = List(runtime, "references").Where(r => r.StartsWith("Offroad.")).ToArray();
        check("the game uses Core and Saving and no test or editor assembly", own.Length == 2 && own.Contains("Offroad.Core") && own.Contains("Offroad.Saving"), string.Join(", ", own));
        check("Saving uses no Unity and only Core", saving.GetProperty("noEngineReferences").GetBoolean() && List(saving, "references").SequenceEqual(new[] { "Offroad.Core" }),
            string.Join(", ", List(saving, "references")));
        string rule = string.Join(", ", List(tools, "defineConstraints"));
        check("test code is only in the editor and in development builds", rule == "UNITY_EDITOR || DEVELOPMENT_BUILD", rule);
        string platforms = string.Join(", ", List(editor, "includePlatforms"));
        check("editor code is only in the editor", platforms == "Editor", platforms);

        string[] names = Sources("DevTools").SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\b(?:class|struct|enum) (\w+)").Select(m => m.Groups[1].Value)).Distinct().ToArray();
        string[] uses = Sources("Core").Concat(Sources("Saving")).Concat(Sources("Runtime"))
            .Where(f => File.ReadLines(f).Any(l => Regex.IsMatch(l.Split("//")[0], @"\b(" + string.Join("|", names) + @")\b"))).Select(Path.GetFileName).ToArray();
        check("the game does not name its tests", names.Contains("DriveCheck") && names.Contains("CheckMode") && uses.Length == 0, string.Join(", ", uses));
    }

    private static string[] Sources(string folder) => Directory.GetFiles(Path.Combine(_code, folder), "*.cs", SearchOption.AllDirectories);
    private static JsonElement Definition(string name) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(_code, name, $"Offroad.{name}.asmdef"))).RootElement;
    private static string[] List(JsonElement e, string name) =>
        e.TryGetProperty(name, out JsonElement list) ? list.EnumerateArray().Select(x => x.GetString()).ToArray() : Array.Empty<string>();
}
