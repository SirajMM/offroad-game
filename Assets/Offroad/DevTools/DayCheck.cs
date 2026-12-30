#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using Offroad.Trial;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>Trial of the time of day: how bright the road is in each, what the headlights add and where they do not shine, that the day comes back as it was, and pictures.</summary>
    internal static class DayCheck
    {
        private const int Wide = 1600, High = 720;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            Land land = Object.FindFirstObjectByType<RouteMap>().land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Object.FindFirstObjectByType<TruckCamera>().enabled = false;
            Camera view = Camera.main;
            GroundLook ground = GroundLook.Begin(truck, land, Object.FindFirstObjectByType<DeliveryRun>().jobs, Object.FindFirstObjectByType<TestTrack>().look);
            ground.Show(GroundPart.All);
            TruckPrototype.Show(truck, true);
            Route route = land.Routes[0];
            route.Sample(120f, out float x, out float y, out float z, out float dx, out float dz);
            truck.MoveTo(new Vector3(x, y + 0.2f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            truck.Input = new DriverInput { Handbrake = true };
            yield return new WaitForSeconds(2f);
            Object.FindFirstObjectByType<WheelEffects>().enabled = false;
            Time.timeScale = 0f;

            Transform t = truck.transform;
            Vector3 On(Vector3 local) { Vector3 p = t.TransformPoint(local); p.y = land.Height(p.x, p.z); return p; }
            var places = new (string Name, Vector3 Eye, Vector3 To)[]
            {
                ("behind", On(new Vector3(2.6f, 0f, -9f)) + 3.6f * Vector3.up, On(new Vector3(0f, 0f, 9f)) + 0.6f * Vector3.up),
                ("front", On(new Vector3(-4.6f, 0f, 11f)) + 1.5f * Vector3.up, t.TransformPoint(new Vector3(0f, 1.2f, 1.5f))),
                ("cab", t.TransformPoint(new Vector3(-0.52f, 1.80f, 0.84f)), t.TransformPoint(new Vector3(-0.35f, 1.45f, 8f))),
                ("side", On(new Vector3(8f, 0f, 1f)) + 1.7f * Vector3.up, t.TransformPoint(new Vector3(0f, 1f, 3f))),
            };
            PhoneQuality.On = false; // a lower resolution between two pictures would count as a change of the light
            string before = Seen();
            view.aspect = (float)Wide / High; // or places in the picture are worked out for the window
            var light = new Dictionary<string, (float Ahead, float Beside)>();
            Color32[] first = null;
            // Plants grow in over some pictures wherever the camera is new; without them two pictures of one light would differ.
            view.transform.SetPositionAndRotation(places[0].Eye, Quaternion.LookRotation(places[0].To - places[0].Eye));
            for (int i = 0; i < 60; i++) { ground.Draw(); yield return null; }
            Daylight day = Daylight.Begin(truck);
            foreach ((string name, DayTime time, bool lamps) in new[] { ("first", DayTime.Day, false), ("day", DayTime.Day, false), ("evening", DayTime.Evening, true), ("night", DayTime.Night, true), ("night-dark", DayTime.Night, false), ("rain", DayTime.Day, false), ("rain-night", DayTime.Night, true), ("day-again", DayTime.Day, false) })
            {
                bool rain = name.StartsWith("rain");
                day.Show(time, lamps, rain ? 1f : 0f);
                yield return null;
                foreach ((string place, Vector3 eye, Vector3 to) in places)
                {
                    if ((time == DayTime.Day || !lamps) && !rain && place != "behind") continue;
                    view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye));
                    view.fieldOfView = place == "cab" ? 62f : 50f;
                    view.nearClipPlane = place == "cab" ? 0.05f : 0.3f;
                    for (int i = 0; i < 30; i++) { ground.Draw(); yield return null; }
                    ground.Draw();
                    Color32[] all = Picture(view, name == "first" ? null : Path.Combine(folder, $"day-{name}-{place}.png"));
                    if (place != "behind") continue;
                    Vector3 ahead = view.WorldToViewportPoint(On(new Vector3(0f, 0f, 13f))), beside = view.WorldToViewportPoint(On(new Vector3(5.5f, 0f, 0f)));
                    light[name] = (Bright(all, ahead), Bright(all, beside));
                    if (name == "day") first = all;
                    if (name == "day-again") check.Report("the day comes back as it was", Seen() == before && Apart(first, all) < 1.5f, $"{Apart(first, all):0.00} of 255 apart; {(Seen() == before ? "the same settings" : before + " became " + Seen())}");
                }
            }
            Object.Destroy(day.gameObject);
            view.ResetAspect();
            Time.timeScale = 1f;
            check.Report("evening is darker than day, night darkest", light["day"].Beside > light["evening"].Beside && light["evening"].Beside > light["night-dark"].Beside,
                $"beside the truck {light["day"].Beside:0}, {light["evening"].Beside:0}, {light["night-dark"].Beside:0} of 255");
            check.Report("rain takes light from the day", light["rain"].Beside < light["day"].Beside * 0.85f, $"{light["rain"].Beside:0} of {light["day"].Beside:0}");
            check.Report("the headlights light the road ahead", light["night"].Ahead > 2f * light["night-dark"].Ahead + 10f, $"{light["night"].Ahead:0} with them, {light["night-dark"].Ahead:0} without");
            check.Report("and nothing beside the truck", Mathf.Abs(light["night"].Beside - light["night-dark"].Beside) < 3f, $"{light["night"].Beside:0.0}, {light["night-dark"].Beside:0.0}");
        }

        private static string Seen() => $"{RenderSettings.skybox.name} {RenderSettings.sun.transform.rotation.ToString("R")} {RenderSettings.sun.intensity:R} {RenderSettings.sun.color} {RenderSettings.ambientSkyColor} {RenderSettings.ambientEquatorColor} {RenderSettings.ambientGroundColor} {RenderSettings.fogColor} {RenderSettings.reflectionIntensity:R}";

        private static float Bright(Color32[] all, Vector3 at)
        {
            float sum = 0f;
            int n = 0, cx = (int)(at.x * Wide), cy = (int)(at.y * High);
            for (int y = Mathf.Max(0, cy - 12); y < Mathf.Min(High, cy + 12); y++)
                for (int x = Mathf.Max(0, cx - 20); x < Mathf.Min(Wide, cx + 20); x++) { Color32 c = all[y * Wide + x]; sum += (c.r + c.g + c.b) / 3f; n++; }
            return n == 0 ? -1f : sum / n;
        }

        private static float Apart(Color32[] a, Color32[] b)
        {
            double sum = 0;
            for (int i = 0; i < a.Length; i++) sum += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            return (float)(sum / (3.0 * a.Length));
        }

        private static Color32[] Picture(Camera view, string file)
        {
            var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var copy = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = null;
            view.targetTexture = null;
            Color32[] all = copy.GetPixels32();
            if (file != null) File.WriteAllBytes(file, copy.EncodeToPNG());
            Object.Destroy(copy);
            target.Release();
            return all;
        }
    }
}
#endif
