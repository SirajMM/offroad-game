using System;

namespace Offroad.Core
{
    /// <summary>
    /// Waves on a square of water, only to look at: nothing of it reaches the truck. They start where something pushes water aside: what it now takes
    /// up is taken from the water there, what it took up before is given back. So a truck that stands makes none. The square goes with the water,
    /// so a stream round a standing truck makes them as well. Where the water is smooth nothing is worked out. docs/plans/water.md.
    /// </summary>
    public class Ripples
    {
        public const int Size = 128;
        public const float Cell = 0.25f, Step = 0.04f; // m, s
        /// <summary>Speed of the waves, m/s: that of long waves in 0.6 m of water, the root of gravity times depth.</summary>
        public const float Speed = 2.43f;
        private const float Keeps = 0.985f, Foams = 0.955f; // of each step; judged
        private const int Edge = 12; // cells that swallow waves instead of throwing them back
        /// <summary>Lower than this is smooth, m and share of foam. The picture shows no less than 3 mm on half a metre, and foam from 1/255.</summary>
        public const float Least = 1e-5f, LeastFoam = 1e-4f;

        public float[] Height = new float[Size * Size];
        public readonly float[] Foam = new float[Size * Size];
        private float[] _before = new float[Size * Size];
        // Of each row the first and the last cell that is not smooth: in height, height before, or foam. Outside of them all three are 0. The outermost ring always is.
        private readonly int[] _first = new int[Size], _last = new int[Size];
        private static readonly float[] Keep = new float[Edge + 1], Hold = new float[Edge + 1]; // by cells from the edge

        /// <summary>The corner of the square, in cells, in places that go with the water.</summary>
        public int X { get; private set; }
        public int Z { get; private set; }
        /// <summary>All of it is smooth: there is nothing to work out and nothing to show.</summary>
        public bool Calm { get; private set; } = true;

        static Ripples()
        {
            for (int i = 0; i <= Edge; i++) (Keep[i], Hold[i]) = i < Edge ? (Keeps * (0.88f + 0.01f * i), 0.97f) : (Keeps, 0.999f);
        }

        public Ripples()
        {
            for (int z = 0; z < Size; z++) Smooth(z);
        }

        private void Smooth(int row) => (_first[row], _last[row]) = (Size, -1);

        /// <summary>Moves the square so that a place is near its middle. What leaves it is forgotten.</summary>
        public void Follow(float x, float z)
        {
            int cx = (int)MathF.Floor(x / Cell) - Size / 2, cz = (int)MathF.Floor(z / Cell) - Size / 2, dx = cx - X, dz = cz - Z;
            if (Math.Abs(dx) < 4 && Math.Abs(dz) < 4) return;
            X = cx; Z = cz;
            if (Calm) return;
            // Row by row into itself, beginning on the side it moves to.
            for (int n = 0; n < Size; n++)
            {
                int to = dz >= 0 ? n : Size - 1 - n;
                long from = (long)to + dz;
                bool there = to > 0 && to < Size - 1 && from >= 0 && from < Size && _last[from] >= 0;
                int first = there ? (int)Math.Max(1L, (long)_first[from] - dx) : Size, last = there ? (int)Math.Min(Size - 2L, (long)_last[from] - dx) : -1;
                Shift(Height, to, (int)from, dx, first, last);
                Shift(_before, to, (int)from, dx, first, last);
                Shift(Foam, to, (int)from, dx, first, last);
                if (first <= last) (_first[to], _last[to]) = (first, last);
                else Smooth(to);
            }
        }

        private static void Shift(float[] field, int to, int from, int dx, int first, int last)
        {
            if (first > last) { Array.Clear(field, to * Size, Size); return; }
            Array.Copy(field, from * Size + first + dx, field, to * Size + first, last - first + 1);
            Array.Clear(field, to * Size, first);
            Array.Clear(field, to * Size + last + 1, Size - 1 - last);
        }

        /// <summary>Takes water away round a place, or gives it back.</summary>
        /// <param name="volume">m³</param>
        public void Give(float x, float z, float radius, float volume) => Add(Height, x, z, radius, volume, true);

        /// <param name="amount">0 to 1</param>
        public void Froth(float x, float z, float radius, float amount) => Add(Foam, x, z, radius, amount, false);

