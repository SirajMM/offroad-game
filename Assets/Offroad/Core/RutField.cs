using System;

namespace Offroad.Core
{
    /// <summary>Cells changed by a press, both ends included. Empty when MaxX is below MinX.</summary>
    public struct CellRange
    {
        public int MinX, MinZ, MaxX, MaxZ;
        public bool Empty => MaxX < MinX || MaxZ < MinZ;
    }

    /// <summary>
    /// A patch of soft ground as a grid of heights. Wheels press it down, some of the mud is pushed up
    /// beside them, and walls that are too steep slump. Coordinates are metres from the patch's corner.
    /// </summary>
    public class RutField
    {
        private const float BankWidth = 0.30f;   // m, strip beside the tyre that takes the pushed-out mud
        private const float BankShare = 0.60f;   // the rest is squeezed together
        private const float MaxBank = 0.14f;     // m
        private const float MaxSlope = 1.3f;     // rise over run before a wall slumps
        private const float Rim = 0.45f;         // m, edge strip that fades to solid ground

        public readonly float Cell;
        public readonly int CountX, CountZ;      // grid points, not squares
        /// <summary>Height against the untouched surface, m. Negative is a rut, positive a bank.</summary>
        public readonly float[] Heights;
        /// <summary>Goes up whenever a height changes; 0 in ground no wheel has touched. For whoever writes them down.</summary>
        public int Changes { get; private set; }

        public RutField(float width, float length, float cell)
        {
            CountX = (int)MathF.Round(width / cell) + 1;
            CountZ = (int)MathF.Round(length / cell) + 1;
            Cell = cell;
            Heights = new float[CountX * CountZ];
        }

        /// <summary>0 at the patch's edge, 1 once clear of it.</summary>
        public float EdgeFade(int x, int z)
        {
            int cells = Math.Min(Math.Min(x, CountX - 1 - x), Math.Min(z, CountZ - 1 - z));
            float t = Mathx.Clamp01(cells * Cell / Rim);
            return t * t * (3f - 2f * t);
        }

        /// <summary>How deep the ground is already pressed at a point, m. 0 outside the patch or on a bank.</summary>
        public float Depth(float x, float z)
        {
            float gx = x / Cell, gz = z / Cell;
            if (gx < 0f || gz < 0f || gx >= CountX - 1 || gz >= CountZ - 1) return 0f;
            int ix = (int)gx, iz = (int)gz, i = iz * CountX + ix;
            float tx = gx - ix, tz = gz - iz;
            float near = Heights[i] + (Heights[i + 1] - Heights[i]) * tx;
            float far = Heights[i + CountX] + (Heights[i + CountX + 1] - Heights[i + CountX]) * tx;
            return MathF.Max(0f, -(near + (far - near) * tz));
        }

        /// <summary>Presses a wheel into the ground. The heading (hx, hz) must be a unit vector.</summary>
        public CellRange Press(float x, float z, float hx, float hz, float sink, float radius, float width)
        {
            var none = new CellRange { MaxX = -1, MaxZ = -1 };
            if (sink <= 0.002f) return none;
            sink = MathF.Min(sink, radius);
            float contact = MathF.Sqrt(2f * radius * sink - sink * sink); // half the length below the surface
            float half = width * 0.5f;
            CellRange box = Box(x, z, contact + half + BankWidth);
            if (box.Empty) return none;

            // The tyre's round underside, pressed in.
            float moved = 0f, bankWeight = 0f;
            for (int gz = box.MinZ; gz <= box.MaxZ; gz++)
            {
                (int from, int to) = Row(box, x, gz * Cell - z, hx, hz, contact, half + BankWidth);
                for (int gx = from; gx <= to; gx++)
                {
                    float dx = gx * Cell - x, dz = gz * Cell - z;
                    float along = dx * hx + dz * hz, across = MathF.Abs(dx * hz - dz * hx);
                    if (MathF.Abs(along) >= contact) continue;
                    if (across > half)
                    {
                        bankWeight += BankWeight(across - half);
                        continue;
                    }
                    float under = sink - (radius - MathF.Sqrt(radius * radius - along * along));
                    float target = -under * EdgeFade(gx, gz);
                    int i = gz * CountX + gx;
                    if (Heights[i] <= target) continue;
                    moved += Heights[i] - target;
                    Heights[i] = target;
                }
            }

            if (moved > 0f) Changes++;

            // Mud squeezed out to both sides.
            if (moved > 0f && bankWeight > 0f)
            {
                float share = moved * BankShare / bankWeight;
                for (int gz = box.MinZ; gz <= box.MaxZ; gz++)
                {
                    (int from, int to) = Row(box, x, gz * Cell - z, hx, hz, contact, half + BankWidth);
                    for (int gx = from; gx <= to; gx++)
                    {
                        float dx = gx * Cell - x, dz = gz * Cell - z;
                        float along = dx * hx + dz * hz, across = MathF.Abs(dx * hz - dz * hx);
                        if (MathF.Abs(along) >= contact || across <= half) continue;
                        float weight = BankWeight(across - half);
                        if (weight <= 0f) continue;
                        int i = gz * CountX + gx;
                        float limit = MathF.Max(Heights[i], MaxBank * EdgeFade(gx, gz));
                        Heights[i] = MathF.Min(limit, Heights[i] + share * weight);
                    }
                }
            }

            Slump(box);
            return box;
        }

