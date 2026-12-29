using System;

namespace Offroad.EditorTools
{
    /// <summary>
    /// The two pedals: a plate of worn steel with rubber bars, as in a working truck. Drawn as heights and lit from above, so that
    /// edges, bars and bolts fit together. Without Unity.
    /// </summary>
    public static class PedalDrawing
    {
        public const int Width = 512, Height = 432;
        /// <summary>Pixels from the top left: x, y, width, height.</summary>
        public static readonly int[] Drive = { 8, 8, 200, 416 }, Brake = { 224, 8, 280, 248 };

        /// <summary>Four bytes for each pixel, red, green, blue and how much is covered, from the top left.</summary>
        public static byte[] Sheet()
        {
            var sheet = new byte[Width * Height * 4];
            Plate(sheet, Drive, 7);
            Plate(sheet, Brake, 3);
            return sheet;
        }

        private static void Plate(byte[] sheet, int[] cell, int bars)
        {
            int w = cell[2], h = cell[3];
            const float corner = 26f, edge = 16f, bolt = 9f;
            float High(float x, float y)
            {
                float taper = 1f + 0.10f * (0.5f - y / h); // seen from the seat: the upper end is further away
                float px = (x - w * 0.5f) * taper + w * 0.5f;
                float plate = Shapes.Box(px, y, w * 0.5f, h * 0.5f, w * 0.5f - 8f, h * 0.5f - 4f, corner);
                float high = Smooth(-plate / 7f) * 7f;
                // Bars of rubber, let into the plate.
                float room = h - 2f * edge - 44f, step = room / bars;
                for (int i = 0; i < bars; i++)
                {
                    float bar = Shapes.Box(px, y, w * 0.5f, edge + 22f + step * (i + 0.5f), w * 0.5f - 34f, step * 0.5f - 7f, 9f);
                    high += Smooth(-bar / 5f) * 6f - (bar > 0f && bar < 5f ? 1.6f * (1f - bar / 5f) : 0f);
                }
                foreach (float by in new[] { edge + 9f, h - edge - 9f })
                    foreach (float bx in new[] { 32f, w - 32f })
                    {
                        float d = MathF.Sqrt((px - bx) * (px - bx) + (y - by) * (y - by));
                        high += Smooth((bolt - d) / 4f) * 3f - (d > bolt && d < bolt + 3f ? 1f : 0f);
                    }
                return high;
            }
            bool Rubber(float x, float y)
            {
                float taper = 1f + 0.10f * (0.5f - y / h), px = (x - w * 0.5f) * taper + w * 0.5f, step = (h - 2f * edge - 44f) / bars;
                for (int i = 0; i < bars; i++) if (Shapes.Box(px, y, w * 0.5f, edge + 22f + step * (i + 0.5f), w * 0.5f - 34f, step * 0.5f - 7f, 9f) < -1.5f) return true;
                return false;
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float cx = x + 0.5f, cy = y + 0.5f, taper = 1f + 0.10f * (0.5f - cy / h), px = (cx - w * 0.5f) * taper + w * 0.5f;
                float covered = Math.Clamp(0.5f - Shapes.Box(px, cy, w * 0.5f, h * 0.5f, w * 0.5f - 8f, h * 0.5f - 4f, corner), 0f, 1f);
                float dx = High(cx + 1f, cy) - High(cx - 1f, cy), dy = High(cx, cy + 1f) - High(cx, cy - 1f);
                float length = MathF.Sqrt(dx * dx + dy * dy + 4f), nx = -dx / length, ny = -dy / length, nz = 2f / length;
                float light = MathF.Max(0f, nx * -0.32f + ny * -0.62f + nz * 0.72f);
                bool rubber = Rubber(cx, cy);
                // Steel is brushed across and worn brighter where the boot rubs; rubber is dull.
                float brushed = (Noise(y, 1) - 0.5f) * 0.07f + (Noise(y * 7 + x / 23, 2) - 0.5f) * 0.05f, worn = 0.10f * MathF.Exp(-MathF.Pow((cy / h - 0.45f) * 3f, 2f));
                float shade = rubber ? 0.13f + 0.16f * light : 0.30f + 0.36f * light + brushed + worn;
                float shine = MathF.Pow(MathF.Max(0f, light), 14f) * (rubber ? 0.05f : 0.20f);
                float v = shade + shine;
                int at = ((cell[1] + y) * Width + cell[0] + x) * 4;
                sheet[at] = Byte(v * 1.00f);
                sheet[at + 1] = Byte(v * 1.01f);
                sheet[at + 2] = Byte(v * 0.99f);
                sheet[at + 3] = Byte(covered);
            }
        }

        private static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3f - 2f * t); }
        private static byte Byte(float v) => (byte)MathF.Round(Math.Clamp(v, 0f, 1f) * 255f);

        /// <summary>Always the same number between 0 and 1 for the same place.</summary>
        private static float Noise(int n, int seed)
        {
            uint h = (uint)(n * 374761393 + seed * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }
}
