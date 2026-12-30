using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Offroad
{
    /// <summary>
    /// On trial, for the large map: trees and rocks that come and go with the squares of <see cref="WorldStream"/>, with the shapes and materials of
    /// the test track. On the finest squares each has a collider and an anchor for the winch, taken from a store and given back. Pictures are drawn in
    /// groups, without an object for each; how detailed one is follows from its distance alone. docs/plans/forest-stream.md.
    /// </summary>
    [DefaultExecutionOrder(200)] // when the camera stands where it will look from
    public class WorldForest : MonoBehaviour
    {
        /// <summary>The coarsest squares with trees. Coarser ones begin at 384 m, where the last trees have gone.</summary>
        public const int Coarsest = 2; // _stands has one store for each
        private const float End = 376f, Fade = 50f; // m from the truck; there they shrink to nothing
        private const int AtOnce = 511; // of one shape in one order, Unity's limit with two matrices each

        /// <summary>What grows on one square.</summary>
        public class Stand
        {
            public readonly List<Item> Items = new List<Item>();
            public readonly List<Post> Posts = new List<Post>();
            internal readonly List<Plant> Plants = new List<Plant>();
            internal int Level;
            internal float Away; // from the eye, squared, by its first tree
        }

        public struct Item
        {
            public Matrix4x4 Matrix;
            public Vector3 Foot;
            public Quaternion Turn;
            public float Size;
            public int Kind;
            public bool Rock;
        }

        /// <summary>What wheels and winch find of a tree or rock.</summary>
        public class Post
        {
            public GameObject Object;
            public WinchAnchor Anchor;
            public int Store; // 0 for trees, then one for each kind of rock
        }

        /// <summary>One shape, once for what can throw a shadow into the picture and once for what cannot.</summary>
        private struct Group { public Mesh Mesh; public Material Material; public List<Matrix4x4> Places; public bool Shadows; }
        private const int Kinds = Planting.TreeKinds * 4 + Planting.RockKinds * 2;

        /// <summary>What the squares are chosen round; trees fade out by their distance from it.</summary>
        public Transform follow;
        public Planting planting;
        public Winch winch;
        public Camera view;
        /// <summary>For comparing: false draws a shadow of everything, wherever it is.</summary>
        public bool sparing = true;
        /// <summary>Trees smaller than this part of the picture's height get the shape for far away. 0: none.</summary>
        public float far = 0.11f;
        /// <summary>The crowns of trees differ in width by up to a sixth, so that not all look alike.</summary>
        public bool varied = true;
        /// <summary>Near squares are drawn first, so that the graphics chip need not paint what they hide. False for comparing: in the order they came.</summary>
        public bool nearFirst = true;
        /// <summary>For comparing: nothing further away is drawn, m.</summary>
        public float only = float.MaxValue;
        /// <summary>For comparing: false draws no shadow at all.</summary>
        public bool shadows = true;

        private readonly Stack<Post>[] _store = new Stack<Post>[1 + Planting.RockKinds];
        // Of squares that have gone, for the next ones of the same size: a large one has many times more trees, and its lists would have to grow each time.
        private readonly Stack<Stand>[] _stands = { new Stack<Stand>(), new Stack<Stand>(), new Stack<Stand>() };
        private readonly List<Post> _held = new List<Post>(); // the cable is round it while its square has gone
        private readonly List<Stand> _shown = new List<Stand>();
        /// <summary>Of all squares that are shown now.</summary>
        public IReadOnlyList<Stand> Shown => _shown;
        private readonly Plane[] _sides = new Plane[6];
        private readonly Group[] _groups = new Group[Kinds * 2];
        private readonly Mesh[] _hulls = new Mesh[Planting.RockKinds];
        private Material _rock, _bough, _trunk;
        private Surface _stone;

        // For the test.
        public int Posts { get; private set; }
        public int Standing { get; private set; }
        public int Drawn { get; private set; }
        public long Triangles { get; private set; }
        public int Orders { get; private set; }

        public static WorldForest Begin(Planting planting, TrackLook look, Surface stone, Winch winch, Camera view)
        {
            var forest = new GameObject("Large land, trees").AddComponent<WorldForest>();
            (forest.planting, forest.winch, forest.view, forest._stone, forest._bough, forest._trunk) = (planting, winch, view, stone, look.bough, look.trunk);
            for (int i = 0; i < forest._store.Length; i++) forest._store[i] = new Stack<Post>();
            void Set(int at, Mesh mesh, Material material)
            {
                for (int s = 0; s < 2; s++) forest._groups[at + s * Kinds] = new Group { Mesh = mesh, Material = material, Places = new List<Matrix4x4>(AtOnce), Shadows = s == 0 };
            }
            Scenery.Firs(new System.Random(11), out Mesh[] trunks, out Mesh[] needles, out Mesh[] plain); // the same four as on the test track
            for (int i = 0; i < Planting.TreeKinds; i++) { Set(i * 4, trunks[i], look.trunk); Set(i * 4 + 1, needles[i], look.bough); Set(i * 4 + 2, plain[i], look.bough); Set(i * 4 + 3, Scenery.FarFir(60 + i), look.bough); }
            forest._rock = new Material(look.rock) { enableInstancing = true };
            for (int i = 0; i < Planting.RockKinds; i++)
            {
                Set(Planting.TreeKinds * 4 + i * 2, Scenery.RockShape(new System.Random(900 + i), 1f, 3, out var outside), forest._rock);
                Set(Planting.TreeKinds * 4 + i * 2 + 1, Scenery.RockShape(new System.Random(900 + i), 1f, 1, out _), forest._rock);
                forest._hulls[i] = Scenery.Hull(outside);
                Physics.BakeMesh(forest._hulls[i].GetInstanceID(), true);
            }
            return forest;
        }

        /// <summary>An empty stand for a new square. <see cref="Fell"/> takes it back.</summary>
        internal Stand Take(int level) => _stands[level].Count > 0 ? _stands[level].Pop() : new Stand { Level = level };

        /// <summary>Fills a stand with what is on a piece of land, on the ground as it is drawn. Any thread.</summary>
        internal void Grow(Stand stand, LandMesh.Shape ground, float x, float z, float size, float step)
        {
            planting.In(x, z, size, stand.Plants);
            int n = Mathf.RoundToInt(size / step);
            foreach (Plant p in stand.Plants)
            {
                float y = ground.Height(p.X - x, p.Z - z, step, n);
                var foot = new Vector3(p.X, p.Rock ? y - p.Size * 0.12f : y - 0.25f, p.Z);
                Quaternion turn = p.Rock ? Quaternion.Euler(0f, p.Turn, 0f) : Quaternion.Euler(p.LeanX, p.Turn, p.LeanZ);
                stand.Items.Add(new Item { Foot = foot, Turn = turn, Size = p.Size, Kind = p.Kind, Rock = p.Rock, Matrix = Matrix4x4.TRS(foot, turn, Vector3.one * p.Size) });
            }
        }

        /// <summary>Gives everything on a square its collider.</summary>
        internal void Plant(Stand stand)
        {
            foreach (Item item in stand.Items)
            {
                int held = _held.Count - 1;
                while (held >= 0 && _held[held].Object.transform.position != item.Foot) held--;
                if (held >= 0) { stand.Posts.Add(_held[held]); _held.RemoveAt(held); continue; }
                int store = item.Rock ? 1 + item.Kind : 0;
                Post post = _store[store].Count > 0 ? _store[store].Pop() : New(store);
                Transform t = post.Object.transform;
                t.SetPositionAndRotation(item.Foot, item.Turn);
                t.localScale = Vector3.one * item.Size;
                if (item.Rock)
                {
                    post.Anchor.height = item.Size * 0.25f;
                    post.Anchor.enabled = item.Size >= 1.2f; // a small one would be pulled out
                }
                else post.Anchor.radius = 0.225f * item.Size;
                post.Object.SetActive(true);
                stand.Posts.Add(post);
                Standing++;
            }
        }

        private Post New(int store)
        {
            Posts++;
            var o = new GameObject(store == 0 ? "Fir" : "Rock");
            o.SetActive(false);
            o.transform.SetParent(transform, false);
            var post = new Post { Object = o, Store = store };
            if (store == 0)
            {
                var trunk = o.AddComponent<CapsuleCollider>(); // as on the test track
                (trunk.radius, trunk.height, trunk.center) = (0.22f, 8f, Vector3.up * 3.5f);
                post.Anchor = o.AddComponent<WinchAnchor>();
                post.Anchor.solid = trunk;
                post.Anchor.height = 1f;
                return post;
            }
            var hull = o.AddComponent<MeshCollider>();
            hull.convex = true;
            hull.sharedMesh = _hulls[store - 1];
            o.AddComponent<SurfaceZone>().surface = _stone;
            post.Anchor = o.AddComponent<WinchAnchor>();
            post.Anchor.solid = hull;
            return post;
        }

        /// <summary>Together with the ground of its square.</summary>
        internal void Show(Stand stand, bool shown)
        {
            if (shown) _shown.Add(stand); else _shown.Remove(stand);
        }

        /// <summary>The square goes. What the winch holds on to stays until it lets go.</summary>
        internal void Fell(Stand stand)
        {
            foreach (Post post in stand.Posts) if (winch != null && winch.Anchor == post.Anchor) _held.Add(post); else Store(post);
            stand.Posts.Clear();
            stand.Items.Clear();
            stand.Plants.Clear();
            _shown.Remove(stand);
            _stands[stand.Level].Push(stand);
        }

        private void Store(Post post)
        {
            post.Object.SetActive(false);
            post.Object.transform.position = 1000f * Vector3.down; // out of reach of a winch that still has it in a list
            _store[post.Store].Push(post);
            Standing--;
        }

        private void Update()
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                if (winch.Anchor == _held[i].Anchor) continue;
                Store(_held[i]);
                _held.RemoveAt(i);
            }
        }

        private void LateUpdate() => Draw();

        /// <summary>Orders all pictures for this frame.</summary>
        public void Draw()
        {
            if (view == null || follow == null) return;
            foreach (Group g in _groups) g.Places.Clear();
            Vector3 eye = view.transform.position, truck = follow.position;
            GeometryUtility.CalculateFrustumPlanes(view, _sides);
            float shade = QualitySettings.renderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset own ? own.shadowDistance
                : GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset usual ? usual.shadowDistance : 0f;
            // As the levels of the test track: by the part of the picture's height that a tree of 10 m takes.
            float full = 10f * QualitySettings.lodBias / (2f * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad));
            Drawn = 0;
            if (nearFirst) Sort(eye);
            foreach (Stand stand in _shown)
                foreach (Item item in stand.Items)
                {
                    float dx = item.Foot.x - truck.x, dz = item.Foot.z - truck.z, out2 = dx * dx + dz * dz;
                    if (out2 >= End * End) continue;
                    float away = Vector3.Distance(eye, item.Foot), high = item.Rock ? item.Size : 10f * item.Size;
                    if (away > only) continue;
                    if (away > shade + 15f && !In(item.Foot + Vector3.up * high * 0.5f, high * 0.6f)) continue; // near ones may throw a shadow into the picture
                    Matrix4x4 at = item.Matrix;
                    if (out2 > (End - Fade) * (End - Fade))
                    {
                        float part = (End - Mathf.Sqrt(out2)) / Fade;
                        for (int c = 0; c < 3; c++) at.SetColumn(c, at.GetColumn(c) * part);
                    }
                    Drawn++;
                    float share = full * item.Size / Mathf.Max(away, 0.1f);
                    int set = sparing && away > shade + 30f ? Kinds : 0;
                    if (item.Rock) { _groups[set + Planting.TreeKinds * 4 + item.Kind * 2 + (share > 0.36f ? 0 : 1)].Places.Add(at); continue; }
                    if (share > 0.07f) _groups[set + item.Kind * 4].Places.Add(at);
                    if (varied)
                    {
                        float wide = Wide(item.Size);
                        at.SetColumn(0, at.GetColumn(0) * wide);
                        at.SetColumn(2, at.GetColumn(2) * wide);
                    }
                    _groups[set + item.Kind * 4 + (share > 0.18f ? 1 : share > far ? 2 : 3)].Places.Add(at);
                }
            Triangles = 0;
            Orders = 0;
            var bounds = new Bounds(truck, new Vector3(2f * End + 50f, 600f, 2f * End + 50f));
            foreach (Group g in _groups)
            {
                Triangles += g.Places.Count * (long)(g.Mesh.GetIndexCount(0) / 3);
                var order = new RenderParams(g.Material) { worldBounds = bounds, shadowCastingMode = g.Shadows && shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true };
                for (int first = 0; first < g.Places.Count; first += AtOnce, Orders++)
                    Graphics.RenderMeshInstanced(order, g.Mesh, 0, g.Places, Mathf.Min(AtOnce, g.Places.Count - first), first);
            }
        }

        /// <summary>For comparing: puts the squares into some order.</summary>
        public void Mix(int seed)
        {
            var random = new System.Random(seed);
            for (int i = _shown.Count - 1; i > 0; i--) { int with = random.Next(i + 1); (_shown[i], _shown[with]) = (_shown[with], _shown[i]); }
        }

        /// <summary>From one picture to the next the order hardly changes, so this has little to do.</summary>
        private void Sort(Vector3 eye)
        {
            foreach (Stand s in _shown) s.Away = s.Items.Count > 0 ? (s.Items[0].Foot - eye).sqrMagnitude : float.MaxValue;
            for (int i = 1; i < _shown.Count; i++)
            {
                Stand s = _shown[i];
                int to = i;
                while (to > 0 && _shown[to - 1].Away > s.Away) { _shown[to] = _shown[to - 1]; to--; }
                _shown[to] = s;
            }
        }

        // From its size alone, whatever is loaded.
        private static float Wide(float size) => 1f + (Mathf.Repeat(size * 977f, 1f) - 0.5f) / 3f;

        /// <summary>Adds the trees that are shown round a place.</summary>
        internal void Near(Vector3 place, float reach, List<Crown> into)
        {
            foreach (Stand stand in _shown)
                foreach (Item item in stand.Items)
                    if (!item.Rock && Crown.Close(item.Foot, place, reach)) into.Add(Crown.Fir(item.Foot, item.Size, varied ? Wide(item.Size) : 1f));
        }

        /// <summary>Draws all trees with other materials, such as those that give way before the truck. Null: with their own.</summary>
        public void Wear(Material bough, Material trunk)
        {
            for (int i = 0; i < _groups.Length; i++)
                if (i % Kinds < Planting.TreeKinds * 4) _groups[i].Material = i % Kinds % 4 == 0 ? trunk != null ? trunk : _trunk : bough != null ? bough : _bough;
        }

        /// <summary>For the test: needles of a tree, 0 near, 1 plain, 2 far.</summary>
        public Mesh Needles(int kind, int how) => _groups[kind * 4 + 1 + how].Mesh;

        private bool In(Vector3 middle, float radius)
        {
            foreach (Plane side in _sides) if (side.GetDistanceToPoint(middle) < -radius) return false;
            return true;
        }

        private void OnDestroy()
        {
            foreach (Group g in _groups) Destroy(g.Mesh);
            foreach (Mesh hull in _hulls) Destroy(hull);
            Destroy(_rock);
        }
    }
}
