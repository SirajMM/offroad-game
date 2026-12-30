#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// "ground-places": the loading places in their new look. What wheels, winch and cargo find has to be the same with it and without it, and what is seen has to stay with what is touched. Then pictures of
    /// the depot and of the logging camp, by day, in the evening, at night and in rain ("pictures"), and each step of detail at the distance where it takes over.
    /// </summary>
    public static class PlaceCheck
    {
        public static IEnumerator Run(DriveCheck check, GroundLook ground, Land land, Camera view, string folder, HashSet<string> asked)
        {
            view.GetComponent<TruckCamera>().enabled = false;
            Time.timeScale = 0f;
            string before = Bodies();
            ground.Show(GroundPart.None);
            int plain = Seen();
            ground.Show(GroundPart.All);
            string after = Bodies();
            check.Report("the bodies of the places are the same", before == after && before.Length > 200, $"{before.Split('\n').Length} bodies");
            LODGroup[] made = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.InstanceID).Where(g => g.name.StartsWith("Trial: ") && g.lodCount == 3 && g.transform.Find("Step 0") != null).ToArray();
            float most = 0f;
            string where = "";
            foreach (LODGroup g in made)
            {
                BoxCollider[] solid = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.InstanceID).Where(b => b.name is "Hut" or "Drum" or "Crate" or "Log pile" && b.transform.parent != null && "Trial: " + b.transform.parent.name == g.name && Vector3.Distance(b.transform.parent.position, g.transform.position) < 0.01f).ToArray();
                foreach (Vector3 p in Points(g, 0))
                {
                    if (p.y - g.transform.position.y > 1.9f || p.y < g.transform.position.y - 0.02f) continue; // above it roof, gutter and lamp stand out, higher than the cab is wide; seen, not touched, as the roof of before; nor what is in the ground
                    float off = solid.Length == 0 ? 0f : solid.Min(b => Vector3.Distance(p, b.ClosestPoint(p)));
                    if (off > most && !Board(g, p)) (most, where) = (off, $"{g.name} at {g.transform.InverseTransformPoint(p):0.00}");
                }
            }
            check.Report("nothing is seen where nothing is touched", made.Length > 3 && most < 0.20f, $"{made.Length} places, at most {most * 100f:0} cm beside a body ({where})");
            check.Report("each place is one call", made.All(g => g.GetLODs().All(l => l.renderers.Length == 1 && l.renderers[0].sharedMaterials.Length == 1)), $"parts seen before {plain}, now {Seen()}");
            Debug.Log("DRIVECHECK ground places " + ground.Told);
            if (!asked.Contains("pictures")) { Time.timeScale = 1f; yield break; }

            Transform depot = Root(5f), camp = Root(2.4f, 3.4f);
            Object.FindFirstObjectByType<TruckController>().MoveTo(new Vector3(-60f, 0.2f, 100f), 0f);
            var shots = new List<(string Name, Transform Of, Vector3 Eye, Vector3 At)>
            {
                ("depot", depot, new Vector3(-9f, 2.6f, 11f), new Vector3(5f, 1.0f, -2f)),
                ("hut", depot, new Vector3(-1.6f, 1.8f, 9.6f), new Vector3(5f, 1.7f, 4.2f)),
                ("door", depot, new Vector3(1.9f, 1.65f, 5.1f), new Vector3(4.5f, 1.45f, 4.1f)),
                ("gable", depot, new Vector3(2.6f, 1.7f, -1.6f), new Vector3(6.0f, 2.3f, 1.2f)),
                ("logs", depot, new Vector3(2.7f, 1.5f, -7.6f), new Vector3(5.7f, 0.65f, -4.6f)),
                ("drums", depot, new Vector3(3.0f, 1.45f, -7.3f), new Vector3(5.2f, 0.45f, -8.8f)),
                ("crates", depot, new Vector3(2.5f, 1.45f, -11.2f), new Vector3(4.9f, 0.75f, -12.7f)),
                ("board", depot, new Vector3(1.2f, 1.5f, -Stop.Reach + 1.6f), new Vector3(3.6f, 1.05f, -Stop.Reach + 0.5f)),
                ("camp", camp, new Vector3(-0.8f, 2.4f, -8.5f), new Vector3(5.4f, 0.9f, 0.5f)),
                ("camphut", camp, new Vector3(0.6f, 1.8f, 1.4f), new Vector3(5.4f, 1.4f, 4.8f)),
            };
            foreach ((string name, Transform of, Vector3 eye, Vector3 at) in shots)
            {
                Stand(view, of, eye, at);
                if (name is "depot" or "hut" or "logs" or "camp") { ground.Show(GroundPart.All & ~GroundPart.Places); yield return Settle(ground); Shot(ground, view, Path.Combine(folder, $"places-{name}-before.png")); ground.Show(GroundPart.All); }
                yield return Settle(ground);
                Shot(ground, view, Path.Combine(folder, $"places-{name}.png"));
            }
            // Each step where it takes over, beside the one before it.
            LODGroup steps = made.First(g => Vector3.Distance(g.transform.position, depot.position) < 0.01f);
            foreach ((int step, float away) in new[] { (1, 45f), (2, 110f) })
            {
                Vector3 middle = depot.TransformPoint(5f, 1.4f, -1f), eye = middle + depot.TransformDirection(new Vector3(-1f, 0f, 0.25f)).normalized * away;
                eye.y = Mathf.Max(eye.y, land.Height(eye.x, eye.z) + (step == 2 ? 14f : 2.4f)); // over the firs
                view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(middle - eye));
                float lens = view.fieldOfView;
                view.fieldOfView = 1300f / away; // as if looked at through a glass: the place fills the picture
                for (int s = step - 1; s <= step; s++)
                {
                    steps.ForceLOD(s);
                    yield return Settle(ground);
                    Shot(ground, view, Path.Combine(folder, $"places-step{s}-at-{away:0}m.png"));
                }
                view.fieldOfView = lens;
                steps.ForceLOD(-1);
            }
            Daylight day = Daylight.Begin(Object.FindFirstObjectByType<TruckController>());
            foreach ((string light, DayTime time, float rain) in new[] { ("evening", DayTime.Evening, 0f), ("night", DayTime.Night, 0f), ("rain", DayTime.Day, 1f) })
            {
                day.Show(time, false, rain);
                foreach ((string name, Transform of, Vector3 eye, Vector3 at) in shots)
                {
                    if (!(name is "depot" or "hut")) continue;
                    Stand(view, of, eye, at);
                    yield return Settle(ground);
                    Shot(ground, view, Path.Combine(folder, $"places-{name}-{light}.png"));
                }
            }
            day.Show(DayTime.Day, false);
            Time.timeScale = 1f;
        }

        private static void Stand(Camera view, Transform of, Vector3 eye, Vector3 at)
        {
            Vector3 from = of.TransformPoint(eye);
            view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(of.TransformPoint(at) - from));
        }

        private static Transform Root(float wide, float length = 0f) => Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.InstanceID).First(b => b.name == "Hut" && Mathf.Abs(b.size.x - wide) < 0.01f && (length == 0f || Mathf.Abs(b.size.z - length) < 0.01f)).transform.parent;

        /// <summary>Posts and boards never had a body.</summary>
        private static bool Board(LODGroup g, Vector3 p)
        {
            Vector3 q = g.transform.InverseTransformPoint(p);
            return Mathf.Abs(Mathf.Abs(q.z) - (Stop.Reach - 0.5f)) < 0.6f && q.x < 6f;
        }

        private static IEnumerable<Vector3> Points(LODGroup g, int step)
        {
            var filter = g.GetLODs()[step].renderers[0].GetComponent<MeshFilter>();
            Mesh mesh = filter.sharedMesh;
            // The points are on the graphics chip only; read back from there.
            GraphicsBuffer buffer = mesh.GetVertexBuffer(0);
            var raw = new byte[buffer.count * buffer.stride];
            buffer.GetData(raw);
            int stride = buffer.stride, count = buffer.count;
            buffer.Dispose();
            for (int i = 0; i < count; i++) yield return filter.transform.TransformPoint(new Vector3(System.BitConverter.ToSingle(raw, i * stride), System.BitConverter.ToSingle(raw, i * stride + 4), System.BitConverter.ToSingle(raw, i * stride + 8)));
        }

        /// <summary>Every body of the scene that does not move, in words.</summary>
        private static string Bodies() => string.Join("\n", Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID).Where(b => b.attachedRigidbody == null)
            .Select(b => $"{b.name} {b.enabled} {b.transform.position:F4} {b.transform.rotation:F4} {b.center:F4} {b.size:F4} {b.transform.lossyScale:F4}").OrderBy(s => s, System.StringComparer.Ordinal));

        private static int Seen() => Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Count(r => r.enabled && !r.forceRenderingOff && (r.name.StartsWith("Step ") || r.transform.root.GetComponentsInChildren<Transform>().Length > 0 && Under(r.transform)));

        private static bool Under(Transform t)
        {
            for (; t.parent != null; t = t.parent) if (t.parent.Find("Hut") != null || t.parent.Find("Log pile") != null) return !t.name.StartsWith("Fir");
            return false;
        }

        private static IEnumerator Settle(GroundLook ground)
        {
            yield return null;
            for (int i = 0; i < 900; i++) { ground.Draw(); if (ground.Ready) break; if (i % 20 == 19) yield return null; }
            yield return null;
        }

        private static void Shot(GroundLook ground, Camera view, string file)
        {
            const int wide = 1600, high = 900;
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = target;
            ground.Draw();
            view.Render();
            RenderTexture.active = target;
            var copy = new Texture2D(wide, high, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            RenderTexture.active = null;
            view.targetTexture = null;
            File.WriteAllBytes(file, copy.EncodeToPNG());
            Object.Destroy(copy);
            target.Release();
        }
    }
}
#endif
