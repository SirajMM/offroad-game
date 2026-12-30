#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad.Trial
{
    /// <summary>
    /// "truckmodel-cab": the fuel gauge is there only while the truck has a tank and says what is in it; the light inside the cab leaves no corner black, none flat, takes no more than a tenth away in rain and evening, changes nothing outside and
    /// is worked out only when the light outside changes. Pictures by day, in the evening, at night and in rain, with the light of before beside them.
    /// </summary>
    internal static class CabCheck
    {
        private const int Wide = 1600, High = 900;
        /// <summary>Under a closed sky and a low sun the cab may lose so much of the light it had before.</summary>
        private const float Least = 0.9f;

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            Land land = Object.FindFirstObjectByType<RouteMap>().land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            Object.FindFirstObjectByType<TruckCamera>().enabled = false;
            Camera view = Camera.main;
            PhoneQuality.On = false;
            GroundLook ground = GroundLook.Begin(truck, land, Object.FindFirstObjectByType<DeliveryRun>().jobs, Object.FindFirstObjectByType<TestTrack>().look);
            ground.Show(GroundPart.All);
            TruckRig rig = TruckPrototype.Show(truck, true);
            Route route = land.Routes[0];
            route.Sample(120f, out float x, out float y, out float z, out float dx, out float dz);
            truck.MoveTo(new Vector3(x, y + 0.2f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
            truck.Input = new DriverInput { Handbrake = true };
            yield return new WaitForSeconds(2f);
            Object.FindFirstObjectByType<WheelEffects>().enabled = false;
            Time.timeScale = 0f;
            Transform t = truck.transform;
            view.aspect = (float)Wide / High;
            view.nearClipPlane = 0.05f;
            var places = new (string Name, Vector3 Eye, Vector3 To, float Angle)[]
            {
                ("seat", new Vector3(-0.52f, 1.80f, 0.84f), new Vector3(-0.35f, 1.45f, 8f), 62f),
                ("corner", new Vector3(-0.45f, 1.85f, 0.80f), new Vector3(0.75f, 1.05f, 1.55f), 66f),
                ("behind", new Vector3(-0.20f, 1.75f, 1.45f), new Vector3(0.55f, 1.15f, 0.50f), 74f),
            };
            void Stand((string Name, Vector3 Eye, Vector3 To, float Angle) p)
            {
                Vector3 eye = t.TransformPoint(p.Eye);
                view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(t.TransformPoint(p.To) - eye));
                view.fieldOfView = p.Angle;
            }

            // The gauge.
            Stand(places[0]);
            yield return null;
            yield return null;
            CabDisplay display = rig.display;
            var trials = Object.FindFirstObjectByType<DriveTrials>();
            int asked = Options.Get(Option.FuelTank);
            Options.Set(Option.FuelTank, 0);
            yield return new WaitForSecondsRealtime(2.2f);
            int none = display.Tank, plain = display.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            Options.Set(Option.FuelTank, 1);
            check.Report("the tank can be switched on", trials != null && trials.Tank != null, "");
            if (trials == null || trials.Tank == null) yield break;
            float used = trials.Tank.Used;
            var said = new List<int>();
            foreach (float gone in new[] { 0f, 150f, 265f, 299.9f, 300f })
            {
                trials.Burned = gone;
                yield return null;
                yield return null;
                said.Add(display.Tank);
                if (gone != 150f && gone != 265f) continue;
                Vector3 eye = t.TransformPoint(new Vector3(-0.52f, 1.70f, 1.18f));
                view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(t.TransformPoint(display.panel) - eye));
                view.fieldOfView = 50f;
                yield return Settle(ground);
                Picture(ground, view, Path.Combine(folder, $"cab-gauge-{(gone == 150f ? "half" : "low")}.png"));
                Stand(places[0]);
            }
            int drawn = display.GetComponent<MeshFilter>().sharedMesh.vertexCount;
            trials.Burned = used;
            Options.Set(Option.FuelTank, 0);
            yield return null;
            yield return null;
            check.Report("no gauge without a tank", none == -1 && display.Tank == -1 && display.GetComponent<MeshFilter>().sharedMesh.vertexCount == plain, $"{plain} corners, {drawn} with the gauge");
            check.Report("the gauge says what is left", said[0] == 32 && said[1] == 16 && said[2] == 4 && said[3] == 1 && said[4] == 0 && drawn > plain, string.Join(", ", said) + " of 32 for 300, 150, 35, 0.1 and 0 l");
            Options.Set(Option.FuelTank, asked);

            // The light.
            Daylight day = Daylight.Begin(truck);
            foreach ((string name, DayTime time, float rain) in new[] { ("day", DayTime.Day, 0f), ("evening", DayTime.Evening, 0f), ("night", DayTime.Night, 0f), ("rain", DayTime.Day, 1f) })
            {
                day.Show(time, time != DayTime.Day, rain);
                yield return null;
                yield return null;
                int worked = CabLight.Worked;
                for (int i = 0; i < 20; i++) yield return null;
                if (name == "evening") check.Report("the colours are worked out when the light changes, not for each picture", CabLight.Worked == worked && worked > 1, $"{worked} times until now");
                foreach (var place in places)
                {
                    Stand(place);
                    yield return Settle(ground);
                    CabLight.Wanted = false;
                    yield return null;
                    yield return null;
                    (float low, float middle, float spread) before = Darkness(Picture(ground, view, Path.Combine(folder, $"cab-{place.Name}-{name}-before.png")), place.Name);
                    CabLight.Wanted = true;
                    yield return null;
                    yield return null;
                    (float low, float middle, float spread) after = Darkness(Picture(ground, view, Path.Combine(folder, $"cab-{place.Name}-{name}.png")), place.Name);
                    Debug.Log($"DRIVECHECK cab {name}, {place.Name}: darkest twentieth {after.low:0.0} of 255 (before {before.low:0.0}), middle {after.middle:0.0} ({before.middle:0.0}), spread {after.spread:0.00} ({before.spread:0.00})");
                    if (name is "evening" or "rain") check.Report($"{place.Name} by {name}: as much light as before", after.middle >= before.middle * Least, $"middle {after.middle:0.0}, before {before.middle:0.0}");
                    if (place.Name != "corner" || name == "night") continue;
                    check.Report($"corner by {name}: not black", after.low > 2.5f, $"darkest twentieth {after.low:0.0} of 255");
                    check.Report($"corner by {name}: not flat", after.spread > before.spread * 0.95f, $"{after.spread:0.00}, before {before.spread:0.00}");
                }
            }
            day.Show(DayTime.Day, false);

            // Nothing of it outside.
            view.nearClipPlane = 0.3f;
            view.fieldOfView = 40f;
            Vector3 from = t.TransformPoint(new Vector3(5.5f, 2.2f, -8f));
            view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(t.TransformPoint(new Vector3(0f, 0.3f, -2.2f)) - from));
            yield return Settle(ground);
            CabLight.Wanted = false;
            yield return null;
            yield return null;
            Color32[] a = Picture(ground, view, null);
            CabLight.Wanted = true;
            yield return null;
            yield return null;
            Color32[] b = Picture(ground, view, null);
            int other = 0;
            for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 24) other++;
            check.Report("the light of the cab changes nothing outside", other < a.Length / 500, $"{other} of {a.Length} points");
            Object.Destroy(day.gameObject);
            view.ResetAspect();
            Time.timeScale = 1f;
        }

        private static IEnumerator Settle(GroundLook ground)
        {
            for (int i = 0; i < 24; i++) { ground.Draw(); yield return null; }
            ground.Draw();
        }

        /// <summary>The darkest twentieth, the middle, and how far apart bright and dark are for that middle; of the lower half, where no pane is.</summary>
        private static (float, float, float) Darkness(Color32[] all, string place)
        {
            var light = new List<float>();
            for (int y = 0; y < High / 2; y += 2) for (int x = 0; x < Wide; x += 2) { Color32 c = all[y * Wide + x]; light.Add(c.r * 0.3f + c.g * 0.59f + c.b * 0.11f); }
            light.Sort();
            float middle = light[light.Count / 2];
            return (light[light.Count / 20], middle, (light[light.Count * 9 / 10] - light[light.Count / 10]) / Mathf.Max(1f, middle));
        }

        private static Color32[] Picture(GroundLook ground, Camera view, string file)
        {
            ground.Draw(); // plants are there only for the picture they are drawn for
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
