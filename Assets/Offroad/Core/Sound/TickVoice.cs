using System;

namespace Offroad.Core
{
    /// <summary>The short tick of a button that was pressed: two tones of a small hard thing that die away. By judgement.</summary>
    public static class TickVoice
    {
        public const float Seconds = 0.03f, Loudest = 0.2f;

        public static float[] Make(int rate)
        {
            var all = new float[(int)(Seconds * rate)];
            float peak = 0f;
            for (int i = 0; i < all.Length; i++)
            {
                float t = (float)i / rate, left = 1f - (float)i / (all.Length - 1);
                all[i] = (MathF.Sin(2f * MathF.PI * 1850f * t) * MathF.Exp(-t / 0.005f) + 0.5f * MathF.Sin(2f * MathF.PI * 3170f * t) * MathF.Exp(-t / 0.0025f)) * left; // starts and ends at nothing, so it does not crack
                peak = MathF.Max(peak, MathF.Abs(all[i]));
            }
            for (int i = 0; i < all.Length; i++) all[i] *= Loudest / peak;
            return all;
        }
    }
}
