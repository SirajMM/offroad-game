using System;
using Offroad.Core;

/// <summary>
/// The tyres that give way, without solid axles, under a truck that can heave, nod and lean, with the hardest setup a player can choose: do the wheels calm down?
/// One wheel under a body that is held, or a loaded truck, does not show it: the lighter the truck, the sooner the damper swings up. D53.
/// </summary>
internal static partial class Program
{
    /// <summary>How far a wheel still moves after 25 s, mm.</summary>
    private static float StillMoves(float whole, SuspensionConfig c, float dt)
    {
        const int count = 6;
        const float half = 1.05f, tyre = 600000f; // N/m, the usual load on 3.4 cm
        float share = VehicleTests.Heavy.DesignMass / count, mass = whole - count * TyreGive.WheelMass, low = 1e9f, high = -1e9f;
        float[] at = { 2.7f, -1.3f, -2.6f };
        var wheels = new GivingWheel[count];
        for (int i = 0; i < count; i++) (wheels[i] = new GivingWheel()).Place(0.03f, 0f);
        float y = -0.06f, nod = 0f, lean = 0f, vy = 0f, nods = 0f, leans = 0f, inertiaNod = mass * 4.8f, inertiaLean = mass * 0.8f;
        var spring = new float[count];
        var stop = new float[count];
        for (float t = 0f; t < 30f; t += dt)
        {
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -half : half;
                stop[i] = wheels[i].Move(vy + nods * at[i / 2] + leans * side, c.Travel * 1.3f, dt);
                spring[i] = SuspensionModel.Force(c, share, wheels[i].Compression, wheels[i].Pressing);
            }
            for (int l = 0; l < count; l += 2)
            {
                float bar = SuspensionModel.AntiRollForce(c, share, wheels[l].Compression, wheels[l + 1].Compression);
                spring[l] = MathF.Max(0f, spring[l] + bar);
                spring[l + 1] = MathF.Max(0f, spring[l + 1] - bar);
            }
            float up = -mass * Mathx.Gravity, turn = 0f, roll = 0f;
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -half : half, into = -(y + nod * at[i / 2] + lean * side + wheels[i].Compression);
                float ground = into > 0f ? MathF.Max(0f, tyre * into - TyreGive.Damping * wheels[i].Speed) : 0f;
                wheels[i].Drive(ground, ref spring[i], SuspensionModel.DamperRate(c, share, wheels[i].Pressing), 1f, dt);
                float push = spring[i] - stop[i];
                (up, turn, roll) = (up + push, turn + push * at[i / 2], roll + push * side);
            }
            (vy, nods, leans) = (vy + up / mass * dt, nods + turn / inertiaNod * dt, leans + roll / inertiaLean * dt);
            (y, nod, lean) = (y + vy * dt, nod + nods * dt, lean + leans * dt);
            if (t > 25f) (low, high) = (MathF.Min(low, wheels[3].Compression), MathF.Max(high, wheels[3].Compression));
        }
        return float.IsFinite(high - low) ? (high - low) * 1000f : 9999f;
    }

    private static void HardestSetupTests()
    {
        var hard = new SuspensionConfig { Frequency = SetupLimits.MostFrequency, BumpDamping = SetupLimits.MostBump, ReboundDamping = SetupLimits.MostRebound, AntiRoll = SetupLimits.MostAntiRoll };
        float worst = 0f, shortest = 1f;
        string line = "";
        foreach (float mass in new[] { 9500f, VehicleTests.Heavy.DesignMass })
        {
            worst = MathF.Max(worst, StillMoves(mass, hard, 0.01f));
            float longest = 0f;
            for (float dt = 0.008f; dt < 0.04f && StillMoves(mass, hard, dt) < 0.01f; dt += 0.0005f) longest = dt;
            shortest = MathF.Min(shortest, longest);
            line += $"{mass / 1000f:0.0} t: up to {longest * 1000f:0.0} ms; ";
        }
        Check("A6: tyres that give way stand still with the hardest setup, empty and loaded, with room to spare", worst < 0.01f && shortest >= 0.015f, $"moves {worst:0.000} mm at 10 ms; calm at steps of {line}");
        // Damper far too strong for one step, and a spring that would have to pull: it lets go, and nothing is won.
        var wheel = new GivingWheel();
        wheel.Place(0.1f, 0f);
        float force = 100f;
        wheel.Drive(0f, ref force, 1e6f, 1f, 0.01f);
        Check("A6: a spring that would have to pull lets go, and the wheel falls freely", force == 0f && MathF.Abs(wheel.Speed + Mathx.Gravity * 0.01f) < 1e-6f, $"{force:0.0} N, {wheel.Speed:0.0000} m/s");
    }
}
