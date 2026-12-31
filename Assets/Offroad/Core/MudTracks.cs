using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>
    /// The ruts in the patches of mud, for keeping them between two sessions. Patches have no names; they never move, so the place of their middle tells them apart, as with
    /// trees. Heights are written in whole mm, each as what a guess from its neighbours is off by. docs/save-system.md.
    /// </summary>
    public class MudTracks
    {
        /// <summary>Raise it when the layout changes, and convert the older one in <see cref="Read"/>.</summary>
        public const byte Newest = 1;
        private const int Most = 2000; // mm up or down; more is no rut

        private class Patch
        {
            public int X, Z; // cm
            public RutField Field;
            public int Written = 0; // its Changes when it was last taken
            public float[] Copy;
            public bool Fresh;
            public byte[] Packed; // null: never touched, and not in the file
        }

        /// <summary>Which form of the land they belong to.</summary>
        public readonly int Land;
        private readonly List<Patch> _patches = new List<Patch>();

        public MudTracks(int land) => Land = land;

        /// <param name="x">Middle of the patch in the world, m.</param>
        public void Add(float x, float z, RutField field) => _patches.Add(new Patch { X = (int)MathF.Round(x * 100f), Z = (int)MathF.Round(z * 100f), Field = field });

        /// <summary>
        /// Copies the patches that changed since the last time; quick, between two steps. <see cref="Write"/> can then work on another thread while wheels go on pressing.
        /// </summary>
        /// <returns>False when nothing has changed: then there is nothing to write.</returns>
        public bool Take()
        {
            bool any = false;
            foreach (Patch p in _patches)
            {
                if (p.Written == p.Field.Changes) continue;
                p.Copy ??= new float[p.Field.Heights.Length];
                Array.Copy(p.Field.Heights, p.Copy, p.Copy.Length);
                p.Written = p.Field.Changes;
                p.Fresh = any = true;
            }
            return any;
        }

        /// <summary>What was taken last, as bytes. Not together with <see cref="Take"/>. The same ruts always give the same bytes.</summary>
        public byte[] Write()
        {
            var kept = new List<Patch>();
            foreach (Patch p in _patches)
            {
                if (p.Fresh) p.Packed = Pack(p.Copy, p.Field.CountX);
                p.Fresh = false;
                if (p.Packed != null) kept.Add(p);
            }
            kept.Sort((a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Z.CompareTo(b.Z));
            var o = new List<byte>(64) { (byte)'M', (byte)'U', (byte)'D', Newest };
            RutStore.Number(o, RutStore.Fold(Land));
            RutStore.Number(o, (uint)kept.Count);
            foreach (Patch p in kept)
            {
                RutStore.Number(o, RutStore.Fold(p.X));
                RutStore.Number(o, RutStore.Fold(p.Z));
                RutStore.Number(o, (uint)p.Field.CountX);
                RutStore.Number(o, (uint)p.Field.CountZ);
                RutStore.Number(o, (uint)p.Packed.Length);
                o.AddRange(p.Packed);
            }
            return o.ToArray();
        }

        /// <summary>
        /// Reads bytes and, only when all of them are right, lays the ruts into the patches that no wheel has touched yet. A patch that is no longer there, or has another size,
        /// is left out. Never throws, whatever the bytes are.
        /// </summary>
        /// <param name="laid">Called for each patch that got its ruts, with the cells that are not flat. Null: only look whether the bytes are good.</param>
        public RutStore.Found Read(byte[] data, Action<RutField, CellRange> laid)
        {
            int at = 4;
            if (data == null || data.Length < 6 || data[0] != 'M' || data[1] != 'U' || data[2] != 'D' || data[3] < 1) return RutStore.Found.Damaged;
            if (data[3] > Newest) return RutStore.Found.Newer;
            if (!RutStore.Take(data, ref at, out uint land) || !RutStore.Take(data, ref at, out uint count) || count > 1000) return RutStore.Found.Damaged;
            var found = new List<(Patch Of, short[] Heights, byte[] Packed)>();
            for (uint n = 0; n < count; n++)
            {
                if (!RutStore.Take(data, ref at, out uint fx) || !RutStore.Take(data, ref at, out uint fz) || !RutStore.Take(data, ref at, out uint wide) || !RutStore.Take(data, ref at, out uint high)
                    || !RutStore.Take(data, ref at, out uint length) || wide < 2 || high < 2 || wide > 4000 || high > 4000 || length > data.Length - at) return RutStore.Found.Damaged;
                int from = at;
                at += (int)length;
                (int x, int z) = (RutStore.Unfold(fx), RutStore.Unfold(fz));
                Patch of = _patches.Find(p => p.X == x && p.Z == z && p.Field.CountX == wide && p.Field.CountZ == high);
                if (of == null) continue;
                short[] heights = Unpack(data, from, at, (int)wide, (int)high);
                if (heights == null) return RutStore.Found.Damaged;
                found.Add((of, heights, data.AsSpan(from, (int)length).ToArray()));
            }
            if (at != data.Length) return RutStore.Found.Damaged;
            if (RutStore.Unfold(land) != Land) return RutStore.Found.OtherLand;
            if (laid == null) return RutStore.Found.Good;
            foreach ((Patch of, short[] heights, byte[] packed) in found)
            {
                if (of.Field.Changes > 0) continue;
                CellRange range = of.Field.Lay(heights);
                of.Packed = packed;
                if (!range.Empty) laid(of.Field, range);
            }
            return RutStore.Found.Good;
        }

        /// <summary>To the nearest mm. Always down would lower the banks a little with every start.</summary>
        private static int Whole(float metres) => (int)MathF.Round(Mathx.Clamp(metres * 1000f, -Most, Most));

        private static byte[] Pack(float[] heights, int wide)
        {
            var o = new List<byte>(heights.Length / 4);
            int[] below = new int[wide], row = new int[wide];
            uint right = 0;
            for (int i = 0, x = 0; i < heights.Length; i++)
            {
                int now = Whole(heights[i]), guess = x == 0 ? below[0] : i < wide ? row[x - 1] : RutStore.Guess(row[x - 1], below[x], below[x - 1]);
                row[x] = now;
                if (++x == wide) { x = 0; (below, row) = (row, below); }
                if (now == guess) { right++; continue; }
                if (right > 0) { o.Add(0); RutStore.Number(o, right); right = 0; }
                RutStore.Number(o, RutStore.Fold(now - guess));
            }
            if (right > 0) { o.Add(0); RutStore.Number(o, right); }
            return o.ToArray();
        }

        private static short[] Unpack(byte[] data, int at, int end, int wide, int high)
        {
            var into = new short[wide * high];
            uint right = 0;
            for (int i = 0; i < into.Length; i++)
            {
                int off = 0, x = i % wide;
                if (right > 0) right--;
                else
                {
                    if (!RutStore.Take(data, ref at, out uint n) || at > end) return null;
                    if (n != 0) off = RutStore.Unfold(n);
                    else { if (!RutStore.Take(data, ref at, out right) || at > end || right == 0 || right > into.Length - i) return null; right--; }
                }
                int guess = x == 0 ? i == 0 ? 0 : into[i - wide] : i < wide ? into[i - 1] : RutStore.Guess(into[i - 1], into[i - wide], into[i - wide - 1]);
                long v = (long)guess + off;
                if (v < -Most || v > Most) return null;
                into[i] = (short)v;
            }
            return right == 0 && at == end ? into : null;
        }
    }
}
