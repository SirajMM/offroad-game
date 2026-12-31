#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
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
    /// "ground-ends": every road begins on the field, where the flat ground of the field and the land are two meshes. With the new look no line may be seen there. Measured from
    /// straight above, without plants: how much the brightness of the road changes at the edge of the field, against how much it changes anywhere else on the same metres. "why" in the
    /// words switches one suspect off at a time; "pictures" takes each place from the driver's eyes, out and back.
    /// </summary>
    public static class RoadEndCheck
    {
        private const int Points = 800;
        private const float Half = 8f, Bin = 0.1f; // m to each side of the edge; one step of the measured line

        private struct RoadEnd { public string Name; public Vector3 At, Out, Way; } // where the road leaves the field, away from the field, and along the road outwards

        public static IEnumerator Run(DriveCheck check, GroundLook ground, Land land, Camera view, string folder, HashSet<string> asked)
        {
            view.GetComponent<TruckCamera>().enabled = false;
            Time.timeScale = 0f;
            UnityEngine.Object.FindFirstObjectByType<TruckController>().MoveTo(new Vector3(-60f, 0.2f, 100f), 0f); // out of all pictures
            MeshRenderer[] all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.InstanceID);
            MeshRenderer[] field = all.Where(r => r.name == "Ground").ToArray(), hills = all.Where(r => r.name.StartsWith("Land")).ToArray();
            Bounds flat = field[0].bounds;
            foreach (MeshRenderer r in field) flat.Encapsulate(r.bounds);
            List<RoadEnd> ends = Ends(land, flat);
            var ways = new List<string> { "as it is", "each mesh by itself" };
            if (asked.Contains("why")) ways.AddRange(new[] { "no shadows", "no water and yards", "no map", "one shader for both", "no pictures of the ground" });
            int seen = 0, control = 0;
            string worst = "";
            foreach (RoadEnd e in ends)
            {
                Heights(e);
                foreach (string way in ways)
                {
                    ground.Show(GroundPart.Land | GroundPart.Road | GroundPart.Shade | GroundPart.Mud);
                    Action back = Off(way, field, hills);
                    yield return Settle(ground);
                    float[] line = Above(ground, view, e, asked.Contains("why") || asked.Contains("pictures") ? Path.Combine(folder, $"ends-{e.Name}-{way.Replace(' ', '-')}.png") : null);
                    back();
                    (float here, float usual, float most) = Step(line);
                    Debug.Log($"DRIVECHECK ground end {e.Name}, {way}: the road changes by {here * 100f:0} % at the edge of the field, elsewhere by {usual * 100f:0} %, at most {most * 100f:0} %; line {string.Join(" ", Enumerable.Range(0, 16).Select(i => (1000f * line.Skip(i * line.Length / 16).Take(line.Length / 16).Average()).ToString("0")))}");
                    bool line_ = here > Mathf.Max(0.12f, most);
                    if (way == ways[1] && line_) control++;
                    if (way != ways[0]) continue;
                    if (line_) { seen++; worst += $" {e.Name} {here * 100f:0} %"; }
                }
                if (!asked.Contains("pictures")) continue;
                ground.Show(GroundPart.All);
                float turn = Mathf.Atan2(e.Way.x, e.Way.z) * Mathf.Rad2Deg;
                foreach (bool outwards in new[] { true, false })
                {
                    Vector3 at = e.At + e.Way * (outwards ? -9f : 11f);
                    if (outwards) at.y = 0f; else at.y = land.Height(at.x, at.z);
                    view.transform.SetPositionAndRotation(at + Vector3.up * 2.6f, Quaternion.Euler(12f, outwards ? turn : turn + 180f, 0f));
                    yield return Settle(ground);
                    Shot(ground, view, 1600, 900, Path.Combine(folder, $"ends-{e.Name}-{(outwards ? "out" : "back")}.png"));
                }
            }
            Time.timeScale = 1f;
            check.Report("the line of before would be noticed", control >= ends.Count / 2, $"at {control} of {ends.Count} places, with the field painted without knowing the roads");
            check.Report("no line where a road begins on the field", seen == 0, $"{ends.Count} places, {seen} with one:{worst}");
        }

        private static List<RoadEnd> Ends(Land land, Bounds flat)
        {
            var found = new List<RoadEnd>();
            foreach (Route route in land.Routes)
                foreach (bool last in new[] { false, true })
                    for (float along = 0f; along < 40f; along += 0.05f)
                    {
                        route.Sample(last ? route.Length - along : along, out float x, out _, out float z, out float dx, out float dz);
                        float left = Mathf.Min(x - flat.min.x, flat.max.x - x), near = Mathf.Min(z - flat.min.z, flat.max.z - z);
                        if (left >= 0f && near >= 0f) continue;
                        if (along == 0f) break; // does not begin on the field
                        var way = new Vector3(dx, 0f, dz) * (last ? -1f : 1f);
                        Vector3 outwards = left < near ? new Vector3(Mathf.Sign(x - flat.center.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(z - flat.center.z));
                        found.Add(new RoadEnd { Name = route.Id + (last ? "-last" : "-first"), At = new Vector3(x, 0f, z), Out = outwards, Way = way });
                        break;
                    }
            return found;
        }

        private static void Heights(RoadEnd e)
        {
            string told = "";
            foreach (float d in new[] { -1f, -0.1f, 0.1f, 0.3f, 0.6f, 1f, 1.5f, 2f, 3f, 5f })
                told += Physics.Raycast(e.At + e.Way * d + Vector3.up * 50f, Vector3.down, out RaycastHit hit, 90f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? $" {d:0.0} m: {hit.point.y * 100f:0.0} cm, leans {Vector3.Angle(hit.normal, Vector3.up):0} ({hit.collider.name});" : $" {d:0.0} m: nothing;";
            Debug.Log($"DRIVECHECK ground end {e.Name} at {e.At.x:0.0}, {e.At.z:0.0}, height along the road:{told}");
        }

        /// <summary>Switches one suspect off. What it gives back puts it on again.</summary>
        private static Action Off(string way, MeshRenderer[] field, MeshRenderer[] hills)
        {
            Light sun = RenderSettings.sun;
            switch (way)
            {
                case "no shadows":
                    LightShadows shadows = sun.shadows;
                    sun.shadows = LightShadows.None;
                    return () => sun.shadows = shadows;
                case "each mesh by itself": return Without("_TrialEnds", Texture2D.blackTexture);
                case "no water and yards": return Without("_TrialMore", Texture2D.blackTexture);
                case "no map": return Without("_TrialMap", Texture2D.grayTexture);
                case "one shader for both":
                    foreach (MeshRenderer r in hills) r.sharedMaterials = field[0].sharedMaterials;
                    return () => { };
                case "no pictures of the ground":
                    Material[] both = { field[0].sharedMaterial, hills[0].sharedMaterial };
                    var were = new List<(Material M, string P, Texture T)>();
                    foreach (Material m in both)
                        foreach (string p in new[] { "_AlbedoA", "_NormalA", "_AlbedoB", "_NormalB" }) { were.Add((m, p, m.GetTexture(p))); m.SetTexture(p, p.StartsWith("_N") ? null : Texture2D.grayTexture); }
                    return () => { foreach ((Material m, string p, Texture t) in were) m.SetTexture(p, t); };
            }
            return () => { };
        }

        private static Action Without(string name, Texture instead)
        {
            Texture was = Shader.GetGlobalTexture(name);
            Shader.SetGlobalTexture(name, instead);
            return () => Shader.SetGlobalTexture(name, was);
        }

        private static IEnumerator Settle(GroundLook ground)
        {
            yield return null;
            for (int i = 0; i < 900; i++) { ground.Draw(); if (ground.Ready) break; if (i % 20 == 19) yield return null; }
            yield return null;
        }

        /// <summary>Brightness along the road, from inside the field outwards, over the middle 2.4 m.</summary>
        private static float[] Above(GroundLook ground, Camera view, RoadEnd e, string file)
        {
            (float lens, float near) = (view.fieldOfView, view.nearClipPlane);
            view.orthographic = true;
            view.orthographicSize = Half;
            view.nearClipPlane = 9.2f; // nothing higher than 2.8 m
            view.transform.SetPositionAndRotation(e.At + Vector3.up * 12f, Quaternion.LookRotation(Vector3.down, e.Out));
            Color32[] points = Shot(ground, view, Points, Points, file);
            view.orthographic = false;
            (view.fieldOfView, view.nearClipPlane) = (lens, near);
            var line = new float[Mathf.RoundToInt(2f * Half / Bin)];
            Vector3 right = Vector3.Cross(Vector3.up, e.Out);
            for (int i = 0; i < line.Length; i++)
            {
                float d = (i + 0.5f) * Bin - Half, side = Vector3.Dot(e.Way, right) / Mathf.Max(0.3f, Vector3.Dot(e.Way, e.Out)) * d;
                int row = Mathf.FloorToInt((d + Half) / (2f * Half) * Points), from = Mathf.Clamp(Mathf.RoundToInt((side - 1.2f + Half) / (2f * Half) * Points), 0, Points - 1), to = Mathf.Clamp(from + Mathf.RoundToInt(2.4f / (2f * Half) * Points), from + 1, Points);
                float sum = 0f;
                for (int r = row; r < row + 5; r++) for (int x = from; x < to; x++) { Color c = ((Color)points[Mathf.Min(r, Points - 1) * Points + x]).linear; sum += 0.3f * c.r + 0.6f * c.g + 0.1f * c.b; }
                line[i] = sum / (5 * (to - from));
            }
            return line;
        }

        /// <summary>By how much 30 cm before differ from 30 cm after, as a share: a line is sharp, the rim of a puddle is not: at the edge, and the middle and the largest of all other places.</summary>
        private static (float Here, float Usual, float Most) Step(float[] line)
        {
            int metre = Mathf.RoundToInt(0.3f / Bin), edge = line.Length / 2;
            float At(int i)
            {
                float before = 0f, after = 0f;
                for (int k = 0; k < metre; k++) { before += line[i - 1 - k]; after += line[i + k]; }
                return Mathf.Max(before, after) / Mathf.Max(1e-5f, Mathf.Min(before, after)) - 1f;
            }
            var others = new List<float>();
            for (int i = metre; i <= line.Length - metre; i++) if (Mathf.Abs(i - edge) > 10) others.Add(At(i));
            others.Sort();
            float here = 0f;
            for (int i = edge - 2; i <= edge + 2; i++) here = Mathf.Max(here, At(i));
            return (here, others[others.Count / 2], others[others.Count - 1]);
        }

        internal static Color32[] Shot(GroundLook ground, Camera view, int wide, int high, string file)
        {
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            view.targetTexture = target;
            ground.Draw();
            view.Render();
            RenderTexture.active = target;
            var copy = new Texture2D(wide, high, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            RenderTexture.active = null;
            view.targetTexture = null;
            if (file != null) File.WriteAllBytes(file, copy.EncodeToPNG());
            Color32[] points = copy.GetPixels32();
            UnityEngine.Object.Destroy(copy);
            target.Release();
            return points;
        }
    }
}
#endif
