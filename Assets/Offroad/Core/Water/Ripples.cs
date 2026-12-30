using System;

namespace Offroad.Core
{
    /// <summary>
    /// Waves on a square of water, only to look at: nothing of it reaches the truck. They start where something pushes water aside: what it now takes
    /// up is taken from the water there, what it took up before is given back. So a truck that stands makes none. The square goes with the water,
    /// so a stream round a standing truck makes them as well. docs/plans/water.md.
    /// </summary>
    public class Ripples
    {
        public const int Size = 128;
        public const float Cell = 0.25f, Step = 0.04f; // m, s
        /// <summary>Speed of the waves, m/s: that of long waves in 0.6 m of water, the root of gravity times depth.</summary>
        public const float Speed = 2.43f;
        private const float Keeps = 0.985f, Foams = 0.955f; // of each step; judged

        public float[] Height = new float[Size * Size], Foam = new float[Size * Size];
        private float[] _before = new float[Size * Size], _next = new float[Size * Size], _spare = new float[Size * Size];
        /// <summary>The corner of the square, in cells, in places that go with the water.</summary>
        public int X { get; private set; }
        public int Z { get; private set; }

        /// <summary>Moves the square so that a place is near its middle. What leaves it is forgotten.</summary>
        public void Follow(float x, float z)
        {
            int cx = (int)MathF.Floor(x / Cell) - Size / 2, cz = (int)MathF.Floor(z / Cell) - Size / 2, dx = cx - X, dz = cz - Z;
            if (Math.Abs(dx) < 4 && Math.Abs(dz) < 4) return;
            Shift(ref Height, dx, dz);
            Shift(ref _before, dx, dz);
            Shift(ref Foam, dx, dz);
            X = cx; Z = cz;
        }

        private void Shift(ref float[] field, int dx, int dz)
        {
            for (int z = 0; z < Size; z++)
            for (int x = 0; x < Size; x++)
            {
                int fx = x + dx, fz = z + dz;
                _spare[z * Size + x] = fx >= 0 && fz >= 0 && fx < Size && fz < Size ? field[fz * Size + fx] : 0f;
            }
            (field, _spare) = (_spare, field);
        }

        /// <summary>Takes water away round a place, or gives it back.</summary>
        /// <param name="volume">m³</param>
        public void Give(float x, float z, float radius, float volume) => Add(Height, x, z, radius, volume, true);

        /// <param name="amount">0 to 1</param>
        public void Froth(float x, float z, float radius, float amount) => Add(Foam, x, z, radius, amount, false);

        private void Add(float[] field, float x, float z, float radius, float amount, bool spread)
        {
            if (!(MathF.Abs(amount) < 1e3f) || !(radius > 0f)) return;
            float gx = x / Cell - X, gz = z / Cell - Z, r = radius / Cell, sum = 0f;
            int x0 = Math.Max((int)(gx - r), 1), x1 = Math.Min((int)(gx + r) + 1, Size - 2), z0 = Math.Max((int)(gz - r), 1), z1 = Math.Min((int)(gz + r) + 1, Size - 2);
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
        }

        public void Advance()
        {
            const float k = Speed * Step / Cell * (Speed * Step / Cell); // below 0.5, or it blows up
            for (int z = 1; z < Size - 1; z++)
            for (int x = 1; x < Size - 1; x++)
            {
                int i = z * Size + x, edge = Math.Min(Math.Min(x, Size - 1 - x), Math.Min(z, Size - 1 - z));
                float h = Height[i], keep = edge < 12 ? Keeps * (0.88f + 0.01f * edge) : Keeps; // the edge swallows waves instead of throwing them back
                float next = h + (h - _before[i]) * keep + k * (Height[i - 1] + Height[i + 1] + Height[i - Size] + Height[i + Size] - 4f * h);
                _next[i] = Mathx.Clamp(next * (edge < 12 ? 0.97f : 0.999f), -0.4f, 0.4f);
                Foam[i] = MathF.Min(1f, Foam[i] * Foams + MathF.Max(0f, MathF.Abs(next - h) - 0.014f) * 1.6f);
            }
            float[] old = _before;
            _before = Height;
            Height = _next;
            _next = old;
        }

        public float Volume()
        {
            float sum = 0f;
            foreach (float h in Height) sum += h;
            return sum * Cell * Cell;
        }
    }
}
