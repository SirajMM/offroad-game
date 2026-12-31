using System;
using Offroad.Core;

/// <summary>
/// Pressing ruts was made cheaper on 31 December 2026 without changing a bit of them: docs/plans/step-cost.md. This number is what the longer way before that gave for the same wheels. Whoever changes on
/// purpose how mud gives way writes down the new one.
/// </summary>
internal static class RutBitsTests
{
    public const uint Before = 0x8c4c4b14;

    public static uint Drive(Func<float, float, float, float, float, bool> press, float[] heights)
    {
        float heading = 0f, x = 6f, z = 2f;
        for (int i = 0; i < 6000; i++)
        {
            if (i % 500 == 0) heading = i / 500 * MathF.PI / 6f; // straight along the cells too
            else heading += 0.004f * MathF.Sin(i * 0.013f);
            x += MathF.Sin(heading) * 0.04f;
            z += MathF.Cos(heading) * 0.04f;
            if (x < -0.3f || x > 12.3f) x = 12f - x * 0.9f;
            if (z < -0.3f || z > 20.3f) z = 20f - z * 0.9f;
            press(x, z, MathF.Sin(heading), MathF.Cos(heading), 0.24f + 0.25f * MathF.Sin(i * 0.01f));
        }
        uint sum = 2166136261;
        foreach (float height in heights) sum = unchecked((sum ^ (uint)BitConverter.SingleToInt32Bits(height)) * 16777619);
        return sum;
    }

    public static void Run(Action<string, bool, string> check)
    {
        var field = new RutField(12f, 20f, 0.1f);
        uint now = Drive((x, z, hx, hz, sink) => field.Press(x, z, hx, hz, sink, 0.55f, 0.4f).Empty, field.Heights);
        check("ruts are pressed to the same bits as before they became cheaper", now == Before, $"{now:x8}, before {Before:x8}, {field.Changes} changes");
    }
}
