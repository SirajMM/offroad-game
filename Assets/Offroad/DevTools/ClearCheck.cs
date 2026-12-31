#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Offroad.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// Trees between the camera and the truck, <see cref="Trial.ClearView"/>: at places beside the roads where they hide the most, with the truck and with the trailer. How much of the truck can be
    /// seen, that the rest of the picture is the same, that nothing of the trees changes but the picture, and that off is off.
    /// </summary>
    internal static class ClearCheck
    {
        private const int Wide = 1600, High = 720;
        // The player turns the camera with a finger; the test turns it itself.
        private static readonly System.Reflection.FieldInfo Turned = typeof(TruckCamera).GetField("_yaw", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static readonly System.Reflection.FieldInfo Raised = typeof(TruckCamera).GetField("_pitch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static Camera _view;
        private static TruckController _truck;
        private static Trial.GroundLook _ground;
        private static RenderTexture _target;
        private static Texture2D _copy;
        private static string _folder;

        public static IEnumerator Run(DriveCheck check, string folder, bool forest)
        {
            _folder = folder;
            _truck = Object.FindFirstObjectByType<TruckController>();
            _view = Camera.main;
            var follow = _view.GetComponent<TruckCamera>();
            Land land = Object.FindFirstObjectByType<RouteGuide>().land;
            TrackLook look = Object.FindFirstObjectByType<TestTrack>().look;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            _target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            _copy = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            LODGroup[] firs = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.InstanceID).Where(f => f.name == "Fir").ToArray();
            string trees = Trees(firs);
            Renderer[] parts = firs.SelectMany(f => f.GetComponentsInChildren<Renderer>(true)).ToArray();
            Material[] worn = parts.Select(r => r.sharedMaterial).ToArray();

            if (forest)
            {
                _ground = Trial.GroundLook.Begin(_truck, land, Object.FindFirstObjectByType<DeliveryRun>().jobs, look);
                _ground.Show(Trial.GroundPart.All);
            }
            Trial.ClearView clear = Trial.ClearView.Begin(follow, look);
            string end = forest ? "-new" : "";
            var tested = Places(land, firs);
            check.Report("there are places where trees stand in the way", tested.Count >= 3, $"{tested.Count}");
            float worst = 0f, mostHidden = 0f, mostChanged = 0f;
            for (int n = 0; n < tested.Count; n++)
            {
                bool trailer = n == tested.Count - 1, rock = n == tested.Count - 2;
                (Vector3 at, float yaw, float aside) = tested[n];
                Turned.SetValue(follow, aside);
                Raised.SetValue(follow, rock ? 8f : 18f);
                _truck.MoveTo(at + 0.3f * Vector3.up, yaw);
                _truck.Input = new DriverInput { Handbrake = true };
                yield return new WaitForSeconds(trailer ? 2f : 3f);
                // No rock beside the roads is so high that it hides the truck, so this one is put there.
                if (rock) Scenery.Rock(null, at + Quaternion.Euler(0f, yaw + aside, 0f) * Vector3.back * 8.5f + 1.5f * Vector3.up, 9f, 3, look.rock, _truck.defaultSurface);
                if (trailer)
                {
                    Options.Set(Option.Trailer, 1);
                    yield return new WaitForSeconds(1f);
                    TrailerController behind = Object.FindFirstObjectByType<TrailerUse>().Trailer;
                    bool hooked = false;
                    for (int tries = 0; tries < 6 && !hooked; tries++)
                    {
                        behind.StandBehind(_truck, TrailerBuilder.Hitch, 0.05f);
                        yield return new WaitForSeconds(tries * 0.4f + 0.02f);
                        hooked = behind.Couple(_truck, TrailerBuilder.Hitch);
                    }
                    check.Report("the trailer hangs on the hook", hooked, "");
                    yield return new WaitForSeconds(4f);
                }
                string name = "clear-" + (trailer ? "trailer" : rock ? "rock" : "tree" + (n + 1)) + end;
                // As it is today, trunks pulling the camera close; then from where it stays when they do not.
                Time.timeScale = 0f;
                yield return Settle();
                Shot(name + "-today");
                float today = Vector3.Distance(_view.transform.position, _truck.transform.position);
                clear.Show(true);
                clear.enabled = false;
                follow.ThroughTrees = true;
                yield return Settle();
                clear.Set(0f);
                Color32[] with = Shot(name + "-before"), again = Shot(null);
                clear.Set(1e-5f); // the trees wear the other material, and nothing gives way
                Color32[] same = Shot(null);
                clear.Set(1f);
                int trials = clear.Worn;
                Color32[] free = Shot(name + "-after");
                Shader.SetGlobalVector("_ClearFrom", new Vector4(0f, 0f, 0f, 1e-4f)); // everything in front of the truck
                Color32[] bare = Shot(null);
                Hide(true);
                Color32[] none = Shot(null);
                Hide(false);
                clear.Set(1f);
                int truck = 0, hidden = 0, left = 0, changed = 0, other = 0, noise = 0;
                for (int i = 0; i < with.Length; i++)
                {
                    if (Apart(with[i], free[i]) > 24) changed++;
                    if (Apart(with[i], same[i]) > 24) other++;
                    if (Apart(with[i], again[i]) > 24) noise++;
                    if (Apart(bare[i], none[i]) <= 24) continue;
                    truck++;
                    if (Apart(with[i], bare[i]) > 24) hidden++;
                    if (Apart(free[i], bare[i]) > 24) left++;
                }
                float before = hidden / (float)truck, after = left / (float)truck, share = changed / (float)with.Length;
                Vector3 eye = _view.transform.position;
                float nearest = firs.Min(f => new Vector2(f.transform.position.x - eye.x, f.transform.position.z - eye.z).magnitude);
                if (nearest < 4.5f) share = 0f; // the eye is in the tree, which gives way as a whole there
                if (rock) check.Report("a rock stops the camera as before", Mathf.Abs(Vector3.Distance(eye, _truck.transform.position) - today) < 0.05f && today < 10f, $"{today:0.00} m from the truck");
                (worst, mostHidden, mostChanged) = (Mathf.Max(worst, after), Mathf.Max(mostHidden, before), Mathf.Max(mostChanged, share));
                Debug.Log($"DRIVECHECK {name}: {before:P0} of what is seen of the truck was hidden, {after:P1} is left; {changed / (float)with.Length:P1} of the picture changed; {trials} trees wear it; camera {today:0.0} m away today, {Vector3.Distance(_view.transform.position, _truck.transform.position):0.0} m now");
                check.Report($"{name}: trees that can give way look as before", other <= noise + with.Length / 2000, $"{other} of {with.Length} points, {noise} between two pictures of the same");
                if (n == 0)
                {
                    // The place with the most needles before the eye. Whole pictures, waited for; on a phone it is still to be measured.
                    var took = new float[3];
                    for (int round = 0; round < 9; round++)
                    {
                        yield return null; // what is ordered for a frame is drawn in every picture of it, so the forest is ordered once
                        clear.Set(round % 3 == 0 ? 0f : round % 3 == 1 ? 1e-5f : 1f);
                        Shot(null);
                        var watch = Stopwatch.StartNew();
                        for (int i = 0; i < 20; i++) Render();
                        took[round % 3] += (float)watch.Elapsed.TotalMilliseconds / 60f;
                    }
                    Debug.Log($"DRIVECHECK {name}: a picture of {Wide} x {High} takes {took[0]:0.00} ms without, {took[1]:0.00} ms with trees that could give way but do not, {took[2]:0.00} ms with it, reading it back included");
                }
                clear.enabled = true;
                clear.Show(false);
                Time.timeScale = 1f;
                yield return null;
            }
            Options.Set(Option.Trailer, 0);
            check.Report("trees hid the truck", mostHidden > 0.25f, $"up to {mostHidden:P0} of it");
            check.Report("now it can be seen", worst < 0.05f, $"at most {worst:P1} hidden");
            check.Report("the rest of the picture stays", mostChanged < 0.30f, $"at most {mostChanged:P1} changed");
            check.Report("off: every tree wears what it wore", parts.Where((r, i) => r.sharedMaterial != worn[i]).Count() == 0 || forest, "");
            check.Report("off: nothing gives way", Shader.GetGlobalVector("_ClearAxis") == Vector4.zero && clear.Worn == 0 && !follow.ThroughTrees, "");
            check.Report("places, bodies and what the winch holds on to are the same", Trees(firs) == trees, $"{firs.Length} trees");

            // The cost on the processor, at the last place.
            clear.Show(true);
            clear.Set(1f);
            object kept = null;
            int seen = BorderCheck.Count(() => { for (int i = 0; i < 1000; i++) kept = new object(); }), made = BorderCheck.Count(() => { for (int i = 0; i < 1000; i++) clear.Set(1f); });
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) clear.Set(1f);
            clock.Stop();
            check.Report("cheap, and no garbage", clock.Elapsed.TotalMilliseconds < 100 && made == 0 && seen >= 1000 && kept != null, $"{clock.Elapsed.TotalMilliseconds:0.0} us a picture, {made} objects made in 1000; the counter sees {seen} of 1000 made on purpose");
            clear.Show(false);
            _target.Release();
            _ground = null;
        }

        private static int Apart(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        private static IEnumerator Settle()
        {
            for (int i = 0; i < 4; i++) yield return null;
        }

        /// <summary>
        /// One on each road, and one beside it, with the camera turned to where the most trees stand between it and the truck; then those for the rock and the trailer.
        /// </summary>
        private static List<(Vector3, float, float)> Places(Land land, LODGroup[] firs)
        {
            var found = new List<(Vector3, float, float)>();
            Vector2[] feet = firs.Select(f => new Vector2(f.transform.position.x, f.transform.position.z)).ToArray();
            foreach (float beside in new[] { 0f, 9f })
                foreach (Route route in land.Routes)
                {
                    float most = 0f;
                    (Vector3, float, float) best = default;
                    for (float along = 20f; along < route.Length - 20f; along += 6f)
                    {
                        route.Sample(along, out float x, out _, out float z, out float dx, out float dz);
                        (x, z) = (x + dz * beside, z - dx * beside);
                        float y = land.Height(x, z), yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                        var foot = new Vector2(x, z);
                        if (Mathf.Abs(land.Height(x + 3f, z) - y) > 1f || Mathf.Abs(land.Height(x, z + 3f) - y) > 1f || feet.Any(f => (f - foot).sqrMagnitude < 25f)) continue;
                        for (int turn = -4; turn < 4; turn++)
                        {
                            Vector3 back = Quaternion.Euler(0f, yaw + turn * 45f + 25f, 0f) * Vector3.back;
                            Vector2 way = new Vector2(back.x, back.z);
                            // Not from inside a hill: the camera would come closer.
                            if (land.Height(x + back.x * 11f, z + back.z * 11f) > y + 2f) continue;
                            float full = 0f;
                            foreach (Vector2 f in feet)
                            {
                                Vector2 to = f - foot;
                                float away = Vector2.Dot(to, way), off = (to - way * away).magnitude;
                                if (away > 4f && away < 11f) full += Mathf.Max(0f, 3f - off);
                            }
                            if (full > most) (most, best) = (full, (new Vector3(x, y, z), yaw, turn * 45f + 25f));
                        }
                    }
                    if (most > 1f) found.Add(best);
                }
            found.Add((new Vector3(-50f, 0f, -20f), 0f, 25f)); // for the rock
            found.Add(ForTrailer(land, feet));
            return found;
        }

        /// <summary>Where truck and trailer stand level enough to be hooked up, and trees hide the most of both.</summary>
        private static (Vector3, float, float) ForTrailer(Land land, Vector2[] feet)
        {
            float most = 0f;
            (Vector3, float, float) best = (Vector3.zero, 0f, 25f);
            foreach (Vector2 near in feet)
                for (int from = 0; from < 4; from++)
                {
                    // The tree stands half way between the camera and the middle of both.
                    Vector3 back = Quaternion.Euler(0f, from * 90f, 0f) * Vector3.back;
                    Vector2 way = new Vector2(back.x, back.z), middle = near - way * 8f;
                    float yaw = from * 90f - 60f;
                    Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, at = new Vector3(middle.x, 0f, middle.y) + ahead * 4f;
                    at.y = land.Height(at.x, at.z);
                    bool good = land.Height(middle.x + back.x * 16f, middle.y + back.z * 16f) < at.y + 2f;
                    for (float along = -11f; along <= 4f && good; along += 3f)
                    {
                        Vector3 p = at + ahead * along;
                        good = Mathf.Abs(land.Height(p.x, p.z) - at.y) < 0.6f && !feet.Any(f => (f - new Vector2(p.x, p.z)).sqrMagnitude < 16f);
                    }
                    if (!good) continue;
                    float full = 0f;
                    foreach (Vector2 f in feet)
                    {
                        Vector2 to = f - middle;
                        float away = Vector2.Dot(to, way), off = (to - way * away).magnitude;
                        if (away > 5f && away < 14f) full += Mathf.Max(0f, 4f - off);
                    }
                    if (full > most) (most, best) = (full, (at, yaw, 60f));
                }
            return best;
        }

        /// <summary>The truck and the trailer are not drawn, but their shadows are.</summary>
        private static void Hide(bool on)
        {
            var use = Object.FindFirstObjectByType<TrailerUse>();
            var all = new List<Renderer>(_truck.GetComponentsInChildren<Renderer>());
            if (use != null && use.Trailer != null) all.AddRange(use.Trailer.GetComponentsInChildren<Renderer>());
            foreach (Renderer r in all) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private static string Trees(LODGroup[] firs)
        {
            var told = new System.Text.StringBuilder();
            foreach (LODGroup fir in firs)
            {
                Transform t = fir.transform;
                var body = fir.GetComponent<CapsuleCollider>();
                var anchor = fir.GetComponent<WinchAnchor>();
                told.Append($"{t.position:F3} {t.rotation:F4} {t.localScale:F3} {body.enabled} {body.radius} {body.height} {body.center} {anchor.enabled} {anchor.radius} {anchor.height}\n");
            }
            return told.ToString();
        }

        private static Color32[] Shot(string name)
        {
            _ground?.Draw();
            Render();
            if (name != null) File.WriteAllBytes(Path.Combine(_folder, name + ".png"), _copy.EncodeToPNG());
            return _copy.GetPixels32();
        }

        /// <summary>One picture, waited for.</summary>
        private static void Render()
        {
            _view.targetTexture = _target;
            _view.Render();
            RenderTexture.active = _target;
            _copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = null;
            _view.targetTexture = null;
        }
    }
}
#endif
