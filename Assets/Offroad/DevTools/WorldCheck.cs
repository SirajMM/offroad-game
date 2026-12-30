#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using Offroad.Core;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The large land on trial, 2 by 2 km in squares that come and go. Whether the wheels find the same ground as on a land that is all there,
    /// whether there is always ground, and what it costs on this computer. No game uses it.
    /// </summary>
    internal static class WorldCheck
    {
        private static readonly Rect Flat = new Rect(-80f, -50f, 160f, 260f);
        private static DriveCheck _check;
        private static TruckController _truck;
        private static Land _land;
        private static WorldStream _stream;
        private static Material _material;

        public static IEnumerator Run(DriveCheck check)
        {
            _check = check;
            _truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var track = Object.FindFirstObjectByType<TestTrack>();
            _material = track.look.land;
            foreach (MonoBehaviour part in track.GetComponents<MonoBehaviour>()) if (part != track) part.enabled = false; // they know the small land

            // Away with the small land and what stands on it; the flat field stays.
            var old = new List<GameObject>();
            foreach (Transform child in track.transform) if (child.name == "Land" || !Flat.Contains(new Vector2(child.position.x, child.position.z))) old.Add(child.gameObject);
            foreach (MudField mud in Object.FindObjectsByType<MudField>(FindObjectsSortMode.None)) if (!Flat.Contains(new Vector2(mud.transform.position.x, mud.transform.position.z))) old.Add(mud.gameObject);
            foreach (GameObject o in old) Object.Destroy(o);
            yield return null;

            var watch = System.Diagnostics.Stopwatch.StartNew();
            _land = Land.CreateWide(track.grounds.Copy());
            double made = watch.Elapsed.TotalSeconds;
            long before = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            _stream = WorldStream.Begin(_land, Flat, _material, _truck.transform);
            watch.Restart();
            _stream.Finish();
            _check.Report("the land around the truck is there", _stream.Open == 0 && _stream.Pieces > 50, $"numbers of the whole land {made:0.0} s, {_stream.Pieces} squares in {watch.Elapsed.TotalSeconds:0.00} s, {_stream.Vertices / 1000} thousand points, {(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() - before) / 1048576f:0} MB with colliders");

            yield return Seams();
            yield return Across();
            yield return Same();
            yield return Thrown();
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

        /// <summary>The same drive with squares that come and go, and with all of them there from the start.</summary>
        private static IEnumerator Same()
        {
            var one = new List<Vector3>();
            var other = new List<Vector3>();
            Time.timeScale = 5f;
            Route way = _land.Routes[_land.Routes.Length - 1];
            const float From = 2000f, Length = 420f;
            foreach (List<Vector3> track in new[] { one, other })
            {
                if (track == other)
                {
                    _stream.keep = true;
                    for (float along = From - 40f; along < From + Length + 160f; along += 40f)
                    {
                        way.Sample(along, out float x, out float y, out float z, out _, out _);
                        _truck.transform.position = new Vector3(x, y, z);
                        _stream.Finish();
                    }
                }
                Put(way, From);
                _stream.Finish();
                _stream.ForgetWorst();
                yield return Follow(way, From, Length, track);
                if (track == one)
                {
                    _check.Report("the truck drives over the seams by itself", track.Count > 500 && track.Count < 12000 && _stream.Late == 0 && _stream.Made > 20, $"{Length:0} m in {track.Count / 100f:0} s, {_stream.Made} squares made on the way, {_stream.Late} at the last moment");
                    Vector3 p = _truck.transform.position;
                    _check.TakePicture("world-1-truck", p + _truck.transform.rotation * new Vector3(6f, 4f, -13f), p + _truck.transform.forward * 12f);
                    _check.TakePicture("world-2-far", p + new Vector3(0f, 70f, -90f), p + new Vector3(60f, 0f, 200f));
                }
            }
            _stream.keep = false;
            int same = 0, count = Mathf.Min(one.Count, other.Count);
            float apart = 0f;
            for (int i = 0; i < count; i++)
            {
                if (one[i] == other[i] && same == i) same++;
                apart = Mathf.Max(apart, Vector3.Distance(one[i], other[i]));
            }
            _check.Report("and drives the same when all of it was there from the start", one.Count == other.Count && same == count, $"{same} of {count} steps the same to the bit, at most {apart * 1000f:0.000} mm apart");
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

        private static bool Ground(float x, float z, out float y)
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

        private static IEnumerator Follow(Route way, float from, float length, List<Vector3> track)
        {
            Transform t = _truck.transform;
            var body = _truck.GetComponent<Rigidbody>();
            var step = new WaitForFixedUpdate();
            for (int i = 0; i < 200; i++) { _truck.SteerInput = 0f; _truck.Input = new DriverInput { Handbrake = true }; yield return step; }
            float along = from;
            for (int i = 0; along < from + length && i < 12000; i++)
            {
                Vector3 p = body.position; // where physics has it, not the smoothed picture
                Quaternion turn = body.rotation;
                float nearest = float.MaxValue, best = along;
                for (float a = along - 3f; a < along + 6f; a += 0.5f)
                {
                    way.Sample(a, out float x, out _, out float z, out _, out _);
                    float d = (x - p.x) * (x - p.x) + (z - p.z) * (z - p.z);
                    if (d < nearest) { nearest = d; best = a; }
                }
                along = Mathf.Max(along, best);
                way.Sample(along + 6f + _truck.Speed * 0.8f, out float tx, out _, out float tz, out _, out _);
                Vector3 rear = p + turn * new Vector3(0f, 0f, -1.95f), aim = Quaternion.Inverse(turn) * new Vector3(tx - rear.x, 0f, tz - rear.z);
                float wanted = Mathf.Atan(2f * 4.65f * Mathf.Sin(Mathf.Atan2(aim.x, aim.z)) / new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
                _truck.SteerInput = Mathf.Clamp(wanted / 29f, -1f, 1f);
                _truck.Input = new DriverInput { Drive = Mathf.Clamp((11f - _truck.Speed) * 0.6f, -0.5f, 1f), AllWheelDrive = true };
                yield return step;
                track.Add(body.position);
            }
        }
    }
}
#endif
