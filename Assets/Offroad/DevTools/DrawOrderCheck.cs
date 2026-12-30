#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Offroad
{
    /// <summary>
    /// "order": the same places drawn with the ground first, with it last, and with its depth first and its colour last. The pictures have to be the
    /// same; how long they take is measured, by turns. Then what each part of the new look costs at the same places. On a computer this says which way is
    /// cheaper, not what it costs on a phone.
    /// </summary>
    internal static class DrawOrderCheck
    {
        private const int Wide = 1600, High = 738, Rounds = 9, Each = 4;
        private static readonly (string Name, int Route, float Along)[] Places =
        {
            ("field", -1, 0f), ("forest road", 0, 122f), ("ridge", 0, 420f), ("forest", 1, 150f), ("canyon", 2, 150f),
        };

        private static Camera _view;
        private static RenderTexture _target;
        private static Texture2D _copy;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            PhoneQuality.On = false;
            #if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            #endif
            while (!WarmUp.Done) yield return null;
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Land land = Object.FindFirstObjectByType<RouteMap>().land;
            TrackLook look = Object.FindFirstObjectByType<TestTrack>().look;
            _view = Camera.main;
            _view.GetComponent<TruckCamera>().enabled = false;
            _view.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            GroundLook ground = GroundLook.Begin(truck, land, Object.FindFirstObjectByType<DeliveryRun>().jobs, look);
            truck.Input = new DriverInput { Handbrake = true };
            _target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 };
            _copy = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            const int today = -1; // what the shader says; anything else would stay in the material file of the project
            foreach ((string name, int route, float along) in Places)
            {
                if (route >= land.Routes.Length) continue;
                float x = 0f, z = -25f, dx = 0f, dz = 1f;
                if (route >= 0) land.Routes[route].Sample(along, out x, out _, out z, out dx, out dz);
                float turn = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                Time.timeScale = 1f;
                truck.MoveTo(new Vector3(x, route < 0 ? 0f : land.Height(x, z) + 0.1f, z), turn);
                yield return new WaitForSeconds(1.5f);
                Time.timeScale = 0f; // or the wind would move the trees between two pictures
                Transform t = truck.transform;
                Vector3 eye = t.position - 9.5f * Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized + 3.6f * Vector3.up;
                if (route >= 0) eye.y = Mathf.Max(eye.y, land.Height(eye.x, eye.z) + 1.5f);
                _view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(t.position + 1.5f * Vector3.up + 4f * t.forward - eye));

                TruckPrototype.Show(truck, true);
                ground.Show(GroundPart.All);
                for (int i = 0; i < 8 || !ground.Ready && i < 200; i++) { yield return null; ground.Draw(); Render(); }
                string[] ways = { "ground first (before)", "ground last", "depth of the ground first, its colour last" };
                float[] took = null;
                yield return Compare(ways, way => ground.DrawGround(way > 0 ? GroundLook.GroundLast : 2000, way > 1), ground, (x, p) =>
                {
                    took = x;
                    File.WriteAllBytes(Path.Combine(folder, $"order-{name.Replace(' ', '-')}.png"), _copy.EncodeToPNG());
                    for (int way = 1; way < ways.Length; way++) Same(check, $"{name}: {ways[way]}", p, way);
                });
                UnityEngine.Debug.Log($"DRIVECHECK order {name}, new look, ms a picture: {string.Join(", ", ways.Select((w, i) => $"{w} {took[i]:0.0}"))}");
                ground.DrawGround(2000);

                (string Name, GroundPart Part, bool Truck)[] parts =
                {
                    ("everything new", GroundPart.All, true), ("today's truck", GroundPart.All, false), ("without undergrowth", GroundPart.All & ~(GroundPart.Floor | GroundPart.Cover), true),
                    ("today's trees", GroundPart.All & ~GroundPart.Trees, true), ("without things on the road", GroundPart.All & ~GroundPart.Road, true),
                    ("without shade and mist", GroundPart.All & ~GroundPart.Shade, true), ("nothing new", GroundPart.None, false),
                };
                yield return Compare(parts.Select(p => p.Name).ToArray(), i => { TruckPrototype.Show(truck, parts[i].Truck); ground.Show(parts[i].Part); }, ground, (x, _) => took = x);
                UnityEngine.Debug.Log($"DRIVECHECK order {name}, parts, ms a picture: {string.Join(", ", parts.Select((p, i) => $"{p.Name} {took[i]:0.0}"))}");

                // The game as it is, with its own ground: the same change of order.
                TruckPrototype.Show(truck, false);
                ground.Show(GroundPart.None);
                yield return Compare(new[] { "before, today's look", "ground last", "depth first, ground last" }, way => { look.land.renderQueue = way > 0 ? GroundLook.GroundLast : today; ground.DrawGround(2000, way == 2); }, ground, (x, p) =>
                {
                    took = x;
                    for (int way = 1; way < 3; way++) Same(check, $"{name}: today's look, way {way}", p, way);
                });
                look.land.renderQueue = today;
                ground.DrawGround(2000);
                UnityEngine.Debug.Log($"DRIVECHECK order {name}, today's look, ms a picture: before {took[0]:0.0}, ground last {took[1]:0.0}, depth first {took[2]:0.0}");
            }
            Time.timeScale = 1f;
            _target.Release();
        }

        private static IEnumerator Compare(string[] ways, System.Action<int> use, GroundLook ground, System.Action<float[], Color32[][]> done)
        {
            var took = ways.Select(_ => new List<float>()).ToArray();
            var pictures = new Color32[ways.Length + 1][]; // the last one: the first way once more, a round earlier
            var watch = new Stopwatch();
            for (int round = 0; round < Rounds; round++) // by turns, so a busy moment of the computer meets all
                for (int way = 0; way < ways.Length; way++)
                {
                    use(way);
                    for (int i = 0; i < 3; i++) { yield return null; ground.Draw(); } // some parts need a picture or two to be there
                    Render();
                    watch.Restart();
                    for (int i = 0; i < Each; i++) Render();
                    took[way].Add((float)watch.Elapsed.TotalMilliseconds / Each);
                    if (round == Rounds - 1) pictures[way] = _copy.GetPixels32();
                    if (round == Rounds - 2 && way == 0) pictures[ways.Length] = _copy.GetPixels32();
                }
            done(took.Select(t => t.OrderBy(v => v).ElementAt(Rounds / 2)).ToArray(), pictures);
            // The least disturbed ones say more while others use the computer.
            UnityEngine.Debug.Log($"DRIVECHECK order least: {string.Join(", ", ways.Select((w, i) => $"{w} {took[i].OrderBy(v => v).Take(3).Average():0.00}"))}");
        }

        private static void Render()
        {
            _view.targetTexture = _target;
            _view.Render();
            RenderTexture.active = _target;
            _copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0); // waits until the graphics chip is done
            RenderTexture.active = null;
            _view.targetTexture = null;
        }

        /// <summary>A few points move by themselves from one picture to the next, with the same order too. Only what comes on top of that counts.</summary>
        private static void Same(DriveCheck check, string what, Color32[][] p, int way)
        {
            float apart = Different(p[0], p[way]), itself = Different(p[0], p[p.Length - 1]);
            check.Report(what + ": the same picture", apart <= itself + 0.002f && itself < 0.01f, $"{apart:0.0000} % of the points differ by more than 2 of 255; {itself:0.0000} % with the same order twice");
        }

        private static float Different(Color32[] a, Color32[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i].r - b[i].r) > 2 || Mathf.Abs(a[i].g - b[i].g) > 2 || Mathf.Abs(a[i].b - b[i].b) > 2) n++;
            return 100f * n / a.Length;
        }
    }
}
#endif