        private void Add(float[] field, float x, float z, float radius, float amount, bool spread)
        {
            if (!(MathF.Abs(amount) < 1e3f) || !(radius > 0f) || amount == 0f) return;
            float gx = x / Cell - X, gz = z / Cell - Z, r = radius / Cell, sum = 0f;
            int x0 = Math.Max((int)(gx - r), 1), x1 = Math.Min((int)(gx + r) + 1, Size - 2), z0 = Math.Max((int)(gz - r), 1), z1 = Math.Min((int)(gz + r) + 1, Size - 2);
            if (x0 > x1 || z0 > z1) return;
            for (int pass = spread ? 0 : 1; pass < 2; pass++)
            {
                if (pass == 1 && spread && sum <= 0f) return;
                float each = spread ? amount / (sum * Cell * Cell) : amount;
                for (int iz = z0; iz <= z1; iz++)
                for (int ix = x0; ix <= x1; ix++)
                {
                    float d = ((ix - gx) * (ix - gx) + (iz - gz) * (iz - gz)) / (r * r), w = d < 1f ? (1f - d) * (1f - d) : 0f;
                    if (pass == 0) sum += w;
                    else if (spread) { field[iz * Size + ix] += w * each; _before[iz * Size + ix] += w * each; } // both: it is moved, not thrown
                    else field[iz * Size + ix] = MathF.Min(1f, field[iz * Size + ix] + w * each);
                }
            }
            for (int iz = z0; iz <= z1; iz++) (_first[iz], _last[iz]) = (Math.Min(_first[iz], x0), Math.Max(_last[iz], x1));
            Calm = false;
        }

        public void Advance()
        {
            if (Calm) return;
            const float k = Speed * Step / Cell * (Speed * Step / Cell); // below 0.5, or it blows up
            float[] height = Height, next = _before, foam = Foam; // the height before is asked for once, by its own cell, so the new one can take its place
            Calm = true;
            int firstBelow = Size, lastBelow = -1; // of the row before, as they were
            for (int z = 1; z < Size - 1; z++)
            {
                // A wave gets one cell further in a step.
                int from = Math.Max(1, Math.Min(_first[z] - 1, Math.Min(firstBelow, _first[z + 1]))), to = Math.Min(Size - 2, Math.Max(_last[z] + 1, Math.Max(lastBelow, _last[z + 1])));
                (firstBelow, lastBelow) = (_first[z], _last[z]);
                if (from > to) continue;
                int row = z * Size, side = Math.Min(Edge, Math.Min(z, Size - 1 - z));
                for (int x = from; x <= to;)
                {
                    // So many cells of the row have the same distance to the edge: one by one beside it, all others together.
                    int edge = Math.Min(side, Math.Min(x, Size - 1 - x)), end = edge < side ? x : Math.Min(to, Size - 1 - side);
                    float keep = Keep[edge], hold = Hold[edge], left = height[row + x - 1], h = height[row + x];
                    for (int i = row + x; i <= row + end; i++)
                    {
                        float right = height[i + 1], now = (h + (h - next[i]) * keep + k * (left + right + height[i - Size] + height[i + Size] - 4f * h)) * hold;
                        if (now > 0.4f) now = 0.4f;
                        else if (now < -0.4f) now = -0.4f;
                        float moved = MathF.Abs(now - h) - 0.014f, froth = foam[i] * Foams;
                        if (moved > 0f) froth = MathF.Min(1f, froth + moved * 1.6f);
                        next[i] = now;
                        foam[i] = froth < LeastFoam ? 0f : froth;
                        (left, h) = (h, right);
                    }
                    x = end + 1;
                }
                // Both ends of the row are made smooth as far as they nearly are. Between them everything stays as it is.
                while (from <= to && Smooth(row + from, height, next, foam)) from++;
                while (to > from && Smooth(row + to, height, next, foam)) to--;
                (_first[z], _last[z]) = from <= to ? (from, to) : (Size, -1);
                if (from <= to) Calm = false;
            }
            (_before, Height) = (Height, next);
        }

        private static bool Smooth(int i, float[] height, float[] next, float[] foam)
        {
            if (foam[i] != 0f || MathF.Abs(next[i]) >= Least || MathF.Abs(height[i]) >= Least) return false;
            height[i] = next[i] = 0f;
            return true;
        }

        /// <summary>The cells of a row that slope or foam, the first and the last; all others are flat and clear. For whoever draws them. The last is before the first when there are none.</summary>
        public (int From, int To) Shown(int row) =>
            (Math.Max(1, Math.Min(_first[row] - 1, Math.Min(_first[row - 1], _first[row + 1]))), Math.Min(Size - 2, Math.Max(_last[row] + 1, Math.Max(_last[row - 1], _last[row + 1]))));

        public float Volume()
        {
            float sum = 0f;
            foreach (float h in Height) sum += h;
            return sum * Cell * Cell;
        }
    }
}
