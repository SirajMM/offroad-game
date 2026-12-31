using System;

namespace Offroad.EditorTools
{
    /// <summary>
    /// The steering wheel for the thumb: a thick rim with a hide sewn round it, three spokes of pressed steel, a hub with the fir of our trucks, and one mark of signal colour that is at the top when the
    /// wheels stand straight. Drawn as heights and lit from the eye, so that the light does not turn with it. Without Unity.
    /// </summary>
    public static class WheelDrawing
    {
        public const int Size = 448;
        private const float Middle = Size * 0.5f, Rim = 190f, Thick = 27f, HubRadius = 50f; // pixels

        /// <summary>Four bytes for each pixel, red, green, blue and how much is covered, from the top left.</summary>
        public static byte[] Sheet()
        {
            var sheet = new byte[Size * Size * 4];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float px = x + 0.5f - Middle, py = y + 0.5f - Middle, r = MathF.Sqrt(px * px + py * py), turn = MathF.Atan2(px, -py) * 180f / MathF.PI;
                float rim = MathF.Abs(r - Rim) - Thick, spokes = Spokes(px, py, 0f), hub = r - HubRadius, all = MathF.Min(rim, MathF.Min(spokes, hub));
                float covered = Math.Clamp(0.5f - all, 0f, 1f);
                if (covered <= 0f) continue;
                float dx = (High(px + 1f, py) - High(px - 1f, py)) * 0.5f, dy = (High(px, py + 1f) - High(px, py - 1f)) * 0.5f, up = 1f / MathF.Sqrt(1f + dx * dx + dy * dy);
                float light = 0.30f + 0.70f * up, shine = MathF.Pow(up, 24f);
                float red, green, blue;
                if (rim < 0.5f)
                {
                    float grain = (Noise(x / 2, y / 2) - 0.5f) * 0.05f;
                    float v = (0.17f + grain) * light + 0.13f * shine + 0.10f * Smooth(1f - MathF.Abs(rim + 3f) / 3f); // a thin light along both edges, or it is lost before a dark ground
                    (red, green, blue) = (v * 1.04f, v, v * 0.95f);
                    float away = MathF.Abs(turn) * MathF.PI / 180f * Rim; // along the rim from its top
                    float mark = Smooth((15f - away) / 1.5f);
                    (red, green, blue) = (Mix(red, 0.95f * light, mark), Mix(green, 0.66f * light, mark), Mix(blue, 0.23f * light, mark));
                }
                else if (hub < 0.5f)
                {
                    float v = 0.15f * light + 0.10f * shine + 0.22f * Smooth(1f - MathF.Abs(hub + 5f) / 2.5f), fir = Fir(px, py);
                    (red, green, blue) = (Mix(v, 0.72f, fir), Mix(v, 0.75f, fir), Mix(v, 0.72f, fir));
                }
                else
                {
                    float brushed = (Noise((int)(r * 1.5f), 3) - 0.5f) * 0.05f, v = 0.46f * light + 0.14f * shine + brushed;
                    red = green = blue = v;
                }
                int at = (y * Size + x) * 4;
                sheet[at] = Byte(red);
                sheet[at + 1] = Byte(green);
                sheet[at + 2] = Byte(blue);
                sheet[at + 3] = Byte(covered);
            }
            return sheet;
        }

        private static float High(float px, float py)
        {
            float r = MathF.Sqrt(px * px + py * py), off = MathF.Abs(r - Rim), high = 0f;
            if (off < Thick)
            {
                high = 14f + 0.80f * MathF.Sqrt(Thick * Thick - off * off);
                // Eight hollows for the fingers behind it are felt as waves, and the seam runs round the inner side.
                float turn = MathF.Atan2(px, -py) * 180f / MathF.PI, seam = r - (Rim - Thick * 0.55f), stitch = MathF.Abs((turn / 3f) - MathF.Round(turn / 3f));
                high += 1.1f * MathF.Cos(turn * 24f * MathF.PI / 180f) * (1f - off / Thick);
                high -= 2.6f * Smooth(1f - MathF.Abs(seam) / 2.6f) * (stitch < 0.32f ? 0.25f : 1f);
            }
            else if (r < HubRadius) high = 16f + 5f * Smooth((HubRadius - r) / 8f);
            else
            {
                float spoke = Spokes(px, py, 0f);
                if (spoke < 0f) high = 6f + 5f * Smooth(-spoke / 6f) - 4f * Smooth(-Spokes(px, py, 11f) / 4f); // pressed in along the middle
            }
            return high;
        }

        /// <summary>Two to the sides, a little below the middle, and one down. Broader at the hub.</summary>
        private static float Spokes(float px, float py, float inside)
        {
            float least = float.MaxValue;
            foreach (float turn in new[] { 98f, -98f, 180f })
            {
                float a = turn * MathF.PI / 180f, along = px * MathF.Sin(a) - py * MathF.Cos(a), across = MathF.Abs(px * MathF.Cos(a) + py * MathF.Sin(a));
                float half = 25f - 8f * Math.Clamp(along / Rim, 0f, 1f) - inside, from = inside > 0f ? HubRadius + inside : 0f, to = Rim - Thick * 0.5f - (inside > 0f ? Thick * 0.5f + inside : 0f);
                least = MathF.Min(least, MathF.Max(across - half, MathF.Max(from - along, along - to)));
            }
            return least;
        }

        /// <summary>The slats that fall away from a spine, as in the grille and the tyres of our trucks.</summary>
        private static float Fir(float px, float py)
        {
            float line = MathF.Max(MathF.Abs(px) - 1.8f, MathF.Abs(py) - 25f);
            for (int i = 0; i < 4; i++)
            {
                float top = -21f + i * 12f, reach = 8f + i * 4.5f;
                line = MathF.Min(line, MathF.Max(MathF.Abs(py - top - MathF.Abs(px) * 0.62f) - 2.2f, MathF.Abs(px) - reach));
            }
            return Math.Clamp(0.5f - line, 0f, 1f);
        }

        private static float Mix(float a, float b, float t) => a + (b - a) * t;
        private static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }
        private static byte Byte(float v) => (byte)MathF.Round(Math.Clamp(v, 0f, 1f) * 255f);

        /// <summary>Always the same number between 0 and 1 for the same place.</summary>
        private static float Noise(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }
}
