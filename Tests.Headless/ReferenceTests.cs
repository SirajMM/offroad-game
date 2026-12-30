using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Offroad.Core;

/// <summary>
/// Compares the truck of the game with figures of real ones. A figure outside its limits is shown and does not fail: changing the physics
/// is a task of its own. The run fails when a figure cannot be calculated, or when one that was inside its limits has left them.
/// </summary>
internal static partial class Program
{
    /// <summary>One line of reference.values.txt.</summary>
    private class Figure
    {
        public string Id, Published, Unit, Evidence, Source;
        public float Low, High;
        public bool WasInside;

        public bool Inside(float value) => value >= Low && value <= High;

        /// <summary>How far outside, as a share of the limit it missed; 0 inside.</summary>
        public float Off(float value) => value < Low ? value / Low - 1f : value > High ? value / High - 1f : 0f;
    }

    private static string TestFile(string name, [System.Runtime.CompilerServices.CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here), name);

    private static List<Figure> Figures(string[] lines)
    {
        var all = new List<Figure>();
        foreach (string line in lines)
        {
            if (line.Length == 0 || line[0] == '#') continue;
            string[] part = Array.ConvertAll(line.Split('|'), p => p.Trim());
            if (part.Length != 8) throw new FormatException("not eight parts: " + line);
            float Limit(string text, float none) => text == "-" ? none : float.Parse(text, CultureInfo.InvariantCulture);
            var figure = new Figure { Id = part[0], Published = part[1], Low = Limit(part[2], float.MinValue), High = Limit(part[3], float.MaxValue), Unit = part[4], Evidence = part[5], WasInside = part[6] == "inside", Source = part[7] };
            if (!(figure.Low < figure.High) || part[6] != "inside" && part[6] != "outside" || part[5] != "read" && part[5] != "excerpt" && part[5] != "judgement" || part[7].StartsWith("https://") == (part[5] == "judgement"))
                throw new FormatException("cannot be: " + line);
            all.Add(figure);
        }
        return all;
    }

    /// <summary>The truck on a straight slope with the load on each axle as its balance, the slope, and speeding up or braking put it. Without the swing of the springs.</summary>
    private class Balance
    {
        public const float Dt = 0.01f;
        public readonly VehicleSpec Spec = VehicleTests.Heavy.Copy();
        public readonly Wheel[] Wheels = new Wheel[6];
        public readonly Powertrain Powertrain;
        public readonly float Mass, Height, Along;
        public float Slope, X, V, Force;
        public DriverInput Input;
        private readonly float[] _axle = new float[3];

        /// <param name="slope">Upwards, share of the way: 0.6 is 60 %.</param>
        public Balance(Surface surface, bool loaded = true, float slope = 0f, Action<TyreConfig> tyre = null)
        {
            tyre?.Invoke(Spec.Tyre);
            Slope = MathF.Atan(slope);
            Mass = loaded ? Spec.DesignMass : Spec.KerbMass;
            (Height, Along) = Centre(loaded);
            for (int i = 0; i < 6; i++) Wheels[i] = new Wheel { Surface = surface, Grounded = true };
            Powertrain = new Powertrain(Spec.Powertrain, Spec.Tyre, Array.ConvertAll(Spec.Axles, a => a.Drive));
            Force = Mass * Mathx.Gravity * MathF.Sin(Slope);
        }

        /// <summary>Height of the centre of mass above the ground with standard springs, and its place along the truck, m.</summary>
        public static (float Height, float Along) Centre(bool loaded)
        {
            VehicleSpec v = VehicleTests.Heavy;
            SuspensionConfig s = SuspensionPreset.All[0].Suspension;
            float mass = loaded ? v.DesignMass : v.KerbMass, load = mass - v.KerbMass;
            float pushedIn = mass / 6f * Mathx.Gravity / SuspensionModel.SpringRate(s, v.DesignMass / 6f);
            float origin = v.Tyre.Radius + s.Travel - pushedIn - v.Axles[0].MountHeight;
            return (origin + (v.CentreOfMass.Y * v.KerbMass + v.Bed.Load.Y * load) / mass, (v.CentreOfMass.Z * v.KerbMass + v.Bed.Load.Z * load) / mass);
        }

