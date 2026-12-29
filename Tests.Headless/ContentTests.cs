using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Offroad.Core;

/// <summary>Holds jobs, cargo, places and ground, and all that is worked out from them, against a list written before they moved out of the code.</summary>
internal static partial class Program
{
    private const string ContentList = "content.values.txt";

    private static readonly CargoList Cargos = UnityAsset.Read<CargoList>("Content/Cargo", "list");
    private static readonly WorkList Works = UnityAsset.Read<WorkList>("Content/Work", "list");
    private static void ContentTests()
    {
        string[] was = File.ReadAllLines(Path.Combine(Path.GetDirectoryName(Here()), ContentList)).Where(l => !l.StartsWith("#")).ToArray();
        List<string> now = Content();
        // Sums of bits only mean something where sine and the like round as they did when the list was written.
        bool exact = was[0] == now[0];
        var differs = new List<string>();
        for (int i = 1; i < Math.Max(was.Length, now.Count); i++)
            if (i >= was.Length || i >= now.Count || (exact ? was[i] != now[i] : !Close(was[i], now[i]))) differs.Add($"; was {(i < was.Length ? was[i] : "nothing")}; is {(i < now.Count ? now[i] : "nothing")}");
        Check("jobs, cargo, places and ground are what they were in the code", differs.Count == 0, $"{now.Count} lines, {(exact ? "to the bit" : "another maths library: numbers close, sums left out")}{string.Join("", differs.Take(5))}");
    }

