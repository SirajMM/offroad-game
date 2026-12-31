using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Offroad.Trial
{
    /// <summary>
    /// What the wood, the sheet metal and the signs of the loading places look like close by. All of it is drawn here from noise and lines when the place is built: no photo, nothing from
    /// anybody else. Four layers of one size: slope (r, g), tone (b) and what the layer says about cracks, rust or paint (a).
    /// </summary>
    internal static class PlacePictures
    {
        public const int Boards = 0, CutEnd = 1, Sheet = 2, Sign = 3, Bark = 4, Stone = 5, Glass = 6, Lamp = 7; // the first four are layers of the picture, the others are made in the shader
        private const int Size = 512;

        public static Texture2DArray Draw()
        {
            var all = new Texture2DArray(Size, Size, 4, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.MipChain) { name = "Places", wrapMode = TextureWrapMode.Repeat, anisoLevel = 6 };
            Fill(all, Boards, Board, 2.2f, 1.1f);
            Fill(all, CutEnd, End, 1.5f, 1.5f);
            Fill(all, Sheet, Metal, 1.4f, 1.4f);
            Fill(all, Sign, Paint, 1f, 1f);
            all.Apply(true, true);
            return all;
        }

        /// <param name="look">Height, tone and what else, 0 to 1, for a place on the picture, 0 to 1.</param>
        private static void Fill(Texture2DArray into, int layer, System.Func<float, float, Vector3> look, float steepX, float steepY)
        {
            var v = new Vector3[Size * Size];
            Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) v[y * Size + x] = look((x + 0.5f) / Size, (y + 0.5f) / Size); });
            var points = new Color32[Size * Size];
            Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = v[y * Size + (x + Size - 1) % Size].x - v[y * Size + (x + 1) % Size].x, dy = v[(y + Size - 1) % Size * Size + x].x - v[(y + 1) % Size * Size + x].x;
                    points[y * Size + x] = new Color(Mathf.Clamp01(0.5f + dx * steepX), Mathf.Clamp01(0.5f + dy * steepY), Mathf.Clamp01(v[y * Size + x].y), Mathf.Clamp01(v[y * Size + x].z));
                }
            });
            into.SetPixels32(points, layer);
        }

        private static float N(float x, float y, int roundX, int roundY, int seed) => GroundPictures.Noise(x * roundX, y * roundY, roundX, seed, roundY);
        private static float Smooth(float from, float to, float v) { v = Mathf.Clamp01((v - from) / (to - from)); return v * v * (3f - 2f * v); }
        private static float Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffu) / 65535f; } }

        /// <summary>Four boards above each other, 2 m long and 0.2 m wide: grain that runs round knots, long cracks, saw marks, dark ends of nails are not here.</summary>
        private static Vector3 Board(float x, float y)
        {
            int b = Mathf.Min(3, (int)(y * 4f));
            float across = y * 4f - b, knots = 0f, push = 0f;
            for (int k = 0; k < 3; k++)
            {
                float cx = (k + 0.15f + 0.7f * Hash(b * 7 + k, 3)) / 3f, cy = 0.2f + 0.6f * Hash(b * 7 + k, 5), size = 0.55f + 0.7f * Hash(b * 7 + k, 9);
                float dx = (x - cx) * 2f / (0.030f * size), dy = (across - cy) * 0.2f / (0.017f * size), d = Mathf.Sqrt(dx * dx * 0.55f + dy * dy);
                knots = Mathf.Max(knots, Smooth(1.15f, 0.75f, d) * (0.75f + 0.25f * Mathf.Sin(d * 14f)));
                push += (across - cy) * Mathf.Exp(-dx * dx * 0.035f - dy * dy * 0.05f) * 0.75f; // the grain makes way
            }
            float g = across - push, wave = 0.05f * N(x, g * 0.25f, 3, 4, 100 + b);
            float broad = N(x, g + wave, 3, 9, 110 + b), fine = N(x, g + wave, 9, 34, 120 + b), hair = N(x, g + wave, 22, 90, 130 + b);
            float early = 0.5f + 0.5f * Mathf.Sin((g + wave) * 62f + broad * 7f); // rings, cut along
            float crack = Smooth(0.055f, 0.0f, Mathf.Abs(N(x, g + wave, 4, 7, 140 + b))) * Smooth(0.05f, 0.30f, N(x, across * 0.25f, 5, 3, 150 + b));
            crack = Mathf.Max(crack, 0.55f * Smooth(0.05f, 0.0f, Mathf.Abs(N(x, g + wave, 7, 17, 160 + b))) * Smooth(0.0f, 0.3f, N(x, across * 0.25f, 9, 5, 170 + b)));
            float saw = 0.5f + 0.5f * Mathf.Sin(x * 2f * Mathf.PI * 170f + 3f * N(x, across * 0.25f, 11, 3, 180 + b));
            float tone = 0.50f + 0.16f * broad + 0.17f * (early - 0.5f) + 0.20f * fine + 0.16f * hair + 0.03f * (saw - 0.5f);
            tone = Mathf.Lerp(tone, 0.20f, knots * 0.85f);
            float height = 0.40f * early * 0.6f + 0.22f * fine + 0.14f * hair + 0.02f * saw + 0.25f * knots - 0.9f * crack;
            return new Vector3(height, tone, Mathf.Max(crack, knots * 0.35f));
        }

        /// <summary>The sawn end of a log, its middle at 0.5, 0.5 and its bark at 0.5 from there: rings, cracks from the heart, marks of the chain.</summary>
        private static Vector3 End(float x, float y)
        {
            float dx = x - 0.51f, dy = y - 0.485f, r = Mathf.Sqrt(dx * dx + dy * dy) * 2f, a = Mathf.Atan2(dy, dx);
            float bend = 0.05f * N(x, y, 5, 5, 201) + 0.02f * N(x, y, 13, 13, 202), ring = r + bend;
            float spacing = ring * 26f + 1.6f * Mathf.Sin(ring * 9f) + 0.8f * Mathf.Sin(ring * 23f + 1f), early = spacing - Mathf.Floor(spacing);
            float line = Smooth(0.45f, 0.95f, early) * Smooth(1.0f, 0.95f, early);
            float cracks = 0f;
            for (int i = 0; i < 9; i++)
            {
                float at = i * 0.698f + 0.45f * (Hash(i, 71) - 0.5f) + 0.10f * N(x, y, 9, 9, 210), off = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, at * Mathf.Rad2Deg)) * Mathf.Deg2Rad * r;
                float reach = i % 3 == 0 ? 0.92f : 0.35f + 0.35f * Hash(i, 73), wide = 0.028f * (i % 3 == 0 ? 1f : 0.55f) * Smooth(reach, reach * 0.2f, r);
                if (r < reach) cracks = Mathf.Max(cracks, Smooth(wide, wide * 0.35f, off));
            }
            float chain = 0.5f + 0.5f * Mathf.Sin((x * 0.94f + y * 0.34f) * 2f * Mathf.PI * 31f + 5f * N(x, y, 3, 3, 220));
            float heart = Smooth(0.62f, 0.40f, ring + 0.05f * N(x, y, 7, 7, 230)), rough = N(x, y, 40, 40, 240);
            float tone = 0.62f - 0.20f * line - 0.15f * heart + 0.07f * (chain - 0.5f) + 0.10f * rough;
            return new Vector3(0.10f * chain * 1.2f + 0.05f * line + 0.06f * rough - 0.55f * cracks, tone, cracks);
        }

        /// <summary>Sheet or steel: streaks along x, small dents, and where rust begins.</summary>
        private static Vector3 Metal(float x, float y)
        {
            float run = N(x, y, 3, 38, 301) + 0.6f * N(x, y, 7, 90, 302), cloud = N(x, y, 5, 5, 303) + 0.5f * N(x, y, 11, 11, 304) + 0.25f * N(x, y, 26, 26, 305), grit = N(x, y, 70, 70, 306);
            float rust = Mathf.Clamp01(0.42f + 0.42f * cloud + 0.16f * run + 0.10f * grit), eaten = Smooth(0.62f, 0.85f, rust);
            return new Vector3(0.35f * N(x, y, 6, 6, 307) + eaten * (0.10f + 0.12f * grit), 0.5f + 0.18f * run + 0.16f * cloud + 0.08f * grit, rust);
        }

        /// <summary>
        /// Lower half: the board at a loading place, twice as wide as high: three logs, an arrow down to the ground, a white rim. Upper half: two marks for crates, "this side up" and a number.
        /// Painted by hand: the edges are not quite straight and the paint is thin in places.
        /// </summary>
        private static Vector3 Paint(float x, float y)
        {
            float shaky = 0.0035f * N(x, y, 17, 17, 401), thin = N(x, y, 23, 23, 402) + 0.7f * N(x, y, 61, 61, 403), on;
            if (y < 0.5f)
            {
                var p = new Vector2(x * 2f + shaky, y * 2f + shaky); // 2 by 1
                float Disc(float cx, float cy, float r) => Vector2.Distance(p, new Vector2(cx, cy)) - r;
                float rim = Mathf.Abs(Box(p, 1f, 0.5f, 0.92f, 0.42f)) - 0.018f;
                float logs = Mathf.Min(Mathf.Min(Mathf.Abs(Disc(0.46f, 0.33f, 0.115f)) - 0.03f, Mathf.Abs(Disc(0.76f, 0.33f, 0.115f)) - 0.03f), Mathf.Abs(Disc(0.61f, 0.585f, 0.115f)) - 0.03f);
                float shaft = Box(p, 1.42f, 0.62f, 0.055f, 0.17f), t = p.y - 0.27f, head = Mathf.Max(Mathf.Abs(p.x - 1.42f) - t * 0.95f, p.y - 0.47f), floor = Box(p, 1.42f, 0.205f, 0.23f, 0.026f);
                on = Mathf.Min(Mathf.Min(rim, logs), Mathf.Min(shaft, Mathf.Min(head, floor)));
            }
            else
            {
                bool second = x >= 0.5f;
                var p = new Vector2((second ? x - 0.5f : x) * 2f + shaky, (y - 0.5f) * 2f + shaky); // 1 by 1
                on = 9f;
                if (!second)
                {
                    foreach (float cx in new[] { 0.32f, 0.68f }) on = Mathf.Min(on, Mathf.Min(Box(p, cx, 0.42f, 0.04f, 0.16f), Mathf.Max(Mathf.Abs(p.x - cx) - (0.80f - p.y) * 0.62f, 0.56f - p.y)));
                    on = Mathf.Min(on, Box(p, 0.5f, 0.17f, 0.32f, 0.03f));
                }
                else
                    for (int c = 0; c < 4; c++)
                    {
                        string strokes = Strokes.Of("T-26"[c]);
                        for (int i = 0; i + 3 < strokes.Length; i += 4)
                            on = Mathf.Min(on, Line(p, new Vector2(0.10f + c * 0.21f + (strokes[i] - '0') * 0.038f, 0.36f + (strokes[i + 1] - '0') * 0.05f), new Vector2(0.10f + c * 0.21f + (strokes[i + 2] - '0') * 0.038f, 0.36f + (strokes[i + 3] - '0') * 0.05f)) - 0.020f);
                    }
            }
            return new Vector3(0f, 0.5f + 0.25f * thin, Smooth(0.006f, -0.006f, on) * Smooth(-1.0f, -0.35f, thin));
        }

        private static float Box(Vector2 p, float cx, float cy, float hx, float hy) => Mathf.Max(Mathf.Abs(p.x - cx) - hx, Mathf.Abs(p.y - cy) - hy);
        private static float Line(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
