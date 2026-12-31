using System;
using UnityEngine;

namespace Offroad.Trial
{
    /// <summary>
    /// What stands at a loading place, in our own design: a lapped-board hut on field stones with a ribbed sheet roof, stacked trunks held by stakes and straps, drums, crates and the boards at both ends.
    /// Each fills the same space as the plain thing it stands for, because that is what wheels and winch find. Three steps of detail: 0 from near, 1 from about 45 m, 2 from about 110 m.
    /// </summary>
    internal static class PlaceShapes
    {
        internal static readonly Color Tarred = new Color(0.335f, 0.262f, 0.205f), Trim = new Color(0.50f, 0.475f, 0.42f), Raw = new Color(0.545f, 0.450f, 0.335f), Grey = new Color(0.455f, 0.415f, 0.36f),
            Zinc = new Color(0.52f, 0.53f, 0.53f), Dark = new Color(0.12f, 0.11f, 0.10f), Iron = new Color(0.27f, 0.265f, 0.26f), Fieldstone = new Color(0.47f, 0.455f, 0.43f), Bark = new Color(0.80f, 0.75f, 0.70f), Cut = new Color(0.68f, 0.555f, 0.40f), Leaf = new Color(0.27f, 0.36f, 0.30f), Strap = new Color(0.62f, 0.30f, 0.09f);

        private static float Smooth(float from, float to, float v) { v = Mathf.Clamp01((v - from) / (to - from)); return v * v * (3f - 2f * v); }

