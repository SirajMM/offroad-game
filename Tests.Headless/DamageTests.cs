using System;
using Offroad.Core;

/// <summary>Damage of the truck, on trial: docs/plans/damage.md. What breaks it, what it does then, and that a whole truck drives as if there were none.</summary>
internal static class DamageTests
{
    private const float Dt = 0.01f;
    private static readonly VehicleSpec Truck = VehicleTests.Heavy;
    private static float Usual => Truck.DesignMass * Mathx.Gravity / 6f;
    private static readonly SuspensionConfig Springs = SuspensionPreset.All[0].Suspension;

    private static DamageModel New() => new DamageModel(Truck.Powertrain, Truck.Tyre.Copy(), 6, Usual);

    private static Wheel[] Standing()
    {
        var wheels = new Wheel[6];
        for (int i = 0; i < 6; i++) wheels[i] = new Wheel { Grounded = true, Load = Usual, Surface = new Surface { Grip = 0.8f, SlideRatio = 0.9f, RollingResistance = 0.015f } };
        return wheels;
    }

    private static void Pass(DamageModel d, Wheel[] wheels, float seconds, float rpm = 1000f, float slip = 0f, float torque = 0f)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Dt); i++) d.Step(wheels, rpm, slip, torque, Dt);
    }

    public static void Run(Action<string, bool, string> check)
    {
        Whole(check);
        Blows(check);
        Loads(check);
        EngineAndClutch(check);
        Saved(check);
        Does(check);
        Cost(check);
    }

    private static void Cost(Action<string, bool, string> check)
    {
        DamageModel whole = New(), broken = New();
        broken.Harm = new TruckHarm { Engine = 0.5f, Gearbox = 0.5f, Springs = new[] { 1f, 1f, 1f, 1f, 1f, 1f }, Tyres = new[] { 1f, 1f, 1f, 1f, 1f, 1f } };
        Wheel[] wheels = Standing();
        float sum = 0f;
        // All that the truck asks for in one step.
        void All(DamageModel d)
        {
            d.Step(wheels, 1500f, 20f, 500f, Dt);
            for (int i = 0; i < 6; i++) sum += (d.Flat(i)?.Pressure ?? 0f) + (d.Low(i)?.Radius ?? 0f) + d.Suspension(i, Springs).Frequency + d.Bent(i);
        }
        double Best(DamageModel d)
        {
            double best = double.MaxValue;
            for (int n = 0; n < 30; n++)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                for (int i = 0; i < 2000; i++) All(d);
                best = Math.Min(best, System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds / 2.0);
            }
            return best;
        }
        double one = Best(whole), other = Best(broken);
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) All(broken);
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        check("damage: it costs next to nothing and makes no garbage", other < 5.0 && bytes == 0 && sum != 0f, $"a step {one:0.00} µs whole, {other:0.00} with everything broken, on this computer");
    }

    private static void Whole(Action<string, bool, string> check)
    {
        DamageModel d = New();
        bool same = d.EngineGives == 1f && d.ClutchHolds == 1f && ReferenceEquals(d.Suspension(3, Springs), Springs) && d.Bent(0) == 0f && d.Flat(2) == null && d.Low(2) == null;
        check("damage: a whole truck gets back its own values, not copies of them", same && d.Harm.Whole, "");
        // Everything that is not quite usual, but no harm.
        Wheel[] wheels = Standing();
        wheels[2].Load = Usual * 4.9f;
        for (int i = 0; i < 1000; i++) { d.Knock(Mathx.Gravity * Dt, KnockPlace.Below, 2); d.Step(wheels, Truck.Powertrain.MaxRpm * 1.09f, 0f, 0f, Dt); }
        check("damage: a truck that lies on a rock for 10 s, its engine at the limit, stays whole", d.Harm.Whole, $"counted as a blow of {d.MostBlow:0.00} m/s, harm from {DamageModel.SafeBlow} m/s");
    }

    private static void Blows(Action<string, bool, string> check)
    {
        string told = "";
        float last = -1f;
        bool more = true;
        foreach (float speed in new[] { 1f, 2f, 4f, 6f, 9f, 20f })
        {
            DamageModel d = New();
            d.Knock(speed, KnockPlace.Front, 0);
            told += $"{speed * 3.6f:0} km/h {d.Engine * 100f:0} %, ";
            more &= d.Engine >= last && d.Gearbox == 0f && d.Spring(0) == d.Engine && d.Spring(1) == 0f;
            last = d.Engine;
        }
        check("damage: the harder a blow at the front, the more of the engine and the nearest wheel breaks, up to all", more && last == 1f, told);

        DamageModel once = New(), spread = New(), twice = New(), below = New();
        Wheel[] wheels = Standing();
        once.Knock(4f, KnockPlace.Front, -1);
        for (int i = 0; i < 4; i++) { spread.Knock(1f, KnockPlace.Front, -1); spread.Step(wheels, 1000f, 0f, 0f, Dt); }
        twice.Knock(4f, KnockPlace.Front, -1);
        Pass(twice, wheels, 1f);
        twice.Knock(4f, KnockPlace.Front, -1);
        below.Knock(4f, KnockPlace.Below, -1);
        check("damage: a blow counts the same in one step or in four, and two count twice", MathF.Abs(once.Engine - spread.Engine) < 1e-5f && MathF.Abs(twice.Engine - 2f * once.Engine) < 1e-5f && below.Gearbox == once.Engine && below.Engine == 0f, $"{once.Engine:0.000} {spread.Engine:0.000} {twice.Engine:0.000}");

        DamageModel nonsense = New();
        foreach (float v in new[] { float.NaN, -5f, 0f }) nonsense.Knock(v, KnockPlace.Front, 99);
        nonsense.SetDown();
        nonsense.Knock(20f, KnockPlace.Front, 0);
        check("damage: nonsense and what happens while the truck is set down do no harm", nonsense.Harm.Whole, "");
    }

    private static void Loads(Action<string, bool, string> check)
    {
        float Peak(float times, float pressure, out float tyre)
        {
            TyreConfig its = Truck.Tyre.Copy();
            its.Pressure = pressure;
            var d = new DamageModel(Truck.Powertrain, its, 6, Usual);
            Wheel[] wheels = Standing();
            // Up and down again within 0.2 s: one peak, many steps.
            for (int i = 0; i <= 20; i++) { wheels[4].Load = Usual * MathF.Max(1f, times * MathF.Sin(MathF.PI * i / 20f)); d.Step(wheels, 1000f, 0f, 0f, Dt); }
            tyre = d.Tyre(4);
            return d.Spring(4);
        }
        float light = Peak(4.9f, TyreConfig.RoadPressure, out float lightTyre), hard = Peak(12f, TyreConfig.RoadPressure, out float hardTyre), soft = Peak(4.9f, 1.2f, out float softTyre);
        float byHand = (12f * 12f - 36f) / (400f - 36f);
        check("damage: a peak of load on a wheel counts once, by its highest value", light == 0f && MathF.Abs(hard - byHand) < 1e-4f, $"12 times the usual load breaks {hard * 100f:0.0} % of a spring, by hand {byHand * 100f:0.0}");
        DamageModel rim = New();
        check("damage: with little air the same bump cuts the tyre on its rim", lightTyre == 0f && softTyre > 0f && soft == 0f,
            $"4.9 times the usual load: {lightTyre * 100f:0} % at {TyreConfig.RoadPressure} bar, {softTyre * 100f:0} % at 1.2; the rim touches at {rim.RimLoad(TyreConfig.RoadPressure) / Usual:0.0} and {rim.RimLoad(1.2f) / Usual:0.0} times it");
    }

    private static void EngineAndClutch(Action<string, bool, string> check)
    {
        DamageModel d = New();
        Pass(d, Standing(), DamageModel.SpeedTime, Truck.Powertrain.MaxRpm * 1.5f);
        check("damage: turned half as fast again as it may, the engine is broken after its time", d.Engine > 0.99f, $"{d.Engine:0.00} after {DamageModel.SpeedTime} s");

        // A start on level ground, and a clutch held slipping: heat by hand, slip times torque.
        DamageModel start = New(), held = New();
        Pass(start, Standing(), 1.5f, 1200f, 600f, 1000f);
        float heat = 600f * Mathx.RpmToRadPerSec * 1000f * 1.5f / DamageModel.ClutchHeat;
        float till = 0f;
        while (held.Gearbox < 0.5f && till < 600f) { Pass(held, Standing(), 0.1f, 1200f, 1000f, 1500f); till += 0.1f; }
        check("damage: a start warms the clutch a little, slipping for long burns it", start.Harm.Whole && MathF.Abs(start.ClutchTemperature - heat) < 0.05f * heat && till > 10f && till < 120f, $"{start.ClutchTemperature:0.0} K, by hand {heat:0.0}; half burnt after {till:0} s of 157 kW");
        Pass(held, Standing(), 1200f);
        check("damage: it cools down, what is burnt stays", held.ClutchTemperature < 10f && held.Gearbox >= 0.5f, $"{held.ClutchTemperature:0} K after 20 min");

        DamageModel other = New();
        other.Harm = new TruckHarm { Springs = new[] { 0f, 1f, 0f, 0f, 0f, 0f }, Tyres = new[] { 0f, 1f, 0f, 0f, 0f, 0f } };
        other.SpringsBreak = false;
        SuspensionConfig springs = Springs;
        bool quiet = other.Flat(1) != null && other.Bent(1) == 0f && other.Suspension(1, springs) == springs;
        Wheel[] pressed = Standing();
        foreach (Wheel w in pressed) w.Load = 30f * Usual;
        for (int i = 0; i < 10; i++) other.Step(pressed, 1000f, 0f, 0f, Dt, new float[6]);
        other.Knock(20f, KnockPlace.Front, 2);
        check("damage: with tyres that give way springs neither break nor do anything, a load that does not press the tyre in cuts none, the engine still breaks", quiet && other.Spring(0) == 0f && other.Spring(2) == 0f && other.Tyre(0) == 0f && other.Engine == 1f, "");
        other.SpringsBreak = true;
        check("damage: and back on today's wheels, what they had is there again", other.Flat(1) != null && other.Bent(1) == 4f, "");

        DamageModel wet = New(), still = New();
        wet.Drown(Truck.Powertrain.MaxRpm);
        still.Drown(0f);
        check("damage: water breaks an engine that turns, not one that stands", wet.Engine > 0.5f && still.Harm.Whole, $"{wet.Engine:0.00}");
        wet.Repair();
        held.Repair();
        check("damage: repaired is whole", wet.Harm.Whole && held.Harm.Whole && held.ClutchTemperature == 0f, "");
    }

    private static void Saved(Action<string, bool, string> check)
    {
        DamageModel d = New();
        d.Harm = default;
        bool old = d.Harm.Whole && d.Harm.Springs.Length == 6 && d.Harm.Tyres.Length == 6;
        d.Harm = new TruckHarm { Engine = float.NaN, Gearbox = -3f, Springs = new[] { 1f, 1f }, Tyres = new[] { 0f, 7f, float.NaN, 0.5f, 0f, 0f } };
        TruckHarm odd = d.Harm;
        bool safe = odd.Engine == 0f && odd.Gearbox == 0f && Array.TrueForAll(odd.Springs, s => s == 0f) && odd.Tyres[1] == 1f && odd.Tyres[2] == 0f && odd.Tyres[3] == 0.5f;
        odd.Tyres[3] = 0.9f;
        check("damage: a saved game without it is a whole truck, and nonsense in one is made harmless", old && safe && d.Tyre(3) == 0.5f, "");
    }

    /// <summary>What a broken part does to the drive, with the real drivetrain on level asphalt.</summary>
    private static void Does(Action<string, bool, string> check)
    {
        (float speed, uint bits) Drive(TruckHarm? harm)
        {
            VehicleSpec spec = Truck.Copy();
            var drivetrain = new Powertrain(spec.Powertrain, spec.Tyre, Array.ConvertAll(spec.Axles, a => a.Drive));
            DamageModel d = harm.HasValue ? new DamageModel(spec.Powertrain, spec.Tyre, 6, Usual) { Harm = harm.Value } : null;
            Wheel[] wheels = Standing();
            float v = 0f;
            uint bits = 0;
            for (int s = 0; s < 1500; s++)
            {
                for (int i = 0; i < 6; i++) { wheels[i].VelLong = v; if (d != null) wheels[i].Own = d.Flat(i); }
                if (d != null) { drivetrain.EngineGives = d.EngineGives; drivetrain.ClutchHolds = d.ClutchHolds; }
                drivetrain.Step(wheels, new DriverInput { Drive = 1f }, v, Dt);
                float force = 0f;
                foreach (Wheel w in wheels) force += w.ForceLong;
                v += force / spec.DesignMass * Dt;
                bits = bits * 31 + (uint)BitConverter.SingleToInt32Bits(v);
            }
            return (v, bits);
        }
        var none = Drive(null);
        var whole = Drive(default(TruckHarm));
        check("damage: switched on and whole, the drive is the same to the bit", none.bits == whole.bits, $"{none.speed * 3.6f:0.0} km/h after 15 s");
        float engine = Drive(new TruckHarm { Engine = 0.5f }).speed, clutch = Drive(new TruckHarm { Gearbox = 1f }).speed, tyre = Drive(new TruckHarm { Tyres = new[] { 0f, 0f, 1f, 0f, 0f, 0f } }).speed, dead = Drive(new TruckHarm { Engine = 1f }).speed;
        check("damage: engine, clutch and a flat tyre each make the truck slower, and a broken engine pulls nothing", engine < 0.9f * none.speed && clutch < none.speed && tyre < none.speed && dead < 0.5f,
            $"km/h after 15 s: whole {none.speed * 3.6f:0.0}, engine half broken {engine * 3.6f:0.0}, clutch burnt {clutch * 3.6f:0.0}, one tyre flat {tyre * 3.6f:0.0}, engine broken {dead * 3.6f:0.0}");

        DamageModel weak = New();
        weak.Harm = new TruckHarm { Springs = new[] { 0f, 1f, 0f, 0f, 0f, 0f } };
        SuspensionConfig s = Springs, now = weak.Suspension(1, s);
        float sprung = Truck.DesignMass / 6f, spring = SuspensionModel.SpringRate(now, sprung) / SuspensionModel.SpringRate(s, sprung);
        float damper = (SuspensionModel.Force(now, sprung, 0.1f, 0.1f) - SuspensionModel.Force(now, sprung, 0.1f, 0f)) / (SuspensionModel.Force(s, sprung, 0.1f, 0.1f) - SuspensionModel.Force(s, sprung, 0.1f, 0f));
        check("damage: a broken spring keeps three quarters, its damper a tenth, and a bent rod turns the wheel to its own side", MathF.Abs(spring - 0.75f) < 0.01f && MathF.Abs(damper - 0.1f) < 0.01f && weak.Bent(1) == 4f && weak.Suspension(0, s) == s, $"spring {spring:0.00}, damper {damper:0.00}, {weak.Bent(1)} degrees");
    }
}
