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
            _all.Clear();
            for (float x = -1024f; x < 1024f; x += 32f) for (float z = -944f; z < 1104f; z += 32f) _planting.In(x, z, 32f, _all);
            int rocks = _all.Count(p => p.Rock);
            check.Report("a forest stands along 900 m of road", _all.Count > 1500 && rocks > 100, $"{_all.Count - rocks} trees and {rocks} rocks");

            yield return Pictures();
            foreach (float along in new[] { 1990f, 2250f, 2600f }) yield return Standing(along);
            yield return Along();
            yield return Cable();
            yield return Trunk();
            Time.timeScale = 1f;
            Object.Destroy(_target);
            Object.Destroy(_copy);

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

        /// <summary>The truck drives against a trunk.</summary>
        private static IEnumerator Trunk()
        {
            Plant target = default;
            Quaternion toward = Quaternion.identity;
            float best = float.MaxValue;
            foreach (Plant plant in _all.Where(q => !q.Rock))
            {
                for (int side = 0; side < 8; side++)
                {
                    Quaternion turn = Quaternion.Euler(0f, side * 45f, 0f);
                    Vector3 middle = new Vector3(plant.X, 0f, plant.Z) - turn * Vector3.forward * 8f;
                    if (_all.Any(o => !(o.X == plant.X && o.Z == plant.Z) && Vector3.Distance(new Vector3(o.X, 0f, o.Z), middle) < 8f)) continue;
                    float rough = 0f, y = WorldCheck._land.Height(plant.X, plant.Z);
                    for (float d = 2f; d < 16f; d += 2f) { Vector3 q = new Vector3(plant.X, 0f, plant.Z) - turn * Vector3.forward * d; rough = Mathf.Max(rough, Mathf.Abs(WorldCheck._land.Height(q.x, q.z) - y)); }
                    if (rough >= best) continue;
                    (best, target, toward) = (rough, plant, turn);
                }
            }
            var foot = new Vector3(target.X, WorldCheck._land.Height(target.X, target.Z), target.Z);
            Put(foot - toward * Vector3.forward * 11f + 1.4f * Vector3.up, toward);
            _stream.Finish();
            _body.isKinematic = false;
            var step = new WaitForFixedUpdate();
            for (int i = 0; i < 200; i++) { _truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            float fastest = 0f, closest = float.MaxValue;
            for (int i = 0; i < 800; i++)
            {
                _truck.Input = new DriverInput { Drive = 0.6f, AllWheelDrive = true };
                yield return step;
                fastest = Mathf.Max(fastest, _truck.Speed);
                Vector3 way = _truck.transform.InverseTransformPoint(foot);
                closest = Mathf.Min(closest, way.z);
            }
            _check.Report("the truck is stopped by a trunk", fastest > 1f && closest > 1.5f && closest < 4.5f && _truck.Speed < 1f, $"up to {fastest * 3.6f:0} km/h, trunk {closest:0.0} m ahead of its middle at last, then {_truck.Speed * 3.6f:0.0} km/h; ground within {best:0.0} m");
            _body.isKinematic = true;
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

            // The camera stands still and the truck goes on: what jumps in the picture when squares change?
            Vector3 stand = Road(1900f, out Quaternion look);
            view.transform.SetPositionAndRotation(stand + look * new Vector3(0f, 9f, -12.5f), look * Quaternion.Euler(6f, 0f, 0f));
            float jump = 0f, soil = 0f, at = 0f;
            Color32[] last = null, plain = null;
            float shift = 0f;
            var heights = new Dictionary<long, float>();
            for (float a = 1900f; a < 2020f; a += 5f)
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
                    if (heights.TryGetValue(key, out float was)) shift = Mathf.Max(shift, Mathf.Abs(was - i.Foot.y));
                    heights[key] = i.Foot.y;
                }
                if (last != null)
                {
                    float change = Changed(last, now);
                    soil = Mathf.Max(soil, Changed(plain, ground));
                    if (change > jump) { (jump, at) = (change, a); }
                }
                (last, plain) = (now, ground);
            }
            _check.Report("how much jumps when squares change is known", jump < 100f, $"at most {jump:0.0} % of the points in 5 m, at {at:0} m, and {soil:0.0} % with bare land; a tree moves up or down by at most {shift:0.00} m, together with its ground");
            _forest.enabled = true;
        }
    }
}
#endif
