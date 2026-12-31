using System.Threading.Tasks;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>The pictures of the map: the land from above with its roads, mud, trees and rocks, and the arrow for the truck.</summary>
    public class MapPicture
    {
        private readonly float Pixel; // m

        public readonly Texture2D Map, Arrow;

        /// <summary>Drawn once, from what stands on the land now.</summary>
        public MapPicture(Land land)
        {
            Pixel = land.IsLarge ? 2f : 1.5f;
            Map = Draw(land);
            Arrow = Pointer();
        }

        /// <summary>Pictures made by code stay in memory until they are given back.</summary>
        public void Free()
        {
            Object.Destroy(Map);
            Object.Destroy(Arrow);
        }

        /// <summary>For the test: 1 works it out row after row; and a copy that can be read stays.</summary>
        public static int Threads = -1;
        public static bool KeepCopy;

        private static void Rows(int count, System.Action<int> row) => Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = Threads }, row);

        private Texture2D Draw(Land land)
        {
            int w = Mathf.RoundToInt((land.MaxX - land.MinX) / Pixel), h = Mathf.RoundToInt((land.MaxZ - land.MinZ) / Pixel);
            var heights = new float[(w + 1) * (h + 1)];
            // Each row follows from the land alone, so all cores work on it, and the picture is the same.
            Rows(h + 1, z => { for (int x = 0; x <= w; x++) heights[z * (w + 1) + x] = land.Natural(land.MinX + x * Pixel, land.MinZ + z * Pixel); });
            var pixels = new Color32[w * h];
            Rows(h, z =>
            {
                for (int x = 0; x < w; x++)
                {
                    int i = z * (w + 1) + x;
                    float here = heights[i], east = heights[i + 1], north = heights[i + w + 1];
                    float light = Mathf.Clamp(0.86f + ((east - here) - (north - here)) * 0.42f / Pixel, 0.35f, 1.25f); // lit from the north-west
                    Color low = new Color(0.45f, 0.55f, 0.34f), high = new Color(0.62f, 0.56f, 0.42f);
                    Color c = Color.Lerp(low, high, here / 45f);
                    float px = land.MinX + x * Pixel, pz = land.MinZ + z * Pixel;
                    if (px > land.FlatMinX && px < land.FlatMaxX && pz > land.FlatMinZ && pz < land.FlatMaxZ) c = new Color(0.66f, 0.58f, 0.45f);
                    c = Color.Lerp(c, new Color(0.95f, 0.96f, 1f), Land.Snow(px, here, pz));
                    bool major = Mathf.Floor(here / 25f) != Mathf.Floor(east / 25f) || Mathf.Floor(here / 25f) != Mathf.Floor(north / 25f);
                    bool line = Mathf.Floor(here / 5f) != Mathf.Floor(east / 5f) || Mathf.Floor(here / 5f) != Mathf.Floor(north / 5f);
                    c *= light * (major ? 0.62f : line ? 0.82f : 1f);
                    c.a = 1f;
                    pixels[z * w + x] = c;
                }
            });

            void Dot(float x, float z, float radius, Color color)
            {
                float cx = (x - land.MinX) / Pixel, cz = (z - land.MinZ) / Pixel;
                for (int pz = Mathf.Max(0, (int)(cz - radius)); pz <= Mathf.Min(h - 1, (int)(cz + radius)); pz++)
                for (int px = Mathf.Max(0, (int)(cx - radius)); px <= Mathf.Min(w - 1, (int)(cx + radius)); px++)
                    if ((px - cx) * (px - cx) + (pz - cz) * (pz - cz) <= radius * radius) pixels[pz * w + px] = color;
            }
            foreach (WinchAnchor anchor in WinchAnchor.All)
                Dot(anchor.transform.position.x, anchor.transform.position.z, 1.3f, anchor.radius > 0f ? new Color(0.16f, 0.30f, 0.16f) : new Color(0.38f, 0.36f, 0.34f));
            foreach (MudField mud in Object.FindObjectsByType<MudField>(FindObjectsSortMode.None))
            {
                Vector3 size = mud.GetComponent<BoxCollider>().size;
                for (float a = -size.z * 0.5f; a < size.z * 0.5f; a += 1f)
                for (float b = -size.x * 0.5f; b < size.x * 0.5f; b += 1f)
                {
                    Vector3 p = mud.transform.TransformPoint(b, 0f, a);
                    Dot(p.x, p.z, 0.8f, new Color(0.36f, 0.24f, 0.14f));
                }
            }
            if (land.IsLarge) Roads(land, pixels, w, h);
            else foreach (float radius in new[] { 3.1f, 1.9f }) // dark edge first, colour on top
                for (int r = 0; r < land.Routes.Length; r++)
                    for (int i = 0; i < land.Routes[r].Count; i++)
                        Dot(land.Routes[r].X[i], land.Routes[r].Z[i], radius, radius > 2f ? new Color(0.10f, 0.09f, 0.08f) : RouteColors.Of(r));

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texture.SetPixels32(pixels);
            texture.Apply(true, land.IsLarge && !KeepCopy); // of the large one no second copy is kept: 6 MB
            return texture;
        }

        /// <summary>The roads with smooth edges: by how far each point is from the middle of the nearest one.</summary>
        private void Roads(Land land, Color32[] pixels, int w, int h)
        {
            const float reach = 3.6f; // points of the picture
            var near = new float[pixels.Length];
            for (int i = 0; i < near.Length; i++) near[i] = reach;
            var whose = new byte[pixels.Length];
            for (int r = 0; r < land.Routes.Length; r++)
                for (int i = 0; i < land.Routes[r].Count; i++)
                {
                    float cx = (land.Routes[r].X[i] - land.MinX) / Pixel, cz = (land.Routes[r].Z[i] - land.MinZ) / Pixel;
                    for (int z = Mathf.Max(0, (int)(cz - reach)); z <= Mathf.Min(h - 1, (int)(cz + reach) + 1); z++)
                    for (int x = Mathf.Max(0, (int)(cx - reach)); x <= Mathf.Min(w - 1, (int)(cx + reach) + 1); x++)
                    {
                        float away = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
                        if (away < near[z * w + x]) (near[z * w + x], whose[z * w + x]) = (away, (byte)r);
                    }
                }
            for (int i = 0; i < pixels.Length; i++)
            {
                if (near[i] >= reach) continue;
                Color c = Color.Lerp(pixels[i], new Color(0.10f, 0.09f, 0.08f), reach - near[i]);
                pixels[i] = Color.Lerp(c, RouteColors.Of(whose[i]), 2.4f - near[i]);
            }
        }

        private static Texture2D Pointer()
        {
            const int n = 48;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n; // a pointed shape with a notch behind
                float half = (1f - v) * 0.78f, notch = 0.30f * (1f - Mathf.Abs(u));
                bool inside = Mathf.Abs(u) < half && v > notch;
                bool core = Mathf.Abs(u) < half - 0.16f && v > notch + 0.10f;
                texture.SetPixel(x, y, core ? Color.white : inside ? new Color(0.1f, 0.1f, 0.1f) : Color.clear);
            }
            texture.Apply();
            return texture;
        }
    }
}
