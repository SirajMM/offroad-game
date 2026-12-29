using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Offroad.Core;

/// <summary>Reads the trucks the game uses, straight from Unity's asset files, and checks their descriptions.</summary>
internal static class VehicleTests
{
    /// <summary>The truck of the game. Everything that needs a truck in these tests uses these values, so there is only one place for them.</summary>
    public static readonly VehicleSpec Heavy = Read("Heavy6x6");

    private const BindingFlags Fields = BindingFlags.Public | BindingFlags.Instance;

    private static string Folder([System.Runtime.CompilerServices.CallerFilePath] string file = "") => Path.GetDirectoryName(file);

    public static void Run(Action<string, bool, string> check)
    {
        // The list was written by the built truck before its values moved out of the code. A change of it is a change of the driving.
        string[] list = File.ReadAllLines(Path.Combine(Folder(), "heavy-6x6.values.txt"));
        var now = new List<string>();
        Write(now, "", Heavy);
        now.RemoveAll(l => l.StartsWith("Id =") || l.StartsWith("Name ="));
        string[] gone = list.Except(now).ToArray(), added = now.Except(list).ToArray();
        check("the truck has exactly the values it had in the code", gone.Length == 0 && added.Length == 0 && now.Count == list.Length, $"{now.Count} values{string.Join("", gone.Select(l => "; was " + l))}{string.Join("", added.Select(l => "; is " + l))}");

        string folder = Path.Combine(Folder(), "../Assets/Offroad/Vehicles");
        VehicleSpec[] all = Directory.GetFiles(folder, "*.asset").Select(f => Read(Path.GetFileNameWithoutExtension(f))).ToArray();
        string wrong = string.Join("; ", all.SelectMany(v => v.Problems().Select(p => v.Id + " " + p)));
        check("a truck can be built from every description", all.Length > 0 && wrong == "", $"{string.Join(", ", all.Select(v => v.Id))}{wrong}");
        check("no two have the same ID, and saved games find theirs", all.Select(v => v.Id).Distinct().Count() == all.Length && all.Any(v => v.Id == "heavy-6x6"), "");

        VehicleSpec copy = Heavy.Copy();
        var shared = new List<string>();
        int parts = Shared(Heavy, copy, "", shared);
        var copied = new List<string>();
        Write(copied, "", copy);
        check("a copy is the same and shares nothing", shared.Count == 0 && copied.Where(l => !l.StartsWith("Id") && !l.StartsWith("Name")).SequenceEqual(now), $"{parts} parts{string.Join("", shared.Select(s => ", shared: " + s))}");

        // Every single number, one after the other.
        var missed = new List<string>();
        int tried = 0;
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -1e9f })
            tried = Spoil(bad, missed);
        check("a number that cannot be is found, wherever it is", missed.Count == 0 && tried > 100, $"{tried} numbers, 3 ways{string.Join("", missed.Select(m => ", missed: " + m))}");

        int found = 0;
        var not = new List<string>();
        void Broken(string what, Action<VehicleSpec> change, string expected)
        {
            VehicleSpec v = Heavy.Copy();
            change(v);
            if (v.Problems().Any(p => p.StartsWith(expected))) found++; else not.Add(what);
        }
        Broken("nothing in it", v => { v.Tyre = null; }, "a whole part");
        Broken("no ID", v => v.Id = "", "Id");
        Broken("an ID with a space", v => v.Id = "heavy 6x6", "Id");
        Broken("one axle", v => v.Axles = new[] { v.Axles[0] }, "Axles");
        Broken("axles from back to front", v => Array.Reverse(v.Axles), "Axles[1].Z");
        Broken("no steering axle", v => v.Axles[0].Steer = 0f, "Axles: none steers");
        Broken("nothing driven", v => { foreach (AxleSpec a in v.Axles) a.Drive.AlwaysDriven = false; }, "Axles: none is always driven");
        Broken("no parking brake", v => { foreach (AxleSpec a in v.Axles) a.Drive.Handbrake = false; }, "Axles: none has a parking brake");
        Broken("balance in front of the wheels", v => v.CentreOfMass.Z = 3f, "CentreOfMass");
        Broken("springs too weak for the truck itself", v => v.DesignMass = 9000f, "DesignMass");
        Broken("a clutch weaker than the engine", v => v.Powertrain.ClutchTorque = 800f, "Powertrain.ClutchTorque");
        Broken("gears in the wrong order", v => Array.Reverse(v.Powertrain.Gears), "Powertrain.Gears:");
        Broken("gears too far apart", v => v.Powertrain.Gears[1] = 3f, "Powertrain.Gears[1]");
        Broken("no gears", v => v.Powertrain.Gears = new float[0], "Powertrain.Gears:");
        Broken("a winch that slips before it stalls", v => v.Winch.Motor.MaxHold = 90000f, "Winch.Motor.MaxHold");
        check("descriptions no truck can be built from are refused", not.Count == 0, $"{found} kinds{string.Join("", not.Select(n => ", not: " + n))}");
    }

    private static int Spoil(float bad, List<string> missed)
    {
        int count = 0;
        while (true)
        {
            VehicleSpec v = Heavy.Copy();
            int left = count;
            string name = Set(v, "", bad, ref left);
            if (name == null) return count;
            if (v.Problems().Count == 0) missed.Add($"{name} = {bad}");
            count++;
        }
    }

    /// <summary>Puts a value into the number with this place in the order, and says which that was.</summary>
    private static string Set(object thing, string path, float value, ref int left)
    {
        if (thing is Array list)
        {
            for (int i = 0; i < list.Length; i++)
            {
                if (list.GetValue(i) is float) { if (left-- == 0) { list.SetValue(value, i); return $"{path}[{i}]"; } continue; }
                string inside = Set(list.GetValue(i), $"{path}[{i}]", value, ref left);
                if (inside != null) return inside;
            }
            return null;
        }
        foreach (FieldInfo field in thing.GetType().GetFields(Fields))
        {
            if (field.FieldType == typeof(float)) { if (left-- == 0) { field.SetValue(thing, value); return path + "." + field.Name; } continue; }
            if (field.FieldType == typeof(string) || field.FieldType == typeof(bool) || field.FieldType == typeof(int)) continue;
            object part = field.GetValue(thing);
            string inside = Set(part, path + "." + field.Name, value, ref left);
            if (inside == null) continue;
            field.SetValue(thing, part); // a struct came out as a copy
            return inside;
        }
        return null;
    }

    private static int Shared(object a, object b, string path, List<string> shared)
    {
        if (a is string || a.GetType().IsPrimitive) return 0;
        int count = 1;
        if (!a.GetType().IsValueType && ReferenceEquals(a, b)) shared.Add(path);
        if (a is Array list) { for (int i = 0; i < list.Length; i++) count += Shared(list.GetValue(i), ((Array)b).GetValue(i), $"{path}[{i}]", shared); return count; }
        foreach (FieldInfo field in a.GetType().GetFields(Fields)) count += Shared(field.GetValue(a), field.GetValue(b), path + "." + field.Name, shared);
        return count;
    }

    private static void Write(List<string> lines, string path, object value)
    {
        if (value is string || value.GetType().IsPrimitive) lines.Add($"{path} = {(value is float f ? f.ToString("R", CultureInfo.InvariantCulture) : Convert.ToString(value, CultureInfo.InvariantCulture))}");
        else if (value is Array list) for (int i = 0; i < list.Length; i++) Write(lines, $"{path}[{i}]", list.GetValue(i));
        else foreach (FieldInfo field in value.GetType().GetFields(Fields)) Write(lines, path == "" ? field.Name : path + "." + field.Name, field.GetValue(value));
    }

    /// <summary>
    /// Reads the part of Unity's text format that a description needs: names, numbers, lists. Strict on purpose: a name the class does
    /// not know, or a field that is not in the file, is an error, because Unity would drop or empty it without a word.
    /// </summary>
    public static VehicleSpec Read(string name)
    {
        string[] lines = File.ReadAllLines(Path.Combine(Folder(), "../Assets/Offroad/Vehicles", name + ".asset"));
        int at = Array.IndexOf(lines, "  spec:") + 1;
        if (at == 0) throw new FormatException(name + " has no description");
        var spec = (VehicleSpec)Block(typeof(VehicleSpec), lines, ref at, 4, name);
        if (at != lines.Length) throw new FormatException($"{name}, line {at + 1}: {lines[at]}");
        return spec;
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
                while (at < lines.Length && Indent(lines[at]) == indent && lines[at].TrimStart().StartsWith("- "))
                {
                    string first = lines[at].TrimStart().Substring(2);
                    if (part == typeof(float)) { list.Add(Simple(part, first)); at++; continue; }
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
        return null;
    }
}
