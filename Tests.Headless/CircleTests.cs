using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

/// <summary>
/// Reads which class of the game names which other one and looks for circles: classes that know each other, directly or through others.
/// Such classes can no longer be changed, tested or understood alone. The lower one should raise an event instead.
/// </summary>
internal static class CircleTests
{
    // Known and left alone: wheels ask a zone for its mud in every physics step.
    private const string Known = "MudField, SurfaceZone";

    public static void Run(Action<string, bool, string> check, [CallerFilePath] string here = "")
    {
        string folder = Path.Combine(Path.GetDirectoryName(here), "../Assets/Offroad/Runtime");
        Dictionary<string, string> code = Types(Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText));
        string[] circles = Circles(Uses(code));
        check("no classes of the game know each other in a circle, but for the one known", circles.SequenceEqual(new[] { Known }), $"{code.Count} classes; {string.Join("; ", circles)}");

        // The search itself, on made-up classes.
        string One(string name, string body) => "namespace N\n{\n    public class " + name + "\n    {\n" + body + "\n    }\n}\n";
        string[] Of(params string[] files) => Circles(Uses(Types(files)));
        check("the search finds a circle, also through a third class", Of(One("A", "B b;"), One("B", "C c;"), One("C", "string s = $\"{A.Name}\";"), One("D", "A a;")).SequenceEqual(new[] { "A, B, C" }), "");
        check("it takes no notice of comments, texts and members", Of(One("A", "B b; // B"), One("B", "// A\n /* A */ string s = \"A\"; int i = x.A;")).Length == 0, "");
    }

    private static Dictionary<string, string> Types(IEnumerable<string> files)
    {
        var types = new Dictionary<string, string>();
        foreach (string file in files)
        {
            string text = Regex.Replace(file, @"//[^\n]*", "");
            text = Regex.Replace(text, @"/\*.*?\*/", "", RegexOptions.Singleline);
            // Of a text only what stands in braces is code.
            text = Regex.Replace(text, @"""(?:\\.|[^""\\])*""", m => string.Join(" ", Regex.Matches(m.Value, @"\{([^{}]*)\}").Select(b => b.Groups[1].Value)));
            Match[] starts = Regex.Matches(text, @"^    (?:public |internal )?(?:static |sealed |abstract |partial )*(?:class|struct|enum|interface) (\w+)", RegexOptions.Multiline).ToArray();
            for (int i = 0; i < starts.Length; i++)
            {
                int from = starts[i].Index + starts[i].Length, to = i + 1 < starts.Length ? starts[i + 1].Index : text.Length;
                types.TryGetValue(starts[i].Groups[1].Value, out string before);
                types[starts[i].Groups[1].Value] = before + text.Substring(from, to - from);
            }
        }
        return types;
    }

    private static Dictionary<string, HashSet<string>> Uses(Dictionary<string, string> code) => code.ToDictionary(c => c.Key,
        c => Regex.Matches(c.Value, @"(?<![\w.])[A-Z]\w*").Select(m => m.Value).Where(n => n != c.Key && code.ContainsKey(n)).ToHashSet());

    /// <summary>Two classes are in the same circle when each can be reached from the other.</summary>
    private static string[] Circles(Dictionary<string, HashSet<string>> uses)
    {
        var reach = new Dictionary<string, HashSet<string>>();
        foreach (string start in uses.Keys)
        {
            var seen = new HashSet<string>();
            var open = new Stack<string>(uses[start]);
            while (open.Count > 0)
            {
                string at = open.Pop();
                if (!seen.Add(at)) continue;
                foreach (string next in uses[at]) open.Push(next);
            }
            reach[start] = seen;
        }
        return uses.Keys.Where(a => reach[a].Contains(a)).Select(a => string.Join(", ", reach[a].Where(b => reach[b].Contains(a)).OrderBy(b => b, StringComparer.Ordinal))).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToArray();
    }
}
