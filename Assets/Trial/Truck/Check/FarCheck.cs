#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Offroad.Trial
{
    /// <summary>
    /// "truckmodel-far": how much the outline and the colours of the truck jump where one step of detail gives way to the next. Each step is drawn alone, four times finer than the screen of a phone of
    /// 1,080 lines, at the distance where the change happens; the area between both outlines, divided by the length of the outline, is how far the edge moves on average, in points of that screen.
    /// </summary>
    internal static class FarCheck
    {
        private const int Fine = 4, Lines = 1080, Alone = 31;
        /// <summary>From here on an eye sees the change, in points: half of one is lost in the smoothing of edges. Judgement.</summary>
        private const float Most = 0.5f;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Object.FindFirstObjectByType<TruckCamera>().enabled = false;
            PhoneQuality.On = false;
            truck.MoveTo(new Vector3(-60f, 0.3f, -40f), 0f);
            TruckRig rig = TruckPrototype.Show(truck, true);
            yield return new WaitForSeconds(3f);
            Time.timeScale = 0f;
            yield return null;
            foreach (SkinnedMeshRenderer skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { skin.updateWhenOffscreen = true; skin.forceMatrixRecalculationPerRender = true; }
            foreach (Transform part in rig.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Alone;
            var group = rig.GetComponent<LODGroup>();
            LOD[] steps = group.GetLODs();
            Camera view = Camera.main;
            float angle = 60f; // the view the distances are worked out for
            view.cullingMask = 1 << Alone;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.green;
            view.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            view.aspect = 1f;
            view.farClipPlane = 1000f;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            float size = group.size * Mathf.Abs(rig.transform.lossyScale.y);
            var ways = new (string Name, Vector3 From)[] { ("side", new Vector3(1f, 0.10f, 0f)), ("front", new Vector3(0.55f, 0.12f, 1f)), ("rear", new Vector3(-0.6f, 0.25f, -1f)), ("above", new Vector3(0.8f, 0.55f, 0.6f)) };
            bool cab = false;
            foreach (LODGroup g in rig.GetComponentsInChildren<LODGroup>(true)) if (g != group) { g.gameObject.SetActive(cab); }
            for (int step = 1; step < steps.Length; step++)
            {
                float away = size / (2f * Mathf.Tan(angle * 0.5f * Mathf.Deg2Rad) * steps[step - 1].screenRelativeTransitionHeight), worst = 0f, colour = 0f;
                string told = "";
                foreach ((string name, Vector3 from) in ways)
                {
                    Vector3 middle = rig.transform.TransformPoint(new Vector3(0f, 0.8f, 0.1f)), eye = middle + rig.transform.TransformDirection(from.normalized) * away;
                    view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(middle - eye));
                    // As many points as the truck needs, each a quarter of one on the screen.
                    float metre = Lines / (2f * Mathf.Tan(angle * 0.5f * Mathf.Deg2Rad) * away) * Fine;
                    int wide = Mathf.CeilToInt(9.4f * metre / 16f) * 16;
                    view.fieldOfView = 2f * Mathf.Atan(wide / metre * 0.5f / away) * Mathf.Rad2Deg;
                    group.ForceLOD(step - 1);
                    yield return null;
                    yield return null;
                    Color32[] a = Picture(view, wide, Path.Combine(folder, $"far-{step}-{name}-a.png"));
                    group.ForceLOD(step);
                    yield return null;
                    yield return null;
                    Color32[] b = Picture(view, wide, Path.Combine(folder, $"far-{step}-{name}-b.png"));
                    (float moved, float apart, float bigger) = Compare(a, b, wide);
                    worst = Mathf.Max(worst, moved);
                    colour = Mathf.Max(colour, apart);
                    told += $"; {name}: edge {moved:0.00} points, area {bigger * 100f:+0.0;-0.0} %, colour {apart:0.0} of 255";
                }
                check.Report($"step {step} takes over unseen at {away:0} m", worst <= Most, $"worst edge {worst:0.00} points of a screen of {Lines} lines, would be {Most:0.0} at {away * worst / Most:0} m{told}");
            }
            group.ForceLOD(-1);
            RenderSettings.fog = fog;
            Time.timeScale = 1f;
        }

        private static (float Moved, float Apart, float Bigger) Compare(Color32[] a, Color32[] b, int wide)
        {
            bool Truck(Color32 c) => !(c.g > 235 && c.r < 40 && c.b < 40);
            int other = 0, edge = 0, inA = 0, inB = 0;
            for (int y = 1; y < wide - 1; y++)
                for (int x = 1; x < wide - 1; x++)
                {
                    int i = y * wide + x;
                    bool p = Truck(a[i]), q = Truck(b[i]);
                    if (p != q) other++;
                    if (p) inA++;
                    if (q) inB++;
                    if (p && (!Truck(a[i - 1]) || !Truck(a[i + 1]) || !Truck(a[i - wide]) || !Truck(a[i + wide]))) edge++;
                }
            // Colours as a point of the screen mixes them.
            double sum = 0;
            int n = 0;
            for (int y = 0; y + Fine <= wide; y += Fine)
                for (int x = 0; x + Fine <= wide; x += Fine)
                {
                    Vector3 u = default, v = default;
                    bool all = true;
                    for (int k = 0; k < Fine * Fine && all; k++)
                    {
                        Color32 c = a[(y + k / Fine) * wide + x + k % Fine], d = b[(y + k / Fine) * wide + x + k % Fine];
                        all = Truck(c) && Truck(d);
                        u += new Vector3(c.r, c.g, c.b);
                        v += new Vector3(d.r, d.g, d.b);
                    }
                    if (!all) continue;
                    Vector3 w = (u - v) / (Fine * Fine);
                    sum += (Mathf.Abs(w.x) + Mathf.Abs(w.y) + Mathf.Abs(w.z)) / 3f;
                    n++;
                }
            return (edge == 0 ? 99f : other / (float)edge / Fine, n == 0 ? 0f : (float)(sum / n), (inB - inA) / Mathf.Max(1f, inA));
        }

        private static Color32[] Picture(Camera view, int wide, string file)
        {
            var target = new RenderTexture(wide, wide, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var copy = new Texture2D(wide, wide, TextureFormat.RGB24, false);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, wide, wide), 0, 0);
            RenderTexture.active = null;
            view.targetTexture = null;
            Color32[] all = copy.GetPixels32();
            File.WriteAllBytes(file, copy.EncodeToPNG());
            Object.Destroy(copy);
            target.Release();
            return all;
        }
    }
}
#endif