        /// <summary>
        /// Load on each axle, N. Three axles on equal springs under a stiff frame: the load grows evenly along the truck. A push
        /// forward at the ground lifts the nose, braking presses it down.
        /// </summary>
        public static void Axles(VehicleSpec v, float weight, float along, float moment, float[] load)
        {
            var on = new[] { true, true, true };
            for (int pass = 0; pass < 3; pass++)
            {
                float n = 0f, z = 0f, zz = 0f;
                for (int a = 0; a < 3; a++) if (on[a]) { n++; z += v.Axles[a].Z; zz += v.Axles[a].Z * v.Axles[a].Z; }
                float turning = weight * along - moment, b = (n * turning - z * weight) / (n * zz - z * z), c = (weight - b * z) / n;
                bool lifted = false;
                for (int a = 0; a < 3; a++)
                {
                    load[a] = on[a] ? c + b * v.Axles[a].Z : 0f;
                    if (load[a] < 0f) { on[a] = false; lifted = true; }
                }
                if (!lifted) return;
            }
        }

        public Balance Run(float seconds, Func<Balance, bool> until = null)
        {
            float weight = Mass * Mathx.Gravity * MathF.Cos(Slope), kerb = Spec.KerbMass * Mathx.Gravity / 6f, felt = Force;
            for (int s = 0; s < (int)MathF.Round(seconds / Dt) && !(until != null && until(this)); s++)
            {
                felt += (Force - felt) * 0.05f; // the frame needs about 0.2 s to pitch
                Axles(Spec, weight, Along, felt * Height, _axle);
                for (int i = 0; i < 6; i++)
                {
                    Wheels[i].Load = _axle[i / 2] * 0.5f;
                    Wheels[i].VelLong = V;
                    TyreModel.StepSink(Spec.Tyre, Wheels[i], kerb, Dt);
                }
                Powertrain.Step(Wheels, Input, V, Dt);
                Force = 0f;
                foreach (Wheel w in Wheels) Force += w.ForceLong;
                V += (Force - Mass * Mathx.Gravity * MathF.Sin(Slope) - 0.6f * Spec.DragArea * V * MathF.Abs(V)) / Mass * Dt;
                X += V * Dt;
            }
            return this;
        }
    }

    private static float StopFrom(float speed, Surface surface, bool loaded = true, Action<TyreConfig> tyre = null)
    {
        var truck = new Balance(surface, loaded, 0f, tyre) { V = speed, Input = new DriverInput { Drive = -1f } };
        foreach (Wheel w in truck.Wheels) w.AngularSpeed = speed / truck.Spec.Tyre.Radius;
        return truck.Run(120f, t => t.V < 0.6f).X;
    }

    /// <summary>The steepest slope it still climbs from standing, %, all wheels driven and locked, in low.</summary>
    private static float SteepestClimb(Surface surface, bool loaded = true, Action<TyreConfig> tyre = null)
    {
        int best = 0;
        for (int percent = 5; percent <= 120; percent++)
        {
            var truck = new Balance(surface, loaded, percent / 100f, tyre) { Input = new DriverInput { Drive = 1f, AllWheelDrive = true, DiffLock = true, Mode = GearMode.Low } };
            if (truck.Run(20f, t => t.X > 5f || t.X < -5f).X > 5f) best = percent;
        }
        return best;
    }

    /// <summary>
    /// The sideways slope at which the wheels above carry nothing, as its tangent, which is also the sideways g. The body leans on its springs,
    /// which moves the weight outwards. Good for the loaded truck; the empty one, heavier in front, tips a little earlier than this says.
    /// </summary>
    private static float Tipping(bool loaded)
    {
        VehicleSpec v = VehicleTests.Heavy;
        SuspensionConfig s = SuspensionPreset.All[0].Suspension;
        float mass = loaded ? v.DesignMass : v.KerbMass, height = Balance.Centre(loaded).Height, half = v.Axles[0].TrackWidth * 0.5f, tangent = 1f;
        for (int i = 0; i < 50; i++)
        {
            float weight = mass * Mathx.Gravity / MathF.Sqrt(1f + tangent * tangent);
            float difference = weight / (v.Axles.Length * SuspensionModel.SpringRate(s, v.DesignMass / 6f) * (1f + 2f * s.AntiRoll));
            tangent = (half - height * difference / (2f * half)) / (height - v.RollAssist);
        }
        return tangent;
    }

