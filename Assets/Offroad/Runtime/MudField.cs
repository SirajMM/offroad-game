using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// A patch of mud whose surface the wheels deform. The heights are in <see cref="RutField"/>; this class
    /// draws them, as small mesh pieces so that only the ones near a wheel are rebuilt.
    /// </summary>
    public class MudField : MonoBehaviour
    {
        private const float Cell = 0.1f;          // m
        private const int PieceCells = 24;
        private const int PlainStep = 4;          // cells to one of a piece drawn plainly
        private const float SurfaceHeight = 0.02f; // above the ground around it
        private const float LumpHeight = 0.05f;
        private const float TextureInterval = 0.1f; // s

        private class Piece
        {
            public Mesh Mesh;
            public Vector3[] Vertices, Normals;
            public int X, Z, CellsX, CellsZ;
            public bool Dirty, Plain;
            public Vector3 Centre;
        }

        private RutField _field;
        private Piece[] _pieces;
        private readonly Dictionary<(int, int, int), int[]> _triangles = new Dictionary<(int, int, int), int[]>();
        private int _piecesX;
        private float[] _lumps, _shown, _seen; // _seen: the heights as they were when they were last shown
        private Texture2D _look;
        private Color32[] _pixels;
        private Vector2 _corner;
        private bool _lookDirty;
        private int _next;
        private float _nextLook;

        /// <summary>Makes a patch centred on a place, with its collider and surface type.</summary>
        public static MudField Create(string name, Vector3 centre, float width, float length, Material material, Surface surface, float yaw = 0f)
        {
            var patch = new GameObject(name);
            patch.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
            // Wheels ride on this flat box and sink below it; the ruts come from how far they sink.
            var box = patch.AddComponent<BoxCollider>();
            box.size = new Vector3(width, 1f, length);
            box.center = new Vector3(0f, SurfaceHeight - 0.5f, 0f);
            var mud = patch.AddComponent<MudField>();
            mud.Build(width, length, material);
            var zone = patch.AddComponent<SurfaceZone>();
            zone.surface = surface;
            zone.mud = mud;
            return mud;
        }

        // For the trial of a finer picture (Assets/Trial/Ground), which only reads them.
        internal RutField Field => _field;
        internal float[] Drawn => _shown;
        internal Vector2 Corner => _corner;
        private CellRange _changed = new CellRange { MaxX = -1, MaxZ = -1 };

        /// <summary>The cells that changed since the last call. False when there are none.</summary>
        internal bool TakeChanges(out CellRange changed)
        {
            changed = _changed;
            _changed = new CellRange { MaxX = -1, MaxZ = -1 };
            return !changed.Empty;
        }

        /// <summary>How deep the ground is already pressed at a world position, m.</summary>
        public float DepthAt(Vector3 world)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            return _field.Depth(p.x - _corner.x, p.z - _corner.y);
        }

        public void Press(Vector3 world, Vector3 heading, float sink, float radius, float width)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            Vector3 h = transform.InverseTransformDirection(heading);
            float length = Mathf.Sqrt(h.x * h.x + h.z * h.z);
            if (length < 0.1f) return;
            CellRange changed = _field.Press(p.x - _corner.x, p.z - _corner.y, h.x / length, h.z / length, sink, radius, width);
            if (!changed.Empty) Refresh(changed);
        }

        /// <summary>Heights were given back from an earlier session: shows them.</summary>
        internal void Laid(CellRange changed) => Refresh(changed);

        private void Build(float width, float length, Material material)
        {
            _field = new RutField(width, length, Cell);
            _corner = new Vector2(-width * 0.5f, -length * 0.5f);
            int nx = _field.CountX, nz = _field.CountZ;
            _shown = new float[nx * nz];
            _lumps = new float[nx * nz];
            _seen = new float[nx * nz];
            System.Array.Fill(_seen, float.NaN);
            float seed = transform.position.z * 0.37f + 100f;
            for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                float big = Mathf.PerlinNoise(seed + x * 0.055f, seed + z * 0.055f) - 0.5f;
                float small = Mathf.PerlinNoise(seed + x * 0.31f, seed + z * 0.31f) - 0.5f;
                _lumps[z * nx + x] = (big * 1.2f + small * 0.8f) * LumpHeight;
            }

            _look = new Texture2D(nx - 1, nz - 1, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            _pixels = new Color32[(nx - 1) * (nz - 1)];
            var skin = new Material(material);
            skin.SetTexture("_MudMask", _look);

            _piecesX = Mathf.CeilToInt((nx - 1f) / PieceCells);
            int piecesZ = Mathf.CeilToInt((nz - 1f) / PieceCells);
            _pieces = new Piece[_piecesX * piecesZ];
            for (int i = 0; i < _pieces.Length; i++) _pieces[i] = MakePiece(i % _piecesX * PieceCells, i / _piecesX * PieceCells, skin);

            Refresh(new CellRange { MaxX = nx - 1, MaxZ = nz - 1 });
            LateUpdate();
        }

        private Piece MakePiece(int x0, int z0, Material skin)
        {
            var piece = new Piece
            {
                X = x0,
                Z = z0,
                CellsX = Mathf.Min(PieceCells, _field.CountX - 1 - x0),
                CellsZ = Mathf.Min(PieceCells, _field.CountZ - 1 - z0),
            };
            int row = piece.CellsX + 1, count = row * (piece.CellsZ + 1);
            piece.Vertices = new Vector3[count];
            piece.Normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                int x = x0 + i % row, z = z0 + i / row;
                piece.Vertices[i] = new Vector3(_corner.x + x * Cell, 0f, _corner.y + z * Cell);
                piece.Normals[i] = Vector3.up;
                uv[i] = new Vector2(x / (_field.CountX - 1f), z / (_field.CountZ - 1f));
            }
            piece.Mesh = new Mesh { name = "Mud" };
            piece.Mesh.MarkDynamic();
            piece.Mesh.vertices = piece.Vertices;
            piece.Mesh.normals = piece.Normals;
            piece.Mesh.uv = uv;
            piece.Mesh.triangles = Triangles(piece, 1);
            if (CanBePlain(piece)) Triangles(piece, PlainStep); // made now, not while driving
            Vector3 centre = (piece.Vertices[0] + piece.Vertices[count - 1]) * 0.5f;
            piece.Mesh.bounds = new Bounds(centre, new Vector3(piece.CellsX * Cell, 1.4f, piece.CellsZ * Cell));

            piece.Centre = transform.TransformPoint(centre);

            var part = new GameObject("Mud piece");
            part.transform.SetParent(transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = piece.Mesh;
            var shown = part.AddComponent<MeshRenderer>();
            shown.sharedMaterial = skin;
            if (Application.isMobilePlatform) shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return piece;
        }

        /// <summary>The surface with every point, or with only every fourth one for mud far away.</summary>
        private int[] Triangles(Piece piece, int step)
        {
            // Pieces of the same size share one list.
            var size = (piece.CellsX, piece.CellsZ, step);
            if (_triangles.TryGetValue(size, out int[] made)) return made;
            int row = piece.CellsX + 1;
            int[] triangles = _triangles[size] = new int[piece.CellsX / step * (piece.CellsZ / step) * 6];
            for (int z = 0, t = 0; z < piece.CellsZ; z += step)
            for (int x = 0; x < piece.CellsX; x += step, t += 6)
            {
                int i = z * row + x;
                triangles[t] = i;
                triangles[t + 1] = triangles[t + 4] = i + row * step;
                triangles[t + 2] = triangles[t + 3] = i + step;
                triangles[t + 5] = i + row * step + step;
            }
            return triangles;
        }

        private static bool CanBePlain(Piece piece) => piece.CellsX % PlainStep == 0 && piece.CellsZ % PlainStep == 0;

        /// <summary>On a phone, one piece a frame is checked for whether it is far enough to be drawn plainly.</summary>
        private void Simplify()
        {
            Camera view = Camera.main;
            if (!Application.isMobilePlatform || view == null) return;
            Piece piece = _pieces[_next = (_next + 1) % _pieces.Length];
            if (!CanBePlain(piece)) return;
            bool plain = Vector3.Distance(view.transform.position, piece.Centre) > (piece.Plain ? 24f : 27f);
            if (plain == piece.Plain) return;
            piece.Plain = plain;
            piece.Mesh.SetTriangles(Triangles(piece, plain ? PlainStep : 1), 0, false);
        }

        /// <summary>Recomputes what is shown for the changed cells and marks their pieces for rebuilding.</summary>
        private void Refresh(CellRange r)
        {
            int nx = _field.CountX, nz = _field.CountZ;
            bool any = false;
            for (int z = r.MinZ; z <= r.MaxZ; z++)
            for (int x = r.MinX; x <= r.MaxX; x++)
            {
                int i = z * nx + x;
                float height = _field.Heights[i];
                // What is shown follows from the height alone, and a wheel that rolls on moves few of the cells around it.
                if (height == _seen[i]) continue;
                _seen[i] = height;
                any = true;
                float pressed = Mathf.Clamp01(-height / 0.08f);
                _shown[i] = height + (SurfaceHeight + _lumps[i] * (1f - 0.8f * pressed)) * _field.EdgeFade(x, z);
                if (x < nx - 1 && z < nz - 1) _pixels[z * (nx - 1) + x] = Look(x, z, height, pressed);
            }
            if (!any) return;
            _lookDirty = true;
            _changed = _changed.Empty ? r : new CellRange { MinX = Mathf.Min(_changed.MinX, r.MinX), MinZ = Mathf.Min(_changed.MinZ, r.MinZ), MaxX = Mathf.Max(_changed.MaxX, r.MaxX), MaxZ = Mathf.Max(_changed.MaxZ, r.MaxZ) };

            // One cell further, because a point's slope depends on its neighbours.
            int px0 = Mathf.Max(0, r.MinX - 2) / PieceCells, px1 = Mathf.Min(_piecesX - 1, (r.MaxX + 1) / PieceCells);
            int pz0 = Mathf.Max(0, r.MinZ - 2) / PieceCells, pz1 = Mathf.Min(_pieces.Length / _piecesX - 1, (r.MaxZ + 1) / PieceCells);
            for (int pz = pz0; pz <= pz1; pz++)
            for (int px = px0; px <= px1; px++) _pieces[pz * _piecesX + px].Dirty = true;
        }

        /// <summary>What the ground shader needs to know: pressed, bank, puddle, and how much mud there is.</summary>
        private Color32 Look(int x, int z, float height, float pressed)
        {
            float grain = _lumps[z * _field.CountX + x] / LumpHeight; // about -1 to 1
            float bank = Mathf.Clamp01(height / 0.10f);
            float puddle = Mathf.Clamp01(-grain * 1.6f - 0.25f) * (1f - bank);
            // An uneven border, so the patch does not look like a rectangle.
            float inside = Mathf.Min(Mathf.Min(x, _field.CountX - 1 - x), Mathf.Min(z, _field.CountZ - 1 - z)) * Cell;
            float ragged = Mathf.PerlinNoise(x * 0.045f + 13f, z * 0.045f + 57f) * 1.5f + Mathf.PerlinNoise(x * 0.17f + 3f, z * 0.17f + 7f) * 0.5f;
            float amount = Mathf.Max(Mathf.Clamp01(0.5f + (inside - 0.25f - ragged) / 0.7f) * Mathf.Clamp01(inside / 0.3f), pressed);
            return new Color(pressed, bank, Mathf.Max(puddle, pressed * 0.35f), amount);
        }

        private void LateUpdate()
        {
            if (_pieces == null) return;
            foreach (Piece piece in _pieces) if (piece.Dirty) Rebuild(piece);
            Simplify();
            if (!_lookDirty || Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + TextureInterval;
            _lookDirty = false;
            _look.SetPixels32(_pixels);
            _look.Apply(true);
        }

        private void Rebuild(Piece piece)
        {
            int nx = _field.CountX, nz = _field.CountZ, row = piece.CellsX + 1;
            for (int i = 0; i < piece.Vertices.Length; i++)
            {
                int x = piece.X + i % row, z = piece.Z + i / row, c = z * nx + x;
                piece.Vertices[i].y = _shown[c];
                float dx = _shown[x < nx - 1 ? c + 1 : c] - _shown[x > 0 ? c - 1 : c];
                float dz = _shown[z < nz - 1 ? c + nx : c] - _shown[z > 0 ? c - nx : c];
                piece.Normals[i] = new Vector3(-dx, 2f * Cell, -dz).normalized;
            }
            piece.Mesh.SetVertices(piece.Vertices);
            piece.Mesh.SetNormals(piece.Normals);
            piece.Dirty = false;
        }

        private void OnDestroy()
        {
            if (_pieces != null) foreach (Piece piece in _pieces) Destroy(piece.Mesh);
            if (_look != null) Destroy(_look);
        }
    }
}
