#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using Offroad.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>Every <see cref="View"/> while the truck drives: where the camera is, that it looks at what it should, is never in the ground, and pictures.</summary>
    internal static class ViewCheck
    {
        public static IEnumerator Run(DriveCheck check, string folder)
        {
            var truck = Object.FindFirstObjectByType<TruckController>();
            var follow = Object.FindFirstObjectByType<TruckCamera>();
            Camera view = follow.GetComponent<Camera>();
            Land land = Object.FindFirstObjectByType<RouteGuide>().land;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            string keys = Options.Keys;
            Options.Keys = "ViewTest.";
            Options.Forget();
            float lens = view.fieldOfView, near = view.nearClipPlane;
            check.Report("it starts behind the truck, as it always was", follow.Now == View.Behind, "");
            Route route = land.Routes[0];
            route.Sample(120f, out float x, out float y, out float z, out float dx, out float dz);
            for (int n = 0; n < Options.Choices(Option.View); n++)
            {
                var kind = (View)n;
                Options.Set(Option.View, n);
                check.Report($"{kind} is taken at once, and no cab where there is none", follow.Now == (kind == View.Cab && follow.Eyes == null ? View.Behind : kind), "");
                if (follow.Now != kind) continue;
                truck.MoveTo(new Vector3(x, y + 0.2f, z), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
                truck.Input = new DriverInput { Handbrake = true };
                yield return new WaitForSeconds(2f);
                truck.Input = new DriverInput { Drive = 0.8f, AllWheelDrive = true, Mode = GearMode.Auto };
                float lowest = float.MaxValue, far = 0f, apart = 0f;
                Vector3 last = Quaternion.Inverse(truck.transform.rotation) * (follow.transform.position - truck.transform.position);
                for (float t = 0f; t < 5f; t += Time.deltaTime)
                {
                    yield return new WaitForEndOfFrame();
                    Vector3 at = follow.transform.position;
                    lowest = Mathf.Min(lowest, at.y - land.Height(at.x, at.z));
                    far = Mathf.Max(far, Vector3.Distance(at, truck.transform.position));
                    apart = Mathf.Max(apart, Vector3.Distance(at, truck.transform.TransformPoint(last)));
                }
                Look(view, folder, "view-" + kind.ToString().ToLowerInvariant());
                Vector3 hub = truck.axles[0].rightVisual.position, seen = view.WorldToViewportPoint(hub);
                bool shows = kind != View.Wheel || seen.z > 0f && seen.x > 0.1f && seen.x < 0.9f && seen.y > 0.1f && seen.y < 0.9f;
                check.Report($"{kind}: above the ground, with the truck, and it sees what it is for", lowest > 0.1f && far < (kind == View.Behind ? 25f : 6f) && shows && (kind != View.Cab || apart < 0.02f), $"at least {lowest:0.00} m up, {far:0.0} m from the truck at most, wheel at {seen.x:0.00} {seen.y:0.00}");
            }
            Options.Set(Option.View, 0);
            yield return null;
            check.Report("back behind the truck with the lens it had", follow.Now == View.Behind && view.fieldOfView == lens && view.nearClipPlane == near, $"{view.fieldOfView} {view.nearClipPlane}");
            int turns = 0;
            do { follow.Next(); turns++; } while (follow.Now != View.Behind && turns < 5);
            check.Report("two quick taps go round all of them", turns == (follow.Eyes != null ? Options.Choices(Option.View) : 2), $"{turns}");
            Options.Forget();
            Options.Keys = keys;
            truck.Input = new DriverInput { Handbrake = true };
        }

        private static void Look(Camera view, string folder, string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            BeforePicture?.Invoke();
            var target = new RenderTexture(1600, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var copy = new Texture2D(1600, 720, TextureFormat.RGB24, false);
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, 1600, 720), 0, 0);
            RenderTexture.active = null;
            view.targetTexture = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), copy.EncodeToPNG());
            Object.Destroy(copy);
            target.Release();
        }

        /// <summary>For what is ordered anew for every picture, such as plants on trial.</summary>
        public static System.Action BeforePicture;
    }
}
#endif
