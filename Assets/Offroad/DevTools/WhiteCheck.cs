#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Linq;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Offroad
{
    /// <summary>
    /// "white": the picture the player gets with everything on trial at once, at the start place, and with one thing after the other as it is today. Glaring white where there is no sky is a fault; the
    /// parts that look at one thing alone do not see it. Takes the picture of the screen, so it is for a real build. docs/testing.md
    /// </summary>
    internal static class WhiteCheck
    {
        private const float Most = 0.01f; // share of the picture; lit lamps and dials are far below it

        private static readonly Option[] Looks =
        {
            Option.PictureLevel, Option.View, Option.DayTime, Option.Rain, Option.NewTruck, Option.NewForest, Option.Ruts, Option.Trailer, Option.LooseCargo, Option.BentCable, Option.ClearView, Option.FitParts,
            Option.SteadySinking, Option.Damage, Option.KeepMud
        };

        public static IEnumerator Run(DriveCheck check, string folder)
        {
            Object.DontDestroyOnLoad(check.gameObject);
            check.Report("this build has what is on trial", NewInterface.CanChange, "");
            TyreTrial.Wanted = RouteRuts.Wanted = true; // off in the other parts
            var white = new float[1];
            int[] usual = Looks.Select(Options.Get).ToArray(); // the tests begin with the settings of a new player
            yield return Look(null, usual, folder, white);
            float all = white[0];
            GroundLook ground = Object.FindFirstObjectByType<GroundLook>();
            check.Report("the new truck, the new ground and the night are there", Object.FindFirstObjectByType<TruckRig>() != null && ground != null && ground.Shown != GroundPart.None && Shader.GetGlobalVector("_LampWay").w > 0f, "");
            if (all > Most) yield return Whose(all);
            if (all > Most) // what is it? Only asked when there is something to ask
                foreach (Option one in Looks)
                {
                    yield return Look(one, usual, folder, white);
                    Debug.Log($"DRIVECHECK white without {one}: {white[0] * 100f:0.00} %");
                }
            check.Report("nothing glares at night with everything on trial at once", all <= Most, $"{all * 100f:0.00} % of the picture is white");
        }

        /// <summary>Hides what is drawn with one material after the other, and names those without which the picture is whole.</summary>
        private static IEnumerator Whose(float all)
        {
            var share = new float[1];
            foreach (var group in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.InstanceID).Where(r => r.enabled && r.sharedMaterial != null).GroupBy(r => (r.sharedMaterial, r.name)).ToArray())
            {
                foreach (Renderer r in group) r.forceRenderingOff = true;
                yield return null;
                yield return new WaitForEndOfFrame();
                Texture2D seen = ScreenCapture.CaptureScreenshotAsTexture();
                share[0] = White(seen);
                Object.Destroy(seen);
                foreach (Renderer r in group) r.forceRenderingOff = false;
                if (share[0] < all * 0.8f) Debug.Log($"DRIVECHECK white without what is drawn as {group.Key.name} with {group.Key.sharedMaterial.name} ({group.Key.sharedMaterial.shader.name}), {group.Count()}: {share[0] * 100f:0.00} %");
            }
        }

        private static float White(Texture2D seen)
        {
            Color32[] points = seen.GetPixels32();
            return points.Count(p => p.r > 250 && p.g > 250 && p.b > 250) / (float)points.Length;
        }

        private static IEnumerator Look(Option? without, int[] usual, string folder, float[] white)
        {
            for (int i = 0; i < Looks.Length; i++) Options.Set(Looks[i], Looks[i] == without ? usual[i] : Options.Choices(Looks[i]) - 1);
            yield return SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            while (!WarmUp.Done) yield return null;
            Object.FindFirstObjectByType<TruckInput>().enabled = false;
            yield return new WaitForSeconds(3f);
            yield return new WaitForEndOfFrame();
            Texture2D seen = ScreenCapture.CaptureScreenshotAsTexture();
            white[0] = White(seen);
            File.WriteAllBytes(Path.Combine(folder, $"white-{(without == null ? "all" : "without-" + without)}.png"), seen.EncodeToPNG());
            Object.Destroy(seen);
        }
    }
}
#endif