        /// <summary>Gives ground that no wheel has touched the heights of an earlier session, mm. Returns the cells that are not flat.</summary>
        public CellRange Lay(short[] heights)
        {
            var laid = new CellRange { MinX = CountX, MinZ = CountZ, MaxX = -1, MaxZ = -1 };
            for (int z = 0, i = 0; z < CountZ; z++)
            for (int x = 0; x < CountX; x++, i++)
            {
                Heights[i] = heights[i] * 0.001f;
                if (heights[i] == 0) continue;
                laid.MinX = Math.Min(laid.MinX, x); laid.MaxX = Math.Max(laid.MaxX, x);
                laid.MinZ = Math.Min(laid.MinZ, z); laid.MaxZ = z;
            }
            return laid;
        }

        private static float BankWeight(float beyond)
        {
            float t = beyond / BankWidth;
            return t >= 1f ? 0f : 1f - t * t;
        }

        /// <summary>Grid points within a distance of a place, kept inside the patch.</summary>
        private CellRange Box(float x, float z, float reach)
        {
            return new CellRange
            {
                MinX = Math.Max(0, (int)MathF.Floor((x - reach) / Cell)),
                MinZ = Math.Max(0, (int)MathF.Floor((z - reach) / Cell)),
                MaxX = Math.Min(CountX - 1, (int)MathF.Ceiling((x + reach) / Cell)),
                MaxZ = Math.Min(CountZ - 1, (int)MathF.Ceiling((z + reach) / Cell)),
            };
        }

        /// <summary>The cells of a row that can lie under the tyre or its banks, and one more on each side: the exact question is asked for each cell.</summary>
        private (int From, int To) Row(CellRange box, float x, float dz, float hx, float hz, float along, float across)
        {
            float from = box.MinX, to = box.MaxX;
            Narrow(ref from, ref to, dz * hz, hx, along, x);
            Narrow(ref from, ref to, -dz * hx, hz, across, x);
            return ((int)from, (int)to);
        }

        /// <summary>Keeps the cells where <paramref name="offset"/> and dx times <paramref name="slope"/> come to no more than <paramref name="most"/>, either way.</summary>
        private void Narrow(ref float from, ref float to, float offset, float slope, float most, float x)
        {
            if (MathF.Abs(slope) < 0.01f) return;
            float a = (-most - offset) / slope, b = (most - offset) / slope;
            if (a > b) (a, b) = (b, a);
            from = MathF.Max(from, MathF.Floor((x + a) / Cell) - 1f);
            to = MathF.Min(to, MathF.Ceiling((x + b) / Cell) + 1f);
        }

        private void Slump(CellRange box)
        {
            float step = MaxSlope * Cell;
            float[] heights = Heights;
            for (int gz = box.MinZ; gz <= box.MaxZ; gz++)
            {
                int i = gz * CountX + box.MinX;
                for (int gx = box.MinX; gx <= box.MaxX; gx++, i++)
                {
                    // Nearly every cell lies still: asked here and not in a call for each.
                    if (gx < box.MaxX && MathF.Abs(heights[i] - heights[i + 1]) > step) Settle(i, i + 1, step);
                    if (gz < box.MaxZ && MathF.Abs(heights[i] - heights[i + CountX]) > step) Settle(i, i + CountX, step);
                }
            }
        }

        private void Settle(int a, int b, float step)
        {
            float difference = Heights[a] - Heights[b];
            float excess = MathF.Abs(difference) - step;
            if (excess <= 0f) return;
            float move = 0.25f * excess * MathF.Sign(difference);
            Heights[a] -= move;
            Heights[b] += move;
            Changes++;
        }
    }
}
