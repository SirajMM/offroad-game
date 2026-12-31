using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Offroad.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Offroad
{
    /// <summary>
    /// On trial, for the large map: shows a large land in squares that come and go round the truck. Their numbers and their colliders are made
    /// by other threads; here only a little is handed over in each picture. How a square looks follows from its place alone, never from
    /// what else is there or from where the truck came, so the wheels find the same ground every time. docs/plans/large-map.md.
    /// </summary>
    [DefaultExecutionOrder(-50)] // the ground is there before the truck looks for it
    public class WorldStream : MonoBehaviour
    {
        private const float Smallest = 32f, Moved = 4f; // m
        private const int Levels = 7, AtOnce = 3;       // threads
        /// <summary>Ground this near to the truck has to be there, whatever it costs, m.</summary>
        private const float Must = 14f;

        private enum Stage { Waiting, Shaping, Shaped, Baking, Ready }

        private class Cell
        {
            public CellId Id;
            public Stage Stage;
            public Task Work;
            public LandMesh.Shape Shape;
            public Mesh Mesh;
            public Piece Piece;
            public bool Wanted, Empty;
            public WorldForest.Stand Trees; // null when nothing grows there, known once it was handed over
        }

        private class Piece
        {
            public GameObject Object;
            public MeshFilter Filter;
            public MeshRenderer Picture;
            public MeshCollider Collider;
            public Mesh Mesh;
        }

        public Land land;
        public Rect solid;
        public Material material;
        public Transform follow;
        /// <summary>Trees and rocks that come and go with the squares, or null.</summary>
        public WorldForest forest;
        /// <summary>Main thread time that may be used in one picture, ms. One square is always finished once it was begun.</summary>
        public float budget = 1.5f;
        /// <summary>The same behind the loading page and after the truck was put somewhere else, until all of the land is there once, ms.</summary>
        public float hurried = 12f;
        /// <summary>For a test: what was loaded stays.</summary>
        public bool keep;

        private readonly Dictionary<CellId, Cell> _cells = new Dictionary<CellId, Cell>();
        private readonly List<CellId> _wanted = new List<CellId>();
        private readonly List<Cell> _open = new List<Cell>(), _gone = new List<Cell>();
        private readonly Stack<Piece> _free = new Stack<Piece>();
        /// <summary>The numbers of squares, for the next ones. Taken and given back by the main thread only; a thread has its own until it is done.</summary>
        private readonly Stack<LandMesh.Shape> _shapes = new Stack<LandMesh.Shape>();
        private const int Spare = 8; // more are only needed at the start and after a jump
        private Action<object> _make;
        private static readonly Action<object> Bake = mesh => Physics.BakeMesh((int)mesh, false);
        private readonly Stopwatch _watch = new Stopwatch();
        private CellTree _tree;
        private bool[,] _fine;
        private Vector3 _at;
        // Bodies that need ground wherever the truck is, and where each was when the squares were last chosen. In the same order.
        private readonly List<Rigidbody> _held = new List<Rigidbody>();
        private readonly List<(float X, float Z)> _heldAt = new List<(float X, float Z)>();
        private bool _chosen, _hurries = true;
        private Comparison<Cell> _nearest;

        // For the test.
        public int Pieces => _cells.Count;
        public int Open => _open.Count;
        /// <summary>Squares that had to be finished at once because the truck, or a body that keeps ground, was there already.</summary>
        public int Late { get; private set; }
        public int Made { get; private set; }
        /// <summary>The most time one picture took here, ms, without those in a hurry.</summary>
        public float Worst { get; private set; }
        /// <summary>All of the land was there since the truck was last put somewhere.</summary>
        public bool Whole => !_hurries;
        /// <summary>How long the last <see cref="Ready"/> held up the game, ms.</summary>
        public float LastReady { get; private set; }
        public long Vertices { get { long sum = 0; foreach (Cell c in _cells.Values) if (c.Mesh != null) sum += c.Mesh.vertexCount; return sum; } }
        public CellTree Tree => _tree;
        /// <summary>What is known about the finest square at a place.</summary>
        public string Says(float x, float z)
        {
            CellId id = _tree.At(x, z);
            if (!_cells.TryGetValue(id, out Cell c)) return id + " is not there";
            MeshCollider ground = c.Piece?.Collider;
            return $"{id} {c.Stage}, wanted {c.Wanted}, empty {c.Empty}" + (ground == null ? "" : $", collider {ground.enabled} with {(ground.sharedMesh == null ? -1 : ground.sharedMesh.vertexCount)} points, {ground.bounds}");
        }

        public void ForgetWorst() => (Worst, Late, Made) = (0f, 0, 0);

        public static WorldStream Begin(Land land, Rect solid, Material material, Transform follow, WorldForest forest = null)
        {
            var stream = new GameObject("Large land").AddComponent<WorldStream>();
            stream.land = land;
            stream.solid = solid;
            stream.material = material;
            stream.follow = follow;
            stream.forest = forest;
            stream.gameObject.AddComponent<SurfaceZone>().land = land;
            stream._tree = new CellTree(-1024f, -944f, Smallest, Levels);
            int count = 1 << (Levels - 1);
            stream._fine = LandMesh.NearRoutes(land, -1024f, -944f, Smallest, count, count);
            return stream;
        }

        /// <summary>
        /// Keeps the finest ground under a body until <see cref="LetGo"/>, wherever the truck goes and wherever the body rolls: a trailer that was left, whatever else may stand or move away
        /// from the player. When this comes back the ground at that place is there, so call it before the body is put there. Calling it again for the same body moves its place.
        /// A body that is destroyed is let go by itself.
        /// </summary>
        public void Hold(Rigidbody body, Vector3 at)
        {
            int i = _held.IndexOf(body);
            if (i < 0) { _held.Add(body); _heldAt.Add((at.x, at.z)); }
            else _heldAt[i] = (at.x, at.z);
            Choose(true, _chosen ? _at : follow.position);
            if (Under(at) == 0) return;
            Tidy();
            Physics.SyncTransforms();
        }

        public void LetGo(Rigidbody body)
        {
            int i = _held.IndexOf(body);
            if (i < 0) return;
            _held.RemoveAt(i);
            _heldAt.RemoveAt(i);
            _chosen = false; // chosen again in the next step
        }

        /// <summary>How many bodies keep ground.</summary>
        public int Holds => _held.Count;

        /// <summary>Finishes the ground that has to be there round a place now.</summary>
        /// <returns>How many squares were not there yet.</returns>
        private int Under(Vector3 p)
        {
            int late = 0;
            for (int corner = 0; corner < 4; corner++)
            {
                float dx = (corner & 1) == 0 ? -Must : Must, dz = corner < 2 ? -Must : Must;
                if (!_cells.TryGetValue(_tree.At(p.x + dx, p.z + dz), out Cell cell) || cell.Stage == Stage.Ready) continue;
                Complete(cell);
                _open.Remove(cell);
                late++;
            }
            return late;
        }

        /// <summary>Loads everything that is wanted now and comes back when it is there.</summary>
        public void Finish()
        {
            Choose(true, follow.position);
            for (int i = _open.Count - 1; i >= 0; i--) Complete(_open[i]);
            _open.RemoveAll(c => c.Stage == Stage.Ready);
            _hurries = false;
            Tidy();
        }

        /// <summary>Loads the squares with colliders round a place where the truck will be put at once, and comes back when they are there. The rest of the picture follows.</summary>
        public void Ready(Vector3 at)
        {
            var clock = Stopwatch.StartNew();
            Choose(true, at);
            foreach (Cell cell in _open) if (cell.Id.Level == 0 && cell.Stage == Stage.Waiting) Step(cell); // all threads at once
            foreach (Cell cell in _open) if (cell.Id.Level == 0) Complete(cell);
            _open.RemoveAll(c => c.Stage == Stage.Ready);
            _hurries = true;
            Tidy();
            Physics.SyncTransforms(); // rays are sent out before the next step
            LastReady = (float)clock.Elapsed.TotalMilliseconds;
        }

        private void FixedUpdate()
        {
            Vector3 p = follow.position;
            Choose(Rolled(), p);
            int late = Under(p);
            foreach (Rigidbody body in _held) late += Under(body.position);
            if (late == 0) return;
            Late += late;
            Tidy();
        }

        private void Update()
        {
            _watch.Restart();
            Choose(false, follow.position);
            bool changed = false;
            float most = _hurries ? Mathf.Max(budget, hurried) : budget;
            int working = 0;
            foreach (Cell c in _open) if (c.Work != null && !c.Work.IsCompleted) working++;
            for (int i = 0; i < _open.Count; i++)
            {
                Cell cell = _open[i];
                if (cell.Work != null && !cell.Work.IsCompleted) continue;
                bool hands = cell.Stage == Stage.Shaping || cell.Stage == Stage.Baking || cell.Stage == Stage.Shaped; // something for this thread
                if (hands && _watch.Elapsed.TotalMilliseconds > most) continue;
                if (cell.Stage != Stage.Baking && working >= AtOnce) continue;
                Step(cell);
                if (cell.Work != null) working++;
                if (cell.Stage != Stage.Ready) continue;
                _open.RemoveAt(i--);
                changed = true;
            }
            if (changed) Tidy();
            if (!_hurries) Worst = Mathf.Max(Worst, (float)_watch.Elapsed.TotalMilliseconds);
            else if (_open.Count == 0) _hurries = false;
        }

        /// <summary>One of the bodies that keep ground has gone further since the last choice, or is no more.</summary>
        private bool Rolled()
        {
            bool rolled = false;
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                if (_held[i] == null) { _held.RemoveAt(i); _heldAt.RemoveAt(i); rolled = true; continue; }
                Vector3 now = _held[i].position;
                float dx = now.x - _heldAt[i].X, dz = now.z - _heldAt[i].Z;
                if (dx * dx + dz * dz < Moved * Moved) continue;
                _heldAt[i] = (now.x, now.z);
                rolled = true;
            }
            return rolled;
        }

        private void Choose(bool anyway, Vector3 p)
        {
            if (_chosen && !anyway && (p - _at).sqrMagnitude < Moved * Moved) return;
            _chosen = true;
            _at = p;
            _tree.Choose(p.x, p.z, _wanted, _heldAt);
            foreach (Cell cell in _cells.Values) cell.Wanted = false;
            foreach (CellId id in _wanted)
            {
                if (_cells.TryGetValue(id, out Cell cell)) { cell.Wanted = true; continue; }
                _cells[id] = cell = new Cell { Id = id, Wanted = true };
                _open.Add(cell);
            }
            // Nobody waits for these any more. What a thread is busy with is thrown away when it is done.
            for (int i = _open.Count - 1; i >= 0; i--)
            {
                Cell cell = _open[i];
                if (cell.Wanted || (cell.Work != null && !cell.Work.IsCompleted)) continue;
                _open.RemoveAt(i);
                Drop(cell);
            }
            _open.Sort(_nearest ??= (a, b) => _tree.Distance(a.Id, _at.x, _at.z, _heldAt).CompareTo(_tree.Distance(b.Id, _at.x, _at.z, _heldAt)));
            Tidy();
        }

        /// <summary>One step on the way of a square. Those for other threads are only begun.</summary>
        private void Step(Cell cell)
        {
            if (cell.Work != null && cell.Work.IsFaulted) throw cell.Work.Exception;
            cell.Work = null;
            switch (cell.Stage)
            {
                case Stage.Waiting:
                    cell.Stage = Stage.Shaping;
                    cell.Shape = _shapes.Count > 0 ? _shapes.Pop() : new LandMesh.Shape((int)Smallest);
                    if (forest != null && cell.Id.Level <= WorldForest.Coarsest) cell.Trees = forest.Take(cell.Id.Level);
                    cell.Work = Run(_make ??= c => Make((Cell)c), cell);
                    break;
                case Stage.Shaping:
                case Stage.Shaped:
                    Hand(cell);
                    cell.Stage = Stage.Ready;
                    if (cell.Id.Level > 0 || cell.Empty) { Made++; break; }
                    cell.Stage = Stage.Baking;
                    cell.Work = Run(Bake, cell.Mesh.GetInstanceID());
                    break;
                case Stage.Baking:
                    cell.Piece.Collider.sharedMesh = cell.Mesh;
                    cell.Piece.Collider.enabled = true;
                    if (cell.Piece.Collider.sharedMesh != cell.Mesh) Debug.LogError($"Large land: {cell.Id} has no collider, mesh {(cell.Mesh == null ? "gone" : "there")}.");
                    if (cell.Trees != null) forest.Plant(cell.Trees);
                    cell.Stage = Stage.Ready;
                    Made++;
                    break;
            }
        }

        /// <summary>As Task.Run, without a new delegate each time.</summary>
        private static Task Run(Action<object> what, object with) => Task.Factory.StartNew(what, with, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);

        private void Complete(Cell cell)
        {
            while (cell.Stage != Stage.Ready)
            {
                cell.Work?.Wait();
                Step(cell);
            }
        }

        private void Make(Cell cell)
        {
            CellId id = cell.Id;
            (float x, float z) = _tree.Corner(id);
            float size = _tree.Size(id.Level);
            if (id.Level == 0)
            {
                bool Rough(int cx, int cz) => cx < 0 || cz < 0 || cx >= _fine.GetLength(0) || cz >= _fine.GetLength(1) || !_fine[cx, cz];
                LandMesh.Make(land, solid, x, z, size, _fine[id.X, id.Z] ? 1f : 4f, Rough(id.X - 1, id.Z), Rough(id.X + 1, id.Z), Rough(id.X, id.Z - 1), Rough(id.X, id.Z + 1), cell.Shape);
                if (cell.Trees != null) forest.Grow(cell.Trees, cell.Shape, x, z, size, _fine[id.X, id.Z] ? 1f : 4f);
            }
            else
            {
                float step = size / 16f;
                LandMesh.Make(land, solid, x, z, size, step, false, false, false, false, cell.Shape);
                if (cell.Trees != null) forest.Grow(cell.Trees, cell.Shape, x, z, size, step);
                Skirt(cell.Shape, 17, step * 0.6f);
            }
            cell.Empty = cell.Shape.Triangles.Count == 0;
        }

        /// <summary>A strip that hangs down from the edges, so that no gap shows beside a square of another coarseness.</summary>
        private static void Skirt(LandMesh.Shape shape, int n, float down)
        {
            if (shape.Triangles.Count == 0) return;
            int first = shape.Count;
            shape.Count += 4 * n; // there is room: these squares have a quarter of the points of a fine one
            for (int side = 0; side < 4; side++)
            for (int i = 0; i < n; i++)
            {
                int top = side == 0 ? i : side == 1 ? (n - 1) * n + i : side == 2 ? i * n : i * n + n - 1, low = first + side * n + i;
                shape.Vertices[low] = shape.Vertices[top] + Vector3.down * down;
                shape.Normals[low] = shape.Normals[top];
                shape.Colors[low] = shape.Colors[top];
                if (i == 0) continue;
                int before = side == 0 || side == 1 ? top - 1 : top - n;
                bool turned = side == 0 || side == 3; // seen from outside
                if (turned) LandMesh.Two(shape.Triangles, before, top, low, before, low, low - 1);
                else LandMesh.Two(shape.Triangles, before, low, top, before, low - 1, low);
            }
        }

        private void Hand(Cell cell)
        {
            if (cell.Trees != null && cell.Trees.Items.Count == 0) { forest.Fell(cell.Trees); cell.Trees = null; }
            if (cell.Empty) { Return(cell); return; }
            Piece piece = _free.Count > 0 ? _free.Pop() : New();
            (float x, float z) = _tree.Corner(cell.Id);
            piece.Object.transform.localPosition = new Vector3(x, 0f, z);
            var mesh = new Mesh { name = "Land" }; // never one that was used before: see docs/plans/large-map.md
            piece.Mesh = mesh;
            piece.Filter.sharedMesh = mesh;
            mesh.SetVertices(cell.Shape.Vertices, 0, cell.Shape.Count);
            mesh.SetNormals(cell.Shape.Normals, 0, cell.Shape.Count);
            mesh.SetColors(cell.Shape.Colors, 0, cell.Shape.Count);
            mesh.SetTriangles(cell.Shape.Triangles, 0, true);
            Return(cell);
            cell.Mesh = mesh;
            cell.Piece = piece;
        }

        /// <summary>The numbers of a square are in its mesh now, or nobody wants them.</summary>
        private void Return(Cell cell)
        {
            if (cell.Shape != null && _shapes.Count < Spare) _shapes.Push(cell.Shape);
            cell.Shape = null;
        }

        private Piece New()
        {
            var o = new GameObject("Land", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            o.transform.SetParent(transform, false);
            var piece = new Piece { Object = o, Filter = o.GetComponent<MeshFilter>(), Picture = o.GetComponent<MeshRenderer>(), Collider = o.GetComponent<MeshCollider>() };
            piece.Picture.sharedMaterial = material;
            piece.Picture.enabled = piece.Collider.enabled = false;
            return piece;
        }

        /// <summary>A square that is not wanted any more stays until all that take its place are there; only then they are shown.</summary>
        private void Tidy()
        {
            _gone.Clear();
            foreach (Cell old in _cells.Values)
            {
                if (old.Wanted || old.Stage != Stage.Ready || keep) continue;
                bool replaced = true;
                foreach (CellId id in _wanted) if (id.Overlaps(old.Id) && _cells[id].Stage != Stage.Ready) { replaced = false; break; }
                if (replaced) _gone.Add(old);
            }
            foreach (Cell old in _gone) Drop(old);
            foreach (Cell cell in _cells.Values)
            {
                if (cell.Piece == null || cell.Stage != Stage.Ready) continue;
                bool shown = true;
                if (cell.Wanted) foreach (Cell other in _cells.Values) if (!other.Wanted && other.Stage == Stage.Ready && other.Id.Overlaps(cell.Id)) { shown = keep; break; }
                if (cell.Piece.Picture.enabled == shown) continue;
                cell.Piece.Picture.enabled = shown;
                if (cell.Trees != null) forest.Show(cell.Trees, shown);
            }
        }

        private void Drop(Cell cell)
        {
            _cells.Remove(cell.Id);
            Return(cell);
            if (cell.Trees != null) forest.Fell(cell.Trees);
            cell.Trees = null;
            if (cell.Piece == null) return;
            cell.Piece.Picture.enabled = cell.Piece.Collider.enabled = false;
            cell.Piece.Collider.sharedMesh = null;
            Destroy(cell.Piece.Mesh);
            _free.Push(cell.Piece);
        }

        private void OnDestroy()
        {
            foreach (Cell cell in _cells.Values) try { cell.Work?.Wait(); } catch (AggregateException e) { Debug.LogException(e); }
            foreach (Cell cell in _cells.Values) if (cell.Piece != null) Destroy(cell.Piece.Mesh);
        }
    }
}
