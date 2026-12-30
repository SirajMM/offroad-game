#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Offroad.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "interface-view", "interface-view-large" and "interface-view-new" (with the new forest): the truck left at many places on both maps, on the roads, beside them and deep in the forest, and how much of it the main menu and the garage show. Counted in the picture itself: the truck
    /// is painted in one colour and drawn once with all there is and once alone. So it knows nothing of how the camera reckons, and finds whatever stands in between.
    /// </summary>
    internal partial class InterfaceCheck
    {
        private struct LeftPlace { public string Name; public Vector3 At; public float Yaw; public bool Deep; }

        private const float Free = 0.95f; // of the truck; from here on it counts as seen
        private Material _paint;
        private RenderTexture _small;
        private Texture2D _copied;

        private IEnumerator MenuViews(string part)
        {
            Shader plain = Shader.Find("Universal Render Pipeline/Unlit");
            if (plain == null) { Report("menu view: there is a shader to paint the truck with", false, ""); yield break; }
            _paint = new Material(plain);
            _paint.SetColor("_BaseColor", Color.magenta);
            _small = new RenderTexture(772, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            _copied = new Texture2D(772, 360, TextureFormat.RGBA32, false);
            bool large = part == "view-large", forest = part == "view-new";
            TyreTrial.Wanted = true;
            Options.Set(Option.LargeMap, large ? 1 : 0);
            Options.Set(Option.NewForest, forest ? 1 : 0);
            Options.Set(Option.LessMovement, 1);
            yield return Load();
            yield return Use(_width, _height, _edge);
            yield return OnMap(large ? "large map" : forest ? "new forest" : "usual map", "menu-" + part);
            Object.Destroy(_paint);
            Object.Destroy(_small);
            Object.Destroy(_copied);
        }

        private IEnumerator OnMap(string map, string file)
        {
            List<LeftPlace> places = LeftAt();
            Report($"menu view, {map}: there are places on roads, beside them and in the forest", places.Count >= 40 && places.Count(p => p.Deep) >= 8 && _screens.Now == Shown.Menu, $"{places.Count}, {places.Count(p => p.Deep)} of them deep in the forest");
            var seen = new List<(float share, string name, bool deep)>();
            var round = new List<float>();
            float jump = 0f, longest = 0f;
            int stuck = 0, shot = 0;
            MenuCamera camera = _screens.Camera;
            Transform eye = Camera.main.transform;
            for (int n = 0; n < places.Count; n++)
            {
                LeftPlace p = places[n];
                yield return Leave(p);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                camera.Begin();
                longest = Mathf.Max(longest, (float)clock.Elapsed.TotalMilliseconds);
                yield return null;
                yield return null;
                float share = Seen();
                seen.Add((share, p.Name, p.Deep));
                if (InSomething(eye.position)) { stuck++; Debug.Log($"DRIVECHECK menu view, {map}, {p.Name}: the lens is in something"); }
                if (share < Free) Glance($"{file}-less-{n:00}");
                if (share < Free) Debug.Log($"DRIVECHECK menu view, {map}, {p.Name}: {share:P0} of the truck is seen, from {Vector3.Distance(eye.position, _screens.truck.transform.position):0.0} m, the camera says {(camera.Clear ? "free" : "not free")}");
                if (n % 14 == 3 || p.Deep && shot < 3)
                {
                    if (p.Deep) shot++;
                    if (Stream != null) Stream.forest.Draw();
                    _screen.Snap($"{file}-{n:00}");
                    GC.Collect(); // its pictures are large
                }
                if (n % 5 != 0) continue;
                // As in the garage: the truck in the middle, turned all the way round by a finger.
                camera.Between(0.52f, 0.45f);
                for (int turn = 0; turn < 90; turn++)
                {
                    Vector3 from = eye.position;
                    yield return null;
                    if (turn > 0) jump = Mathf.Max(jump, (eye.position - from).magnitude);
                    if (turn % 9 == 0) round.Add(Seen());
                    if (turn % 9 == 0 && round[round.Count - 1] < 0.7f) Glance($"{file}-round-{n:00}-{turn:00}");
                    camera.Turn(4f);
                }
                camera.Usual();
            }
            float free = seen.Count(s => s.share >= Free) / (float)seen.Count;
            (float share, string name, bool deep) worst = seen.OrderBy(s => s.share).First();
            Report($"menu view, {map}: the truck is seen free", free >= 0.95f && worst.share >= 0.75f,
                $"free at {free:P0} of {seen.Count} places, on average {seen.Average(s => s.share):P1} of it is seen, in the forest {seen.Where(s => s.deep).Average(s => s.share):P1}, least {worst.share:P0}, {worst.name}");
            Report($"menu view, {map}: the lens is never in the ground, a trunk or a wall", stuck == 0, $"{stuck} of {seen.Count}");
            Report($"menu view, {map}: turned in the garage it is mostly seen, and nothing jumps", round.Average() >= 0.85f && jump < 2.5f, $"on average {round.Average():P1} over {round.Count} sides, {round.Count(r => r >= Free)} of them free, moves at most {jump:0.00} m for 4 degrees");
            var every = (Action)Delegate.CreateDelegate(typeof(Action), camera, typeof(MenuCamera).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic));
            object kept = null;
            int made = BorderCheck.Count(() => { for (int i = 0; i < 500; i++) every(); }), counted = BorderCheck.Count(() => { for (int i = 0; i < 500; i++) kept = new object(); });
            Report($"menu view, {map}: chosen once, then no garbage", made == 0 && counted >= 500 && kept != null, $"{made} objects in 500 pictures, the counter sees {counted} of 500 made on purpose; choosing took at most {longest:0.0} ms");
        }

        /// <summary>Puts the truck there and lets it come to rest.</summary>
        private IEnumerator Leave(LeftPlace place)
        {
            _screens.guide.Ground(place.At);
            _screens.truck.MoveTo(place.At, place.Yaw);
            _screens.truck.Input = new DriverInput { Handbrake = true };
            Time.timeScale = 5f;
            for (float until = Time.time + 1.5f; Time.time < until;) yield return null;
            Time.timeScale = 0f;
            for (float until = Time.realtimeSinceStartup + 4f; Stream != null && !Stream.Whole && Time.realtimeSinceStartup < until;) yield return null;
            Physics.SyncTransforms();
            // It was set down from a little above the ground. The dust of that is of the test, not of the place, and time stands still, so it would stay before the wheels.
            foreach (ParticleSystem dust in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) dust.Clear();
        }

        private List<LeftPlace> LeftAt()
        {
            var found = new List<LeftPlace>();
            var deep = new List<(float full, LeftPlace place)>();
            var near = new List<Vector2>();
            foreach (Route route in Ground.Routes)
            {
                int count = Ground.IsLarge ? 5 : 8;
                for (int i = 0; i < count; i++)
                {
                    float along = route.Length * (i + 0.5f) / count;
                    foreach (float beside in new[] { 0f, 8f, -8f }) Try(route, along + beside, beside, i % 2 == 0 ? 0f : 180f, beside == 0f ? "on" : "beside", false);
                }
                for (float along = 15f; along < route.Length - 15f; along += Mathf.Max(9f, route.Length / 60f))
                    foreach (float beside in new[] { 16f, -16f, 25f, -25f }) Try(route, along, beside, along * 37f, "in the forest at", true);
            }
            foreach ((float full, LeftPlace place) in deep.OrderByDescending(d => d.full))
            {
                if (found.Count(f => f.Deep) >= 12) break;
                if (!found.Any(f => f.Deep && (f.At - place.At).sqrMagnitude < 40f * 40f)) found.Add(place);
            }
            return found;

            void Try(Route route, float along, float beside, float turn, string how, bool inside)
            {
                route.Sample(along, out float x, out _, out float z, out float dx, out float dz);
                (x, z) = (x + dz * beside, z - dx * beside);
                float y = Ground.Height(x, z), yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg + turn;
                Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                if (x < Ground.MinX + 40f || x > Ground.MaxX - 40f || z < Ground.MinZ + 40f || z > Ground.MaxZ - 40f) return;
                foreach (Vector3 to in new[] { ahead * 4f, -ahead * 4f, right * 2f, -right * 2f }) if (Mathf.Abs(Ground.Height(x + to.x, z + to.z) - y) > to.magnitude * 0.3f) return;
                Trees(x, z, near);
                float full = 0f;
                foreach (Vector2 tree in near)
                {
                    Vector3 to = new Vector3(tree.x - x, 0f, tree.y - z);
                    if (Mathf.Abs(Vector3.Dot(to, ahead)) < 4.6f && Mathf.Abs(Vector3.Dot(to, right)) < 1.9f) return; // the truck would stand in it
                    full += Mathf.Clamp01(1.4f - to.magnitude / 14f);
                }
                var place = new LeftPlace { Name = $"{how} {route.Name} {along:0} m, {beside:0} m aside", At = new Vector3(x, y, z), Yaw = yaw, Deep = inside };
                if (inside) deep.Add((full, place)); else found.Add(place);
            }
        }

        private readonly List<Plant> _plants = new List<Plant>();

        /// <summary>The trunks within 20 m.</summary>
        private void Trees(float x, float z, List<Vector2> into)
        {
            into.Clear();
            if (Stream != null)
            {
                _plants.Clear();
                Stream.forest.planting.In(Mathf.Floor(x / 4f) * 4f - 20f, Mathf.Floor(z / 4f) * 4f - 20f, 44f, _plants);
                foreach (Plant p in _plants) into.Add(new Vector2(p.X, p.Z));
                return;
            }
            foreach (WinchAnchor a in WinchAnchor.All)
            {
                var at = new Vector2(a.transform.position.x, a.transform.position.z);
                if ((at - new Vector2(x, z)).sqrMagnitude < 400f) into.Add(at);
            }
        }

        private static bool InSomething(Vector3 eye)
            => Physics.CheckSphere(eye, 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore) || !Physics.Raycast(eye, Vector3.down, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore);

        /// <summary>How much of the truck the picture shows, of what it would show if nothing else were there.</summary>
        private float Seen()
        {
            Camera view = Camera.main;
            var data = view.GetComponent<UniversalAdditionalCameraData>();
            Renderer[] parts = _screens.truck.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            Material[][] worn = parts.Select(r => r.sharedMaterials).ToArray();
            int[] layers = parts.Select(r => r.gameObject.layer).ToArray();
            (RenderTexture target, int mask, CameraClearFlags clear, bool fog, bool post, bool hdr, Color ground) = (view.targetTexture, view.cullingMask, view.clearFlags, RenderSettings.fog, data.renderPostProcessing, view.allowHDR, view.backgroundColor);
            foreach (Renderer r in parts)
            {
                r.sharedMaterials = r.sharedMaterials.Select(m => _paint).ToArray();
                r.gameObject.layer = 31;
            }
            (view.targetTexture, RenderSettings.fog, data.renderPostProcessing, view.allowHDR) = (_small, false, false, false);
            if (Stream != null) Stream.forest.Draw(); // ordered for this picture
            Trial.GroundLook look = Find<Trial.GroundLook>();
            if (look != null) look.Draw();
            int with = Painted(view);
            (view.cullingMask, view.clearFlags, view.backgroundColor) = (1 << 31, CameraClearFlags.SolidColor, Color.black);
            int alone = Painted(view);
            (view.targetTexture, view.cullingMask, view.clearFlags, RenderSettings.fog, data.renderPostProcessing, view.allowHDR, view.backgroundColor) = (target, mask, clear, fog, post, hdr, ground);
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].sharedMaterials = worn[i];
                parts[i].gameObject.layer = layers[i];
            }
            return alone < 1000 ? 0f : with / (float)alone; // a truck that is hardly in the picture is not seen either
        }

        /// <summary>A small picture of what is in the way, with the truck as it is.</summary>
        private void Glance(string name)
        {
            Camera view = Camera.main;
            RenderTexture target = view.targetTexture;
            if (Stream != null) Stream.forest.Draw();
            view.targetTexture = _small;
            view.Render();
            RenderTexture.active = _small;
            _copied.ReadPixels(new Rect(0, 0, _small.width, _small.height), 0, 0);
            RenderTexture.active = null;
            view.targetTexture = target;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(_folder, name + ".png"), _copied.EncodeToPNG());
        }

        private int Painted(Camera view)
        {
            view.Render();
            RenderTexture.active = _small;
            _copied.ReadPixels(new Rect(0, 0, _small.width, _small.height), 0, 0);
            RenderTexture.active = null;
            int count = 0;
            foreach (Color32 c in _copied.GetPixels32()) if (c.r > 230 && c.b > 230 && c.g < 30) count++;
            return count;
        }
    }
}
#endif
