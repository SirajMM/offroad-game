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
            /// <summary>No part of it is further from its place than this, m, at size 1.</summary>
            public float High = 0.9f;
            /// <summary>Tall and dense enough to hide something behind it.</summary>
            public bool Hides;

            internal int Level(float away) => Hidden || away > End ? 3 : away > Last ? 2 : away > Swap ? 1 : 0;
            internal Mesh Of(int level) => level == 0 ? Near : level == 1 ? Far : Plainest;
        }

        /// <summary>Fills the square whose lowest corner is at x, z.</summary>
        public delegate void Rule(float x, float z, List<(int Kind, Piece Piece)> found);

        private class Square
        {
            public Piece[] Pieces = Array.Empty<Piece>(); // may be longer than Count
            public int Count;
            public int[] Starts; // per kind, and the end
            public float Low, Top; // lowest place, and highest point of anything that stands here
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
        private struct Seen { public Square Square; public float Near, Far, Beyond; }
        private readonly List<Seen> _seen = new List<Seen>();
        private readonly float[] _low;
        private readonly int _half, _wide;
        private readonly Piece[] _all = new Piece[Most];
        private readonly GraphicsBuffer _buffer, _orders;
        private readonly GraphicsBuffer.IndirectDrawIndexedArgs[] _order;
        private readonly MaterialPropertyBlock[] _blocks;
        private int _filled, _last = -1, _lastHidden;
        private float _lastWide;
        private Vector3 _lastEye, _lastWay, _lastUp;

        /// <summary>For the test only: leaves nothing out, so that it can be seen whether something was missing.</summary>
        public static bool Everything;
        private bool _lastEverything;
        private Vector3 _shapesFrom;
        /// <summary>How long choosing took the last time, ms, and how often it was done.</summary>
        public double Took { get; private set; }
        public int Times { get; private set; }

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
            _half = r;
            _wide = r * 2 + 1;
            _low = new float[_wide * _wide];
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
            Transform t = view.transform;
            Vector3 eye = t.position;
            var here = new Vector2Int(Mathf.FloorToInt(eye.x / Side), Mathf.FloorToInt(eye.z / Side));
            Fill(here, time);
            int hidden = 0;
            foreach (Kind k in _kinds) hidden = unchecked(hidden * 2 + (k.Hidden ? 1 : 0));
            // What is chosen holds a little beyond the picture, so it is chosen again only after the camera has moved.
            float wide = view.projectionMatrix.m00;
            if (Everything != _lastEverything || _filled != _last || hidden != _lastHidden || wide != _lastWide || (eye - _lastEye).sqrMagnitude > Move * Move || Vector3.Dot(t.forward, _lastWay) < TurnCos || Vector3.Dot(t.up, _lastUp) < TurnCos)
            {
                (_last, _lastHidden, _lastWide, _lastEye, _lastWay, _lastUp) = (_filled, hidden, wide, eye, t.forward, t.up);
                _lastEverything = Everything;
                double before = Time.realtimeSinceStartupAsDouble;
                // With everything drawn, shapes are still those chosen last: the test asks what is missing, not where a shape changes.
                if (!Everything) _shapesFrom = eye;
                Choose(view, here, _shapesFrom);
                Gather(_shapesFrom);
                Took = (Time.realtimeSinceStartupAsDouble - before) * 1000.0;
                Times++;
            }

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

        // How far the camera may go and turn before things are chosen again, and how far beyond the picture they are kept for it.
        private const float Move = 0.25f, TurnCos = 0.99966f, Beyond = 0.30f, BeyondFar = 0.03f; // 1.5 degrees

        /// <summary>The squares that can be seen, from near to far: inside the picture and not behind a hill.</summary>
        private void Choose(Camera view, Vector2Int here, Vector3 eye)
        {
            GeometryUtility.CalculateFrustumPlanes(view, _planes);
            _seen.Clear();
            for (int z = 0; z < _wide; z++)
            for (int x = 0; x < _wide; x++)
                _low[z * _wide + x] = _squares.TryGetValue(new Vector2Int(here.x + x - _half, here.y + z - _half), out Square s) && s.Count >= 12 ? s.Low - 0.45f : float.MinValue;
            foreach (Vector2Int step in _ring)
            {
                if (!_squares.TryGetValue(here + step, out Square s) || s.Count == 0) continue;
                float x = (here.x + step.x) * Side, z = (here.y + step.y) * Side;
                var box = new Bounds(new Vector3(x + Side * 0.5f, (s.Low + s.Top) * 0.5f, z + Side * 0.5f), new Vector3(Side + 0.6f, s.Top - s.Low + 0.4f, Side + 0.6f));
                float near = Mathf.Sqrt(box.SqrDistance(eye));
                if (near > _reach) continue;
                float beyond = Beyond + near * BeyondFar;
                var wider = new Bounds(box.center, box.size + Vector3.one * (2f * beyond));
                if (!Everything && (!GeometryUtility.TestPlanesAABB(_planes, wider) || Behind(eye, here, step, x, z, s.Top, near))) continue;
                Vector3 e = box.extents, d = box.center - eye;
                float far = new Vector3(Mathf.Abs(d.x) + e.x, Mathf.Abs(d.y) + e.y, Mathf.Abs(d.z) + e.z).magnitude;
                _seen.Add(new Seen { Square = s, Near = near, Far = far, Beyond = beyond });
            }
        }

        /// <summary>Whether the ground between hides all of a square: looked at along three lines to its top, against the lowest place of each square on the way.</summary>
        private bool Behind(Vector3 eye, Vector2Int here, Vector2Int step, float x, float z, float top, float near)
        {
            if (near < 9f) return false;
            var middle = new Vector2(x + Side * 0.5f, z + Side * 0.5f);
            Vector2 way = middle - new Vector2(eye.x, eye.z);
            float length = way.magnitude;
            Vector2 across = new Vector2(-way.y, way.x) / length;
            for (int ray = -1; ray <= 1; ray++)
            {
                Vector2 to = middle + across * (ray * 3.1f) - new Vector2(eye.x, eye.z);
                bool hidden = false;
                // The lines rise with the eye held a little higher than it is: it may move before this is looked at again.
                for (float at = 5f; at < length - 4f && !hidden; at += 2f)
                {
                    float part = at / length;
                    int cx = Mathf.FloorToInt((eye.x + to.x * part) / Side) - here.x + _half, cz = Mathf.FloorToInt((eye.z + to.y * part) / Side) - here.y + _half;
                    hidden = cx >= 0 && cz >= 0 && cx < _wide && cz < _wide && _low[cz * _wide + cx] > Mathf.Lerp(eye.y + 0.3f, top, part);
                }
                if (!hidden) return false;
            }
            return true;
        }

        /// <summary>Adds what hides something round a place, as far as the squares there are filled.</summary>
        internal void Near(Vector3 place, float reach, List<Crown> into)
        {
            for (int k = 0; k < _kinds.Length; k++)
            {
                Kind kind = _kinds[k];
                if (!kind.Hides || kind.Hidden) continue;
                Bounds shape = kind.Near.bounds;
                float wide = Mathf.Min(shape.extents.x, shape.extents.z), low = Mathf.Max(0f, shape.min.y);
                for (int z = Mathf.FloorToInt((place.z - reach) / Side); z <= Mathf.FloorToInt((place.z + reach) / Side); z++)
                for (int x = Mathf.FloorToInt((place.x - reach) / Side); x <= Mathf.FloorToInt((place.x + reach) / Side); x++)
                {
                    if (!_squares.TryGetValue(new Vector2Int(x, z), out Square s) || s.Starts == null) continue;
                    for (int n = s.Starts[k]; n < s.Starts[k + 1]; n++)
                    {
                        Piece p = s.Pieces[n];
                        if (Crown.Close(p.At, place, reach)) into.Add(new Crown { Foot = p.At, Radius = wide * p.Size, Low = low * p.Size, High = shape.max.y * p.Size });
                    }
                }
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
                // Mud under the wheels fills the same squares again and again; those keep their list, with a little room to grow.
                if (s.Pieces.Length < _found.Count) s.Pieces = new Piece[s.Count == 0 ? _found.Count : _found.Count + _found.Count / 4];
                s.Count = _found.Count;
                s.Low = float.MaxValue;
                s.Top = float.MinValue;
                foreach ((int kind, Piece p) in _found) { s.Starts[kind + 1]++; s.Low = Mathf.Min(s.Low, p.At.y); s.Top = Mathf.Max(s.Top, p.At.y + _kinds[kind].High * Mathf.Max(1f, p.Size)); }
                for (int k = 0; k < _kinds.Length; k++) s.Starts[k + 1] += s.Starts[k];
                int at0 = 0;
                for (int k = 0; k < _kinds.Length; k++) foreach ((int kind, Piece p) in _found) if (kind == k) s.Pieces[at0++] = p;
            }
            if (_squares.Count < _ring.Count * 2) return;
            _gone.Clear();
            foreach (KeyValuePair<Vector2Int, Square> s in _squares) if ((s.Key - here).magnitude * Side > _reach + 3f * Side) _gone.Add(s.Key);
            foreach (Vector2Int at in _gone) _squares.Remove(at);
        }

        private void Gather(Vector3 eye)
        {
            int count = 0;
            Triangles = 0;
            for (int i = 0; i < _order.Length; i++)
            {
                int first = count, k = i / Levels, level = i % Levels;
                Kind kind = _kinds[k];
                Mesh mesh = kind.Of(level);
                if (mesh == null || kind.Hidden) { _order[i] = default; continue; }
                foreach (Seen seen in _seen)
                {
                    Square s = seen.Square;
                    int from = s.Starts[k], to = Mathf.Min(s.Starts[k + 1], from + Most - count);
                    if (from >= to || kind.Level(seen.Near) > level || kind.Level(seen.Far) < level) continue;
                    if (seen.Near > 14f && seen.Far < kind.End * 0.72f && kind.Level(seen.Near) == kind.Level(seen.Far))
                    {
                        Array.Copy(s.Pieces, from, _all, count, to - from);
                        count += to - from;
                        continue;
                    }
                    for (int n = from; n < to; n++)
                    {
                        ref Piece p = ref s.Pieces[n];
                        float away = (p.At - eye).magnitude;
                        if (kind.Level(away) != level) continue;
                        // The shader lets them shrink away one after the other; those that are gone need not be drawn.
                        float own = p.Look * 7.31f;
                        if (!Everything && away - Beyond > kind.End * (0.72f + 0.28f * (own - Mathf.Floor(own)))) continue;
                        if (!Everything && seen.Near <= 14f && Outside(p.At, kind.High * Mathf.Max(1f, p.Size) + seen.Beyond)) continue;
                        _all[count++] = p;
                    }
                }
                _blocks[i].SetFloat(FirstId, first);
                _order[i] = new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = mesh.GetIndexCount(0), instanceCount = (uint)(count - first) };
                Triangles += (count - first) * (long)mesh.GetIndexCount(0) / 3;
            }
            Drawn = count;
            _buffer.SetData(_all, 0, 0, count);
            _orders.SetData(_order);
        }

        private bool Outside(Vector3 at, float radius)
        {
            for (int i = 0; i < 4; i++) if (_planes[i].GetDistanceToPoint(at) < -radius) return true; // the sides of the picture
            return false;
        }

        /// <summary>Pieces and triangles of each kind for each step of detail, as drawn last.</summary>
        public string Tell()
        {
            var t = new System.Text.StringBuilder();
            for (int i = 0; i < _order.Length; i++)
                if (_order[i].instanceCount > 0) t.Append($" {_kinds[i / Levels].Near.name}{i / Levels}/{i % Levels}: {_order[i].instanceCount} x {_order[i].indexCountPerInstance / 3} = {_order[i].instanceCount * _order[i].indexCountPerInstance / 3000}k ({_kinds[i / Levels].Of(i % Levels).vertexCount} corners);");
            return t.ToString();
        }

        public void Dispose()
        {
            _buffer.Dispose();
            _orders.Dispose();
        }
    }
}
