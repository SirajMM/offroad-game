#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Ruts along the routes, <see cref="RouteRuts"/>, in the real game: as deep as the wheels sank, none on hard ground, easier to roll in the second time, and gone from
    /// the driving when they are off. How a truck drives with them is tested by all other parts with "ruts-" before their name.
    /// </summary>
    internal static class RutCheck
    {
        private const float Start = 26f, Seconds = 9f;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            check.Report("ruts on the routes are switched off", truck.Ruts == null, "");
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Land land = Object.FindFirstObjectByType<RouteGuide>().land;
            Route Of(string id) => System.Array.Find(land.Routes, r => r.Id == id);
            var clock = truck.gameObject.AddComponent<StepStart>();
            truck.gameObject.AddComponent<StepEnd>().start = clock;
            Time.timeScale = 5f;

            string keys = Options.Keys;
            bool wanted = RouteRuts.Wanted;
            Options.Keys = "RutTest.";
            Options.Forget();
            RouteRuts.Wanted = true;
            RouteRuts ruts = RouteRuts.Add(new GameObject("Ruts"), truck);
            bool before = truck.Ruts != null;
            Options.Set(Option.Ruts, 1);
            bool chosen = truck.Ruts != null;
            Options.Set(Option.Ruts, 0);
            check.Report("the setting switches them, and they are off until somebody asks", !before && chosen && truck.Ruts == null, $"{before}, {chosen}, {truck.Ruts != null}");
            Options.Forget();
            Options.Keys = keys;
            RouteRuts.Wanted = wanted;

            Route forest = Of("forest-track"), ledge = Of("ridge-ledge"), sand = Of("sand-pit");
            var drive = new Trip();
            yield return Follow(truck, clock, forest, null, drive); // pays for the compiler
            yield return Follow(truck, clock, forest, null, drive);
            (float far, Vector3 end, float cost) off = (drive.Far, truck.transform.position, drive.Mean);
            yield return Look(folder, "ruts-off", truck);

            ruts.Use(true);
            ruts.GetComponent<RutPicture>().Wrong = 0;
            yield return Follow(truck, clock, forest, ruts.Store, drive);
            (float far, int pieces, float apart, float cost, int made) first = (drive.Far, ruts.Store.Count, drive.Apart, drive.Mean, drive.Made);
            yield return Follow(truck, clock, forest, ruts.Store, drive);
            (float far, float cost, int made) second = (drive.Far, drive.Mean, drive.Made);
            yield return Look(folder, "ruts-on", truck);
            Debug.Log($"DRIVECHECK ruts on wet earth, {Seconds:0} s at the same throttle: {off.far:0.00} m without, {first.far:0.00} m the first time, {second.far:0.00} m the second; {off.cost * 1000f:0}, {first.cost * 1000f:0}, {second.cost * 1000f:0} µs a step; {first.made}, {second.made} objects made");
            check.Report("the wheels leave ruts as deep as they sank", first.pieces > 5 && drive.Deepest > 0.02f && first.apart < 0.006f, $"{first.pieces} pieces, {drive.Deepest * 100f:0.0} cm at most, a wheel and its rut {first.apart * 1000f:0.0} mm apart at most");
            check.Report("the truck rolls more easily in ruts that are there", first.far >= off.far && second.far >= first.far && second.far < off.far * 1.25f, $"{off.far:0.00}, {first.far:0.00}, {second.far:0.00} m");
            check.Report("driving in known ruts makes no garbage", second.made < 8, $"{second.made} objects");
            var picture = ruts.GetComponent<RutPicture>();
            check.Report("the ground shows them", picture != null && picture.enabled && picture.Written > 5, picture == null ? "no picture" : $"{picture.Written} pieces written");

            ruts.Use(false);
            yield return Follow(truck, clock, forest, null, drive);
            check.Report("switched off, the same drive is as without them", Mathf.Abs(drive.Far - off.far) < 0.01f && (truck.transform.position - off.end).magnitude < 0.02f, $"{drive.Far:0.0000} and {off.far:0.0000} m");

            ruts.Use(true);
            int known = ruts.Store.Count;
            yield return Follow(truck, clock, ledge, null, drive);
            check.Report("gravel keeps none", ruts.Store.Count == known && drive.Far > 10f, $"{ruts.Store.Count - known} new pieces in {drive.Far:0} m");
            ruts.Use(false);
            yield return Follow(truck, clock, sand, null, drive);
            float plain = drive.Far;
            ruts.Use(true);
            yield return Follow(truck, clock, sand, ruts.Store, drive);
            check.Report("sand keeps deeper ones", drive.Deepest > 0.06f && drive.Apart < 0.006f, $"{drive.Deepest * 100f:0.0} cm at most, a wheel and its rut {drive.Apart * 1000f:0.0} mm apart at most, {plain:0.0} m without ruts, {drive.Far:0.0} m with them");
            yield return Look(folder, "ruts-sand", truck);
            // Over the end of the picture and back: what it held there before must never show.
            float quick = 0f;
            for (int leg = 0; leg < 3; leg++)
            {
                forest.Sample(Start, out float x, out float y, out float z, out _, out _);
                truck.MoveTo(new Vector3(x + leg * 51.2f, y + 60f, z), 0f);
                var body = truck.GetComponent<Rigidbody>();
                for (int i = 0; i < 60; i++)
                {
                    body.linearVelocity = new Vector3(leg == 1 ? 20f : 0f, 0f, 25f);
                    yield return new WaitForFixedUpdate();
                    yield return null;
                    quick = Mathf.Max(quick, truck.transform.position.z - z);
                }
            }
            check.Report("the ground never shows tracks of another place", picture.Wrong == 0, $"wrong in {picture.Wrong} pictures, driving, set down 51.2 m on, and flying {quick:0} m at 25 m/s");
            ruts.Use(false);
            Object.DestroyImmediate(ruts.gameObject);
            yield return Kept(check, folder, truck, clock, forest);
        }

        /// <summary>The ruts have to be there again after a restart, whole or not at all, and gone in a new game.</summary>
        private static IEnumerator Kept(DriveCheck check, string folder, TruckController truck, StepStart clock, Route forest)
        {
            (bool on, string where) = (SavedProgress.On, SavedProgress.Folder);
            string own = Path.Combine(folder, "ruts-kept");
            if (Directory.Exists(own)) Directory.Delete(own, true);
            Directory.CreateDirectory(own);
            (SavedProgress.On, SavedProgress.Folder) = (true, own);
            RouteRuts Open() { RouteRuts r = RouteRuts.Add(new GameObject("Ruts"), truck); r.Use(true); return r; }
            void Shut(RouteRuts r) { r.Use(false); Object.DestroyImmediate(r.gameObject); }
            var trip = new Trip();
            RouteRuts ruts = Open();
            yield return Follow(truck, clock, forest, ruts.Store, trip);
            ruts.Save(false);
            int pictures = 0;
            for (float until = Time.realtimeSinceStartup + 5f; ruts.LastSave.Letters == 0 && Time.realtimeSinceStartup < until; pictures++) yield return null;
            double held = ruts.LastSave.Took;
            // The first copy of a session also has the editor translate the code. What the copying costs shows in a store with as many open pieces as there may be.
            var full = new RutStore(1);
            for (int lane = 0; full.Open < RutStore.Usual && lane < 40; lane++) for (float z = 0f; z < 100f; z += 0.05f) full.Roll(lane * 2f, z, lane * 2f, z + 0.05f, 0f, 1f, 0.12f, 0.55f, 0.4f, false);
            var copy = new RutStore.Copy();
            var watch = new System.Diagnostics.Stopwatch();
            double[] slowest = new double[2], whole = new double[2]; // the first time it also makes the room
            for (int time = 0; time < 2; time++)
            {
                for (int from = 0; from >= 0;)
                {
                    watch.Restart();
                    from = full.Take(copy, from, RouteRuts.AtOnce);
                    slowest[time] = System.Math.Max(slowest[time], watch.Elapsed.TotalMilliseconds);
                }
            }
            for (int time = 0; time < 2; time++) { if (time == 0) copy = new RutStore.Copy(); watch.Restart(); full.Take(copy); whole[time] = watch.Elapsed.TotalMilliseconds; }
            check.Report("saving ruts does not hold up the game", slowest[0] < 1.0 && slowest[1] < 1.0 && ruts.LastSave.Letters > 0, $"{full.Open} pieces open: a picture waits {slowest[0]:0.000} ms at most, the next time {slowest[1]:0.000}; all at once {whole[0]:0.000} and {whole[1]:0.000}; the first save of this session {held:0.000} ms in one of {pictures} pictures, packed on another thread in {ruts.LastSave.Packed:0.00} ms, {ruts.LastSave.Letters} letters, {ruts.Store.Count} pieces");
            ruts.Save(true);
            byte[] first = ruts.Store.Write();
            ruts.Store.Roll(500f, 0f, 500f, 3f, 0f, 1f, 0.1f, truck.tyre.Radius, truck.tyre.Width);
            byte[] second = ruts.Store.Write();
            Shut(ruts);
            ruts = Open();
            check.Report("after a restart the ruts are there again, to the bit", Same(ruts.Store.Write(), second) && !Same(first, second), $"{ruts.Store.Count} pieces, {second.Length} bytes");
            ruts.Save(true);
            Shut(ruts);
            string main = Path.Combine(own, "ruts.save");
            byte[] bad = File.ReadAllBytes(main);
            bad[bad.Length / 2] ^= 4;
            File.WriteAllBytes(main, bad);
            ruts = Open();
            check.Report("a damaged file brings the ruts of the save before", Same(ruts.Store.Write(), first), $"{ruts.Store.Count} pieces");
            ruts.StartOver();
            Shut(ruts);
            ruts = Open();
            check.Report("a new game has whole ground, and the old ruts are kept as a copy", ruts.Store.Count == 0 && Directory.GetFiles(own, "ruts-before-*.save").Length == 1, $"{ruts.Store.Count} pieces");
            ruts.StartOver();
            Shut(ruts);
            (SavedProgress.On, SavedProgress.Folder) = (on, where);
        }

        private static bool Same(byte[] a, byte[] b) => System.MemoryExtensions.SequenceEqual<byte>(a, b);

        internal class Trip { public float Far, Apart, Deepest, Mean; public int Made; }

        /// <summary>From the same place along a route with the same throttle, steering for a point ahead on it.</summary>
        internal static IEnumerator Follow(TruckController truck, StepStart clock, Route route, RutStore store, Trip trip)
        {
            route.Sample(Start, out float x, out float y, out float z, out float dx, out float dz);
            // From nothing each time: engine, wheels and steering too, or the same drive is never the same.
            var place = new Vector3(x, y, z);
            Quaternion turn = Quaternion.Euler(0f, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, 0f);
            truck.Restore(place, turn, System.Array.Empty<float>());
            string problem = truck.SetDown(place, turn);
            if (problem != null) Debug.Log($"DRIVECHECK tracks {route.Id}: {problem}");
            truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
            truck.SteerInput = 0f;
            var step = new WaitForFixedUpdate();
            for (float t = 0f; t < 2f; t += Time.fixedDeltaTime) yield return step;
            Vector3 was = truck.transform.position;
            float along = Start;
            (trip.Far, trip.Apart, trip.Deepest) = (0f, 0f, 0f);
            clock.Clear();
            for (float t = 0f; t < Seconds; t += Time.fixedDeltaTime)
            {
                yield return step;
                Vector3 now = truck.transform.position;
                along += Vector3.Dot(now - was, new Vector3(dx, 0f, dz));
                trip.Far += new Vector2(now.x - was.x, now.z - was.z).magnitude;
                was = now;
                route.Sample(along, out _, out _, out _, out dx, out dz);
                route.Sample(along + 8f, out x, out _, out z, out _, out _);
                Vector3 to = truck.transform.InverseTransformPoint(new Vector3(x, now.y, z));
                truck.SteerInput = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg / 25f, -1f, 1f);
                // To the bit is asked by the scripted drive of VehicleCheck; here the engine starts from a slightly different place each time.
                truck.Input = new DriverInput { Drive = 0.8f, AllWheelDrive = true, DiffLock = true, Mode = route.Id == "sand-pit" ? GearMode.Low : GearMode.Auto };
                if (store == null) continue;
                for (int i = 0; i < truck.WheelCount; i++)
                {
                    WheelState w = truck.WheelState(i);
                    if (!w.Grounded || w.Ground.SinkDepth <= 0f) continue;
                    Vector3 under = truck.WheelMiddle(i) - truck.transform.up * truck.tyre.Radius;
                    float deep = store.Depth(under.x, under.z);
                    trip.Deepest = Mathf.Max(trip.Deepest, deep);
                    trip.Apart = Mathf.Max(trip.Apart, w.Sink - deep); // it may be deeper from the wheel before
                }
            }
            clock.Freeze(true);
            (trip.Mean, trip.Made) = (clock.Mean, clock.Made);
            truck.Input = new DriverInput { Handbrake = true, Mode = GearMode.Neutral };
            for (float t = 0f; t < 2f; t += Time.fixedDeltaTime) yield return step;
        }

        /// <summary>From behind, low over the tracks, and from above beside the truck.</summary>
        /// <summary>For what is ordered anew for every picture, such as plants on trial: without a window Unity forgets it before the camera draws.</summary>
        public static System.Action BeforePicture;

        private static IEnumerator Look(string folder, string name, TruckController truck)
        {
            for (int i = 0; i < 40; i++) yield return null;
            Camera game = Camera.main;
            if (game == null || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
            // The camera of the game itself, because what is drawn round it follows it.
            var follow = game.GetComponent<TruckCamera>();
            follow.enabled = false;
            var target = new RenderTexture(1600, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var copy = new Texture2D(1600, 720, TextureFormat.RGB24, false);
            Transform t = truck.transform;
            for (int view = 0; view < 2; view++)
            {
                Vector3 at = t.position - t.forward * (view == 0 ? 11f : 7f) + Vector3.up * (view == 0 ? 2.2f : 4.5f) + t.right * (view == 0 ? 0.6f : 3f);
                game.transform.SetPositionAndRotation(at, Quaternion.LookRotation(t.position - t.forward * (view == 0 ? 3f : 5.5f) - at));
                for (int i = 0; i < 20; i++) yield return null;
                game.targetTexture = target;
                BeforePicture?.Invoke();
                game.Render();
                game.targetTexture = null;
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, 1600, 720), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, $"{name}-{view}.png"), copy.EncodeToPNG());
            }
            follow.enabled = true;
            Object.Destroy(copy);
            target.Release();
        }
    }
}
#endif
