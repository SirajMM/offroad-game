using System;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Offroad.Trial
{
    /// <summary>
    /// Shows a spruce of several kinds in the place of every fir of the land. The bodies that the truck and the winch touch stay as they are. Near trees
    /// are fine, further ones plain, and from about 70 m on a tree is one picture of itself from the side that is seen. All trees of a kind and step are
    /// one drawing order (Graphics.RenderMeshIndirect).
    /// </summary>
    public class Grove : IDisposable
    {
        private const int Sides = 8, CellWide = 128, CellHigh = 256, Rows = 5;
        /// <summary>
        /// Distances at size 1. From <see cref="Bends"/> on the fine shape bends into the plain one, and at <see cref="NearGone"/>, where both are the
        /// same, they change places. The picture of a far tree takes over from the plain one from the top down, over 6 m, with dots only in a narrow band.
        /// </summary>
        private const float Bends = 14f, NearGone = 21f, NearEnds = NearGone - 0.05f, PlainEnds = 41f, PlainGone = 47f;
        private static readonly int PiecesId = Shader.PropertyToID("_Pieces"), FirstId = Shader.PropertyToID("_First"), StepsId = Shader.PropertyToID("_Steps"), BendsId = Shader.PropertyToID("_Bends"), OutlineId = Shader.PropertyToID("_Outline");

        private struct Order { public Mesh Mesh; public Material Material; public ShadowCastingMode Shadow; }

        private readonly TreeShapes.Kind[] _kinds;
        private readonly Piece[] _trees;
        private readonly int[] _kind;
        private readonly float[] _reach, _height;
        private readonly List<int>[] _lists; // for each kind near, plain, shadow; then all far ones
        private readonly List<Order> _orders = new List<Order>();
        private readonly List<int> _listOf = new List<int>();
        private readonly GraphicsBuffer _buffer, _args;
        private readonly GraphicsBuffer.IndirectDrawIndexedArgs[] _arg;
        private readonly MaterialPropertyBlock[] _blocks;
        private readonly Piece[] _all;
        private readonly Plane[] _planes = new Plane[6];
        private readonly Material _needles, _wood, _far, _bakeNeedles, _bakeWood;
        private readonly RenderTexture _sides;
        private readonly Mesh _quad;
        private readonly int _own; // trees of the land; those after them are only a picture
        private readonly float[] _falls; // how far the light comes down from the top of each tree to the lowest ground that its shadow reaches
        private readonly Land _land;
        private Vector3 _sun; // the way of the light while it comes down by 1 m
        private Vector3 _eye, _sortedFrom = Vector3.positiveInfinity;
        private readonly int[] _order; // all trees from near to far, so that near ones hide far ones before these are painted
        private readonly float[] _away;
        private readonly float[] _outline, _full;
        private bool _lastWhole, _lastAny;
        private float _lastNarrower = 1f;
        private int _broken;

        /// <summary>For the test only: far trees on their whole sheet, and trees in no order, as before. The picture must be the same.</summary>
        public static bool Whole, AnyOrder;
        /// <summary>For the test only: less than 1 makes the sheets too narrow, which it has to notice.</summary>
        public static float Narrower = 1f;
        /// <summary>How much of its sheet a far tree needs, on average of the kinds.</summary>
        public float Needed { get; private set; }
        private long _last = -1;
        private float _low = float.MaxValue, _high = float.MinValue;

        public int Drawn { get; private set; }
        public long Triangles { get; private set; }
        public int Orders { get; private set; }
        public string Told { get; }

        /// <param name="firs">The firs of the land; only read.</param>
        /// <param name="more">Trees that are only a picture.</param>
        public Grove(List<LODGroup> firs, List<Stands.Tree> more, Land land, TrackLook look, Func<string, Material> make)
        {
            _kinds = TreeShapes.All();
            int all = firs.Count + more.Count;
            _own = firs.Count;
            _trees = new Piece[all];
            _kind = new int[all];
            _reach = new float[all];
            _height = new float[all];
            _order = new int[all];
            _away = new float[all];
            for (int i = 0; i < all; i++) _order[i] = i;
            var each = new int[_kinds.Length];
            for (int i = 0; i < firs.Count; i++)
            {
                Transform t = firs[i].transform;
                Vector3 at = t.position, up = t.up, ahead = t.forward;
                unchecked
                {
                    uint h = (uint)(Mathf.RoundToInt(at.x * 100f) * 374761393 + Mathf.RoundToInt(at.z * 100f) * 668265263);
                    h = (h ^ (h >> 13)) * 1274126177u;
                    h ^= h >> 16;
                    float pick = (h & 1023u) / 1024f, tone = ((h >> 10) & 1023u) / 1024f;
                    bool field = at.x > land.FlatMinX && at.x < land.FlatMaxX && at.z > land.FlatMinZ && at.z < land.FlatMaxZ;
                    // In the open a spruce keeps its boughs down to the ground; among others it grows tall. Dead ones stand in the forest only.
                    _kind[i] = field ? (pick < 0.7f ? 0 : 3) : pick < 0.24f ? 0 : pick < 0.54f ? 1 : pick < 0.76f ? 2 : pick < 0.93f ? 3 : 4;
                    _trees[i] = new Piece { At = at, Size = t.localScale.x, Turn = Mathf.Atan2(ahead.x, ahead.z), LeanX = up.x, LeanZ = up.z, Look = _kind[i] + tone * 0.98f };
                }
            }
            for (int i = firs.Count; i < all; i++)
            {
                Stands.Tree t = more[i - firs.Count];
                _kind[i] = t.Kind;
                _trees[i] = new Piece { At = t.At, Size = t.Size, Turn = t.Turn, LeanX = 0.05f * Mathf.Sin(t.Tone * 40f), LeanZ = 0.05f * Mathf.Cos(t.Tone * 40f), Look = t.Kind + t.Tone * 0.98f };
            }
            for (int i = 0; i < all; i++)
            {
                TreeShapes.Kind kind = _kinds[_kind[i]];
                each[_kind[i]]++;
                _reach[i] = kind.Reach * _trees[i].Size;
                _height[i] = (kind.Height + 0.5f) * _trees[i].Size;
                _low = Mathf.Min(_low, _trees[i].At.y);
                _high = Mathf.Max(_high, _trees[i].At.y + _height[i]);
            }

            _falls = new float[all];
            _land = land;
            LightMoved();

            _needles = make("TrialTree");
            _wood = make("TrialTree");
            _far = make("TrialTree");
            _needles.SetTexture("_BaseMap", TrialParts.Find<Texture2D>("Spruce bough")); // tools/draw_bough.py
            _needles.SetColor("_BaseColor", look.bough.GetColor("_BaseColor"));
            _needles.SetFloat("_Cutoff", look.bough.GetFloat("_Cutoff"));
            _wood.EnableKeyword("_WOOD");
            _wood.SetTexture("_BaseMap", look.trunk.GetTexture("_BaseMap"));
            _wood.SetTexture("_BumpMap", look.trunk.GetTexture("_BumpMap"));
            _wood.SetColor("_BaseColor", look.trunk.GetColor("_BaseColor"));
            _far.EnableKeyword("_FAR");
            _far.SetFloat("_Cutoff", 0.45f);
            _bakeNeedles = make("TrialBake");
            _bakeWood = make("TrialBake");
            foreach ((Material from, Material to) in new[] { (_needles, _bakeNeedles), (_wood, _bakeWood) })
            {
                to.SetTexture("_BaseMap", from.GetTexture("_BaseMap"));
                to.SetColor("_BaseColor", from.GetColor("_BaseColor"));
                to.SetFloat("_Cutoff", _needles.GetFloat("_Cutoff"));
            }
            _bakeWood.SetFloat("_Wood", 1f);
            _sides = new RenderTexture(Sides * CellWide, _kinds.Length * CellHigh, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Trees from their sides", useMipMap = true, autoGenerateMips = false, anisoLevel = 1 };
            var sizes = new Vector4[8];
            for (int k = 0; k < _kinds.Length; k++) sizes[k] = Size(_kinds[k]);
            _far.SetVectorArray("_Sizes", sizes);
            _far.SetTexture("_BaseMap", _sides);
            _quad = Sheet();
            _outline = new float[8 * Rows];
            _full = new float[8 * Rows];
            for (int i = 0; i < _full.Length; i++) _full[i] = 1f;
            for (int k = 0; k < _kinds.Length; k++) Needed += Outline(k) / _kinds.Length;
            _far.SetFloatArray(OutlineId, _outline);
            Bake();

            _lists = new List<int>[_kinds.Length * 3 + 1];
            for (int i = 0; i < _lists.Length; i++) _lists[i] = new List<int>(all);
            void Add(int list, Mesh mesh, Material material, ShadowCastingMode shadow) { if (mesh == null) return; _orders.Add(new Order { Mesh = mesh, Material = material, Shadow = shadow }); _listOf.Add(list); }
            for (int k = 0; k < _kinds.Length; k++)
            {
                TreeShapes.Kind kind = _kinds[k];
                Add(k * 3, kind.Wood, _wood, ShadowCastingMode.Off);
                Add(k * 3, kind.Needles, _needles, ShadowCastingMode.Off);
                Add(k * 3 + 1, kind.PlainWood, _wood, ShadowCastingMode.Off);
                Add(k * 3 + 1, kind.PlainNeedles, _needles, ShadowCastingMode.Off);
                Add(k * 3 + 2, kind.PlainWood, _wood, ShadowCastingMode.ShadowsOnly);
                Add(k * 3 + 2, kind.PlainNeedles, _needles, ShadowCastingMode.ShadowsOnly);
            }
            Add(_kinds.Length * 3, _quad, _far, ShadowCastingMode.Off);
            _all = new Piece[all * 4]; // a tree that melts from one step into the next is in both, and in the shadows
            _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Max(1, _all.Length), 32);
            _arg = new GraphicsBuffer.IndirectDrawIndexedArgs[_orders.Count];
            _args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, _arg.Length, GraphicsBuffer.IndirectDrawIndexedArgs.size);
            _blocks = new MaterialPropertyBlock[_orders.Count];
            for (int i = 0; i < _blocks.Length; i++)
            {
                int step = _listOf[i] == _kinds.Length * 3 ? 2 : _listOf[i] % 3;
                _blocks[i] = new MaterialPropertyBlock();
                _blocks[i].SetBuffer(PiecesId, _buffer);
                _blocks[i].SetVector(BendsId, new Vector4(Bends, NearEnds));
                _blocks[i].SetVector(StepsId, _orders[i].Material == _far ? new Vector4(PlainEnds, PlainGone, 1e6f, 2e6f) : step == 0 ? new Vector4(-2f, -1f, NearEnds, NearGone) : new Vector4(NearEnds, NearGone, PlainEnds, PlainGone));
            }
            var told = new System.Text.StringBuilder($"{all} trees");
            for (int k = 0; k < _kinds.Length; k++) told.Append($", {each[k]} {_kinds[k].Name} ({Count(_kinds[k].Needles) + Count(_kinds[k].Wood)} triangles, plain {Count(_kinds[k].PlainNeedles) + Count(_kinds[k].PlainWood)})");
            told.Append($"; far pictures {_sides.width} x {_sides.height}, {Needed * 100f:0} % of a sheet is painted");
            if (_broken > 0) told.Append($"; {_broken} CORNERS WITHOUT A PLACE");
            Told = told.ToString();
        }

        /// <summary>Adds the trees round a place.</summary>
        internal void Near(Vector3 place, float reach, List<Crown> into)
        {
            for (int i = 0; i < _trees.Length; i++)
                if (Crown.Close(_trees[i].At, place, reach)) into.Add(new Crown { Foot = _trees[i].At, Radius = _reach[i], Low = _kinds[_kind[i]].Low * _trees[i].Size, High = _height[i] });
        }

        private static long Count(Mesh m) => m == null ? 0 : m.GetIndexCount(0) / 3;

        /// <summary>Width, height and depth below the root of the picture of a kind, and the share of the sheet that one row takes.</summary>
        private Vector4 Size(TreeShapes.Kind k) => new Vector4((k.Height + 0.9f) * 0.5f, k.Height + 0.9f, 0.4f, 1f / _kinds.Length);

        /// <summary>The sheet of a far tree: a strip whose width the shader takes from the outline of its kind.</summary>
        private static Mesh Sheet()
        {
            var at = new Vector3[Rows * 2];
            var up = new Vector3[Rows * 2];
            var white = new Color[Rows * 2];
            var corners = new int[(Rows - 1) * 6];
            for (int i = 0; i < at.Length; i++) (at[i], up[i], white[i]) = (new Vector3(i % 2 - 0.5f, i / 2 / (Rows - 1f)), Vector3.up, Color.white);
            for (int r = 0; r < Rows - 1; r++)
                for (int c = 0; c < 6; c++) corners[r * 6 + c] = r * 2 + (c == 0 || c == 3 ? 0 : c == 1 ? 1 : c == 5 ? 2 : 3);
            return new Mesh { name = "Far tree", vertices = at, normals = up, colors = white, uv = new Vector2[at.Length], triangles = corners };
        }

        /// <summary>
        /// How wide the sheet of a kind must be at each row, as a share of its picture. Most of the picture beside a spruce is empty, and the graphics chip
        /// would read every point of it only to throw it away. A little is added, because the small copies of the picture run over the edge.
        /// </summary>
        /// <returns>The share of the sheet that is left.</returns>
        private float Outline(int k)
        {
            const float more = 0.05f;
            const int steps = 8;
            Vector4 size = Size(_kinds[k]);
            int first = k * Rows;
            for (int r = 0; r < Rows; r++) _outline[first + r] = more * 2f;
            foreach (Mesh mesh in new[] { _kinds[k].Wood, _kinds[k].Needles })
            {
                if (mesh == null) continue;
                Vector3[] at = mesh.vertices;
                int[] corners = mesh.triangles;
                for (int c = 0; c < corners.Length; c++)
                {
                    Vector3 from = at[corners[c]], to = at[corners[c % 3 == 2 ? c - 2 : c + 1]];
                    for (int s = 0; s < steps; s++)
                    {
                        Vector3 p = Vector3.Lerp(from, to, s / (float)steps);
                        float need = new Vector2(p.x, p.z).magnitude * 2f / size.x + more * 2f, row = Mathf.Clamp01((p.y + size.z) / size.y) * (Rows - 1);
                        if (float.IsNaN(need + row)) { _broken++; continue; } // a corner that is nowhere is not drawn either
                        int low = Mathf.Min((int)row, Rows - 2);
                        float lacks = need - Mathf.Lerp(_outline[first + low], _outline[first + low + 1], row - low);
                        if (lacks <= 0f) continue;
                        _outline[first + low] += lacks;
                        _outline[first + low + 1] += lacks;
                    }
                }
            }
            float share = 0f;
            for (int r = 0; r < Rows; r++) _outline[first + r] = Mathf.Min(1f, _outline[first + r]);
            for (int r = 0; r < Rows - 1; r++) share += (_outline[first + r] + _outline[first + r + 1]) * 0.5f / (Rows - 1);
            return share;
        }

        /// <summary>Takes the pictures of all kinds, from eight sides each. The graphics chip may lose them while the app is away; then it is done again.</summary>
        private void Bake()
        {
            _sides.Create();
            var buffer = new CommandBuffer { name = "Trees from their sides" };
            buffer.SetRenderTarget(_sides);
            buffer.ClearRenderTarget(true, true, new Color(0.17f, 0.20f, 0.13f, 0f));
            for (int k = 0; k < _kinds.Length; k++)
            {
                Vector4 size = Size(_kinds[k]);
                buffer.SetGlobalMatrix("_BakeProjection", GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-size.x * 0.5f, size.x * 0.5f, -size.z, size.y - size.z, -8f, 8f), true));
                for (int s = 0; s < Sides; s++)
                {
                    float turn = s * 2f * Mathf.PI / Sides;
                    // Towards the eye, and what is to the right in the picture, just as the shader lays it out again.
                    var to = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                    var seen = Matrix4x4.identity;
                    seen.SetRow(0, new Vector4(-to.z, 0f, to.x, 0f));
                    seen.SetRow(1, new Vector4(0f, 1f, 0f, 0f));
                    seen.SetRow(2, new Vector4(to.x, 0f, to.z, 0f));
                    buffer.SetViewport(new Rect(s * CellWide, k * CellHigh, CellWide, CellHigh));
                    buffer.SetGlobalMatrix("_BakeView", seen);
                    buffer.DrawMesh(_kinds[k].Wood, Matrix4x4.identity, _bakeWood, 0, 0);
                    if (_kinds[k].Needles != null) buffer.DrawMesh(_kinds[k].Needles, Matrix4x4.identity, _bakeNeedles, 0, 0);
                }
            }
            Graphics.ExecuteCommandBuffer(buffer);
            buffer.Release();
            _sides.GenerateMips();
        }

        /// <summary>Trees drawn near, plain and far in the last picture.</summary>
        public string Tell()
        {
            int near = 0, plain = 0, shadows = 0;
            for (int k = 0; k < _kinds.Length; k++) { near += _lists[k * 3].Count; plain += _lists[k * 3 + 1].Count; shadows += _lists[k * 3 + 2].Count; }
            // Triangles that go into the shadows on a phone, where these end at 45 m; the picture's own count leaves them out.
            int phone = 0, land = 0;
            long shade = 0;
            for (int k = 0; k < _kinds.Length; k++)
                foreach (int i in _lists[k * 3 + 2])
                {
                    if (new Vector2(_trees[i].At.x - _eye.x, _trees[i].At.z - _eye.z).magnitude > 45f + _height[i]) continue;
                    phone++;
                    if (i < _own) land++;
                    shade += Count(_kinds[k].PlainNeedles) + Count(_kinds[k].PlainWood);
                }
            return $" with shadows at 45 m: {phone}, {land} of them of the land, {shade} triangles; {near} near, {plain} plain, {_lists[_kinds.Length * 3].Count} far, {shadows} with a shadow";
        }

        private void LightMoved()
        {
            Vector3 sun = RenderSettings.sun == null ? Vector3.down : RenderSettings.sun.transform.forward;
            sun /= Mathf.Max(0.2f, -sun.y);
            if (sun == _sun) return;
            _sun = sun;
            for (int i = 0; i < _falls.Length; i++) if (i < _own || _trees[i].Size > 0.5f) _falls[i] = Falls(_land, _trees[i].At, _height[i], _reach[i]);
        }

        public void Draw(Camera view)
        {
            LightMoved();
            if (!_sides.IsCreated()) Bake();
            GeometryUtility.CalculateFrustumPlanes(view, _planes);
            Vector3 eye = _eye = view.transform.position;
            float shadow = UniversalRenderPipeline.asset == null ? 0f : UniversalRenderPipeline.asset.shadowDistance;
            foreach (List<int> l in _lists) l.Clear();
            if (Whole != _lastWhole || AnyOrder != _lastAny || Narrower != _lastNarrower)
            {
                for (int i = 0; i < _outline.Length; i++) _outline[i] *= Narrower / _lastNarrower;
                (_lastWhole, _lastAny, _lastNarrower) = (Whole, AnyOrder, Narrower);
                _far.SetFloatArray(OutlineId, Whole ? _full : _outline);
                _sortedFrom = Vector3.positiveInfinity;
            }
            if (!((eye - _sortedFrom).sqrMagnitude < 4f * 4f)) Sort(eye);
            long now = 17;
            foreach (int i in _order)
            {
                Vector3 at = _trees[i].At;
                float dx = at.x - eye.x, dz = at.z - eye.z, away = Mathf.Sqrt(dx * dx + dz * dz), step = away / _trees[i].Size;
                int k = _kind[i], where = 0;
                if (away < shadow + _falls[i] * Mathf.Sqrt(_sun.x * _sun.x + _sun.z * _sun.z) + _reach[i] && Shades(i)) { _lists[k * 3 + 2].Add(i); where = 8; }
                if (Seen(at + Vector3.up * (_height[i] * 0.5f), _reach[i], _height[i] * 0.5f))
                {
                    if (step < NearGone) { _lists[k * 3].Add(i); where |= 1; }
                    if (step > NearEnds && step < PlainGone) { _lists[k * 3 + 1].Add(i); where |= 2; }
                    if (step > PlainEnds) { _lists[_kinds.Length * 3].Add(i); where |= 4; }
                }
                if (where != 0) now = unchecked(now * 1000003 + i * 16 + where);
            }
            if (now != _last) { _last = now; Gather(); }

            var all = new Bounds(new Vector3(eye.x, (_low + _high) * 0.5f, eye.z), new Vector3(1800f, _high - _low + 10f, 1800f));
            var near = new Bounds(all.center, new Vector3(shadow * 2f + 60f, all.size.y, shadow * 2f + 60f));
            Orders = 0;
            for (int i = 0; i < _arg.Length; i++)
            {
                if (_arg[i].instanceCount == 0) continue;
                bool only = _orders[i].Shadow == ShadowCastingMode.ShadowsOnly;
                var how = new RenderParams(_orders[i].Material) { worldBounds = only ? near : all, matProps = _blocks[i], shadowCastingMode = _orders[i].Shadow, receiveShadows = true }; // for every camera: the mud mirrors trees
                Graphics.RenderMeshIndirect(how, _orders[i].Mesh, _args, 1, i);
                Orders++;
            }
        }

        /// <summary>
        /// Follows the light past a tree down to the ground, once for each tree: at the edge of a canyon a shadow falls much deeper than the tree is
        /// high. Nine ways: past the foot, the middle and the top, on both sides and through the trunk.
        /// </summary>
        private float Falls(Land land, Vector3 at, float high, float reach)
        {
            float most = high, wide = Mathf.Sqrt(_sun.x * _sun.x + _sun.z * _sun.z), acrossX = wide < 0.01f ? 1f : -_sun.z / wide, acrossZ = wide < 0.01f ? 0f : _sun.x / wide;
            for (int side = -1; side <= 1; side++)
                for (int from = 0; from < 3; from++)
                {
                    float x = at.x + acrossX * reach * side, z = at.z + acrossZ * reach * side, y = at.y + high * 0.5f * from, down = 3f; // coarse steps only make it deeper
                    while (down < 80f && y - down > land.Height(x + _sun.x * down, z + _sun.z * down)) down += 3f;
                    most = Mathf.Max(most, at.y + high - (y - down));
                }
            return most;
        }

        /// <summary>
        /// Whether the shadow of a tree can fall on anything in the picture: the box round the tree and round its shadow. The young ones that are only
        /// a picture have no more than the round shade at their foot.
        /// </summary>
        private bool Shades(int i)
        {
            if (i >= _own && _trees[i].Size <= 0.5f) return false;
            if (Scatter.Everything) return true; // the check whether anything is missing
            float high = _height[i], reach = _reach[i];
            Vector3 at = _trees[i].At, end = at + Vector3.up * high + _sun * _falls[i], low = Vector3.Min(at, end), top = Vector3.Max(at + Vector3.up * high, end), half = (top - low) * 0.5f + new Vector3(reach, 0f, reach), middle = (low + top) * 0.5f;
            for (int p = 0; p < 6; p++)
            {
                Vector3 n = _planes[p].normal;
                if (Vector3.Dot(n, middle) + _planes[p].distance < -(half.x * Mathf.Abs(n.x) + half.y * Mathf.Abs(n.y) + half.z * Mathf.Abs(n.z))) return false;
            }
            return true;
        }

        private bool Seen(Vector3 middle, float reach, float half)
        {
            for (int p = 0; p < 6; p++)
            {
                Vector3 n = _planes[p].normal;
                if (Vector3.Dot(n, middle) + _planes[p].distance < -(reach * (Mathf.Abs(n.x) + Mathf.Abs(n.z)) + half * Mathf.Abs(n.y))) return false;
            }
            return true;
        }

        private void Sort(Vector3 eye)
        {
            _sortedFrom = eye;
            for (int i = 0; i < _order.Length; i++)
            {
                _order[i] = i;
                float dx = _trees[i].At.x - eye.x, dz = _trees[i].At.z - eye.z;
                _away[i] = AnyOrder ? i : dx * dx + dz * dz;
            }
            Array.Sort(_away, _order);
        }

        private void Gather()
        {
            int count = 0, before = -1, first = 0;
            Triangles = 0;
            Drawn = 0;
            for (int i = 0; i < _arg.Length; i++)
            {
                // Wood and needles of a step follow each other and share their part of the buffer.
                List<int> list = _lists[_listOf[i]];
                if (_listOf[i] != before)
                {
                    before = _listOf[i];
                    first = count;
                    foreach (int t in list) _all[count++] = _trees[t];
                    if (_orders[i].Shadow == ShadowCastingMode.Off) Drawn += list.Count;
                }
                uint corners = _orders[i].Mesh.GetIndexCount(0);
                _blocks[i].SetFloat(FirstId, first);
                _arg[i] = new GraphicsBuffer.IndirectDrawIndexedArgs { indexCountPerInstance = corners, instanceCount = (uint)list.Count };
                if (_orders[i].Shadow == ShadowCastingMode.Off) Triangles += list.Count * (long)corners / 3;
            }
            _buffer.SetData(_all, 0, 0, count);
            _args.SetData(_arg);
        }

        public void Dispose()
        {
            _buffer.Dispose();
            _args.Dispose();
            _sides.Release();
        }
    }
}