    /// <summary>What cannot be is refused, with a word that tells what it is.</summary>
    private static void Refused<T>(string name, Func<T> fresh, Func<T, List<string>> problems, params (string What, Action<T> Change, string Expected)[] cases)
    {
        List<string> none = problems(fresh());
        var not = new List<string>();
        foreach ((string what, Action<T> change, string expected) in cases)
        {
            T thing = fresh();
            change(thing);
            List<string> found = problems(thing);
            if (!found.Any(p => p.Contains(expected))) not.Add($"{what} ({string.Join("; ", found)})");
        }
        int numbers = 0;
        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, -1e9f }) numbers = VehicleTests.Spoil(fresh, problems, bad, not);
        Check($"{name}: the game's list is right, wrong ones are refused", none.Count == 0 && not.Count == 0, $"{cases.Length} kinds, {numbers} numbers in 3 ways{string.Join("", none.Select(n => ", WRONG: " + n))}{string.Join("", not.Select(n => ", NOT REFUSED: " + n))}");
    }

    private static void CargoTests()
    {
        Refused("cargo", Cargos.Copy, c => c.Problems(),
            ("no list", c => c.All = null, "empty"), ("an empty list", c => c.All = new Cargo[0], "empty"), ("a gap", c => c.All[2] = null, "Cargo 3 of 6"),
            ("no ID", c => c.All[0].Id = "", "Cargo 1 of 6, Id"), ("an ID with a capital", c => c.All[1].Id = "Supplies", "Cargo 2 of 6, Id"), ("an ID twice", c => c.All[1].Id = "logs", "logs is there twice"),
            ("no name", c => c.All[0].Name = " ", "logs: Name"), ("a look that does not exist", c => c.All[0].Kind = (CargoKind)9, "logs: Kind"),
            ("no weight", c => c.All[3].Mass = 0f, "fuel-drums: Mass"), ("under the bed", c => c.All[3].Height = 0f, "fuel-drums: Height"));
        var shared = new List<string>();
        VehicleTests.Shared(Cargos, Cargos.Copy(), "", shared);
        Check("cargo: a copy shares nothing, and unknown ones are not found", shared.Count == 0 && Cargos.Find("nothing") == null && Cargos.Find("logs") != null, string.Join(", ", shared));
    }

    private static void WorkTests()
    {
        Land land = Land.Create(On.List);
        Refused("work", Works.Copy, w => w.Problems(land, Cargos),
            ("no places", w => w.Places = null, "Places: the list is empty"), ("no jobs", w => w.Jobs = new JobSpec[0], "Jobs: the list is empty"), ("a gap", w => w.Jobs[7] = null, "Jobs 8 of 8"),
            ("a job twice", w => w.Jobs[1].Id = "supplies-camp", "supplies-camp is there twice"), ("a place twice", w => w.Places[1].Id = "depot", "depot is there twice"), ("an ID with a space", w => w.Places[1].Id = "logging camp", "Places 2 of 5, Id"),
            ("a job without a name", w => w.Jobs[0].Name = "", "supplies-camp: Name"), ("a place without a name", w => w.Places[2].Name = null, "quarry: Name"), ("buildings that do not exist", w => w.Places[0].Kind = (PlaceKind)5, "depot: Kind"),
            ("an unknown route", w => w.Places[1].Route = "Forest Track", "logging-camp: Route"), ("a place in the hills", w => w.Places[0].X = land.FlatMaxX + 1f, "depot: X, Z"), ("two places at one lay-by", w => w.Places[1].Route = "rock-canyon", "quarry: too close to logging-camp"),
            ("an unknown cargo", w => w.Jobs[4].Cargo = "radios", "radio-ridge: Cargo"), ("an unknown start", w => w.Jobs[4].From = "Depot", "radio-ridge: From"), ("an unknown goal", w => w.Jobs[4].To = "", "radio-ridge: To"), ("nowhere to go", w => w.Jobs[4].To = "depot", "radio-ridge: From and To"));
        var shared = new List<string>();
        VehicleTests.Shared(Works, Works.Copy(), "", shared);
        Check("work: a copy shares nothing", shared.Count == 0, string.Join(", ", shared));

        // Another name on the screen, another order of places: nothing else changes.
        WorkList other = Works.Copy();
        foreach (PlaceSpec p in other.Places) p.Name = "Elsewhere";
        Array.Reverse(other.Places);
        Jobs was = new Jobs(land, Cargos, Works), now = new Jobs(land, Cargos, other);
        Check("work: names on the screen and the order of places do not matter", was.All.Zip(now.All, (a, b) => a.Id == b.Id && a.From.Id == b.From.Id && a.To.Kind == b.To.Kind && a.From.X == b.From.X && a.To.Z == b.To.Z && a.Distance == b.Distance && a.Pay == b.Pay && a.Par == b.Par && a.Bonus == b.Bonus).All(same => same), $"{now.All.Length} jobs");
    }

    private static void GroundTests()
    {
        Refused("grounds", On.List.Copy, g => g.Problems(),
            ("no list", g => g.All = null, "Grounds: the list is empty"), ("a gap", g => g.All[3] = null, "Grounds 4 of 12"), ("one twice", g => g.All[11].Id = "snow", "snow is there twice"), ("an ID with an underscore", g => g.All[9].Id = "deep_mud", "Grounds 10 of 12, Id"),
            ("one the map needs is gone", g => g.All = g.All.Where(a => a.Id != "sand").ToArray(), "there is no sand"), ("more grip when sliding", g => g.All[0].Surface.SlideRatio = 1.01f, "asphalt: SlideRatio"),
            ("no grip", g => g.All[11].Surface.Grip = 0f, "ice: Grip"), ("a bottomless swamp", g => g.All[9].Surface.SinkDepth = 3f, "deep-mud: SinkDepth"));
        var shared = new List<string>();
        VehicleTests.Shared(On.List, On.List.Copy(), "", shared);
        Check("grounds: a copy shares nothing", shared.Count == 0, string.Join(", ", shared));
        // The ground shader is given this number.
        Check("the order of the roads is the one the shader knows", string.Join(" ", Enum.GetNames(typeof(Ground))) == "Earth Gravel Rock Sand WetEarth", "");
    }

    private static bool Close(string a, string b)
    {
        string[] x = a.Split(' '), y = b.Split(' ');
        if (x.Length != y.Length) return false;
        for (int i = 0; i < x.Length; i++)
        {
            string p = x[i].TrimEnd(',', ':'), q = y[i].TrimEnd(',', ':');
            if (p == q || (p.Length == 16 && q.Length == 16 && ulong.TryParse(p, NumberStyles.HexNumber, null, out _))) continue;
            if (!float.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out float m) || !float.TryParse(q, NumberStyles.Float, CultureInfo.InvariantCulture, out float n)
                || MathF.Abs(m - n) > 0.001f * MathF.Max(1f, MathF.Abs(m))) return false;
        }
        return true;
    }

    private static string Here([System.Runtime.CompilerServices.CallerFilePath] string file = "") => file;

    /// <summary>Numbers are written so that they read back as the same bits; long runs are summed up in a number of their own.</summary>
    private static List<string> Content()
    {
        var lines = new List<string>();
        void Line(FormattableString text) => lines.Add(FormattableString.Invariant(text));
        string N(float v) => v.ToString("R", CultureInfo.InvariantCulture);
        ulong sum = 0;
        void Fresh() => sum = 14695981039346656037UL;
        void Add(float v) { foreach (byte b in BitConverter.GetBytes(v)) sum = (sum ^ b) * 1099511628211UL; }

        Fresh();
        for (int i = 1; i <= 20000; i++) { float v = i * 0.00137f; Add(MathF.Sin(v)); Add(MathF.Cos(v)); Add(MathF.Exp(-v)); Add(MathF.Pow(v, 1.37f)); Add(MathF.Atan(v)); }
        Line($"maths {sum:x16}");

        foreach (Cargo c in Cargos.All)
        {
            Line($"cargo {c.Id}: {c.Name}, {c.Kind}, mass {N(c.Mass)}, height {N(c.Height)}, fragility {N(c.Fragility)}");
            // A rough ride: sways, brakes and bumps, some a little beyond what the lashings take.
            var state = new CargoState(c);
            Fresh();
            float half = 0f;
            for (int i = 0; i < 2000; i++)
            {
                float t = i * 0.01f;
                state.Step(0.7f * MathF.Sin(t * 1.3f), 0.53f * MathF.Sin(t * 0.7f), 1f + 1.25f * MathF.Sin(t * 5f), 0.01f);
                Add(state.Condition); Add(state.Strain);
                if (i == 1000) half = state.Condition;
            }
            Line($"ride {c.Id}: {N(half)} after 10 s, {N(state.Condition)} after 20 s, lost {state.Lost}, all steps {sum:x16}");
        }

        Land land = Land.Create(On.List);
        var jobs = new Jobs(land, Cargos, Works);
        for (int i = 0; i < jobs.Stops.Length; i++)
        {
            Stop s = jobs.Stops[i];
            Line($"place {s.Id}: {s.Name}, route {(s.Route < 0 ? "none" : land.Routes[s.Route].Id)}, along {N(s.Along)}, at {N(s.X)} {N(s.Z)}");
        }
        for (int i = 0; i < jobs.All.Length; i++)
        {
            Job j = jobs.All[i];
            Fresh();
            foreach (Jobs.Way w in jobs.Path(j.From.X, j.From.Z, j.From.Route, j.From.Along, j.To)) { Add(w.X); Add(w.Z); Add(w.Route); }
            Line($"job {i} {j.Id}: {j.Name}, {j.Cargo.Id}, {j.From.Id} to {j.To.Id}, {N(j.Distance)} m, par {N(j.Par)}, pay {j.Pay}, bonus {j.Bonus}, way {sum:x16}");
        }

        foreach (Ground g in (Ground[])Enum.GetValues(typeof(Ground))) Line($"road {(int)g}: {g}, {Name(land.Grounds.Of(g))}");
        foreach (GroundType ground in On.List.All)
        {
            string id = ground.Id;
            Surface s = ground.Surface;
            Line($"ground {id}: grip {N(s.Grip)}, sliding {N(s.SlideRatio)}, rolling {N(s.RollingResistance)}, sinks {N(s.SinkDepth)}");
            // Drives off, with a push from the side, and brakes.
            var rig = new Rig(s) { Input = new DriverInput { Drive = 1f, AllWheelDrive = true }, SidePush = 2000f };
            Fresh();
            for (int i = 0; i < 1500; i++)
            {
                if (i == 1000) rig.Input = new DriverInput { Drive = -1f, AllWheelDrive = true };
                rig.Run(Rig.Dt);
                Add(rig.X); Add(rig.V); Add(rig.SideX); Add(rig.Powertrain.Rpm); Add(rig.Wheels[5].Sink);
            }
            Line($"drive on {id}: {N(rig.X)} m, {N(rig.V)} m/s, all steps {sum:x16}");
        }

        var count = new SortedDictionary<string, int>(StringComparer.Ordinal);
        Fresh();
        for (float z = land.MinZ; z <= land.MaxZ; z += 1f)
        for (float x = land.MinX; x <= land.MaxX; x += 1f)
        {
            Surface s = land.SurfaceAt(x, z);
            Add(s.Grip); Add(s.SlideRatio); Add(s.RollingResistance); Add(s.SinkDepth);
            string name = Name(s);
            count[name] = count.TryGetValue(name, out int n) ? n + 1 : 1;
        }
        Line($"map, every metre: {string.Join(", ", count.Select(c => c.Key + " " + c.Value))}, all {sum:x16}");
        return lines;
    }

    private static string Name(Surface s) => On.List.All.First(g => g.Surface.Equals(s)).Id;
}