        /// <summary>Its door looks to -x, as that of <see cref="Props.Hut"/>. What stands out beyond the walls is thin or above head height.</summary>
        /// <param name="lamp">Where the bulb is.</param>
        public static void Hut(PlaceMesh m, Vector3 size, int step, out Vector3 lamp)
        {
            const float foot = 0.25f;
            float hx = size.x * 0.5f, hz = size.z * 0.5f, half = hx + 0.30f, rise = half * 0.5f, eave = foot + size.y - 0.12f, top = foot + size.y, verge = hz + 0.30f;
            float Roof(float x) => eave + rise * (1f - Mathf.Abs(x) / half);
            // Under the roof edge and between the boards it is dark; more so the deeper.
            m.Open = (p, n) => 1f - 0.62f * Smooth(1.15f, 0.05f, Roof(p.x) - p.y) * (Mathf.Abs(n.y) < 0.7f || n.y < 0f ? 1f : 0f);

            // Field stones in mortar.
            (m.Tint, m.Picture, m.Wear) = (new Color(0.36f, 0.34f, 0.31f), PlacePictures.Stone, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Flat(new Vector3(s * hx, -0.25f, -hz), new Vector3(s * hx, -0.25f, hz), new Vector3(s * hx, foot + 0.02f, hz), new Vector3(s * hx, foot + 0.02f, -hz), Vector3.right * s, 0f, 0f, size.z, 0.5f);
                m.Flat(new Vector3(-hx, -0.25f, s * hz), new Vector3(hx, -0.25f, s * hz), new Vector3(hx, foot + 0.02f, s * hz), new Vector3(-hx, foot + 0.02f, s * hz), Vector3.forward * s, 0f, 0f, size.x, 0.5f);
            }
            if (step == 0)
                foreach (float s in new[] { -1f, 1f })
                    foreach (bool gable in new[] { false, true })
                        for (float at = gable ? -hx : -hz, end = gable ? hx : hz; at < end - 0.02f;)
                        {
                            float wide = Mathf.Min(m.R(0.30f, 0.62f), end - at), high = foot + 0.20f + m.R(-0.03f, 0.02f);
                            if (end - at - wide < 0.2f) wide = end - at;
                            m.Tint = m.Near(Fieldstone, 0.22f);
                            var mid = new Vector3(gable ? at + wide * 0.5f : s * (hx + 0.005f), high * 0.5f - 0.20f, gable ? s * (hz + 0.005f) : at + wide * 0.5f);
                            m.Stone(mid, new Vector3(gable ? wide - 0.02f : 0.11f, high, gable ? 0.11f : wide - 0.02f), 0.16f);
                            at += wide;
                        }

            // Boards that lap over each other, so that rain runs off. Not one is as long as the wall.
            m.Picture = PlacePictures.Boards;
            float row = step == 2 ? size.y : step == 1 ? 0.38f : 0.19f;
            int rows = Mathf.Max(1, Mathf.RoundToInt((size.y + 0.02f) / row));
            row = (size.y + 0.02f) / rows;
            foreach (float s in new[] { -1f, 1f })
                foreach (bool gable in new[] { false, true })
                {
                    float end = gable ? hx : hz;
                    Vector3 along = gable ? Vector3.right : Vector3.forward, outward = gable ? Vector3.forward * s : Vector3.right * s, wall = outward * (gable ? hz : hx);
                    if (step == 0) // dark behind the joints
                    {
                        m.Tint = Dark;
                        Vector3 l = wall + outward * 0.005f - along * end, r = wall + outward * 0.005f + along * end, low = Vector3.up * foot, high = Vector3.up * top, peak = Vector3.up * (eave + rise - 0.05f) + outward * 0.024f;
                        m.Flat(l + low, r + low, r + high, l + high, outward, 0f, 0f, 0.1f, 0.1f);
                        if (gable) m.Flat(l + high + outward * 0.024f, r + high + outward * 0.024f, wall + outward * 0.005f + peak, wall + outward * 0.005f + peak, outward, 0f, 0f, 0.1f, 0.1f);
                    }
                    for (int i = 0; i < rows; i++)
                    {
                        float low = foot + i * row, high = low + row;
                        for (float at = -end; at < end - 0.01f;)
                        {
                            float to = step > 0 ? end : Mathf.Min(end, at + m.R(1.9f, 3.9f));
                            if (end - to < 0.7f) to = end;
                            m.Tint = m.Near(Tarred, step == 0 ? 0.17f : 0.08f);
                            float hang = step == 0 ? m.R(-0.012f, -0.004f) : -0.004f, // never above the board below it, or one looks through
                                 u = m.R(0f, 1f), v = Mathf.Floor(m.R(0f, 3.99f)) * 0.25f, out0 = step == 2 ? 0.02f : 0.030f + m.R(0f, 0.004f), out1 = step == 2 ? 0.02f : 0.010f;
                            Vector3 a = wall + along * (at + 0.0015f) + Vector3.up * (low + hang) + outward * out0, b = wall + along * (to - 0.0015f) + Vector3.up * (low + hang) + outward * out0;
                            Vector3 c = wall + along * (to - 0.0015f) + Vector3.up * high + outward * out1, d = wall + along * (at + 0.0015f) + Vector3.up * high + outward * out1;
                            Vector3 facing = (outward + Vector3.up * 0.10f).normalized;
                            float times = step == 2 ? 4f : 1f;
                            if (step == 2) m.Flat(a, b, c, d, facing, u, v + 0.008f, u + (to - at) * 0.5f, v + 0.242f * times, 0.35f);
                            else
                            {
                                // The upper third lies in the shade of the board above it.
                                const float third = 0.80f;
                                Vector3 e = Vector3.Lerp(b, c, third), f = Vector3.Lerp(a, d, third);
                                float vm = Mathf.Lerp(v + 0.008f, v + 0.242f, third);
                                m.Flat(a, b, e, f, facing, u, v + 0.008f, u + (to - at) * 0.5f, vm, 0.35f, 0f, 1f, 0.92f);
                                m.Flat(f, e, c, d, facing, u, vm, u + (to - at) * 0.5f, v + 0.242f, 0f, 0f, 0.92f, 0.22f);
                            }
                            if (step == 0) m.Flat(a, b, b - outward * out0, a - outward * out0, Vector3.down, u, v + 0.01f, u + (to - at) * 0.5f, v + 0.04f);
                            at = to;
                        }
                    }
                }

            // Gables: upright boards up to the roof.
            foreach (float s in new[] { -1f, 1f })
            {
                float wide = step == 0 ? 0.17f : hx * 0.5f, z = s * (hz + 0.034f);
                for (float x = -hx; x < hx - 0.01f; x += wide)
                {
                    float x1 = Mathf.Min(hx, x + wide), mid = Mathf.Clamp(0f, x, x1), u = m.R(0f, 1f), v = Mathf.Floor(m.R(0f, 3.99f)) * 0.25f, floor = top - 0.10f, gap = step == 0 ? 0.004f : 0f;
                    m.Tint = m.Near(Tarred, 0.17f);
                    // The picture runs along the board, which stands here.
                    void Half(float from, float to)
                    {
                        if (to - from < 0.001f) return;
                        Vector3 P(float px, float y) => new Vector3(px, y, z);
                        float ya = Roof(from) - 0.035f, yb = Roof(to) - 0.035f;
                        m.Upright(P(from, floor), P(to, floor), P(to, yb), P(from, ya), Vector3.forward * s, u, v + 0.01f, v + 0.24f);
                    }
                    Half(x + gap, mid);
                    Half(mid, x1 - gap);
                }
                if (step < 2)
                {
                    m.Tint = m.Near(Trim, 0.06f);
                    m.Plank(new Vector3(0f, top - 0.10f, s * (hz + 0.045f)), Vector3.right, Vector3.forward * s, size.x + 0.08f, 0.12f, 0.035f, step == 0 ? 0.006f : 0f, false);
                    // Boards along the edge of the roof.
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector3 low = new Vector3(side * (half + 0.01f), eave - 0.055f, s * (verge - 0.01f)), high = new Vector3(0f, eave + rise - 0.055f, s * (verge - 0.01f));
                        m.Plank((low + high) * 0.5f, high - low, Vector3.forward * s, Vector3.Distance(low, high) + 0.02f, 0.15f, 0.03f, step == 0 ? 0.005f : 0f);
                    }
                }
            }
            // Corners.
            if (step < 2)
                foreach (float x in new[] { -1f, 1f })
                    foreach (float z in new[] { -1f, 1f })
                    {
                        m.Tint = m.Near(Trim, 0.08f);
                        m.Plank(new Vector3(x * (hx + 0.036f), foot + size.y * 0.5f - 0.02f, z * (hz - 0.035f)), Vector3.up, Vector3.right * x, size.y - 0.02f, 0.13f, 0.03f, step == 0 ? 0.005f : 0f, false);
                        m.Plank(new Vector3(x * (hx - 0.030f), foot + size.y * 0.5f - 0.02f, z * (hz + 0.036f)), Vector3.up, Vector3.forward * z, size.y - 0.02f, 0.13f, 0.03f, step == 0 ? 0.005f : 0f, false);
                    }

