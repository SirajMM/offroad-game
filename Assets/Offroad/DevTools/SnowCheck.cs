#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Offroad
{
    /// <summary>
    /// "ground-snow": does the ground look like snow where wheels grip as on snow? The land is drawn from straight above by its own shader, in even white light and without anything on it, and every point is
    /// held against <see cref="Land.SurfaceAt"/>. Snow is the only ground that is bluer than red; where it covers half, both are about alike, because it is so much brighter than earth. Once for today's ground, once for the one on trial. docs/plans/snow.md.
    /// </summary>
    public static class SnowCheck
    {
        private const int Points = 256;
        private const float Wide = 32f, Lowest = 30f, Blue = 1f; // m; m, far below any snow; blue against red

        private class SnowTally { public int Both, GripOnly, SeenOnly, Neither; public float Share => (GripOnly + SeenOnly) / Mathf.Max(1f, Both + GripOnly + SeenOnly); }

        public static IEnumerator Run(DriveCheck check, GroundLook ground, Land land, Camera view, string folder)
        {
            view.GetComponent<TruckCamera>().enabled = false;
            Time.timeScale = 0f;
            Photos(ground, land, view, folder);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (!r.name.StartsWith("Land")) r.enabled = false;
            RenderSettings.sun.enabled = false;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * 0.8f;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.orthographic = true;
            view.orthographicSize = Wide * 0.5f;
            view.farClipPlane = 200f;
            yield return null;
            foreach (bool trial in new[] { false, true })
            {
                ground.Show(trial ? GroundPart.Land | GroundPart.Road | GroundPart.Shade : GroundPart.None);
                foreach (string light in new[] { "_TrialSky", "_TrialSides", "_TrialGround" }) Shader.SetGlobalVector(light, new Vector4(0.6f, 0.6f, 0.6f, 0f));
                RenderSettings.fog = false;
                for (int i = 0; i < 5; i++) yield return null;
                SnowTally road = new SnowTally(), gentle = new SnowTally(), steep = new SnowTally();
                int nx = Mathf.CeilToInt((land.MaxX - land.MinX) / Wide), nz = Mathf.CeilToInt((land.MaxZ - land.MinZ) / Wide);
                const int each = Points / 4; // two points of the map for each metre
                var map = new Texture2D(nx * each, nz * each, TextureFormat.RGB24, false);
                var bluest = new List<float>[] { new List<float>(), new List<float>() };
                for (int tz = 0; tz < nz; tz++)
                for (int tx = 0; tx < nx; tx++)
                {
                    float x0 = land.MinX + tx * Wide, z0 = land.MinZ + tz * Wide;
                    bool high = false;
                    for (int i = 0; i <= 8 && !high; i++) for (int k = 0; k <= 8 && !high; k++) high = land.Height(x0 + i * Wide / 8f, z0 + k * Wide / 8f) > Lowest;
                    if (!high) continue;
                    view.transform.SetPositionAndRotation(new Vector3(x0 + Wide * 0.5f, 120f, z0 + Wide * 0.5f), Quaternion.LookRotation(Vector3.down, Vector3.forward));
                    Color32[] seen = RoadEndCheck.Shot(ground, view, Points, Points, null);
                    for (int pz = 0; pz < Points; pz += 2)
                    for (int px = 0; px < Points; px += 2)
                    {
                        float x = x0 + (px + 0.5f) * Wide / Points, z = z0 + (pz + 0.5f) * Wide / Points;
                        if (x <= land.MinX + 1f || x >= land.MaxX - 1f || z <= land.MinZ + 1f || z >= land.MaxZ - 1f) continue;
                        Color c = ((Color)seen[pz * Points + px]).linear;
                        float blue = c.b / Mathf.Max(0.001f, c.r), h = land.Height(x, z), sx = land.Height(x + 0.5f, z) - land.Height(x - 0.5f, z), sz = land.Height(x, z + 0.5f) - land.Height(x, z - 0.5f);
                        bool grips = land.SurfaceAt(x, z).Equals(land.Grounds.Snow), looks = blue > Blue, wheels = land.At(x, z).Road > 0.5f;
                        SnowTally n = wheels ? road : sx * sx + sz * sz > 0.6f ? steep : gentle; // steeper than 38 degrees nobody drives, and snow slides off
                        if (grips && looks) n.Both++; else if (grips) n.GripOnly++; else if (looks) n.SeenOnly++; else n.Neither++;
                        if (wheels && h > 36f) bluest[grips ? 1 : 0].Add(blue);
                        float grey = Mathf.Clamp01(h / 90f) * (wheels ? 0.9f : 0.6f);
                        map.SetPixel(tx * each + px / 4, tz * each + pz / 4, grips ? looks ? Color.white : Color.red : looks ? new Color(0.2f, 0.5f, 1f) : new Color(grey, grey, grey));
                    }
                }
                map.Apply();
                string name = trial ? "trial" : "today";
                File.WriteAllBytes(Path.Combine(folder, $"snow-map-{name}.png"), map.EncodeToPNG());
                foreach (List<float> l in bluest) l.Sort();
                string Spread(List<float> l) => l.Count == 0 ? "none" : string.Join(" ", new[] { 0f, 0.05f, 0.25f, 0.5f, 0.75f, 0.95f, 1f }.Select(q => l[(int)(q * (l.Count - 1))].ToString("0.00")));
                string Tell(string where, SnowTally n) => $"{where}: {n.Both / 16f:0} m² snow for both, {n.GripOnly / 16f:0} only for the wheels, {n.SeenOnly / 16f:0} only to the eye; ";
                Debug.Log($"DRIVECHECK snow, {name}: blue against red on the road above 36 m, bare {Spread(bluest[0])}, snow {Spread(bluest[1])}");
                string told = Tell("roads", road) + Tell("beside them", gentle) + Tell("steep", steep);
                if (trial) check.Report("the trial ground shows snow on the road where wheels grip as on snow, and nowhere else", road.Share < 0.1f, told);
                else Debug.Log($"DRIVECHECK snow, {name}: {told}");
            }
            Time.timeScale = 1f;
        }

        /// <summary>The road where its snow begins and ends, from the driver's eyes, for a person to look at.</summary>
        private static void Photos(GroundLook ground, Land land, Camera view, string folder)
        {
            foreach (Route route in land.Routes)
            {
                bool was = false;
                for (float along = 2f; along < route.Length - 2f; along += 1f)
                {
                    route.Sample(along, out float x, out _, out float z, out _, out _);
                    bool snow = land.SurfaceAt(x, z).Equals(land.Grounds.Snow);
                    if (snow == was) continue;
                    was = snow;
                    route.Sample(along + (snow ? -9f : 9f), out float ex, out _, out float ez, out _, out _);
                    Vector3 eye = new Vector3(ex, land.Height(ex, ez) + 2.6f, ez), at = new Vector3(x, land.Height(x, z), z);
                    view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                    foreach (bool trial in new[] { false, true })
                    {
                        ground.Show(trial ? GroundPart.All : GroundPart.None);
                        for (int i = 0; i < 900 && !ground.Ready; i++) ground.Draw();
                        RoadEndCheck.Shot(ground, view, 1280, 720, Path.Combine(folder, $"snow-{route.Id}-{along:0}-{(snow ? "begins" : "ends")}-{(trial ? "trial" : "today")}.png"));
                    }
                }
            }
        }
    }
}
#endif
