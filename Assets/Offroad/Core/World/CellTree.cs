using System;
using System.Collections.Generic;

namespace Offroad.Core
{
    /// <summary>One square of a large map. On level 0 it is smallest and finest; each level up it is twice as wide.</summary>
    public readonly struct CellId : IEquatable<CellId>
    {
        public readonly int Level, X, Z;

        public CellId(int level, int x, int z) { Level = level; X = x; Z = z; }

        /// <summary>One lies inside the other, or they are the same.</summary>
        public bool Overlaps(CellId other)
        {
            int up = other.Level - Level;
            return up >= 0 ? X >> up == other.X && Z >> up == other.Z : other.X >> -up == X && other.Z >> -up == Z;
        }

        public bool Equals(CellId o) => Level == o.Level && X == o.X && Z == o.Z;
        public override bool Equals(object o) => o is CellId id && Equals(id);
        public override int GetHashCode() => unchecked((Level * 397 ^ X) * 7919 ^ Z);
        public override string ToString() => $"{Level}:{X},{Z}";
    }

    /// <summary>
    /// On trial: which squares of a large map are wanted around a place: small fine ones near it, larger coarser ones further away. Together they
    /// always cover the whole map once. docs/plans/large-map.md.
    /// </summary>
    public class CellTree
    {
        /// <summary>A square is cut into four when it is nearer than this many times its width, and put together again a little further away.</summary>
        public const float Near = 1.5f, Slack = 1.2f;
        /// <summary>Round a place that is held everything is on level 0 this far, m. Enough for the longest thing that stands there, and what it rolls until the next choice.</summary>
        public const float HeldWithin = 24f;

        public readonly float MinX, MinZ, Smallest;
        public readonly int Levels;
        private readonly HashSet<CellId> _open = new HashSet<CellId>();

        /// <param name="smallest">Width of the finest square, m. The map is as wide as the coarsest one, smallest times 2 to the power of (levels - 1).</param>
        public CellTree(float minX, float minZ, float smallest, int levels)
        {
            if (!(smallest > 0f) || levels < 1 || levels > 16) throw new ArgumentOutOfRangeException(nameof(levels));
            MinX = minX; MinZ = minZ; Smallest = smallest; Levels = levels;
        }

        public float Width => Size(Levels - 1);
        public float Size(int level) => Smallest * (1 << level);
        /// <summary>Within this distance everything is on level 0, whatever was wanted before, m.</summary>
        public float FineWithin => Levels == 1 ? float.MaxValue : Size(1) * Near;

        public (float X, float Z) Corner(CellId id) => (MinX + id.X * Size(id.Level), MinZ + id.Z * Size(id.Level));

        /// <summary>The finest square at a place; beside the map the nearest one.</summary>
        public CellId At(float x, float z)
        {
            int count = 1 << (Levels - 1);
            return new CellId(0, Index(x - MinX, count), Index(z - MinZ, count));
        }

        private int Index(float away, int count) => away > 0f ? Math.Min((int)(away / Smallest), count - 1) : 0; // also when it is not a number

        /// <summary>From a place to the nearest point of a square, m; 0 inside.</summary>
        public float Distance(CellId id, float x, float z)
        {
            (float cx, float cz) = Corner(id);
            float size = Size(id.Level), dx = MathF.Max(MathF.Max(cx - x, x - cx - size), 0f), dz = MathF.Max(MathF.Max(cz - z, z - cz - size), 0f);
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>The squares wanted now. Remembers what was cut before, so that driving to and fro over a border changes nothing.</summary>
        /// <param name="held">Other places where something stands or rolls that needs the finest ground, or null. A little ground each, not the view all round.</param>
        public void Choose(float x, float z, List<CellId> wanted, List<(float X, float Z)> held = null)
        {
            wanted.Clear();
            Visit(new CellId(Levels - 1, 0, 0), x, z, wanted, held);
        }

        /// <summary>From the nearest of all these places to a square, m.</summary>
        public float Distance(CellId id, float x, float z, List<(float X, float Z)> held)
        {
            float least = Distance(id, x, z);
            if (held != null) for (int i = 0; i < held.Count; i++) least = MathF.Min(least, Distance(id, held[i].X, held[i].Z));
            return least;
        }

        private bool Cut(CellId id, float x, float z, List<(float X, float Z)> held)
        {
            float slack = _open.Contains(id) ? Slack : 1f;
            if (Distance(id, x, z) < Size(id.Level) * Near * slack) return true;
            if (held != null) for (int i = 0; i < held.Count; i++) if (Distance(id, held[i].X, held[i].Z) < HeldWithin * slack) return true;
            return false;
        }

        private void Visit(CellId id, float x, float z, List<CellId> wanted, List<(float X, float Z)> held)
        {
            if (id.Level == 0 || !Cut(id, x, z, held))
            {
                Close(id);
                wanted.Add(id);
                return;
            }
            _open.Add(id);
            for (int i = 0; i < 4; i++) Visit(new CellId(id.Level - 1, id.X * 2 + (i & 1), id.Z * 2 + (i >> 1)), x, z, wanted, held);
        }

        private void Close(CellId id)
        {
            if (!_open.Remove(id)) return;
            for (int i = 0; i < 4; i++) Close(new CellId(id.Level - 1, id.X * 2 + (i & 1), id.Z * 2 + (i >> 1)));
        }
    }
}
