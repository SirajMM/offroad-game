using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>
    /// Ruts anywhere in the world, kept in square pieces that are made when a wheel presses there. For each cell: how deep it is pressed, in mm, and how often a
    /// wheel has passed. Tried apart from the game first: docs/plans/route-ruts.md.
    /// </summary>
    public class RutStore
    {
        public const int Side = 32;                 // cells along a piece
        public const int PieceBytes = Side * Side * 3;
        /// <summary>Raise it when the layout changes, and convert the older one in <see cref="Read"/>.</summary>
        public const byte Newest = 1;
        /// <summary>Pieces that lie open: 4 MB.</summary>
        public const int Usual = 1365;
        private const float Deepest = 2f;            // m

        private class Piece
        {
            public short[] Depth;                   // mm. Null while the piece is put away
            public byte[] Passes;
            public byte[] Packed;                   // null once it has changed
            public long Used;
            public int Stamp;                       // goes up when it gets deeper
            public int Changes;                     // and with every pass too
        }

        public readonly float Cell;
        /// <summary>Which form of the land the ruts were made on. Ruts of another land do not fit and are left out.</summary>
        public readonly int Land;
        /// <summary>
        /// The most pieces that lie open. Beyond it the one not used for longest is put away packed, at a fraction of the size, and opened
        /// again when a wheel comes back. Nothing is ever lost by it, so it does not matter which one goes, nor what a restored game knows of it.
        /// </summary>
        public readonly int Most;
        private readonly Dictionary<long, Piece> _pieces = new Dictionary<long, Piece>();
        private long _clock, _lastKey = long.MinValue;
        private Piece _last;

        public int Count => _pieces.Count;
        /// <summary>Goes up with every change; 0 in a store that is as it was read. For whoever saves it.</summary>
        public int Changes { get; private set; }
        public int Open { get; private set; }
        public int PutAway { get; private set; }
        public int Bytes { get { int n = Open * PieceBytes; foreach (Piece p in _pieces.Values) if (p.Packed != null) n += p.Packed.Length; return n; } }
        public int Changed { get { int n = 0; foreach (Piece p in _pieces.Values) if (p.Packed == null) n++; return n; } }

        public RutStore(int land, float cell = 0.05f, int most = Usual)
        {
            Land = land;
            Cell = cell;
            Most = most;
        }

        private static long Key(int px, int pz) => ((long)px << 32) | (uint)pz;

        private Piece Find(int px, int pz)
        {
            long key = Key(px, pz);
            if (key == _lastKey) return _last;
            _pieces.TryGetValue(key, out Piece found);
            if (found != null && found.Depth == null) TakeOut(found);
            _lastKey = key;
            _last = found;
            return found;
        }

        private Piece Make(int px, int pz)
        {
            Piece p = Find(px, pz);
            if (p != null) return p;
            p = new Piece();
            Lay(p);
            _pieces.Add(Key(px, pz), p);
            _lastKey = Key(px, pz);
            _last = p;
            return p;
        }

        private readonly int[] _numbers = new int[Side * Side];

        private void TakeOut(Piece p)
        {
            Lay(p);
            int at = 0;
            Unpack(p.Packed, ref at, p.Packed.Length, _numbers, (int)(Deepest * 1000f));
            for (int i = 0; i < _numbers.Length; i++) p.Depth[i] = (short)_numbers[i];
            Unpack(p.Packed, ref at, p.Packed.Length, _numbers, 255);
            for (int i = 0; i < _numbers.Length; i++) p.Passes[i] = (byte)_numbers[i];
        }

        /// <summary>Gives a piece its cells, from the one not used for longest when there are enough. All of them have to be written.</summary>
        private void Lay(Piece p)
        {
            p.Used = ++_clock;
            if (Open >= Most)
            {
                Piece oldest = null;
                foreach (Piece other in _pieces.Values) if (other.Depth != null && (oldest == null || other.Used < oldest.Used)) oldest = other;
                PackUp(oldest);
                p.Depth = oldest.Depth;
                p.Passes = oldest.Passes;
                oldest.Depth = null;
                oldest.Passes = null;
                PutAway++;
                if (p.Packed != null) return;
                Array.Clear(p.Depth, 0, p.Depth.Length);
                Array.Clear(p.Passes, 0, p.Passes.Length);
                return;
            }
            p.Depth = new short[Side * Side];
            p.Passes = new byte[Side * Side];
            Open++;
        }

        private static void PackUp(Piece p)
        {
            if (p.Packed != null) return;
            p.Packed = Pack(p.Depth, p.Passes);
        }

        private static byte[] Pack(short[] depth, byte[] passes)
        {
            var one = new List<byte>(400);
            Pack(one, i => depth[i]);
            Pack(one, i => passes[i]);
            return one.ToArray();
        }

        /// <summary>Goes up whenever a piece gets deeper; 0 where no wheel has been. For whoever shows the ruts.</summary>
        public int Stamp(int px, int pz) => _pieces.TryGetValue(Key(px, pz), out Piece p) ? p.Stamp + 1 : 0;

        /// <summary>Depth of one cell, mm.</summary>
        public int At(int x, int z) { Piece p = Find(x >> 5, z >> 5); return p == null ? 0 : p.Depth[(z & 31) * Side + (x & 31)]; }

        /// <summary>How deep the ground is pressed at a point of the world, m.</summary>
        public float Depth(float x, float z)
        {
            float gx = x / Cell, gz = z / Cell;
            int ix = (int)MathF.Floor(gx), iz = (int)MathF.Floor(gz);
            float tx = gx - ix, tz = gz - iz, a, b, c, d;
            if ((ix & 31) != 31 && (iz & 31) != 31)
            {
                Piece p = Find(ix >> 5, iz >> 5);
                if (p == null) return 0f;
                int i = (iz & 31) * Side + (ix & 31);
                a = p.Depth[i]; b = p.Depth[i + 1]; c = p.Depth[i + Side]; d = p.Depth[i + Side + 1];
            }
            else { a = At(ix, iz); b = At(ix + 1, iz); c = At(ix, iz + 1); d = At(ix + 1, iz + 1); }
            float near = a + (b - a) * tx, far = c + (d - c) * tx;
            return (near + (far - near) * tz) * 0.001f;
        }

        /// <summary>Presses the ground under a standing wheel, when the ruts are from an older save than the truck in them.</summary>
        public void Stand(float x, float z, float hx, float hz, float sink, float radius, float width) => Roll(x, z, x, z, hx, hz, sink, radius, width);

        public int Passes(float x, float z)
        {
            int ix = (int)MathF.Round(x / Cell), iz = (int)MathF.Round(z / Cell);
            Piece p = Find(ix >> 5, iz >> 5);
            return p == null ? 0 : p.Passes[(iz & 31) * Side + (ix & 31)];
        }

        /// <summary>
        /// A wheel has rolled from one place to the next, along the unit vector (hx, hz) or against it. A cell counts one pass when the
        /// middle of the wheel goes over it, so standing still, slow steps and quick ones all count the same.
        /// </summary>
        /// <param name="whole">Also the hollow before and behind the middle, for a wheel that stands. Rolling, its middle comes over every cell anyway, and a fifth of the work does.</param>
        public void Roll(float fromX, float fromZ, float x, float z, float hx, float hz, float sink, float radius, float width, bool whole = true)
        {
            if (sink <= 0.002f) return;
            sink = MathF.Min(sink, radius);
            // One cell more on each side: between a pressed cell and an untouched one the ground is a slope, and the wheel must fit beside it.
            float contact = MathF.Sqrt(2f * radius * sink - sink * sink), half = 0.5f * width + Cell + 0.001f; // 1 mm, or rounding decides about cells that lie exactly on the edge
            double was = (double)fromX * hx + (double)fromZ * hz, now = (double)x * hx + (double)z * hz;
            double low = Math.Min(was, now), high = Math.Max(was, now);
            if (!whole) contact = MathF.Min(contact, 0.5f * (float)(high - low) + 1.5f * Cell);
            float reach = MathF.Sqrt(contact * contact + half * half) + (float)(high - low);
            int minX = (int)MathF.Floor((x - reach) / Cell), maxX = (int)MathF.Ceiling((x + reach) / Cell);
            int minZ = (int)MathF.Floor((z - reach) / Cell), maxZ = (int)MathF.Ceiling((z + reach) / Cell);
            float way = (float)(high - low) + 0.001f;
            Piece p = null;
            int pieceX = int.MinValue, pieceZ = 0;
            for (int gz = minZ; gz <= maxZ; gz++)
            {
                // Only the cells of this row that lie under the wheel; a cell more on each side, the exact question is asked below.
                float dz = gz * Cell - z;
                (float from, float to) = (minX, maxX);
                Narrow(ref from, ref to, dz * hx, hz, half, x);
                Narrow(ref from, ref to, -dz * hz, hx, contact + way, x);
                for (int gx = (int)from, last = (int)to; gx <= last; gx++)
                {
                    float dx = gx * Cell - x;
                    if (MathF.Abs(dx * hz - dz * hx) > half) continue;
                    float along = dx * hx + dz * hz;
                    bool passed = false;
                    if (MathF.Abs(along) <= way)
                    {
                        double place = (double)(gx * Cell) * hx + (double)(gz * Cell) * hz;
                        passed = place > low && place <= high;
                    }
                    int depth = MathF.Abs(along) < contact ? (int)(1000f * (sink - (radius - MathF.Sqrt(radius * radius - along * along))) + 0.5f) : 0;
                    if (depth <= 0 && !passed) continue;
                    if (gx >> 5 != pieceX || gz >> 5 != pieceZ)
                    {
                        (pieceX, pieceZ) = (gx >> 5, gz >> 5);
                        p = Make(pieceX, pieceZ);
                        p.Used = ++_clock;
                    }
                    int i = (gz & 31) * Side + (gx & 31);
                    if (depth > p.Depth[i]) { p.Depth[i] = (short)depth; p.Packed = null; p.Stamp++; p.Changes++; Changes++; }
                    if (passed && p.Passes[i] < 255) { p.Passes[i]++; p.Packed = null; p.Changes++; Changes++; }
                }
            }
        }

        /// <summary>Keeps of a row the cells where dx times <paramref name="slope"/> is within <paramref name="most"/> of <paramref name="middle"/>.</summary>
        private void Narrow(ref float from, ref float to, float middle, float slope, float most, float x)
        {
            if (MathF.Abs(slope) < 0.01f) return;
            float a = (middle - most) / slope, b = (middle + most) / slope;
            if (a > b) (a, b) = (b, a);
            from = MathF.Max(from, MathF.Floor((x + a) / Cell) - 1f);
            to = MathF.Min(to, MathF.Ceiling((x + b) / Cell) + 1f);
        }

        // ---- Kept between two sessions ----

        /// <summary>The same ruts always give the same bytes, in whatever order they were made. Only pieces that changed since the last time are packed again.</summary>
        public byte[] Write()
        {
            var now = new Copy();
            Take(now);
            byte[] all = Write(now, int.MaxValue);
            Give(now);
            return all;
        }

        /// <summary>What there is to write, taken in one go between two steps, so that another thread can pack it while wheels go on pressing. Used again, it asks for no new memory.</summary>
        public class Copy
        {
            internal struct Entry { public long Key, Used; public int Changes, Room; public byte[] Packed; }
            internal readonly List<Entry> Entries = new List<Entry>();
            internal readonly List<(short[] Depth, byte[] Passes)> Rooms = new List<(short[], byte[])>(); // for pieces that changed
            internal int Land, Used;
            internal float Cell;
            /// <summary>The pieces that did not fit into the last bytes.</summary>
            public int LeftOut { get; internal set; }
        }

        /// <summary>Copies the pieces that changed since they were last packed, and takes the others as they are.</summary>
        public void Take(Copy into) => Take(into, 0, int.MaxValue);

        /// <summary>
        /// The same in several goes, so that no picture waits for thousands of pieces. Wheels may press between two goes: each piece is whole and of the moment it was copied,
        /// and one that changes after that is known by <see cref="Changes"/> and saved the next time.
        /// </summary>
        /// <param name="from">0 to begin, then what the last go gave back.</param>
        /// <param name="most">Pieces that are copied in this go.</param>
        /// <returns>Where to go on, or -1: all is there.</returns>
        public int Take(Copy into, int from, int most)
        {
            if (from <= 0)
            {
                from = 0;
                into.Entries.Clear();
                (into.Land, into.Cell, into.Used) = (Land, Cell, 0);
                foreach (long key in _pieces.Keys) into.Entries.Add(new Copy.Entry { Key = key });
            }
            for (; from < into.Entries.Count; from++)
            {
                Copy.Entry e = into.Entries[from];
                Piece p = _pieces[e.Key]; // none is ever taken out
                (e.Used, e.Changes, e.Packed) = (p.Used, p.Changes, p.Packed);
                if (p.Packed == null)
                {
                    if (most-- <= 0) return from;
                    if (into.Used == into.Rooms.Count) into.Rooms.Add((new short[Side * Side], new byte[Side * Side]));
                    e.Room = into.Used++;
                    Array.Copy(p.Depth, into.Rooms[e.Room].Depth, p.Depth.Length);
                    Array.Copy(p.Passes, into.Rooms[e.Room].Passes, p.Passes.Length);
                }
                into.Entries[from] = e;
            }
            return -1;
        }

        /// <summary>Packs what was taken. It knows no store, so any thread may do it.</summary>
        /// <param name="most">Bytes there may be. Beyond them the pieces are left out that no wheel has used for longest; of those from an earlier session, which all count the same, the furthest from (x, z).</param>
        public static byte[] Write(Copy from, int most, float x = 0f, float z = 0f)
        {
            List<Copy.Entry> all = from.Entries;
            long size = 32;
            for (int i = 0; i < all.Count; i++)
            {
                Copy.Entry e = all[i];
                if (e.Packed == null) { e.Packed = Pack(from.Rooms[e.Room].Depth, from.Rooms[e.Room].Passes); all[i] = e; }
                size += e.Packed.Length + PieceHead;
            }
            var kept = new List<Copy.Entry>(all);
            if (size > most)
            {
                float side = Side * from.Cell;
                double Away(long key) { double dx = ((int)(key >> 32) + 0.5) * side - x, dz = ((int)key + 0.5) * side - z; return dx * dx + dz * dz; }
                kept.Sort((a, b) => a.Used != b.Used ? b.Used.CompareTo(a.Used) : Away(a.Key) != Away(b.Key) ? Away(a.Key).CompareTo(Away(b.Key)) : a.Key.CompareTo(b.Key));
                while (kept.Count > 0 && size > most)
                {
                    size -= kept[kept.Count - 1].Packed.Length + PieceHead;
                    kept.RemoveAt(kept.Count - 1);
                }
            }
            from.LeftOut = all.Count - kept.Count;
            kept.Sort((a, b) => a.Key.CompareTo(b.Key));
            var o = new List<byte>((int)Math.Max(64, size));
            Head(o, Newest, from.Land, from.Cell, kept.Count);
            foreach (Copy.Entry e in kept)
            {
                Number(o, Fold((int)(e.Key >> 32)));
                Number(o, Fold((int)e.Key));
                Number(o, (uint)e.Packed.Length);
                o.AddRange(e.Packed);
            }
            return o.ToArray();
        }

        private const int PieceHead = 13; // at most: two places and a length

        /// <summary>Gives back what was packed, for pieces that no wheel has pressed meanwhile, so that they need not be packed again.</summary>
        public void Give(Copy packed)
        {
            foreach (Copy.Entry e in packed.Entries)
                if (_pieces.TryGetValue(e.Key, out Piece p) && p.Packed == null && p.Changes == e.Changes) p.Packed = e.Packed;
            packed.Entries.Clear();
        }

        public static void Head(List<byte> o, byte version, int land, float cell, int count)
        {
            o.Add((byte)'R'); o.Add((byte)'U'); o.Add((byte)'T'); o.Add(version);
            Number(o, Fold(land));
            o.Add((byte)MathF.Round(cell * 1000f));
            Number(o, (uint)count);
        }

        public enum Found { Good, Damaged, Newer, OtherLand }

        /// <summary>Never throws, whatever the bytes are. Anything but Good leaves the store out; the caller decides what that means.</summary>
        public static Found Read(byte[] data, int land, int most, out RutStore store)
        {
            store = null;
            int at = 4;
            if (data == null || data.Length < 7 || data[0] != 'R' || data[1] != 'U' || data[2] != 'T' || data[3] < 1) return Found.Damaged;
            if (data[3] > Newest) return Found.Newer;
            if (!Take(data, ref at, out uint folded) || at >= data.Length) return Found.Damaged;
            // As whole numbers: Unity on a computer works out 50 x 0.001 more finely than 0.05 and finds them different.
            int cell = data[at++];
            if (cell != 50 || !Take(data, ref at, out uint count) || count > 100000) return Found.Damaged;
            if (Unfold(folded) != land) return Found.OtherLand;
            var made = new RutStore(land, 0.05f, most);
            var depth = new int[Side * Side];
            var passes = new int[Side * Side];
            long before = long.MinValue;
            for (uint n = 0; n < count; n++)
            {
                if (!Take(data, ref at, out uint fx) || !Take(data, ref at, out uint fz) || !Take(data, ref at, out uint length)) return Found.Damaged;
                if (length > data.Length - at) return Found.Damaged;
                int end = at + (int)length, start = at;
                long key = Key(Unfold(fx), Unfold(fz));
                if (key <= before) return Found.Damaged;
                before = key;
                if (!Unpack(data, ref at, end, depth, (int)(Deepest * 1000f))) return Found.Damaged;
                if (!Unpack(data, ref at, end, passes, 255)) return Found.Damaged;
                if (at != end) return Found.Damaged;
                var p = new Piece { Packed = new byte[length] }; // stays packed until a wheel comes near
                Array.Copy(data, start, p.Packed, 0, (int)length);
                made._pieces.Add(key, p);
            }
            if (at != data.Length) return Found.Damaged;
            store = made;
            return Found.Good;
        }

        // Each value is guessed from its three neighbours; only what the guess is off by is written, and rows of right guesses as one number.

        public static void Pack(List<byte> o, Func<int, int> value)
        {
            uint right = 0;
            for (int i = 0; i < Side * Side; i++)
            {
                int off = value(i) - Guess(value, i);
                if (off == 0) { right++; continue; }
                if (right > 0) { o.Add(0); Number(o, right); right = 0; }
                Number(o, Fold(off));
            }
            if (right > 0) { o.Add(0); Number(o, right); }
        }

        private static bool Unpack(byte[] data, ref int at, int end, int[] into, int most)
        {
            Func<int, int> value = i => into[i];
            uint right = 0;
            for (int i = 0; i < into.Length; i++)
            {
                int off = 0;
                if (right > 0) right--;
                else
                {
                    if (!Take(data, ref at, out uint n) || at > end) return false;
                    if (n != 0) off = Unfold(n);
                    else { if (!Take(data, ref at, out right) || at > end || right == 0 || right > into.Length - i) return false; right--; }
                }
                long v = (long)Guess(value, i) + off;
                if (v < 0 || v > most) return false;
                into[i] = (int)v;
            }
            return right == 0;
        }

        private static int Guess(Func<int, int> value, int i)
        {
            int x = i & 31;
            if (i == 0) return 0;
            if (i < Side) return value(i - 1);
            if (x == 0) return value(i - Side);
            return Guess(value(i - 1), value(i - Side), value(i - Side - 1));
        }

        /// <summary>From the neighbours at the left, below, and below at the left: along an edge the one that goes with it, else as steep as there.</summary>
        internal static int Guess(int left, int under, int across) =>
            across >= Math.Max(left, under) ? Math.Min(left, under) : across <= Math.Min(left, under) ? Math.Max(left, under) : left + under - across;

        internal static uint Fold(int v) => (uint)((v << 1) ^ (v >> 31));
        internal static int Unfold(uint v) => (int)(v >> 1) ^ -(int)(v & 1);

        public static void Number(List<byte> o, uint v)
        {
            while (v >= 128) { o.Add((byte)(v | 128)); v >>= 7; }
            o.Add((byte)v);
        }

        internal static bool Take(byte[] data, ref int at, out uint v)
        {
            v = 0;
            for (int shift = 0; shift < 35; shift += 7)
            {
                if (at >= data.Length) return false;
                byte b = data[at++];
                if (shift == 28 && b > 15) return false;
                v |= (uint)(b & 127) << shift;
                if (b < 128) return true;
            }
            return false;
        }
    }
}
