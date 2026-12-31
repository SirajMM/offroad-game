using System;
using Offroad.Core;

/// <summary>A cable between two that move, in a new session: it pulls as it did and says at once whether it holds. docs/plans/recovery-and-progress.md, step R4.</summary>
internal static class CableRestoredTests
{
    private const float Dt = 0.01f;

    public static void Run(Action<string, bool, string> check)
    {
        WinchConfig motor = VehicleTests.Heavy.Winch.Motor;
        const float gives = 1f / 9500f + 1f / 9500f; // two trucks
        foreach (float stretch in new[] { 0.02f, 0.25f })
        {
            var before = new CableBetween(motor);
            before.Hook(17.7f); // 30 cm come loose with it, so the cable is 18 m
            for (int i = 0; i < 100; i++) before.Step(18f + stretch, 0f, 0f, gives, Dt);
            var after = new CableBetween(motor);
            bool holds = after.Restore(before.Model.Length, 18f + stretch, gives, Dt);
            float pull = after.Model.Tension;
            bool brakes = after.Holds;
            after.Step(18f + stretch, 0f, 0f, gives, Dt);
            float tree = motor.Stiffness * stretch;
            check($"cable restored, tight: it pulls as it did from the first moment, with {before.Model.Tension / 1000f:0} kN, and holds what hangs on it",
                holds && before.Model.Tension > 1000f && MathF.Abs(pull / before.Model.Tension - 1f) < 1e-3f && MathF.Abs(after.Model.Tension / before.Model.Tension - 1f) < 1e-3f && brakes && after.Holds,
                $"{pull / 1000f:0.00} kN, one step later {after.Model.Tension / 1000f:0.00}; as for a tree it would be {tree / 1000f:0.00}");
        }
        var slack = new CableBetween(motor);
        bool there = slack.Restore(18f, 17.5f, gives, Dt), let = slack.Holds;
        slack.Step(17.5f, 0f, 0f, gives, Dt);
        check("cable restored, slack: no pull, and the brakes of what hangs on it stay on, also after the first step", there && !let && !slack.Holds && slack.Model.Tension == 0f && slack.Model.Length == 18f, "");
        var none = new CableBetween(motor);
        check("cable restored: one that is too short, too long or not a number is refused", !none.Restore(10f, 18f, gives, Dt) && !none.Restore(motor.MaxLength + 5f, 18f, gives, Dt) && !none.Restore(float.NaN, 18f, gives, Dt) && !none.Holds, "");
    }
}
