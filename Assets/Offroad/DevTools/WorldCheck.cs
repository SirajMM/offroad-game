#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Offroad
{
    /// <summary>
    /// The large land on trial, 2 by 2 km in squares that come and go. Whether the wheels find the same ground as on a land that is all there,
    /// whether there is always ground, and what it costs on this computer. No game uses it.
    /// </summary>
    internal static class WorldCheck
    {
        internal static readonly Rect Flat = new Rect(-80f, -50f, 160f, 260f);
        private static DriveCheck _check;
        private static TruckController _truck;
        internal static Land _land;
        private static WorldStream _stream;
        internal static Material _material;
        /// <summary>Makes the trees that come and go with the squares, or null for bare land.</summary>
        internal static System.Func<WorldForest> Grow;

        public static IEnumerator Run(DriveCheck check)
        {
            _check = check;
            Object.DontDestroyOnLoad(check.gameObject);
            double made = Exchange();
            yield return null;
            long before = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            _stream = WorldStream.Begin(_land, Flat, _material, _truck.transform);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            _stream.Finish();
            _check.Report("the land around the truck is there", _stream.Open == 0 && _stream.Pieces > 50, $"numbers of the whole land {made:0.0} s, {_stream.Pieces} squares in {watch.Elapsed.TotalSeconds:0.00} s, {_stream.Vertices / 1000} thousand points, {(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - before) / 1048576f:0} MB with colliders");
            yield return Seams();
            yield return Across();
            yield return Thrown();
            yield return Same(check);
        }

        /// <summary>Puts the large land in the place of the small one. Seconds it took to work out its numbers; 0 when they were there.</summary>
        internal static double Exchange()
        {
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var track = Object.FindFirstObjectByType<TestTrack>();
            _material = track.look.land;
            foreach (MonoBehaviour part in track.GetComponents<MonoBehaviour>()) if (part != track) part.enabled = false; // they know the small land

            // Away with the small land and what stands on it; the flat field stays.
            var old = new List<GameObject>();
            foreach (Transform child in track.transform) if (child.name == "Land" || !Flat.Contains(new Vector2(child.position.x, child.position.z))) old.Add(child.gameObject);
            foreach (MudField mud in Object.FindObjectsByType<MudField>(FindObjectsSortMode.None)) if (!Flat.Contains(new Vector2(mud.transform.position.x, mud.transform.position.z))) old.Add(mud.gameObject);
            foreach (GameObject o in old) { o.SetActive(false); Object.Destroy(o); } // gone at once, not at the end of the picture
            if (_land != null) return 0.0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            _land = Land.CreateWide(track.grounds.Copy());
            return watch.Elapsed.TotalSeconds;
        }

        /// <summary>The ground the rays find is the ground of the land, on both sides of every seam and on it.</summary>
        private static IEnumerator Seams()
        {
            Route way = _land.Routes[_land.Routes.Length - 1];
            float worst = 0f, step = 0f;
            int holes = 0, rays = 0;
            foreach (float along in new[] { 300f, 1200f, 2300f, 3400f, 4500f })
            {
                Put(way, along);
                _stream.Finish();
                yield return new WaitForFixedUpdate();
                Vector3 p = _truck.transform.position;
                CellTree tree = _stream.Tree;
                (float cx, float cz) = tree.Corner(tree.At(p.x, p.z));
                for (float d = -60f; d <= 60f; d += 0.37f)
                    foreach (bool alongX in new[] { true, false })
                        foreach (int line in new[] { -1, 0, 1, 2 })
                        {
                            float last = float.NaN;
                            foreach (float off in new[] { -0.02f, 0f, 0.02f }) // just before, on and just after the seam
                            {
                                float x = alongX ? p.x + d : cx + line * 32f + off, z = alongX ? cz + line * 32f + off : p.z + d;
                                rays++;
                                if (!Ground(x, z, out float y)) { holes++; continue; }
                                if (!float.IsNaN(last)) step = Mathf.Max(step, Mathf.Abs(y - last) - 0.02f * 3f); // 3: as steep as rock gets
                                last = y;
                            }
                        }
                // Where the grid is fine, between its points too.
                for (int i = 0; i < 300; i++)
                {
                    way.Sample(along + (i - 150) * 0.31f, out float x, out _, out float z, out float dx, out float dz);
                    float side = Mathf.Sin(i * 1.7f) * 2f;
                    x += dz * side; z -= dx * side;
                    if (Ground(x, z, out float y)) worst = Mathf.Max(worst, Mathf.Abs(y - _land.Height(x, z))); else holes++;
                }
            }
            _check.Report("there is ground everywhere near the truck, on the seams too", holes == 0, $"{rays} rays, {holes} holes");
            _check.Report("no step at a seam", step < 0.01f, $"at most {Mathf.Max(0f, step) * 1000f:0.0} mm");
            _check.Report("the road is where the land says", worst < 0.06f, $"at most {worst * 100f:0.0} cm off, between points 1 m apart");
        }

        /// <summary>All over the map faster than any truck: is the ground there in time, and what does it cost.</summary>
        private static IEnumerator Across()
        {
            var body = _truck.GetComponent<Rigidbody>();
            var eye = new GameObject("Traveller").transform;
            Route way = _land.Routes[_land.Routes.Length - 1];
            _stream.follow = eye;
            body.isKinematic = true;
            Time.timeScale = 1f;
            foreach (float speed in new[] { 25f, 50f })
            {
                way.Sample(0f, out float x, out _, out float z, out _, out _);
                eye.position = new Vector3(x, 0f, z);
                _stream.Finish();
                yield return null;
                _stream.ForgetWorst();
                int most = 0, frames = 0, bare = 0;
                long points = 0;
                float part = speed < 30f ? 0.4f : 1f, sum = 0f, off = 0f;
                string first = "";
                for (float along = 0f; along < way.Length * part; along += speed * Time.deltaTime)
                {
                    way.Sample(along, out x, out _, out z, out _, out _);
                    eye.position = new Vector3(x, 0f, z);
                    yield return null;
                    frames++;
                    sum += Time.unscaledDeltaTime;
                    most = Mathf.Max(most, _stream.Pieces);
                    points = System.Math.Max(points, _stream.Vertices);
                    if (frames % 10 != 0) continue;
                    if (!Ground(x, z, out float y)) { if (bare++ == 0) first = $", first at {along:0} m: {_stream.Says(x, z)}"; }
                    else off = Mathf.Max(off, Mathf.Abs(y - _land.Height(x, z)));
                }
                _check.Report($"at {speed * 3.6f:0} km/h the ground is always there in time", _stream.Late == 0 && bare == 0 && off < 0.06f, $"{way.Length * part:0} m, {_stream.Made} squares made, {_stream.Late} at the last moment, {bare} times none, at most {off * 100f:0.0} cm off{first}");
                _check.Report("and it stays small", most < 400, $"at most {most} squares and {points / 1000} thousand points; longest handing over {_stream.Worst:0.0} ms on this computer, {frames / sum:0} pictures a second without a window");
            }
            _stream.follow = _truck.transform;
            body.isKinematic = false;
            Object.Destroy(eye.gameObject);
        }

        /// <summary>
        /// The same drive from a fresh scene: twice with squares that come and go, once with all of them there from the start. The first two
        /// say whether a drive can be repeated at all; without that the third would prove nothing.
        /// </summary>
        internal static IEnumerator Same(DriveCheck check)
        {
            _check = check;
            Time.timeScale = 5f;
            var drives = new List<WorldDriver>();
            for (int n = 0; n < 3; n++)
            {
                WorldDriver driver = null;
                bool all = n == 2;
                void Loaded(Scene scene, LoadSceneMode mode)
                {
                    Exchange();
                    _stream = WorldStream.Begin(_land, Flat, _material, _truck.transform, Grow?.Invoke());
                    Route way = _land.Routes[_land.Routes.Length - 1];
                    if (all)
                    {
                        _stream.keep = true;
                        Transform eye = new GameObject("Traveller").transform;
                        _stream.follow = eye;
                        for (float along = WorldDriver.From - 40f; along < WorldDriver.From + WorldDriver.Length + 160f; along += 40f)
                        {
                            way.Sample(along, out float x, out _, out float z, out _, out _);
                            eye.position = new Vector3(x, 0f, z);
                            _stream.Finish();
                        }
                        _stream.follow = _truck.transform;
                    }
                    driver = _truck.gameObject.AddComponent<WorldDriver>();
                    driver.Way = way;
                    driver.Stream = _stream;
                }
                SceneManager.sceneLoaded += Loaded;
                yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
                SceneManager.sceneLoaded -= Loaded;
                while (!driver.Done) yield return null;
                drives.Add(driver);
                if (n == 0)
                {
                    Vector3 p = _truck.transform.position;
                    _check.TakePicture("world-1-truck", p + _truck.transform.rotation * new Vector3(6f, 4f, -13f), p + _truck.transform.forward * 12f);
                    _check.TakePicture("world-2-far", p + new Vector3(0f, 70f, -90f), p + new Vector3(60f, 0f, 200f));
                }
            }
            WorldDriver one = drives[0];
            _check.Report("the truck drives over the seams by itself", one.Arrived && one.Late == 0 && one.Made > 20, $"{WorldDriver.Length:0} m in {one.Track.Count / 100f:0} s, {one.Made} squares made on the way, {one.Late} at the last moment, checksum {Sum(one.Track):x16}");
            Compare("the same drive again goes the same way", one, drives[1]);
            _check.Report("with everything there from the start nothing is made on the way", drives[2].Made == 0, $"{drives[2].Made} squares made");
            Compare("and that drive goes the same way too", one, drives[2]);
        }

        /// <summary>One number for a whole drive, to compare it with that of another version of the game.</summary>
        internal static ulong Sum(System.Collections.Generic.List<Vector3> track)
        {
            ulong sum = 14695981039346656037;
            foreach (Vector3 p in track)
                for (int i = 0; i < 3; i++) sum = unchecked((sum ^ (uint)System.BitConverter.SingleToInt32Bits(p[i])) * 1099511628211);
            return sum;
        }

        private static void Compare(string name, WorldDriver one, WorldDriver other)
        {
            int same = 0, count = Mathf.Min(one.Track.Count, other.Track.Count);
            float apart = 0f;
            for (int i = 0; i < count; i++)
            {
                if (one.Track[i].Equals(other.Track[i]) && same == i) same++; // Equals: to the bit, == forgives a little
                apart = Mathf.Max(apart, Vector3.Distance(one.Track[i], other.Track[i]));
            }
            _check.Report(name, one.Track.Count == other.Track.Count && same == count, $"{same} of {one.Track.Count} and {other.Track.Count} steps the same to the bit, at most {apart * 1000f:0.000} mm apart");
        }

        /// <summary>Set down somewhere else from one step to the next, as after a rescue.</summary>
        private static IEnumerator Thrown()
        {
            Route way = _land.Routes[_land.Routes.Length - 1];
            float deepest = 0f;
            _stream.ForgetWorst();
            foreach (float along in new[] { 600f, 4200f, 1500f, 3000f })
            {
                Put(way, along);
                for (int i = 0; i < 200; i++)
                {
                    _truck.Input = new DriverInput { Handbrake = true };
                    yield return new WaitForFixedUpdate();
                    Vector3 p = _truck.transform.position;
                    deepest = Mathf.Max(deepest, _land.Height(p.x, p.z) - p.y);
                }
            }
            _check.Report("set down far away it does not fall through", deepest < 0.2f, $"{_stream.Late} squares made at once for it, never deeper than {deepest * 100f:0} cm");
        }

        internal static bool Ground(float x, float z, out float y)
        {
            y = 0f;
            bool any = false;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 300f, z), Vector3.down, 500f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<SurfaceZone>() != null && (!any || hit.point.y > y)) { y = hit.point.y; any = true; }
            return any;
        }

        private static void Put(Route way, float along)
        {
            way.Sample(along, out float x, out float y, out float z, out float dx, out float dz);
            _truck.MoveTo(new Vector3(x, y + 0.9f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            _truck.transform.position = new Vector3(x, y + 0.9f, z);
        }
    }

    /// <summary>Follows a stretch of a route by the number of the physics step, never by time or pictures, and keeps where the truck was.</summary>
    [DefaultExecutionOrder(-200)]
    internal class WorldDriver : MonoBehaviour
    {
        public const float From = 2000f, Length = 420f;

        public Route Way;
        public WorldStream Stream;
        public readonly List<Vector3> Track = new List<Vector3>();
        public bool Done { get; private set; }
        public bool Arrived { get; private set; }
        public int Made { get; private set; }
        public int Late { get; private set; }

        private TruckController _truck;
        private Rigidbody _body;
        private float _along = From;
        private int _step;

        private void FixedUpdate()
        {
            if (Done) return;
            if (_step++ == 0)
            {
                _truck = GetComponent<TruckController>();
                _body = GetComponent<Rigidbody>();
                Way.Sample(From, out float x, out float y, out float z, out float dx, out float dz);
                _truck.MoveTo(new Vector3(x, y + 0.9f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
                transform.position = new Vector3(x, y + 0.9f, z);
                Stream.Finish();
                Stream.ForgetWorst();
                Physics.SyncTransforms();
            }
            if (_step <= 200)
            {
                _truck.SteerInput = 0f;
                _truck.Input = new DriverInput { Handbrake = true };
                return;
            }
            Track.Add(_body.position);
            Arrived = _along >= From + Length;
            if (Arrived || _step > 12000)
            {
                Made = Stream.Made;
                Late = Stream.Late;
                Done = true;
                return;
            }
            Vector3 p = _body.position; // where physics has it, not the smoothed picture
            Quaternion turn = _body.rotation;
            float nearest = float.MaxValue, best = _along;
            for (float a = _along - 3f; a < _along + 6f; a += 0.5f)
            {
                Way.Sample(a, out float x, out _, out float z, out _, out _);
                float d = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z);
                if (d < nearest) { nearest = d; best = a; }
            }
            _along = Mathf.Max(_along, best);
            Way.Sample(_along + 6f + _truck.Speed * 0.8f, out float tx, out _, out float tz, out _, out _);
            Vector3 rear = p + turn * new Vector3(0f, 0f, -1.95f), aim = Quaternion.Inverse(turn) * new Vector3(tx - rear.x, 0f, tz - rear.z);
            float wanted = Mathf.Atan(2f * 4.65f * Mathf.Sin(Mathf.Atan2(aim.x, aim.z)) / new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
            _truck.SteerInput = Mathf.Clamp(wanted / 29f, -1f, 1f);
            _truck.Input = new DriverInput { Drive = Mathf.Clamp((11f - _truck.Speed) * 0.6f, -0.5f, 1f), AllWheelDrive = true };
        }
    }
}
#endif
