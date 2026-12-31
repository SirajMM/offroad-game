using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad.Trial
{
    /// <summary>
    /// A finer picture of one patch of mud. The shape is the one of <see cref="RutField"/>: this class reads it and gives it to the shader, which
    /// adds crumbs, torn rims and standing water between its points and moves nothing by more than 2 cm. Tyres print their tread where they roll.
    /// </summary>
    public class MudSkin
    {
        private const int Cells = 24, Parts = 3; // of a piece of mud, as MudField cuts it; fine squares in each cell
        private const float Fine = 4.5f, Print = 0.025f; // m: nearest pieces with a fine surface; one dot of the tread picture
        private const int Pool = 7; // cells on each side that water flows together from

        private static readonly int ShapeId = Shader.PropertyToID("_Shape"), PrintId = Shader.PropertyToID("_Print"), PieceId = Shader.PropertyToID("_Piece"),
            PatchId = Shader.PropertyToID("_Patch"), TurnId = Shader.PropertyToID("_PatchTurn"), CellsId = Shader.PropertyToID("_PatchCells"),
            StampId = Shader.PropertyToID("_Stamp"), WayId = Shader.PropertyToID("_StampWay");
        private static Mesh _grid, _quad;

        private readonly MudField _mud;
        private readonly MeshRenderer[] _pieces;
        private readonly Vector2Int[] _corners;
        private readonly Material _today, _near, _far, _stamp;
        private readonly Texture2D _shape;
        private readonly Vector4[] _values;
        private readonly float[] _low, _pressed, _work;
        private readonly int _nx, _nz;
        private readonly bool _onRoad;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock(), _mark = new MaterialPropertyBlock();
        private readonly CommandBuffer _printing = new CommandBuffer { name = "Trial: tread" };
        private readonly Bounds _bounds;
        private RenderTexture _print;
        private float _next;
        private bool _on, _printed;

        /// <summary>The tread so far, for the test pictures. Null where no wheel rolled.</summary>
        public RenderTexture Tread => _print;
        public int Prints { get; private set; }
        public Bounds Bounds => _bounds;
        public MudField Mud => _mud;
        /// <summary>Goes up with every new shape.</summary>
        public int Version { get; private set; }
        public CellRange Newest { get; private set; }

        public void Queue(int queue) { _near.renderQueue = queue; _far.renderQueue = queue; }

        public MudSkin(MudField mud, Material skin, Material stamp)
        {
            _mud = mud;
            _stamp = stamp;
            _nx = mud.Field.CountX;
            _nz = mud.Field.CountZ;
            var pieces = new System.Collections.Generic.List<MeshRenderer>();
            foreach (MeshRenderer r in mud.GetComponentsInChildren<MeshRenderer>()) if (r.name == "Mud piece") pieces.Add(r);
            _pieces = pieces.ToArray();
            _today = _pieces[0].sharedMaterial;
            int wide = Mathf.CeilToInt((_nx - 1f) / Cells);
            _corners = new Vector2Int[_pieces.Length];
            for (int i = 0; i < _pieces.Length; i++) _corners[i] = new Vector2Int(i % wide * Cells, i / wide * Cells);
            _shape = new Texture2D(_nx, _nz, TextureFormat.RGBAHalf, false, true) { name = "Mud shape", wrapMode = TextureWrapMode.Clamp };
            _values = new Vector4[_nx * _nz];
            _low = new float[_nx * _nz];
            _pressed = new float[_nx * _nz];
            _work = new float[_nx * _nz];
            _far = new Material(skin);
            _near = new Material(skin);
            _near.EnableKeyword("_FINE");
            Transform t = mud.transform;
            _onRoad = t.position.y != 0f || mud.name.EndsWith(" mud") && mud.name != "Deep mud";
            foreach (Material m in new[] { _far, _near })
            {
                m.SetTexture(ShapeId, _shape);
                m.SetTexture(PrintId, Texture2D.blackTexture);
                m.SetVector(PatchId, new Vector4(t.position.x, t.position.y, t.position.z, mud.Field.Cell));
                m.SetVector(TurnId, new Vector4(t.right.x, t.right.z, t.forward.x, t.forward.z));
                m.SetFloat("_OnRoad", _onRoad ? 1f : 0f);
                m.SetVector(CellsId, new Vector4(_nx, _nz, mud.Corner.x, mud.Corner.y));
            }
            _bounds = _pieces[0].bounds;
            foreach (MeshRenderer r in _pieces) _bounds.Encapsulate(r.bounds);
            if (_grid == null) { _grid = Grid(); _quad = Quad(); }
            Read(new CellRange { MaxX = _nx - 1, MaxZ = _nz - 1 });
        }

        private static Mesh Grid()
        {
            const int n = Cells * Parts;
            var points = new Vector3[(n + 1) * (n + 1)];
            var triangles = new int[n * n * 6];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(i % (n + 1) / (float)Parts, 0f, i / (n + 1) / (float)Parts);
            for (int z = 0, t = 0; z < n; z++)
            for (int x = 0; x < n; x++, t += 6)
            {
                int i = z * (n + 1) + x;
                triangles[t] = i;
                triangles[t + 1] = triangles[t + 4] = i + n + 1;
                triangles[t + 2] = triangles[t + 3] = i + 1;
                triangles[t + 5] = i + n + 2;
            }
            var mesh = new Mesh { name = "Fine mud", vertices = points, triangles = triangles };
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static Mesh Quad() => new Mesh { name = "Print", vertices = new[] { new Vector3(-1f, 0f), new Vector3(1f, 0f), new Vector3(1f, 1f), new Vector3(-1f, 1f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };

        /// <summary>What stands round it, for its water.</summary>
        public void Mirror(Texture picture)
        {
            _far.SetTexture("_Mirror", picture);
            _near.SetTexture("_Mirror", picture);
        }

        public void Show(bool on)
        {
            _on = on;
            foreach (MeshRenderer r in _pieces) { r.sharedMaterial = on ? _far : _today; r.enabled = true; }
        }

        /// <summary>Prints the tread of one wheel from one place to the next, both on this patch.</summary>
        /// <param name="rolled">How far the tread had run at the start, m, and how far it ran.</param>
        /// <param name="clear">1 for a clean print, 0 when the wheel only smeared.</param>
        public void Roll(Vector3 from, Vector3 to, float width, float rolled, float ran, float clear)
        {
            if (_print == null)
            {
                _print = new RenderTexture(Mathf.RoundToInt((_nx - 1) * _mud.Field.Cell / Print), Mathf.RoundToInt((_nz - 1) * _mud.Field.Cell / Print), 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Mud tread", useMipMap = true, autoGenerateMips = false, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
                _print.Create();
                _printing.SetRenderTarget(_print);
                _printing.ClearRenderTarget(false, true, new Color(0.5f, 0.5f, 0.5f, 0f));
                _far.SetTexture(PrintId, _print);
                _near.SetTexture(PrintId, _print);
            }
            else if (!_printed) _printing.SetRenderTarget(_print);
            Vector3 a = _mud.transform.InverseTransformPoint(from), b = _mud.transform.InverseTransformPoint(to);
            float wide = (_nx - 1) * _mud.Field.Cell, length = (_nz - 1) * _mud.Field.Cell;
            _mark.SetVector(StampId, new Vector4((a.x - _mud.Corner.x) / wide, (a.z - _mud.Corner.y) / length, (b.x - _mud.Corner.x) / wide, (b.z - _mud.Corner.y) / length));
            _mark.SetVector(WayId, new Vector4(wide, length, width * 0.5f, clear));
            _mark.SetVector(PieceId, new Vector4(rolled, ran, 0f, 0f));
            _printing.DrawMesh(_quad, Matrix4x4.identity, _stamp, 0, 0, _mark);
            _printed = true;
            Prints++;
        }

        public void Draw(Camera view)
        {
            if (Time.unscaledTime >= _next && _mud.TakeChanges(out CellRange changed)) { _next = Time.unscaledTime + 0.1f; Read(changed); }
            if (_printed)
            {
                _printed = false;
                _printing.GenerateMips(_print);
                Graphics.ExecuteCommandBuffer(_printing);
                _printing.Clear();
            }
            if (!_on) return;
            Vector3 eye = view.transform.position;
            for (int i = 0; i < _pieces.Length; i++)
            {
                bool near = _pieces[i].bounds.SqrDistance(eye) < Fine * Fine;
                if (_pieces[i].enabled == near) _pieces[i].enabled = !near;
                if (!near) continue;
                _block.SetVector(PieceId, new Vector4(_corners[i].x, _corners[i].y, Fine, 0f));
                Graphics.RenderMesh(new RenderParams(_near) { matProps = _block, worldBounds = _pieces[i].bounds, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, camera = view }, _grid, 0, Matrix4x4.identity);
            }
        }

        /// <summary>Where the ground lies deepest within a step or two, water stands a few centimetres high.</summary>
        private void Read(CellRange r)
        {
            const int margin = Pool * 3;
            int x0 = Mathf.Max(0, r.MinX - margin), x1 = Mathf.Min(_nx - 1, r.MaxX + margin), z0 = Mathf.Max(0, r.MinZ - margin), z1 = Mathf.Min(_nz - 1, r.MaxZ + margin);
            float[] shown = _mud.Drawn, heights = _mud.Field.Heights;
            // The deepest point round every cell, then evened out so that the water is level.
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float low = 9f;
                for (int o = Mathf.Max(0, x - Pool); o <= Mathf.Min(_nx - 1, x + Pool); o++) low = Mathf.Min(low, shown[z * _nx + o]);
                _work[z * _nx + x] = low;
            }
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float low = 9f;
                for (int o = Mathf.Max(z0, z - Pool); o <= Mathf.Min(z1, z + Pool); o++) low = Mathf.Min(low, _work[o * _nx + x]);
                _low[z * _nx + x] = low;
                _pressed[z * _nx + x] = Mathf.Clamp01(-heights[z * _nx + x] / 0.05f);
            }
            Even(_low, _low, Pool, x0, x1, z0, z1);
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int i = z * _nx + x;
                // Water stands in pools of a few metres with wet floor between them; on untouched mud only the hollows between crumbs fill.
                float uneven = Mathf.PerlinNoise(x * 0.035f + 11f, z * 0.035f + 5f), deep = Mathf.Clamp01(-_low[i] / 0.10f);
                float water = _low[i] + Mathf.Lerp(Mathf.SmoothStep(-0.014f, 0.009f, (uneven - 0.5f) / 0.25f), Mathf.SmoothStep(-0.022f, 0.050f, (uneven - 0.36f) / 0.28f), deep);
                if (_onRoad)
                {
                    // In a road it stands in long pools along the two wheel tracks, which run together where the hole is wettest. Picture only; at most 3.4 cm above the lowest place.
                    float track = Mathf.Abs(Mathf.Abs(x - (_nx - 1) * 0.5f) * _mud.Field.Cell - 1.05f) / 0.55f;
                    float wander = Mathf.PerlinNoise(x * 0.055f + 31f, z * 0.022f + 8f) + 0.35f * (Mathf.PerlinNoise(x * 0.16f + 3f, z * 0.12f + 40f) - 0.5f) + 0.20f * Mathf.Exp(-track * track);
                    water = Mathf.Max(water, _low[i] + Mathf.SmoothStep(-0.028f, 0.034f, (wander - 0.46f) / 0.26f));
                }
                int inside = Mathf.Min(Mathf.Min(x, _nx - 1 - x), Mathf.Min(z, _nz - 1 - z));
                _values[i] = new Vector4(shown[i], water, Mathf.Clamp01(heights[i] / 0.10f), Amount(x, z, inside * _mud.Field.Cell, _pressed[i]));
            }
            _shape.GetPixelData<ushort>(0).CopyFrom(Halves()); // SetPixelData makes garbage with each call
            _shape.Apply(false);
            Newest = new CellRange { MinX = x0, MinZ = z0, MaxX = x1, MaxZ = z1 };
            Version++;
        }

        private ushort[] _halves;

        private ushort[] Halves()
        {
            _halves ??= new ushort[_values.Length * 4];
            for (int i = 0; i < _values.Length; i++)
                for (int k = 0; k < 4; k++) _halves[i * 4 + k] = Mathf.FloatToHalf(_values[i][k]);
            return _halves;
        }

        /// <summary>The same uneven border as today.</summary>
        private static float Amount(int x, int z, float inside, float pressed)
        {
            float ragged = Mathf.PerlinNoise(x * 0.045f + 13f, z * 0.045f + 57f) * 1.5f + Mathf.PerlinNoise(x * 0.17f + 3f, z * 0.17f + 7f) * 0.5f;
            return Mathf.Max(Mathf.Clamp01(0.5f + (inside - 0.25f - ragged) / 0.7f) * Mathf.Clamp01(inside / 0.3f), pressed);
        }

        /// <summary>The mean over a square, first along, then across.</summary>
        private void Even(float[] from, float[] to, int reach, int x0, int x1, int z0, int z1)
        {
            for (int z = z0; z <= z1; z++)
            {
                float sum = 0f;
                int count = 0;
                for (int x = x0; x < Mathf.Min(x1 + 1, x0 + reach); x++) { sum += from[z * _nx + x]; count++; }
                for (int x = x0; x <= x1; x++)
                {
                    if (x + reach <= x1) { sum += from[z * _nx + x + reach]; count++; }
                    if (x - reach - 1 >= x0) { sum -= from[z * _nx + x - reach - 1]; count--; }
                    _work[z * _nx + x] = sum / count;
                }
            }
            for (int x = x0; x <= x1; x++)
            {
                float sum = 0f;
                int count = 0;
                for (int z = z0; z < Mathf.Min(z1 + 1, z0 + reach); z++) { sum += _work[z * _nx + x]; count++; }
                for (int z = z0; z <= z1; z++)
                {
                    if (z + reach <= z1) { sum += _work[(z + reach) * _nx + x]; count++; }
                    if (z - reach - 1 >= z0) { sum -= _work[(z - reach - 1) * _nx + x]; count--; }
                    to[z * _nx + x] = sum / count;
                }
            }
        }

        /// <summary>The height that is drawn, the bank (0 to 1) and how wet it is, at a place in the world. False beside the patch.</summary>
        public bool At(float x, float z, out Vector3 point, out float bank, out float under)
        {
            Vector3 p = _mud.transform.InverseTransformPoint(new Vector3(x, 0f, z));
            float gx = (p.x - _mud.Corner.x) / _mud.Field.Cell, gz = (p.z - _mud.Corner.y) / _mud.Field.Cell;
            point = default;
            bank = under = 0f;
            if (gx < 1f || gz < 1f || gx >= _nx - 2 || gz >= _nz - 2) return false;
            int ix = (int)gx, iz = (int)gz, i = iz * _nx + ix;
            Vector4 v = Vector4.Lerp(Vector4.Lerp(_values[i], _values[i + 1], gx - ix), Vector4.Lerp(_values[i + _nx], _values[i + _nx + 1], gx - ix), gz - iz);
            point = new Vector3(x, _mud.transform.position.y + v.x, z);
            bank = v.w > 0.6f ? v.z : 0f;
            under = v.y - v.x;
            return true;
        }

        public void Dispose()
        {
            Object.Destroy(_shape);
            Object.Destroy(_near);
            Object.Destroy(_far);
            if (_print != null) _print.Release();
            _printing.Dispose();
        }
    }
}
