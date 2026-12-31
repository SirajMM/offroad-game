#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using System.Linq;
using Offroad.Trial;
using UnityEngine;
using UnityEngine.Rendering.Universal;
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
            Time.timeScale = 0f; // the same picture each time
            Camera.main.GetComponent<TruckCamera>().enabled = false;
            yield return null;
            yield return Points("as it is", null);
            check.Report("no point before the glow is too bright or not a number", _bad == 0, _worst);
            if (_bad > 0) yield return Whose();
            Time.timeScale = 1f;
            check.Report("nothing glares at night with everything on trial at once", all <= Most, $"{all * 100f:0.00} % of the picture is white");
        }

        private const float TooBright = 12f; // the sun on white paint gives about 3
        private const int Views = 24;
        private static int _bad;
        private static Vector2Int _at;
        private static string _worst;

        /// <summary>The picture of the game's own camera before the glow, as numbers: how many points are too bright or no number, and where the worst is.</summary>
        private static IEnumerator Points(string name, Texture2D keep)
        {
            yield return new WaitForEndOfFrame();
            Camera view = Camera.main;
            Vector3 eye = view.transform.position;
            var pipeline = (UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            UniversalAdditionalCameraData data = view.GetUniversalAdditionalCameraData();
            bool glow = data.renderPostProcessing;
            var target = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGBHalf) { antiAliasing = pipeline.msaaSampleCount };
            Texture2D copy = keep != null ? keep : new Texture2D(target.width, target.height, TextureFormat.RGBAHalf, false);
            data.renderPostProcessing = false;
            view.targetTexture = target;
            (_bad, _at) = (0, new Vector2Int(-1, -1));
            int none = 0, endless = 0;
            float most = 0f;
            string what = "";
            // Which points fall on the edge of a triangle changes with every centimetre, so one picture says little.
            for (int n = 0; n < Views; n++)
            {
                view.transform.position = eye + view.transform.right * (n * 0.013f);
                view.Render();
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                RenderTexture.active = null;
                var all = copy.GetPixelData<ushort>(0);
                for (int i = 0; i < all.Length; i += 4)
                {
                    float v = 0f;
                    for (int c = 0; c < 3; c++) { float one = Mathf.HalfToFloat(all[i + c]); if (float.IsNaN(one) || one > v) v = one; if (float.IsNaN(one)) break; }
                    if (v <= TooBright) continue;
                    _bad++;
                    if (float.IsNaN(v)) none++; else if (float.IsInfinity(v)) endless++; else most = Mathf.Max(most, v);
                    if (_at.x >= 0) continue;
                    _at = new Vector2Int(i / 4 % target.width, i / 4 / target.width);
                    if (Physics.Raycast(view.ViewportPointToRay(new Vector3((_at.x + 0.5f) / target.width, (_at.y + 0.5f) / target.height)), out RaycastHit hit, 2000f)) what = $" in view {n}, near {hit.collider.name} {hit.distance:0} m away";
                }
            }
            view.transform.position = eye;
            view.targetTexture = null;
            data.renderPostProcessing = glow;
            _worst = $"{_bad} points in {Views} pictures, {none} not a number, {endless} endless, the brightest of the others {most:0}; the first at {_at.x},{_at.y}{what}; {pipeline.msaaSampleCount} samples";
            Debug.Log($"DRIVECHECK white, before the glow, {name}: {_worst}");
            if (keep == null) Object.Destroy(copy);
            target.Release();
        }

        /// <summary>Hides one thing after the other, and names those without which there are fewer such points.</summary>
        private static IEnumerator Whose()
        {
            int all = _bad;
            foreach (var group in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.InstanceID).Where(r => r.enabled && !r.forceRenderingOff && r.isVisible && r.sharedMaterial != null).GroupBy(r => (r.sharedMaterial, r.name)).ToArray())
            {
                foreach (Renderer r in group) r.forceRenderingOff = true;
                yield return Points($"without {group.Count()} {group.Key.name} with {group.Key.sharedMaterial.name} ({group.Key.sharedMaterial.shader.name})", null);
                foreach (Renderer r in group) r.forceRenderingOff = false;
                if (_bad < all) Debug.Log($"DRIVECHECK white: FEWER without {group.Key.name}, {group.Key.sharedMaterial.shader.name}: {_bad} of {all}");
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