    /// <summary>A wheel rolling at 10 m/s with a small slip along or to the side: how much force it gives, N for a slip of 1, and over how many metres 63 % of it build up.</summary>
    private static (float Stiffness, float Length) SmallSlip(bool side, float load)
    {
        const float speed = 10f, slip = 0.002f, dt = 0.0001f;
        TyreConfig t = VehicleTests.Heavy.Tyre;
        float Force(int steps)
        {
            var w = new Wheel { Grounded = true, Load = load, Surface = On.Asphalt, VelLong = speed, VelLat = side ? -speed * slip : 0f, AngularSpeed = speed / t.Radius * (side ? 1f : 1f + slip) };
            for (int i = 0; i < steps; i++) TyreModel.Step(t, w, dt);
            return MathF.Sqrt(w.StepLong * w.StepLong + w.StepLat * w.StepLat);
        }
        float full = Force(20000);
        int at = 1;
        while (Force(at) < 0.632f * full) at++;
        return (full / slip, at * dt * speed);
    }

    /// <summary>The most a wheel gives for its load while it hardly slides.</summary>
    private static float GripOf(Surface surface, float load, TyreConfig t)
    {
        var w = new Wheel { Grounded = true, Load = load, Surface = surface };
        TyreModel.Hold(t, w, 10f * load, 0f);
        return TyreModel.Standing(t, w).Long / load;
    }

    /// <summary>What is left of that when it slides fast, as a share.</summary>
    private static float SlidingOf(Surface surface, float load, TyreConfig t)
    {
        var w = new Wheel { Grounded = true, Load = load, Surface = surface, VelLong = 30f };
        for (int i = 0; i < 2000; i++) TyreModel.Step(t, w, 0.001f);
        return -w.StepLong / load / GripOf(surface, load, t);
    }

    private static float SinkOf(Surface surface, float load)
    {
        var w = new Wheel { Grounded = true, Load = load, Surface = surface };
        for (int i = 0; i < 3000; i++) TyreModel.StepSink(VehicleTests.Heavy.Tyre, w, VehicleTests.Heavy.KerbMass * Mathx.Gravity / 6f, 0.01f);
        return w.Sink;
    }

    /// <summary>
    /// How deep a stiff wheel sinks by Bekker's formula: pressure = (kc / width + kphi) * depth^n, added up over the part of the wheel in the
    /// ground in front of its axle. Units kN and m.
    /// </summary>
    private static float Bekker(float kc, float kphi, float n, float loadKn)
    {
        TyreConfig t = VehicleTests.Heavy.Tyre;
        float Carries(float sink)
        {
            float sum = 0f, length = MathF.Sqrt(2f * t.Radius * sink - sink * sink);
            for (int i = 0; i < 400; i++)
            {
                float x = (i + 0.5f) / 400f * length, depth = sink - t.Radius + MathF.Sqrt(t.Radius * t.Radius - x * x);
                sum += (kc / t.Width + kphi) * MathF.Pow(MathF.Max(depth, 0f), n) * length / 400f;
            }
            return sum * t.Width;
        }
        float low = 0f, high = t.Radius;
        for (int i = 0; i < 40; i++) { float middle = 0.5f * (low + high); if (Carries(middle) < loadKn) low = middle; else high = middle; }
        return low;
    }

    private static float RollingOf(Surface surface, float pressure)
    {
        var truck = new Balance(surface, tyre: t => t.Pressure = pressure) { Input = new DriverInput { FreeRoll = true } };
        float sum = 0f;
        for (int i = 0; i < 1000; i++)
        {
            truck.V = 1.5f;
            truck.Run(Balance.Dt);
            if (i >= 500) sum += (1.5f - truck.V) / Balance.Dt / 500f;
        }
        return sum / Mathx.Gravity;
    }

