using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;

/// <summary>
/// Reads the part of Unity's text format that a description needs: names, numbers, lists. Strict on purpose: a name the class does
/// not know, or a field that is not in the file, is an error, because Unity would drop or empty it without a word.
/// </summary>
internal static class UnityAsset
{
    private const BindingFlags Fields = BindingFlags.Public | BindingFlags.Instance;

    private static string Folder([System.Runtime.CompilerServices.CallerFilePath] string file = "") => Path.GetDirectoryName(file);

    /// <param name="name">In Assets/Offroad, without its ending.</param>
    /// <param name="field">The one field of the asset, which has to be the last thing in the file.</param>
    public static T Read<T>(string name, string field)
    {
        string[] lines = File.ReadAllLines(Path.Combine(Folder(), "../Assets/Offroad", name + ".asset"));
        int at = Array.IndexOf(lines, $"  {field}:") + 1;
        if (at == 0) throw new FormatException($"{name} has no {field}");
        var thing = (T)Block(typeof(T), lines, ref at, 4, name);
        if (at != lines.Length) throw new FormatException($"{name}, line {at + 1}: {lines[at]}");
        return thing;
    }

    private static int Indent(string line) => line.Length - line.TrimStart().Length;

    private static object Block(Type type, string[] lines, ref int at, int indent, string path)
    {
        object thing = Activator.CreateInstance(type);
        var open = type.GetFields(Fields).ToDictionary(f => f.Name);
        while (at < lines.Length && Indent(lines[at]) == indent && !lines[at].TrimStart().StartsWith("- "))
        {
            string[] pair = lines[at].Trim().Split(new[] { ':' }, 2);
            if (!open.Remove(pair[0], out FieldInfo field)) throw new FormatException($"{path} has no {pair[0]}, or has it twice");
            string text = pair[1].Trim(), inside = path + "." + pair[0];
            at++;
            Type kind = field.FieldType;
            object value = Simple(kind, text);
            if (value == null && kind.IsArray)
            {
                Type part = kind.GetElementType();
                var list = new ArrayList();
                if (text != "" && text != "[]") throw new FormatException($"{inside}: {text}");
                while (at < lines.Length && Indent(lines[at]) == indent && lines[at].TrimStart().StartsWith("- "))
                {
                    string first = lines[at].TrimStart().Substring(2);
                    if (part == typeof(float) || part == typeof(string)) { list.Add(Simple(part, first)); at++; continue; }
                    lines[at] = new string(' ', indent + 2) + first;
                    list.Add(Block(part, lines, ref at, indent + 2, inside));
                }
                value = list.ToArray(part);
            }
            field.SetValue(thing, value ?? Block(kind, lines, ref at, indent + 2, inside));
        }
        if (open.Count > 0) throw new FormatException($"{path} lacks {string.Join(", ", open.Keys)}");
        return thing;
    }

    private static object Simple(Type type, string text)
    {
        if (type == typeof(string)) return text;
        if (type == typeof(float)) return float.Parse(text, CultureInfo.InvariantCulture);
        if (type == typeof(int)) return int.Parse(text, CultureInfo.InvariantCulture);
        if (type == typeof(bool)) return text == "1";
        if (type.IsEnum) return Enum.ToObject(type, int.Parse(text, CultureInfo.InvariantCulture));
        return null;
    }
}
