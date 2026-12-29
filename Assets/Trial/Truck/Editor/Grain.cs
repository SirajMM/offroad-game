using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// The fine structure of the materials, reckoned from noise: eight pictures that repeat without a seam.
    /// Red and green: slope. Blue: lighter or darker. Alpha: smoother or rougher. Half means no change.
    /// </summary>
    public static class Grain
    {
        public const int Size = 512, Columns = 4, Rows = 2;

        private static float Hash(int x, int y, int seed) { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffffff) / 16777215f; }

        /// <summary>Smooth noise with a whole number of cells, so that it repeats.</summary>
        private static float Noise(float u, float v, int cu, int cv, int seed)
        {
            float x = u * cu, y = v * cv;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            float fx = x - i, fy = y - j;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            int W(int a, int n) => ((a % n) + n) % n;
            float a00 = Hash(W(i, cu), W(j, cv), seed), a10 = Hash(W(i + 1, cu), W(j, cv), seed), a01 = Hash(W(i, cu), W(j + 1, cv), seed), a11 = Hash(W(i + 1, cu), W(j + 1, cv), seed);
            return Mathf.Lerp(Mathf.Lerp(a00, a10, fx), Mathf.Lerp(a01, a11, fx), fy);
        }

        private static float Layers(float u, float v, int cu, int cv, int seed, int count)
        {
            float sum = 0f, weight = 0f, w = 1f;
            for (int i = 0; i < count; i++) { sum += Noise(u, v, cu << i, cv << i, seed + i) * w; weight += w; w *= 0.55f; }
            return sum / weight;
        }

        /// <summary>Way to the nearest and second nearest of scattered points.</summary>
        private static Vector2 Cells(float u, float v, int c, int seed)
        {
            float x = u * c, y = v * c, a = 9f, b = 9f;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            for (int dj = -1; dj <= 1; dj++)
            for (int di = -1; di <= 1; di++)
            {
                int ci = ((i + di) % c + c) % c, cj = ((j + dj) % c + c) % c;
                float px = i + di + Hash(ci, cj, seed), py = j + dj + Hash(ci, cj, seed + 7), d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < a) { b = a; a = d; } else if (d < b) b = d;
            }
            return new Vector2(a, b);
        }

        private static float Saturate(float f) => Mathf.Clamp01(f);
        private static float Step(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        // Height, tone and smoothness of a point of each layer; tone and smoothness around zero.
        private static Vector3 At(int layer, float u, float v)
        {
            switch (layer)
            {
                case SkinValues.Sheet:
                {
                    // Paint on sheet: the skin of an orange, seen only in reflections; rubbed patches; a few scratches.
                    float peel = Layers(u, v, 60, 60, 1, 2), patch = Layers(u, v, 4, 4, 5, 4), scratch = 0f;
                    for (int k = 0; k < 14; k++)
                    {
                        float a = (Hash(k, 3, 77) - 0.5f) * 1.1f, x0 = Hash(k, 1, 77), y0 = Hash(k, 2, 77), length = 0.06f + 0.16f * Hash(k, 4, 77);
                        float dx = Mathf.Repeat(u - x0 + 0.5f, 1f) - 0.5f, dy = Mathf.Repeat(v - y0 + 0.5f, 1f) - 0.5f, along = dx * Mathf.Cos(a) + dy * Mathf.Sin(a), off = Mathf.Abs(-dx * Mathf.Sin(a) + dy * Mathf.Cos(a));
                        scratch = Mathf.Max(scratch, Saturate(1f - off * 700f) * Step(length, length * 0.6f, Mathf.Abs(along)));
                    }
                    return new Vector3(peel * 0.10f + patch * 0.35f - scratch * 0.10f, (patch - 0.5f) * 0.35f + scratch * 0.30f + (peel - 0.5f) * 0.05f, (patch - 0.5f) * 0.9f - scratch * 0.5f);
                }
                case SkinValues.Cast:
                {
                    float sand = Layers(u, v, 48, 48, 11, 3), lump = Layers(u, v, 6, 6, 15, 3);
                    return new Vector3(sand * 0.9f + lump * 0.8f, (lump - 0.5f) * 0.7f + (sand - 0.5f) * 0.35f, (sand - 0.5f) * 0.6f);
                }
                case SkinValues.Brushed:
                {
                    float line = Noise(u, v, 4, 256, 21) * 0.6f + Noise(u, v, 9, 170, 22) * 0.4f, patch = Layers(u, v, 3, 5, 24, 4), spot = Step(0.62f, 0.80f, Layers(u, v, 14, 14, 27, 3));
                    return new Vector3(line * 0.22f + patch * 0.3f, (patch - 0.5f) * 0.55f + (line - 0.5f) * 0.18f - spot * 0.22f, (line - 0.5f) * 0.30f + (patch - 0.5f) * 0.6f - spot * 0.4f);
                }
                case SkinValues.Grain:
                {
                    float fine = Layers(u, v, 64, 64, 31, 3), scuff = Layers(u, v, 5, 5, 35, 5);
                    return new Vector3(fine * 0.55f + scuff * 0.5f, (scuff - 0.5f) * 0.9f + (fine - 0.5f) * 0.3f, (scuff - 0.5f) * 0.6f);
                }
                case SkinValues.Planks:
                {
                    // Grain runs along u, bent round two knots.
                    float bend = Layers(u, v, 2, 4, 41, 3) * 0.16f, knot = 0f;
                    foreach (Vector2 k in new[] { new Vector2(0.27f, 0.36f), new Vector2(0.74f, 0.81f) })
                    {
                        float dx = (Mathf.Repeat(u - k.x + 0.5f, 1f) - 0.5f) * 2.2f, dy = Mathf.Repeat(v - k.y + 0.5f, 1f) - 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                        bend += 0.05f * Mathf.Exp(-d * 14f);
                        knot = Mathf.Max(knot, Step(0.045f, 0.015f, d));
                    }
                    float ring = 0.5f + 0.5f * Mathf.Sin((v + bend) * 2f * Mathf.PI * 13f), fibre = Noise(u, v, 8, 220, 44), crack = Step(0.80f, 0.90f, Noise(u, v + bend, 3, 40, 46)) * Step(0.35f, 0.6f, Noise(u, v, 6, 9, 47)), grey = Layers(u, v, 3, 3, 48, 4);
                    return new Vector3(ring * 0.5f + fibre * 0.5f - crack * 1.6f, (ring - 0.5f) * 0.30f + (fibre - 0.5f) * 0.35f - crack * 0.6f - knot * 0.5f + (grey - 0.5f) * 0.7f, (fibre - 0.5f) * 0.3f - crack * 0.3f);
                }
                case SkinValues.Weave:
                {
                    // Twill: threads over two, under two.
                    const int n = 32;
                    float x = u * n, y = v * n;
                    int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
                    bool over = ((i + j) & 3) < 2;
                    float across = over ? x - i : y - j, along = over ? y - j : x - i, round = Mathf.Sin(across * Mathf.PI), tone = Hash(over ? i & 31 : j & 31, over ? 1 : 2, 51), dust = Layers(u, v, 4, 4, 53, 3);
                    return new Vector3((over ? 1f : 0.82f) * round * 1.6f + Mathf.Sin(along * Mathf.PI) * 0.3f, (round - 0.65f) * 0.55f + (tone - 0.5f) * 0.25f + (dust - 0.5f) * 0.3f, (round - 0.5f) * 0.2f);
                }
                case SkinValues.Studs:
                {
                    // Tread plate: raised bars that take turns in lying one way and the other.
                    const int n = 6;
                    float x = u * n, y = v * n, high = 0f;
                    for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        int i = Mathf.FloorToInt(x) + di, j = Mathf.FloorToInt(y) + dj;
                        float px = x - i - 0.5f, py = y - j - 0.5f, sign = ((i + j) & 1) == 0 ? 1f : -1f, a = (px + sign * py) * 0.7071f, b = (px - sign * py) * 0.7071f;
                        high = Mathf.Max(high, Saturate(1.25f - Mathf.Sqrt(a * a / 0.30f + b * b / 0.012f) * 1.15f));
                    }
                    high = Step(0f, 0.7f, high);
                    float grime = Layers(u, v, 5, 5, 61, 4), fine = Layers(u, v, 60, 60, 66, 2);
                    return new Vector3(high * 5f + fine * 0.25f, (high - 0.55f) * 0.75f + (grime - 0.5f) * 0.6f, (high - 0.5f) * 0.55f + (grime - 0.5f) * 0.5f);
                }
                default:
                {
                    Vector2 cell = Cells(u, v, 40, 71);
                    float groove = Step(0.02f, 0.28f, cell.y - cell.x), dust = Layers(u, v, 4, 4, 75, 3);
                    return new Vector3(groove * 0.9f, (groove - 0.8f) * 0.25f + (dust - 0.5f) * 0.2f, (groove - 0.7f) * 0.25f + (dust - 0.5f) * 0.2f);
                }
            }
        }

        public static Color32[] Picture()
        {
            int width = Size * Columns, height = Size * Rows;
            var picture = new Color32[width * height];
            byte Byte(float f) => (byte)Mathf.RoundToInt(Mathf.Clamp01(f) * 255f);
            Parallel.For(0, Columns * Rows, new ParallelOptions { MaxDegreeOfParallelism = 6 }, layer =>
            {
                var at = new Vector3[Size * Size];
                for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) at[y * Size + x] = At(layer, (x + 0.5f) / Size, (y + 0.5f) / Size);
                // The importer counts the pictures from the top left.
                int left = layer % Columns * Size, low = (Rows - 1 - layer / Columns) * Size;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = at[y * Size + (x + 1) % Size].x - at[y * Size + (x + Size - 1) % Size].x, dy = at[(y + 1) % Size * Size + x].x - at[(y + Size - 1) % Size * Size + x].x;
                    Vector3 n = new Vector3(-dx * 2.2f, -dy * 2.2f, 1f).normalized, p = at[y * Size + x];
                    picture[(low + y) * width + left + x] = new Color32(Byte(n.x * 0.5f + 0.5f), Byte(n.y * 0.5f + 0.5f), Byte(0.5f + p.y * 0.5f), Byte(0.5f + p.z * 0.5f));
                }
            });
            return picture;
        }
    }
}