    private static Dictionary<string, Func<float>> Today()
    {
        VehicleSpec v = VehicleTests.Heavy;
        PowertrainConfig p = v.Powertrain;
        var engine = new Powertrain(p, v.Tyre, Array.ConvertAll(v.Axles, a => a.Drive));
        float peak = 0f, peakAt = 0f, power = 0f, wheel = v.DesignMass * Mathx.Gravity / 6f;
        for (float rpm = p.IdleRpm; rpm < p.MaxRpm; rpm += 1f)
        {
            float torque = engine.EngineTorque(rpm);
            if (torque > peak) { peak = torque; peakAt = rpm; }
            power = MathF.Max(power, torque * rpm * Mathx.RpmToRadPerSec / 1000f);
        }
        float parked()
        {
            int best = 0;
            for (int percent = 5; percent <= 100; percent++)
            {
                var up = new Balance(On.Asphalt, true, percent / 100f) { Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral } };
                var down = new Balance(On.Asphalt, true, -percent / 100f) { Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral } };
                if (MathF.Abs(up.Run(30f).X) > 0.05f || MathF.Abs(down.Run(30f).X) > 0.05f) break;
                best = percent;
            }
            return best;
        }
        float turning()
        {
            float length = v.Axles[0].Z - 0.5f * (v.Axles[1].Z + v.Axles[2].Z);
            return length / MathF.Sin(Steering.WheelAngle(v.Steering.LowSpeedAngle, length, -0.5f * v.Axles[0].TrackWidth) * MathF.PI / 180f);
        }
        // The same engine left alone for some seconds, as its governor holds it.
        float idle()
        {
            var alone = new Balance(On.Asphalt) { Input = new DriverInput { Mode = GearMode.Neutral } };
            alone.Run(5f);
            float litres = 0f;
            for (int i = 0; i < 500; i++) { alone.Run(Balance.Dt); litres += FuelUse.Rate(p, alone.Powertrain.EngineTorque(alone.Powertrain.Rpm), alone.Powertrain.Rpm, alone.Powertrain.EngineLoad) / 500f; }
            return litres;
        }
        float best()
        {
            float least = float.MaxValue;
            for (float rpm = p.IdleRpm; rpm < p.MaxRpm; rpm += 10f)
            {
                float torque = engine.EngineTorque(rpm);
                least = MathF.Min(least, FuelUse.Rate(p, torque, rpm, 1f) * FuelUse.Density * 1000f / (torque * rpm * Mathx.RpmToRadPerSec / 1000f));
            }
            return least;
        }
        return new Dictionary<string, Func<float>>
        {
            ["engine.peak-torque"] = () => peak,
            ["engine.peak-torque-speed"] = () => peakAt,
            ["engine.share-at-800"] = () => engine.EngineTorque(800f) / peak,
            ["engine.share-at-1000"] = () => engine.EngineTorque(1000f) / peak,
            ["engine.share-at-1100"] = () => engine.EngineTorque(1100f) / peak,
            ["engine.share-at-1700"] = () => engine.EngineTorque(1700f) / peak,
            ["engine.power"] = () => power,
            ["engine.highest-speed"] = () => p.MaxRpm,
            ["engine.drag-at-1000"] = () => Mathx.Lerp(p.DragAtZero, p.DragAtMax, 1000f / p.MaxRpm),
            ["engine.fuel-at-idle"] = idle,
            ["engine.best-consumption"] = best,
            ["drive.low-range"] = () => p.LowRange,
            ["drive.axle-ratio"] = () => p.FinalDrive,
            ["tyre.radius"] = () => v.Tyre.Radius,
            ["tyre.width"] = () => v.Tyre.Width,
            ["tyre.grip-on-dry-road"] = () => GripOf(On.Asphalt, wheel, v.Tyre),
            ["tyre.grip-at-double-load"] = () => GripOf(On.Asphalt, 2f * wheel, v.Tyre) / GripOf(On.Asphalt, wheel, v.Tyre),
            ["tyre.cornering-stiffness"] = () => SmallSlip(true, 40000f).Stiffness / 1000f,
            ["tyre.cornering-stiffness-at-double-load"] = () => SmallSlip(true, 2f * wheel).Stiffness / SmallSlip(true, wheel).Stiffness,
            ["tyre.slip-stiffness"] = () => SmallSlip(false, wheel).Stiffness / wheel,
            ["tyre.relaxation-length"] = () => SmallSlip(true, wheel).Length,
            ["rolling.asphalt"] = () => RollingOf(On.Asphalt, 3.2f),
            ["rolling.gravel"] = () => RollingOf(On.Gravel, 3.2f),
            ["rolling.earth"] = () => RollingOf(On.Earth, 2.4f),
            ["rolling.sand"] = () => RollingOf(On.Sand, 2.4f),
            ["rolling.mud"] = () => RollingOf(On.Mud, 2.4f),
            ["ground.gravel-grip"] = () => GripOf(On.Gravel, wheel, v.Tyre),
            ["ground.snow-grip"] = () => GripOf(On.Snow, wheel, v.Tyre),
            ["ground.ice-grip"] = () => GripOf(On.Ice, wheel, v.Tyre),
            ["ground.gravel-sliding"] = () => SlidingOf(On.Gravel, wheel, v.Tyre),
            ["ground.wet-earth-sliding"] = () => SlidingOf(On.WetEarth, wheel, v.Tyre),
            ["ground.snow-sliding"] = () => SlidingOf(On.Snow, wheel, v.Tyre),
            ["ground.ice-sliding"] = () => SlidingOf(On.Ice, wheel, v.Tyre),
            ["soil.sand-grip"] = () => GripOf(On.Sand, wheel, v.Tyre),
            ["soil.wet-earth-grip"] = () => GripOf(On.WetEarth, wheel, v.Tyre),
            ["soil.mud-grip"] = () => GripOf(On.Mud, wheel, v.Tyre),
            ["soil.sand-sinking"] = () => SinkOf(On.Sand, wheel),
            ["soil.wet-earth-sinking"] = () => SinkOf(On.WetEarth, wheel),
            ["soil.mud-sinking"] = () => SinkOf(On.Mud, wheel),
            ["soil.deep-mud-sinking"] = () => SinkOf(On.DeepMud, wheel),
            ["truck.kerb-mass"] = () => v.KerbMass,
            ["truck.heaviest-loaded"] = () => v.KerbMass + Cargos.All.Max(c => c.Mass),
            ["truck.towed"] = () => { TrailerSpec t = TrailerSpec.Cargo(v.Tyre); return t.KerbMass + t.MostLoad; },
            ["truck.wheelbase"] = () => v.Axles[0].Z - v.Axles[1].Z,
            ["truck.top-speed"] = () => new Balance(On.Asphalt) { Input = new DriverInput { Drive = 1f } }.Run(150f).V * 3.6f,
            ["truck.stop-from-50-mph"] = () => StopFrom(22.352f, On.Asphalt),
            ["truck.steepest-climb"] = () => SteepestClimb(On.Asphalt),
            ["truck.parking-brake"] = parked,
            ["truck.turning-radius"] = turning,
            ["truck.tipping"] = () => Tipping(true),
            ["truck.tipping-empty"] = () => Tipping(false),
        };
    }

    /// <summary>What breaks the comparison, in words.</summary>
    private static List<string> Compare(List<Figure> figures, Dictionary<string, Func<float>> today, Action<string> print)
    {
        var wrong = new List<string>();
        foreach (string id in today.Keys.Where(k => figures.All(f => f.Id != k))) wrong.Add($"{id} is not in the list");
        foreach (Figure f in figures)
        {
            if (!today.TryGetValue(f.Id, out Func<float> calculate)) { wrong.Add($"{f.Id} is not calculated"); continue; }
            float value = calculate();
            if (float.IsNaN(value) || float.IsInfinity(value)) { wrong.Add($"{f.Id} is not a number"); continue; }
            bool inside = f.Inside(value);
            if (f.WasInside && !inside) wrong.Add($"{f.Id} was inside its limits and is {f.Off(value) * 100f:+0;-0} % outside");
            string verdict = inside ? f.WasInside ? "inside" : "inside now, was outside: mark it in the list" : $"OUTSIDE by {f.Off(value) * 100f:+0.0;-0.0} %";
            print($"REF   {f.Id,-40} {value,8:0.###} {f.Unit,-15} published {f.Published,-15} {verdict}{(f.Evidence == "read" ? "" : $" ({f.Evidence})")}");
        }
        return wrong;
    }

    private static void ReferenceTests()
    {
        List<Figure> figures = Figures(File.ReadAllLines(TestFile("reference.values.txt")));
        Dictionary<string, Func<float>> today = Today();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        List<string> wrong = Compare(figures, today, Console.WriteLine);
        Check("every reference figure can be compared, and none left its limits", wrong.Count == 0 && figures.Count > 0,
            $"{figures.Count} figures, {figures.Count(f => f.WasInside)} inside; {string.Join(", ", figures.GroupBy(f => f.Evidence).Select(g => $"{g.Count()} {g.Key}"))}; {watch.ElapsedMilliseconds} ms{string.Join("", wrong.Select(w => "; " + w))}");

        // The comparison itself: it has to notice what it is there for.
        string Line(string limits, string state) => $"a | 1 | {limits} | m | judgement | {state} | -";
        List<string> Of(string line, float value) => Compare(Figures(new[] { line }), new Dictionary<string, Func<float>> { ["a"] = () => value }, _ => { });
        bool quiet = Of(Line("1 | 2", "inside"), 1.5f).Count == 0 && Of(Line("1 | 2", "outside"), 3f).Count == 0 && Of(Line("1 | -", "inside"), 1e6f).Count == 0;
        bool noticed = Of(Line("1 | 2", "inside"), 2.1f).Count == 1 && Of(Line("1 | 2", "outside"), float.NaN).Count == 1
            && Compare(Figures(new[] { Line("1 | 2", "inside") }), new Dictionary<string, Func<float>>(), _ => { }).Count == 1 && Compare(new List<Figure>(), new Dictionary<string, Func<float>> { ["b"] = () => 1f }, _ => { }).Count == 1;
        Check("a figure that leaves its limits, is missing or no number is noticed; one known to be outside is only shown", quiet && noticed, "");

        // Published soil values, the same as in docs/reference-data.md, against the sinking worked out from them.
        float load = VehicleTests.Heavy.DesignMass * Mathx.Gravity / 6000f;
        float loam = Bekker(5.3f, 1515f, 0.7f, load), loose = Bekker(11.9f, 674f, 0.81f, load);
        Check("so do both ends of the sinking in sandy loam", figures.Find(f => f.Id == "soil.wet-earth-sinking").Published == FormattableString.Invariant($"{loam:0.000} to {loose:0.000}"), $"{loam:0.000} and {loose:0.000} m");
        float sand = Bekker(0.99f, 1520f, 1.10f, load), lean = Bekker(1.52f, 119f, 0.15f, load), heavy = Bekker(1.84f, 103f, 0.11f, load);
        float Listed(string id) => float.Parse(figures.Find(f => f.Id == id).Published, CultureInfo.InvariantCulture);
        Check("the sinking in the list follows from the published soil values", MathF.Abs(sand - Listed("soil.sand-sinking")) < 0.006f && MathF.Abs(lean - Listed("soil.mud-sinking")) < 0.006f && MathF.Abs(heavy - Listed("soil.deep-mud-sinking")) < 0.006f,
            $"dry sand {sand:0.000}, lean clay {lean:0.000}, heavy clay {heavy:0.000} m under {load:0.0} kN");
        Check("the tipping worked out here is that of the tilt table in Unity", MathF.Abs(Tipping(true) - 0.74f) < 0.02f, $"loaded {Tipping(true):0.000} g, tilt table 0.74; empty {Tipping(false):0.000} g, tilt table 0.85");

        string document = File.ReadAllText(TestFile("../docs/reference-data.md"));
        string[] left = figures.Where(f => !document.Contains($"| `{f.Id}` |") || f.Source != "-" && !document.Contains(f.Source)).Select(f => f.Id).ToArray();
        Check("the document lists every figure with its source", left.Length == 0, string.Join(", ", left));

        // No value of truck and grounds without a word on where it comes from.
        var all = new List<string>();
        Leaves(typeof(VehicleSpec), "", all);
        Leaves(typeof(Surface), "Ground.", all);
        string[] silent = all.Where(n => n != "Id" && n != "Name" && !document.Contains($"`{n}`")).ToArray();
        Check("the document says of every value of truck and grounds where it comes from", all.Count > 60 && silent.Length == 0, $"{all.Count} values{string.Join("", silent.Select(n => ", nothing about " + n))}");
    }

    /// <summary>The names of all values in a description, such as Powertrain.Gears.</summary>
    private static void Leaves(Type type, string path, List<string> into)
    {
        foreach (var field in type.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
        {
            Type of = field.FieldType.IsArray ? field.FieldType.GetElementType() : field.FieldType;
            if (of.IsPrimitive || of == typeof(string) || of == typeof(Point3)) into.Add(path + field.Name);
            else Leaves(of, path + field.Name + ".", into);
        }
    }
}
