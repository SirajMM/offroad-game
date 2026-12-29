using System;

namespace Offroad.Core
{
    public static class Mathx
    {
        public const float RadPerSecToRpm = 60f / (2f * MathF.PI);
        public const float RpmToRadPerSec = (2f * MathF.PI) / 60f;
        public const float Gravity = 9.81f;

        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        /// <summary>A pedal, wheel or lever from -1 to 1. What is not a number counts as let go.</summary>
        public static float Command(float v) => float.IsNaN(v) ? 0f : Clamp(v, -1f, 1f);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            float d = target - current;
            return MathF.Abs(d) <= maxDelta ? target : current + MathF.Sign(d) * maxDelta;
        }
    }
}
