using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.Trial
{
    /// <summary>One small thing on the ground, as the shader reads it (32 bytes).</summary>
    public struct Piece
    {
        public Vector3 At;
        public float Size;
        /// <summary>Turn round the upright, radians.</summary>
        public float Turn;
        /// <summary>x and z of the direction that is up for it.</summary>
        public float LeanX, LeanZ;
        /// <summary>Whole part: how dry, 0 to 15, and 16 times how deep in the shade of trees, 0 to 15; rest: tone.</summary>
        public float Look;

        public static float Looks(float dry, float shade, float tone) => Mathf.Floor(Mathf.Clamp01(dry) * 15.99f) + 16f * Mathf.Floor(Mathf.Clamp01(shade) * 15.99f) + Mathf.Clamp01(tone) * 0.98f;
    }

    /// <summary>
    /// Thousands of small things round the camera without an object for each. The ground is cut into squares; a square is filled once by a rule
    /// that depends on its place only, so it looks the same whenever one comes back. What can be seen goes into one buffer, and only when that
    /// changes. Each kind is one drawing order (Graphics.RenderMeshIndirect).
    /// </summary>
    public class Scatter : IDisposable
    {
        public class Kind
        {
            public Mesh Near, Far;
            public Material Material;
            /// <summary>Gone at this distance; from <see cref="Swap"/> on the plain shape is drawn.</summary>
            public float End, Swap;
            /// <summary>For kinds that cover much ground: a third and plainest shape from <see cref="Last"/> on. Can be missing.</summary>
            public Mesh Plainest;
            public float Last = float.MaxValue;
            public bool Hidden;

            internal int Level(float away) => Hidden || away > End ? 3 : away > Last ? 2 : away > Swap ? 1 : 0;
            internal Mesh Of(int level) => level == 0 ? Near : level == 1 ? Far : Plainest;
        }

        /// <summary>Fills the square whose lowest corner is at x, z.</summary>
        public delegate void Rule(float x, float z, List<(int Kind, Piece Piece)> found);

        private class Square
        {
            public Piece[] Pieces = Array.Empty<Piece>();
            public int[] Starts; // per kind, and the end
            public float Low, High;
            public bool Old;
        }

        public const float Side = 4f;
        private const int Levels = 3;
        private const int Most = 24000;
        private static readonly int PiecesId = Shader.PropertyToID("_Pieces"), FirstId = Shader.PropertyToID("_First"), EndId = Shader.PropertyToID("_End");

        private readonly Kind[] _kinds;
        private readonly Rule _rule;
        private readonly float _reach;
        private readonly List<Vector2Int> _ring = new List<Vector2Int>();
        private readonly Dictionary<Vector2Int, Square> _squares = new Dictionary<Vector2Int, Square>();
        private readonly List<Vector2Int> _gone = new List<Vector2Int>();
        private readonly List<(int Kind, Piece Piece)> _found = new List<(int, Piece)>(1024);
        private readonly Plane[] _planes = new Plane[6];
        private readonly List<(Square Square, float Away)> _seen = new List<(Square, float)>();
        private readonly Piece[] _all = new Piece[Most];
        private readonly GraphicsBuffer _buffer, _orders;
        private readonly GraphicsBuffer.IndirectDrawIndexedArgs[] _order;
        private readonly MaterialPropertyBlock[] _blocks;
        private long _last;
        private int _filled;

        public bool Ready { get; private set; }
        public int Drawn { get; private set; }
        public long Triangles { get; private set; }
        /// <summary>Drawing orders given for the last picture.</summary>
        public int Orders { get; private set; }

        /// <summary>Whether this graphics chip can read a buffer while it places corners. Some with OpenGL ES cannot.</summary>
        public static bool Possible => SystemInfo.supportsComputeShaders && SystemInfo.maxComputeBufferInputsVertex > 0;

        public Scatter(Kind[] kinds, Rule rule)
        {
            _kinds = kinds;
            _rule = rule;
            foreach (Kind k in kinds) _reach = Mathf.Max(_reach, k.End);
            int r = Mathf.CeilToInt(_reach / Side) + 1;
            for (int z = -r; z <= r; z++) for (int x = -r; x <= r; x++) if (new Vector2(x, z).magnitude * Side < _reach + Side) _ring.Add(new Vector2Int(x, z));
            _ring.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Most, 32);
            _order = new GraphicsBuffer.IndirectDrawIndexedArgs[kinds.Length * Levels];
            _orders = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, _order.Length, GraphicsBuffer.IndirectDrawIndexedArgs.size);
            _blocks = new MaterialPropertyBlock[_order.Length];
            for (int i = 0; i < _order.Length; i++)
            {
                _blocks[i] = new MaterialPropertyBlock();
                _blocks[i].SetBuffer(PiecesId, _buffer);
                _blocks[i].SetFloat(EndId, kinds[i / Levels].End);
            }
        }

        /// <summary>Lets the squares that touch this area be filled again, one by one; until then the old ones stay.</summary>
        public void Renew(Bounds area)
        {
            for (int z = Mathf.FloorToInt(area.min.z / Side); z <= Mathf.FloorToInt(area.max.z / Side); z++)
            for (int x = Mathf.FloorToInt(area.min.x / Side); x <= Mathf.FloorToInt(area.max.x / Side); x++)
                if (_squares.TryGetValue(new Vector2Int(x, z), out Square s)) s.Old = true;
        }

        /// <param name="time">Most time for filling squares in this picture, s.</param>
        public void Draw(Camera view, float time)
        {
            Vector3 eye = view.transform.position;
            var here = new Vector2Int(Mathf.FloorToInt(eye.x / Side), Mathf.FloorToInt(eye.z / Side));
            Fill(here, time);
            GeometryUtility.CalculateFrustumPlanes(view, _planes);
            _seen.Clear();
            long now = _filled;
            foreach (Vector2Int step in _ring)
            {
                if (!_squares.TryGetValue(here + step, out Square s) || s.Pieces.Length == 0) continue;
                var middle = new Vector3((here.x + step.x + 0.5f) * Side, (s.Low + s.High) * 0.5f, (here.y + step.y + 0.5f) * Side);
                var box = new Bounds(middle, new Vector3(Side + 0.6f, s.High - s.Low + 1.4f, Side + 0.6f));
                if (!GeometryUtility.TestPlanesAABB(_planes, box)) continue;
                float away = Mathf.Sqrt(box.SqrDistance(eye));
                if (away > _reach) continue;
                _seen.Add((s, away));
                int level = 0;
                foreach (Kind k in _kinds) level = unchecked(level * 5 + k.Level(away));
                now = unchecked(now * 1000003 + s.GetHashCode() * 31 + level);
            }
            if (now != _last) { _last = now; Gather(); }

            Orders = 0;
            var bounds = new Bounds(eye, Vector3.one * (_reach * 2f + 60f));
            for (int i = 0; i < _order.Length; i++)
            {
                Kind k = _kinds[i / Levels];
                if (_order[i].instanceCount == 0) continue;
                var how = new RenderParams(k.Material) { worldBounds = bounds, matProps = _blocks[i], shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, camera = view };
                Graphics.RenderMeshIndirect(how, k.Of(i % Levels), _orders, 1, i);
                Orders++;
            }
        }

        private void Fill(Vector2Int here, float time)
        {
            float until = Time.realtimeSinceStartup + time;
            Ready = true;
            foreach (Vector2Int step in _ring)
            {
                Vector2Int at = here + step;
                if (_squares.TryGetValue(at, out Square s) && !s.Old) continue;
                if (Time.realtimeSinceStartup > until) { Ready = false; break; }
                s ??= _squares[at] = new Square();
                s.Old = false;
                _found.Clear();
                _rule(at.x * Side, at.y * Side, _found);
                _filled++;
                s.Starts ??= new int[_kinds.Length + 1];
                Array.Clear(s.Starts, 0, s.Starts.Length);
                s.Pieces = new Piece[_found.Count];
                s.Low = float.MaxValue;
                s.High = float.MinValue;
                foreach ((int kind, Piece p) in _found) { s.Starts[kind + 1]++; s.Low = Mathf.Min(s.Low, p.At.y); s.High = Mathf.Max(s.High, p.At.y); }
                for (int k = 0; k < _kinds.Length; k++) s.Starts[k + 1] += s.Starts[k];
                int at0 = 0;
                for (int k = 0; k < _kinds.Length; k++) foreach ((int kind, Piece p) in _found) if (kind == k) s.Pieces[at0++] = p;
            }
            if (_squares.Count < _ring.Count * 2) return;
            _gone.Clear();
            foreach (KeyValuePair<Vector2Int, Square> s in _squares) if ((s.Key - here).magnitude * Side > _reach + 3f * Side) _gone.Add(s.Key);
            foreach (Vector2Int at in _gone) _squares.Remove(at);
        }

        private void Gather()
        {
            int count = 0;
            Triangles = 0;
            for (int i = 0; i < _order.Length; i++)
            {
                int first = count, k = i / Levels;
                Kind kind = _kinds[k];
                foreach ((Square s, float away) in _seen)
                {
                    if (kind.Level(away) != i % Levels) continue;
                    int n = Mathf.Min(s.Starts[k + 1] - s.Starts[k], Most - count);
                    Array.Copy(s.Pieces, s.Starts[k], _all, count, n);
                    count += n;
                }
                Mesh mesh = kind.Of(i % Levels);
                if (mesh == null) { _order[i] = default; continue; }
                _blocks[i].SetFloat(FirstId, first);
                _order[i] = new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = mesh.GetIndexCount(0), instanceCount = (uint)(count - first) };
                Triangles += (count - first) * (long)mesh.GetIndexCount(0) / 3;
            }
            Drawn = count;
            _buffer.SetData(_all, 0, 0, count);
            _orders.SetData(_order);
        }

        public void Dispose()
        {
            _buffer.Dispose();
            _orders.Dispose();
        }
    }
}
