using System;
using Offroad.Core;

/// <summary>Cargo that slides on the bed, against figures worked out by hand.</summary>
internal static class LooseLoadTests
{
    private const float Dt = 0.01f, G = Mathx.Gravity;

    public static void Run(Action<string, bool, string> check)
    {
        LooseLoad Pushed(float lashing, float forward, float side, float down, float seconds)
        {
            var l = new LooseLoad(5f, 5f, 5f, lashing);
            for (int i = 0; i < seconds / Dt - 0.5f; i++) l.Step(forward, side, down, Dt);
            return l;
        }
        bool Moves(float lashing, float forward, float side, float down = 1f) => Pushed(lashing, forward, side, down, 1f).Sliding;
        check("lashed, it holds what cargo is taken as lashed for", !Moves(1f, 0.79f, 0f) && Moves(1f, 0.81f, 0f) && !Moves(1f, -0.49f, 0f) && Moves(1f, -0.51f, 0f) && !Moves(1f, 0f, 0.49f) && Moves(1f, 0f, 0.51f), "");
        check("loose, friction alone holds it", !Moves(0f, 0.44f, 0f) && Moves(0f, 0.46f, 0f) && !Moves(0f, 0f, -0.44f) && Moves(0f, 0f, -0.46f), "");
        check("pushed along and across at once it goes sooner", !Moves(0f, 0.31f, 0.31f) && Moves(0f, 0.33f, 0.33f), "0.45 g in any direction");
        check("light on the bed it goes sooner", !Moves(0f, 0.2f, 0f, 0.5f) && Moves(0f, 0.25f, 0f, 0.5f), "");

        // On a slope sideways: friction 0.45 is 24.2 degrees.
        bool Slope(float degrees) { float a = degrees * MathF.PI / 180f; return Moves(0f, 0f, MathF.Sin(a), MathF.Cos(a)); }
        check("a loose load slides from 24.2 degrees on", !Slope(24f) && Slope(24.5f), "");

        LooseLoad far = Pushed(0f, 0.6f, 0f, 1f, 1f);
        float wanted = 0.5f * (0.6f - LooseLoad.Slide) * G;
        check("it slides as far as the push less the friction takes it", Math.Abs(far.Z / wanted - 1f) < 0.02f && far.X == 0f, $"{far.Z:0.000} m in 1 s, worked out {wanted:0.000}");
        float fast = far.SpeedZ, from = far.Z, stop = fast * fast / (2f * LooseLoad.Slide * G);
        for (int i = 0; i < 300; i++) far.Step(0f, 0f, 1f, Dt);
        check("and comes to rest by friction", !far.Sliding && Math.Abs((far.Z - from) / stop - 1f) < 0.03f, $"{far.Z - from:0.000} m from {fast:0.00} m/s, worked out {stop:0.000}");

        var wall = new LooseLoad(0.2f, 0.1f, 0.1f, 0f);
        float knock = 0f;
        for (int i = 0; i < 200; i++) { wall.Step(0.7f, 0f, 1f, Dt); knock = Math.Max(knock, wall.Knock); }
        float hits = MathF.Sqrt(2f * 0.2f * (0.7f - LooseLoad.Slide) * G);
        check("the end of the bed stops it, and it stays there", wall.Z == 0.2f && !wall.Sliding && Math.Abs(knock - hits) < 0.05f, $"met it with {knock:0.00} m/s, worked out {hits:0.00}");
        check("lashings that slid come loose", Pushed(1f, 1f, 0f, 1f, 1f).Lashing == 0f && Pushed(1f, 0.7f, 0f, 1f, 1f).Lashing == 1f, "");

        // Truck and load push each other: braked by the ground alone, together they lose exactly what the ground takes.
        const float truck = 9400f, load = 4600f;
        var cargo = new LooseLoad(0.55f, 0.5f, 0.1f, 0f);
        float v = 12f, push = 0f, ground = -0.65f * (truck + load) * G, took = 0f, felt = 0f, most = 0f;
        for (int i = 0; i < 150; i++)
        {
            // As in the game: the truck's mass holds the load too, and what the load does against it comes on top.
            (_, float a) = cargo.Step(felt, 0f, 1f, Dt);
            push = -load * a;
            float before = v;
            v += (ground + push) / (truck + load) * Dt;
            felt = -(v - before) / Dt / G;
            most = Math.Max(most, Math.Abs(cargo.SpeedZ));
            took += ground * Dt;
        }
        float together = truck * v + load * (v + cargo.SpeedZ), expected = (truck + load) * 12f + took;
        check("truck and load together lose only what the ground takes", Math.Abs(together - expected) < 0.002f * (truck + load) * 12f && cargo.Z > 0.3f && most > 0.3f, $"{together:0} against {expected:0} kg m/s, slid {cargo.Z:0.00} m");

        // Knocks. Up to the speed loads on pallets are tested with, nothing; above it by the same measure as pushes.
        float Left(float fragility, float speed) { var s = new CargoState(new Cargo { Fragility = fragility }); s.Knock(speed); return s.Condition; }
        var pushed = new CargoState(new Cargo { Fragility = 1f });
        void Push() { for (int i = 0; i < 100; i++) pushed.Step(CargoState.Front + 0.1f, 0f, 1f, Dt); } // 0.1 g too much for 1 s, as 0.98 m/s too fast
        Push(); // it takes a moment until all of the push is felt
        float felt1 = pushed.Condition;
        Push();
        float asKnock = 1f - Left(1f, CargoState.SafeKnock + 0.1f * G), asPush = felt1 - pushed.Condition;
        check("a slow knock does no harm, nor does nonsense", Left(1f, 1.1f) == 1f && Left(2.2f, 0f) == 1f && Left(1f, float.NaN) == 1f, "");
        check("a fast one harms as a push does that takes away the same speed", Math.Abs(asKnock / asPush - 1f) < 0.02f, $"{asKnock * 100f:0.0} % and {asPush * 100f:0.0} %");
        check("stone takes more than a radio", Left(0.2f, 2.2f) > 0.97f && Left(2.2f, 2.2f) < 0.80f, $"from 2.2 m/s {Left(0.2f, 2.2f) * 100f:0.0} and {Left(2.2f, 2.2f) * 100f:0.0} % left");
        var sliding = new CargoState(new Cargo { Fragility = 1f });
        for (int i = 0; i < 100; i++) sliding.Step(2f, 0f, 1f, Dt, true);
        check("while it slides the truck's pushes do not reach it", sliding.Condition == 1f, "");

        var odd = new LooseLoad(float.NaN, -1f, float.PositiveInfinity, float.NaN);
        odd.Step(float.NaN, 9f, 1f, Dt); odd.Step(1f, 9f, float.NegativeInfinity, Dt); odd.Step(9f, 9f, -5f, Dt); odd.Step(9f, 9f, 1f, 0f); odd.Restore(float.NaN, 9f, 7f);
        check("nonsense does no harm", odd.X == 0f && odd.Z == 0f && !odd.Sliding && odd.Lashing == 1f && odd.Front == 0f && odd.Side == 0f, "");
    }
}
