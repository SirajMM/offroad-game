using System;
using System.Linq;
using Offroad.Core;
using Offroad.Saving;

/// <summary>The trailer on trial: its description, its hitch and its wheels, against figures worked out by hand.</summary>
internal static class TrailerTests
{
    public static void Run(Action<string, bool, string> check)
    {
        TrailerSpec Good() => TrailerSpec.Cargo(VehicleTests.Heavy.Tyre);
        TrailerSpec t = Good();
        check("a trailer can be built from its description", t.Problems().Count == 0, string.Join(", ", t.Problems()));
        var broken = new (string Name, Action<TrailerSpec> Change)[]
        {
            ("CentreOfMass", s => s.CentreOfMass.Z = -0.2f), ("Load", s => s.Load.Z = -0.2f), ("Eye", s => s.Eye.Z = float.NaN), ("KerbMass", s => s.KerbMass = 0f),
            ("DesignMass", s => s.DesignMass = 1000f), ("Axles", s => s.Axles = new[] { 1f, 0f, -1f }), ("Axles", s => s.Axles = new[] { -1f, 1f }), ("a whole part", s => s.Leg = null),
            ("BrakeTorque", s => s.BrakeTorque = float.NaN), ("Suspension", s => s.Suspension.Travel = 0f), ("SinkLoad", s => s.SinkLoad = 0f), ("MostPitch", s => s.MostRoll = 180f),
        };
        string[] missed = broken.Where(b => { TrailerSpec s = Good(); b.Change(s); return !s.Problems().Any(p => p.StartsWith(b.Name)); }).Select(b => b.Name).ToArray();
        check("a trailer that cannot be is found", missed.Length == 0, $"{broken.Length} ways{string.Join("", missed.Select(m => ", missed " + m))}");

        // Published for a comparable trailer: 750 lb of 10,128 empty, 1,400 lb of 20,128 loaded.
        float empty = t.HitchLoad(0f) / (t.KerbMass * Mathx.Gravity), full = t.HitchLoad(t.MostLoad) / ((t.KerbMass + t.MostLoad) * Mathx.Gravity);
        check("the hitch carries about 7 % of the trailer", Math.Abs(empty - 750f / 10128f) < 0.005f && Math.Abs(full - 1400f / 20128f) < 0.005f, $"{empty:P1} empty, {full:P1} loaded");

        // What was saved is judged before it is used.
        SaveState Judged(Action<TrailerSave> change) { var s = new TrailerSave { X = 3f, Sink = new[] { 0.1f }, Load = 100f }; change(s); return TrailerSave.Judge(s); }
        check("a saved trailer is taken, a broken one is not", Judged(s => { }) == SaveState.Good && TrailerSave.Judge(null) == SaveState.Damaged && Judged(s => s.X = float.NaN) == SaveState.Damaged
            && Judged(s => s.TurnW = 0f) == SaveState.Damaged && Judged(s => s.Version = 0) == SaveState.Damaged && Judged(s => s.Version = 2) == SaveState.Newer, "");
        var odd = new TrailerSave { Load = -5f, PullY = float.PositiveInfinity, Sink = new[] { 0.1f, float.NaN }, Stretch = null };
        check("and what matters little is put right", TrailerSave.Judge(odd) == SaveState.Good && odd.Load == 0f && odd.PullY == 0f && odd.Sink.Length == 0 && odd.Stretch.Length == 0, "");

        Wheel[] Rolling(float speed, float grip) => Enumerable.Range(0, 4).Select(_ => new Wheel
        {
            Grounded = true, Load = 20000f, VelLong = speed, AngularSpeed = speed / t.Tyre.Radius, Surface = new Surface(grip, 0.8f, 0.02f, 0f),
        }).ToArray();
        float Pull(Wheel[] w, float torque, float seconds)
        {
            for (int i = 0; i < seconds * 100f; i++) FreeWheels.Step(t.Tyre, w, torque, 0.01f, 4);
            return w[0].ForceLong;
        }
        float free = Pull(Rolling(8f, 0.7f), 0f, 3f);
        check("an unbraked wheel holds back only with its rolling resistance", Math.Abs(free + 0.02f * 20000f) < 25f, $"{free:0} N, worked out -400 N");
        float braked = Pull(Rolling(8f, 0.7f), 3000f, 3f), wanted = -(400f + 3000f / t.Tyre.Radius);
        check("a braked wheel holds back with its brake", Math.Abs(braked - wanted) < 60f, $"{braked:0} N, worked out {wanted:0} N");
        Wheel[] ice = Rolling(8f, 0.15f);
        float locked = Pull(ice, 9000f, 3f);
        check("a locked wheel slides and never turns backwards", ice.All(w => w.AngularSpeed == 0f) && locked > -0.15f * 20000f - 1f && locked < -0.15f * 0.8f * 20000f + 1f, $"{locked:0} N");
        Wheel[] back = Rolling(-3f, 0.7f);
        float push = Pull(back, 0f, 3f);
        check("the same backwards", Math.Abs(push - 400f) < 25f && back[0].AngularSpeed < 0f, $"{push:0} N");

        float front = 30000f, rear = 10000f;
        FreeWheels.Share(true, true, ref front, ref rear);
        bool even = front == 20000f && rear == 20000f;
        FreeWheels.Share(true, false, ref front, ref rear);
        check("the rocker shares the load of two axles, and does not carry a wheel in the air", even && front == 20000f && rear == 20000f, "");
    }
}