            // Roof: sheets with ribs, one over the other, the lower edges not quite in one line.
            float down = Mathf.Sqrt(half * half + rise * rise);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 slope = new Vector3(s * half, -rise, 0f) / down, up = new Vector3(s * rise, half, 0f) / down, ridge = new Vector3(0f, eave + rise, 0f);
                int sheets = Mathf.Max(1, Mathf.RoundToInt(verge * 2f / 1.02f));
                float wide = verge * 2f / sheets;
                for (int i = 0; i < sheets; i++)
                {
                    float z0 = -verge + i * wide, lift = 0.012f + (i % 2) * 0.004f, longer = m.R(-0.012f, 0.018f), u = m.R(0f, 1f), v = m.R(0f, 1f);
                    (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, m.Near(Zinc, 0.07f), m.R(0f, 0.16f));
                    void Strip(float a, float ha, float b, float hb)
                    {
                        Vector3 A = ridge + up * (lift + ha) + Vector3.forward * (z0 + a), B = ridge + up * (lift + hb) + Vector3.forward * (z0 + b), l = slope * (down + longer);
                        Vector3 n = Vector3.Cross(B - A, slope).normalized;
                        if (n.y < 0f) n = -n;
                        m.Flat(A, A + l, B + l, B, n, u, v + a * 0.5f, u + down * 0.5f, v + b * 0.5f);
                    }
                    if (step > 0) { m.Tint *= 0.90f; Strip(0f, 0f, wide, 0f); continue; } // the ribs shade a little
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * wide / 4f, q = wide / 4f;
                        Strip(a, 0f, a + q * 0.56f, 0f);
                        Strip(a + q * 0.56f, 0f, a + q * 0.66f, 0.028f);
                        Strip(a + q * 0.66f, 0.028f, a + q * 0.90f, 0.028f);
                        Strip(a + q * 0.90f, 0.028f, a + q, 0f);
                    }
                }
                m.Wear = 0f;
                // Its underside, and the ends of the rafters that carry it.
                (m.Picture, m.Tint) = (PlacePictures.Boards, Tarred * 0.85f);
                Vector3 edge = ridge + slope * (down - 0.02f), un = -up * 0.012f;
                m.Flat(ridge + un - Vector3.forward * verge, ridge + un + Vector3.forward * verge, edge + un + Vector3.forward * verge, edge + un - Vector3.forward * verge, -up, 0f, 0f, verge, down * 1.25f);
                m.Tint = Grey;
                m.Plank(edge - up * 0.055f, Vector3.forward, new Vector3(s, 0f, 0f), verge * 2f, 0.11f, 0.025f, 0f, false, false);
                if (step == 0)
                    for (float z = -hz + 0.15f; z < hz; z += (size.z - 0.3f) / Mathf.Max(1f, Mathf.Round((size.z - 0.3f) / 0.85f)) - 1e-4f)
                    {
                        Vector3 inner = ridge + slope * (down - 0.42f) - up * 0.065f + Vector3.forward * z, outer = ridge + slope * (down - 0.05f) - up * 0.065f + Vector3.forward * z;
                        m.Tint = m.Near(Grey, 0.1f);
                        m.Plank((inner + outer) * 0.5f, outer - inner, Vector3.forward, 0.38f, 0.10f, 0.055f, 0f, true, false);
                    }
                // Gutter with its hooks, falling a little to the end where the pipe is.
                if (step < 2)
                {
                    (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, m.Near(Zinc, 0.06f), 0.22f);
                    float r = 0.062f, gx = s * (half + 0.075f), y0 = eave - 0.035f, y1 = eave - 0.075f;
                    int arcs = step == 0 ? 6 : 3;
                    for (int k = 0; k < arcs; k++)
                    {
                        float a = Mathf.PI + k * Mathf.PI / arcs, b = a + Mathf.PI / arcs;
                        var na = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        var nb = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f);
                        Vector3 A = new Vector3(gx, y0, -verge) + na * r, B = new Vector3(gx, y0, -verge) + nb * r, C = new Vector3(gx, y1, verge) + nb * r, D = new Vector3(gx, y1, verge) + na * r, n = (na + nb).normalized;
                        m.Flat(A, D, C, B, n, 0f, k * 0.1f, verge, k * 0.1f + 0.1f);
                        m.Flat(A - n * 0.003f, D - n * 0.003f, C - n * 0.003f, B - n * 0.003f, -n, 0f, k * 0.1f, verge, k * 0.1f + 0.1f);
                    }
                    if (step == 0)
                        for (float z = -verge + 0.25f; z < verge; z += 0.8f)
                        {
                            float y = Mathf.Lerp(y0, y1, (z + verge) / (2f * verge));
                            m.Tint = Iron;
                            m.Plank(new Vector3(gx - s * 0.03f, y + 0.004f, z), Vector3.right, Vector3.up, 0.14f, 0.022f, 0.005f);
                        }
                    m.Tint = m.Near(Zinc, 0.06f);
                    float pz = hz - 0.16f, wallX = s * (hx + 0.085f);
                    m.Tube(0.038f, step == 0 ? 9 : 5, new Vector3(gx, y1 - 0.045f, pz), new Vector3(gx, y1 - 0.14f, pz), new Vector3(wallX, y1 - 0.40f, pz), new Vector3(wallX, 0.42f, pz), new Vector3(wallX + s * 0.02f, 0.33f, pz), new Vector3(wallX + s * 0.055f, 0.27f, pz));
                    m.Wear = 0.5f;
                    if (step == 0) foreach (float y in new[] { 0.75f, 1.75f }) m.Plank(new Vector3(s * (hx + 0.075f), y, pz), Vector3.forward, Vector3.right * s, 0.13f, 0.025f, 0.09f);
                }
                m.Wear = 0f;
            }
            // Ridge.
            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Zinc * 0.95f, 0.18f);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 slope = new Vector3(s * half, -rise, 0f) / down, up = new Vector3(s * rise, half, 0f) / down, a = new Vector3(0f, eave + rise + 0.055f, -verge - 0.01f), b = a + Vector3.forward * (2f * verge + 0.02f), l = slope * 0.17f - up * 0.006f;
                m.Flat(a, b, b + l, a + l, up, 0f, 0f, verge, 0.09f, 0.15f, 0.3f);
            }
            // A stove pipe with its hat.
            float sx = hx * 0.42f, sz = hz * 0.45f, sy = Roof(sx);
            (m.Tint, m.Wear) = (Iron, 0.45f);
            int round = step == 0 ? 12 : step == 1 ? 7 : 4;
            m.Lathe(new Vector3(sx, sy - 0.05f, sz), Vector3.up, step == 0
                ? new[] { new Vector2(0.17f, 0f), new Vector2(0.085f, 0.10f), new Vector2(0.075f, 0.11f), new Vector2(0.075f, 0.52f), new Vector2(0.082f, 0.525f), new Vector2(0.082f, 0.56f), new Vector2(0.075f, 0.565f), new Vector2(0.075f, 0.88f) }
                : new[] { new Vector2(0.075f, 0f), new Vector2(0.075f, 0.88f) }, round);
            m.Lathe(new Vector3(sx, sy + 0.90f, sz), Vector3.up, new[] { new Vector2(0f, 0f), new Vector2(0.15f, -0.0f), new Vector2(0.155f, 0.012f), new Vector2(0f, 0.09f) }, round);
            m.Wear = 0f;

            Door(m, new Vector3(-hx - 0.03f, foot, -size.z * 0.2f), step);
            Window(m, new Vector3(-hx - 0.03f, foot + 1.35f, size.z * 0.22f), step, size.z > 5f);

            // The lamp hangs beside the door, below the roof edge.
            float gapFrom = -size.z * 0.2f + 0.52f, gapTo = size.z * 0.22f - 0.52f, lz = Mathf.Min((gapFrom + gapTo) * 0.5f, gapFrom + 0.28f), ly = Mathf.Min(2.32f, eave - 0.12f);
            lamp = new Vector3(-hx - 0.30f, ly - 0.135f, lz);
            if (step == 2) return;
            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Leaf, 0.35f);
            m.Tube(0.012f, step == 0 ? 7 : 4, new Vector3(-hx - 0.02f, ly - 0.10f, lz), new Vector3(-hx - 0.13f, ly - 0.06f, lz), new Vector3(-hx - 0.24f, ly + 0.0f, lz), new Vector3(-hx - 0.295f, ly - 0.01f, lz), new Vector3(-hx - 0.30f, ly - 0.05f, lz));
            m.Lathe(new Vector3(-hx - 0.02f, ly - 0.10f, lz), Vector3.left, new[] { new Vector2(0.045f, 0f), new Vector2(0.045f, 0.012f), new Vector2(0f, 0.016f) }, 8);
            m.Lathe(new Vector3(-hx - 0.30f, ly - 0.05f, lz), Vector3.down, new[] { new Vector2(0f, -0.02f), new Vector2(0.03f, -0.015f), new Vector2(0.036f, 0.02f), new Vector2(0.10f, 0.055f), new Vector2(0.150f, 0.10f), new Vector2(0.153f, 0.106f), new Vector2(0.146f, 0.10f), new Vector2(0.095f, 0.058f), new Vector2(0f, 0.04f) }, step == 0 ? 16 : 8);
            (m.Picture, m.Wear, m.Tint) = (PlacePictures.Lamp, 0f, new Color(1f, 0.86f, 0.62f));
            m.Lathe(new Vector3(-hx - 0.30f, ly - 0.10f, lz), Vector3.down, new[] { new Vector2(0.018f, 0f), new Vector2(0.034f, 0.025f), new Vector2(0.030f, 0.05f), new Vector2(0f, 0.062f) }, step == 0 ? 10 : 6);
            m.Tint = Color.white;
        }

        /// <summary>Boards on two ledges and a brace, hung on long hinges, in a frame. At is the middle of its foot, on the wall.</summary>
        private static void Door(PlaceMesh m, Vector3 at, int step)
        {
            const float wide = 0.90f, high = 2.0f;
            Vector3 o = Vector3.left;
            m.Picture = PlacePictures.Boards;
            float edge = step == 0 ? 0.006f : 0f;
            if (step == 2) { m.Tint = Leaf; m.Plank(at + o * 0.02f + Vector3.up * high * 0.5f, Vector3.up, o, high, wide, 0.03f, 0f, false); return; }
            m.Tint = Dark;
            m.Flat(at + new Vector3(-0.004f, 0f, -wide * 0.5f), at + new Vector3(-0.004f, 0f, wide * 0.5f), at + new Vector3(-0.004f, high, wide * 0.5f), at + new Vector3(-0.004f, high, -wide * 0.5f), o, 0f, 0f, 0.5f, 1f);
            int boards = step == 0 ? 6 : 1;
            for (int i = 0; i < boards; i++)
            {
                m.Tint = m.Near(Leaf, 0.10f);
                m.Plank(at + new Vector3(-0.018f + m.R(-0.002f, 0.002f), high * 0.5f + 0.01f, ((i + 0.5f) / boards - 0.5f) * (wide - 0.02f)), Vector3.up, o, high - 0.03f, (wide - 0.02f) / boards - (step == 0 ? 0.007f : 0f), 0.025f, step == 0 ? 0.004f : 0f, false);
            }
            foreach (float z in new[] { -1f, 1f })
            {
                m.Tint = m.Near(Trim, 0.07f);
                m.Plank(at + new Vector3(-0.022f, high * 0.5f + 0.03f, z * (wide * 0.5f + 0.055f)), Vector3.up, o, high + 0.12f, 0.12f, 0.055f, edge, false);
            }
            m.Plank(at + new Vector3(-0.026f, high + 0.065f, 0f), Vector3.forward, o, wide + 0.30f, 0.14f, 0.062f, edge, false);
            (m.Tint, m.Wear) = (Grey, 0.5f);
            m.Plank(at + new Vector3(-0.05f, -0.012f, 0f), Vector3.forward, Vector3.up, wide + 0.2f, 0.16f, 0.05f, edge); // worn by boots
            m.Wear = 0f;
            if (step > 0) return;
            foreach (float y in new[] { 0.32f, 1.62f })
            {
                m.Tint = m.Near(Leaf, 0.08f);
                m.Plank(at + new Vector3(-0.040f, y, 0f), Vector3.forward, o, wide - 0.06f, 0.13f, 0.022f, 0.004f, false);
                (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Iron, 0.55f);
                m.Plank(at + new Vector3(-0.0545f, y, -wide * 0.5f + 0.29f), Vector3.forward, o, 0.56f, 0.045f, 0.007f, 0f, false);
                m.Tube(0.012f, 6, at + new Vector3(-0.056f, y - 0.045f, -wide * 0.5f), at + new Vector3(-0.056f, y + 0.045f, -wide * 0.5f));
                foreach (float z in new[] { 0.08f, 0.24f, 0.42f }) m.Lathe(at + new Vector3(-0.057f, y, -wide * 0.5f + z), o, new[] { new Vector2(0.011f, 0f), new Vector2(0.007f, 0.005f), new Vector2(0f, 0.006f) }, 6);
                (m.Picture, m.Wear) = (PlacePictures.Boards, 0f);
            }
            m.Tint = m.Near(Leaf, 0.08f);
            Vector3 a = at + new Vector3(-0.039f, 0.40f, -wide * 0.5f + 0.12f), b = at + new Vector3(-0.039f, 1.54f, wide * 0.5f - 0.12f);
            m.Plank((a + b) * 0.5f, b - a, o, Vector3.Distance(a, b) - 0.02f, 0.11f, 0.020f, 0.004f, false);
            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Iron, 0.4f);
            float hz = wide * 0.5f - 0.10f;
            m.Plank(at + new Vector3(-0.034f, 1.02f, hz), Vector3.up, o, 0.20f, 0.05f, 0.006f, 0f, false);
            m.Tube(0.008f, 6, at + new Vector3(-0.036f, 1.09f, hz), at + new Vector3(-0.075f, 1.075f, hz), at + new Vector3(-0.075f, 0.965f, hz), at + new Vector3(-0.036f, 0.95f, hz));
            (m.Picture, m.Wear) = (PlacePictures.Boards, 0f);
        }

        private static void Window(PlaceMesh m, Vector3 at, int step, bool shutters)
        {
            const float wide = 0.90f, high = 0.70f;
            Vector3 o = Vector3.left;
            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Glass, new Color(0.16f, 0.17f, 0.17f), 0f);
            m.Flat(at + new Vector3(-0.006f, -high * 0.5f, -wide * 0.5f), at + new Vector3(-0.006f, -high * 0.5f, wide * 0.5f), at + new Vector3(-0.006f, high * 0.5f, wide * 0.5f), at + new Vector3(-0.006f, high * 0.5f, -wide * 0.5f), o, 0f, 0f, 1f, 1f);
            m.Picture = PlacePictures.Boards;
            if (step == 2) return;
            float edge = step == 0 ? 0.005f : 0f;
            foreach (float s in new[] { -1f, 1f })
            {
                m.Tint = m.Near(Trim, 0.06f);
                m.Plank(at + new Vector3(-0.024f, 0f, s * (wide * 0.5f + 0.04f)), Vector3.up, o, high + 0.10f, 0.10f, 0.06f, edge, false);
                m.Plank(at + new Vector3(s < 0f ? -0.045f : -0.028f, s * (high * 0.5f + 0.045f), 0f), Vector3.forward, o, wide + (s < 0f ? 0.32f : 0.24f), s < 0f ? 0.06f : 0.11f, s < 0f ? 0.11f : 0.066f, edge, false);
            }
            if (step > 0) return;
            m.Plank(at + new Vector3(-0.016f, 0f, 0f), Vector3.up, o, high, 0.045f, 0.028f, 0.004f, false);
            foreach (float s in new[] { -1f, 1f }) m.Plank(at + new Vector3(-0.014f, 0.04f, s * wide * 0.25f), Vector3.forward, o, wide * 0.5f - 0.04f, 0.028f, 0.022f, 0.003f, false);
            if (!shutters) return;
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 3; i++) { m.Tint = m.Near(Leaf, 0.10f); m.Plank(at + new Vector3(-0.022f, 0f, s * (wide * 0.5f + 0.17f + i * 0.145f)), Vector3.up, o, high + 0.06f, 0.138f, 0.022f, 0.004f, false); }
                foreach (float y in new[] { -0.22f, 0.22f }) { m.Tint = m.Near(Leaf, 0.08f); m.Plank(at + new Vector3(-0.043f, y, s * (wide * 0.5f + 0.315f)), Vector3.forward, o, 0.42f, 0.075f, 0.02f, 0.004f, false); }
            }
        }

        /// <summary>Nine trunks in three layers on two bearers, along z, the middle at 0. Stakes keep them, two straps hold them down.</summary>
        public static void Logs(PlaceMesh m, int step)
        {
            const float apart = 0.48f, radius = 0.225f, length = 4.2f, first = -0.72f; // the middle of the lowest row at 0
            int sides = step == 0 ? 16 : step == 1 ? 9 : 6, rings = step == 0 ? 7 : step == 1 ? 2 : 1;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4 - row; i++)
                {
                    float x = first + (i + row * 0.5f) * apart, y = 0.225f + row * 0.41f, more = m.R(-0.16f, 0.10f), slide = m.R(-0.07f, 0.07f), r = radius * m.R(0.93f, 1.05f), lean = m.R(-0.02f, 0.02f);
                    bool turned = m.R(0f, 1f) < 0.5f;
                    int here = row, at = i;
                    float Open(float a)
                    {
                        // Its neighbours: left and right in the row, two above, two below or the ground.
                        float dark = 0f;
                        void Beside(float angle, float much) => dark = Mathf.Max(dark, much * Mathf.Clamp01(1f - Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, angle)) / 58f));
                        if (at > 0) Beside(180f, 1f);
                        if (at < 3 - here) Beside(0f, 1f);
                        if (here < 2) { if (at < 3 - here) Beside(60f, 1f); if (at > 0) Beside(120f, 1f); }
                        Beside(-60f, 1f);
                        Beside(-120f, 1f);
                        return 1f - 0.86f * dark;
                    }
                    var from = new Vector3(x + lean, y, -length * 0.5f + slide - more * 0.5f);
                    var to = new Vector3(x - lean, y, length * 0.5f + slide + more * 0.5f);
                    // One in three was felled long ago: its ends are grey.
                    Color wood = Color.Lerp(Cut, Grey, m.R(0f, 1f) < 0.34f ? m.R(0.5f, 0.9f) : m.R(0f, 0.25f));
                    // Lies along z: right is x for a trunk that runs towards +z, so the turned one is mirrored.
                    if (turned) m.Trunk(to, from, r * 1.03f, r * 0.93f, sides, rings, Bark, wood, a => Open(Mathf.PI - a));
                    else m.Trunk(from, to, r * 1.03f, r * 0.93f, sides, rings, Bark, wood, Open);
                }
            m.Open = (p, n) => p.y < 0.3f ? 0.45f : 0.95f;
            if (step == 2) { m.Open = (p, n) => 1f; return; }
            (m.Picture, m.Wear) = (PlacePictures.Boards, 0.2f);
            foreach (float z in new[] { -1.25f, 1.25f })
            {
                m.Tint = m.Near(Grey, 0.10f);
                m.Plank(new Vector3(0f, 0.03f, z), Vector3.right, Vector3.up, 1.96f, 0.16f, 0.12f, step == 0 ? 0.01f : 0f);
                foreach (float s in new[] { -1f, 1f })
                {
                    m.Tint = m.Near(Grey, 0.12f);
                    m.Plank(new Vector3(s * 0.985f, 0.50f, z), new Vector3(s * 0.025f, 1f, 0f), Vector3.right * s, 1.18f, 0.09f, 0.07f, step == 0 ? 0.008f : 0f);
                }
            }
            // Straps over the pile: from bearer to bearer round the outer logs.
            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Strap, 0f);
            m.Open = (p, n) => 1f;
            int bends = step == 0 ? 5 : 2;
            foreach (float z in new[] { -0.72f, 0.83f })
            {
                var path = new System.Collections.Generic.List<Vector3> { new Vector3(first - 0.24f, 0.10f, z), new Vector3(first - 0.238f, 0.225f, z) };
                void Round(float cx, float cy, float a0, float a1) { for (int k = 0; k <= bends; k++) { float a = Mathf.Lerp(a0, a1, k / (float)bends) * Mathf.Deg2Rad; path.Add(new Vector3(cx + Mathf.Cos(a) * 0.243f, cy + Mathf.Sin(a) * 0.243f, z)); } }
                Round(first, 0.225f, 180f, 150f);
                Round(first + apart, 1.045f, 150f, 90f);
                Round(first + apart * 2f, 1.045f, 90f, 30f);
                Round(first + apart * 3f, 0.225f, 30f, 0f);
                path.Add(new Vector3(first + apart * 3f + 0.24f, 0.10f, z));
                for (int k = 0; k + 1 < path.Count; k++)
                {
                    Vector3 a = path[k], b = path[k + 1], d = b - a;
                    if (d.sqrMagnitude < 1e-6f) continue;
                    m.Flat(a - Vector3.forward * 0.025f, b - Vector3.forward * 0.025f, b + Vector3.forward * 0.025f, a + Vector3.forward * 0.025f, new Vector3(-d.y, d.x, 0f).normalized, k * 0.1f, 0f, k * 0.1f + 0.1f, 0.03f);
                }
                if (step > 0) continue;
                (m.Tint, m.Wear) = (Zinc, 0.3f); // the ratchet
                m.Plank(new Vector3(first - 0.07f, 0.55f, z), new Vector3(0.5f, 0.866f, 0f), new Vector3(-0.866f, 0.5f, 0f), 0.17f, 0.065f, 0.045f, 0.008f);
                (m.Tint, m.Wear) = (Strap, 0f);
            }
        }

        /// <summary>A steel drum of 0.29 m radius and 0.88 m height, its middle at 0: two rolling hoops, a rim that has been knocked, two caps.</summary>
        public static void Drum(PlaceMesh m, Color paint, int step)
        {
            const float r = 0.29f, h = 0.44f;
            m.Open = (p, n) => n.y > 0.7f ? 0.9f : Mathf.Lerp(0.55f, 1f, Mathf.Clamp01((p.y + h) / 0.6f));
            // Sun and rain have taken the colour down.
            float grey = paint.r * 0.3f + paint.g * 0.59f + paint.b * 0.11f, old = m.R(0.20f, 0.45f), o = m.R(0f, 60f);
            m.Tint = m.Near(new Color(Mathf.Lerp(paint.r, grey, old) * 0.80f, Mathf.Lerp(paint.g, grey, old) * 0.80f, Mathf.Lerp(paint.b, grey, old) * 0.80f), 0.10f);
            (m.Picture, m.Wear) = (PlacePictures.Sheet, m.R(0.04f, 0.26f));
            if (step == 2) { m.Lathe(Vector3.zero, Vector3.up, new[] { new Vector2(r - 0.008f, -h), new Vector2(r - 0.008f, h), new Vector2(0f, h - 0.01f) }, 7); return; }
            float dentAt = m.R(0f, 6.28f), dentHigh = m.R(-0.25f, 0.25f), deep = m.R(0f, 1f) < 0.6f ? 0.022f : 0.004f;
            float Dent(float a, float y)
            {
                float d = Mathf.DeltaAngle(a * Mathf.Rad2Deg, dentAt * Mathf.Rad2Deg) / 38f, e = (y - dentHigh) / 0.17f;
                return -deep * Mathf.Exp(-d * d - e * e) + 0.0025f * Core.Land.Noise(o + a * 1.3f, y * 5f);
            }
            if (step == 1)
            {
                m.Lathe(Vector3.zero, Vector3.up, new[] { new Vector2(r, -h), new Vector2(r - 0.01f, -h + 0.03f), new Vector2(r - 0.01f, h - 0.03f), new Vector2(r, h), new Vector2(r - 0.02f, h - 0.012f), new Vector2(0f, h - 0.012f) }, 11, null, new[] { 0.5f, 0.1f, 0.1f, 0.5f, 0.4f, 0.1f });
                return;
            }
            m.Lathe(Vector3.zero, Vector3.up, new[]
            {
                new Vector2(r - 0.014f, -h), new Vector2(r, -h + 0.004f), new Vector2(r, -h + 0.018f), new Vector2(r - 0.010f, -h + 0.028f), new Vector2(r - 0.011f, -0.30f), new Vector2(r - 0.011f, -0.168f), new Vector2(r + 0.004f, -0.150f), new Vector2(r + 0.004f, -0.142f), new Vector2(r - 0.011f, -0.124f),
                new Vector2(r - 0.011f, 0f), new Vector2(r - 0.011f, 0.124f), new Vector2(r + 0.004f, 0.142f), new Vector2(r + 0.004f, 0.150f), new Vector2(r - 0.011f, 0.168f), new Vector2(r - 0.011f, 0.30f), new Vector2(r - 0.010f, h - 0.028f), new Vector2(r, h - 0.018f), new Vector2(r, h - 0.004f), new Vector2(r - 0.006f, h),
                new Vector2(r - 0.014f, h - 0.004f), new Vector2(r - 0.018f, h - 0.020f), new Vector2(r * 0.55f, h - 0.017f), new Vector2(0f, h - 0.015f),
            }, 26, Dent, new[] { 0.8f, 0.8f, 0.6f, 0.30f, 0f, 0.05f, 0.45f, 0.45f, 0.05f, 0f, 0.05f, 0.45f, 0.45f, 0.05f, 0f, 0.15f, 0.55f, 0.75f, 0.75f, 0.6f, 0.45f, 0.15f, 0.1f });
            float turn = m.R(0f, 6.28f);
            m.Tint = Zinc * 0.8f;
            foreach ((float away, float wide) in new[] { (0.195f, 0.034f), (-0.195f, 0.022f) })
                m.Lathe(new Vector3(Mathf.Cos(turn) * away, h - 0.018f, Mathf.Sin(turn) * away), Vector3.up, new[] { new Vector2(wide * 1.25f, 0f), new Vector2(wide * 1.2f, 0.006f), new Vector2(wide, 0.007f), new Vector2(wide * 0.96f, 0.018f), new Vector2(wide * 0.6f, 0.019f), new Vector2(wide * 0.55f, 0.013f), new Vector2(0f, 0.013f) }, 10, null, new[] { 0.6f, 0.5f, 0.3f, 0.5f, 0.4f, 0.4f, 0.4f });
        }

        /// <summary>A crate of boards on a frame, its middle at 0: gaps that one can look into, a brace on each long side, steel bands, a plate with marks.</summary>
        public static void Crate(PlaceMesh m, Vector3 size, int step)
        {
            Vector3 h = size * 0.5f;
            m.Open = (p, n) => Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((p.y + h.y) / 0.4f));
            (m.Picture, m.Wear) = (PlacePictures.Boards, 0.1f);
            Color wood = Color.Lerp(Raw, Grey, m.R(0.1f, 0.65f));
            if (step == 2) { m.Tint = wood; m.Plank(Vector3.zero, Vector3.right, Vector3.up, size.x, size.z, size.y); return; }
            float edge = step == 0 ? 0.005f : 0f;
            const float board = 0.018f, frame = 0.022f;
            m.Tint = Dark;
            float ix = size.x - 2f * (board + frame) - 0.006f, iz = size.z - 2f * (board + frame) - 0.006f;
            Func<Vector3, Vector3, float> open = m.Open;
            m.Open = (p, n) => 0.25f;
            m.Plank(Vector3.zero, Vector3.right, Vector3.up, ix, iz, size.y - 2f * board - 0.006f);
            m.Open = open;
            int rows = step == 0 ? 6 : 1;
            for (int side = 0; side < 4; side++)
            {
                bool onX = side < 2;
                float s = side % 2 == 0 ? -1f : 1f;
                Vector3 o = (onX ? Vector3.right : Vector3.forward) * s, along = onX ? Vector3.forward : Vector3.right, face = o * ((onX ? h.x : h.z) - frame);
                float wide = (onX ? size.z : size.x) - (onX ? 2f * frame : 0f), high = size.y - 2f * board;
                for (int i = 0; i < rows; i++)
                {
                    m.Tint = m.Near(wood, 0.13f);
                    m.Plank(face - o * (board * 0.5f) + Vector3.up * ((i + 0.5f) / rows - 0.5f) * high + along * m.R(-0.003f, 0.003f), along, o, wide - (onX ? 0f : 2f * frame), high / rows - (step == 0 ? 0.012f : 0f), board, step == 0 ? 0.003f : 0f, false, false);
                }
                foreach (float t in new[] { -1f, 1f })
                {
                    m.Tint = m.Near(wood, 0.10f);
                    m.Plank(face + o * (frame * 0.5f) + along * (t * (wide * 0.5f - 0.045f)), Vector3.up, o, size.y - 0.002f, 0.09f, frame, edge, false);
                    m.Tint = m.Near(wood, 0.10f);
                    m.Plank(face + o * (frame * 0.5f - 0.001f) + Vector3.up * (t * (h.y - 0.047f)), along, o, wide - 0.18f, 0.09f, frame, edge, false, false);
                    if (step == 0) // nails, two in each board
                        for (int i = 0; i < rows; i++)
                        {
                            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Iron, 0.7f);
                            Vector3 p = face + o * (frame + 0.0008f) + along * (t * (wide * 0.5f - 0.045f) + m.R(-0.012f, 0.012f)) + Vector3.up * (((i + 0.5f) / rows - 0.5f) * high + m.R(-0.02f, 0.02f));
                            Vector3 u = along * 0.0045f, v = Vector3.up * 0.0045f;
                            m.Flat(p - u - v, p + u - v, p + u + v, p - u + v, o, 0f, 0f, 0.02f, 0.02f);
                            (m.Picture, m.Wear) = (PlacePictures.Boards, 0.1f);
                        }
                }
                if (onX) continue;
                m.Tint = m.Near(wood, 0.10f);
                Vector3 a = new Vector3(-wide * 0.5f + 0.12f, -h.y + 0.12f, 0f), b = new Vector3(wide * 0.5f - 0.12f, h.y - 0.12f, 0f);
                m.Plank(face + o * (frame * 0.5f - 0.002f), b - a, o, Vector3.Distance(a, b) - 0.02f, 0.085f, frame - 0.002f, edge, false, false);
            }
            for (int i = 0; i < (step == 0 ? 6 : 1); i++)
            {
                float wide = size.z / (step == 0 ? 6 : 1);
                m.Tint = m.Near(wood, 0.13f);
                m.Plank(new Vector3(m.R(-0.004f, 0.004f), h.y - board * 0.5f, -h.z + (i + 0.5f) * wide), Vector3.right, Vector3.up, size.x - 0.008f, wide - (step == 0 ? 0.008f : 0f), board, step == 0 ? 0.003f : 0f, false);
            }
            if (step > 0) return;
            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Iron, 0.45f);
            foreach (float x in new[] { -0.24f, 0.24f }) // steel bands
            {
                float e = 0.0015f;
                m.Flat(new Vector3(x - 0.01f, h.y + e, -h.z), new Vector3(x + 0.01f, h.y + e, -h.z), new Vector3(x + 0.01f, h.y + e, h.z), new Vector3(x - 0.01f, h.y + e, h.z), Vector3.up, 0f, 0f, 0.01f, 0.5f);
                foreach (float s in new[] { -1f, 1f }) m.Flat(new Vector3(x - 0.01f, -h.y, s * (h.z + e)), new Vector3(x + 0.01f, -h.y, s * (h.z + e)), new Vector3(x + 0.01f, h.y + e, s * (h.z + e)), new Vector3(x - 0.01f, h.y + e, s * (h.z + e)), Vector3.forward * s, 0f, 0f, 0.01f, 0.5f);
            }
            // Plates with marks on the two sides without a brace.
            foreach (float s in new[] { -1f, 1f })
            {
                (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sign, wood * 1.08f, 0f);
                bool up = s < 0f;
                Vector3 o = Vector3.right * s, p = o * (h.x - frame + 0.004f) + new Vector3(0f, 0.04f, 0f);
                Vector3 l = Vector3.forward * (s * 0.15f), t = Vector3.up * 0.15f; // read from outside, left is on the left
                m.Flat(p - l - t, p + l - t, p + l + t, p - l + t, o, up ? 0.01f : 0.51f, 0.505f, up ? 0.49f : 0.99f, 0.995f);
            }
        }

        /// <summary>The board at one end of the place: a post in a few stones, and what is done here painted on both sides. At the origin the ground.</summary>
        public static void Board(PlaceMesh m, Color paint, int step)
        {
            m.Open = (p, n) => 1f;
            (m.Picture, m.Tint, m.Wear) = (PlacePictures.Boards, m.Near(Grey, 0.08f), 0.15f);
            m.Plank(new Vector3(0f, 0.60f, 0f), Vector3.up, Vector3.right, 1.5f, 0.09f, 0.09f, step == 0 ? 0.008f : 0f);
            float grey = paint.r * 0.3f + paint.g * 0.59f + paint.b * 0.11f;
            Color old = new Color(Mathf.Lerp(paint.r, grey, 0.35f), Mathf.Lerp(paint.g, grey, 0.35f), Mathf.Lerp(paint.b, grey, 0.35f)) * 0.82f;
            const float half = 0.45f, high = 0.21f, y = 1.20f;
            foreach (float s in new[] { -1f, 1f })
            {
                // Two boards beside the post, one on each side of it.
                Vector3 o = Vector3.right * s, p = o * 0.066f + Vector3.up * y, l = Vector3.forward * (s * half), t = Vector3.up * high;
                m.Tint = m.Near(Grey, 0.08f);
                m.Picture = PlacePictures.Boards;
                if (step < 2) m.Plank(p - o * 0.011f, Vector3.forward, o, half * 2f, high * 2f, 0.022f, step == 0 ? 0.004f : 0f);
                (m.Picture, m.Tint) = (PlacePictures.Sign, old);
                Vector3 q = p + o * 0.0012f;
                m.Flat(q - l * 0.985f - t * 0.97f, q + l * 0.985f - t * 0.97f, q + l * 0.985f + t * 0.97f, q - l * 0.985f + t * 0.97f, o, 0.005f, 0.005f, 0.995f, 0.495f);
                if (step > 0) continue;
                (m.Picture, m.Tint, m.Wear) = (PlacePictures.Sheet, Zinc, 0.5f);
                foreach (float b in new[] { -0.11f, 0.11f }) m.Lathe(p + Vector3.up * b, o, new[] { new Vector2(0.018f, 0f), new Vector2(0.018f, 0.003f), new Vector2(0.011f, 0.004f), new Vector2(0.010f, 0.011f), new Vector2(0f, 0.012f) }, 6);
                m.Wear = 0.15f;
            }
            if (step > 0) return;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + m.R(-0.3f, 0.3f), size = m.R(0.09f, 0.17f);
                m.Tint = m.Near(Fieldstone, 0.2f);
                m.Stone(new Vector3(Mathf.Cos(a) * 0.12f, size * 0.18f, Mathf.Sin(a) * 0.12f), new Vector3(size, size * 0.7f, size * m.R(0.8f, 1.2f)), 0.3f);
            }
        }
    }
}
