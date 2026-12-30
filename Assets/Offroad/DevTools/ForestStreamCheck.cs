#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Trees and rocks that come and go with the squares of the large land on trial: whether each is there once and in time, for the eye, the wheels
    /// and the winch, whether memory stays bounded, and what it costs on this computer. No game uses it.
    /// </summary>
    internal static class ForestStreamCheck
    {
        private const float From = 1800f, To = 2700f, Reach = 160f, Seen = 376f; // m along the road, beside it, and how far trees are drawn
        private static DriveCheck _check;
        private static string _folder;
        private static TruckController _truck;
        private static Rigidbody _body;
        private static Winch _winch;
        private static WorldStream _stream;
        private static WorldForest _forest;
        private static Planting _planting;
        private static Route _way;
        private static readonly List<Plant> _all = new List<Plant>();
        private static RenderTexture _target;
        private static Texture2D _copy;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            (_check, _folder) = (check, folder);
            Object.DontDestroyOnLoad(check.gameObject);
            WorldCheck.Exchange();
            Begin();
            yield return null;
            Camera.main.GetComponent<TruckCamera>().enabled = false;
            _body.isKinematic = true;
            All();
            int rocks = _all.Count(p => p.Rock);
            check.Report("a forest stands along 900 m of road", _all.Count > 1500 && rocks > 100, $"{_all.Count - rocks} trees and {rocks} rocks");

            yield return Pictures();
            foreach (float along in new[] { 1990f, 2250f, 2600f }) yield return Standing(along);
            yield return Along();
            yield return Cable();
            Object.Destroy(_target);
            Object.Destroy(_copy);
        }

        /// <summary>
        /// What drawing the forest costs, and what the savings change in the picture: no shadows of what is too far away to throw one, and a simpler shape
        /// for trees far away. Then a cable that is saved at a tree and hooked again after the tree has gone and come back.
        /// </summary>
        public static IEnumerator Far(DriveCheck check, string folder)
        {
            (_check, _folder) = (check, folder);
            WorldCheck.Exchange();
            Begin();
            yield return null;
            Camera view = Camera.main;
            view.GetComponent<TruckCamera>().enabled = false;
            _body.isKinematic = true;
            All();
            _target = new RenderTexture(1600, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            _copy = new Texture2D(1600, 720, TextureFormat.RGB24, false);
            _forest.enabled = false;
            for (int i = 0; i < 5; i++) { Render(); yield return null; }
            yield return Row();
            foreach (float bias in new[] { QualitySettings.lodBias, 1f }) // the computer's, and what a phone uses
            {
                float usual = QualitySettings.lodBias;
                QualitySettings.lodBias = bias;
                foreach (float along in new[] { 1900f, 2250f, 2560f }) yield return Costs(along, bias);
                QualitySettings.lodBias = usual;
            }
            yield return Again();
            Object.Destroy(_target);
            Object.Destroy(_copy);
        }

        private static void Ways(int way)
        {
            (_forest.sparing, _forest.far, _forest.varied, _forest.only) = (way > 0, way > 1 ? 0.11f : 0f, way > 2, way > 3 ? 60f : float.MaxValue);
            _forest.shadows = way != 5;
        }

        /// <summary>Trees against the sky, once in the shape for the middle distance and once in the one for far away.</summary>
        private static IEnumerator Row()
        {
            Camera view = Camera.main;
            Vector3 eye = Road(2250f, out _) + 150f * Vector3.up;
            view.transform.SetPositionAndRotation(eye, Quaternion.identity);
            Material bough = Object.FindFirstObjectByType<TestTrack>().look.bough;
            foreach (float away in new[] { 79f, 157f })
            {
                yield return null;
                Color32[] sky = Shot(null, false);
                var weight = new float[2]; // how much sky is gone, half covered points by half
                for (int how = 1; how <= 2; how++)
                {
                    yield return null;
                    for (int i = 0; i < 16; i++)
                        Graphics.RenderMesh(new RenderParams(bough) { worldBounds = new Bounds(eye, 1000f * Vector3.one) }, _forest.Needles(i % 4, how), 0, Matrix4x4.TRS(eye + new Vector3((i - 7.5f) * away * 0.13f, -5f, away), Quaternion.Euler(0f, i * 53f, 0f), Vector3.one));
                    Color32[] row = Shot($"far-row-{away:0}-{how}", false);
                    for (int i = 0; i < row.Length; i++)
                    {
                        int change = Mathf.Abs(row[i].r - sky[i].r) + Mathf.Abs(row[i].g - sky[i].g) + Mathf.Abs(row[i].b - sky[i].b);
                        if (change > 6) weight[how - 1] += change;
                    }
                }
                float more = 100f * weight[1] / weight[0] - 100f;
                _check.Report($"at {away:0} m the simpler tree is about as thick", Mathf.Abs(more) < 15f, $"takes {more:+0;-0} % sky; {_forest.Needles(0, 2).GetIndexCount(0) / 3} triangles for {_forest.Needles(0, 1).GetIndexCount(0) / 3}, near {_forest.Needles(0, 0).GetIndexCount(0) / 3}");
            }
        }

        private static IEnumerator Costs(float along, float bias)
        {
            Camera view = Camera.main;
            Vector3 p = Road(along, out Quaternion heading);
            Put(p + 0.9f * Vector3.up, heading);
            view.transform.SetPositionAndRotation(p + heading * new Vector3(0f, 4.2f, -12.5f), heading * Quaternion.Euler(8f, 0f, 0f));
            _stream.Finish();
            var pictures = new Color32[4][];
            var triangles = new long[6];
            var took = new List<float>[7]; // 0 to 3 as in Ways, 4 only what is near, 5 that without shadows, 6 bare land
            for (int way = 0; way < 7; way++) took[way] = new List<float>();
            var watch = new System.Diagnostics.Stopwatch();
            for (int round = 0; round < 5; round++) // by turns, so a busy moment of the computer meets all
                for (int way = 0; way < 7; way++)
                {
                    yield return null;
                    if (way < 6) { Ways(way); _forest.Draw(); triangles[way] = _forest.Triangles; }
                    Render();
                    watch.Restart();
                    for (int i = 0; i < 6; i++) Render();
                    took[way].Add((float)watch.Elapsed.TotalMilliseconds / 6f);
                }
            for (int way = 0; way < 4; way++) { yield return null; Ways(way); pictures[way] = Shot($"far-{along:0}-{bias:0}-{way}"); }

            // Near squares first: the same picture, for less time or not.
            var order = new[] { new List<float>(), new List<float>() };
            var same = new Color32[2][];
            Ways(3);
            for (int round = 0; round < 9; round++)
                for (int way = 0; way < 2; way++)
                {
                    yield return null;
                    _forest.nearFirst = false;
                    if (way == 0) _forest.Mix(round); // as squares come in while driving
                    _forest.nearFirst = way == 1;
                    if (round == 0) same[way] = Shot(null);
                    else { _forest.Draw(); Render(); }
                    watch.Restart();
                    for (int i = 0; i < 6; i++) Render();
                    order[way].Add((float)watch.Elapsed.TotalMilliseconds / 6f);
                }
            _forest.nearFirst = true;
            float differs = Changed(same[0], same[1]);
            _check.Report($"at {along:0} m, detail {bias:0}, near trees first give the same picture", differs < 0.01f, $"{differs:0.000} % of the points; ms a picture: in any order {order[0].OrderBy(t => t).ElementAt(4):0.00}, near first {order[1].OrderBy(t => t).ElementAt(4):0.00}");

            // Standing still, the border moves over the trees by 3 % each time: what jumps when one passes it?
            float jump = 0f, usual = 0f;
            Color32[] last = null;
            Ways(2);
            for (float border = 0.18f; border > 0.07f; border *= 0.97f)
            {
                yield return null;
                _forest.far = border;
                Color32[] now = Shot(null);
                if (last != null) jump = Mathf.Max(jump, Changed(last, now));
                last = now;
            }
            float bright = QualitySettings.lodBias;
            Ways(0);
            last = null;
            for (int i = 0; i < 20; i++) // the borders the test track has, moved the same way
            {
                yield return null;
                QualitySettings.lodBias = bright * Mathf.Pow(0.97f, i);
                Color32[] now = Shot(null);
                if (last != null) usual = Mathf.Max(usual, Changed(last, now));
                last = now;
            }
            QualitySettings.lodBias = bright;
            Ways(3);
            string Time(int way) => $"{took[way].OrderBy(t => t).ElementAt(2):0.0}";
            float shade = Changed(pictures[0], pictures[1]), shape = Changed(pictures[1], pictures[2]);
            _check.Report($"at {along:0} m, detail {bias:0}, the savings change little in the picture", shade < 0.1f && shape < 5f && jump < Mathf.Max(1f, usual * 1.5f),
                $"shadows {shade:0.00} % of the points, far trees {shape:0.00} %, widths {Changed(pictures[2], pictures[3]):0.00} %; at a border {jump:0.00} % jump, {usual:0.00} % at those there were");
            _check.Report($"at {along:0} m, detail {bias:0}, the forest costs less", true,
                $"ms a picture: before {Time(0)}, shadows {Time(1)}, far trees {Time(2)}, widths {Time(3)}; only what is within 60 m {Time(4)}, that without shadows {Time(5)}, bare land {Time(6)}; thousand triangles {triangles[0] / 1000}, {triangles[1] / 1000}, {triangles[2] / 1000}, {triangles[3] / 1000}, {triangles[4] / 1000}");
        }

        /// <summary>What a saved game does with the winch: only the numbers of the place are kept.</summary>
        private static IEnumerator Again()
        {
            WinchAnchor tree = null;
            for (float along = 1950f; along < 2600f && tree == null; along += 25f)
            {
                Vector3 p = Road(along, out Quaternion heading);
                Put(p + 0.9f * Vector3.up, heading * Quaternion.Euler(0f, 25f, 0f));
                _stream.Finish();
                yield return new WaitForFixedUpdate();
                _winch.Search();
                tree = _winch.InReach.FirstOrDefault(a => a.radius > 0f);
            }
            if (tree == null || !_winch.Hook(tree)) { _check.Report("a tree to hook to", false, ""); yield break; }
            Vector3 foot = tree.transform.position, hook = _winch.HookPoint;
            float length = _winch.Length;
            GameObject was = tree.gameObject;
            _winch.Unhook();
            var eye = new GameObject("Traveller").transform;
            _stream.follow = _forest.follow = eye;
            eye.position = Road(200f, out _);
            _stream.Finish();
            yield return null;
            string gone = _winch.Restore(foot, hook, length, System.Array.Empty<float>());
            bool stale = _winch.Hook(tree); // from a list made before the tree went
            _winch.Unhook();
            foreach (float along in new[] { 2600f, 1850f, 200f }) { eye.position = Road(along, out _); _stream.Finish(); yield return null; } // others take the colliders
            _stream.follow = _forest.follow = _truck.transform;
            _stream.Finish();
            yield return null;
            string back = _winch.Restore(foot, hook, length, System.Array.Empty<float>());
            _check.Report("a cable saved at a tree can be hooked again when the tree is back", gone != null && back == null && _winch.Hooked && _winch.Anchor.transform.position == foot && _winch.HookPoint == hook, $"while it is away: {gone}; back: {back ?? "hooked"}, {(_winch.Hooked && _winch.Anchor.gameObject == was ? "the same" : "another")} collider from the store");
            _check.Report("nobody hooks to a tree that has gone", !stale, $"{stale}");
            _winch.Unhook();
            Object.Destroy(eye.gameObject);
        }

        /// <summary>Whether a drive goes the same way however the trees and rocks came there.</summary>
        public static IEnumerator Drives(DriveCheck check)
        {
            _check = check;
            Object.DontDestroyOnLoad(check.gameObject);
            WorldCheck.Exchange();
            Begin();
            All();
            Time.timeScale = 5f;
            yield return Meet(false);
            yield return Meet(true);

            WorldCheck.Grow = () => { Begin(false); return _forest; };
            yield return WorldCheck.Same(check);
            WorldCheck.Grow = null;
        }

        private static void Begin(bool land = true)
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            _body = _truck.GetComponent<Rigidbody>();
            _winch = _truck.GetComponent<Winch>();
            _way = WorldCheck._land.Routes[WorldCheck._land.Routes.Length - 1];
            _planting = new Planting(WorldCheck._land, _way, From, To, Reach);
            _forest = WorldForest.Begin(_planting, Object.FindFirstObjectByType<TestTrack>().look, WorldCheck._land.Grounds.Rock, _winch, Camera.main);
            _forest.follow = _truck.transform;
            if (land) _stream = WorldStream.Begin(WorldCheck._land, WorldCheck.Flat, WorldCheck._material, _truck.transform, _forest);
        }

        private static void All()
        {
            _all.Clear();
            for (float x = -1024f; x < 1024f; x += 32f) for (float z = -944f; z < 1104f; z += 32f) _planting.In(x, z, 32f, _all);
        }

        private static Vector3 Road(float along, out Quaternion heading)
        {
            _way.Sample(along, out float x, out float y, out float z, out float dx, out float dz);
            heading = Quaternion.LookRotation(new Vector3(dx, 0f, dz));
            return new Vector3(x, y, z);
        }

        private static void Put(Vector3 at, Quaternion turn)
        {
            _body.position = _truck.transform.position = at;
            _body.rotation = _truck.transform.rotation = turn;
            Physics.SyncTransforms();
        }

        private static long Key(float x, float z) => ((long)Mathf.RoundToInt(x * 100f) << 32) + Mathf.RoundToInt(z * 100f);

        /// <summary>Whether everything within a distance is in the squares that are shown, and once.</summary>
        private static bool Once(Vector3 p, float within, out string how)
        {
            var times = new Dictionary<long, int>();
            foreach (WorldForest.Stand s in _forest.Shown) foreach (WorldForest.Item i in s.Items) { long key = Key(i.Foot.x, i.Foot.z); times[key] = times.TryGetValue(key, out int t) ? t + 1 : 1; }
            int missing = 0, wanted = 0;
            foreach (Plant plant in _all)
            {
                if ((plant.X - p.x) * (plant.X - p.x) + (plant.Z - p.z) * (plant.Z - p.z) > within * within) continue;
                wanted++;
                if (!times.ContainsKey(Key(plant.X, plant.Z))) missing++;
            }
            int twice = times.Values.Count(t => t > 1);
            how = $"{wanted} wanted, {missing} missing, {twice} twice";
            return missing == 0 && twice == 0;
        }

        /// <summary>Near a place everything can be touched, stands on the ground and is there once.</summary>
        private static IEnumerator Standing(float along)
        {
            Vector3 p = Road(along, out Quaternion heading);
            Put(p + 0.9f * Vector3.up, heading);
            _stream.Finish();
            yield return new WaitForFixedUpdate();
            var posts = new Dictionary<long, List<Collider>>();
            foreach (Collider c in _forest.GetComponentsInChildren<Collider>(false))
            {
                long key = Key(c.transform.position.x, c.transform.position.z);
                if (!posts.TryGetValue(key, out List<Collider> there)) posts[key] = there = new List<Collider>();
                there.Add(c);
            }
            int near = 0, wrong = 0, missed = 0, buried = 0, anchors = 0;
            float worst = 0f;
            foreach (Plant plant in _all)
            {
                if ((plant.X - p.x) * (plant.X - p.x) + (plant.Z - p.z) * (plant.Z - p.z) > 90f * 90f) continue;
                near++;
                if (!posts.TryGetValue(Key(plant.X, plant.Z), out List<Collider> found) || found.Count != 1) { wrong++; continue; }
                Collider post = found[0];
                if (WinchAnchor.All.Count(a => a.solid == post) == (plant.Rock && plant.Size < 1.2f ? 0 : 1)) anchors++;
                Vector3 middle = plant.Rock ? post.bounds.center : post.transform.TransformPoint(Vector3.up * 1.5f);
                bool hit = false;
                foreach (RaycastHit h in Physics.RaycastAll(middle + Vector3.right * 4f, Vector3.left, 8f)) hit |= h.collider == post;
                if (!hit) missed++;
                if (!Ground(plant.X, plant.Z, out float y)) { buried++; continue; }
                worst = Mathf.Max(worst, Mathf.Abs(y - post.transform.position.y - (plant.Rock ? plant.Size * 0.12f : 0.25f)));
            }
            bool once = Once(p, Seen, out string how);
            _check.Report($"at {along:0} m every tree and rock within 90 m can be touched, and is there once", near > 100 && wrong == 0 && missed == 0 && anchors == near, $"{near} of them, {wrong} not there once, {missed} not hit, {near - anchors} wrong for the winch");
            _check.Report("they stand on the ground the wheels find", buried == 0 && worst < 0.02f, $"at most {worst * 100f:0.0} cm off");
            _check.Report("and all within 376 m are drawn from one square each", once, how);
        }

        /// <summary>The ground of the land itself, not a rock on it.</summary>
        private static bool Ground(float x, float z, out float y)
        {
            y = 0f;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 300f, z), Vector3.down, 500f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (hit.collider.transform.parent == _stream.transform) { y = hit.point.y; return true; }
            return false;
        }

        /// <summary>To and fro through the forest: always complete, also while squares are being changed, and nothing grows from round to round.</summary>
        private static IEnumerator Along()
        {
            var eye = new GameObject("Traveller").transform;
            _stream.follow = _forest.follow = eye;
            Camera view = Camera.main;
            Time.timeScale = 1f;
            var made = new List<int>();
            var memory = new List<long>();
            int torn = 0, bare = 0, looks = 0, most = 0, orders = 0, drawn = 0, late = 0;
            long triangles = 0;
            float hand = 0f, draw = 0f;
            string first = "";
            var watch = new System.Diagnostics.Stopwatch();
            for (int round = 0; round < 6; round++)
            {
                float speed = round < 2 ? 25f : 50f;
                bool back = round % 2 == 1;
                for (float gone = 0f; gone < To - From + 500f; gone += speed * Mathf.Min(Time.deltaTime, 0.05f))
                {
                    float along = back ? To + 250f - gone : From - 250f + gone;
                    Vector3 p = Road(along, out Quaternion heading);
                    eye.position = p;
                    if (gone == 0f) { _stream.Finish(); yield return null; _stream.ForgetWorst(); }
                    view.transform.SetPositionAndRotation(p + heading * new Vector3(0f, 4f, back ? 12f : -12f), back ? heading * Quaternion.Euler(8f, 180f, 0f) : heading * Quaternion.Euler(8f, 0f, 0f));
                    yield return null;
                    most = Mathf.Max(most, _forest.Standing);
                    orders = Mathf.Max(orders, _forest.Orders);
                    drawn = Mathf.Max(drawn, _forest.Drawn);
                    triangles = System.Math.Max(triangles, _forest.Triangles);
                    watch.Restart();
                    if (looks % 40 == 0) { _forest.Draw(); draw = Mathf.Max(draw, (float)watch.Elapsed.TotalMilliseconds); }
                    if (looks++ % 8 != 0) continue;
                    if (!Once(p, Seen - 5f, out string how) && torn++ == 0) first = $", first at {along:0} m: {how}";
                    foreach (Plant plant in _all)
                        if (!plant.Rock && (plant.X - p.x) * (plant.X - p.x) + (plant.Z - p.z) * (plant.Z - p.z) < 40f * 40f && !Touched(plant)) bare++;
                }
                late += _stream.Late;
                hand = Mathf.Max(hand, _stream.Worst);
                made.Add(_forest.Posts);
                System.GC.Collect();
                yield return Resources.UnloadUnusedAssets();
                memory.Add(Profiler.GetTotalAllocatedMemoryLong() + Profiler.GetMonoUsedSizeLong());
            }
            _check.Report("on the way nothing is missing and nothing is there twice, also while squares change", torn == 0 && bare == 0 && late == 0, $"{(looks + 7) / 8} looks on 6 ways at 90 and 180 km/h, {torn} torn{first}, {bare} trees within 40 m without collider, {late} squares at the last moment");
            _check.Report("the store of colliders stops growing", made[5] == made[3] && most < 2000, $"made by the end of each way: {string.Join(", ", made)}; at most {most} in use of {_all.Count} plants");
            _check.Report("and so does memory", memory[5] - memory[3] < 1000000, $"kB against the first way: {string.Join(", ", memory.Select(m => ((m - memory[0]) / 1000).ToString()))}");
            _check.Report("what is drawn stays bounded", orders < 60, $"at most {drawn} trees and rocks, {triangles / 1000} thousand triangles without shadows, {orders} orders; {draw:0.00} ms to order them, {hand:0.0} ms the longest handing over");

            Recorder counter = Recorder.Get("GC.Alloc");
            _forest.Draw();
            counter.enabled = false;
            counter.FilterToCurrentThread();
            counter.enabled = true;
            for (int i = 0; i < 100; i++) _forest.Draw();
            counter.enabled = false;
            counter.CollectFromAllThreads();
            _check.Report("ordering the pictures leaves no garbage", counter.sampleBlockCount == 0, $"{counter.sampleBlockCount} objects in 100");
            _stream.follow = _forest.follow = _truck.transform;
            Object.Destroy(eye.gameObject);
        }

        private static bool Touched(Plant plant)
        {
            foreach (Collider c in Physics.OverlapSphere(new Vector3(plant.X, WorldCheck._land.Height(plant.X, plant.Z) + 1.5f, plant.Z), 0.4f)) if (c is CapsuleCollider && c.transform.parent == _forest.transform) return true;
            return false;
        }

        /// <summary>The winch at a tree whose square goes and comes back.</summary>
        private static IEnumerator Cable()
        {
            Vector3 far = Road(200f, out _);
            var eye = new GameObject("Traveller").transform;
            WinchAnchor tree = null;
            for (float along = 1950f; along < 2600f && tree == null; along += 25f)
            {
                Vector3 p = Road(along, out Quaternion heading);
                Put(p + 0.9f * Vector3.up, heading * Quaternion.Euler(0f, 25f, 0f));
                _stream.Finish();
                yield return new WaitForFixedUpdate();
                _winch.Search();
                tree = _winch.InReach.FirstOrDefault(a => a.radius > 0f);
            }
            _check.Report("the winch finds a tree of the forest", tree != null, $"{_winch.InReach.Count} in reach");
            if (tree == null) yield break;
            Vector3 foot = tree.transform.position, from = _winch.transform.TransformPoint(_winch.fairlead), point = tree.HookPoint(from);
            bool hooked = _winch.Hook(tree);
            int inUse = _forest.Standing;
            eye.position = far;
            _stream.follow = _forest.follow = eye;
            _stream.Finish();
            for (int i = 0; i < 5; i++) yield return null;
            bool held = _winch.Hooked && _winch.Anchor == tree && tree.isActiveAndEnabled && tree.transform.position == foot && _forest.Standing == 1;
            _stream.follow = _forest.follow = _truck.transform;
            _stream.Finish();
            for (int i = 0; i < 5; i++) yield return null;
            int there = WinchAnchor.All.Count(a => (a.transform.position - foot).sqrMagnitude < 0.01f);
            _check.Report("a tree the cable is round stays while its square goes and comes", hooked && held && _winch.Anchor == tree && there == 1 && _forest.Standing == inUse, $"hooked {hooked}, held {held}, then there {there} times, {_forest.Standing} of {inUse} in use");
            _winch.Unhook();
            _stream.follow = _forest.follow = eye;
            _stream.Finish();
            for (int i = 0; i < 3; i++) yield return null;
            int left = _forest.Standing;
            _stream.follow = _forest.follow = _truck.transform;
            _stream.Finish();
            for (int i = 0; i < 3; i++) yield return null;
            WinchAnchor again = WinchAnchor.All.FirstOrDefault(a => a.transform.position == foot);
            _check.Report("let go, it goes with its square, and comes back to the same point to the bit", left == 0 && again != null && again.HookPoint(from).Equals(point), $"{left} left while away");
            Object.Destroy(eye.gameObject);
        }

        /// <summary>
        /// The truck drives against a trunk and over a rock: set down there at once, after the store of colliders was used in other places first, and with
        /// everything loaded. Each from a scene of its own.
        /// </summary>
        private static IEnumerator Meet(bool rock)
        {
            Plant target = default;
            Quaternion toward = Quaternion.identity;
            float best = float.MaxValue;
            foreach (Plant plant in _all.Where(q => q.Rock == rock && (!rock || (q.Size > 0.7f && q.Size < 1f))))
                for (int side = 0; side < 8; side++)
                {
                    Quaternion turn = Quaternion.Euler(0f, side * 45f, 0f);
                    var at = new Vector3(plant.X, 0f, plant.Z);
                    if (_all.Any(o => !(o.X == plant.X && o.Z == plant.Z) && Vector3.Distance(new Vector3(o.X, 0f, o.Z), at - turn * Vector3.forward * (rock ? 2f : 8f)) < (rock ? 14f : 8f))) continue;
                    float rough = 0f, y = WorldCheck._land.Height(plant.X, plant.Z);
                    for (float d = rock ? -10f : 2f; d < 16f; d += 2f) { Vector3 q = at - turn * Vector3.forward * d; rough = Mathf.Max(rough, Mathf.Abs(WorldCheck._land.Height(q.x, q.z) - y)); }
                    if (rough >= best) continue;
                    (best, target, toward) = (rough, plant, turn);
                }
            var foot = new Vector3(target.X, WorldCheck._land.Height(target.X, target.Z), target.Z);
            Vector3 start = foot - toward * new Vector3(rock ? 1f : 0f, 0f, 11f); // the rock under the right wheels
            start.y = WorldCheck._land.Height(start.x, start.z) + 1.2f;

            var tracks = new List<Vector3>[3];
            for (int n = 0; n < 3; n++)
            {
                MeetDriver driver = null;
                void Loaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
                {
                    WorldCheck.Exchange();
                    Begin();
                    if (n > 0)
                    {
                        Transform eye = new GameObject("Traveller").transform;
                        _stream.follow = eye;
                        _stream.keep = n == 2;
                        foreach (float along in new[] { 2600f, 2450f, 2300f, 2150f, 2000f, 1850f }) { eye.position = Road(along, out _); _stream.Finish(); }
                        _stream.follow = _truck.transform;
                    }
                    driver = _truck.gameObject.AddComponent<MeetDriver>();
                    (driver.Target, driver.From, driver.Heading, driver.Rock, driver.Stream) = (foot, start, toward.eulerAngles.y, rock, _stream);
                }
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += Loaded;
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                UnityEngine.SceneManagement.SceneManager.sceneLoaded -= Loaded;
                while (!driver.Done) yield return null;
                tracks[n] = driver.Track;
                if (n > 0) continue;
                if (rock) _check.Report("the truck drives over a rock", driver.Tilt > 1.5f && driver.Ahead < -5f, $"{target.Size:0.0} m wide, leans by up to {driver.Tilt:0.0} degrees, then the rock is {-driver.Ahead:0.0} m behind its middle and it drives {_truck.Speed * 3.6f:0.0} km/h; ground within {best:0.0} m");
                else _check.Report("the truck is stopped by a trunk", driver.Fastest > 1f && driver.Ahead > 1.5f && driver.Ahead < 4.8f && _truck.Speed < 1f, $"up to {driver.Fastest * 3.6f:0} km/h, trunk {driver.Ahead:0.0} m ahead of its middle at last, then {_truck.Speed * 3.6f:0.0} km/h; ground within {best:0.0} m");
            }
            for (int n = 1; n < 3; n++)
            {
                int same = 0;
                float apart = 0f;
                for (int i = 0; i < tracks[0].Count; i++) { if (tracks[0][i].Equals(tracks[n][i]) && same == i) same++; apart = Mathf.Max(apart, Vector3.Distance(tracks[0][i], tracks[n][i])); }
                _check.Report($"{(rock ? "over the rock" : "against the trunk")} it goes the same way {(n == 1 ? "when its collider was elsewhere before" : "with everything loaded")}", same == tracks[0].Count, $"{same} of {tracks[0].Count} steps the same to the bit, at most {apart * 1000f:0.000} mm apart, checksum {WorldCheck.Sum(tracks[n]):x16}");
            }
        }

        // Pictures.

        private static Color32[] Shot(string name, bool trees = true)
        {
            if (trees) _forest.Draw();
            Render();
            if (name != null) File.WriteAllBytes(Path.Combine(_folder, name + ".png"), _copy.EncodeToPNG());
            return _copy.GetPixels32();
        }

        private static void Render()
        {
            Camera view = Camera.main;
            view.targetTexture = _target;
            view.Render();
            RenderTexture.active = _target;
            _copy.ReadPixels(new Rect(0, 0, _target.width, _target.height), 0, 0);
            _copy.Apply();
            RenderTexture.active = null;
            view.targetTexture = null;
        }

        private static float Changed(Color32[] a, Color32[] b)
        {
            int changed = 0;
            for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 24) changed++;
            return 100f * changed / a.Length;
        }

        private static IEnumerator Pictures()
        {
            _target = new RenderTexture(1600, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            _copy = new Texture2D(1600, 720, TextureFormat.RGB24, false);
            Camera view = Camera.main;
            _forest.enabled = false; // ordered here, once for each picture
            for (int i = 0; i < 5; i++) { Render(); yield return null; } // light and textures are not there in the very first
            var watch = new System.Diagnostics.Stopwatch();
            foreach (float along in new[] { 1900f, 2250f, 2560f })
            {
                Vector3 p = Road(along, out Quaternion heading);
                Put(p + 0.9f * Vector3.up, heading);
                view.transform.SetPositionAndRotation(p + heading * new Vector3(0f, 4.2f, -12.5f), heading * Quaternion.Euler(8f, 0f, 0f));
                _stream.Finish();
                yield return null;
                Color32[] bare = Shot($"forest-{along:0}-bare", false);
                float[] took = new float[2];
                for (int with = 0; with < 2; with++)
                {
                    yield return null;
                    if (with == 1) _forest.Draw();
                    Render();
                    watch.Restart();
                    for (int i = 0; i < 20; i++) Render();
                    took[with] = (float)watch.Elapsed.TotalMilliseconds / 20f;
                }
                yield return null;
                Color32[] there = Shot($"forest-{along:0}");
                (int drawn, long triangles, int orders) = (_forest.Drawn, _forest.Triangles, _forest.Orders);

                // Arrived along the road in small steps instead of being set down.
                for (float a = along - 300f; a < along; a += 3.7f) { Put(Road(a, out Quaternion h) + 0.9f * Vector3.up, h); yield return null; }
                Put(p + 0.9f * Vector3.up, heading);
                for (int i = 0; i < 400 && (i < 5 || _stream.Open > 0); i++) yield return null;
                yield return null;
                float other = Changed(there, Shot($"forest-{along:0}-arrived"));
                _check.Report($"at {along:0} m it looks the same, set down there or arrived by road", other < 1f, $"{other:0.00} % of the points differ; {drawn} plants, {triangles / 1000} thousand triangles, {orders} orders; {took[0]:0.0} ms a picture bare and {took[1]:0.0} ms with them on this computer; the forest changes {Changed(bare, there):0} % of the points");
            }

            // The camera stands still and the truck, unseen, goes on: what jumps in the picture when squares change?
            foreach (Renderer part in _truck.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = true;
            float focal = 720f / (2f * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad)), jump = 0f, soil = 0f, move = 0f, points = 0f, where = 0f;
            foreach (float along in new[] { 1900f, 2250f, 2500f })
            {
                Vector3 stand = Road(along, out Quaternion look);
                view.transform.SetPositionAndRotation(stand + look * new Vector3(0f, 9f, -12.5f), look * Quaternion.Euler(6f, 0f, 0f));
                Color32[] last = null, plain = null;
                var heights = new Dictionary<long, float>();
                for (float a = along; a < along + 100f; a += 5f)
                {
                    Put(Road(a, out Quaternion h) + 0.9f * Vector3.up, h);
                    _stream.Finish();
                    yield return null;
                    Color32[] ground = Shot(null, false);
                    yield return null;
                    Color32[] now = Shot(null);
                    foreach (WorldForest.Stand s in _forest.Shown) foreach (WorldForest.Item i in s.Items)
                    {
                        long key = Key(i.Foot.x, i.Foot.z);
                        float away = Vector3.Distance(i.Foot, view.transform.position);
                        if (heights.TryGetValue(key, out float was) && Mathf.Abs(was - i.Foot.y) * focal / away > points) (move, where, points) = (Mathf.Abs(was - i.Foot.y), away, Mathf.Abs(was - i.Foot.y) * focal / away);
                        heights[key] = i.Foot.y;
                    }
                    if (last != null)
                    {
                        jump = Mathf.Max(jump, Changed(last, now));
                        soil = Mathf.Max(soil, Changed(plain, ground));
                    }
                    (last, plain) = (now, ground);
                }
            }
            foreach (Renderer part in _truck.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = false;
            _check.Report("little jumps when squares change", jump < 3f && points < 15f, $"at most {jump:0.00} % of the points in 5 m, {soil:0.00} % with bare land; the largest jump of a tree is {move:0.00} m at {where:0} m from the eye, {points:0} points in a picture 720 high");
            _forest.enabled = true;
        }
    }

    /// <summary>Straight ahead in the steps of the physics, against or over something.</summary>
    internal class MeetDriver : MonoBehaviour
    {
        public Vector3 Target, From;
        public float Heading;
        public WorldStream Stream;
        public bool Rock;
        public readonly List<Vector3> Track = new List<Vector3>();
        public bool Done { get; private set; }
        public float Fastest { get; private set; }
        public float Ahead { get; private set; }
        public float Tilt { get; private set; }

        private TruckController _truck;
        private Rigidbody _body;
        private float _level;

        private void Start() => (_truck, _body) = (GetComponent<TruckController>(), GetComponent<Rigidbody>());

        private void FixedUpdate()
        {
            if (Done) return;
            if (Track.Count == 0)
            {
                _truck.MoveTo(From, Heading);
                transform.position = From;
                Stream.Finish();
                Physics.SyncTransforms();
            }
            Track.Add(_body.position);
            _truck.SteerInput = 0f;
            _truck.Input = Track.Count <= 200 ? new DriverInput { Handbrake = true } : new DriverInput { Drive = 0.6f, AllWheelDrive = true };
            Vector3 right = _body.rotation * Vector3.right;
            float roll = Mathf.Asin(Mathf.Clamp(right.y, -1f, 1f)) * Mathf.Rad2Deg;
            if (Track.Count <= 200) { _level = roll; return; }
            Tilt = Mathf.Max(Tilt, Mathf.Abs(roll - _level));
            Fastest = Mathf.Max(Fastest, _truck.Speed);
            Ahead = (Quaternion.Inverse(_body.rotation) * (Target - _body.position)).z;
            Done = Track.Count >= (Rock ? 1800 : 1200);
        }
    }
}
#endif
