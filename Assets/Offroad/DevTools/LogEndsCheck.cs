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
    /// "log-ends": the logs on the bed with sawn ends in the new look. Every carried log has them, on the rim that was there; bodies, weights and sizes are the same; copies for a trailer and fallen logs
    /// take the look along and give it back; and switched off all is as before. One picture of the bed from behind with each look.
    /// </summary>
    internal static class LogEndsCheck
    {
        public static IEnumerator Run(DriveCheck check, string folder)
        {
            while (!WarmUp.Done) yield return null;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            var run = Object.FindFirstObjectByType<DeliveryRun>();
            var body = run.truck.GetComponent<Rigidbody>();
            GroundLook ground = GroundLook.Begin(run.truck, run.land, run.jobs, Object.FindFirstObjectByType<TestTrack>().look);
            ground.Show(GroundPart.None);
            var logs = run.jobs.All.First(j => j.Id == "logs-depot").Cargo;
            run.bed.Show(logs, 1f);
            yield return new WaitForSeconds(2f);
            yield return new WaitForFixedUpdate();
            Time.timeScale = 0f;
            Dictionary<MeshRenderer, (Mesh Shape, Material Look)> today = LogEnds.All().ToDictionary(r => r, r => (r.GetComponent<MeshFilter>().sharedMesh, r.sharedMaterial));
            string before = Bodies(body);
            Shot(folder, "log-ends-today", body.transform, ground);
            ground.Show(GroundPart.All);
            MeshRenderer[] ends = LogEnds.All().ToArray();
            Shot(folder, "log-ends-new", body.transform, ground);
            Material sawn = ends[0].sharedMaterial;
            check.Report("every log on the bed has sawn ends", ends.Length >= run.bed.Pieces(CargoKind.Logs) && ends.All(r => r.sharedMaterial == sawn) && sawn.shader.name == "Trial/Place" && sawn.shader.isSupported, $"{ends.Length} logs, {sawn.shader.name}");
            float off = 0f;
            int wrong = 0;
            foreach (MeshRenderer r in ends)
            {
                Mesh now = r.GetComponent<MeshFilter>().sharedMesh, was = today[r].Shape;
                off = Mathf.Max(off, (now.bounds.min - was.bounds.min).magnitude, (now.bounds.max - was.bounds.max).magnitude);
                Vector3[] at = now.vertices;
                int[] of = now.triangles;
                for (int i = 0; i < of.Length; i += 3)
                {
                    Vector3 a = at[of[i]], out_ = Vector3.Cross(at[of[i + 1]] - a, at[of[i + 2]] - a);
                    if (out_.x * a.x <= 0f && out_.sqrMagnitude > 1e-12f) wrong++; // would be seen only from inside the log
                }
            }
            check.Report("they lie where the old ones lay and face outwards", off < 0.0005f && wrong == 0, $"at most {off * 1000f:0.00} mm beside them, {wrong} triangles the wrong way");
            check.Report("bodies, weights and sizes of the pieces are the same", Bodies(body) == before && before.Length > 100, before.Split('\n').Last());

            // Copies made while it is on, for a trailer and for what falls.
            var onto = new GameObject("Bed for the test").AddComponent<Rigidbody>();
            onto.isKinematic = true;
            GameObject[] copies = run.bed.Copy(CargoKind.Logs, onto.transform, Vector3.up * 5f).Pieces;
            foreach (GameObject copy in copies) copy.SetActive(true);
            var known = new HashSet<Rigidbody>(Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None));
            CargoBed.Drop(copies, 1000f, onto);
            Rigidbody[] fallen = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(b => !known.Contains(b)).ToArray();
            MeshRenderer Ends(Component of) => of.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "Ends");
            check.Report("a copy and a fallen log have them too", copies.All(c => Ends(c.transform).sharedMaterial == sawn) && fallen.Length == copies.Length && fallen.All(f => Ends(f).sharedMaterial == sawn), $"{copies.Length} copies, {fallen.Length} fallen");
            check.Report("a fallen log weighs what it did", fallen.All(f => Mathf.Abs(f.mass - 1000f / copies.Length) < 0.01f), "");

            ground.Show(GroundPart.None);
            bool back = today.All(t => t.Key.sharedMaterial == t.Value.Look && t.Key.GetComponent<MeshFilter>().sharedMesh == t.Value.Shape);
            var old = new HashSet<Mesh>(today.Values.Select(t => t.Shape));
            check.Report("switched off all is as before, also on the copies", back && copies.Select(c => Ends(c.transform)).Concat(fallen.Select(f => Ends(f))).All(r => old.Contains(r.GetComponent<MeshFilter>().sharedMesh) && r.sharedMaterial != sawn), "");
            check.Report("the same bodies again", Bodies(body) == before, "");
            foreach (Rigidbody f in fallen) Object.Destroy(f.gameObject);
            Object.Destroy(onto.gameObject);
            Time.timeScale = 1f;
        }

        private static string Bodies(Rigidbody truck) => string.Join("\n", truck.GetComponentsInChildren<Collider>(true).Select(c => $"{c.name} {c.GetType().Name} {c.enabled} {c.bounds:0.0000}")
            .Concat(LogEnds.All().Where(r => r.GetComponentInParent<Rigidbody>(true) == truck).Select(r => r.transform.parent.GetComponent<MeshFilter>().sharedMesh).Select(m => $"log {m.GetInstanceID()} {m.bounds:0.0000}")).Append($"{truck.mass:0.000} kg, middle {truck.centerOfMass:0.0000}, {truck.inertiaTensor:0.00}"));

        private static void Shot(string folder, string name, Transform truck, GroundLook ground)
        {
            Camera view = Camera.main;
            (view.GetComponent<TruckCamera>().enabled, view.fieldOfView) = (false, 40f);
            view.transform.position = truck.TransformPoint(new Vector3(1.6f, 2.1f, -7.5f));
            view.transform.LookAt(truck.TransformPoint(new Vector3(0f, 1.3f, -3f)));
            ground.Draw();
            var target = new RenderTexture(1600, 900, 24);
            RenderTexture before = RenderTexture.active;
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            RenderTexture.active = before;
            view.targetTexture = null;
            Object.Destroy(picture);
            target.Release();
            view.GetComponent<TruckCamera>().enabled = true;
        }
    }
}
#endif
